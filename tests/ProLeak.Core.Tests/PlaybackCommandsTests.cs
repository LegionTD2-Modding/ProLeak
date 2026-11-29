using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

// The sandbox bar's buttons send chat lines; while a recording plays they control it.
public class PlaybackCommandsTests
{
    [Theory]
    [InlineData("-playback 2.0", "rate", 2f)]
    [InlineData("-playback 0.1", "rate", 0.125f)]        // the bar's slowest step is kept in range
    [InlineData("-playback 16.0", "rate", 8f)]
    [InlineData("-speed 4", "rate", 4f)]
    [InlineData("-start", "toggle", 0f)]
    [InlineData("-pause", "pause", 0f)]
    [InlineData("-resume", "resume", 0f)]
    [InlineData("-clear", "leave", 0f)]
    [InlineData("-leave", "leave", 0f)]
    [InlineData("-help", "help", 0f)]
    [InlineData("-overview", "overview", 1f)]
    [InlineData("-timeline", "timeline", 0f)]
    [InlineData("-numbers", "numbers", 0f)]
    [InlineData("-autotab", "autotab", 0f)]
    [InlineData("-autoview", "autoview", 0f)]
    [InlineData("-orthographic", "orthographic", 0f)]
    [InlineData("-cameras", "cameras", 0f)]
    [InlineData("-perspective", "perspective", 0f)]
    [InlineData("-standard", "overview", 0f)]
    public void ABarButtonOrATypedLineIsAControl(string line, string op, float value)
    {
        var c = PlaybackCommands.Parse(line);
        Assert.NotNull(c);
        Assert.Equal((op, value), (c!.Value.Op, c.Value.Value));
    }

    [Theory]
    [InlineData("gg")]
    [InlineData("-playback")]
    [InlineData("-playback fast")]
    [InlineData("-lockwave")]
    [InlineData("")]
    public void AnythingElseIsNoControl(string line)
    {
        Assert.Null(PlaybackCommands.Parse(line));
    }
}

public class PlaybackEndTests
{
    [Fact]
    public void ARecordingLeftBeforeItsEndSaysSoWhenItRunsOut()
    {
        var text = ProLeak.Core.Recording.PlaybackEnd.Notice(new[] { "MapMessage", "UnitKeyframesBatchMessage" });
        Assert.Equal("The recording ends here: the game was left before it was over. Quit leaves.", text);
    }

    [Fact]
    public void ARecordingThatReachedTheEndScreenEndsOnIt()
    {
        Assert.Null(ProLeak.Core.Recording.PlaybackEnd.Notice(new[] { "MapMessage", "PostGameStatsMessage" }));
    }

    private static DemoRecord Server(long tick) => new() { Kind = DemoKind.Server, Tag = 2, Subject = 1, Tick = tick, Payload = new byte[] { 1 } };

    [Fact]
    public void AGameEndsAtItsEndScreenOrWhereItsRecordingStops()
    {
        var records = new[] { Server(1000), Server(2104000), Server(2104000), Server(2104900) };
        string Named(DemoRecord r) => r == records[2] ? "PostGameStatsMessage" : "Other";
        Assert.Equal(2104000, PlaybackEnd.EndOf(records, Named));
        Assert.Equal(2104900, PlaybackEnd.EndOf(records, _ => "Other"));
        Assert.True(PlaybackEnd.IsEndScreen("PostGameStatsMessage"));
    }

    [Fact]
    public void OnlyTheLastFightLoopingHoldsWhatComesFromTheGamesEndOn()
    {
        Assert.True(PlaybackEnd.Holds(loopRound: 21, lastFightRound: 21, recordTick: 2104000, end: 2104000));
        Assert.False(PlaybackEnd.Holds(loopRound: 21, lastFightRound: 21, recordTick: 2103900, end: 2104000));
        Assert.False(PlaybackEnd.Holds(loopRound: 20, lastFightRound: 21, recordTick: 2104000, end: 2104000));
        Assert.False(PlaybackEnd.Holds(loopRound: null, lastFightRound: 21, recordTick: 2104000, end: 2104000));
    }

}

public class SpectatorFeedTests
{
    [Theory]
    [InlineData("ShowMastermindVariantWindowMessage")]
    [InlineData("ShowRerollWindowMessage")]
    [InlineData("MakeSquaresBuildableMessage")]
    [InlineData("MatchmakingPlayerAllReadyMessage")]       // a spectator loads at once; a second load plays its sound twice
    [InlineData("MatchmakingPlayerReadyMessage")]
    [InlineData("LoadViewMessage")]                         // the legion pick the server opened for the player
    [InlineData("UpdateBuildCursorMessage")]                // a teammate's aim with their name over it
    [InlineData("AddMatchModifierMessage")]                 // the player's trophies (reached wave 21, Unbreakable)
    [InlineData("UpdateResearchLevelMessage")]              // each one more king upgrade on the top bar, past its frame
    [InlineData("SetResearchLevelsMessage")]
    public void TheRecordedPlayersOwnPromptsAreLeftOutForASpectator(string name)
    {
        Assert.True(ProLeak.Core.Recording.SpectatorFeed.LeavesOut(name));
    }

