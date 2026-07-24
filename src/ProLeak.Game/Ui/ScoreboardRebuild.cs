using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Hud;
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
    private static readonly List<float> Due = new();

    /// <summary>A jump landed: the grid is filed again after each of these many seconds (the game shows and hides models a little later).</summary>
    public static void After(params float[] seconds)
    {
        foreach (var s in seconds) { Due.Add(Time.unscaledTime + s); }
    }

    /// <summary>Each frame while watching.</summary>
    public static void Tick()
    {
        if (Due.Count == 0 || Due.All(t => t > Time.unscaledTime)) { return; }
        Due.RemoveAll(t => t <= Time.unscaledTime);
        Rebuild();
    }

    /// <summary>The game is no longer watched.</summary>
    public static void End() => Due.Clear();

    private static void Rebuild()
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
        foreach (var player in playing) { Scoreboard.GetGridData(player).Clear(); }
        foreach (var (unit, owner, type, at) in towers)
        {
            if (at == Point.Zero || Area(owner, at) is not { } area) { continue; }
            var (x, y) = LaneFocus.CellOf(at.x - area.BottomLeft.x, at.z - area.BottomLeft.z);
            HudApi.SetScoreboardGridIcon(owner, x, y, CosmeticInfo.GetCosmeticInfo(type).Icon);
            HudApi.SetScoreboardGridUnitId(owner, x, y, unit, type);
        }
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
