using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneLeaksTests
{
    private static IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> Leaked(params (ushort Player, int Wave, float Percent)[] leaks)
    {
        var all = new Dictionary<ushort, IReadOnlyDictionary<int, float>>();
        foreach (var g in leaks.GroupBy(l => l.Player))
        {
            all[g.Key] = g.ToDictionary(l => l.Wave, l => l.Percent);
        }
        return all;
    }

    [Fact]
    public void ALeakOfTheWavePlayingIsToldOnce()
    {
        var leaks = new LaneLeaks();
        var first = leaks.Fresh(3, Leaked((1, 2, 40f), (1, 3, 25f), (5, 3, 0f)));
        Assert.Equal(new[] { (1, 3, 25f), (5, 3, 0f) }, first.Select(l => (Number(l.Player), l.Wave, l.Percent)));
        Assert.Empty(leaks.Fresh(3, Leaked((1, 2, 40f), (1, 3, 25f), (5, 3, 0f))));
        Assert.Equal(new[] { 6 }, leaks.Fresh(3, Leaked((1, 3, 25f), (6, 3, 80f))).Select(l => Number(l.Player)));
    }

    [Fact]
    public void AWaveTheGameForgetsIsToldAgainWhenItLeaksAgain()
    {
        var leaks = new LaneLeaks();
        Assert.Single(leaks.Fresh(4, Leaked((2, 4, 50f))));
        // Back before the fight: the game no longer holds wave 4's leak.
        Assert.Empty(leaks.Fresh(4, Leaked()));
        Assert.Single(leaks.Fresh(4, Leaked((2, 4, 50f))));
    }

    [Fact]
    public void WhatAJumpPassesOverIsNotTold()
    {
        var leaks = new LaneLeaks();
        leaks.Skip(Leaked((3, 7, 30f), (4, 8, 12f)));
        Assert.Empty(leaks.Fresh(8, Leaked((3, 7, 30f), (4, 8, 12f))));
        Assert.Single(leaks.Fresh(8, Leaked((3, 7, 30f), (4, 8, 12f), (7, 8, 5f))));
    }

    [Theory]
    [InlineData(5f, true)]
    [InlineData(17f, true)]
    [InlineData(17.5f, false)]
    [InlineData(100f, false)]
    public void AProLeakIsSeventeenPercentOrLess(float percent, bool pro)
    {
        Assert.Equal(pro, new LaneLeak(1, 1, percent).Pro);
    }

    [Fact]
    public void ALaneClearingTheWaveIsToldAsCleared()
    {
        var leaks = new LaneLeaks();
        var told = leaks.Fresh(5, Leaked((2, 5, 0f), (3, 5, 12f)));
        Assert.Equal(new[] { (2, true, false), (3, false, true) }, told.Select(l => (Number(l.Player), l.Cleared, l.Pro)));
    }

    private static int Number(ushort player) => player;

    // Players 3 and 4 build together in their middle.
    private static ushort Lead(ushort p) => p == 4 ? System.Convert.ToUInt16(3) : p;

    [Fact]
    public void APairBuildingTogetherIsToldOnceBothHaveTheirResultAsTheirAverage()
    {
        var leaks = new LaneLeaks();
        // Player 4 has no result for wave 5 yet.
        Assert.Equal(new[] { 1 }, leaks.Fresh(5, Leaked((1, 5, 10f), (3, 5, 30f), (4, 4, 0f)), Lead).Select(l => Number(l.Player)));
        var pair = Assert.Single(leaks.Fresh(5, Leaked((1, 5, 10f), (3, 5, 30f), (4, 5, 10f)), Lead));
        Assert.Equal((3, 5, 20f), (Number(pair.Player), pair.Wave, pair.Percent));
        Assert.Empty(leaks.Fresh(5, Leaked((1, 5, 10f), (3, 5, 30f), (4, 5, 10f)), Lead));
    }

    [Fact]
    public void APairClearsOnlyWhenBothPartnersClear()
    {
        var leaks = new LaneLeaks();
        Assert.True(Assert.Single(leaks.Fresh(2, Leaked((3, 2, 0f), (4, 2, 0f)), Lead)).Cleared);
        var mixed = Assert.Single(new LaneLeaks().Fresh(2, Leaked((3, 2, 0f), (4, 2, 12f)), Lead));
        Assert.False(mixed.Cleared);
        Assert.True(mixed.Pro);
    }
}
