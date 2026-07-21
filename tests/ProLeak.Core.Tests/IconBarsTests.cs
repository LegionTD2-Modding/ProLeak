using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class IconBarsTests
{
    [Fact]
    public void ABarIsAsFullAsTheValueIsOfItsMost()
    {
        Assert.Equal(0.25, IconBars.Share(50, 200));
        Assert.Equal(1.0, IconBars.Share(250, 200));
        Assert.Equal(0.0, IconBars.Share(-5, 200));
    }

    [Fact]
    public void AUnitWithoutManaHasNoManaBar()
    {
        Assert.Null(IconBars.Share(0, 0));
        Assert.Null(IconBars.Share(double.NaN, 100));
    }

    [Fact]
    public void TheBarsFollowTheFighterWhileItIsOutElseItsTower()
    {
        Assert.Equal(42, IconBars.Follows(7, 42, fighterOut: true));
        Assert.Equal(7, IconBars.Follows(7, 42, fighterOut: false));
        Assert.Equal(7, IconBars.Follows(7, -1, fighterOut: true));
    }
}
