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

    [Fact]
    public void ACatchUpAtNormalSpeedNeverSpeedsUp()
    {
        var pace = new HoldPace(8f);
        long now = 0;
        pace.Begin(now, CatchUp.Normal);
        Assert.Equal(1f, pace.Rate);
        Assert.Null(Run(pace, 5, ref now, 3000));
        Assert.Equal(1f, pace.Rate);
    }

    [Fact]
    public void TheFastestCatchUpKeepsTheFastestRateWhateverTheFrames()
    {
        var pace = new HoldPace(8f);
        long now = 0;
        pace.Begin(now, CatchUp.Fastest);
        Assert.Null(Run(pace, 500, ref now, 10000));
        Assert.Equal(8f, pace.Rate);
    }

    [Fact]
    public void AHarderCatchUpLetsFramesRunLongerBeforeTheRateDrops()
    {
        // Frames of 60 ms: Smooth halves, Balanced keeps 8x; frames of 90 ms: Balanced halves, Fast keeps 8x.
        float After(CatchUp c, long frame)
        {
            var pace = new HoldPace(8f);
            long now = 0;
            pace.Begin(now, c);
            Run(pace, frame, ref now, 2000);
            return pace.Rate;
        }
        Assert.Equal(new[] { 4f, 8f, 4f, 8f }, new[] { After(CatchUp.Smooth, 60), After(CatchUp.Balanced, 60), After(CatchUp.Balanced, 90), After(CatchUp.Fast, 90) });
    }
}
