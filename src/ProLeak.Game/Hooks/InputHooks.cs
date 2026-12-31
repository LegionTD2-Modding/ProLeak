using System;
using System.Reflection;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;
using ProLeak.Python;
using UnityEngine;

namespace ProLeak.Game.Hooks;

internal static class InputHooks
{
    private static ProLeakRuntime _rt = null!;
    private static readonly ConcurrentDictionary<KeyCode, int> Watched = new();
    private static short _hovered = -1;

    /// <summary>The unit the game last put the cursor on, or -1 since it left it.</summary>
    public static short Hovered => _hovered;

    public static void Attach(ProLeakRuntime rt) => _rt = rt;

    /// <summary>True while a unit view holds the camera.</summary>
    public static Func<bool> ViewHolds { get; set; } = () => false;

    public static void Patch(Harmony harmony, ProLeak.Core.Hooks.HookTarget target)
    {
        var method = GameSurface.Hook(target) ?? throw new ArgumentException($"{target} not found");
        var feature = "hook." + target.Id;
        if (target.Id == "input.unitmenu")
        {
            Patches.Install(harmony, method, feature, prefix: new HarmonyMethod(typeof(InputHooks), nameof(PingWheel)));
            return;
        }
        if (target.Parameters != null)
        {
            Patches.Install(harmony, method, feature, prefix: new HarmonyMethod(typeof(InputHooks), nameof(CameraJump)));
            return;
        }
        if (target.Id == "input.cameramove")
        {
            Patches.Install(harmony, method, feature, prefix: new HarmonyMethod(typeof(InputHooks), nameof(CameraMove)));
            return;
        }
        if (target.Id == "input.click")
        {
            Patches.Install(harmony, method, feature, prefix: new HarmonyMethod(typeof(InputHooks), nameof(Press)), postfix: new HarmonyMethod(typeof(InputHooks), nameof(Click)));
            return;
        }
        var postfix = target.Id switch
        {
            "input.hover" => nameof(Hover),
            "input.unhover" => nameof(Unhover),
            _ => throw new ArgumentException("not an input hook: " + target.Id),
        };
        Patches.Install(harmony, method, feature, postfix: new HarmonyMethod(typeof(InputHooks), postfix));
    }

    public static long Watch(KeyCode key) => Watched.AddOrUpdate(key, 1, (_, n) => n + 1);

    public static void Unwatch(KeyCode key)
    {
        if (Watched.AddOrUpdate(key, 0, (_, n) => n - 1) <= 0) { Watched.TryRemove(key, out _); }
    }

