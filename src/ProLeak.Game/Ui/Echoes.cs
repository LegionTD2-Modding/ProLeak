using System;
using System.Collections.Generic;
using System.Reflection;
using Assets.Api;
using ProLeak.Game.GameAssets;
using PopcornFX;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// Echoes: when the fog takes the other team's units at the end of a fight, a still copy of each
/// stays where it stood, as it looked then (its model, pose and the effects on it), until the next
/// fight brings the units back. The copies are pictures only: nothing selects, targets or hovers
/// them. Main thread.
/// </summary>
internal static class Echoes
{
    private static readonly List<GameObject> Shown = new();
    private static bool _fighting;

    /// <summary>Whether echoes are made; turning them off removes those shown.</summary>
    public static bool On { get; private set; }

    public static void Show(bool on)
    {
        On = on;
        if (!on) { Clear(); }
    }

    /// <summary>The game's force-hide of a unit, stepped in front of once the game has started.</summary>
    public static void Patch(LatePatches late) => late.Prefix("echo.force-hide", "echoes", typeof(Echoes), nameof(Prefix));

    [PatchBody]
    private static void Prefix(short unit, long tick, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (!On || ClientApi.IsSpectator() || !ValidationApi.UnitExists(unit)) { return; }
            var owner = Snapshot.UnitProperties[unit].Owner.Get();
            if (!PlayerApi.IsPlayerEnemy(owner, ClientApi.GetLocalPlayer())) { return; }
            // The copy is taken as the hide lands: the unit as it stood when the fight ended.
            Snapshot.Actions.AddActionExplicitTick(tick, () => Copy(unit));
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
        }
    }

    private static void Copy(short unit)
    {
        if (!On || !ValidationApi.UnitExists(unit) || World.GameWorld.UnitObject(unit)?.Container is not { } container) { return; }
        var copy = UnityEngine.Object.Instantiate(container, container.transform.position, container.transform.rotation);
        copy.name = "ProLeak echo " + unit.ToString(System.Globalization.CultureInfo.InvariantCulture);
        copy.transform.localScale = container.transform.lossyScale;
        foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
        {
            // The game's own scripts would drive the copy as the unit: only effects stay alive.
            if (behaviour is not PKFxEmitter) { UnityEngine.Object.Destroy(behaviour); }
        }
        foreach (var collider in copy.GetComponentsInChildren<Collider>(includeInactive: true)) { UnityEngine.Object.Destroy(collider); }
        // A stopped animator keeps the pose it had.
        foreach (var b in copy.GetComponentsInChildren<Behaviour>(includeInactive: true))
        {
            if (b.GetType().Name == "Animator") { b.enabled = false; }
        }
        copy.SetActive(true);
        Shown.Add(copy);
    }

    /// <summary>
    /// Each frame once the game has started: the models go when the game is left, and come back
    /// with it. Before that the HUD is left alone: reading it runs static constructors that need
    /// what the game has not loaded yet, and breaks them for good.
    /// </summary>
    public static void Tick(bool started)
    {
        if (!started) { return; }
        var fighting = HudApi.CurrentView == "game" && VisibilityApi.CachedIsBattlePhase;
        if (HudApi.CurrentView != "game" || (fighting && !_fighting)) { Clear(); }
        _fighting = fighting;
    }

    private static void Clear()
    {
        foreach (var copy in Shown)
        {
            if (copy != null) { UnityEngine.Object.Destroy(copy); }
        }
        Shown.Clear();
    }
}
