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
}
