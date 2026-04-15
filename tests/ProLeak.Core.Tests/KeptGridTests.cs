using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class KeptGridTests
{
    [Fact]
    public void TheGridTheGameTurnsOffForAFightGoesBackOnOnce()
    {
        var grid = new KeptGrid();
        grid.Begin();
        Assert.True(grid.Take());
        Assert.False(grid.Take());
        grid.Turned(enabled: false, watching: true);
        Assert.True(grid.Take());
        Assert.False(grid.Take());
    }

    [Fact]
    public void OnlyAWatchedGameKeepsItsGridOn()
    {
        var grid = new KeptGrid();
        grid.Turned(enabled: false, watching: false);
        grid.Turned(enabled: true, watching: true);
        Assert.False(grid.Take());
        grid.Rebuilt();
        Assert.True(grid.Take());
    }
}
