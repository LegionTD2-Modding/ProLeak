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
    public void TheGamesClockStandsWhileTheRecordingsDoes()
    {
        var trim = new ClockTrim();
        // A jump at the fastest rate: the game's clock waits while the game reads the point's
        // state, then runs at that rate with the recording.
        Assert.Equal(0f, trim.Rate(8f, recordingStands: true));
        Assert.Equal(8f, trim.Rate(8f, recordingStands: false));
        Assert.Equal(0f, trim.Rate(0f, recordingStands: false));
        Assert.True(trim.Heartbeat(50000, 50300));
        Assert.Equal(7.6f, trim.Rate(8f, recordingStands: false), 3);
    }

    [Fact]
    public void AHeartbeatTheClockIsWellPastWouldSetItBack()
    {
        // After a jump's long frame at 8x: the game and the recording at 1636300, a heartbeat of
        // 1635100 going out only now.
        Assert.True(ClockTrim.SetsBack(1635100, 1636300, 1636300));
        Assert.False(ClockTrim.SetsBack(1636100, 1636300, 1636300));
        Assert.False(ClockTrim.SetsBack(1635800, 1636300, 1636300));
        // Behind, the game moves its clock on: never back.
        Assert.False(ClockTrim.SetsBack(1637100, 1636300, 1637100));
    }

    [Fact]
    public void AGameAheadOfARecordingOnTimeGetsItsHeartbeats()
    {
        // A replay's start: the game's clock 800 ms ahead, each heartbeat going out as recorded.
        // Each one held back would leave the game ahead for good; it sets its clock back once.
        for (var beat = 41100L; beat <= 46100; beat += 1000)
        {
            Assert.False(ClockTrim.SetsBack(beat, beat + 800, beat + 20));
        }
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
