using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaybackSeekTests
{
    [Fact]
    public void AJumpAheadIsTakenOnce()
    {
        var seek = new PlaybackSeek();
        seek.Ahead(90000);
        Assert.Equal(90000, seek.TakeAhead());
        Assert.Null(seek.TakeAhead());
    }

    [Fact]
    public void AJumpPlaysOnFromItsKeyframeToThePoint()
    {
        // Playing: from the keyframe to the point; on the keyframe itself, no hold.
        Assert.Equal(60000, PlaybackSeek.Until(keyframe: 50000, target: 60000, paused: false));
        Assert.Null(PlaybackSeek.Until(keyframe: 50000, target: 50000, paused: false));
        // Paused: at least far enough past the keyframe for the game to settle there.
        Assert.Equal(50000 + PlaybackSeek.SettleMillis, PlaybackSeek.Until(keyframe: 50000, target: 50000, paused: true));
        Assert.Equal(60000, PlaybackSeek.Until(keyframe: 50000, target: 60000, paused: true));
    }

    [Fact]
    public void AHoldEndsOnlyOnceTheGameRanToItsPoint()
    {
        var seek = new PlaybackSeek();
        seek.Hold(51000, 900000, 2f, pause: true);
        Assert.True(seek.Holding);
        Assert.True(seek.PausesAfter);
        Assert.False(seek.Settled(50000, drained: true, finished: false));
        Assert.False(seek.Settled(51000, drained: false, finished: false));
        Assert.True(seek.Settled(51000, drained: true, finished: false));
        Assert.Equal(2f, seek.Release());
        Assert.False(seek.Holding);
    }

    [Fact]
    public void AHoldMadeWhileHoldingKeepsHowTheFirstEnds()
    {
        var seek = new PlaybackSeek();
        seek.Hold(51000, 900000, 0.5f, pause: true);
        // The second sees the fast pace as the player's rate, and playback as playing.
        seek.Hold(21000, 900000, 8f, pause: false);
        Assert.Equal(0.5f, seek.HeldRate);
        Assert.True(seek.PausesAfter);
        Assert.True(seek.Settled(21000, drained: true, finished: false));
    }

    [Fact]
    public void ARecordingThatRunsOutEndsTheHold()
    {
        var seek = new PlaybackSeek();
        seek.Hold(51000, 50400, 1f, pause: false);
        Assert.True(seek.Settled(50400, drained: true, finished: false));
        var other = new PlaybackSeek();
        other.Hold(51000, 900000, 1f, pause: false);
        Assert.True(other.Settled(50100, drained: true, finished: true));
    }

    [Fact]
    public void TheRateChangesWhatAHoldEndsAtOnly()
    {
        var seek = new PlaybackSeek();
        Assert.False(seek.Rate(4f));
        seek.Hold(51000, 900000, 1f, pause: false);
        Assert.True(seek.Rate(4f));
        Assert.Equal(4f, seek.Release());
    }
}
