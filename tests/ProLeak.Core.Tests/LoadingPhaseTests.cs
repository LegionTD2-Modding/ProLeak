using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class LoadingPhaseTests
{
    [Fact]
    public void TheLoginWaitsWhileWorkIsLeftAndRunsAsItEnds()
    {
        var phase = new LoadingPhase();
        Assert.Null(phase.Update(busy: true));
        Assert.True(phase.Loading);
        Assert.False(phase.MayLogin());
        Assert.Null(phase.Update(busy: true));
        Assert.Equal(true, phase.Update(busy: false));
        Assert.False(phase.Loading);
        Assert.True(phase.MayLogin());
        Assert.Null(phase.Update(busy: true));
    }

    [Fact]
    public void WithNothingToLoadTheLoginGoesAhead()
    {
        var phase = new LoadingPhase();
        Assert.Null(phase.Update(busy: false));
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
        phase.Update(busy: true);
        Assert.Equal(false, phase.Update(busy: false));
    }
}
