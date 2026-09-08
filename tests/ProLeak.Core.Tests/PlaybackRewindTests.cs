using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaybackRewindTests
{
    // Messages 0-3 settled, 4-5 sent again at once, 6 on not sent yet.
    private static FeedPhase Phase(int message) => message switch
    {
        <= 3 => FeedPhase.Settled,
        <= 5 => FeedPhase.Window,
        _ => FeedPhase.Unsent,
    };

    [Fact]
    public void AJumpPlaysAtTheRecordedRateOfTheLastRecordBeforeThoseItSendsAgain()
    {
        // Official 26.11: each fight plays at 1.3 from its start (record 4) to its end (record 9);
        // a pause (0) leaves the rate as it was.
        var rates = new (int, float)[] { (1, 1f), (2, 0f), (4, 1.3f), (9, 1f), (12, 1.3f) };
        // Going on from record 10 (a build phase): 1, though a fight was playing before the jump.
        Assert.Equal(1f, PlaybackRewind.RecordedRate(rates, 10));
        // Going on from record 5 (in the fight): 1.3, though a build phase was playing before it.
        Assert.Equal(1.3f, PlaybackRewind.RecordedRate(rates, 5));
        // From record 4, the fight's own rate goes out again with the records.
        Assert.Equal(1f, PlaybackRewind.RecordedRate(rates, 4));
        Assert.Equal(1f, PlaybackRewind.RecordedRate(rates, 3));
        Assert.Equal(1f, PlaybackRewind.RecordedRate(Array.Empty<(int, float)>(), 7));
    }

    [Fact]
    public void TheLatestSettledStateOfEachKindIsSentAgain()
    {
        var state = new (int, string, long)[] { (0, "wave", 100), (1, "gold/1", 200), (2, "wave", 300), (3, "gold/1", 400), (4, "gold/2", 500), (7, "wave", 900) };
        Assert.Equal(new[] { 2, 3 }, PlaybackRewind.LatestState(state, Phase, 450));
    }

    [Fact]
    public void ASettledStateForLaterThanThePointIsSentAgainToo()
    {
        // Mythium sent ahead: 0 for 5000 and 2 for 9000 were both cut away at 4000.
        var state = new (int, string, long)[] { (0, "mythium/1", 5000), (2, "mythium/1", 9000), (3, "gold/1", 3000) };
        Assert.Equal(new[] { 0, 2, 3 }, PlaybackRewind.LatestState(state, Phase, 4000));
    }

    [Fact]
    public void TheClientKeepsTheRecordsThatCameAndHoldNothingBeyondThePoint()
    {
        long[] records = { 100, 200, 300, 400, 500 };
        long[] holds = { long.MinValue, 250, 1200, 350, long.MinValue };
        Assert.Equal(2, PlaybackRewind.Settled(records, holds, 450));
        Assert.Equal(5, PlaybackRewind.Settled(records, holds, 1500));
        Assert.Equal(1, PlaybackRewind.Settled(records, holds, 150));
    }

    [Fact]
    public void AHistoryIsCutBackToThePoint()
    {
        var keys = new SortedList<long, int> { [0] = 1, [100] = 2, [200] = 3, [300] = 4 };
        var numbers = new Dictionary<long, int> { [100] = 5, [200] = 6, [300] = 7 };
        Assert.Equal((200L, 3), PlaybackRewind.Cut(keys, numbers, 250, initial: 0));
        Assert.Equal(new long[] { 0, 100, 200 }, keys.Keys);
        Assert.Equal(new long[] { 100, 200 }, numbers.Keys.OrderBy(k => k));
    }

    [Fact]
    public void AHistoryThatBeganAfterThePointHoldsItsFirstValueThere()
    {
        // A unit made later: before it, the game reads it as never made.
        var keys = new SortedList<long, bool> { [5000] = true, [9000] = false };
        Assert.Equal((1000L, false), PlaybackRewind.Cut(keys, null, 1000, initial: false));
        Assert.Equal(new long[] { 1000 }, keys.Keys);
    }

    [Fact]
    public void ScheduledActionsFromThePointOnGoAndTheRestHaveRun()
    {
        var scheduled = new SortedList<long, string> { [100] = "a", [200] = "b", [300] = "c" };
        Assert.Equal(1, PlaybackRewind.CutActions(scheduled, 200));
        Assert.Equal(new long[] { 100 }, scheduled.Keys);
    }
}

