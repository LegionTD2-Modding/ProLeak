using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

// A key binding's mouse press: the game's browser reports a side button as a left one, so the
// binding takes the button the game holds, and the page's numbers only when it holds none.
public class KeyBindingMouseTests
{
    private const string Press = "{\"op\":\"key.mouse\",\"page\":\"core/mods\",\"wid\":\"core/mods/7\",\"which\":1,\"button\":0}";

    [Theory]
    [InlineData("Mouse3")]
    [InlineData("Mouse4")]
    public void ASideButtonHeldIsTakenOverThePagesLeftClick(string held) =>
        Assert.Equal("{\"op\":\"event\",\"page\":\"core/mods\",\"wid\":\"core/mods/7\",\"kind\":\"change\",\"value\":\"" + held + "\"}",
            KeyBindingMouse.Event(Press, name => name == held));

    [Fact]
    public void ASideButtonHeldWithTheLeftOneIsTheSideButton() =>
        Assert.Contains("\"value\":\"Mouse4\"", KeyBindingMouse.Event(Press, name => name is "Mouse4" or "Mouse0"));

    // Unity numbers the right button 1 and the middle one 2; the browser's which 2 and 3 and button
    // 1 and 2 the other way round.
    [Theory]
    [InlineData(1, 0, "Mouse0")]
    [InlineData(2, 1, "Mouse2")]
    [InlineData(3, 2, "Mouse1")]
    [InlineData(null, 1, "Mouse2")]
    [InlineData(null, 2, "Mouse1")]
    [InlineData(1, 3, "Mouse3")]
    [InlineData(1, 4, "Mouse4")]
    public void WithNoneHeldThePagesNumbersNameTheButton(int? which, int? button, string name) =>
        Assert.Equal(name, KeyBindingMouse.FromPage(which, button));

    [Theory]
    [InlineData("{\"op\":\"key.mouse\",\"wid\":\"core/mods/7\",\"which\":1}")]
    [InlineData("{\"op\":\"key.mouse\",\"page\":\"core/mods\",\"wid\":\"core/mods/7\"}")]
    public void APressNamingNoBindingOrNoButtonChangesNothing(string json) => Assert.Null(KeyBindingMouse.Event(json, _ => false));

    [Fact]
    public void TheProtocolTakesTheQuestionForOneOwner()
    {
        Assert.Equal("core", UiProtocol.Incoming(Press)!.Owner);
        Assert.Null(UiProtocol.Incoming("{\"op\":\"key.mouse\",\"page\":\"core/mods\",\"wid\":\"a.b/p/1\"}"));
    }
}
