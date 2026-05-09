using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class SpectatorHintsTests
{
    [Fact]
    public void ASpectatorSeesNoPointersOverTheUnitsAnAbilityWouldTake() => Assert.False(SpectatorHints.ShowsPointers(spectator: true));

    [Fact]
    public void APlayerSeesThem() => Assert.True(SpectatorHints.ShowsPointers(spectator: false));
}
