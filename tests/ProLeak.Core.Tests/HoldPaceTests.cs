using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class HoldPaceTests
{
    // Frames of the given length from now, until a change or the given time: the time it changed, or null.
    private static long? Run(HoldPace pace, long frameMillis, ref long now, long until)
    {
        while (now < until)
        {
            now += frameMillis;
            if (pace.Next(frameMillis, now)) { return now; }
        }
        return null;
    }

    [Fact]
    public void LongFramesHalveTheRateDownToOnceAsFast()
    {
        var pace = new HoldPace(8f);
        long now = 0;
        pace.Begin(now);
        Assert.NotNull(Run(pace, 80, ref now, 2000));
        Assert.Equal(4f, pace.Rate);
        var changed = now;
        Assert.NotNull(Run(pace, 80, ref now, changed + 2000));
        // Each change waits for the frames to show the last.
        Assert.True(now - changed >= HoldPace.SettleMillis);
        Assert.Equal(2f, pace.Rate);
        Run(pace, 80, ref now, now + 2000);
        Run(pace, 80, ref now, now + 2000);
        Assert.Equal(HoldPace.Least, pace.Rate);
    }

    [Fact]
    public void ShortFramesBringTheRateBackToTheFastest()
    {
        var pace = new HoldPace(8f);
        long now = 0;
        pace.Begin(now);
        for (var i = 0; i < 3; i++) { Run(pace, 80, ref now, now + 2000); }
        Assert.Equal(HoldPace.Least, pace.Rate);
        for (var i = 0; i < 4; i++) { Run(pace, 10, ref now, now + 2000); }
        Assert.Equal(8f, pace.Rate);
        // At the fastest already: nothing more changes.
        Assert.Null(Run(pace, 10, ref now, now + 2000));
    }

    [Fact]
    public void OneLongFrameAmongShortOnesChangesNothing()
    {
        var pace = new HoldPace(8f);
        long now = 0;
        pace.Begin(now);
        Assert.Null(Run(pace, 16, ref now, 1000));
        now += 400;
        Assert.False(pace.Next(400, now));
        Assert.Null(Run(pace, 16, ref now, now + 1000));
        Assert.Equal(8f, pace.Rate);
    }

    [Fact]
    public void ANewHoldStartsAtTheFastest()
    {
        var pace = new HoldPace(8f);
        long now = 0;
        pace.Begin(now);
        Run(pace, 80, ref now, 2000);
        Assert.Equal(4f, pace.Rate);
        pace.Begin(now);
        Assert.Equal(8f, pace.Rate);
    }
}
