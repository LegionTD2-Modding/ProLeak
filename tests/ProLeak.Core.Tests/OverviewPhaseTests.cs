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
    public void LeakResultsAreForgottenOnceAWaveFromWave21AsItsFightStarts()
    {
        var phase = new OverviewPhase();
        phase.Reset(battle: false);
        phase.Theme("day");
        Assert.False(phase.ForgetStaleLeaks(20));
        Assert.True(phase.ForgetStaleLeaks(21));
        Assert.False(phase.ForgetStaleLeaks(21));
        // The lighting turns day as the HUD does: the same fight.
        phase.Theme("day");
        Assert.False(phase.ForgetStaleLeaks(21));
        phase.Wave();
        Assert.False(phase.ForgetStaleLeaks(22));
        phase.Theme("day");
        Assert.True(phase.ForgetStaleLeaks(22));
    }

    // Turned on again in the middle of a fight (back from another view), the overview shows the
    // results of the fight it finds: the pairs already finished go on showing their king.
    [Fact]
    public void AnOverviewStartedInAFightKeepsItsLeakResults()
    {
        var phase = new OverviewPhase();
        phase.Reset(battle: true);
        Assert.False(phase.ForgetStaleLeaks(21));
        phase.Wave();
        phase.Theme("day");
        Assert.True(phase.ForgetStaleLeaks(22));
    }

    [Fact]
    public void APairFinishedWhenTheOverviewStartsCutsToItsKingAtOnce()
    {
        Assert.Equal(OverviewPhase.AfterLeak, OverviewPhase.CutAfter(leaked: true, starting: false));
        Assert.Equal(0f, OverviewPhase.CutAfter(leaked: true, starting: true));
        Assert.Equal(0f, OverviewPhase.CutAfter(leaked: false, starting: false));
    }
}
