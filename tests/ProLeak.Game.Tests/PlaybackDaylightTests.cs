using ProLeak.Game.Recording;
using Xunit;

namespace ProLeak.Game.Tests;

public class PlaybackDaylightTests
{
    [Fact]
    public void WhileARecordingPlaysTheNightIsDay()
    {
        Assert.Equal("day", PlaybackDaylight.Theme("night", watching: true));
        Assert.Equal("day", PlaybackDaylight.Theme("day", watching: true));
    }

    [Fact]
    public void AGameOfOnesOwnKeepsItsNight()
    {
        Assert.Equal("night", PlaybackDaylight.Theme("night", watching: false));
    }
}