public class RewindStateTests
{
    [Fact]
    public void AStateMessageIsKeyedByItsPlayerSectionWaveOrResearch()
    {
        var fields = new Dictionary<string, object?> { ["player"] = Convert.ToUInt16(3), ["waveNumber"] = 12 };
        Assert.Equal("UpdatePlayerLeakedPercentOnWaveMessage/3/12", PlaybackRewind.StateKey("UpdatePlayerLeakedPercentOnWaveMessage", f => fields.GetValueOrDefault(f)));
        // The wave number is the state itself: one wave is set again, the latest.
        Assert.Equal("SetWaveNumberMessage", PlaybackRewind.StateKey("SetWaveNumberMessage", f => f == "waveNumber" ? 12 : null));
    }

    // A special mode can give a player more than one legion spell, each a message of the same
    // kind: going back sends every one chosen by then, and the boards show them all.
    [Fact]
    public void EachLegionSpellAPlayerChoseIsKeptApart()
    {
        const string Chosen = "UpdatePlayerPowerupSelectedTimelineMessage";
        object? Pick(string field, string spell) => field switch { "player" => Convert.ToUInt16(3), "value" => spell, _ => null };
        var hero = PlaybackRewind.StateKey(Chosen, f => Pick(f, "hero_powerup_id"));
        var titan = PlaybackRewind.StateKey(Chosen, f => Pick(f, "titan_powerup_id"));
        Assert.Equal(Chosen + "/3/hero_powerup_id", hero);
        Assert.NotEqual(hero, titan);
    }

    [Fact]
    public void APlayersQueueIsStateKeptForEachKindOfQueue()
    {
        var workers = new Dictionary<string, object?> { ["player"] = Convert.ToUInt16(2), ["queueActionType"] = "QueueWorker" };
        Assert.Equal("SyncQueueStateMessage/2/QueueWorker", PlaybackRewind.StateKey("SyncQueueStateMessage", f => workers.GetValueOrDefault(f)));
        Assert.Null(PlaybackRewind.StateKey("SyncQueueStatesMessage", f => workers.GetValueOrDefault(f)));
    }

    [Fact]
    public void TheLatestFightOrBuildEventSetsThePhase()
    {
        Assert.Equal("CustomEventMessage/phase", PlaybackRewind.StateKey("CustomEventMessage", f => f == "eventIndex" ? 3 : null));
        Assert.Equal("CustomEventMessage/phase", PlaybackRewind.StateKey("CustomEventMessage", f => f == "eventIndex" ? 1 : null));
        Assert.Null(PlaybackRewind.StateKey("CustomEventMessage", f => f == "eventIndex" ? 2 : null));
    }

    [Fact]
    public void AnEventIsNoState()
    {
        Assert.Null(PlaybackRewind.StateKey("CreateFloatingTextMessage", _ => null));
        Assert.Null(PlaybackRewind.StateKey("ForceSyncUnitBatchMessage", _ => null));
        Assert.Null(PlaybackRewind.StateKey("RefreshPlaybackRateMessage", _ => null));
        // Loading the monuments again raises them: they are sent once, as recorded.
        Assert.Null(PlaybackRewind.StateKey("RefreshMonumentsMessage", f => f == "player" ? 1 : null));
    }
}

public class PlaybackAheadTests
{
    private static UnitEvent E(int message, short unit, UnitEventKind kind, byte type = 0, int index = 0) => new(message, index, unit, kind, type);

    // Messages 0-2 the client has, 3-6 skipped, 7 sent at once to reach the point, 8 not sent yet.
    private static FeedPhase Phase(int message) => message switch
    {
        <= 2 => FeedPhase.Settled,
        <= 6 => FeedPhase.Skipped,
        7 => FeedPhase.Window,
        _ => FeedPhase.Unsent,
    };

    private static string Shown(UnitEvent e) => $"{e.Unit}@{e.Message}{e.Kind.ToString()[0]}{(e.Kind == UnitEventKind.Keyframe ? e.KeyframeType.ToString() : "")}";

