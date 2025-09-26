using ProLeak.Core.Curated;
using Xunit;

namespace ProLeak.Core.Tests;

public class TowerLedgerTests
{
    private static readonly object GameA = new();
    private static readonly object GameB = new();

    [Fact]
    public void ATowerIsAnnouncedOnceWhileItLives()
    {
        var ledger = new TowerLedger();
        Assert.True(ledger.Announce(6, GameA));      // placed
        Assert.False(ledger.Announce(6, GameA));     // its model is created again
        Assert.False(ledger.Announce(6, GameA));     // upgraded: same id, same tower
        Assert.True(ledger.Announce(7, GameA));
    }

    [Fact]
    public void ARemovedTowerCanBeAnnouncedAgain()
    {
        var ledger = new TowerLedger();
        Assert.True(ledger.Announce(6, GameA));
        ledger.Removed(6);
        Assert.True(ledger.Announce(6, GameA));      // sold, then a new tower on the id
    }

    [Fact]
    public void ANewGameForgetsTheLastOne()
    {
        var ledger = new TowerLedger();
        Assert.True(ledger.Announce(6, GameA));
        Assert.True(ledger.Announce(6, GameB));
    }
}
