using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class UnitGenerationsTests
{
    [Fact]
    public void AUnitKeepsItsGenerationWhilePresent()
    {
        var g = new UnitGenerations(8);
        g.Observe(3, true);
        var first = g.Of(3);
        g.Observe(3, true);
        g.Observe(3, true);
        Assert.Equal(first, g.Of(3));
        Assert.True(g.Present(3));
    }

    [Fact]
    public void AnIdSeenAgainAfterAnAbsenceIsANewUnit()
    {
        var g = new UnitGenerations(8);
        g.Observe(3, true);
        var first = g.Of(3);
        g.Observe(3, false);
        Assert.False(g.Present(3));
        g.Observe(3, true);
        Assert.NotEqual(first, g.Of(3));
    }

    [Fact]
    public void TwoUnitsBornInTheSameScanGetDifferentGenerations()
    {
        var g = new UnitGenerations(8);
        g.Observe(1, true);
        g.Observe(2, true);
        Assert.NotEqual(g.Of(1), g.Of(2));
    }

    [Fact]
    public void ResetForgetsEveryUnit()
    {
        var g = new UnitGenerations(8);
        g.Observe(3, true);
        var first = g.Of(3);
        g.Reset();
        Assert.False(g.Present(3));
        g.Observe(3, true);
        Assert.NotEqual(first, g.Of(3));
    }

    [Fact]
    public void IdsOutsideTheTableAreNeverPresent()
    {
        var g = new UnitGenerations(4);
        g.Observe(9, true);
        g.Observe(-1, true);
        Assert.False(g.Present(9));
        Assert.False(g.Present(-1));
    }
}
