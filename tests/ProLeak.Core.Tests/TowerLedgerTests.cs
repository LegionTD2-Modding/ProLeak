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
        ledger.Activated(6, newUnit: true);          // the game creates it
        Assert.False(ledger.Announce(6, GameA));     // its model is created again
        Assert.True(ledger.Announce(7, GameA));
    }

    [Fact]
    public void ADeadOrReplacedTowerCanBeAnnouncedAgain()
    {
        var ledger = new TowerLedger();
        Assert.True(ledger.Announce(6, GameA));
        ledger.Activated(6, newUnit: true);
        ledger.Removed(6);
        Assert.True(ledger.Announce(6, GameA));      // sold, then a new tower on the id

        ledger.Activated(6, newUnit: true);
        ledger.Activated(6, newUnit: true);          // another new unit took the id
        Assert.True(ledger.Announce(6, GameA));
    }

    [Fact]
    public void ANewGameForgetsTheLastOne()
    {
        var ledger = new TowerLedger();
        Assert.True(ledger.Announce(6, GameA));
        ledger.Activated(6, newUnit: true);
        Assert.True(ledger.Announce(6, GameB));
    }
}
