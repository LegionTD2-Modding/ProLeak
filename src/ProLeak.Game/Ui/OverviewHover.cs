using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Hud;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// What a watched game shows over a player's lane while the mouse rests on their name: their
/// fighters as the scoreboard's grid (Tab) shows them, each laid on its square of the lane
/// (<see cref="GroundOverlay"/>).
/// </summary>
internal static class OverviewHover
{
    // A fighter stands on two by two grid cells, centred on its place.
    private const float CellsPerUnit = 2f;
    private const float HalfFighter = 0.5f;

    /// <summary>
    /// The player's fighters, each on its square of the lane, as ground items, with
    /// <paramref name="bars"/> each hiding the game's bars over its unit (FighterBars), with
    /// <paramref name="types"/> its attack and armor types against the wave in place of its icon
    /// (TypeMarks; Ctrl held), else the legion spells placed on it at its top right, larger with
    /// <paramref name="grown"/> (the mouse on the player's legion). In a
    /// replay's build phase, a player of the team the recording never saw shows the fighters they
    /// set out for the coming wave (PlannedBuilds), without bars. With <paramref name="ground"/>,
    /// the icons lie on the ground under the units (GroundLayers).
    /// </summary>
    public static IEnumerable<object?> Fighters(ushort player, bool bars)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        if (lane.Width <= 0f) { yield break; }
        if (HudApi.HudTheme != "day" && PlannedBuilds.For(player, HudApi.GetWaveNumber()) is { } plan)
        {
            foreach (var (px, py, type) in plan)
            {
                var icon = Icon(type);
                if (icon.Length == 0) { continue; }
                yield return GroundOverlay.At("fighter", lane.BottomLeft.x + px, lane.BottomLeft.z + py, 2f * HalfFighter, 2f * HalfFighter,
                    new Dictionary<string, object?> { ["image"] = icon });
            }
            yield break;
        }
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            if (string.IsNullOrEmpty(kv.Value.Image)) { continue; }
            var x = lane.BottomLeft.x + kv.Key.x / CellsPerUnit;
            var z = lane.BottomLeft.z + kv.Key.y / CellsPerUnit;
            var data = new Dictionary<string, object?> { ["image"] = kv.Value.Image };
            if (bars) { data["unit"] = kv.Value.UnitId; }
            yield return GroundOverlay.At("fighter", x, z, 2f * HalfFighter, 2f * HalfFighter, data);
        }
    }

    // A unit type's icon as the HUD shows it, or nothing for a type the game does not know.
    private static string Icon(string type)
    {
        try { return aag.Natives.Lib.Misc.CosmeticInfo.GetCosmeticInfo(type).HudIcon ?? ""; }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException) { return ""; }
    }
}
