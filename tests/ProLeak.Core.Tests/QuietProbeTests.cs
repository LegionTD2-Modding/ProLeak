using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class QuietProbeTests
{
    [Fact]
    public void OutsideAGameItNeverAsks()
    {
        var probe = new QuietProbe(2);
        Assert.False(probe.MayAsk(inGame: false, now: 0));
        Assert.False(probe.MayAsk(inGame: false, now: 100));
    }

    [Fact]
    public void InAGameWithPlayersItAsksEveryFrame()
    {
        var probe = new QuietProbe(2);
        Assert.True(probe.MayAsk(inGame: true, now: 0));
        probe.Answered(empty: false, now: 0);
        Assert.True(probe.MayAsk(inGame: true, now: 0.016));
    }

    [Fact]
    public void AnEmptyAnswerWaitsBeforeAskingAgain()
    {
        var probe = new QuietProbe(2);
        probe.Answered(empty: true, now: 10);
        Assert.False(probe.MayAsk(inGame: true, now: 11));
        Assert.True(probe.MayAsk(inGame: true, now: 12));
    }
}
