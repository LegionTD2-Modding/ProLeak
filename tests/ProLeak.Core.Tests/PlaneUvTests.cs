using System.Linq;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaneUvTests
{
    [Fact]
    public void AQuadsCornersMapToItsTextureCorners()
    {
        // A quad 10 wide and 20 deep, its texture turned a quarter and flipped.
        var uv = PlaneUv.Fit(new[] { (0f, 0f, 1f, 0f), (10f, 0f, 1f, 1f), (10f, 20f, 0f, 1f), (0f, 20f, 0f, 0f) })!;
        Assert.Equal((1f, 0f), uv.At(0, 0));
        Assert.Equal((0.5f, 0.5f), uv.At(5, 10));
        Assert.Equal((-0.05f, 0.1f), uv.Along(1, 1));
    }

    [Fact]
    public void PointsOnOneLineFitNothing() =>
        Assert.Null(PlaneUv.Fit(Enumerable.Range(0, 4).Select(i => (i * 1f, i * 2f, 0f, 0f)).ToList()));

    [Fact]
    public void TheTextureFollowsAWorldPointThroughThePlanesMaps()
    {
        var uv = PlaneUv.Fit(new[] { (0f, 0f, 1f, 0f), (10f, 0f, 1f, 1f), (10f, 20f, 0f, 1f), (0f, 20f, 0f, 0f) })!;
        // Plane a is twice the world's z, plane b the world's x less 5.
        var (u, v) = uv.Of(new[] { 0f, 0f, 2f, 0f }, new[] { 1f, 0f, 0f, -5f });
        Assert.Equal(new[] { -0.05f, 0f, 0f, 1.25f }, u);
        Assert.Equal(new[] { 0f, 0f, 0.2f, 0f }, v);
        Assert.Equal(uv.At(2f * 2.5f, 15f - 5f), (u[0] * 15f + u[2] * 2.5f + u[3], v[0] * 15f + v[2] * 2.5f + v[3]));
    }
}
