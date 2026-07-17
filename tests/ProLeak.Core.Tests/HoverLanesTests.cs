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
    public void TheLaneAPlayerSendsToGlowsAndTheLaneSendingToThemShowsChevrons()
    {
        var (glow, senders) = HoverLanes.Of(2, Playing, Across, overview: true);
        Assert.Equal(6, glow);
        Assert.Equal(new[] { 6 }, senders);
    }

    [Fact]
    public void ALaneWhoseSenderLeftShowsNoChevronsAndEveryOneSendingShows()
    {
        // Player 5 left: player 6 sends to lane 1 as well as to lane 2.
        var playing = new[] { 1, 2, 6 };
        var (glow, senders) = HoverLanes.Of(1, playing, p => p == 6 ? 1 : Across(p), overview: true);
        Assert.Null(glow);
        Assert.Equal(new[] { 6 }, senders);
        Assert.Equal(new[] { 6 }, HoverLanes.Of(2, playing, p => p == 6 ? 2 : Across(p), overview: true).Senders);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void NoOneAskedForMarksNothing(int hovered)
    {
        var (glow, senders) = HoverLanes.Of(hovered, Playing, Across, overview: true);
        Assert.Null(glow);
        Assert.Empty(senders);
    }

    [Fact]
    public void TheStandardViewMarksNoHoveredLaneAndShowsTheRecordedOnes()
    {
        var (glow, senders) = HoverLanes.Of(2, Playing, Across, overview: false);
        Assert.Null(glow);
        Assert.Empty(senders);
        Assert.True(HoverLanes.RecordedShown(overview: false));
    }

    [Fact]
    public void TheOverviewHidesTheRecordedLaneMarks() => Assert.False(HoverLanes.RecordedShown(overview: true));

    [Fact]
    public void InTheOverviewEveryLaneButTheHoveredOnesIsAtNight()
    {
        // The real 4v4 sends (OpenBoard): 1 sends to 5, and 6 sends to 1.
        int Real(int p) => new Dictionary<int, int> { [1] = 5, [2] = 6, [3] = 7, [4] = 8, [5] = 2, [6] = 1, [7] = 4, [8] = 3 }[p];
        Assert.Equal(new[] { 2, 3, 4, 7, 8 }, HoverLanes.Night(1, Playing, Real, overview: true));
    }

    [Fact]
    public void WithoutAHoveredPlayerOrOutOfTheOverviewNoLaneIsAtNight()
    {
        Assert.Empty(HoverLanes.Night(0, Playing, Across, overview: true));
        Assert.Empty(HoverLanes.Night(2, Playing, Across, overview: false));
        Assert.Empty(HoverLanes.Night(9, Playing, Across, overview: true));
    }
}
