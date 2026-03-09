using ProLeak.Core.Cosmetics;
using Xunit;

namespace ProLeak.Core.Tests;

public class PurchasablesTests
{
    private const string Items = "{\"brute_warrior_item_id\":{\"itemclass\":\"fightercosmetic\",\"skinpath\":\"Skins/Characters/Mercenary/Brute/Brute_Warrior\"},"
        + "\"aqua_item_id\":{\"itemclass\":\"fightercosmetic\",\"itemvfx1\":\"aqua_chest_effect_id\",\"itemvfx1path\":\"equips,aqua_energy_equip_id,targeteffect\","
        + "\"itemunitmissile\":\"aqua_smoke_projectile_id\"},\"gold_item_id\":{\"itemclass\":\"purchasecurrency\"}}";
    private const string Effects = "{\"aqua_chest_effect_id\":{\"pkfxpath\":\"Particles/VFX/Equips/AquaChest.pkfx\",\"birthsound\":\"Sounds/Equips/AquaChest\"},"
        + "\"aqua_missile_effect_id\":{\"pkfxpath\":\"Particles/VFX/Missiles/AquaMissile.pkfx\",\"deathsound\":\"Sounds/Missiles/AquaMissile_Death\"},"
        + "\"gold_coins_effect_id\":{\"pkfxpath\":\"Particles/VFX/Effects/GoldCoins.pkfx\"}}";
    private const string Projectiles = "{\"aqua_smoke_projectile_id\":{\"targeteffect\":\"aqua_missile_effect_id\"}}";

    [Theory]
    [InlineData("Skins/Characters/Mercenary/Brute/Brute_Warrior")]
    [InlineData("Skins/Anything/Else")]
    [InlineData("Models/Characters/Aspect/MonumentGold")]
    [InlineData("Particles/VFX/Equips/AquaChest.pkfx")]
    [InlineData("Particles/VFX/Equips/AquaChest")]
    [InlineData("Sounds/Equips/AquaChest")]
    [InlineData("Particles/VFX/Missiles/AquaMissile.pkfx")]
    [InlineData("Sounds/Missiles/AquaMissile_Death")]
    public void ASkinsModelEffectsAndSoundsAndTheMonumentsArePurchasable(string path) =>
        Assert.True(Purchasables.From(Items, Effects, Projectiles)!.Contains(path));

    [Theory]
    [InlineData("Particles/VFX/Effects/GoldCoins.pkfx")]
    [InlineData("Models/Characters/Mech/APS")]
    [InlineData("Sounds/Units/APS_Attack")]
    [InlineData("Sounds/Music/Menu")]
    [InlineData("Models/Doodads/CrystalCoast/Rock")]
    public void TheGamesOwnAssetsAreNot(string path) => Assert.False(Purchasables.From(Items, Effects, Projectiles)!.Contains(path));

    [Fact]
    public void BeforeTheDataLoadsNothingIsKnown() => Assert.Null(Purchasables.From("{}", Effects, Projectiles));
}