    [Fact]
    public void AUnitMadeInTheSkippedPartIsMadeWithItsLatestStateOfEachKind()
    {
        var events = new[]
        {
            E(3, 9, UnitEventKind.Created), E(4, 9, UnitEventKind.Keyframe, 24), E(5, 9, UnitEventKind.Keyframe, 5),
            E(6, 9, UnitEventKind.Keyframe, 24),
        };
        var (hide, send) = PlaybackRewind.PlanAhead(events, Phase);
        Assert.Empty(hide);
        Assert.Equal(new[] { "9@3C", "9@5K5", "9@6K24" }, send.Select(Shown));
    }

    // Each buff's stacks come in a keyframe of their own: the latest of each buff is sent, not the
    // latest of them all.
    [Fact]
    public void EachBuffsStacksKeepTheirOwnLatestKeyframe()
    {
        UnitEvent Stacks(int message, int buff) => new(message, 0, 9, UnitEventKind.Keyframe, UnitEvent.BuffStacksKeyframe, buff);
        var events = new[] { E(3, 9, UnitEventKind.Created), Stacks(4, 101), Stacks(5, 102), Stacks(6, 101) };
        var send = PlaybackRewind.PlanAhead(events, Phase).Send;
        Assert.Equal(new[] { "9@3C", "9@5K36", "9@6K36" }, send.Select(Shown));
    }

    [Fact]
    public void AFullSyncLeavesOutTheKeyframesBeforeIt()
    {
        var events = new[]
        {
            E(0, 7, UnitEventKind.Created), E(3, 7, UnitEventKind.Keyframe, 5), E(4, 7, UnitEventKind.Synced), E(5, 7, UnitEventKind.Keyframe, 18),
        };
        Assert.Equal(new[] { "7@4S", "7@5K18" }, PlaybackRewind.PlanAhead(events, Phase).Send.Select(Shown));
    }

    [Fact]
    public void AHiddenUnitSyncedAgainWithoutBeingMadeIsShownAgain()
    {
        // 8 was hidden, then a plain sync showed it again (a rebuilt tower of the other team).
        var events = new[] { E(0, 8, UnitEventKind.Created), E(1, 8, UnitEventKind.Hidden), E(4, 8, UnitEventKind.Synced), E(5, 8, UnitEventKind.Keyframe, 18) };
        var (hide, send) = PlaybackRewind.PlanAhead(events, Phase);
        Assert.Empty(hide);
        Assert.Equal(new[] { "8@4S", "8@5K18" }, send.Select(Shown));
    }

    [Fact]
    public void AUnitShownAgainBySyncAndHiddenInTheSkippedPartIsHidden()
    {
        var events = new[] { E(0, 8, UnitEventKind.Created), E(1, 8, UnitEventKind.Hidden), E(2, 8, UnitEventKind.Synced), E(4, 8, UnitEventKind.Hidden) };
        var (hide, send) = PlaybackRewind.PlanAhead(events, Phase);
        Assert.Equal(new short[] { 8 }, hide);
        Assert.Empty(send);
    }

    [Fact]
    public void AUnitTheClientHasAndNothingSkippedChangedIsLeftAlone()
    {
        var events = new[] { E(0, 7, UnitEventKind.Created), E(1, 7, UnitEventKind.Keyframe, 5), E(8, 7, UnitEventKind.Keyframe, 5) };
        Assert.Empty(PlaybackRewind.PlanAhead(events, Phase).Send);
    }

    [Fact]
    public void AUnitGoneByThePointIsHiddenAndAReusedNumberIsTheNewUnit()
    {
        var events = new[]
        {
            E(0, 4, UnitEventKind.Created), E(3, 4, UnitEventKind.Hidden),
            E(1, 5, UnitEventKind.Created), E(4, 5, UnitEventKind.Hidden), E(5, 5, UnitEventKind.Created),
            E(2, 6, UnitEventKind.Created), E(7, 6, UnitEventKind.Hidden),
        };
        var (hide, send) = PlaybackRewind.PlanAhead(events, Phase);
        Assert.Equal(new short[] { 4 }, hide);
        Assert.Equal(new[] { "5@5C" }, send.Select(Shown));
    }

    [Fact]
    public void GoingAheadSendsTheSkippedStateNotWhatTheClientHas()
    {
        var state = new (int, string, long)[] { (1, "wave", 100), (3, "wave", 300), (4, "gold/1", 400), (5, "gold/1", 9000), (8, "wave", 900) };
        Assert.Equal(new[] { 3, 5 }, PlaybackRewind.LatestState(state, Phase, 600, FeedPhase.Skipped));
    }

}

