using ProLeak.Core.Config;
using Xunit;

namespace ProLeak.Core.Tests;

public class ModifierBindsTests
{
    private static bool Known(string key) => key is "Mouse3" or "Mouse4" or "F" or "LeftShift" or "RightAlt";

    [Fact]
    public void AKeyTheGameKnowsMayActAsAModifierAndAnEmptyOneClearsIt()
    {
        Assert.Null(ModifierBinds.Refusal("shift", "Mouse3", Known));
        Assert.Null(ModifierBinds.Refusal("alt", "F", Known));
        Assert.Null(ModifierBinds.Refusal("ctrl", null, Known));
        Assert.Null(ModifierBinds.Refusal("ctrl", "", Known));
    }

    [Theory]
    [InlineData("super", "Mouse3", "a key acts as shift, ctrl or alt")]
    [InlineData("shift", "Mouse9", "Mouse9 is no key")]
    [InlineData("shift", "RightAlt", "a modifier key cannot act as another")]
    [InlineData("alt", "LeftShift", "a modifier key cannot act as another")]
    public void AnUnknownModifierAnUnknownKeyOrAModifierKeyIsRefused(string modifier, string key, string reason) =>
        Assert.Equal(reason, ModifierBinds.Refusal(modifier, key, Known));

    [Fact]
    public void TheBoundKeyHoldsPressesAndReleasesTheModifierAsItsOwnKeyDoes()
    {
        Assert.True(ModifierBinds.Held(real: false, bound: true));
        Assert.False(ModifierBinds.Held(real: false, bound: false));
        // Pressed: the bound key going down while the modifier is up presses it; while held, not again.
        Assert.True(ModifierBinds.Down(realDown: false, boundDown: true, realHeld: false));
        Assert.False(ModifierBinds.Down(realDown: false, boundDown: true, realHeld: true));
        // Released: only once neither holds it.
        Assert.True(ModifierBinds.Up(realUp: false, boundUp: true, realHeld: false, boundHeld: false));
        Assert.False(ModifierBinds.Up(realUp: false, boundUp: true, realHeld: true, boundHeld: false));
        Assert.False(ModifierBinds.Up(realUp: true, boundUp: false, realHeld: false, boundHeld: true));
        Assert.True(ModifierBinds.Up(realUp: true, boundUp: false, realHeld: false, boundHeld: false));
    }

    [Fact]
    public void EachModifierPressesItsLeftKey()
    {
        Assert.Equal("LeftShift", ModifierBinds.KeyOf("shift"));
        Assert.Equal("LeftControl", ModifierBinds.KeyOf("ctrl"));
        Assert.Equal("LeftAlt", ModifierBinds.KeyOf("alt"));
    }
}
