using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class OpenSquaresTests
{
    // The server's points for an area: each square's centre, a unit apart.
    private static List<(float X, float Z)> Points(float left, float bottom, float right, float top)
    {
        var points = new List<(float X, float Z)>();
        for (var x = left + 0.5f; x < right; x++)
        {
            for (var z = bottom + 0.5f; z < top; z++) { points.Add((x, z)); }
        }
        return points;
    }

    private static bool NoMapArea(float x, float z) => false;

    [Fact]
    public void AnOpenedAreaIsOneRectangleAndClosingItLeavesNone()
    {
        var squares = new OpenSquares();
        squares.Apply(Points(18f, 52f, 27f, 63f), true, NoMapArea);
        Assert.Equal(new[] { (18f, 52f, 27f, 63f) }, squares.Rectangles());
        squares.Apply(Points(18f, 52f, 27f, 63f), false, NoMapArea);
        Assert.True(squares.IsEmpty);
        Assert.Empty(squares.Rectangles());
    }

    [Fact]
    public void SquaresInsideAMapBuildAreaGetNoRectangle()
    {
        var squares = new OpenSquares();
        // The lane (x 8 to 17, z 77.5 to 91.5) opened again: the map draws its grid.
        squares.Apply(Points(8f, 77.5f, 17f, 91.5f), true, (x, z) => x >= 8f && x <= 17f && z >= 77.5f && z <= 91.5f);
        Assert.Empty(squares.Rectangles());
        // An area across the lane's bottom edge keeps only its part outside.
        squares.Apply(Points(8f, 75.5f, 17f, 79.5f), true, (x, z) => x >= 8f && x <= 17f && z >= 77.5f && z <= 91.5f);
        Assert.Equal(new[] { (8f, 75.5f, 17f, 77.5f) }, squares.Rectangles());
    }

    [Fact]
    public void AnAreaWithASquareCutOutIsCoveredByAFewRectangles()
    {
        var squares = new OpenSquares();
        squares.Apply(Points(0f, 0f, 4f, 3f), true, NoMapArea);
        squares.Apply(new[] { (1.5f, 1.5f) }, false, NoMapArea);
        var rectangles = squares.Rectangles();
        Assert.Equal(new[] { (0f, 0f, 4f, 1f), (0f, 1f, 1f, 2f), (2f, 1f, 4f, 2f), (0f, 2f, 4f, 3f) }, rectangles);
        // Every opened square is covered once, and the closed one not at all.
        Assert.Equal(11f, rectangles.Sum(r => (r.Right - r.Left) * (r.Top - r.Bottom)));
    }

    [Fact]
    public void AreasOverlappingByHalfASquareJoinAndRowsWithAGapStaySeparate()
    {
        var squares = new OpenSquares();
        squares.Apply(Points(0f, 0f, 2f, 2f), true, NoMapArea);
        squares.Apply(Points(0f, 1.5f, 2f, 3.5f), true, NoMapArea);
        squares.Apply(Points(0f, 6f, 2f, 7f), true, NoMapArea);
        Assert.Equal(new[] { (0f, 0f, 2f, 3.5f), (0f, 6f, 2f, 7f) }, squares.Rectangles());
    }

    [Fact]
    public void ARectangleSplitsIntoBandsWhereItsFloorChangesHeight()
    {
        // Flat: one band at the floor's height.
        Assert.Equal(new[] { (18f, 47.5f, 27f, 62.5f, -0.25f) }, OpenSquares.Bands((18f, 47.5f, 27f, 62.5f), (_, _) => -0.25f));
        // The floor rises below z 51 and slopes up between x 26 and 27 on the rows below: each band
        // stands on its highest point.
        float Ground(float x, float z) => z < 51f ? (x > 26f ? 0.6f : 0.45f) : -0.25f;
        // The row across the step (z 50.5 to 51.5) takes the higher floor.
        Assert.Equal(new[] { (18f, 47.5f, 27f, 51.5f, 0.6f), (18f, 51.5f, 27f, 62.5f, -0.25f) },
            OpenSquares.Bands((18f, 47.5f, 27f, 62.5f), Ground));
    }
}
