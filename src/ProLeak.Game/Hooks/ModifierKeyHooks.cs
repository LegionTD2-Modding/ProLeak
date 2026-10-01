using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Config;
using UnityEngine;

namespace ProLeak.Game.Hooks;

/// <summary>
/// Keys that act as Shift, Ctrl or Alt (ModifierBinds): the game asks Unity's Input whether a key
/// is held, went down or came up, in its own bindings (the HUD's shift, ctrl and alt flags) and
/// straight from gameplay code (the Alt ping, the free camera's Shift), so the answer for the left
/// modifier key also counts the key acting as it. Patched as ProLeak loads, before the game's input
/// code is first compiled, so no caller holds an inlined copy of Unity's methods.
/// </summary>
internal static class ModifierKeyHooks
{
    // The left modifier key -> the key acting as it; replaced whole on each change.
    private static volatile Dictionary<KeyCode, KeyCode> _bound = new();
    // Set while a body reads the real keys, so its own reads are not counted again.
    [ThreadStatic] private static bool _raw;

    /// <summary>Takes the binds (modifier name -> Unity key name); a name Unity does not know is skipped.</summary>
    public static void Set(IDictionary<string, string> binds)
    {
        var next = new Dictionary<KeyCode, KeyCode>();
        foreach (var modifier in ModifierBinds.Modifiers)
        {
            if (!binds.TryGetValue(modifier, out var name) || !TryKey(name, out var key) || !TryKey(ModifierBinds.KeyOf(modifier), out var left)) { continue; }
            next[left] = key;
        }
        _bound = next;
    }

    /// <summary>Whether Unity knows a key by this name.</summary>
    public static bool IsKey(string name) => TryKey(name, out _);

    private static bool TryKey(string name, out KeyCode key) =>
        Enum.TryParse(name, out key) && Enum.IsDefined(typeof(KeyCode), key) && key != KeyCode.None;

    public static void Patch(Harmony harmony)
    {
        var methods = new (MethodInfo Method, string Body)[]
        {
            (new Func<KeyCode, bool>(Input.GetKey).Method, nameof(Held)),
            (new Func<KeyCode, bool>(Input.GetKeyDown).Method, nameof(Down)),
            (new Func<KeyCode, bool>(Input.GetKeyUp).Method, nameof(Up)),
        };
        foreach (var (method, body) in methods)
        {
            Patches.Install(harmony, method, "input.modifier-keys", postfix: new HarmonyMethod(typeof(ModifierKeyHooks), body));
        }
    }

    [PatchBody]
    private static void Held(KeyCode __0, ref bool __result, MethodBase __originalMethod)
    {
        if (_raw || __result || !_bound.TryGetValue(__0, out var bound) || !PatchGuard.Active(__originalMethod)) { return; }
        _raw = true;
        try { __result = ModifierBinds.Held(false, Input.GetKey(bound)); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        finally { _raw = false; }
    }

    [PatchBody]
    private static void Down(KeyCode __0, ref bool __result, MethodBase __originalMethod)
    {
        if (_raw || __result || !_bound.TryGetValue(__0, out var bound) || !PatchGuard.Active(__originalMethod)) { return; }
        _raw = true;
        try { __result = ModifierBinds.Down(false, Input.GetKeyDown(bound), Input.GetKey(__0)); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        finally { _raw = false; }
    }

    [PatchBody]
    private static void Up(KeyCode __0, ref bool __result, MethodBase __originalMethod)
    {
        if (_raw || !_bound.TryGetValue(__0, out var bound) || !PatchGuard.Active(__originalMethod)) { return; }
        _raw = true;
        try { __result = ModifierBinds.Up(__result, Input.GetKeyUp(bound), Input.GetKey(__0), Input.GetKey(bound)); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
        finally { _raw = false; }
    }
}
