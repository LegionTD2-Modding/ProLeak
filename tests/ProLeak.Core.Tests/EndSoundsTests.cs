using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class EndSoundsTests
{
    [Theory]
    [InlineData("defeat", "victory")]
    [InlineData("defeat-pirate", "victory-pirate")]
    [InlineData("Sounds/Music/Defeat", "Sounds/Music/Victory")]
    public void AGameEndingInTheOverviewSoundsVictory(string sound, string heard) => Assert.Equal(heard, EndSounds.Heard(sound, overview: true));

    [Fact]
    public void OutOfTheOverviewTheRecordedResultSoundsAndOtherSoundsStay()
    {
        Assert.Equal("defeat", EndSounds.Heard("defeat", overview: false));
        Assert.Equal("Sounds/Music/Defeat", EndSounds.Heard("Sounds/Music/Defeat", overview: false));
        Assert.Equal("victory", EndSounds.Heard("victory", overview: true));
        Assert.Equal("ping3", EndSounds.Heard("ping3", overview: true));
    }
}
