using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class OverviewPhaseTests
{
    [Fact]
    public void ADayThemeStartsTheFightAndOnlyTheNextWaveEndsIt()
    {
        var phase = new OverviewPhase();
        phase.Reset(battle: false);
        phase.Theme("day");
        Assert.True(phase.Battle);
        phase.Theme("night");
        Assert.True(phase.Battle);
        phase.Wave();
        Assert.False(phase.Battle);
    }

    [Fact]
    public void TheLightingThemeStartsTheFightToo()
    {
        var phase = new OverviewPhase();
        phase.Reset(battle: false);
        phase.Theme("dusk");
        Assert.False(phase.Battle);
        phase.Theme("day");
        Assert.True(phase.Battle);
    }

    [Fact]
    public void LeakResultsAreForgottenOnceAWaveFromWave21InAFight()
    {
        var phase = new OverviewPhase();
        phase.Reset(battle: true);
        Assert.False(phase.ForgetStaleLeaks(20));
        Assert.True(phase.ForgetStaleLeaks(21));
        Assert.False(phase.ForgetStaleLeaks(21));
        phase.Wave();
        Assert.False(phase.ForgetStaleLeaks(22));
        phase.Theme("day");
        Assert.True(phase.ForgetStaleLeaks(22));
        phase.Reset(battle: true);
        Assert.True(phase.ForgetStaleLeaks(22));
    }
}
