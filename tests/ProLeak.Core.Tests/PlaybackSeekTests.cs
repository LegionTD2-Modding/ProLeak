using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class PlaybackSeekTests
{
    [Fact]
    public void AJumpBackDropsAJumpAheadNotYetLanded()
    {
        var seek = new PlaybackSeek();
        seek.Ahead(90000);
        seek.Back(30000, 2);
        Assert.Null(seek.TakeAhead());
        Assert.Null(seek.TakeBack());
        Assert.Null(seek.TakeBack());
        Assert.Equal(30000, seek.TakeBack());
    }

    [Fact]
    public void AJumpAheadDropsAJumpBackStillWaiting()
    {
        var seek = new PlaybackSeek();
        seek.Back(30000, 2);
        seek.Ahead(90000);
        Assert.Null(seek.BackTo);
        Assert.Equal(90000, seek.TakeAhead());
        Assert.Null(seek.TakeAhead());
    }

    [Fact]
    public void APausedSeekPausesOnlyOnceTheGameRanPastThePoint()
    {
        var seek = new PlaybackSeek();
        seek.Hold(50000, 900000, 2f);
        Assert.True(seek.Holding);
        Assert.False(seek.Settled(50000, drained: true, finished: false));
        Assert.False(seek.Settled(50000 + PlaybackSeek.SettleMillis, drained: false, finished: false));
        Assert.True(seek.Settled(50000 + PlaybackSeek.SettleMillis, drained: true, finished: false));
        Assert.Equal(2f, seek.Release());
        Assert.False(seek.Holding);
    }

    [Fact]
    public void ASeekMadeWhileSettlingKeepsTheWatchersRate()
    {
        var seek = new PlaybackSeek();
        seek.Hold(50000, 900000, 0.5f);
        // The second sees the fast pace as the player's rate, and playback as playing.
        seek.Hold(20000, 900000, 8f);
        Assert.Equal(0.5f, seek.HeldRate);
        Assert.True(seek.Settled(21000, drained: true, finished: false));
    }

    [Fact]
    public void ARecordingThatRunsOutSettlesTheHold()
    {
        var seek = new PlaybackSeek();
        seek.Hold(50000, 50400, 1f);
        Assert.True(seek.Settled(50400, drained: true, finished: false));
        var other = new PlaybackSeek();
        other.Hold(50000, 900000, 1f);
        Assert.True(other.Settled(50100, drained: true, finished: true));
    }

    [Fact]
    public void TheRateChangesWhatAHeldSeekPausesAtOnly()
    {
        var seek = new PlaybackSeek();
        Assert.False(seek.Rate(4f));
        seek.Hold(50000, 900000, 1f);
        Assert.True(seek.Rate(4f));
        Assert.Equal(4f, seek.Release());
    }
}
