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
        Assert.Equal("The recording ends here: the game was left before it was over. Clear leaves.", text);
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
