using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class PlaybackCatchUpTests
{
    [Fact]
    public void AJumpWaitsUntilTheGameHasReadEverythingItSent()
    {
        var c = new PlaybackCatchUp();
        c.Wait(sent: 5000, read: 100, now: 0);
        Assert.True(c.Waiting);
        Assert.True(c.Tick(read: 4999, now: 10));
        Assert.False(c.Tick(read: 5000, now: 20));
        Assert.False(c.Waiting);
        Assert.False(c.GaveUp);
    }

    [Fact]
    public void NothingSentBeyondWhatWasReadIsNoWait()
    {
        var c = new PlaybackCatchUp();
        c.Wait(sent: 100, read: 100, now: 0);
        Assert.False(c.Waiting);
    }

    [Fact]
    public void AGameStillReadingIsWaitedForHoweverLongItTakes()
    {
        var c = new PlaybackCatchUp();
        c.Wait(sent: 100000, read: 0, now: 0);
        var read = 0L;
        for (var now = 0L; now < 60000; now += 1000)
        {
            read += 1000;
            Assert.True(c.Tick(read, now));
        }
    }

    [Fact]
    public void AGameThatReadsNothingForAWhileIsWaitedForNoLonger()
    {
        var c = new PlaybackCatchUp();
        c.Wait(sent: 100, read: 10, now: 0);
        Assert.True(c.Tick(read: 50, now: 1000));
        Assert.True(c.Tick(read: 50, now: 1000 + PlaybackCatchUp.StallMillis - 1));
        Assert.False(c.Tick(read: 50, now: 1000 + PlaybackCatchUp.StallMillis));
        Assert.True(c.GaveUp);
        Assert.False(c.Waiting);
    }

    [Fact]
    public void ALaterMarkKeepsTheWaitAndMovesItsEnd()
    {
        var c = new PlaybackCatchUp();
        c.Wait(sent: 100, read: 0, now: 0);
        c.Wait(sent: 300, read: 50, now: 10);
        Assert.Equal(300, c.Mark);
        Assert.True(c.Tick(read: 100, now: 20));
        Assert.False(c.Tick(read: 300, now: 30));
    }
}
