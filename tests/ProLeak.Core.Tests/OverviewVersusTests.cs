using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class OverviewVersusTests
{
    [Fact]
    public void TheOverviewSkipsTheVersusScreenAndItsSound() => Assert.False(OverviewVersus.Shows(overviewShown: true, spectator: true));

    [Fact]
    public void TheStandardViewAndAPlayerSeeIt()
    {
        Assert.True(OverviewVersus.Shows(overviewShown: false, spectator: true));
        Assert.True(OverviewVersus.Shows(overviewShown: true, spectator: false));
    }
}
