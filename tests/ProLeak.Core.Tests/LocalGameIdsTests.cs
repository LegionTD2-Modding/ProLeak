using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public class LocalGameIdsTests
{
    [Fact]
    public void AnIdThisComputerHandedOutIsForgottenOnceTheGameIsLeft()
    {
        var ids = new LocalGameIds();
        ids.Remember("c4b21d8d0b6c");
        Assert.Equal("", ids.Forget("c4b21d8d0b6c"));
    }

    [Fact]
    public void AnOfficialGamesIdIsKept()
    {
        var ids = new LocalGameIds();
        ids.Remember("c4b21d8d0b6c");
        const string official = "416d02d29bafebe18082556f037f804d9b319abf0fa3d3ac368291c5722bf2bb";
        Assert.Equal(official, ids.Forget(official));
        Assert.Equal("", ids.Forget(""));
    }
}
