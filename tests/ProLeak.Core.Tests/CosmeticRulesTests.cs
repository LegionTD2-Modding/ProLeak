using System;
using ProLeak.Core.Cosmetics;
using Xunit;

namespace ProLeak.Core.Tests;

public class CosmeticRulesTests
{
    [Theory]
    [InlineData("Sounds/Music/Menu")]
    [InlineData("Sounds/Music/01")]
    [InlineData("Sounds/Effects/GoldCoins")]
    [InlineData("Sounds/Environment/Wind")]
    public void MusicAndTheGamesOwnSoundsMayBeReplaced(string path) => Assert.Null(SoundRules.Refusal(path));

    [Theory]
    [InlineData("Sounds/Units/Pyro/Attack1")]
    [InlineData("Sounds/Missiles/Arrow")]
    [InlineData("Sounds/Equips/Sword")]
    public void AUnitsSoundsStayTheGames(string path) => Assert.Contains("unit's sound", SoundRules.Refusal(path));

    [Theory]
    [InlineData("Sounds/Sources/Whatever")]
    [InlineData("Sounds/Music/")]
    [InlineData("Music/Menu")]
    public void AnyOtherPathIsRefused(string path) => Assert.Contains("not in a folder", SoundRules.Refusal(path));

    [Theory]
    [InlineData("")]
    [InlineData("Sounds/Music/../Units/Pyro")]
    [InlineData("Sounds\\Music\\Menu")]
    [InlineData("/Sounds/Music/Menu")]
    public void APathOutsideTheSoundBankIsRefused(string path) => Assert.Contains("no path in the game's sound bank", SoundRules.Refusal(path));

    [Fact]
    public void ASoundHasOneReplacementAtATimeAndOnlyItsHolderLetsItGo()
    {
        var r = new Replacements();
        r.Hold("a.b", "Sounds/Music/Menu", 1);
        r.Hold("a.b", "Sounds/Music/Menu", 2);
        Assert.Equal("Sounds/Music/Menu is already changed by a.b", Assert.Throws<InvalidOperationException>(() => r.Hold("c.d", "Sounds/Music/Menu", 3)).Message);
        Assert.False(r.Release("c.d", "Sounds/Music/Menu"));
        Assert.Equal(new[] { "Sounds/Music/Menu" }, r.Using(2));
        Assert.Empty(r.Using(1));
        Assert.True(r.Release("a.b", "Sounds/Music/Menu"));
        r.Hold("c.d", "Sounds/Music/Menu", 3);
        Assert.Equal(new[] { "Sounds/Music/Menu" }, r.HeldBy("c.d"));
    }

    [Theory]
    [InlineData("Particles/VFX/Environment/FallingSnow.pkfx", null)]
    [InlineData("Particles/VFX/Effects/GoldCoins.pkfx", null)]
    [InlineData("Particles/VFX/Missiles/Arrow.pkfx", "unit's effect")]
    [InlineData("Particles/VFX/Equips/Sword.pkfx", "unit's effect")]
    [InlineData("Particles/VFX/Skins/Pyro.pkfx", "not in a folder")]
    [InlineData("Particles/VFX/Effects/GoldCoins", "no effect of the game")]
    [InlineData("Particles/VFX/Effects/../Missiles/Arrow.pkfx", "no effect of the game")]
    public void OnlyTheGeneralEffectsMayBeUsed(string path, string? reason)
    {
        if (reason == null) { Assert.Null(EffectRules.Refusal(path)); }
        else { Assert.Contains(reason, EffectRules.Refusal(path)); }
    }

    [Theory]
    [InlineData("Models/Doodads/CrystalCoast/Lightshafts_Day", true)]
    [InlineData("Models/Doodads/", false)]
    [InlineData("Models/Units/Pyro", false)]
    [InlineData("Models/Doodads/../Units/Pyro", false)]
    public void OnlyTheGamesDoodadModelsMayBeAdded(string path, bool allowed) => Assert.Equal(allowed, DoodadRules.Refusal(path) == null);
}
