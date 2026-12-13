using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class StartBandTests
{
    [Fact]
    public void TheBandShowsOnceAndGoesOnce()
    {
        var band = new StartBand();
        Assert.True(band.Show(10));
        Assert.False(band.Show(11));
        Assert.True(band.Shown);
        Assert.True(band.Hide());
        Assert.False(band.Hide());
        Assert.False(band.Shown);
    }

    [Fact]
    public void ABandNeverShownHidesNothing()
    {
        var band = new StartBand();
        Assert.False(band.Hide());
        Assert.False(band.Expired(1000));
    }

    [Fact]
    public void TheBandGoesAfterAMinuteWhateverHappens()
    {
        var band = new StartBand();
        band.Show(10);
        Assert.False(band.Expired(10 + StartBand.MostSeconds - 0.5));
        Assert.True(band.Shown);
        Assert.True(band.Expired(10 + StartBand.MostSeconds));
        Assert.False(band.Shown);
        Assert.False(band.Expired(10 + StartBand.MostSeconds + 1));
    }
}
