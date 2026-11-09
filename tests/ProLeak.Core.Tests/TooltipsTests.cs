using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class TooltipsTests
{
    private static IReadOnlyDictionary<string, object?> Message(params (string Key, object? Value)[] fields)
    {
        var m = new Dictionary<string, object?>();
        foreach (var (k, v) in fields) { m[k] = v; }
        return m;
    }

    [Fact]
    public void AShownTooltipCarriesItsActionAndTexts()
    {
        var f = Tooltips.Fields("tooltip.shown", Message(("action", "12"), ("header", "Peewee"), ("text", "Cheap."), ("long_text", "Cheap and fast.")))!;
        Assert.Equal(12, f["action"]);
        Assert.Equal(("Peewee", "", "Cheap.", "Cheap and fast."), (f["header"], f["subheader"], f["text"], f["long_text"]));
    }

    [Fact]
    public void AHiddenTooltipCarriesItsActionAlone()
    {
        var f = Tooltips.Fields("tooltip.hidden", Message(("action", "3"), ("header", "x")))!;
        Assert.Equal(new[] { "action" }, f.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("-2")]
    [InlineData("x")]
    public void AMessageNamingNoActionIsDropped(string? action)
    {
        Assert.Null(Tooltips.Fields("tooltip.shown", Message(("action", action))));
    }

    [Fact]
    public void ATextPastTheMostIsCut()
    {
        var f = Tooltips.Fields("tooltip.shown", Message(("action", "1"), ("text", new string('a', Tooltips.MostText + 10))))!;
        Assert.Equal(Tooltips.MostText, (f["text"] as string)!.Length);
    }
}
