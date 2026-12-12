using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ChatHoldTests
{
    [Fact]
    public void ALineSaidWhileTheGameStartsWaitsForTheGameView()
    {
        var written = new List<string>();
        var hold = new ChatHold(written.Add);
        hold.Say("welcome", "pregame");
        hold.Say("rules", "pregame");
        hold.Tick("pregame");
        Assert.Empty(written);
        Assert.Equal(2, hold.Held);
        hold.Tick("game");
        Assert.Equal(new[] { "welcome", "rules" }, written);
        Assert.Equal(0, hold.Held);
    }

    [Fact]
    public void ALineSaidInTheGameOrTheMenusIsWrittenAtOnce()
    {
        var written = new List<string>();
        var hold = new ChatHold(written.Add);
        hold.Say("in game", "game");
        hold.Say("in the menus", "gateway");
        hold.Say("over the game", "options");
        Assert.Equal(new[] { "in game", "in the menus", "over the game" }, written);
    }

    [Fact]
    public void EveryViewBeforeTheGameHoldsTheLine()
    {
        foreach (var view in new[] { "loading", "pregame", "modevoting", "selectguaranteedroll", "mastermindvariants", "extragoldvariants" })
        {
            var written = new List<string>();
            var hold = new ChatHold(written.Add);
            hold.Say("line", view);
            Assert.Empty(written);
        }
    }

    [Fact]
    public void HeldLinesGoBeforeALaterOne()
    {
        var written = new List<string>();
        var hold = new ChatHold(written.Add);
        hold.Say("first", "loading");
        hold.Say("second", "game");
        Assert.Equal(new[] { "first", "second" }, written);
    }

    [Fact]
    public void PastTheMostLinesTheOldestGo()
    {
        var written = new List<string>();
        var hold = new ChatHold(written.Add);
        for (var i = 0; i < ChatHold.MostLines + 5; i++) { hold.Say($"line {i}", "pregame"); }
        Assert.Equal(ChatHold.MostLines, hold.Held);
        hold.Tick("game");
        Assert.Equal(Enumerable.Range(5, ChatHold.MostLines).Select(i => $"line {i}"), written);
    }
}
