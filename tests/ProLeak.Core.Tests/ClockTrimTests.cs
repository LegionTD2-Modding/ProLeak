using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class ClockTrimTests
{
    [Fact]
    public void AClockAheadOfTheRecordingSlowsUntilItStandsWhereALiveGamesWould()
    {
        var trim = new ClockTrim();
        // 300 ms past the heartbeat's time (what replays measured): it slows.
        Assert.True(trim.Heartbeat(50000, 50300));
        Assert.Equal(1.9f, trim.Rate(2f), 3);
        Assert.False(trim.Heartbeat(51000, 51200));
        // Back to a live game's 100 ms: full speed.
        Assert.True(trim.Heartbeat(52000, 52100));
        Assert.Equal(2f, trim.Rate(2f));
    }

    [Fact]
    public void ALittleAheadIsLeftAlone()
    {
        var trim = new ClockTrim();
        Assert.False(trim.Heartbeat(50000, 50200));
        Assert.False(trim.Heartbeat(50000, 49900));
        Assert.False(trim.Slowing);
    }
}
