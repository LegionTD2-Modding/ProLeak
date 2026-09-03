using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Recording;
using Assets.Api;
using Assets.Features.Core;
using Assets.Features.Hud;
using aag.Natives;
using aag.Natives.Lib.Properties;
using UnityEngine;

namespace ProLeak.Game.Recording;

/// <summary>
/// The board of a replay made again from the client's own state at a tick, after a jump. The
/// client's timelines hold what each unit is at any tick; its models (what is drawn) follow
/// only from the messages as they come, so after a jump they show what was there before it. Every
/// model is taken away, then each unit that exists at the tick is made again as the game makes a
/// unit it has just been sent (<c>UnitProperties.RestoreDefaults</c>, which makes its model and
/// shows it unless it is hidden), and its change checks run from its first values, so its buffs,
/// hiding and selection follow too. Monuments stay as they are: the game raises a monument's
/// statue again each time it loads one.
/// <para>
/// While a jump loads, the game does without its fades, its spare models and its tower filing
/// (<see cref="JumpBoard"/>): each tower it files as its model comes costs a line in its log and
/// three calls into the interface. The board is made over several frames, a share of the units
/// each, so the loading spinner keeps turning.
/// </para>
/// <para>
/// With <see cref="KeepUnchanged"/>, a unit shown before the jump keeps its model when it is
/// still the same unit at the point (its type, colour and building flag, alive and not hidden on
/// both sides): it is moved there and its change checks run from what it showed before, so only
/// what changed (its buffs, abilities, flags) moves.
/// </para>
/// </summary>
internal static class ClientBoard
{
    /// <summary>What the game does on its own while a jump loads.</summary>
    public static JumpBoard Jump { get; } = new();

    // The board being made again, a share of the units each frame.
    private static Rebuilding? _rebuild;

    private sealed class Rebuilding
    {
        public long At;
        public short Next;
        public int Made, Away, Failed;
    }

    /// <summary>The game's unit activation, model making and tower filing, stepped in front of once the game has started.</summary>
    public static void Patch(GameAssets.LatePatches late)
    {
        late.Prefix("playback.board.activate", "playback", typeof(ClientBoard), nameof(ActivatePrefix));
        late.Prefix("playback.board.make-model", "playback", typeof(ClientBoard), nameof(MakeModelPrefix));
        late.Prefix("playback.board.file-tower", "playback", typeof(ClientBoard), nameof(FileTowerPrefix));
    }

