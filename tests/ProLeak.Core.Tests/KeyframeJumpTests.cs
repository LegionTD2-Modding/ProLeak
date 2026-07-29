using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class KeyframeJumpTests
{
    [Fact]
    public void GoingBackCutsToThePointAndLeavesAWholeHistory()
    {
        Assert.Equal(5000, KeyframeJump.Cut(complete: null, now: 9000, target: 5000));
        Assert.Null(KeyframeJump.CompleteAfter(cut: 5000, target: 5000));
    }

    [Fact]
    public void GoingAheadCutsToWherePlaybackStandsAndMarksTheSpanJumpedAcross()
    {
        Assert.Equal(9000, KeyframeJump.Cut(complete: null, now: 9000, target: 20000));
        Assert.Equal(9000, KeyframeJump.CompleteAfter(cut: 9000, target: 20000));
    }

    [Fact]
    public void AfterAJumpAheadTheClientIsCutBackToWhereItsWholeHistoryEnds()
    {
        // Jumped from 9 s to 20 s, now playing at 25 s: going to 15 s or to 30 s cuts at 9 s.
        Assert.Equal(9000, KeyframeJump.Cut(complete: 9000, now: 25000, target: 15000));
        Assert.Equal(9000, KeyframeJump.Cut(complete: 9000, now: 25000, target: 30000));
        // Going back before it cuts at the point, and the history is whole again.
        Assert.Equal(4000, KeyframeJump.Cut(complete: 9000, now: 25000, target: 4000));
        Assert.Null(KeyframeJump.CompleteAfter(cut: 4000, target: 4000));
    }

    [Theory]
    // Board messages by their tick.
    [InlineData(8000L, 0, 0L, FeedPhase.Settled)]
    [InlineData(12000L, 0, 0L, FeedPhase.Skipped)]
    [InlineData(21000L, 0, 0L, FeedPhase.Unsent)]
    // Records: kept, skipped, sent again as recorded (just before the point), not sent yet.
    [InlineData(null, 3, 7000L, FeedPhase.Settled)]
    [InlineData(null, 10, 15000L, FeedPhase.Skipped)]
    [InlineData(null, 20, 19900L, FeedPhase.Window)]
    [InlineData(null, 21, 20500L, FeedPhase.Unsent)]
    public void EveryMessageOfTheFeedHasItsPlaceInAJump(long? board, int record, long tick, FeedPhase phase) =>
        Assert.Equal(phase, KeyframeJump.Phase(board, record, tick, settledCut: 5, settledTarget: 20, cut: 9000, target: 20000));

    [Fact]
    public void GoingBackSkipsNothing()
    {
        var phases = Enumerable.Range(0, 30).Select(i => KeyframeJump.Phase(null, i, i * 1000L, settledCut: 18, settledTarget: 18, cut: 20000, target: 20000)).ToList();
        Assert.DoesNotContain(FeedPhase.Skipped, phases);
        Assert.Equal(FeedPhase.Window, phases[19]);
    }

    [Fact]
    public void AJumpSendsTheLatestStateTheClientKeptOrTheJumpSkipped()
    {
        // Gold of player 1 kept at 0 (settled), changed at 1 (skipped) and 2 (not sent); the wave only kept.
        var state = new List<(int, string, long)> { (0, "gold/1", 1000), (1, "gold/1", 2000), (2, "gold/1", 9000), (3, "wave", 500) };
        FeedPhase Phase(int m) => m switch { 0 or 3 => FeedPhase.Settled, 1 => FeedPhase.Skipped, _ => FeedPhase.Unsent };
        Assert.Equal(new[] { 1, 3 }, PlaybackRewind.LatestState(state, Phase, 5000, KeyframeJump.StateCounts));
    }
}
