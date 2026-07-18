using System.Collections.Generic;
using System.Linq;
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

    // The 4v4 map's lanes (each with its cave and end, from the floor plan), 9 wide every 18, the
    // middle 23 wide between the sides.
    private static readonly LaneGround[] Map4v4 =
    {
        new(1, 6.5f, 74f, 18.5f, 101.5f), new(2, 24.5f, 74f, 36.5f, 101.5f), new(3, 42.5f, 74f, 54.5f, 101.5f), new(4, 60.5f, 74f, 72.5f, 101.5f),
        new(5, 92.5f, 74f, 104.5f, 101.5f), new(6, 110.5f, 74f, 122.5f, 101.5f), new(7, 128.5f, 74f, 140.5f, 101.5f), new(8, 146.5f, 74f, 158.5f, 101.5f),
    };

    [Fact]
    public void ALaneAtNightIsShadedFromTheWallBehindItsCaveDownToWhereItMeetsTheLaneBeside()
    {
        var shade = Assert.Single(HoverLanes.NightGrounds(new[] { 3 }, Map4v4));
        Assert.Equal(new LaneGround(3, 42.5f, 74f - HoverLanes.NightBelow, 54.5f, 101.5f + HoverLanes.NightAbove), shade);
    }

    [Fact]
    public void LanesSideBySideAtNightJoinIntoOneShadeEvenAcrossTheMiddle()
    {
        // 1 sends to 5, 6 sends to 1: the day lanes are 1, 5 and 6.
        var shades = HoverLanes.NightGrounds(new[] { 2, 3, 4, 7, 8 }, Map4v4);
        Assert.Equal(new[] { (24.5f, 72.5f), (128.5f, 158.5f) }, shades.Select(g => (g.Left, g.Right)));
        // 4 and 5 at night: one shade over the middle between the sides.
        Assert.Equal(new[] { (60.5f, 104.5f) }, HoverLanes.NightGrounds(new[] { 4, 5 }, new[] { Map4v4[4], Map4v4[3] }).Select(g => (g.Left, g.Right)));
    }

    [Fact]
    public void ALaneInTheDayBetweenTwoAtNightKeepsThemApart()
    {
        Assert.Equal(new[] { 1, 3 }, HoverLanes.NightGrounds(new[] { 1, 3 }, Map4v4).Select(g => g.Player));
        Assert.Empty(HoverLanes.NightGrounds(System.Array.Empty<int>(), Map4v4));
    }
}
