using System.Collections.Generic;
using Assets.Features.Hud;
using aag.Natives.Api;
using ProLeak.Core.World;

namespace ProLeak.Game.World;

/// <summary>
/// A player's fighters as the game's scoreboard (Tab) shows them, read from the game's own grid
/// (<see cref="Scoreboard.GetGridData"/>): for another team, the fighters their last fight started
/// with, those that fell in it included; for your own team, the build as it stands. Each cell is
/// half a map unit of the player's lane. Main thread.
/// </summary>
internal static class TabBuild
{
    private const float CellsPerUnit = 2f;

    /// <summary>
    /// The player's Tab fighters as JSON rows (<c>unit</c>, <c>type</c>, <c>x</c>, <c>z</c>,
    /// <c>placed_at</c>). Before the game has started nothing of the HUD is read: its static
    /// constructor needs what the game has not loaded yet, and would break for good.
    /// </summary>
    public static string Json(ushort player, bool started)
    {
        if (!started) { return "[]"; }
        var lane = SquareApi.GetRegion("Lane" + player.ToString(System.Globalization.CultureInfo.InvariantCulture)).Area;
        var rows = new List<object?>();
        if (lane.Width <= 0f) { return ProLeak.Core.Text.Json.Write(rows); }
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            if (string.IsNullOrEmpty(kv.Value.UnitType)) { continue; }
            rows.Add(new Dictionary<string, object?>
            {
                ["unit"] = kv.Value.UnitId,
                ["type"] = kv.Value.UnitType,
                ["x"] = lane.BottomLeft.x + kv.Key.x / CellsPerUnit,
                ["z"] = lane.BottomLeft.z + kv.Key.y / CellsPerUnit,
                ["placed_at"] = kv.Value.PlacedAt,
            });
        }
        return ProLeak.Core.Text.Json.Write(rows);
    }

    /// <summary>The player's Tab fighters as build spots: type and tile centre.</summary>
    public static IReadOnlyList<BuildSpot> Spots(ushort player, bool started)
    {
        var spots = new List<BuildSpot>();
        if (!started) { return spots; }
        var lane = SquareApi.GetRegion("Lane" + player.ToString(System.Globalization.CultureInfo.InvariantCulture)).Area;
        if (lane.Width <= 0f) { return spots; }
        foreach (var kv in Scoreboard.GetGridData(player))
        {
            if (string.IsNullOrEmpty(kv.Value.UnitType)) { continue; }
            spots.Add(new BuildSpot
            {
                Type = kv.Value.UnitType, X = lane.BottomLeft.x + kv.Key.x / CellsPerUnit, Z = lane.BottomLeft.z + kv.Key.y / CellsPerUnit,
            });
        }
        return spots;
    }
}