    // The game's zoom and keyboard pan move its camera anchor, which also sizes pings and markers;
    // during a unit view they wait (the view has its own wheel).
    [PatchBody]
    private static bool CameraMove(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            return !ViewHolds();
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    /// <summary>Ends the unit view holding the camera.</summary>
    public static Action EndView { get; set; } = () => { };

    // A camera jump (a shortcut, the minimap, a bookmark) ends a unit view, then happens.
    [PatchBody]
    private static void CameraJump(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (ViewHolds()) { EndView(); }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // A right-click on a unit the unit menu takes skips the game's ping wheel, and its close.
    [PatchBody]
    private static bool PingWheel(bool enabled, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            var alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (_rt.UnitMenu.PingWheel(enabled, _hovered, alt, out var unit)) { return true; }
            if (unit >= 0)
            {
                var m = Input.mousePosition;
                _rt.OpenUnitMenu(unit, m.x / Screen.width, m.y / Screen.height, alt);
            }
            return false;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // Post catches what a handler throws; the rest cannot throw.
    [PatchBody(Total = true)]
    private static void Hover(short unit)
    {
        _hovered = unit;
        Post("input.hover", new Dictionary<string, object?> { ["unit"] = Convert.ToInt32(unit) });
    }

    [PatchBody(Total = true)]
    private static void Unhover(short unit)
    {
        if (_hovered == unit) { _hovered = -1; }
    }

    // How far the mouse moves with a button held before the game draws a selection box, in pixels.
    private const float DragPixels = 10f;

    // Each pressed button's place on the screen, until it comes up or drags.
    private static readonly Dictionary<int, Vector3> Pressed = new();
    private static bool _cancelled;

    // The click before the game takes it: a handler that cancels it keeps it from the game.
    [PatchBody]
    private static bool Press(object[] __args, MethodBase __originalMethod)
    {
        _cancelled = false;
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            if (!(__args[1] is Vector3 at)) { return true; }
            var button = Convert.ToInt32(__args[0]);
            Pressed[button] = at;
            if (!_rt.Bus.HasHandlers("input.click", Phase.Pre)) { return true; }
            _cancelled = _rt.Bus.Pre("input.click", new DictionaryPayload(ClickAt(button, at)), _rt.Frame)?.Cancelled == true;
            return !_cancelled;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    private static Dictionary<string, object?> ClickAt(int button, Vector3 screen)
    {
        var ground = Ui.MouseAim.Ground(screen);
        var (shift, ctrl, alt) = Modifiers();
        return new Dictionary<string, object?>
        {
            ["button"] = button, ["screen_x"] = screen.x, ["screen_y"] = screen.y,
            ["world_x"] = ground?.x ?? float.NaN, ["world_z"] = ground?.z ?? float.NaN, ["unit"] = Convert.ToInt32(_hovered),
            ["shift"] = shift, ["ctrl"] = ctrl, ["alt"] = alt,
        };
    }

    private static (bool Shift, bool Ctrl, bool Alt) Modifiers() => (
        Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
        Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
        Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));

    // The buttons pressed on the world: one that comes up where it went down was a click.
    private static void Releases()
    {
        foreach (var (button, from) in Pressed.Select(p => (p.Key, p.Value)).ToList())
        {
            var mouse = Input.mousePosition;
            if (Mathf.Abs(mouse.x - from.x) > DragPixels || Mathf.Abs(mouse.y - from.y) > DragPixels)
            {
                Pressed.Remove(button);
                continue;
            }
            if (Input.GetMouseButton(button)) { continue; }
            Pressed.Remove(button);
            if (!Input.GetMouseButtonUp(button) || !_rt.Bus.HasHandlers("input.release", Phase.Post) || Ui.MouseAim.OverHud) { continue; }
            var ground = Ui.MouseAim.Ground(mouse);
            Post("input.release", new Dictionary<string, object?>
            {
                ["button"] = button, ["world_x"] = ground?.x ?? float.NaN, ["world_z"] = ground?.z ?? float.NaN, ["unit"] = Convert.ToInt32(_hovered),
            });
        }
    }

    // MouseButtonType is a game enum; take the arguments untyped.
    [PatchBody]
    private static void Click(object[] __args, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_cancelled || !(__args[1] is Vector3 screenPosition)) { return; }
            if (!_rt.Bus.HasHandlers("input.click", Phase.Post)) { return; }
            Post("input.click", ClickAt(Convert.ToInt32(__args[0]), screenPosition));
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    /// <summary>Frame pump: the mouse buttons that came up, and input.key for watched keys only.</summary>
    public static void Poll()
    {
        if (Pressed.Count > 0) { Releases(); }
        if (Watched.IsEmpty) { return; }
        var (shift, ctrl, alt) = Modifiers();
        foreach (var key in Watched.Keys)
        {
            if (Input.GetKeyDown(key))
            {
                Post("input.key", new Dictionary<string, object?> { ["key"] = key.ToString(), ["shift"] = shift, ["ctrl"] = ctrl, ["alt"] = alt });
            }
        }
    }

    private static void Post(string name, Dictionary<string, object?> values)
    {
        try
        {
            if (_rt.Bus.HasHandlers(name, Phase.Post)) { _rt.Bus.Post(name, new DictionaryPayload(values), _rt.Frame); }
        }
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, name + ": " + e); }
    }
}
