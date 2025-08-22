using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class UiProtocolTests
{
    [Theory]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"kidev.a/menu/1\"}", "menu.click", "kidev.a")]
    [InlineData("{\"op\":\"event\",\"page\":\"core/mods\",\"wid\":\"core/mods/3\",\"kind\":\"click\"}", "event", "core")]
    [InlineData("{\"op\":\"ready\"}", "ready", "")]
    public void AcceptsKnownMessagesAndFindsTheOwner(string json, string op, string owner)
    {
        var m = UiProtocol.Incoming(json)!;
        Assert.Equal((op, owner), (m.Op, m.Owner));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{\"op\":\"eval\",\"id\":\"a.b/x\"}")]
    [InlineData("{\"op\":\"menu.click\"}")]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"no-owner\"}")]
    [InlineData("{\"op\":\"menu.click\",\"id\":\"BAD ID/x\"}")]
    [InlineData("{\"op\":\"event\",\"page\":\"a.b/p\",\"wid\":\"c.d/p/1\",\"kind\":\"click\"}")]
    public void RefusesMalformedOrHostileIncoming(string json) => Assert.Null(UiProtocol.Incoming(json));

    [Fact]
    public void RefusesOversizedIncoming() =>
        Assert.Null(UiProtocol.Incoming("{\"op\":\"js\",\"id\":\"a.b/x\",\"evt\":\"e\",\"data\":\"" + new string('x', 70000) + "\"}"));

    [Fact]
    public void OutgoingIdsMustBelongToTheSender()
    {
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"menu.add\",\"menu\":\"main\",\"item\":{\"id\":\"a.b/menu/1\",\"label\":\"X\"}}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"menu.add\",\"menu\":\"main\",\"item\":{\"id\":\"c.d/menu/1\",\"label\":\"X\"}}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"page.remove\",\"id\":\"core/mods\"}"));
        Assert.NotNull(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"exec\",\"id\":\"a.b/x\"}"));
        Assert.Null(UiProtocol.CheckOutgoing("core", "{\"op\":\"page.open\",\"id\":\"core/mods\"}"));
        Assert.Null(UiProtocol.CheckOutgoing("a.b", "{\"op\":\"toast\",\"header\":\"h\",\"text\":\"t\",\"seconds\":3}"));
    }
}
