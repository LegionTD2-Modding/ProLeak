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

    // The game's sends in a 4v4: 1>5, 2>6, 3>7, 4>8, 5>2, 6>1, 7>4, 8>3.
    private static int Official(int p) => new[] { 0, 5, 6, 7, 8, 2, 1, 4, 3 }[p];

    [Fact]
    public void TheLaneAPlayerSendsToGlowsAndTheLaneSendingToThemShowsChevrons()
    {
        var (glow, senders) = HoverLanes.Of(2, Playing, Official, overview: true);
        Assert.Equal(6, glow);
        Assert.Equal(new[] { 5 }, senders);
    }

    // One player a team: the player sent to is the one sending back, and the swords alone show.
    [Fact]
    public void APlayerBothSentToAndSendingShowsTheSwordsAlone()
    {
        var (glow, senders) = HoverLanes.Of(2, Playing, Across, overview: true);
        Assert.Equal(6, glow);
        Assert.Empty(senders);
    }

    [Fact]
    public void ALaneWhoseSenderLeftShowsNoChevronsAndEveryOneSendingShows()
    {
        // Player 5 left: player 6 sends to lane 1 as well as to lane 2.
        var playing = new[] { 1, 2, 6 };
        var (glow, senders) = HoverLanes.Of(1, playing, p => p == 6 ? 1 : Across(p), overview: true);
        Assert.Null(glow);
        Assert.Equal(new[] { 6 }, senders);
        // Lane 2 sends to player 6, who sends back: the swords alone.
        Assert.Empty(HoverLanes.Of(2, playing, p => p == 6 ? 2 : Across(p), overview: true).Senders);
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

    private static readonly GroundBox Ground = new(0f, 0f, 100f, 100f);

    // Every point of the ground is in exactly one box, dark or lit.
    private static void Covers(IReadOnlyList<GroundBox> dark, IReadOnlyList<GroundBox> lit)
    {
        for (var x = 0.3f; x < 100f; x += 1f)
        {
            for (var z = 0.3f; z < 100f; z += 1f)
            {
                var n = dark.Concat(lit).Count(b => x > b.Left && x < b.Right && z > b.Near && z < b.Far);
                Assert.True(n == 1, $"({x}, {z}) is in {n} boxes");
            }
        }
    }

    [Fact]
    public void WithNothingLitTheWholeGroundIsOneNight()
    {
        Assert.Equal(new[] { Ground }, HoverLanes.Night(Ground, System.Array.Empty<GroundBox>()));
    }

    [Fact]
    public void TheNightCoversAllButTheLitLanesAndCards()
    {
        // Three lanes side by side at one height (the 4v4 map's 1, 2 and 5), and a card past one's top.
        var lit = new[] { new GroundBox(8f, 77.5f, 17f, 91.5f), new GroundBox(26f, 77.5f, 35f, 91.5f), new GroundBox(94f, 77.5f, 100f, 91.5f), new GroundBox(9.5f, 93f, 15.5f, 95.25f) };
        var dark = HoverLanes.Night(Ground, lit);
        Covers(dark, lit.Select(b => new GroundBox(b.Left, b.Near, System.Math.Min(b.Right, 100f), b.Far)).ToList());
        // The lanes' band is cut between the lanes; above and below it, one box each across the ground.
        Assert.Contains(new GroundBox(0f, 0f, 100f, 77.5f), dark);
        Assert.Contains(new GroundBox(17f, 77.5f, 26f, 91.5f), dark);
        Assert.Contains(new GroundBox(0f, 95.25f, 100f, 100f), dark);
    }

    [Fact]
    public void ALitBoxPastTheGroundIsCutToIt()
    {
        var lit = new[] { new GroundBox(-10f, 40f, 20f, 60f) };
        var dark = HoverLanes.Night(Ground, lit);
        Covers(dark, new[] { new GroundBox(0f, 40f, 20f, 60f) });
    }

    // The 4v4 overview with the west's top pair (players 1 and 2) cut to its king.
    private static readonly (ProLeak.Core.World.ScreenArea Area, IReadOnlyCollection<int> Players, bool King)[] Panes =
    {
        (new ProLeak.Core.World.ScreenArea(0f, 0f, 0.5f, 0.5f), new[] { 1, 2 }, true),
        (new ProLeak.Core.World.ScreenArea(0f, 0.5f, 0.5f, 0.5f), new[] { 3, 4 }, false),
        (new ProLeak.Core.World.ScreenArea(0.5f, 0f, 0.5f, 1f), new[] { 5, 6, 7, 8 }, false),
    };

    [Fact]
    public void APlayerWhoseKingShowsLeavesThatPaneOutOfTheNight()
    {
        var day = HoverLanes.DayPane(2, Panes);
        Assert.NotNull(day);
        Assert.Equal((0f, 0f, 0.5f, 0.5f), (day!.Value.Left, day.Value.Top, day.Value.Width, day.Value.Height));
    }

    [Fact]
    public void APlayerWhoseLaneShowsLeavesNoPaneOutOfTheNight()
    {
        Assert.Null(HoverLanes.DayPane(3, Panes));
        Assert.Null(HoverLanes.DayPane(6, Panes));
    }

    // 3 sends to 5; 4 sends to 3; 6 sends to 7.
    private static int Sends(int p) => p switch { 3 => 5, 4 => 3, 6 => 7, _ => 0 };

    [Fact]
    public void WithTheMouseOnANameItsCardIsPickedOutItsTwoLanesFaintAndTheRestHidden()
    {
        foreach (var every in new[] { false, true })
        {
            Assert.Equal(CardShow.Picked, HoverLanes.Card(3, mouseOn: 3, everyLane: every, Sends));
            Assert.Equal(CardShow.Faint, HoverLanes.Card(5, mouseOn: 3, everyLane: every, Sends));
            Assert.Equal(CardShow.Faint, HoverLanes.Card(4, mouseOn: 3, everyLane: every, Sends));
            Assert.Equal(CardShow.Hidden, HoverLanes.Card(6, mouseOn: 3, everyLane: every, Sends));
            Assert.Equal(CardShow.Hidden, HoverLanes.Card(7, mouseOn: 3, everyLane: every, Sends));
        }
    }

    [Fact]
    public void WithTheMouseOnNoNameEveryCardIsPickedOutWhileEveryLaneShowsElseFaint()
    {
        Assert.Equal(CardShow.Picked, HoverLanes.Card(6, mouseOn: 0, everyLane: true, Sends));
        Assert.Equal(CardShow.Faint, HoverLanes.Card(6, mouseOn: 0, everyLane: false, Sends));
        Assert.Equal(CardShow.Faint, HoverLanes.Card(3, mouseOn: 0, everyLane: false, Sends));
    }

    [Fact]
    public void AFaintCardIsWellUnderHalfAsStrong()
    {
        Assert.True(HoverLanes.FaintCard <= 0.4f);
    }

    [Fact]
    public void TwoMarksLieEitherSideOfACardCentredOnItsDepth()
    {
        var card = new GroundBox(10f, 50.4f, 15f, 52.3f);
        var marks = HoverLanes.BesideCard(card, new List<GroundBox>());
        Assert.Equal(2, marks.Count);
        Assert.True(marks[0].Right < card.Left);
        Assert.True(marks[1].Left > card.Right);
        foreach (var m in marks)
        {
            Assert.Equal(HoverLanes.MarkSide, m.Right - m.Left, 4);
            Assert.Equal(HoverLanes.MarkSide, m.Far - m.Near, 4);
            Assert.Equal((card.Near + card.Far) / 2f, (m.Near + m.Far) / 2f, 4);
        }
    }

    [Fact]
    public void NoMarkLiesOverAnotherCardShown()
    {
        // A pair building together: the right card starts where the left one ends.
        var left = new GroundBox(10f, 50.4f, 13.8f, 52.3f);
        var right = new GroundBox(13.8f, 50.4f, 17.6f, 52.3f);
        var marks = HoverLanes.BesideCard(left, new List<GroundBox> { left, right });
        Assert.Single(marks);
        Assert.True(marks[0].Right < left.Left);
    }

    [Fact]
    public void TheHoveredLaneStartsWholeThenBreathesDownAndBack()
    {
        Assert.Equal(1f, HoverLanes.Breath(0), 5);
        Assert.Equal(HoverLanes.LeastBreath, HoverLanes.Breath(HoverLanes.BreathSeconds / 2), 5);
        Assert.Equal(1f, HoverLanes.Breath(HoverLanes.BreathSeconds), 5);
        for (var t = 0.0; t < 5.0; t += 0.1)
        {
            var b = HoverLanes.Breath(t);
            Assert.InRange(b, HoverLanes.LeastBreath - 1e-5f, 1f + 1e-5f);
        }
    }
}
