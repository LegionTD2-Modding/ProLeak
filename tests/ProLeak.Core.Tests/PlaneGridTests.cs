using System.Linq;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaneGridTests
{
    [Fact]
    public void TheGridCoversTheRectangleWithTwoTrianglesAQuad()
    {
        var (points, triangles) = PlaneGrid.Of(-5f, 5f, -10f, 10f, columns: 2, rows: 1);
        Assert.Equal(6, points.Count);
        Assert.Equal((-5f, -10f), points[0]);
        Assert.Equal((0f, -10f), points[1]);
        Assert.Equal((5f, 10f), points[5]);
        Assert.Equal(12, triangles.Length);
        Assert.All(triangles, i => Assert.InRange(i, 0, points.Count - 1));
        // Each quad's two triangles share its diagonal and turn the same way.
        Assert.Equal(new[] { 0, 3, 1, 1, 3, 4 }, triangles.Take(6));
    }

    [Fact]
    public void ARectangleWithNoQuadGivesNoGrid()
    {
        var (points, triangles) = PlaneGrid.Of(0f, 1f, 0f, 1f, columns: 0, rows: 4);
        Assert.Empty(points);
        Assert.Empty(triangles);
    }
}
