using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class KeyframeJumpTests
{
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
    public void FromTheGamesStartAJumpSkipsAllButWhatLiesJustBeforeThePoint()
    {
        // Settled up to record 3 at the clock sync; the point's records settle at 18.
        var phases = Enumerable.Range(0, 30).Select(i => KeyframeJump.Phase(null, i, i * 1000L, settledCut: 3, settledTarget: 18, cut: 2000, target: 20000)).ToList();
        Assert.All(phases.Take(3), p => Assert.Equal(FeedPhase.Settled, p));
        Assert.All(phases.Skip(3).Take(15), p => Assert.Equal(FeedPhase.Skipped, p));
        Assert.All(phases.Skip(18).Take(3), p => Assert.Equal(FeedPhase.Window, p));
        Assert.All(phases.Skip(21), p => Assert.Equal(FeedPhase.Unsent, p));
    }

    [Fact]
    public void AJumpSendsTheLatestStateTheClientKeptOrTheJumpSkipped()
    {
        // Gold of player 1 kept at 0 (settled), changed at 1 (skipped) and 2 (not sent); the wave only kept.
        var state = new List<(int, string, long)> { (0, "gold/1", 1000), (1, "gold/1", 2000), (2, "gold/1", 9000), (3, "wave", 500) };
        FeedPhase Phase(int m) => m switch { 0 or 3 => FeedPhase.Settled, 1 => FeedPhase.Skipped, _ => FeedPhase.Unsent };
        Assert.Equal(new[] { 1, 3 }, PlaybackRewind.LatestState(state, Phase, 5000, KeyframeJump.StateCounts));
    }

    [Fact]
    public void AKeyframesPlanHoldsTheUnitsAtThePointAndTheLatestState()
    {
        // Seven records, one message each; the clock sync at 500 ms, the point at 5 s.
        long[] ticks = { 0, 500, 1000, 2000, 3000, 4000, 9000 };
        var events = new[]
        {
            new UnitEvent(0, 0, 1, UnitEventKind.Created), new UnitEvent(1, 0, 4, UnitEventKind.Created),
            new UnitEvent(2, 0, 1, UnitEventKind.Keyframe, keyframeType: 3), new UnitEvent(3, 0, 2, UnitEventKind.Created),
            new UnitEvent(4, 0, 4, UnitEventKind.Hidden), new UnitEvent(5, 0, 2, UnitEventKind.Hidden), new UnitEvent(6, 0, 3, UnitEventKind.Created),
        };
        var state = new List<(int, string, long)> { (1, "gold/1", 500), (3, "gold/1", 2000), (6, "gold/1", 9000) };
        var plan = KeyframeJump.Plan(events, state, ticks, ticks, _ => null, m => m, first: 500, target: 5000);
        Assert.Equal((2, 6), (plan.SettledCut, plan.SettledTarget));
        // Unit 1 was there at the clock sync: only what changed since. Unit 4 is gone at the point;
        // unit 2 came and went between; unit 3 comes later.
        Assert.Equal(new[] { "1@2" }, plan.Send.Select(e => $"{e.Unit}@{e.Message}"));
        Assert.Equal(new short[] { 4 }, plan.Hide);
        Assert.Equal(new[] { 3 }, plan.State);
    }
}
