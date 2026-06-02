using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class MapReplacementTests
{
    [Fact]
    public void TheMapStaysUncoveredUntilTheReplacementShows()
    {
        var map = new MapReplacement();
        map.Ask("bundle:1:assets/test/checker.unity");
        Assert.False(map.Covering);
        map.Shown();
        Assert.True(map.Covering);
        map.Ask(null);
        Assert.False(map.Covering);
    }

    [Fact]
    public void AReplacementThatCouldNotShowIsTriedAgainOnceABundleLoads()
    {
        var map = new MapReplacement();
        map.Ask("bundle:1:assets/test/checker.unity");
        Assert.True(map.Due(0));
        map.Tried(0);
        Assert.False(map.Due(0));
        Assert.True(map.Due(1));
        map.Tried(1);
        map.Shown();
        Assert.False(map.Due(2));
    }

    [Fact]
    public void ANewMapShowsTheReplacementAgain()
    {
        var map = new MapReplacement();
        map.Ask("bundle:1:a.prefab");
        map.Tried(3);
        map.Shown();
        map.NewMap();
        Assert.False(map.Covering);
        Assert.True(map.Due(3));
    }

    [Fact]
    public void TheGamesOwnMapIsNeverDue()
    {
        var map = new MapReplacement();
        Assert.False(map.Due(0));
        map.Shown();
        Assert.False(map.Covering);
    }

    [Fact]
    public void ABundleSceneIsFoundInAnyCaseAsTheBundleSpellsIt()
    {
        var scenes = new[] { "Assets/Test/checker.unity", "Assets/Test/other.unity" };
        Assert.Equal("Assets/Test/checker.unity", AssetPaths.Scene(scenes, "assets/test/checker.unity"));
        Assert.Equal("Assets/Test/checker.unity", AssetPaths.Scene(scenes, "Assets/Test/checker.unity"));
        Assert.Null(AssetPaths.Scene(scenes, "assets/test/missing.unity"));
    }
}
