using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class IconBarsTests
{
    [Fact]
    public void TheBarsFollowTheFighterWhileItIsOutElseItsTower()
    {
        Assert.Equal(42, IconBars.Follows(7, 42, fighterOut: true));
        Assert.Equal(7, IconBars.Follows(7, 42, fighterOut: false));
        Assert.Equal(7, IconBars.Follows(7, -1, fighterOut: true));
    }
}