    // While a jump loads, a unit shows without fading in.
    [PatchBody]
    private static void ActivatePrefix(ref bool instant, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (!Jump.UnitsFadeIn) { instant = true; }
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // Between the models taken away and the board made again, the game makes no model: the board
    // makes it.
    [PatchBody]
    private static bool MakeModelPrefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return Jump.GameMakesModels; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // While the board is made, or waits to be, no tower is filed on its own: all are filed after.
    [PatchBody]
    private static bool FileTowerPrefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return Jump.GameFilesTowers; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    /// <summary>A jump began to load, or has loaded (or playback stopped).</summary>
    public static void Load(bool on)
    {
        Jump.Load(on);
        if (!on) { _rebuild = null; }
    }

    /// <summary>
    /// Every unit's model to take away (main thread), as the game does for a unit it is told to
    /// hide: one step each, for the jump to spread over frames ahead of what it sends.
    /// </summary>
    public static List<Action> Clear()
    {
        Jump.Clear();
        _rebuild = null;
        var steps = new List<Action>();
        for (short unit = 0; unit < Count(); unit++)
        {
            if (Snapshot.UnitProperties[unit] == null || CardEquips.MonumentUnits?.Contains(unit) == true) { continue; }
            var taken = unit;
            steps.Add(() => TakeAway(taken));
        }
        return steps;
    }

    /// <summary>
    /// Makes the board again from the units as they are at <paramref name="at"/> (main thread,
    /// the client cut back or sent up to there), for about <paramref name="budgetMillis"/> each
    /// call, then every player's change checks run. False until the last unit is made; then what
    /// it made (those of them whose model it kept), kept away and could not make.
    /// </summary>
    public static bool Rebuild(long at, double budgetMillis, out (int Made, int Away, int Failed) result)
    {
        result = default;
        if (_rebuild == null || _rebuild.At != at) { _rebuild = new Rebuilding { At = at }; }
        var r = _rebuild;
        var clock = Stopwatch.StartNew();
        Jump.Making = true;
        try
        {
            while (r.Next < Count() && clock.Elapsed.TotalMilliseconds < budgetMillis)
            {
                Unit(r, r.Next);
                r.Next++;
            }
        }
        finally { Jump.Making = false; }
        if (r.Next < Count()) { return false; }
        foreach (var player in Snapshot.PlayerProperties)
        {
            if (player == null) { continue; }
            try { ClientRewind.Check(player, fresh: false); }
            catch (Exception) { r.Failed++; }
        }
        result = (r.Made, r.Away, r.Failed);
        _rebuild = null;
        Jump.Made();
        return true;
    }

    private static void Unit(Rebuilding r, short unit)
    {
        var p = Snapshot.UnitProperties[unit];
        if (p == null || CardEquips.MonumentUnits?.Contains(unit) == true) { return; }
        try
        {
            if (!ClientRewind.ExistsAt(p.Active, r.At))
            {
                TakeAway(unit);
                r.Away++;
                return;
            }
            Make(unit, p, r.At);
            r.Failed += ClientRewind.Check(p, fresh: true) > 0 ? 1 : 0;
            r.Made++;
        }
        catch (Exception) { r.Failed++; }
    }

    private static int Count() => Math.Min(Math.Max(UnitApi.HighestIndex, 0), Snapshot.UnitProperties.Length);

    /// <summary>
    /// Up to <paramref name="most"/> units the game has fighting, or towers it holds in a build
    /// phase, and does not draw (<see cref="UnseenUnits"/>), each described: its number, type and
    /// owner, whether its container shows and it has a model, and its latest board keys (tick and
    /// whether on it).
    /// </summary>
    public static List<string> Unseen(int most)
    {
        var found = new List<string>();
        var lately = Snapshot.RenderTime - UnseenUnits.FightingWithin;
        for (short unit = 0; unit < Count() && found.Count < most; unit++)
        {
            var p = Snapshot.UnitProperties[unit];
            if (p == null || CardEquips.MonumentUnits?.Contains(unit) == true) { continue; }
            var flags = p.Flags.GetMostRecentValue();
            var state = World.GameWorld.UnitState(unit);
            var drawn = state?.Container != null && state.Container.activeInHierarchy;
            var modelled = state?.Model != null;
            var active = p.Active.GetMostRecentValue();
            var fighting = p.AttackTarget.GetMostRecentValue() >= 0 && p.AttackTarget.GetMostRecentValueTick() >= lately;
            var (hidden, dead) = ((flags & TargetFilter.Hidden) != 0, (flags & TargetFilter.Dead) != 0);
            var tower = !aag.Natives.Api.VisibilityApi.CachedIsBattlePhase && (flags & TargetFilter.Building) != 0;
            if (!UnseenUnits.Is(fighting, hidden, dead, drawn, modelled, active) && !UnseenUnits.Tower(tower, hidden, dead, drawn, modelled, active)) { continue; }
            var keys = p.Active.Keys;
            var tail = string.Join(" ", Enumerable.Range(Math.Max(0, keys.Count - 3), Math.Min(3, keys.Count)).Select(i => keys[i] + ":" + (p.Active.Values[i] ? "on" : "off")));
            found.Add($"{unit} {p.UnitType.GetMostRecentValue()} P{p.Owner.GetMostRecentValue()}: shown {drawn}, model {modelled}, on the board {active} ({tail})");
        }
        return found;
    }

    // As ForceHideUnit's scheduled work: out of the grid, model gone, container put away.
    private static void TakeAway(short unit)
    {
        Snapshot.Grid.Remove(unit);
        Snapshot.CachedActive[unit] = false;
        Forget(Snapshot.UnitProperties[unit]);
        if (World.GameWorld.UnitState(unit) is not { } state) { return; }
        Rendering.DestroyModel(state);
        state.Container.transform.position = Vector3.zero;
        state.Container.SetActive(false);
    }

    // The buffs and abilities the game keeps of a unit apart from its timelines, which its change
    // checks only ever add to from a fresh start.
    private static void Forget(UnitProperties p)
    {
        p.CosmeticBuffs.Clear();
        p.Kit.Clear();
    }

    // As a sync of a new unit: placed, in the grid, its properties for its type, its model made
    // and shown (or kept hidden), breathing or walking.
    private static void Make(short unit, UnitProperties p, long at)
    {
        var position = p.Position.GetPosition(at);
        var flags = p.Flags.GetMostRecentValue();
        Snapshot.Grid.Remove(unit);
        Snapshot.Grid.Add(position, unit);
        Snapshot.CachedPosition[unit] = position;
        Snapshot.CachedActive[unit] = true;
        if (World.GameWorld.UnitState(unit) is not { } state) { return; }
        state.Container.transform.position = EnvironmentApi.GetRenderPosition(position);
        state.Container.transform.rotation = p.Facing.GetMostRecentValue().GetRotation();
        // Shown again only by the game's own activation, which a hidden unit never gets.
        state.Container.SetActive(false);
        // What the change checks fill from the unit's state, emptied as for a unit just made: its
        // buffs count once each (the king upgrade bar counts them), its abilities are its own now.
        Forget(p);
        p.RestoreDefaults(p.Color.GetMostRecentValue(), p.UnitType.GetMostRecentValue(), (flags & TargetFilter.Building) != 0, forceRefresh: false);
        p.AnimationState.Set(p.Position.GetLastVelocity(at).Equals(aag.Natives.Lib.Primitives.Velocity.Zero) ? AnimationType.Breathe : AnimationType.Forward);
    }
}
