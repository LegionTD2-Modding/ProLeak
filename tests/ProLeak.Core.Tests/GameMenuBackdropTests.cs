using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameMenuBackdropTests
{
    [Fact]
    public void TheMessageCarriesTheOpacityAsAShareAndThePageTakesIt()
    {
        var json = GameMenuBackdrop.Message(40);
        Assert.Contains("\"op\":\"gamemenu.backdrop\"", json);
        Assert.Contains("\"opacity\":0.4", json);
        Assert.Null(UiProtocol.CheckOutgoing("core", json));
    }

    [Fact]
    public void AnOpacityOutsideZeroToAHundredGoesToTheNearestEnd()
    {
        Assert.Contains("\"opacity\":0", GameMenuBackdrop.Message(-20));
        Assert.Contains("\"opacity\":1", GameMenuBackdrop.Message(250));
    }

    [Fact]
    public void OnlyCoreSetsTheBackdrop() =>
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", GameMenuBackdrop.Message(40)));
}
