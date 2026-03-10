using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ProLeak.Game.GameAssets;

/// <summary>
/// Patches that wait for the game to start: patching a game method runs its class's static
/// initializer, and some (EnvironmentApi, the audio classes) load resources that do not exist at
/// startup. Each is installed once the game has started, and one that fails switches off only its
/// feature, with the reason.
/// </summary>
internal sealed class LatePatches
{
    private readonly List<(string Surface, string Feature, Type Owner, string Prefix)> _waiting = new();
    private readonly Func<string, MethodBase?> _resolve;
    private readonly Action<string> _warn;
    private bool _installed;

    /// <param name="resolve">The game method behind a surface entry (GameSurface.Method in the game).</param>
    public LatePatches(Func<string, MethodBase?> resolve, Action<string> warn)
    {
        _resolve = resolve;
        _warn = warn;
    }

    /// <summary>A prefix of <paramref name="owner"/> for the game method at <paramref name="surface"/>, installed once the game starts.</summary>
    public void Prefix(string surface, string feature, Type owner, string prefix)
    {
        _waiting.Add((surface, feature, owner, prefix));
        if (_installed) { Install(_waiting.Count - 1); }
    }

    /// <summary>The game has started: every waiting patch goes in through <paramref name="patch"/>.</summary>
    public void Install(Action<MethodBase, string, Type, string> patch)
    {
        if (_installed) { return; }
        _installed = true;
        _patch = patch;
        for (var i = 0; i < _waiting.Count; i++) { Install(i); }
    }

    /// <summary>The game's way in: a Harmony prefix (and finalizer) owned by its feature.</summary>
    public static Action<MethodBase, string, Type, string> WithHarmony(Harmony harmony) =>
        (method, feature, owner, prefix) => Patches.Install(harmony, method, feature, prefix: new HarmonyMethod(owner, prefix));

    private Action<MethodBase, string, Type, string>? _patch;

    private void Install(int i)
    {
        var (surface, feature, owner, prefix) = _waiting[i];
        try
        {
            if (_resolve(surface) is { } method) { _patch!(method, feature, owner, prefix); }
            else { _warn($"assets: the game has no {surface}; {feature} is off"); }
        }
        catch (Exception e) { _warn($"assets: {surface} could not be patched; {feature} is off: {e.GetBaseException().Message}"); }
    }
}
