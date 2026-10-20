using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameMenuBackdropTests
{
    [Fact]
    public void TheMessageCarriesTheOpacityAsAShareAndPlainAndThePageTakesIt()
    {
        var json = GameMenuBackdrop.Message(40, true);
        Assert.Contains("\"op\":\"gamemenu.backdrop\"", json);
        Assert.Contains("\"opacity\":0.4", json);
        Assert.Contains("\"plain\":true", json);
        Assert.Contains("\"plain\":false", GameMenuBackdrop.Message(40, false));
        Assert.Null(UiProtocol.CheckOutgoing("core", json));
    }

    [Fact]
    public void AnOpacityOutsideZeroToAHundredGoesToTheNearestEnd()
    {
        Assert.Contains("\"opacity\":0", GameMenuBackdrop.Message(-20, true));
        Assert.Contains("\"opacity\":1", GameMenuBackdrop.Message(250, true));
    }

    [Fact]
    public void OnlyCoreSetsTheBackdrop() =>
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", GameMenuBackdrop.Message(40, true)));
}
