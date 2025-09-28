using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class UnitGenerationsTests
{
    // proton upgrades into atom.
    private static UnitGenerations G(int size = 8) =>
        new(size, graceFrames: 60, related: (a, b) => a == b || (a, b) is ("proton", "atom") or ("atom", "proton"));

    [Fact]
    public void AUnitKeepsItsGenerationWhilePresent()
    {
        var g = G();
        g.Observe(3, true, "proton", 1);
        var first = g.Of(3);
        g.Observe(3, true, "proton", 2);
        g.Observe(3, true, "atom", 3);              // upgraded in place
        Assert.Equal(first, g.Of(3));
        Assert.True(g.Present(3));
    }

    [Fact]
    public void AnUpgradeThatRebuildsTheUnitKeepsItsGeneration()
    {
        var g = G();
        g.Observe(3, true, "proton", 1);
        var first = g.Of(3);
        g.Observe(3, false, "", 2);                 // the game rebuilds the upgraded unit
        g.Observe(3, true, "atom", 4);
        Assert.Equal(first, g.Of(3));
        g.Observe(3, false, "", 5);                 // and back down (a downgrade)
        g.Observe(3, true, "proton", 6);
        Assert.Equal(first, g.Of(3));
    }

    [Fact]
    public void AnIdBackAfterTheGraceIsANewUnit()
    {
        var g = G();
        g.Observe(3, true, "proton", 1);
        var first = g.Of(3);
        g.Observe(3, false, "", 2);
        g.Observe(3, true, "proton", 100);
        Assert.NotEqual(first, g.Of(3));
    }

    [Fact]
    public void AnUnrelatedTypeOnTheIdIsANewUnit()
    {
        var g = G();
        g.Observe(3, true, "proton", 1);
        var first = g.Of(3);
        g.Observe(3, false, "", 2);
        g.Observe(3, true, "snail", 3);
        Assert.NotEqual(first, g.Of(3));
    }

    [Fact]
    public void AUnitThatEndedIsNeverTheNextOne()
    {
        // Sold and a new tower of the same type placed on the freed id at once.
        var g = G();
        g.Observe(3, true, "proton", 1);
        var first = g.Of(3);
        g.End(3);
        g.Observe(3, false, "", 2);
        g.Observe(3, true, "proton", 3);
        Assert.NotEqual(first, g.Of(3));
    }

    [Fact]
    public void TwoUnitsBornInTheSameScanGetDifferentGenerations()
    {
        var g = G();
        g.Observe(1, true, "proton", 1);
        g.Observe(2, true, "proton", 1);
        Assert.NotEqual(g.Of(1), g.Of(2));
    }

    [Fact]
    public void ResetForgetsEveryUnit()
    {
        var g = G();
        g.Observe(3, true, "proton", 1);
        var first = g.Of(3);
        g.Reset();
        Assert.False(g.Present(3));
        g.Observe(3, true, "proton", 2);
        Assert.NotEqual(first, g.Of(3));
    }

    [Fact]
    public void IdsOutsideTheTableAreNeverPresent()
    {
        var g = G(4);
        g.Observe(9, true, "proton", 1);
        g.Observe(-1, true, "proton", 1);
        g.End(9);
        Assert.False(g.Present(9));
        Assert.False(g.Present(-1));
    }
}
