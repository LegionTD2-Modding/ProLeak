using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class AssetFailuresTests
{
    [Fact]
    public void AFailedPathRegisteredAgainFailsAgain()
    {
        var failures = new AssetFailures();
        failures.Failed("Models/Nothing", "Models/Nothing names nothing the game has");
        failures.Asked(new[] { "Models/Nothing", "Models/Mech/APS" });
        Assert.Equal(new[] { ("Models/Nothing", "Models/Nothing names nothing the game has") }, failures.Drain());
        Assert.Empty(failures.Drain());
    }

    [Fact]
    public void APathThatNeverFailedIsNotTold()
    {
        var failures = new AssetFailures();
        failures.Asked(new[] { "Models/Mech/APS" });
        Assert.Empty(failures.Drain());
    }
}
