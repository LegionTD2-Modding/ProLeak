using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

// The sandbox bar's buttons send chat lines; while a recording plays they control it.
public class PlaybackCommandsTests
{
    [Theory]
    [InlineData("-playback 2.0", "rate", 2f)]
    [InlineData("-playback 0.3", "rate", 0.5f)]          // the bar's slowest step is kept in range
    [InlineData("-playback 16.0", "rate", 8f)]
    [InlineData("-speed 4", "rate", 4f)]
    [InlineData("-start", "toggle", 0f)]
    [InlineData("-pause", "pause", 0f)]
    [InlineData("-resume", "resume", 0f)]
    [InlineData("-clear", "leave", 0f)]
    [InlineData("-leave", "leave", 0f)]
    [InlineData("-help", "help", 0f)]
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
    public void TheRecordedPlayersOwnPromptsAreLeftOutForASpectator(string name)
    {
        Assert.True(ProLeak.Core.Recording.SpectatorFeed.LeavesOut(name));
    }

    [Theory]
    [InlineData("UnitKeyframesBatchMessage")]
    [InlineData("UpdatePlayerRollsTimelineMessage")]
    [InlineData("PostGameStatsMessage")]
    [InlineData("SetHudSourceMessage")]          // it also places the kings on the top bar
    [InlineData("")]
    public void EverythingElseIsSent(string name)
    {
        Assert.False(ProLeak.Core.Recording.SpectatorFeed.LeavesOut(name));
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
    [InlineData("pause", 1f, false, "pause", 0f)]
    [InlineData("play", 1f, true, "resume", 0f)]
    [InlineData("faster", 1f, false, "rate", 2f)]
    [InlineData("faster", 8f, false, "rate", 8f)]
    [InlineData("slower", 2f, false, "rate", 1f)]
    [InlineData("slower", 0.5f, false, "rate", 0.5f)]
    [InlineData("quit", 1f, false, "leave", 0f)]
    public void EachButtonAsksForItsControl(string button, float rate, bool paused, string op, float value)
    {
        Assert.Equal((op, value), ProLeak.Core.Recording.PlaybackBar.Control(button, rate, paused)!.Value);
    }

    [Fact]
    public void AnUnknownButtonAsksForNothing()
    {
        Assert.Null(ProLeak.Core.Recording.PlaybackBar.Control("eval", 1f, false));
        Assert.Null(ProLeak.Core.Recording.PlaybackBar.Control("help", 1f, false));
    }

    [Fact]
    public void QuitShowsOnlyOnceTheRecordingHasRunOut()
    {
        Assert.DoesNotContain("quit", ProLeak.Core.Recording.PlaybackBar.Buttons(paused: false, ended: false));
        Assert.Equal(new[] { "play", "slower", "faster", "quit" }, ProLeak.Core.Recording.PlaybackBar.Buttons(paused: true, ended: true));
        Assert.Equal(new[] { "pause", "slower", "faster" }, ProLeak.Core.Recording.PlaybackBar.Buttons(paused: false, ended: false));
    }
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
