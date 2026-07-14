using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class BoardWidestTests
{
    [Fact]
    public void AStatMessageNamesTheStatItSets()
    {
        Assert.Equal("Gold", BoardWidest.StatOf("UpdatePlayerGoldTimelineMessage"));
        Assert.Equal("TotalGoldLostToLeaks", BoardWidest.StatOf("UpdatePlayerTotalGoldLostToLeaksMessage"));
        Assert.Null(BoardWidest.StatOf("UpdatePlayerFoodUsedTimelineMessage"));
        Assert.Null(BoardWidest.StatOf("ForceSyncPlayerMessage"));
    }

    [Fact]
    public void EachColumnKeepsItsLargestValue()
    {
        var w = new BoardWidest();
        w.Stat("Gold", 250);
        w.Stat("Gold", 12040);
        w.Stat("Gold", 90);
        w.Stat("TotalGoldFromCatchingLeaks", 31);
        w.Stat("FoodUsed", 99999);
        w.NetWorth(8100);
        w.Power(1520, 2, 11, 0);
        w.Power(900, 4, 1, 40);
        w.Rerolls(1, 3);
        Assert.Equal(12040, w.Max["gold"]);
        Assert.Equal(31, w.Max["catchValue"]);
        Assert.False(w.Max.ContainsKey("FoodUsed"));
        Assert.Equal(new[] { 8100.0, 1520, 4, 11, 1, 3 },
            new[] { w.Max["netWorth"], w.Max["score"], w.Max["ratioFirst"], w.Max["ratioSecond"], w.Max["bounty"], w.Max["rerolls"] });
    }

    [Fact]
    public void WithoutABountyThereIsNoFlameToMakeRoomFor()
    {
        var w = new BoardWidest();
        w.Power(400, 0, 0, 0);
        Assert.False(w.Max.ContainsKey("bounty"));
    }

    [Fact]
    public void AColumnSomeoneFillsDuringTheGameIsNotEmpty()
    {
        var w = new BoardWidest();
        w.Player(1);
        w.Player(5);
        w.Power(400, 0, 0, 0);
        w.Spell("vampire_powerup_id");
        w.Rerolls(1, 3);
        w.Rerolls(5, 3);
        Assert.Empty(w.Empty());
    }

    [Fact]
    public void AColumnNobodyFillsAllGameIsEmpty()
    {
        var w = new BoardWidest();
        w.Player(1);
        w.Player(5);
        w.Spell("");
        // Only the recorded player's rerolls are known.
        w.Rerolls(1, 3);
        Assert.Equal(new[] { "spell", "power", "rerolls" }, w.Empty());
    }
}
