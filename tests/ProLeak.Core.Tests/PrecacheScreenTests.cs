using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class PrecacheScreenTests
{
    [Fact]
    public void TheScreenShowsUntilEveryPathHasLoaded()
    {
        var screen = new PrecacheScreen();
        Assert.Null(screen.Changed());
        screen.Add("Sounds/A");
        screen.Add("Sounds/B");
        Assert.Equal((true, 0, 2), screen.Changed());
        Assert.Null(screen.Changed());
        screen.Done("Sounds/A");
        Assert.Equal((true, 1, 2), screen.Changed());
        screen.Done("Sounds/B");
        Assert.Equal((false, 0, 0), screen.Changed());
        Assert.Null(screen.Changed());
    }

    [Fact]
    public void ANewBatchCountsFromZero()
    {
        var screen = new PrecacheScreen();
        screen.Add("Sounds/A");
        screen.Changed();
        screen.Done("Sounds/A");
        screen.Changed();
        screen.Add("Sounds/C");
        Assert.Equal((true, 0, 1), screen.Changed());
    }

    [Fact]
    public void APathAddedTwiceCountsOnce()
    {
        var screen = new PrecacheScreen();
        screen.Add("Sounds/A");
        screen.Add("Sounds/A");
        Assert.Equal((true, 0, 1), screen.Changed());
    }
}
