using System;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class AssetRulesTests
{
    [Theory]
    [InlineData("Sounds/Music/Menu")]
    [InlineData("Sounds/Units/APS_Attack")]
    [InlineData("Models/Doodads/CrystalCoast/Rock")]
    [InlineData("Models/Characters/Mech/APS")]
    public void AnyPathOfTheGamesAssetsIsNamed(string path) => Assert.Null(AssetPaths.Refusal(path));

    [Theory]
    [InlineData("")]
    [InlineData("Sounds/Music/../Units/Pyro")]
    [InlineData("Sounds\\Music\\Menu")]
    [InlineData("/Sounds/Music/Menu")]
    [InlineData("Sounds/Music/")]
    public void APathOutsideTheGamesAssetsIsRefused(string path) => Assert.Contains("no path of the game's assets", AssetPaths.Refusal(path));

    [Theory]
    [InlineData("Particles/VFX/Environment/FallingSnow.pkfx", true)]
    [InlineData("Particles/VFX/Missiles/Arrow.pkfx", true)]
    [InlineData("Particles/VFX/Effects/GoldCoins", false)]
    [InlineData("Sounds/Effects/GoldCoins", false)]
    public void AnEffectIsAParticlesPath(string path, bool effect) => Assert.Equal(effect, AssetPaths.EffectRefusal(path) == null);

    [Fact]
    public void ABundleModelNamesItsBundleAndAsset()
    {
        Assert.Equal((7L, "assets/tower.prefab"), AssetPaths.Bundle(AssetPaths.BundleModel(7, "assets/tower.prefab")));
        Assert.Null(AssetPaths.Bundle("bundle:x:tower"));
        Assert.Null(AssetPaths.Bundle("bundle:7:"));
        Assert.True(AssetPaths.IsPlugins("bundle:7:tower") && AssetPaths.IsPlugins("ProLeak/sounds/a.b/3") && !AssetPaths.IsPlugins("Sounds/Music/Menu"));
    }

    [Fact]
    public void AUnitModelNamesAUnitTypeOfPlainLetters()
    {
        Assert.Equal("peewee_unit_id", AssetPaths.UnitType(AssetPaths.UnitPrefix + "peewee_unit_id"));
        Assert.Null(AssetPaths.UnitType("unit:"));
        Assert.Null(AssetPaths.UnitType("unit:../Models/X"));
        Assert.Null(AssetPaths.UnitType("unit:Peewee"));
        Assert.Null(AssetPaths.UnitType("Models/Characters/Mech/APS"));
    }

    [Fact]
    public void ATargetHasOneHolderAtATimeAndOnlyItsHolderLetsItGo()
    {
        var r = new Replacements();
        r.Hold("a.b", "Sounds/Music/Menu", 1);
        r.Hold("a.b", "Sounds/Music/Menu", 2);
        Assert.Equal("Sounds/Music/Menu is already changed by a.b", Assert.Throws<InvalidOperationException>(() => r.Hold("c.d", "Sounds/Music/Menu", 3)).Message);
        Assert.False(r.Release("c.d", "Sounds/Music/Menu"));
        Assert.Equal(new[] { "Sounds/Music/Menu" }, r.Using(2));
        Assert.True(r.Release("a.b", "Sounds/Music/Menu"));
    }

    [Fact]
    public void ADoodadLookTakesItsFieldsAndRefusesOddValues()
    {
        var look = DoodadLook.Parse("{\"x\": 1.5, \"z\": 2, \"visible\": false, \"effect\": \"Particles/VFX/Environment/FallingSnow.pkfx\"}");
        Assert.Equal((1.5, 2.0, false), (look.X, look.Z, look.Visible));
        Assert.Equal(4.0, look.With(DoodadLook.Parse("{\"x\": 4}")).X);
        Assert.Contains("scale is above 0", Assert.Throws<ArgumentException>(() => DoodadLook.Parse("{\"scale\": 11}")).Message);
        Assert.Contains("no effect of the game", Assert.Throws<ArgumentException>(() => DoodadLook.Parse("{\"effect\": \"Sounds/X\"}")).Message);
        Assert.Contains("has no 'size'", Assert.Throws<ArgumentException>(() => DoodadLook.Parse("{\"size\": 1}")).Message);
    }

    [Fact]
    public void APlacedModelIsPickableOnlyWhenItsLookSaysSo()
    {
        Assert.True(DoodadLook.Parse("{\"x\": 1, \"z\": 2, \"pickable\": true}").Pickable);
        Assert.Null(DoodadLook.Parse("{\"x\": 1, \"z\": 2}").Pickable);
        Assert.True(DoodadLook.Parse("{\"pickable\": true}").With(DoodadLook.Parse("{\"x\": 4}")).Pickable);
        Assert.Contains("pickable is true or false", Assert.Throws<ArgumentException>(() => DoodadLook.Parse("{\"pickable\": 1}")).Message);
    }

    [Fact]
    public void ADoodadsRingIsHoverSelectedOrNoneAndMarksOneSide()
    {
        var look = DoodadLook.Parse("{\"ring\": \"hover\", \"ring_side\": \"enemy\"}");
        Assert.Equal(("hover", "enemy"), (look.Ring, look.RingSide));
        var next = look.With(DoodadLook.Parse("{\"ring\": \"selected\"}"));
        Assert.Equal(("selected", "enemy"), (next.Ring, next.RingSide));
        Assert.Equal("", next.With(DoodadLook.Parse("{\"ring\": \"\"}")).Ring);
        Assert.Null(DoodadLook.Parse("{\"x\": 1}").Ring);
        Assert.Contains("ring is hover, selected or empty", Assert.Throws<ArgumentException>(() => DoodadLook.Parse("{\"ring\": \"glow\"}")).Message);
        Assert.Contains("ring_side is own, ally or enemy", Assert.Throws<ArgumentException>(() => DoodadLook.Parse("{\"ring_side\": \"west\"}")).Message);
    }

    [Fact]
    public void ALightingLookTakesAThemeColoursAndAnIntensity()
    {
        var look = LightingLook.Parse("{\"theme\": \"night\", \"lock\": true, \"color\": [1, 0.5, 0], \"intensity\": 2, \"ambient\": [0.1, 0.1, 0.2]}");
        Assert.Equal(("night", true, 2f), (look.Theme, look.Lock, look.Intensity));
        Assert.Equal(new[] { 1f, 0.5f, 0f }, look.Color);
        Assert.Contains("theme is day or night or fade", Assert.Throws<ArgumentException>(() => LightingLook.Parse("{\"theme\": \"dusk\"}")).Message);
        Assert.Contains("needs its theme", Assert.Throws<ArgumentException>(() => LightingLook.Parse("{\"lock\": true}")).Message);
        Assert.Contains("[red, green, blue]", Assert.Throws<ArgumentException>(() => LightingLook.Parse("{\"color\": [2, 0, 0]}")).Message);
        Assert.Contains("intensity is 0 to 10", Assert.Throws<ArgumentException>(() => LightingLook.Parse("{\"intensity\": 11}")).Message);
    }
}
