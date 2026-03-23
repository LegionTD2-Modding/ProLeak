using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class MapCoverTests
{
    [Fact]
    public void AGroupTheGameKeepsOffStaysOff()
    {
        var cover = new MapCover<string>();
        Assert.False(cover.Shown("Seasonal", active: false, covering: false));
        Assert.False(cover.Shown("Seasonal", active: false, covering: true));
        Assert.False(cover.Shown("Seasonal", active: false, covering: false));
    }

    [Fact]
    public void ACoveredGroupComesBackWhenTheMapDoes()
    {
        var cover = new MapCover<string>();
        Assert.True(cover.Shown("Trees", active: true, covering: false));
        Assert.False(cover.Shown("Trees", active: true, covering: true));
        Assert.True(cover.Shown("Trees", active: false, covering: false));
        Assert.False(cover.Shown("Trees", active: false, covering: false));
    }

    [Fact]
    public void ANewMapForgetsTheCoveredGroups()
    {
        var cover = new MapCover<string>();
        cover.Shown("Trees", active: true, covering: true);
        cover.Clear();
        Assert.False(cover.Shown("Trees", active: false, covering: false));
    }
}
