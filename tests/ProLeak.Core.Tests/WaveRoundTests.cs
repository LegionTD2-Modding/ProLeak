using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class WaveRoundTests
{
    private readonly WaveRound _round = new();

    private int Next(int wave, bool fight, int suddenDeaths = 0)
    {
        _round.Frame(wave, suddenDeaths, fight);
        return _round.Next;
    }

    [Fact]
    public void TheWaveBuiltForIsNextUntilItsFightBegins()
    {
        Assert.Equal(0, Next(0, false));
        Assert.Equal(5, Next(5, false));
        Assert.Equal(6, Next(5, true));
        Assert.True(_round.Fighting);
    }

    [Fact]
    public void TheNextWaveStaysTheSameWhicheverMovesFirstAfterAFight()
    {
        Next(5, true);
        Assert.Equal(6, Next(6, true));
        Assert.Equal(6, Next(6, false));
        Next(6, true);
        // The fight first: wave 6 for a moment, then wave 7.
        Assert.Equal(6, Next(6, false));
        Assert.Equal(7, Next(7, false));
    }

    [Fact]
    public void SuddenDeathsCountOnFromTheLastWave()
    {
        Assert.Equal(21, Next(21, false));
        Assert.Equal(22, Next(21, true));
        Assert.Equal(22, Next(21, true, suddenDeaths: 1));
        Assert.Equal(22, Next(21, false, suddenDeaths: 1));
        Assert.Equal(23, Next(21, true, suddenDeaths: 1));
    }

    [Fact]
    public void LeavingTheGameStartsOver()
    {
        Next(5, true);
        _round.Left();
        Assert.Equal((0, false), (_round.Next, _round.Fighting));
        Assert.Equal(1, Next(1, false));
    }
}
