using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaybackRepliesTests
{
    [Theory]
    [InlineData("autotab", true, "-autotab")]
    [InlineData("autotab", false, "-autotab")]
    [InlineData("autoview", true, "-autoview")]
    [InlineData("autoview", false, "-autoview")]
    [InlineData("timeline", true, "-timeline")]
    [InlineData("timeline", false, "-timeline")]
    [InlineData("numbers", true, "-numbers")]
    [InlineData("numbers", false, "-numbers")]
    [InlineData("orthographic", true, "-perspective")]
    [InlineData("orthographic", false, "-orthographic")]
    [InlineData("cameras", true, "-cameras")]
    [InlineData("cameras", false, "-cameras")]
    [InlineData("overview", true, "-standard")]
    [InlineData("overview", false, "-overview")]
    [InlineData("pause", true, "-resume")]
    public void EachCommandSaysWhatItDidAndHowToUndoIt(string op, bool on, string undo)
    {
        var line = PlaybackReplies.Line(op, on, 0f);
        Assert.NotNull(line);
        Assert.Contains(undo, line);
    }

    [Fact]
    public void TheSpeedSaysTheSpeedAndHowToGoBack()
    {
        Assert.Equal("Speed 2x. -speed 1 plays at normal speed.", PlaybackReplies.Line("rate", true, 2f));
        Assert.Equal("Speed 0.5x. -speed 1 plays at normal speed.", PlaybackReplies.Line("rate", true, 0.5f));
        Assert.Equal("Normal speed.", PlaybackReplies.Line("rate", true, 1f));
    }

    [Fact]
    public void LeavingAndHelpSayNothing()
    {
        Assert.Null(PlaybackReplies.Line("leave", true, 0f));
        Assert.Null(PlaybackReplies.Line("help", true, 0f));
    }
}
