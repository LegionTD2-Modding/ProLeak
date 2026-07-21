using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ViewCycleTests
{
    [Fact]
    public void SpaceStepsFromTheStandardViewToTheOverviewThenStraightDownThenBack()
    {
        Assert.Equal((true, false), ViewCycle.Next(false, false));
        Assert.Equal((true, true), ViewCycle.Next(true, false));
        Assert.Equal((false, false), ViewCycle.Next(true, true));
        // A standard view looking straight down (-orthographic) goes to the overview, as it is.
        Assert.Equal((true, false), ViewCycle.Next(false, true));
    }

    [Fact]
    public void AGameWatchedStartsInTheOverviewWithTheGamesPerspective() => Assert.Equal((true, false), ViewCycle.Start);

    [Fact]
    public void AClickOnALineGoesToTheStandardViewNeverStraightDown() => Assert.Equal((false, false), ViewCycle.Standard);
}
