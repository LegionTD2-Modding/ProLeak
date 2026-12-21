using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.World;

/// <summary>
/// The squares a server has made buildable for the local player outside the map's build areas
/// (MakeSquaresBuildable), kept as half squares, and the rectangles that cover them: one per run
/// of equal rows, so an open area is one rectangle and a wall cut out of it leaves a few.
/// </summary>
public sealed class OpenSquares
{
    // A half square (x, z) covers the map from (x / 2, z / 2) to (x / 2 + 0.5, z / 2 + 0.5).
    private readonly HashSet<(int X, int Z)> _halves = new();

    public bool IsEmpty => _halves.Count == 0;

    /// <summary>
    /// The server opens or closes the one-unit square centred on each point (the footprint the
    /// game gives each point). Opened half squares inside a map build area (<paramref name="mapArea"/>
    /// at their centre) are left out: the map has its own grid there.
    /// </summary>
    public void Apply(IEnumerable<(float X, float Z)> points, bool buildable, Func<float, float, bool> mapArea)
    {
        foreach (var (x, z) in points)
        {
            var ix = Convert.ToInt32(Math.Round(x * 2f)) - 1;
            var iz = Convert.ToInt32(Math.Round(z * 2f)) - 1;
            for (var dx = 0; dx < 2; dx++)
            {
                for (var dz = 0; dz < 2; dz++)
                {
                    var half = (ix + dx, iz + dz);
                    if (!buildable) { _halves.Remove(half); }
                    else if (!mapArea((half.Item1 + 0.5f) / 2f, (half.Item2 + 0.5f) / 2f)) { _halves.Add(half); }
                }
            }
        }
    }

    public void Clear() => _halves.Clear();

    /// <summary>
    /// The rectangles (left, bottom, right, top) covering every open half square: the runs of each
    /// row from the bottom up, a run joining the rectangle below when it spans the same columns.
    /// </summary>
    public IReadOnlyList<(float Left, float Bottom, float Right, float Top)> Rectangles()
    {
        var done = new List<(int X0, int X1, int Z0, int Z1)>();
        // The rectangles still growing, by their run: their first and last rows.
        var growing = new Dictionary<(int X0, int X1), (int Z0, int Z1)>();
        foreach (var row in _halves.GroupBy(h => h.Z).OrderBy(g => g.Key))
        {
            var runs = new List<(int X0, int X1)>();
            foreach (var x in row.Select(h => h.X).OrderBy(x => x))
            {
                if (runs.Count > 0 && runs[runs.Count - 1].X1 == x - 1) { runs[runs.Count - 1] = (runs[runs.Count - 1].X0, x); }
                else { runs.Add((x, x)); }
            }
            // A rectangle stops below the first row that does not repeat its run right above it.
            foreach (var kv in growing.ToList())
            {
                if (kv.Value.Z1 == row.Key - 1 && runs.Contains(kv.Key)) { continue; }
                done.Add((kv.Key.X0, kv.Key.X1, kv.Value.Z0, kv.Value.Z1));
                growing.Remove(kv.Key);
            }
            foreach (var run in runs) { growing[run] = growing.TryGetValue(run, out var rows) ? (rows.Z0, row.Key) : (row.Key, row.Key); }
        }
        done.AddRange(growing.Select(g => (g.Key.X0, g.Key.X1, g.Value.Z0, g.Value.Z1)));
        return done.OrderBy(r => r.Z0).ThenBy(r => r.X0)
            .Select(r => (r.X0 / 2f, r.Z0 / 2f, (r.X1 + 1) / 2f, (r.Z1 + 1) / 2f)).ToList();
    }
    // Rows whose ground lies within this height of a band's first row share its plane.
    private const float LevelTolerance = 0.02f;

    /// <summary>
    /// A rectangle cut into bands of whole rows (the last may be half a row) that stand on the
    /// same ground: one band where the floor is flat, more where it steps or slopes. Each row's
    /// height is the highest <paramref name="groundY"/> (x, z) at its middle and both ends, a
    /// quarter unit inside its bottom and top edges. A band's height is the highest of its rows,
    /// so its plane sits on the floor.
    /// </summary>
    public static IReadOnlyList<(float Left, float Bottom, float Right, float Top, float Y)> Bands(
        (float Left, float Bottom, float Right, float Top) r, Func<float, float, float> groundY)
    {
        var bands = new List<(float Left, float Bottom, float Right, float Top, float Y)>();
        float? first = null;
        var bottom = r.Bottom;
        var y = 0f;
        for (var z0 = r.Bottom; z0 < r.Top - 1e-4f; z0 += 1f)
        {
            var z1 = Math.Min(z0 + 1f, r.Top);
            var row = float.MinValue;
            foreach (var z in new[] { z0 + 0.25f, z1 - 0.25f })
            {
                foreach (var x in new[] { r.Left + 0.25f, (r.Left + r.Right) / 2f, r.Right - 0.25f }) { row = Math.Max(row, groundY(x, z)); }
            }
            if (first is { } level && Math.Abs(row - level) > LevelTolerance)
            {
                bands.Add((r.Left, bottom, r.Right, z0, y));
                first = null;
            }
            if (first == null)
            {
                first = row;
                bottom = z0;
                y = row;
            }
            y = Math.Max(y, row);
        }
        if (first != null) { bands.Add((r.Left, bottom, r.Right, r.Top, y)); }
        return bands;
    }
}
