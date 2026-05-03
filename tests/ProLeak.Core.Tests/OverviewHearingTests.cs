using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class OverviewHearingTests
{
    [Fact]
    public void TheOverviewHearsAsTheGamesStreamView()
    {
        Assert.Equal((72f, 0.7f), (OverviewHearing.Range, OverviewHearing.Volume));
        Assert.True(OverviewHearing.Applies(overviewShown: true, streamApi: false, spectator: true));
    }

    [Fact]
    public void TheGameKeepsItsOwnHearingOtherwise()
    {
        Assert.False(OverviewHearing.Applies(overviewShown: false, streamApi: false, spectator: true));
        Assert.False(OverviewHearing.Applies(overviewShown: true, streamApi: false, spectator: false));
        Assert.False(OverviewHearing.Applies(overviewShown: true, streamApi: true, spectator: true));
    }
}
