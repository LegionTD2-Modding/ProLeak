using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class UnitMenuGateTests
{
    private const short Unit = 42;
    private const short NoUnit = -1;

    private static UnitMenuGate Wanted(bool requireAlt = false) => new() { Wanted = true, RequireAlt = requireAlt };

    [Fact]
    public void ARightClickOnAUnitOpensTheMenuInsteadOfThePingWheel()
    {
        var g = Wanted();
        Assert.False(g.PingWheel(true, Unit, false, out var open));
        Assert.Equal(Unit, open);
        Assert.False(g.PingWheel(false, Unit, false, out open));     // its release sends no ping
        Assert.Equal(NoUnit, open);
    }

    [Fact]
    public void WithoutEntriesThePingWheelRuns()
    {
        var g = new UnitMenuGate();
        Assert.True(g.PingWheel(true, Unit, false, out var open));
        Assert.Equal(NoUnit, open);
        Assert.True(g.PingWheel(false, Unit, false, out _));
    }

    [Fact]
    public void ARightClickOnTheGroundPings()
    {
        var g = Wanted();
        Assert.True(g.PingWheel(true, NoUnit, false, out var open));
        Assert.Equal(NoUnit, open);
        Assert.True(g.PingWheel(false, NoUnit, false, out _));
    }

    [Fact]
    public void RequiringAltLeavesAPlainRightClickToThePingWheel()
    {
        var g = Wanted(requireAlt: true);
        Assert.True(g.PingWheel(true, Unit, false, out _));
        Assert.True(g.PingWheel(false, Unit, false, out _));
        Assert.False(g.PingWheel(true, Unit, true, out var open));
        Assert.Equal(Unit, open);
    }

    [Fact]
    public void ALostReleaseDoesNotSwallowTheNextPing()
    {
        var g = Wanted();
        g.PingWheel(true, Unit, false, out _);                        // its release never came
        Assert.True(g.PingWheel(true, NoUnit, false, out _));
        Assert.True(g.PingWheel(false, NoUnit, false, out _));        // this wheel closes as usual
    }
}
