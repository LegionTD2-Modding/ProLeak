using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneCountsTests
{
    private static readonly Dictionary<string, string[]> Upgrades = new()
    {
        ["proton"] = new[] { "atom" },
        ["atom"] = Array.Empty<string>(),
        ["wileshroom"] = new[] { "canopie", "fungal" },
    };

    private static IReadOnlyList<string> To(string type) => Upgrades.TryGetValue(type, out var u) ? u : Array.Empty<string>();

    [Fact]
    public void EachFighterOfTheRollIsFollowedByItsUpgradesOnTheLane()
    {
        var rolls = new[] { ("proton", "p.png"), ("wileshroom", "w.png") };
        var towers = new[] { ("atom", "a-skin.png"), ("proton", "p.png"), ("atom", "a-skin.png"), ("fungal", "f.png") };
        var counts = LaneCounts.Of(rolls, towers, To);
        Assert.Equal(new[] { "proton", "atom", "wileshroom", "fungal" }, counts.Select(c => c.Type));
        Assert.Equal(new[] { 1, 2, 0, 1 }, counts.Select(c => c.Count));
        Assert.Equal(new[] { true, false, true, false }, counts.Select(c => c.First));
        // The icon each shows now: the skin of the fighters on the lane.
        Assert.Equal("a-skin.png", counts[1].Icon);
    }

    [Fact]
    public void AKindFromNoFighterOfTheRollComesLast()
    {
        var counts = LaneCounts.Of(new[] { ("proton", "p.png") }, new[] { ("mastermind", "m.png"), ("proton", "p.png") }, To);
        Assert.Equal(new[] { "proton", "mastermind" }, counts.Select(c => c.Type));
        Assert.True(counts[1].First);
    }
}
