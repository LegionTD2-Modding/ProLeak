using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ShownPlayersTests
{
    private static IReadOnlyDictionary<string, object?> Message(params (string Key, object? Value)[] fields)
    {
        var m = new Dictionary<string, object?>();
        foreach (var (k, v) in fields) { m[k] = v; }
        return m;
    }

    [Fact]
    public void AShownProfileCarriesItsPlayer()
    {
        var f = ShownPlayers.Fields("profile.shown", Message(("name", "Ann"), ("player_id", "A1"), ("id", "core/players")))!;
        Assert.Equal(new Dictionary<string, object?> { ["name"] = "Ann", ["player_id"] = "A1" }, f);
    }

    [Fact]
    public void AHiddenProfileCarriesItsPlayersIdAlone()
    {
        var f = ShownPlayers.Fields("profile.hidden", Message(("name", "Ann"), ("player_id", "A1")))!;
        Assert.Equal(new Dictionary<string, object?> { ["player_id"] = "A1" }, f);
    }

    [Fact]
    public void ALoadingCardCarriesItsSlotNameAndQueue()
    {
        var f = ShownPlayers.Fields("loading.player_shown", Message(("slot", "5"), ("name", "Ann"), ("queue", "Normal")))!;
        Assert.Equal(new Dictionary<string, object?> { ["slot"] = 5, ["name"] = "Ann", ["queue"] = "Normal" }, f);
    }

    [Theory]
    [InlineData("profile.shown", "name", "")]
    [InlineData("profile.shown", "player_id", null)]
    [InlineData("profile.hidden", "player_id", "")]
    [InlineData("loading.player_shown", "slot", "0")]
    [InlineData("loading.player_shown", "slot", "9")]
    [InlineData("loading.player_shown", "slot", "x")]
    [InlineData("loading.player_shown", "name", null)]
    [InlineData("something.else", "name", "Ann")]
    public void AMessageNamingNoPlayerIsDropped(string op, string key, string? value)
    {
        var m = new Dictionary<string, object?> { ["slot"] = "1", ["name"] = "Ann", ["player_id"] = "A1", ["queue"] = "Normal" };
        m[key] = value;
        Assert.Null(ShownPlayers.Fields(op, m));
    }

    [Fact]
    public void ATextPastTheMostIsCut()
    {
        var f = ShownPlayers.Fields("profile.shown", Message(("name", new string('a', ShownPlayers.MostText + 10)), ("player_id", "A1")))!;
        Assert.Equal(ShownPlayers.MostText, (f["name"] as string)!.Length);
    }
}
