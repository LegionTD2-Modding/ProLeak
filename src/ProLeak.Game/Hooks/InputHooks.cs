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
        var postfix = target.Id switch
        {
            "input.click" => nameof(Click),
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

    // MouseButtonType is a game enum; take the arguments untyped.
    [PatchBody]
    private static void Click(object[] __args, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            var clickType = __args[0];
            if (!(__args[1] is Vector3 screenPosition)) { return; }
            if (!_rt.Bus.HasHandlers("input.click", Phase.Post)) { return; }
            float wx = float.NaN, wz = float.NaN;
            var cam = Camera.main;
            if (cam != null && Physics.Raycast(cam.ScreenPointToRay(screenPosition), out var hit, 1000f))
            {
                wx = hit.point.x;
                wz = hit.point.z;
            }
            Post("input.click", new Dictionary<string, object?>
            {
                ["button"] = Convert.ToInt32(clickType), ["screen_x"] = screenPosition.x, ["screen_y"] = screenPosition.y,
                ["world_x"] = wx, ["world_z"] = wz, ["unit"] = Convert.ToInt32(_hovered),
            });
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    /// <summary>Frame pump: raise input.key for watched keys only.</summary>
    public static void Poll()
    {
        if (Watched.IsEmpty) { return; }
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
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
