using System;
using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The outline of a line through several points on flat ground, as one surface: its parts share
/// the two corners of each turn, so a see-through line is as light at its turns as along them.
/// </summary>
public static class Ribbon
{
    // How far a sharp turn's corner may reach from its point, in half widths.
    private const double MostReach = 2;
    private const double Same = 1e-3;

    /// <summary>
    /// The corners of the line, two for each point (its left, then its right), and the corners'
    /// numbers three by three for each triangle. Points on one spot count once. Both are empty when
    /// fewer than two are left.
    /// </summary>
    public static (IReadOnlyList<(float X, float Z)> Corners, IReadOnlyList<int> Triangles) Of(IReadOnlyList<(float X, float Z)> points, float width)
    {
        var line = new List<(float X, float Z)>();
        foreach (var p in points)
        {
            if (line.Count == 0 || Length(p.X - line[line.Count - 1].X, p.Z - line[line.Count - 1].Z) > Same) { line.Add(p); }
        }
        if (line.Count < 2) { return (Array.Empty<(float, float)>(), Array.Empty<int>()); }
        var corners = new List<(float X, float Z)>();
        var triangles = new List<int>();
        for (var i = 0; i < line.Count; i++)
        {
            var into = Side(line[Math.Max(i - 1, 0)], line[Math.Max(i, 1)]);
            var past = Side(line[Math.Min(i, line.Count - 2)], line[Math.Min(i + 1, line.Count - 1)]);
            var (x, z) = (into.X + past.X, into.Z + past.Z);
            var length = Length(x, z);
            // Straight back: the turn has no middle direction, and the line ends square.
            if (length < Same) { (x, z, length) = (into.X, into.Z, 1); }
            (x, z) = (x / length, z / length);
            var reach = width / 2 * Math.Min(MostReach, 1 / Math.Max(x * into.X + z * into.Z, 1 / MostReach));
            corners.Add((Convert.ToSingle(line[i].X + x * reach), Convert.ToSingle(line[i].Z + z * reach)));
            corners.Add((Convert.ToSingle(line[i].X - x * reach), Convert.ToSingle(line[i].Z - z * reach)));
            if (i == 0) { continue; }
            var at = i * 2;
            triangles.AddRange(new[] { at - 2, at, at - 1, at - 1, at, at + 1 });
        }
        return (corners, triangles);
    }

    /// <summary><paramref name="points"/> with more between them, so none is farther than <paramref name="most"/> from the next.</summary>
    public static IReadOnlyList<(float X, float Z)> Split(IReadOnlyList<(float X, float Z)> points, float most)
    {
        var all = new List<(float X, float Z)>();
        for (var i = 0; i < points.Count; i++)
        {
            if (i > 0)
            {
                var (from, to) = (points[i - 1], points[i]);
                var parts = Convert.ToInt32(Math.Ceiling(Length(to.X - from.X, to.Z - from.Z) / most));
                for (var p = 1; p < parts; p++)
                {
                    var share = Convert.ToSingle(p) / parts;
                    all.Add((from.X + (to.X - from.X) * share, from.Z + (to.Z - from.Z) * share));
                }
            }
            all.Add(points[i]);
        }
        return all;
    }

    // The direction a quarter turn left of the way from a to b.
    private static (double X, double Z) Side((float X, float Z) a, (float X, float Z) b)
    {
        double dx = b.X - a.X;
        double dz = b.Z - a.Z;
        var length = Length(dx, dz);
        return (-dz / length, dx / length);
    }

    private static double Length(double x, double z) => Math.Sqrt(x * x + z * z);
}
