using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class UiPagesTests
{
    [Fact]
    public void TheHudAndTheCaveSendsLoadProLeaksCopies()
    {
        Assert.Equal("coui://uiresources/AeonGT/proleak_gateway.html", UiPages.Redirect("coui://uiresources/AeonGT/gateway.html"));
        Assert.Equal("coui://uiresources/AeonGT/proleak_mercenaryicons.html", UiPages.Redirect("coui://uiresources/AeonGT/mercenaryicons.html"));
    }

    [Fact]
    public void AnyOtherPageLoadsAsItIs()
    {
        Assert.Null(UiPages.Redirect("coui://uiresources/AeonGT/emoteping.html"));
        Assert.Null(UiPages.Redirect("coui://uiresources/AeonGT/proleak_gateway.html"));
        Assert.Null(UiPages.Redirect(null));
    }

    [Fact]
    public void TheCaveSendsKeepTheGamesPageWhenNotCounted()
    {
        Assert.Null(UiPages.Redirect("coui://uiresources/AeonGT/mercenaryicons.html", countCaveSends: false));
        Assert.Equal("coui://uiresources/AeonGT/proleak_gateway.html", UiPages.Redirect("coui://uiresources/AeonGT/gateway.html", countCaveSends: false));
    }
}
