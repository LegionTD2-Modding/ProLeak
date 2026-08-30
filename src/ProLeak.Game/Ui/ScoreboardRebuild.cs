using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Hud;
using Coherent.UIGT;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// The game's scoreboard grid (the towers on each lane, which Tab, the boards and the ground icons
/// read) filed again after a replay jumps. The game files a player's own team as tower models come
/// and go and the other team only as a fight starts, so after a jump both kept what stood before
/// it until the next fight. Each player's grid is emptied and every tower standing then filed where
/// the game files it: a tower shown, or one hidden for a fight whose fighter is out. The game shows
/// and hides models over several frames, so the towers are filed again until they settle
/// (<see cref="RefileWatch"/>); until then the replay counts as loading. Main thread.
/// </summary>
internal static class ScoreboardRebuild
{
    private static readonly RefileWatch Watch = new();

    /// <summary>A jump landed: the towers are filed again until they settle.</summary>
    public static void Begin() => Watch.Begin(Time.unscaledTime);

    /// <summary>The towers of a jump are still being filed.</summary>
    public static bool Settling => Watch.Active;

    /// <summary>Told once the towers settle, or why not.</summary>
    public static event Action<string>? Settled;

    /// <summary>Each frame while watching.</summary>
    public static void Tick()
    {
        var now = Time.unscaledTime;
        if (!Watch.Due(now)) { return; }
        Watch.Read(now, Rebuild());
        if (Watch.Active) { return; }
        KingStacks();
        Settled?.Invoke(Watch.GaveUp ? $"the towers still changed after {RefileWatch.MostSeconds} s" : "towers settled");
    }

    // The king upgrade bars count each upgrade the research messages tell, on top of what they
    // showed: a jump that tells them again overfills them. They are counted again from the kings'
    // buffs, as the game's own recount does (Researches, a second of game time after mercenaries
    // arrive, which a jump that lands paused does not reach). A jump can also leave a king's
    // cosmetic buffs (what both recounts read) off its buff list, so they are matched to it first.
    private static void KingStacks()
    {
        var left = HudApi.GetHudSourceUnit(HudSection.LeftKing);
        var right = HudApi.GetHudSourceUnit(HudSection.RightKing);
        if (left == -1 || right == -1) { return; }
        MatchCosmeticBuffs(left);
        MatchCosmeticBuffs(right);
        if (UnitPanels.HudView is not { } view) { return; }
        // The game keeps one count for each king and adds to it in place.
        Recount(Researches.LastLeftKingStacks, left);
        Recount(Researches.LastRightKingStacks, right);
        view.TriggerEvent("refreshKingUpgrades", Researches.LastLeftKingStacks, Researches.LastRightKingStacks);
    }

    private static void MatchCosmeticBuffs(short unit)
    {
        var buffs = Snapshot.UnitProperties[unit].CosmeticBuffs;
        var have = buffs.Values.ToDictionary(b => b, buffs.GetCount, StringComparer.Ordinal);
        foreach (var (buff, change) in BuffMatch.Of(have, Snapshot.UnitProperties[unit].ExtraBuffs.Get()))
        {
            for (var i = 0; i < change; i++) { buffs.Add(buff); }
            for (var i = 0; i > change; i--) { buffs.Remove(buff); }
        }
    }

    private static void Recount(Researches.KingUpgradeStacks? stacks, short king)
    {
        if (stacks == null) { return; }
        var buffs = Snapshot.UnitProperties[king].CosmeticBuffs;
        stacks.attack = buffs.GetCount("king_upgraded_attack_buff_id");
        stacks.regen = buffs.GetCount("king_upgraded_regen_buff_id");
        stacks.spell = buffs.GetCount("king_upgraded_spell_buff_id");
    }

    /// <summary>The game is no longer watched.</summary>
    public static void End() => Watch.End();

    // Files every tower again; the towers filed, as text that changes when they do.
    private static string Rebuild()
    {
        var playing = PlayerApi.GetPlayingPlayers().ToList();
        var towers = new List<(short Unit, ushort Owner, string Type, Point At)>();
        var props = Snapshot.UnitProperties;
        for (short i = 0; i < props.Length; i++)
        {
            var p = props[i];
            if (p == null) { continue; }
            var type = p.UnitType.Get() ?? "";
            var flags = p.Flags.Get();
            if (type.Length == 0 || !playing.Contains(p.Owner) || (flags & TargetFilter.Building) == 0 || (flags & TargetFilter.Dead) != 0) { continue; }
            if (GameWorld.UnitObject(i) == null && GameWorld.FighterOf(i) < 0) { continue; }
            string kind = MapApi.Get("units", type, "unitclass");
            if (kind != "ai_fighter") { continue; }
            towers.Add((i, p.Owner, type, Snapshot.Grid[i]));
        }
        var filed = string.Join(";", towers.Select(t => t.Unit + ":" + t.Type));
        foreach (var player in playing) { Scoreboard.GetGridData(player).Clear(); }
        foreach (var (unit, owner, type, at) in towers)
        {
            if (at == Point.Zero || Area(owner, at) is not { } area) { continue; }
            var (x, y) = LaneFocus.CellOf(at.x - area.BottomLeft.x, at.z - area.BottomLeft.z);
            HudApi.SetScoreboardGridIcon(owner, x, y, CosmeticInfo.GetCosmeticInfo(type).Icon);
            HudApi.SetScoreboardGridUnitId(owner, x, y, unit, type);
        }
        return filed;
    }

    // The region a player's tower is filed from: their lane, else the middle they share with their lane partner.
    private static Rectangle? Area(ushort owner, Point at)
    {
        var lane = SquareApi.GetRegion("Lane" + owner).Area;
        if (lane.ContainsPoint(at)) { return lane; }
        var mid = owner switch { 1 or 2 => "Mid12", 3 or 4 => "Mid34", 5 or 6 => "Mid56", 7 or 8 => "Mid78", _ => "" };
        if (mid.Length == 0) { return null; }
        var middle = SquareApi.GetRegion(mid).Area;
        return middle.ContainsPoint(at) ? middle : null;
    }
}
