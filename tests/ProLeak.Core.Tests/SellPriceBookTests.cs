using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class SellPriceBookTests
{
    private const string Tooltip = "Sell for 75%.|n|n|c(ffcc00):Sell|r: 12";

    [Fact]
    public void TheGamePricesSalesUntilTheModeDoes()
    {
        var book = new SellPriceBook();
        Assert.Null(book.Of(21));
        Assert.Equal(new short[] { 21, 22 }, book.Told("{\"text\":null,\"prices\":[[21,7],[22,0]]}"));
        Assert.Equal((7, 0), (book.Of(21), book.Of(22)));
        // A mercenary in the selection adds nothing.
        Assert.Equal(0, book.Of(90));
        book.Forget();
        Assert.Null(book.Of(21));
    }

    [Fact]
    public void AFighterThatIsGoneLeavesNoPriceToItsId()
    {
        var book = new SellPriceBook();
        book.Told("{\"text\":null,\"prices\":[[21,7],[22,9]]}");
        Assert.Equal(new short[] { 21 }, book.Told("{\"text\":null,\"prices\":[[21,-1]]}"));
        Assert.Equal((0, 9), (book.Of(21), book.Of(22)));
    }

    [Fact]
    public void TheModesTextReplacesTheGamesAboveTheGold()
    {
        var book = new SellPriceBook();
        Assert.Equal(Tooltip, book.Describe(Tooltip));
        book.Told("{\"text\":\"By its lowest health.\",\"prices\":[]}");
        Assert.Equal("By its lowest health.|n|n|c(ffcc00):Sell|r: 12", book.Describe(Tooltip));
        Assert.Equal("No gold line", book.Describe("No gold line"));
        book.Forget();
        Assert.Equal(Tooltip, book.Describe(Tooltip));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{\"prices\":7}")]
    public void AMessageThatIsNotPricesChangesNothing(string data)
    {
        var book = new SellPriceBook();
        Assert.Empty(book.Told(data));
        Assert.Null(book.Of(21));
    }
}