    [Theory]
    [InlineData("UnitKeyframesBatchMessage")]
    [InlineData("UpdatePlayerRollsTimelineMessage")]
    [InlineData("PostGameStatsMessage")]
    [InlineData("SetHudSourceMessage")]          // it also places the kings on the top bar
    [InlineData("RefreshAutosendStatusMessage")] // the recorded team's send decisions, which the server also tells spectators
    [InlineData("SyncQueueStateMessage")]        // the recorded team's queued workers, sends and king upgrades
    [InlineData("")]
    public void EverythingElseIsSent(string name)
    {
        Assert.False(ProLeak.Core.Recording.SpectatorFeed.LeavesOut(name));
    }

    [Fact]
    public void TheFogIsLeftOutAndOnlyTheHidesThatComeWithItAreHeld()
    {
        Assert.True(ProLeak.Core.Recording.SpectatorFeed.LeavesOut("SetRegionHiddenMessage"));
        Assert.True(ProLeak.Core.Recording.SpectatorFeed.LeavesOut("SetRegionVisibleMessage"));
        var records = new[]
        {
            (176300L, "ForceHideUnitMessage"), (176400L, "SetRegionHiddenMessage"), (176400L, "ForceHideUnitMessage"),
            (176400L, "UnitKilledEventMessage"), (176400L, "ForceHideUnitMessage"), (178800L, "ForceHideUnitMessage"),
        };
        Assert.Equal(new[] { 2, 4 }, ProLeak.Core.Recording.SpectatorFeed.Held(records));
    }
}

public class PlaybackLoadingTests
{
    [Fact]
    public void TheLogoShowsFromTheMapUntilTheGameStarts()
    {
        Assert.True(ProLeak.Core.Recording.PlaybackLoading.Of("MapMessage"));
        Assert.False(ProLeak.Core.Recording.PlaybackLoading.Of("GameStartedMessage"));
    }

    [Theory]
    [InlineData("GameServerWelcomeMessage")]
    [InlineData("RefreshLoadingProgressMessage")]
    [InlineData("UnitKeyframesBatchMessage")]
    [InlineData("")]
    public void OtherMessagesLeaveTheLogoAsItIs(string name)
    {
        Assert.Null(ProLeak.Core.Recording.PlaybackLoading.Of(name));
    }
}

public class PlaybackBarTests
{
    [Theory]
    [InlineData("pause", 0f, "pause", 0f)]
    [InlineData("play", 0f, "resume", 0f)]
    [InlineData("rate", 2f, "rate", 2f)]
    [InlineData("rate", 0.125f, "rate", 0.125f)]
    [InlineData("rate", 3.2f, "rate", 4f)]                 // a point between notches goes to the nearest
    [InlineData("rate", 0.2f, "rate", 0.25f)]
    [InlineData("rate", 100f, "rate", 8f)]
    [InlineData("seek", 312f, "seek", 312f)]
    [InlineData("previous", 0f, "previous", 0f)]
    [InlineData("next", 0f, "next", 0f)]
    [InlineData("phase", 0f, "phase", 0f)]
    [InlineData("loop", 0f, "loop", 0f)]
    [InlineData("quit", 0f, "leave", 0f)]
    [InlineData("overview", 1f, "overview", 1f)]
    [InlineData("overview", 0f, "overview", 0f)]
    [InlineData("timeline", 0f, "timeline", 0f)]
    public void EachPressAsksForItsControl(string button, float value, string op, float expected)
    {
        Assert.Equal((op, expected), ProLeak.Core.Recording.PlaybackBar.Control(button, value)!.Value);
    }

