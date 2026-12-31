using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class RibbonTests
{
    private static double Area(IReadOnlyList<(float X, float Z)> c, IReadOnlyList<int> t) => Enumerable.Range(0, t.Count / 3).Sum(i =>
    {
        var (a, b, d) = (c[t[i * 3]], c[t[i * 3 + 1]], c[t[i * 3 + 2]]);
        return Math.Abs((b.X - a.X) * (d.Z - a.Z) - (d.X - a.X) * (b.Z - a.Z)) / 2.0;
    });

    [Fact]
    public void AStraightLineIsARectangle()
    {
        var (corners, triangles) = Ribbon.Of(new[] { (0f, 0f), (10f, 0f) }, 2f);
        Assert.Equal(new[] { (0f, 1f), (0f, -1f), (10f, 1f), (10f, -1f) }, corners);
        Assert.Equal(20, Area(corners, triangles), 3);
    }

    // The parts share the turn's corners, so the surface covers no spot twice: its area is exactly
    // the outline's.
    [Fact]
    public void ATurnSharesItsCornersAndCoversNoSpotTwice()
    {
        var (corners, triangles) = Ribbon.Of(new[] { (0f, 0f), (10f, 0f), (10f, 10f) }, 2f);
        Assert.Equal(6, corners.Count);
        Assert.Equal(12, triangles.Count);
        Assert.Equal((9f, 1f), corners[2]);
        Assert.Equal((11f, -1f), corners[3]);
        Assert.Equal(40, Area(corners, triangles), 3);
    }

    [Fact]
    public void ASplitLineKeepsItsPointsAndHasNoLongPart()
    {
        var points = new[] { (0f, 0f), (2.5f, 0f), (2.5f, 0.5f) };
        var all = Ribbon.Split(points, 1f);
        Assert.Equal(5, all.Count);
        Assert.All(points, p => Assert.Contains(p, all));
        Assert.All(all.Zip(all.Skip(1), (a, b) => Math.Max(Math.Abs(b.Item1 - a.Item1), Math.Abs(b.Item2 - a.Item2))), d => Assert.InRange(d, 0f, 1f));
        Assert.Empty(Ribbon.Split(Array.Empty<(float, float)>(), 1f));
    }

    [Fact]
    public void ASharpTurnStaysNearItsPoint()
    {
        foreach (var back in new[] { (0f, 0.1f), (0f, 0f) })
        {
            var (corners, _) = Ribbon.Of(new[] { (0f, 0f), (10f, 0f), back }, 1f);
            Assert.All(corners.Skip(2).Take(2), c => Assert.InRange(Math.Sqrt((c.X - 10) * (c.X - 10) + c.Z * c.Z), 0.4, 1.01));
        }
    }

    [Fact]
    public void PointsOnOneSpotCountOnceAndOneSpotIsNoLine()
    {
        Assert.Equal(4, Ribbon.Of(new[] { (1f, 1f), (1f, 1f), (3f, 1f), (3f, 1f) }, 1f).Corners.Count);
        Assert.Empty(Ribbon.Of(new[] { (1f, 1f), (1f, 1f) }, 1f).Corners);
        Assert.Empty(Ribbon.Of(Array.Empty<(float, float)>(), 1f).Triangles);
    }
}
