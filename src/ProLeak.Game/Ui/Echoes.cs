using System;
using System.Collections.Generic;
using Assets.Api;
using Assets.Features.Core;
using ProLeak.Core.World;
using PopcornFX;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// Echoes: through each build phase the other team's last build stays in view on the map, as the
/// scoreboard shows it under Tab (<see cref="LastBuild"/>): a model of each fighter the last fight
/// started with, on the spot it was built on and facing its way, those that fell in the fight
/// included. The models are the game's own preview models (as the build aimer and the Codex show
/// a unit type), made when the fight is over and gone when the next one starts; the fighters
/// themselves stand hidden in the fog, their models never switched on. They are pictures only:
/// nothing selects, targets or hovers them. Main thread.
/// </summary>
internal static class Echoes
{
    private static readonly LastBuild Build = new();
    // Each fighter of the build's facing, from its sync.
    private static readonly Dictionary<short, GameObject> Copies = new();
    // The models shown, by the fighter they stand for.
    private static readonly List<Material> Materials = new();
    // The models went with the game's view; they come back with it.
    private static readonly HashSet<short> Waiting = new();
    private static bool _hooked;
    private static bool _over;
    private static bool _failedOnce;

    /// <summary>What went wrong showing the build, once a session.</summary>
    public static event Action<string>? Problem;

    /// <summary>As each fight ends: the build taken and the models shown.</summary>
    public static event Action<string>? Noted;

    /// <summary>Whether echoes are made; turning them off removes those shown.</summary>
    public static bool On { get; private set; }

    public static void Show(bool on)
    {
        On = on;
        if (!on) { Clear(); }
    }

    // The game's own events the scoreboard builds its Tab view from (Scoreboard).
    private static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        ReceiveServerMessages.OnForceSyncUnit += Synced;
        EnvironmentApi.OnSetLightingTheme += theme =>
        {
            if (theme == "day") { FightStarts(); }
            else if (theme == "night") { FightOver(); }
        };
    }

    private static void FightStarts()
    {
        Clear();
        Build.FightStarted();
    }

    private static void FightOver()
    {
        if (On && !ClientApi.IsSpectator()) { Noted?.Invoke($"last build {Build.Units.Count} fighters, {Copies.Count} copied, {Waiting.Count} not shown yet"); }
        _over = true;
        foreach (var copy in Copies.Values)
        {
            if (copy != null) { copy.SetActive(On); }
        }
    }

    // One of the fighters the scoreboard's Tab view takes: a fighter of a playing enemy, neither
    // summoned nor unselectable nor passive.
    private static void Synced(ForceSyncUnitMessage sync)
    {
        try
        {
            if (!On || ClientApi.IsSpectator() || !ValidationApi.UnitExists(sync.unit)) { return; }
            var owner = sync.owner;
            if (!PlayerApi.GetPlayingPlayers().Contains(owner) || !PlayerApi.GetEnemiesOfPlayer(ClientApi.GetLocalPlayer()).Contains(owner)) { return; }
            if ((Snapshot.UnitProperties[sync.unit].Flags.Get() & (TargetFilter.Summoned | TargetFilter.Unselectable)) != 0) { return; }
            if (MapApi.Get("units", sync.unitType, "categoryclass") == "editor_category_passive") { return; }
            if (!Build.Synced(sync.unit, sync.unitType, sync.creationPosition.x, sync.creationPosition.z, sync.tick)) { return; }
            if (Copies.TryGetValue(sync.unit, out var was) && was != null) { UnityEngine.Object.Destroy(was); }
            Copies.Remove(sync.unit);
            Waiting.Add(sync.unit);
        }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            if (_failedOnce) { return; }
            _failedOnce = true;
            Problem?.Invoke(e.GetBaseException().Message);
        }
    }

    // A copy of the fighter's model on its build spot, as it stands there now, hidden until the
    // fight is over.
    private static bool Copy(LastBuild.Placed placed)
    {
        if (!ValidationApi.UnitExists(placed.Unit) || World.GameWorld.UnitObject(placed.Unit)?.Container is not { } container) { return false; }
        var at = new Vector3(placed.X, container.transform.position.y, placed.Z);
        var copy = UnityEngine.Object.Instantiate(container, at, container.transform.rotation);
        copy.SetActive(false);
        copy.name = "ProLeak echo " + placed.Unit.ToString(System.Globalization.CultureInfo.InvariantCulture);
        copy.transform.localScale = container.transform.lossyScale;
        foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
        {
            // The game's own scripts would drive the copy as the unit: only effects stay alive.
            if (behaviour is not PKFxEmitter) { UnityEngine.Object.Destroy(behaviour); }
        }
        foreach (var collider in copy.GetComponentsInChildren<Collider>(includeInactive: true)) { UnityEngine.Object.Destroy(collider); }
        foreach (var renderer in copy.GetComponentsInChildren<Renderer>(includeInactive: true))
        {
            var own = renderer.sharedMaterials;
            for (var i = 0; i < own.Length; i++)
            {
                if (own[i] == null) { continue; }
                own[i] = new Material(own[i]);
                Materials.Add(own[i]);
            }
            renderer.sharedMaterials = own;
        }
        // A stopped animator keeps the pose it had.
        foreach (var b in copy.GetComponentsInChildren<Behaviour>(includeInactive: true))
        {
            if (b.GetType().Name == "Animator") { b.enabled = false; }
        }
        Copies[placed.Unit] = copy;
        if (_over) { copy.SetActive(On); }
        return true;
    }

    /// <summary>
    /// Each frame once the game has started: the models go when the game is left, and come back
    /// with it. Before that the HUD is left alone: reading it runs static constructors that need
    /// what the game has not loaded yet, and breaks them for good.
    /// </summary>
    public static void Tick(bool started)
    {
        if (!started) { return; }
        Hook();
        if (HudApi.CurrentView != "game")
        {
            if (Copies.Count > 0 || Waiting.Count > 0) { Clear(); }
            return;
        }
        if (Waiting.Count == 0) { return; }
        foreach (var placed in Build.Units)
        {
            if (Waiting.Contains(placed.Unit) && Copy(placed)) { Waiting.Remove(placed.Unit); }
        }
    }

    private static void Clear()
    {
        foreach (var copy in Copies.Values)
        {
            if (copy != null) { UnityEngine.Object.Destroy(copy); }
        }
        Copies.Clear();
        foreach (var material in Materials)
        {
            if (material != null) { UnityEngine.Object.Destroy(material); }
        }
        Materials.Clear();
        Waiting.Clear();
        _over = false;
    }
}
