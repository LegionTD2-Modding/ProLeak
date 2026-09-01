using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class DemoPlayerTests
{
    private const string Welcome = "GameServerWelcomeMessage";
    private const string Ticket = "AuthenticateSessionTicketMessage";
    private const string Loaded = "DoneLoadingGameMessage";
    private const string Synced = "ClientTimeSyncedGameLoadMessage";

    // Records named by their subject: server 1 welcome, 2 ready, 3 map, client 10 loaded, server 4
    // time, client 11 synced, then server 5..8 at ticks 13000 to 16000.
    private static readonly Dictionary<(DemoKind, ushort), string> Names = new()
    {
        [(DemoKind.Server, 1)] = Welcome, [(DemoKind.Server, 2)] = "Ready", [(DemoKind.Server, 3)] = "Map", [(DemoKind.Client, 10)] = Loaded,
        [(DemoKind.Server, 4)] = "Time", [(DemoKind.Client, 11)] = Synced, [(DemoKind.Client, 12)] = "Build",
    };

    private static DemoRecord S(ushort subject, long tick) => new() { Kind = DemoKind.Server, Tag = 2, Subject = subject, Tick = tick, Payload = new byte[] { 1 } };
    private static DemoRecord C(ushort subject, long tick) => new() { Kind = DemoKind.Client, Tag = 1, Subject = subject, Tick = tick, Payload = new byte[] { 1 } };

    private static List<DemoRecord> Game() => new()
    {
        S(1, 0), S(2, 0), S(3, 5), C(10, 9000), S(4, 9100), C(11, 12900),
        S(5, 13000), C(12, 13500), S(6, 14000), new DemoRecord { Kind = DemoKind.Dev, Tick = 14000, Dev = "{}" }, S(7, 15000), S(8, 16000),
    };

    private static DemoPlayer Player(List<DemoRecord>? records = null) => new(records ?? Game(),
        r => Names.TryGetValue((r.Kind, r.Subject), out var n) ? n : "Other",
        syncs: new[] { Loaded, Synced }, timedFrom: Synced, holds: new[] { (Welcome, Ticket) });

    private static IReadOnlyList<ushort> Subjects(IEnumerable<DemoRecord> due) => due.Select(r => r.Subject).ToList();

    [Fact]
    public void TheWelcomeWaitsForTheClientsAnswer()
    {
        var p = Player();
        p.Start(0);
        Assert.Equal(new ushort[] { 1 }, Subjects(p.Due(0)));
        Assert.Equal(Ticket, p.WaitingFor);
        Assert.Empty(p.Due(5000));
        p.ClientSent(Ticket, 5000);
        Assert.Equal(new ushort[] { 2, 3 }, Subjects(p.Due(5000)));       // untimed before the clock sync
        Assert.Equal(Loaded, p.WaitingFor);
    }

    [Fact]
    public void LoadingStepsWaitForTheLiveClientThenTimeFollowsTheRecording()
    {
        var p = Player();
        p.Start(0);
        p.Due(0);
        p.ClientSent(Ticket, 0);
        p.Due(0);
        p.ClientSent(Loaded, 20000);                                       // the client loads slower
        Assert.Equal(new ushort[] { 4 }, Subjects(p.Due(20000)));
        Assert.Empty(p.Due(30000));
        p.ClientSent(Synced, 30000);                                       // recorded at 12900
        Assert.Empty(p.Due(30000));
        Assert.Equal(new ushort[] { 5 }, Subjects(p.Due(30100)));          // 13000 is 100 ms after the sync
        Assert.Empty(p.Due(31000));
        Assert.Equal(new ushort[] { 6 }, Subjects(p.Due(31100)));          // the client's own build is never sent
        Assert.Equal(new ushort[] { 7, 8 }, Subjects(p.Due(33100)));
        Assert.True(p.Finished);
    }

    [Fact]
    public void AClientAheadOfTheRecordingPassesItsStepsAtOnce()
    {
        var p = Player();
        p.Start(0);
        p.Due(0);
        p.ClientSent(Ticket, 0);
        p.ClientSent(Loaded, 0);
        Assert.Equal(new ushort[] { 2, 3, 4 }, Subjects(p.Due(0)));
    }

    private static DemoPlayer Synchronised(long at)
    {
        var p = Player();
        p.Start(0);
        p.Due(0);
        p.ClientSent(Ticket, 0);
        p.ClientSent(Loaded, 0);
        p.Due(0);
        p.ClientSent(Synced, at);
        return p;
    }

    [Fact]
    public void AHigherRateFeedsFaster()
    {
        var p = Synchronised(0);
        p.SetRate(4f, 0);
        Assert.Equal(new ushort[] { 5, 6 }, Subjects(p.Due(275)));         // 1100 ms of recording in 275
        Assert.Equal(4f, p.Rate);
    }

    [Fact]
    public void ChangingTheRateKeepsThePlaceInTheRecording()
    {
        var p = Synchronised(0);
        p.Due(1100);                                                       // 12900 + 1100 = 14000
        p.SetRate(0.5f, 1100);
        Assert.Empty(p.Due(2000));                                         // 14450
        Assert.Equal(new ushort[] { 7 }, Subjects(p.Due(3100)));            // 15000
    }

    [Fact]
    public void TheRecordedGamesRateRunsTheRecordedClockFromWhereItIs()
    {
        var p = Synchronised(0);
        p.Due(1100);                                                       // 14000
        p.SetRecordedRate(1.3f, 1100);
        p.SetRate(2f, 1100);
        Assert.Equal(14000 + 1000 * 2.6, p.RecordedNow(2100), 3);
        Assert.Equal(1.3f, p.RecordedRate);
        // Its pause (rate 0) leaves the pace as it was.
        p.SetRecordedRate(0f, 2100);
        Assert.Equal(1.3f, p.RecordedRate);
    }

    [Fact]
    public void APauseStopsTheRecordingsClock()
    {
        var p = Synchronised(0);
        p.Pause(100);
        Assert.Empty(p.Due(5000));
        p.Resume(5000);
        // The recording stood at 13000 when paused: record 5 is due as play goes on.
        Assert.Equal(new ushort[] { 5 }, Subjects(p.Due(5000)));
        Assert.Empty(p.Due(5900));
    }

    [Fact]
    public void ARateOutsideHalfToEightIsRefused()
    {
        var p = Synchronised(0);
        Assert.Throws<ArgumentOutOfRangeException>(() => p.SetRate(0f, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => p.SetRate(16f, 0));
    }

    [Fact]
    public void AStartPointPastTheSyncSendsWhatComesBeforeItAtOnce()
    {
        var p = Player();
        p.StartAt = 14500;
        p.Start(0);
        p.Due(0);
        p.ClientSent(Ticket, 0);
        p.ClientSent(Loaded, 0);
        p.Due(0);
        p.ClientSent(Synced, 1000);
        Assert.Equal(new ushort[] { 5, 6 }, Subjects(p.Due(1000)));
        Assert.Equal(14500, p.RecordedNow(1000));
        Assert.Equal(new ushort[] { 7 }, Subjects(p.Due(1500)));
    }

    [Fact]
    public void AStartPointBeforeTheSyncChangesNothing()
    {
        var p = Player();
        p.StartAt = 100;
        p.Start(0);
        p.Due(0);
        p.ClientSent(Ticket, 0);
        p.ClientSent(Loaded, 0);
        p.Due(0);
        p.ClientSent(Synced, 1000);
        Assert.Equal(12900, p.RecordedNow(1000));
    }

    [Fact]
    public void ASeekAheadSendsWhatComesBeforeItAndPlays()
    {
        var p = Synchronised(1000);
        p.Due(1000);
        p.Pause(1100);
        Assert.True(p.Seek(15500, 1200));
        Assert.False(p.Paused);
        Assert.Equal(new ushort[] { 5, 6, 7 }, Subjects(p.Due(1200)));
        Assert.Equal(15500, p.RecordedNow(1200));
    }

    [Fact]
    public void ASeekBackOrBeforeTheClockRunsDoesNothing()
    {
        var p = Synchronised(1000);
        Assert.False(p.Seek(12000, 1000));
        var fresh = Player();
        fresh.Start(0);
        Assert.False(fresh.Seek(15000, 0));
    }

    [Fact]
    public void AFrozenClockSendsWhatWasDueByThenAndNothingAfterUntilThawed()
    {
        var p = Synchronised(1000);
        p.Seek(14500, 1000);
        p.Freeze(1000);
        Assert.True(p.Frozen);
        Assert.Equal(new ushort[] { 5 }, Subjects(p.Due(1000, most: 1)));
        // However long the catch-up takes, the clock stands at the point.
        Assert.Equal(new ushort[] { 6 }, Subjects(p.Due(60000)));
        Assert.Equal(14500, p.RecordedNow(60000));
        Assert.Empty(p.Due(61000));
        p.Thaw(61000);
        Assert.Equal(14500, p.RecordedNow(61000));
        Assert.Equal(new ushort[] { 7 }, Subjects(p.Due(61500)));
    }

    [Fact]
    public void AJumpGoesEitherWayFromTheRecordItNames()
    {
        var p = Synchronised(1000);
        Assert.True(p.JumpTo(14500, 6, 2000));
        Assert.Equal(new ushort[] { 5, 6 }, Subjects(p.Due(2000)));
        Assert.True(p.JumpTo(13200, 6, 3000));
        Assert.Equal(13200, p.RecordedNow(3000));
        Assert.Equal(new ushort[] { 5 }, Subjects(p.Due(3000)));
        Assert.True(p.JumpTo(15500, 10, 4000));
        Assert.Equal(new ushort[] { 7 }, Subjects(p.Due(4000)));
        // Never before timed playback, nor before the clock runs.
        Assert.False(p.JumpTo(13000, 5, 5000));
        var fresh = Player();
        fresh.Start(0);
        Assert.False(fresh.JumpTo(15000, 6, 0));
    }

    [Fact]
    public void PlaybackWaitsBeforeARecordItMayNotSendYet()
    {
        var p = Player();
        var ready = false;
        p.Admits = (_, name) => name != "Map" || ready;
        p.Start(0);
        Assert.Equal(new ushort[] { 1 }, Subjects(p.Due(0)));
        p.ClientSent(Ticket, 0);
        Assert.Equal(new ushort[] { 2 }, Subjects(p.Due(100)));
        Assert.Empty(p.Due(5000));
        ready = true;
        Assert.Equal(new ushort[] { 3 }, Subjects(p.Due(5100)));
    }

    [Fact]
    public void ALongCatchUpIsSpreadOverCalls()
    {
        var p = Synchronised(1000);
        p.Seek(16500, 1000);
        Assert.Equal(new ushort[] { 5, 6 }, Subjects(p.Due(1000, most: 2)));
        Assert.Equal(new ushort[] { 7, 8 }, Subjects(p.Due(1000, most: 2)));
    }

    [Fact]
    public void TheRecordedClockStartsAtTheSyncAndFollowsTheRate()
    {
        var p = Synchronised(1000);
        Assert.Equal(12900, p.RecordedNow(1000));
        Assert.Equal(13900, p.RecordedNow(2000));
    }
}

public class DemoPlayerHoldTests
{
    [Fact]
    public void AnsweringAHoldDoesNotPassTheClientStepAfterIt()
    {
        // The welcome, then straight away the recorded client's loading step.
        var records = new List<DemoRecord>
        {
            new() { Kind = DemoKind.Server, Tag = 0, Subject = 1, Tick = 0, Payload = new byte[] { 1 } },
            new() { Kind = DemoKind.Client, Tag = 1, Subject = 10, Tick = 100, Payload = new byte[] { 1 } },
            new() { Kind = DemoKind.Server, Tag = 2, Subject = 2, Tick = 200, Payload = new byte[] { 1 } },
        };
        var p = new DemoPlayer(records, r => r.Subject == 1 ? "Welcome" : r.Subject == 10 ? "Loaded" : "Other",
            syncs: new[] { "Loaded" }, timedFrom: "Synced", holds: new[] { ("Welcome", "Ticket") });
        p.Start(0);
        p.Due(0);
        p.ClientSent("Ticket", 0);
        Assert.Empty(p.Due(0));
        Assert.Equal("Loaded", p.WaitingFor);
    }
}

public class DemoPlayerReconnectTests
{
    private static DemoRecord S(ushort subject, long tick) => new() { Kind = DemoKind.Server, Tag = 2, Subject = subject, Tick = tick, Payload = new byte[] { 1 } };
    private static DemoRecord C(ushort subject, long tick) => new() { Kind = DemoKind.Client, Tag = 1, Subject = subject, Tick = tick, Payload = new byte[] { 1 } };

    private static string Name(DemoRecord r) => (r.Kind, r.Subject) switch
    {
        (DemoKind.Server, 1) => "Welcome",
        (DemoKind.Client, 10) => "Loaded",
        (DemoKind.Client, 11) => "Synced",
        _ => "Other",
    };

    private static DemoPlayer Player(IReadOnlyList<DemoRecord> records, long holdLimit = 60000) =>
        new(records, Name, syncs: new[] { "Loaded", "Synced" }, timedFrom: "Synced", holds: new[] { ("Welcome", "Ticket") }, holdLimitMillis: holdLimit);

    // A game whose player lost the connection at 20 s and joined again: the recording holds a
    // second welcome and second loading steps.
    private static List<DemoRecord> Reconnected() => new()
    {
        S(1, 0), C(10, 100), C(11, 1000), S(2, 1500), S(1, 20000), C(10, 20100), C(11, 21000), S(3, 21500),
    };

    private static DemoPlayer Playing()
    {
        var p = Player(Reconnected());
        p.Start(0);
        p.Due(0);
        p.ClientSent("Ticket", 0);
        p.ClientSent("Loaded", 0);
        p.ClientSent("Synced", 0);
        // The early steps are passed and the clock synced at 1000 when playback next runs.
        Assert.Empty(p.Due(0));
        return p;
    }

    [Fact]
    public void ASecondWelcomeIsNeverSent()
    {
        var p = Playing();
        var sent = p.Due(30000).Select(r => r.Subject).ToList();
        Assert.DoesNotContain(sent, s => s == 1);
    }

    [Fact]
    public void LoadingStepsAfterTheClockSyncDoNotHold()
    {
        var p = Playing();
        Assert.Equal(new ushort[] { 2, 3 }, p.Due(30000).Select(r => r.Subject));
        Assert.Null(p.WaitingFor);
        Assert.True(p.Finished);
    }

    [Fact]
    public void AHoldPassesAfterItsLimit()
    {
        var p = Player(new List<DemoRecord> { S(1, 0), S(2, 0) }, holdLimit: 5000);
        p.Start(0);
        p.Due(0);
        Assert.Equal("Ticket", p.WaitingFor);
        Assert.Empty(p.Due(4999));
        Assert.Equal(new ushort[] { 2 }, p.Due(5000).Select(r => r.Subject));
        Assert.Equal(1, p.HoldsTimedOut);
    }
}

public class PlaybackStartTests
{
    private static DemoRecord R(string name, long tick) => new() { Kind = DemoKind.Server, Tag = 2, Subject = 1, Tick = tick, Payload = new byte[] { 1 }, Dev = name };

    private static long? Countdown(params DemoRecord[] records) => PlaybackStart.Countdown(records, r => r.Dev!);

    // ProLeak's own line, recorded with the tick the client's clock read.
    private static DemoRecord Dev(long tick) => new() { Kind = DemoKind.Dev, Tick = tick, Dev = "InitMessage" };

    [Fact]
    public void TheCountdownStartsWhenTheWaveIsSetAgainAfterTheGameStarted()
    {
        // An official game: the wave is set with the start, then again 32 seconds later.
        Assert.Equal(42300, Countdown(R("SetWaveNumberMessage", 10250), R("GameStartedMessage", 10250), R("SetWaveNumberMessage", 42300)));
    }

    [Fact]
    public void ARecordingWhoseClockStartedAgainWithTheGameCountsDownWhereTheServersClockResumes()
    {
        // An official 4v4: the recorded clock went from 10600 back to 100 at the start and read
        // the server's again at 39100; wave 3's build phase came at 300.
        var records = new[]
        {
            R("SetWaveNumberMessage", 10600), R("GameStartedMessage", 10600), Dev(10600), R("SyncTimeHeartbeatMessage", 100),
            R("SetWaveNumberMessage", 300), Dev(300), R("SetWaveTimeMessage", 300), R("ForceSyncUnitBatchMessage", 39100),
            R("SetWaveNumberMessage", 96200),
        };
        Assert.Equal(5, GameStartClock.Mend(records, r => r.Dev!));
        Assert.Equal(new long[] { 10600, 10600, 39100, 39100, 39100, 39100, 39100, 39100, 96200 }, records.Select(r => r.Tick));
        Assert.Equal(39100, Countdown(records));
    }

    [Fact]
    public void AClockThatRunsOnThroughTheStartIsLeftAlone()
    {
        var records = new[] { R("SetWaveNumberMessage", 10250), R("GameStartedMessage", 10250), R("SetWaveNumberMessage", 42300) };
        Assert.Equal(0, GameStartClock.Mend(records, r => r.Dev!));
        Assert.Equal(new long[] { 10250, 10250, 42300 }, records.Select(r => r.Tick));
        // Cut before the clock reads the server's again, or without a start: nothing to mend.
        var cut = new[] { R("GameStartedMessage", 10600), R("SetWaveNumberMessage", 300) };
        Assert.Equal(0, GameStartClock.Mend(cut, r => r.Dev!));
        Assert.Equal(300, cut[1].Tick);
        Assert.Equal(0, GameStartClock.Mend(new[] { R("SetWaveNumberMessage", 300) }, r => r.Dev!));
    }

    [Fact]
    public void ARecordingWithoutItHasNone()
    {
        Assert.Null(Countdown(R("SetWaveNumberMessage", 100), R("GameStartedMessage", 10250)));
        Assert.Null(Countdown(R("SetWaveNumberMessage", 42300)));
    }

    private static readonly int[] Four = { 1, 2, 5, 6 };

    private static PlayerConnection C(int player, long tick, bool connected) => new(player, tick, connected);

    [Fact]
    public void EveryoneThereAtTheCountdownStartsItThere()
    {
        // As recorded: each player connected well before the countdown, one never shown at all.
        Assert.Equal(26900, PlaybackStart.WatchFrom(26900, 114700, Four, new[] { C(1, 1700, true), C(2, 2500, true), C(5, 7300, true) }));
    }

    [Fact]
    public void APlayerMissingAtTheCountdownIsWaitedFor()
    {
        var connections = new[] { C(1, 24400, true), C(2, 24400, false), C(2, 51000, true), C(5, 24400, false), C(5, 40000, true) };
        Assert.Equal(51000, PlaybackStart.WatchFrom(26900, 114700, Four, connections));
    }

    [Fact]
    public void APlayerStillMissingThirtySecondsBeforeTheFightIsNoLongerWaitedFor()
    {
        Assert.Equal(114700 - PlaybackStart.LeftAtTheLatest, PlaybackStart.WatchFrom(26900, 114700, Four, new[] { C(6, 24400, false), C(6, 100000, true) }));
        Assert.Equal(114700 - PlaybackStart.LeftAtTheLatest, PlaybackStart.WatchFrom(26900, 114700, Four, new[] { C(6, 24400, false) }));
        // Without a fight to count back from, playback starts at the countdown.
        Assert.Equal(26900, PlaybackStart.WatchFrom(26900, null, Four, new[] { C(6, 24400, false) }));
    }

    [Fact]
    public void OnlyPeopleAreWaitedFor()
    {
        // Bots and the waves' players are never connected.
        Assert.Equal(26900, PlaybackStart.WatchFrom(26900, 114700, Four, new[] { C(3, 24400, false), C(9, 24400, false) }));
        Assert.True(PlaybackStart.IsPerson("491BC0973EA80E27"));
        foreach (var controller in new[] { "closed", "open", "npc", "_bot", "_closed", "", null })
        {
            Assert.False(PlaybackStart.IsPerson(controller));
        }
    }

    [Fact]
    public void AFightCloserThanThirtySecondsStartsAtTheCountdown()
    {
        Assert.Equal(26900, PlaybackStart.WatchFrom(26900, 40000, Four, new[] { C(6, 24400, false) }));
    }
}

public class FillTicksTests
{
    [Fact]
    public void AValueFilledInGoesOutAfterEveryValueSentBefore()
    {
        var ticks = new FillTicks();
        Assert.Equal(11650, ticks.After(1, 11650));
        // The recording's empty roll carries the game's clock, ahead of the recording's.
        ticks.Sent(1, 24500);
        Assert.Equal(24501, ticks.After(1, 11650));
        Assert.Equal(30000, ticks.After(1, 30000));
        Assert.Equal(11650, ticks.After(2, 11650));
    }

    [Fact]
    public void ValuesTheGameCutAwayNoLongerCount()
    {
        var ticks = new FillTicks();
        ticks.Sent(1, 24500);
        ticks.Sent(1, 970900);
        ticks.Cut(26900);
        Assert.Equal(24501, ticks.After(1, 11650));
    }
}
