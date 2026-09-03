using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class JumpPaceTests
{
    [Fact]
    public void ASliceGrowsWhileFramesStayShortAndHalvesAfterALongOne()
    {
        var pace = new JumpPace();
        pace.Begin();
        Assert.Equal(128, pace.Next(16));
        Assert.Equal(256, pace.Next(16));
        // Between short and long: as it was.
        Assert.Equal(256, pace.Next(40));
        Assert.Equal(128, pace.Next(120));
        Assert.Equal(64, pace.Next(80));
    }

    [Fact]
    public void ASliceStaysWithinItsBounds()
    {
        var pace = new JumpPace();
        for (var i = 0; i < 20; i++) { pace.Next(500); }
        Assert.Equal(JumpPace.Least, pace.Slice);
        for (var i = 0; i < 20; i++) { pace.Next(5); }
        Assert.Equal(JumpPace.Most, pace.Slice);
        // The next jump starts small again.
        pace.Begin();
        Assert.Equal(JumpPace.First, pace.Slice);
    }
}
