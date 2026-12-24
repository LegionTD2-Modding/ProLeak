using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class FighterBarTests
{
    private const short Builder = 5;
    private const short Fighter = 40;
    private const short Other = 41;
    private const short Mercenary = 90;

    [Fact]
    public void ASelectedFighterTakesTheBarOnce()
    {
        var bar = new FighterBar();
        Assert.Null(bar.Next(Builder, false, Builder, Builder));
        Assert.Equal(Fighter, bar.Next(Fighter, true, Builder, Builder));
        Assert.Null(bar.Next(Fighter, true, Fighter, Builder));
        // The player's Home key gives the builder the bar: it keeps it.
        Assert.Null(bar.Next(Fighter, true, Builder, Builder));
        Assert.Equal(Other, bar.Next(Other, true, Fighter, Builder));
    }

    [Fact]
    public void AFighterJustBornTakesTheBarOnceItCanBeSold()
    {
        var bar = new FighterBar();
        Assert.Null(bar.Next(Fighter, false, Builder, Builder));
        Assert.Equal(Fighter, bar.Next(Fighter, true, Builder, Builder));
    }

    [Theory]
    [InlineData(FighterBar.None)]
    [InlineData(Mercenary)]
    [InlineData(Fighter)]
    public void TheBuilderHasTheBarBackWhenTheFighterIsLeftOrGone(short selected)
    {
        var bar = new FighterBar();
        bar.Next(Fighter, true, Builder, Builder);
        Assert.Equal(Builder, bar.Next(selected, false, Fighter, Builder));
        Assert.Null(bar.Next(selected, false, Builder, Builder));
    }

    [Fact]
    public void AMixedSelectionShowsItsFirstFighterThatSells()
    {
        bool Sells(short unit) => unit is Fighter or Other;
        Assert.Equal(Fighter, FighterBar.Seller(Mercenary, new[] { Mercenary, Fighter, Other }, Sells));
        Assert.Equal(Mercenary, FighterBar.Seller(Mercenary, new short[] { Mercenary, 91 }, Sells));
        // The mercenary alone, with the selection not updated yet.
        Assert.Equal(Mercenary, FighterBar.Seller(Mercenary, new[] { Fighter }, Sells));
    }

    [Fact]
    public void ABarTheGameGaveAwayStaysAsItIs()
    {
        var bar = new FighterBar();
        bar.Next(Fighter, true, Builder, Builder);
        Assert.Null(bar.Next(FighterBar.None, false, Other, Builder));
        bar.Next(Fighter, true, Builder, Builder);
        bar.Forget();
        Assert.Null(bar.Next(FighterBar.None, false, Fighter, Builder));
    }
}
