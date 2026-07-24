using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// Where a click on a player's name points the camera in a build phase: the middle of the fighters
/// on the player's lane, each where the scoreboard's grid (Tab) places it, or the lane's own middle
/// without any. The towers' positions in the game's snapshot can stand elsewhere while a replay
/// plays a build phase; the grid is where the lane shows them.
/// </summary>
public static class LaneFocus
{
    /// <summary>A grid cell is half a map unit.</summary>
    public const float CellsPerUnit = 2f;

    /// <summary>
    /// The middle of <paramref name="places"/> (map units from the lane's bottom-left corner at
    /// <paramref name="left"/>, <paramref name="near"/>), or null without any.
    /// </summary>
    public static (float X, float Z)? Middle(float left, float near, IEnumerable<(float X, float Z)> places)
    {
        var all = places.ToList();
        if (all.Count == 0) { return null; }
        return (left + all.Average(p => p.X), near + all.Average(p => p.Z));
    }

    /// <summary>A grid cell's place in map units from the lane's bottom-left corner.</summary>
    public static (float X, float Z) Cell(int x, int y) => (x / CellsPerUnit, y / CellsPerUnit);

    /// <summary>
    /// The grid cell of a point <paramref name="x"/>, <paramref name="z"/> map units from the lane's
    /// bottom-left corner, as the game files a tower on its scoreboard (rounded to the nearest).
    /// </summary>
    public static (int X, int Y) CellOf(float x, float z) =>
        (System.Convert.ToInt32(System.Math.Round(CellsPerUnit * x)), System.Convert.ToInt32(System.Math.Round(CellsPerUnit * z)));
}
