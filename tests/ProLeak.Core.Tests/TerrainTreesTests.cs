using System.Linq;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class TerrainTreesTests
{
    private static TerrainTrees Three()
    {
        var trees = new TerrainTrees();
        trees.Reset(new[] { ("Fern_LOD", 16.3f, 0f, 96.8f, 10f), ("Pointy_Leaf_Shrub_LOD", 9.8f, 0f, 97f, 0f), ("Fern_LOD", 60f, 0f, 20f, 0f) });
        return trees;
    }

    [Fact]
    public void EachTreeIsNamedByItsKindAndItsPlaceInTheTerrainsList()
    {
        var trees = Three();
        Assert.Equal(new[] { "Terrain/Fern/0", "Terrain/Pointy_Leaf_Shrub/1", "Terrain/Fern/2" }, Enumerable.Range(0, trees.Count).Select(i => trees[i].Path));
        Assert.Equal(1, trees.IndexOf("Terrain/Pointy_Leaf_Shrub/1"));
        Assert.Null(trees.IndexOf("Terrain/Fern/1"));
        Assert.True(TerrainTrees.IsTree("Terrain/Fern/0"));
        Assert.False(TerrainTrees.IsTree("DoodadsV1/_CAVE1"));
    }

    [Fact]
    public void ANearQueryFindsTheTreesWithinItsRadius()
    {
        var trees = Three();
        Assert.Equal(new[] { 0, 1 }, trees.Near(12.5, 98.2, 5));
        Assert.Equal(new[] { 0, 1, 2 }, trees.Near(0, 0, double.PositiveInfinity));
    }

    [Fact]
    public void AHiddenTreeLeavesTheTerrainsListAndComesBackInItsPlace()
    {
        var trees = Three();
        Assert.True(trees.SetHidden("Terrain/Pointy_Leaf_Shrub/1", true));
        Assert.True(trees.AnyHidden);
        Assert.True(trees.Hidden(1));
        Assert.Equal(new[] { 0, 2 }, trees.Kept());
        Assert.False(trees.SetHidden("Terrain/Pointy_Leaf_Shrub/1", true));
        Assert.True(trees.SetHidden("Terrain/Pointy_Leaf_Shrub/1", false));
        Assert.False(trees.AnyHidden);
        Assert.Equal(new[] { 0, 1, 2 }, trees.Kept());
    }

    [Fact]
    public void AnUnknownPathHidesNothing()
    {
        var trees = Three();
        Assert.False(trees.SetHidden("Terrain/Fern/9", true));
        Assert.False(trees.AnyHidden);
    }

    [Fact]
    public void ANewMapShowsEveryTree()
    {
        var trees = Three();
        trees.SetHidden("Terrain/Fern/0", true);
        trees.Reset(new[] { ("Mushroom_LOD", 1f, 0f, 1f, 0f) });
        Assert.False(trees.AnyHidden);
        Assert.Equal("Terrain/Mushroom/0", trees[0].Path);
    }

    [Fact]
    public void AnotherScenesUnloadKeepsTheTreesHidden()
    {
        var trees = Three();
        trees.Scene = 7;
        trees.Wrote(2);
        // The loading screen's scene goes as the game starts.
        Assert.False(trees.GiveBackOn(3));
        Assert.True(trees.GiveBackOn(7));
        trees.GaveBack();
        Assert.False(trees.GiveBackOn(7));
    }

    [Fact]
    public void TheGamesWholeListBackHidesTheTreesAgain()
    {
        var trees = Three();
        Assert.False(trees.Rewrite(3));
        trees.Wrote(2);
        Assert.False(trees.Rewrite(2));
        Assert.True(trees.Rewrite(3));
        // The game's own Hide trees option empties the list: it stays empty.
        Assert.False(trees.Rewrite(0));
    }
}
