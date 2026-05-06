using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class EndSoundsTests
{
    [Theory]
    [InlineData("defeat", "victory")]
    [InlineData("defeat-pirate", "victory-pirate")]
    [InlineData("Sounds/Music/Defeat", "Sounds/Music/Victory")]
    public void ASpectatorHearsVictory(string sound, string heard) => Assert.Equal(heard, EndSounds.Heard(sound, spectator: true));

    [Fact]
    public void APlayerHearsTheirResultAndOtherSoundsStay()
    {
        Assert.Equal("defeat", EndSounds.Heard("defeat", spectator: false));
        Assert.Equal("Sounds/Music/Defeat", EndSounds.Heard("Sounds/Music/Defeat", spectator: false));
        Assert.Equal("victory", EndSounds.Heard("victory", spectator: true));
        Assert.Equal("ping3", EndSounds.Heard("ping3", spectator: true));
    }
}
