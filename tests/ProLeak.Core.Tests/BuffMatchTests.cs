using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

// A king's cosmetic buffs matched to its buff list after a replay jump.
public class BuffMatchTests
{
    private const string Attack = "king_upgraded_attack_buff_id";
    private const string Regen = "king_upgraded_regen_buff_id";

    [Fact]
    public void StacksCountedTwiceAreTakenBackAndMissingOnesAdded()
    {
        var have = new Dictionary<string, int> { [Attack] = 6, ["old_buff_id"] = 1 };
        var want = new[] { Attack, Attack, Attack, Regen, "" };
        Assert.Equal(new[] { (Attack, -3), (Regen, 1), ("old_buff_id", -1) }, BuffMatch.Of(have, want));
    }

    [Fact]
    public void MatchingBuffsNeedNothing()
    {
        Assert.Empty(BuffMatch.Of(new Dictionary<string, int> { [Attack] = 2 }, new[] { Attack, Attack }));
    }
}
