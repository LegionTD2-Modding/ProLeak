using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaybackRewindTests
{
    private static UnitEvent E(int message, short unit, UnitEventKind kind, int index = 0) => new(message, index, unit, kind);

    // Messages 0-3 settled, 4-5 sent again at once, 6 on not sent yet.
    private static FeedPhase Phase(int message) => message switch
    {
        <= 3 => FeedPhase.Settled,
        <= 5 => FeedPhase.Window,
        <= 8 => FeedPhase.Undone,
        _ => FeedPhase.Unsent,
    };

    private static string Shown(UnitEvent e) => $"{e.Unit}@{e.Message}{e.Kind.ToString()[0]}";

    [Fact]
    public void AUnitWhoseModelWasTakenAwayAfterThePointIsSyncedAgainFromItsCreation()
    {
        var events = new[] { E(0, 7, UnitEventKind.Created), E(2, 7, UnitEventKind.Synced), E(3, 7, UnitEventKind.Synced, 1), E(7, 7, UnitEventKind.Hidden) };
        var (hide, resend) = PlaybackRewind.Plan(events, Phase);
        Assert.Empty(hide);
        Assert.Equal(new[] { "7@0C", "7@3S" }, resend.Select(Shown));
    }

    [Fact]
    public void ANumberUsedAgainAfterThePointIsTheUnitItWasThere()
    {
        var events = new[] { E(1, 9, UnitEventKind.Created), E(6, 9, UnitEventKind.Hidden), E(8, 9, UnitEventKind.Created) };
        Assert.Equal(new[] { "9@1C" }, PlaybackRewind.Plan(events, Phase).Resend.Select(Shown));
    }

    [Fact]
    public void AUnitUntouchedSinceThePointIsLeftAsItIs()
    {
        var events = new[] { E(0, 7, UnitEventKind.Created), E(6, 7, UnitEventKind.Synced), E(9, 7, UnitEventKind.Hidden) };
        var (hide, resend) = PlaybackRewind.Plan(events, Phase);
        Assert.Empty(hide);
        Assert.Empty(resend);
    }

    [Fact]
    public void AUnitShownButNotAliveAtThePointIsHidden()
    {
        // 12 is made after the point; 5 died before it and was made again after.
        var events = new[] { E(0, 5, UnitEventKind.Created), E(2, 5, UnitEventKind.Hidden), E(6, 12, UnitEventKind.Created), E(7, 5, UnitEventKind.Created),
            E(9, 14, UnitEventKind.Created) };
        var (hide, resend) = PlaybackRewind.Plan(events, Phase);
        Assert.Equal(new short[] { 5, 12 }, hide);
        Assert.Empty(resend);
    }

    [Fact]
    public void WhatTheWindowSendsAgainSettlesItsUnitsItself()
    {
        var events = new[] { E(0, 3, UnitEventKind.Created), E(4, 3, UnitEventKind.Hidden), E(6, 3, UnitEventKind.Created),
            E(5, 4, UnitEventKind.Created), E(7, 4, UnitEventKind.Hidden) };
        var (hide, resend) = PlaybackRewind.Plan(events, Phase);
        Assert.Empty(hide);
        Assert.Empty(resend);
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
    public void AHistoryIsCutBackToThePointAndKeepsItsFirstKey()
    {
        var keys = new SortedList<long, int> { [0] = 1, [100] = 2, [200] = 3, [300] = 4 };
        var numbers = new Dictionary<long, int> { [100] = 5, [200] = 6, [300] = 7 };
        Assert.Equal((200L, 3), PlaybackRewind.Cut(keys, numbers, 250));
        Assert.Equal(new long[] { 0, 100, 200 }, keys.Keys);
        Assert.Equal(new long[] { 100, 200 }, numbers.Keys.OrderBy(k => k));
        Assert.Equal((0L, 1), PlaybackRewind.Cut(keys, null, -5));
        Assert.Single(keys);
    }

    [Fact]
    public void ScheduledActionsFromThePointOnGoAndTheRestHaveRun()
    {
        var scheduled = new SortedList<long, string> { [100] = "a", [200] = "b", [300] = "c" };
        Assert.Equal(1, PlaybackRewind.CutActions(scheduled, 200));
        Assert.Equal(new long[] { 100 }, scheduled.Keys);
    }
}

public class DemoPlayerRewindTests
{
    private static DemoRecord S(ushort subject, long tick) => new() { Kind = DemoKind.Server, Tag = 2, Subject = subject, Tick = tick, Payload = new byte[] { 1 } };
    private static DemoRecord C(long tick) => new() { Kind = DemoKind.Client, Tag = 1, Subject = 11, Tick = tick, Payload = new byte[] { 1 } };

    // Records: 0 S1@0, 1 C@1000 (the clock sync), 2 S5@1100, 3 S6@2000, 4 C@2500, 5 S7@3000, 6 S8@4000.
    private static DemoPlayer Playing(out long now)
    {
        var records = new[] { S(1, 0), C(1000), S(5, 1100), S(6, 2000), C(2500), S(7, 3000), S(8, 4000) };
        var p = new DemoPlayer(records, r => r.Kind == DemoKind.Client ? "Synced" : "Other", syncs: new[] { "Synced" }, timedFrom: "Synced");
        p.Start(0);
        p.Due(0);
        p.ClientSent("Synced", 0);
        now = 0;
        p.Due(now);
        // The clock started at the sync's 1000: 3200 later it reads 4200, every record passed.
        now = 3200;
        p.Due(now);
        return p;
    }

    [Fact]
    public void ARewindSendsTheRecordsFromItsStartAgainThoseUpToThePointAtOnce()
    {
        var p = Playing(out var now);
        Assert.Equal(7, p.Position);
        Assert.True(p.Rewind(2100, 2, now));
        Assert.Equal(2100, p.RecordedNow(now));
        Assert.Equal(new ushort[] { 5, 6 }, p.Due(now).Select(r => r.Subject));
        Assert.Equal(new ushort[] { 7 }, p.Due(now + 900).Select(r => r.Subject));
    }

    [Fact]
    public void APausedRewindStaysPaused()
    {
        var p = Playing(out var now);
        p.Pause(now);
        Assert.True(p.Rewind(1500, 3, now));
        Assert.True(p.Paused);
        Assert.Equal(1500, p.RecordedNow(now + 5000));
        Assert.Empty(p.Due(now + 5000));
    }

    [Fact]
    public void ARewindAheadBeforeTimedPlaybackOrPastWherePlaybackIsDoesNothing()
    {
        var p = Playing(out var now);
        Assert.False(p.Rewind(5000, 3, now));
        Assert.False(p.Rewind(1500, 1, now));
        Assert.False(p.Rewind(1500, 8, now));
        Assert.Equal(4200, p.RecordedNow(now));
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
    }
}
