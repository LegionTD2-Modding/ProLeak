using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class KeptPanelsTests
{
    // A unit's panel is its life: the game holds the units in `life`.
    private static (KeptPanels<string> Panels, Dictionary<short, int> Life) Kept()
    {
        var life = new Dictionary<short, int>();
        return (new KeptPanels<string>(u => life.TryGetValue(u, out var l) ? $"life {l}" : null), life);
    }

    [Fact]
    public void APanelFollowingItsUnitIsTakenAgainAsTheUnitLeaves()
    {
        var (panels, life) = Kept();
        life[7] = 600;
        var handle = panels.Take(7, follow: true);
        life[7] = 120;
        panels.Leaving(7);
        life.Remove(7);
        Assert.Equal("life 120", panels.Get(handle));
    }

    [Fact]
    public void APanelNotFollowingKeepsTheUnitAsItWasTaken()
    {
        var (panels, life) = Kept();
        life[7] = 600;
        var handle = panels.Take(7, follow: false);
        life[7] = 120;
        panels.Leaving(7);
        Assert.Equal("life 600", panels.Get(handle));
    }

    [Fact]
    public void AFollowedPanelIsTakenOnceAndKeptWhenTheLastTakeFails()
    {
        var (panels, life) = Kept();
        life[7] = 600;
        var handle = panels.Take(7, follow: true);
        life.Remove(7);
        panels.Leaving(7);
        Assert.Equal("life 600", panels.Get(handle));
        // A later unit on the same id is another unit.
        life[7] = 50;
        panels.Leaving(7);
        Assert.Equal("life 600", panels.Get(handle));
    }

    [Fact]
    public void NoPanelForAUnitTheGameDoesNotHold()
    {
        var (panels, _) = Kept();
        Assert.Equal(0, panels.Take(7, follow: true));
        Assert.Null(panels.Get(1));
    }
}
