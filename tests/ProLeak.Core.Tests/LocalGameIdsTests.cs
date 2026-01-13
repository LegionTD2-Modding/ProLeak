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

public class LastEndScreenTests
{
    private static LocalGameIds LeftLocal()
    {
        var ids = new LocalGameIds();
        ids.Remember("c4b21d8d0b6c");
        ids.Forget("c4b21d8d0b6c");
        return ids;
    }

    [Fact]
    public void AfterAProLeakGameProLeakReopensItsEndScreen()
    {
        Assert.True(LeftLocal().ReopensEndScreen(savedGameId: "", hasEndScreen: true, inGame: false));
    }

    [Fact]
    public void AfterAnOfficialGameTheGameReopensItsOwn()
    {
        var ids = LeftLocal();
        ids.Forget("416d02d29bafebe1");
        Assert.False(ids.ReopensEndScreen(savedGameId: "416d02d29bafebe1", hasEndScreen: true, inGame: false));
        Assert.False(ids.ReopensEndScreen(savedGameId: "", hasEndScreen: true, inGame: false));
    }

    [Fact]
    public void NothingReopensWithoutAnEndScreenOrDuringAGame()
    {
        Assert.False(LeftLocal().ReopensEndScreen(savedGameId: "", hasEndScreen: false, inGame: false));
        Assert.False(LeftLocal().ReopensEndScreen(savedGameId: "", hasEndScreen: true, inGame: true));
        Assert.False(new LocalGameIds().ReopensEndScreen(savedGameId: "", hasEndScreen: true, inGame: false));
    }
}
