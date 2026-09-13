using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Hud;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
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
    public static IEnumerable<object?> Fighters(ushort player, bool bars, bool types, bool grown = false, bool ground = false)
    {
        foreach (var item in Placed(player, bars, types, grown))
        {
            if (ground && item is Dictionary<string, object?> { } placed && placed.TryGetValue("data", out var d) && d is Dictionary<string, object?> data)
            {
                data["ground"] = true;
            }
            yield return item;
        }
    }

    /// <summary>The units standing on the player's lane under their fighters' icons: each tower, and the fighter it sends into a wave.</summary>
    public static IEnumerable<short> Units(ushort player)
    {
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            var tower = kv.Value.UnitId;
            if (!GameWorld.UnitSlot(tower)) { continue; }
            yield return tower;
            if (GameWorld.FighterOf(tower) is var fighter and >= 0) { yield return fighter; }
        }
    }

    private static IEnumerable<object?> Placed(ushort player, bool bars, bool types, bool grown)
    {
        var lane = SquareApi.GetRegion("Lane" + player).Area;
        if (lane.Width <= 0f) { yield break; }
        if (!WatchPhase.Fight && PlannedBuilds.For(player, HudApi.GetWaveNumber()) is { } plan)
        {
            // The towers the game still stands on the lane (from the last fight): a planned fighter
            // on a tower's square takes its legion spells, and its bars hide as the others' do.
            var standing = Scoreboard.GetGridData(player).Select(kv =>
            {
                var (cx, cz) = LaneFocus.Cell(kv.Key.x, kv.Key.y);
                return (X: cx, Z: cz, Unit: kv.Value.UnitId);
            }).ToList();
            foreach (var (px, py, type) in plan)
            {
                var icon = Icon(type);
                if (icon.Length == 0) { continue; }
                var planned = new Dictionary<string, object?> { ["image"] = icon };
                var unit = SquareMatch.On(px, py, standing);
                if (bars && GameWorld.UnitSlot(unit)) { planned["unit"] = unit; }
                if (types && TypeMarks.Of(type) is { } marks) { planned["types"] = marks; }
                else if (Spells(unit) is { Count: > 0 } spells)
                {
                    planned["spells"] = spells;
                    if (grown) { planned["grown"] = true; }
                }
                yield return GroundOverlay.At("fighter", lane.BottomLeft.x + px, lane.BottomLeft.z + py, 2f * HalfFighter, 2f * HalfFighter, planned);
            }
            yield break;
        }
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            if (string.IsNullOrEmpty(kv.Value.Image)) { continue; }
            var (cx, cz) = LaneFocus.Cell(kv.Key.x, kv.Key.y);
            var x = lane.BottomLeft.x + cx;
            var z = lane.BottomLeft.z + cz;
            var data = new Dictionary<string, object?> { ["image"] = kv.Value.Image };
            if (bars) { data["unit"] = kv.Value.UnitId; }
            if (types && TypeMarks.Of(kv.Value.UnitType) is { } marks) { data["types"] = marks; }
            else if (Spells(kv.Value.UnitId) is { Count: > 0 } spells)
            {
                data["spells"] = spells;
                if (grown) { data["grown"] = true; }
            }
            yield return GroundOverlay.At("fighter", x, z, 2f * HalfFighter, 2f * HalfFighter, data);
        }
    }

    // The icons of the legion spells placed on a unit, in the map's order.
    private static List<object?> Spells(short unit)
    {
        if (unit < 0 || unit >= Snapshot.UnitProperties.Length || Snapshot.UnitProperties[unit] == null) { return new List<object?>(); }
        var (abilities, buffs) = WatchHud.Carries(unit);
        return LegionSpells.On(abilities, buffs, WatchHud.FighterSpells()).Select(WatchHud.SpellIcon).Where(i => i.Length > 0).Distinct()
            .Select<string, object?>(i => i).ToList();
    }

    // A unit type's icon as the HUD shows it, or nothing for a type the game does not know.
    private static string Icon(string type)
    {
        try { return aag.Natives.Lib.Misc.CosmeticInfo.GetCosmeticInfo(type).HudIcon ?? ""; }
        catch (Exception e) when (e is ArgumentException || e is KeyNotFoundException || e is NullReferenceException) { return ""; }
    }
}
