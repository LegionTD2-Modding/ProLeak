using System;
using System.Collections.Generic;
using Assets.Api;
using Assets.Features.Core;
using ProLeak.Core.World;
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
    private static readonly Dictionary<short, Quaternion> Facing = new();
    // The models shown, by the fighter they stand for.
    private static readonly Dictionary<short, GameObject> Models = new();
    private static bool _hooked;
    private static bool _over;
    // The models went with the game's view; they come back with it.
    private static bool _away;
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
        ReceiveServerMessages.OnForceSyncUnit += sync => Guard(() => Synced(sync));
        EnvironmentApi.OnSetLightingTheme += theme => Guard(() =>
        {
            if (theme == "day") { FightStarts(); }
            else if (theme == "night") { FightOver(); }
        });
    }

    private static void Guard(Action step)
    {
        try { step(); }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            if (_failedOnce) { return; }
            _failedOnce = true;
            Problem?.Invoke(e.GetBaseException().Message);
        }
    }

    private static void FightStarts()
    {
        Clear();
        _over = false;
        _away = false;
        Build.FightStarted();
        Facing.Clear();
    }

    private static void FightOver()
    {
        _over = true;
        if (!On || ClientApi.IsSpectator()) { return; }
        ShowBuild();
        Noted?.Invoke($"last build {Build.Units.Count} fighters, {Models.Count} shown");
    }

    // One of the fighters the scoreboard's Tab view takes: a fighter of a playing enemy, neither
    // summoned nor unselectable nor passive.
    private static void Synced(ForceSyncUnitMessage sync)
    {
        if (!On || ClientApi.IsSpectator() || !ValidationApi.UnitExists(sync.unit)) { return; }
        var owner = sync.owner;
        if (!PlayerApi.GetPlayingPlayers().Contains(owner) || !PlayerApi.GetEnemiesOfPlayer(ClientApi.GetLocalPlayer()).Contains(owner)) { return; }
        if ((Snapshot.UnitProperties[sync.unit].Flags.Get() & (TargetFilter.Summoned | TargetFilter.Unselectable)) != 0) { return; }
        if (MapApi.Get("units", sync.unitType, "categoryclass") == "editor_category_passive") { return; }
        if (Build.Synced(sync.unit, sync.unitType, sync.creationPosition.x, sync.creationPosition.z, sync.tick)) { Facing[sync.unit] = sync.facing.GetRotation(); }
    }

    // A model of each fighter of the build on its spot, as the build aimer shows one.
    private static void ShowBuild()
    {
        foreach (var placed in Build.Units)
        {
            if (Models.ContainsKey(placed.Unit)) { continue; }
            var spot = new Point(placed.X, placed.Z);
            var model = Rendering.CreatePreviewModel(placed.Type, spot, isCodexPreview: false, applyBuildEffects: false);
            if (model?.Container is not { } container) { continue; }
            container.name = "ProLeak echo " + placed.Unit.ToString(System.Globalization.CultureInfo.InvariantCulture);
            container.transform.position = EnvironmentApi.GetRenderPosition(spot);
            if (Facing.TryGetValue(placed.Unit, out var facing)) { container.transform.rotation = facing; }
            foreach (var collider in container.GetComponentsInChildren<Collider>(includeInactive: true)) { UnityEngine.Object.Destroy(collider); }
            // A preview model comes with the range circle and aura the build aimer shows: an echo
            // is no fighter being placed.
            if (container.transform.Find(PaneFloats.CursorExtras) is { } extras) { UnityEngine.Object.Destroy(extras.gameObject); }
            Models[placed.Unit] = container;
        }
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
            if (Models.Count > 0)
            {
                Clear();
                _away = true;
            }
            return;
        }
        if (!_away) { return; }
        _away = false;
        if (_over && On && !ClientApi.IsSpectator()) { Guard(ShowBuild); }
    }

    private static void Clear()
    {
        foreach (var model in Models.Values)
        {
            if (model == null) { continue; }
            Rendering.DestroyInstancedMaterials(model);
            UnityEngine.Object.Destroy(model);
        }
        Models.Clear();
    }
}
