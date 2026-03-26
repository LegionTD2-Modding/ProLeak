using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class LoadingPhaseTests
{
    [Fact]
    public void TheLoginWaitsWhileWorkIsLeftAndRunsAsItEnds()
    {
        var phase = new LoadingPhase();
        Assert.Null(phase.Update(busy: true, progress: 0, now: 0));
        Assert.True(phase.Loading);
        Assert.False(phase.MayLogin());
        Assert.Null(phase.Update(busy: true, progress: 1, now: 1));
        Assert.Equal((true, false), phase.Update(busy: false, progress: 2, now: 2));
        Assert.False(phase.Loading);
        Assert.True(phase.MayLogin());
        Assert.Null(phase.Update(busy: true, progress: 2, now: 3));
    }

    [Fact]
    public void WithNothingToLoadTheLoginGoesAhead()
    {
        var phase = new LoadingPhase();
        Assert.Null(phase.Update(busy: false, progress: 0, now: 0));
        Assert.False(phase.Loading);
        Assert.True(phase.MayLogin());
    }

    [Fact]
    public void BeforeTheUiBindTheLoginGoesAhead()
    {
        Assert.True(new LoadingPhase().MayLogin());
    }

    [Fact]
    public void APhaseNoLoginWasAskedInEndsWithoutOne()
    {
        var phase = new LoadingPhase();
        phase.Update(busy: true, progress: 0, now: 0);
        Assert.Equal((false, false), phase.Update(busy: false, progress: 1, now: 1));
    }

    [Fact]
    public void WorkWithoutProgressForTheQuietTimeLetsTheLoginGo()
    {
        var phase = new LoadingPhase();
        var quiet = LoadingPhase.Quiet.TotalSeconds;
        phase.Update(busy: true, progress: 0, now: 0);
        phase.MayLogin();
        Assert.Null(phase.Update(busy: true, progress: 0, now: quiet - 1));
        Assert.Equal((true, true), phase.Update(busy: true, progress: 0, now: quiet));
    }

    [Fact]
    public void ProgressKeepsSlowWorkGoing()
    {
        var phase = new LoadingPhase();
        var quiet = LoadingPhase.Quiet.TotalSeconds;
        phase.Update(busy: true, progress: 0, now: 0);
        Assert.Null(phase.Update(busy: true, progress: 1, now: quiet - 1));
        Assert.Null(phase.Update(busy: true, progress: 1, now: quiet + 1));
        Assert.True(phase.Loading);
    }

    [Fact]
    public void TheLoginWaitsForTheStartupChecks()
    {
        var phase = new LoadingPhase();
        Assert.Null(phase.Update(busy: false, progress: 0, now: 0, checking: true));
        Assert.True(phase.Loading);
        Assert.Equal((false, false), phase.Update(busy: false, progress: 1, now: 1, checking: false));
    }

    [Fact]
    public void StartupChecksHoldTheLoginForTheirWaitAtMost()
    {
        var phase = new LoadingPhase();
        var wait = LoadingPhase.ChecksWait.TotalSeconds;
        phase.Update(busy: false, progress: 0, now: 10, checking: true);
        Assert.Null(phase.Update(busy: false, progress: 0, now: 10 + wait - 1, checking: true));
        Assert.Equal((false, false), phase.Update(busy: false, progress: 0, now: 10 + wait, checking: true));
    }

    [Fact]
    public void OtherWorkStillHoldsTheLoginOnceTheChecksWaitIsOver()
    {
        var phase = new LoadingPhase();
        var wait = LoadingPhase.ChecksWait.TotalSeconds;
        phase.Update(busy: true, progress: 0, now: 0, checking: true);
        Assert.Null(phase.Update(busy: true, progress: 1, now: wait + 1, checking: true));
        Assert.Equal((false, false), phase.Update(busy: false, progress: 2, now: wait + 2, checking: true));
    }
}
