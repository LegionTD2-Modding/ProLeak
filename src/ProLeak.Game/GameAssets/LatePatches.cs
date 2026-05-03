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
    private readonly List<(string What, Func<MethodBase?> Find, string Feature, Type Owner, string Prefix, string? Finalizer)> _waiting = new();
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
    public void Prefix(string surface, string feature, Type owner, string prefix) => Around(surface, feature, owner, prefix, null);

    /// <summary>
    /// A prefix and a finalizer of <paramref name="owner"/> for the game method at
    /// <paramref name="surface"/>: the finalizer runs after the method, even when it throws.
    /// </summary>
    public void Around(string surface, string feature, Type owner, string prefix, string? finalizer) =>
        Add(surface, () => _resolve(surface), feature, owner, prefix, finalizer);

    /// <summary>
    /// A prefix of <paramref name="owner"/> for the game method <paramref name="find"/> returns once
    /// the game has started (a handler the game subscribed to one of its events, say);
    /// <paramref name="what"/> names it in the warning when there is none.
    /// </summary>
    public void Found(string what, Func<MethodBase?> find, string feature, Type owner, string prefix) =>
        Add(what, find, feature, owner, prefix, null);

    private void Add(string what, Func<MethodBase?> find, string feature, Type owner, string prefix, string? finalizer)
    {
        _waiting.Add((what, find, feature, owner, prefix, finalizer));
        if (_installed) { Install(_waiting.Count - 1); }
    }

    /// <summary>The game has started: every waiting patch goes in through <paramref name="patch"/>.</summary>
    public void Install(Action<MethodBase, string, Type, string, string?> patch)
    {
        if (_installed) { return; }
        _installed = true;
        _patch = patch;
        for (var i = 0; i < _waiting.Count; i++) { Install(i); }
    }

    /// <summary>The game's way in: a Harmony prefix (and finalizer) owned by its feature.</summary>
    public static Action<MethodBase, string, Type, string, string?> WithHarmony(Harmony harmony) =>
        (method, feature, owner, prefix, finalizer) => Patches.Install(harmony, method, feature, prefix: new HarmonyMethod(owner, prefix),
            finalizer: finalizer == null ? null : new HarmonyMethod(owner, finalizer));

    private Action<MethodBase, string, Type, string, string?>? _patch;

    private void Install(int i)
    {
        var (what, find, feature, owner, prefix, finalizer) = _waiting[i];
        try
        {
            if (find() is { } method) { _patch!(method, feature, owner, prefix, finalizer); }
            else { _warn($"assets: the game has no {what}; {feature} is off"); }
        }
        catch (Exception e) { _warn($"assets: {what} could not be patched; {feature} is off: {e.GetBaseException().Message}"); }
    }
}
