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

    public static void Patch(Harmony harmony, ProLeak.Core.Hooks.HookTarget target)
    {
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
