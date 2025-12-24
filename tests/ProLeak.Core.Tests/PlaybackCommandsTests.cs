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
