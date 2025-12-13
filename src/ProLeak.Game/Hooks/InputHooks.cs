using System;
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
        if (target.Id == "input.unitmenu")
        {
            // The overload the two-argument one calls.
            var toggle = AccessTools.Method(AccessTools.TypeByName(target.TypeName), target.MethodName,
                new[] { typeof(bool), typeof(aag.Natives.Lib.Primitives.Point), typeof(bool) });
            harmony.Patch(toggle, prefix: new HarmonyMethod(typeof(InputHooks), nameof(PingWheel)));
            return;
        }
        if (target.Parameters != null)
        {
            // An overload, by its parameter types.
            var types = target.Parameters.Select(AccessTools.TypeByName).ToArray();
            var jump = AccessTools.Method(AccessTools.TypeByName(target.TypeName), target.MethodName, types);
            harmony.Patch(jump, prefix: new HarmonyMethod(typeof(InputHooks), nameof(CameraJump)));
            return;
        }
        if (target.Id == "input.cameramove")
        {
            var move = AccessTools.Method(AccessTools.TypeByName(target.TypeName), target.MethodName);
            harmony.Patch(move, prefix: new HarmonyMethod(typeof(InputHooks), nameof(CameraMove)));
            return;
        }
        var method = AccessTools.Method(AccessTools.TypeByName(target.TypeName), target.MethodName);
        var postfix = target.Id switch
        {
            "input.click" => nameof(Click),
            "input.hover" => nameof(Hover),
            "input.unhover" => nameof(Unhover),
            _ => throw new ArgumentException("not an input hook: " + target.Id),
        };
        harmony.Patch(method, postfix: new HarmonyMethod(typeof(InputHooks), postfix));
    }

    public static long Watch(KeyCode key) => Watched.AddOrUpdate(key, 1, (_, n) => n + 1);

    public static void Unwatch(KeyCode key)
    {
        if (Watched.AddOrUpdate(key, 0, (_, n) => n - 1) <= 0) { Watched.TryRemove(key, out _); }
    }

    // The game's zoom and keyboard pan move its camera anchor, which also sizes pings and markers;
    // during a unit view they wait (the view has its own wheel).
    private static bool CameraMove()
    {
        try
        {
            return !ViewHolds();
        }
        catch (Exception e)
        {
            _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "camera move: " + e);
            return true;
        }
    }

    /// <summary>Ends the unit view holding the camera.</summary>
    public static Action EndView { get; set; } = () => { };

    // A camera jump (a shortcut, the minimap, a bookmark) ends a unit view, then happens.
    private static void CameraJump()
    {
        try
        {
            if (ViewHolds()) { EndView(); }
        }
        catch (Exception e)
        {
            _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "camera jump: " + e);
        }
    }

    // A right-click on a unit the unit menu takes skips the game's ping wheel, and its close.
    private static bool PingWheel(bool enabled)
    {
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
            _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "unit menu: " + e);
            return true;
        }
    }

    private static void Hover(short unit)
    {
        _hovered = unit;
        Post("input.hover", new Dictionary<string, object?> { ["unit"] = Convert.ToInt32(unit) });
    }

    private static void Unhover(short unit)
    {
        if (_hovered == unit) { _hovered = -1; }
    }

    // MouseButtonType is a game enum; take the arguments untyped.
    private static void Click(object[] __args)
    {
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
        catch (Exception e) { _rt.Log.Log(LogHub.CoreSource, LogLevel.Error, "input.click: " + e); }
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
