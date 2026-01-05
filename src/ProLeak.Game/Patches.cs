using System;
using System.Collections.Concurrent;
using System.Reflection;
using HarmonyLib;
using ProLeak.Core.Drift;

namespace ProLeak.Game;

/// <summary>
/// Marks a method ProLeak runs inside game code (a Harmony prefix, postfix or finalizer). Its body
/// checks <see cref="PatchGuard.Active"/> first and hands any exception to <see cref="PatchGuard.Fail"/>;
/// <c>Total</c> marks a body that cannot throw.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class PatchBodyAttribute : Attribute
{
    public bool Total { get; set; }
}

/// <summary>The one way ProLeak patches the game: every runtime body must be a [PatchBody] method.</summary>
internal static class Patches
{
    public static void Install(Harmony harmony, MethodBase target, string feature, HarmonyMethod? prefix = null, HarmonyMethod? postfix = null,
        HarmonyMethod? finalizer = null, HarmonyMethod? transpiler = null)
    {
        Check(prefix?.method, postfix?.method, finalizer?.method);
        PatchGuard.Own(target, feature);
        harmony.Patch(target, prefix: prefix, postfix: postfix, transpiler: transpiler, finalizer: finalizer, ilmanipulator: null);
    }

    /// <summary>Refuses a runtime body that is not a [PatchBody] method.</summary>
    public static void Check(params MethodInfo?[] bodies)
    {
        foreach (var body in bodies)
        {
            if (body != null && body.GetCustomAttribute<PatchBodyAttribute>() == null)
            {
                throw new ArgumentException($"{body.DeclaringType?.Name}.{body.Name} is not a [PatchBody] method");
            }
        }
    }
}

/// <summary>
/// What runs when ProLeak's code inside the game throws: the feature that owns the patch turns
/// failed for the session (its events and dependants with it), the player is told once, and the
/// game's own method carries on. The game's exceptions are never caught or changed here.
/// </summary>
internal static class PatchGuard
{
    private static readonly ConcurrentDictionary<MethodBase, string> Owners = new();
    // Features failed this session, kept from the states' changes: Active runs on every patched call.
    private static readonly ConcurrentDictionary<string, bool> FailedIds = new(StringComparer.Ordinal);
    private static FeatureStates? _states;

    public static FeatureStates? States
    {
        get => _states;
        set
        {
            if (_states != null) { _states.Changed -= Changed; }
            FailedIds.Clear();
            _states = value;
            if (value != null) { value.Changed += Changed; }
        }
    }

    private static void Changed(string id)
    {
        if (_states?.State(id) == FeatureState.Failed) { FailedIds[id] = true; }
    }

    /// <summary>Tells the player and the log (with the exception), once per failed feature.</summary>
    public static Action<string, Exception>? Told { get; set; }

    public static void Own(MethodBase original, string feature) => Owners[original] = feature;

    public static string FeatureOf(MethodBase? original) =>
        original != null && Owners.TryGetValue(original, out var f) ? f : FeatureMap.Core;

    /// <summary>False once the patch's feature failed: the body stands aside.</summary>
    public static bool Active(MethodBase? original) =>
        _states == null || !(FailedIds.ContainsKey(FeatureOf(original)) || FailedIds.ContainsKey(FeatureMap.Core));

    public static void Fail(MethodBase? original, Exception e)
    {
        var feature = FeatureOf(original);
        var states = States;
        if (states == null || states.State(feature) == FeatureState.Failed) { return; }
        var where = original == null ? "a patch" : $"{original.DeclaringType?.Name}.{original.Name}";
        states.Fail(feature, $"ProLeak's code in {where} threw {e.GetType().Name}: {e.Message}");
        Told?.Invoke($"{feature} turned off until the game restarts: ProLeak's code in {where} threw {e.GetType().Name}: {e.Message}", e);
    }
}
