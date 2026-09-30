using System;
using System.Collections.Generic;

namespace ProLeak.Core.GameAssets;

/// <summary>
/// The mesh of a lane shader's raised layer: a grid of quads over the rectangle the lane's decal
/// spans in its plane. A decal holds little more than its corners; the grid gives the layer's
/// shader points across the lane to move, so the surface it draws can stand higher in one place
/// than another.
/// </summary>
public static class PlaneGrid
{
    /// <summary>Quads along the decal's longer axis.</summary>
    public const int Along = 64;
    /// <summary>Quads across it.</summary>
    public const int Across = 32;

    /// <summary>
    /// The grid's points over [<paramref name="a0"/>, <paramref name="a1"/>] by
    /// [<paramref name="b0"/>, <paramref name="b1"/>] in the plane's two axes, row by row
    /// (<paramref name="columns"/> + 1 points a row along a), and its triangles, three point indices
    /// each, all wound alike. Empty with no quad either way.
    /// </summary>
    public static (IReadOnlyList<(float A, float B)> Points, int[] Triangles) Of(float a0, float a1, float b0, float b1, int columns, int rows)
    {
        if (columns < 1 || rows < 1) { return (Array.Empty<(float, float)>(), Array.Empty<int>()); }
        var points = new List<(float A, float B)>((columns + 1) * (rows + 1));
        for (var r = 0; r <= rows; r++)
        {
            for (var c = 0; c <= columns; c++)
            {
                points.Add((a0 + (a1 - a0) * c / columns, b0 + (b1 - b0) * r / rows));
            }
        }
        var triangles = new int[columns * rows * 6];
        var t = 0;
        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < columns; c++)
            {
                var at = r * (columns + 1) + c;
                var up = at + columns + 1;
                triangles[t++] = at;
                triangles[t++] = up;
                triangles[t++] = at + 1;
                triangles[t++] = at + 1;
                triangles[t++] = up;
                triangles[t++] = up + 1;
            }
        }
        return (points, triangles);
    }
}
