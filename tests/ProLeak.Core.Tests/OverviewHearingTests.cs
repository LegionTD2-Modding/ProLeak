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

    [Fact]
    public void TheFourVersusFourOverviewHearsHalfAsLoud()
    {
        Assert.Equal(0.7f, OverviewHearing.VolumeFor(twoVsTwo: true));
        Assert.Equal(0.35f, OverviewHearing.VolumeFor(twoVsTwo: false), 3);
    }
}