    // The play bar's page names its presses; each one asks for a control.
    [Fact]
    public void EveryPressOfThePageAsksForAControl()
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "versions.yml"))) { dir = Path.GetDirectoryName(dir)!; }
        var page = File.ReadAllText(Path.Combine(dir, "ui", "playbar.js"));
        var presses = Regex.Matches(page, @"\b(?:control|act|jump)\(([^)]*)\)").Cast<Match>()
            .SelectMany(call => Regex.Matches(call.Groups[1].Value, "'([a-z]+)'").Cast<Match>().Select(m => m.Groups[1].Value))
            .Distinct().ToList();
        Assert.Contains("timeline", presses);
        Assert.Contains("pause", presses);
        Assert.Contains("phase", presses);
        Assert.Contains("loop", presses);
        Assert.All(presses, p => Assert.NotNull(ProLeak.Core.Recording.PlaybackBar.Control(p, 1f)));
    }

    [Theory]
    [InlineData("eval", 0f)]
    [InlineData("help", 0f)]
    [InlineData("seek", -5f)]
    public void AnythingElseAsksForNothing(string button, float value)
    {
        Assert.Null(ProLeak.Core.Recording.PlaybackBar.Control(button, value));
    }

    [Fact]
    public void TheSliderRunsFromAnEighthToEightTimesWithOneInTheMiddle()
    {
        Assert.Equal(new[] { 0.125f, 0.25f, 0.5f, 1f, 2f, 4f, 8f }, ProLeak.Core.Recording.PlaybackBar.Rates);
        Assert.Equal(DemoPlayer.SlowestRate, ProLeak.Core.Recording.PlaybackBar.Rates[0]);
        Assert.Equal(DemoPlayer.FastestRate, ProLeak.Core.Recording.PlaybackBar.Rates[6]);
    }

    [Theory]
    [InlineData("game", true)]
    [InlineData("gamemenu", false)]
    [InlineData("postgame", false)]
    [InlineData("loggingin", false)]
    [InlineData("loading", false)]
    [InlineData(null, false)]
    public void TheBarShowsOnlyOverTheMatchItself(string? view, bool shows) =>
        Assert.Equal(shows, PlaybackBar.ShowsIn(view));

}

public class RecordedBotsTests
{
    private static ProLeak.Core.Recording.DemoHeader Header(bool local) => new()
    {
        Local = local, SlotIds = new[] { "_closed", "ABCDEF0123456789", "_bot", "_open", "_open", "_bot", "_bot", "_open", "_open" },
    };

    [Fact]
    public void ALocalGamesBotsAreProLeaksOwn()
    {
        Assert.True(ProLeak.Core.Recording.RecordedBots.IsProLeakBot(Header(local: true), 2));
        Assert.True(ProLeak.Core.Recording.RecordedBots.IsProLeakBot(Header(local: true), 6));
    }

    [Fact]
    public void PlayersOpenLanesAndAnOfficialGamesBotsAreNot()
    {
        Assert.False(ProLeak.Core.Recording.RecordedBots.IsProLeakBot(Header(local: true), 1));
        Assert.False(ProLeak.Core.Recording.RecordedBots.IsProLeakBot(Header(local: true), 3));
        Assert.False(ProLeak.Core.Recording.RecordedBots.IsProLeakBot(Header(local: true), 40));
        Assert.False(ProLeak.Core.Recording.RecordedBots.IsProLeakBot(Header(local: false), 2));
    }
}

public class HeartbeatFeedTests
{
    [Fact]
    public void OfHeartbeatsDueInOneFrameOnlyTheLastGoesOut()
    {
        // A 250 ms frame at 8x: 2 s of records due at once, two heartbeats among them. The game's
        // clock stands past the first's time by more than half a second, and would go back to it.
        var names = new[] { "UnitKeyframesBatchMessage", "SyncTimeHeartbeatMessage", "ForceSyncUnitBatchMessage", "SyncTimeHeartbeatMessage", "UnitKeyframesBatchMessage" };
        Assert.Equal(new[] { 1 }, HeartbeatFeed.Stale(names));
    }

    [Fact]
    public void ALoneHeartbeatGoesOut()
    {
        Assert.Empty(HeartbeatFeed.Stale(new[] { "UnitKeyframesBatchMessage", "SyncTimeHeartbeatMessage" }));
        Assert.Empty(HeartbeatFeed.Stale(new[] { "SyncTimeHeartbeatMessage" }));
        Assert.Empty(HeartbeatFeed.Stale(System.Array.Empty<string>()));
    }
}

public class SeekFeedTests
{
    [Theory]
    [InlineData("AutoAttackMissileBatchMessage")]
    [InlineData("PlayGlobalSoundMessage")]
    [InlineData("CreateFloatingTextMessage")]
    [InlineData("DisplayGameTextMessage")]
    public void WhatPassesAsItIsShownIsLeftOutOfASkip(string name) => Assert.True(SeekFeed.Passes(name));

    [Theory]
    [InlineData("ForceSyncUnitBatchMessage")]
    [InlineData("UnitKeyframesBatchMessage")]
    [InlineData("ForceHideUnitMessage")]
    [InlineData("UpdatePlayerGoldTimelineMessage")]
    [InlineData("ConsoleLogMessage")]
    [InlineData("SyncTimeHeartbeatMessage")]
    public void WhatStaysIsStillSent(string name) => Assert.False(SeekFeed.Passes(name));

    [Fact]
    public void EveryNameIsAMessageOfTheGame()
    {
        var names = ProLeak.Core.Net.MessageTable.Embedded().Keys.Select(k => k.Substring(k.LastIndexOf('.') + 1)).ToHashSet();
        Assert.All(SeekFeed.Names, n => Assert.Contains(n, names));
    }
}
