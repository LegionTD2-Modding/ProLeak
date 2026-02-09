using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class ClientFlagTests
{
    [Fact]
    public void ALocalGameSetsTheFlagAndItsEndPutsTheLiveValueBack()
    {
        var value = true;
        var flag = new ClientFlag(() => value, v => value = v);
        flag.Apply(false);
        Assert.False(value);
        flag.Apply(true);
        Assert.True(value);
        flag.Restore();
        Assert.True(value);
        value = false;
        flag.Apply(true);
        flag.Restore();
        Assert.False(value);
    }

    [Fact]
    public void RestoringWithoutAGameLeavesTheFlag()
    {
        var value = true;
        var flag = new ClientFlag(() => value, v => value = v);
        flag.Restore();
        Assert.True(value);
    }
}
