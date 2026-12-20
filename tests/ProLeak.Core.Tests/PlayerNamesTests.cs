using ProLeak.Core.Lobby;
using Xunit;

namespace ProLeak.Core.Tests;

// Some of the game's HUD draws player names as HTML: a name keeps only what draws as text.
public class PlayerNamesTests
{
    [Theory]
    [InlineData("Ann", "Ann")]
    [InlineData("<img src=x onerror=\"go()\">", "img src=x onerror=go()")]
    [InlineData("Tom & Jerry's |img(x.png)", "Tom  Jerrys img(x.png)")]
    [InlineData("  ", "Player")]
    [InlineData("<>", "Player")]
    [InlineData(null, "Player")]
    public void ANameKeepsOnlyWhatDrawsAsText(string? name, string clean) => Assert.Equal(clean, PlayerNames.Clean(name));
}
