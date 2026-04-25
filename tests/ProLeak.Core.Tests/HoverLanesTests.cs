using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class HoverLanesTests
{
    // A 4v4 game: each west player sends to the east player across, and back.
    private static readonly int[] Playing = { 1, 2, 3, 4, 5, 6, 7, 8 };
    private static int Across(int p) => p <= 4 ? p + 4 : p - 4;

    [Fact]
    public void TheLaneAPlayerSendsToGlowsAndTheLaneSendingToThemShowsSwords()
    {
        var (glow, swords) = HoverLanes.Of(2, Playing, Across);
        Assert.Equal(6, glow);
        Assert.Equal(new[] { 6 }, swords);
    }

    [Fact]
    public void ALaneWhoseSenderLeftShowsNoSwordsAndEveryOneSendingShows()
    {
        // Player 5 left: player 6 sends to lane 1 as well as to lane 2.
        var playing = new[] { 1, 2, 6 };
        var (glow, swords) = HoverLanes.Of(1, playing, p => p == 6 ? 1 : Across(p));
        Assert.Null(glow);
        Assert.Equal(new[] { 6 }, swords);
        Assert.Equal(new[] { 6 }, HoverLanes.Of(2, playing, p => p == 6 ? 2 : Across(p)).Swords);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void NoOneAskedForMarksNothing(int hovered)
    {
        var (glow, swords) = HoverLanes.Of(hovered, Playing, Across);
        Assert.Null(glow);
        Assert.Empty(swords);
    }
}
