using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class SubMeshTests
{
    // A decal's quad, two triangles over vertices 40 to 43 of a scene's combined mesh.
    [Fact]
    public void AnObjectsTrianglesKeepOnlyTheVerticesTheyUseRenumbered()
    {
        var (vertices, triangles) = SubMesh.Of(new[] { 42, 40, 41, 42, 41, 43 });
        Assert.Equal(new[] { 42, 40, 41, 43 }, vertices);
        Assert.Equal(new[] { 0, 1, 2, 0, 2, 3 }, triangles);
    }

    [Fact]
    public void NoTrianglesMakeNoMesh()
    {
        var (vertices, triangles) = SubMesh.Of(System.Array.Empty<int>());
        Assert.Empty(vertices);
        Assert.Empty(triangles);
    }
}
