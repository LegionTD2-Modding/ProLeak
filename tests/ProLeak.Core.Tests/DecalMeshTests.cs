using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class DecalMeshTests
{
    [Fact]
    public void ADecalOutsideABatchIsDrawnWithItsOwnMesh() =>
        Assert.Equal(DecalMeshSource.Shared, DecalMesh.Source(batched: false, readable: true, subMeshIndex: 0, subMeshCount: 1));

    // The 2v2 map batches its statics as the scene loads: the combined mesh can be read.
    [Fact]
    public void ADecalOfABatchMadeAsTheSceneLoadsIsCopiedFromItsSubMesh() =>
        Assert.Equal(DecalMeshSource.SubMesh, DecalMesh.Source(batched: true, readable: true, subMeshIndex: 42, subMeshCount: 191));

    // The 4v4 map's batches are baked into the build: their combined meshes cannot be read, and
    // seven of its eight lane decals are in them.
    [Theory]
    [InlineData(false, 42, 191)]
    [InlineData(true, 191, 191)]
    [InlineData(true, -1, 191)]
    public void ADecalWhoseSubMeshCannotBeReadIsDrawnAsThePlaneItIs(bool readable, int index, int count) =>
        Assert.Equal(DecalMeshSource.Plane, DecalMesh.Source(batched: true, readable, index, count));
}
