using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using ProLeak.Core.Streaming;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class WorldFeedTests
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<float>> Regions =
        new Dictionary<string, IReadOnlyList<float>> { ["Lane1"] = new[] { 8f, 77.5f, 17f, 91.5f }, ["LKing"] = new[] { 18f, 38f, 27f, 46f } };

    private static UnitState Mudman(float x = 10f, float hp = 600f, long gen = 3) => new()
    {
        Id = 812, Generation = gen, Type = "mudman_unit_id", Class = "ai_fighter", Owner = 1, X = x, Z = 82f,
        Hp = hp, MaxHp = 600f, Alive = true,
    };

    private static WorldFrame Frame(params UnitState[] units) => new()
    {
        Frame = 100, Wave = 7, Phase = "fight",
        Players = new[] { new PlayerState { Slot = 1, Name = "Kidev", Team = 1, Gold = 412, Lane = new[] { 8f, 77.5f, 17f, 91.5f } } },
        Teams = new[] { new TeamState { Id = 1, Players = new ushort[] { 1 }, King = 21 } },
        Units = units,
    };

    private static JsonElement Next(WorldFeed feed, WorldFrame? frame, bool full = false)
    {
        var json = feed.Next(frame, () => Regions, full, "2026-11-27T10:00:00.000Z");
        Assert.NotNull(json);
        return JsonDocument.Parse(json!).RootElement;
    }

    [Fact]
    public void TheFirstFrameIsWhole()
    {
        var m = Next(new WorldFeed(), Frame(Mudman()));
        Assert.Equal("world", m.GetProperty("type").GetString());
        Assert.Equal(7, m.GetProperty("game").GetProperty("wave").GetInt32());
        Assert.Equal("fight", m.GetProperty("game").GetProperty("phase").GetString());
        Assert.Equal(77.5, m.GetProperty("map").GetProperty("regions").GetProperty("Lane1")[1].GetDouble());
        Assert.Equal("Kidev", m.GetProperty("players")[0].GetProperty("name").GetString());
        Assert.Equal(21, m.GetProperty("teams")[0].GetProperty("king").GetInt32());
        var unit = m.GetProperty("units")[0];
        Assert.Equal("mudman_unit_id", unit.GetProperty("type").GetString());
        Assert.Equal("fighter", unit.GetProperty("kind").GetString());
        Assert.Equal(3, unit.GetProperty("gen").GetInt64());
        Assert.Equal(-1, unit.GetProperty("target").GetInt32());
    }

    [Fact]
    public void APlayerCarriesTheKingUpgradesBoughtAndTheirLevels()
    {
        var frame = Frame(Mudman());
        var buyer = new PlayerState
        {
            Slot = 1, Attacking = 5, KingUpgrades = new Dictionary<string, int> { ["attack"] = 2, ["regen"] = 0, ["spell"] = 1 },
        };
        var target = new PlayerState
        {
            Slot = 5, Defending = 1,
            KingUpgradesReceived = new Dictionary<int, IReadOnlyList<string>> { [7] = new[] { "king_attack_research_id" } },
        };
        frame.Players = new[] { buyer, target };
        frame.FillSentFromReceived();
        var p = Next(new WorldFeed(), frame).GetProperty("players")[0];
        Assert.Equal(2, p.GetProperty("king_upgrades").GetProperty("attack").GetInt32());
        Assert.Equal("king_attack_research_id", p.GetProperty("king_sent").GetProperty("7")[0].GetString());
    }

    [Fact]
    public void TheGameCarriesItsCountdownAndAPlayerTheirRankAndPictures()
    {
        var frame = Frame(Mudman());
        frame.Countdown = 35;
        frame.CountdownPaused = true;
        frame.EnemiesWest = 12;
        frame.EnemiesEast = 9;
        frame.Players = new[]
        {
            new PlayerState
            {
                Slot = 1, Rating = 1650, RankIcon = "icons/Ranks/Platinum.png", RankDivision = "IV", RankColor = "74c3cc",
                Avatar = "icons/Avatars/Peewee.png", Image = "Icons/Element.png",
            },
        };
        var feed = new WorldFeed();
        var m = Next(feed, frame);
        Assert.Equal(35, m.GetProperty("game").GetProperty("countdown").GetInt32());
        Assert.True(m.GetProperty("game").GetProperty("paused").GetBoolean());
        Assert.Equal(12, m.GetProperty("game").GetProperty("enemies").GetProperty("west").GetInt32());
        Assert.Equal(9, m.GetProperty("game").GetProperty("enemies").GetProperty("east").GetInt32());
        var p = m.GetProperty("players")[0];
        Assert.Equal(1650, p.GetProperty("rating").GetInt32());
        Assert.Equal("icons/Ranks/Platinum.png", p.GetProperty("rank").GetProperty("icon").GetString());
        Assert.Equal("74c3cc", p.GetProperty("rank").GetProperty("color").GetString());
        Assert.Equal("icons/Avatars/Peewee.png", p.GetProperty("avatar").GetString());
        // A second later, the countdown alone.
        frame.Countdown = 34;
        var update = Next(feed, frame);
        Assert.Equal(new[] { "countdown" }, update.GetProperty("game").EnumerateObject().Select(e => e.Name).ToArray());
    }

    [Theory]
    [InlineData(0L, 5000L, 0)]
    [InlineData(40000L, 5000L, 35)]
    [InlineData(40000L, 4500L, 36)]
    [InlineData(40000L, 39999L, 0)]
    [InlineData(40000L, 41000L, 0)]
    public void TheCountdownIsTheSecondsLeftAsTheGameRoundsThem(long endTick, long renderTime, int seconds) =>
        Assert.Equal(seconds, WorldFrame.CountdownAt(endTick, renderTime));

    [Fact]
    public void AMercenaryCarriesThePlayerWhoSentIt()
    {
        var imp = new UnitState
        {
            Id = 640, Generation = 1, Type = "imp_unit_id", Class = "ai_attacker", Owner = 12, Color = 5, X = 22.5f, Z = 92f,
            Hp = 200f, MaxHp = 200f, Alive = true,
        };
        var unit = Next(new WorldFeed(), Frame(imp)).GetProperty("units")[0];
        Assert.Equal(12, unit.GetProperty("owner").GetInt32());
        Assert.Equal(5, unit.GetProperty("color").GetInt32());
    }

    [Fact]
    public void AnEnemysEconomyTheGameKeepsFromThePlayerIsUnknown()
    {
        var frame = Frame(Mudman());
        var enemy = new PlayerState { Slot = 5, Team = 1, Gold = 0, Mythium = 0, Income = 0, Workers = 0f, Value = 245, Secret = true };
        frame.Players = new[] { frame.Players[0], enemy };
        var players = Next(new WorldFeed(), frame).GetProperty("players");
        foreach (var field in new[] { "gold", "mythium", "income", "workers", "food", "food_cap", "value" })
        {
            Assert.Equal(JsonValueKind.Null, players[1].GetProperty(field).ValueKind);
        }
        Assert.Equal(412, players[0].GetProperty("gold").GetInt32());
    }

    [Fact]
    public void TheGameCarriesTheCamerasViewAndAPlayerTheirLastBuild()
    {
        var frame = Frame(Mudman());
        frame.View = new[] { 3.333f, 60f, 40f, 101.5f };
        frame.Players[0].Build = new[] { new BuildSpot { Type = "proton_unit_id", X = 10.5f, Z = 80f } };
        var m = Next(new WorldFeed(), frame);
        Assert.Equal(new[] { 3.33, 60, 40, 101.5 }, m.GetProperty("game").GetProperty("view").EnumerateArray().Select(v => v.GetDouble()));
        var spot = m.GetProperty("players")[0].GetProperty("build")[0];
        Assert.Equal("proton_unit_id", spot.GetProperty("type").GetString());
        Assert.Equal(10.5, spot.GetProperty("x").GetDouble());
        Assert.Equal(80, spot.GetProperty("z").GetDouble());
    }

    [Fact]
    public void AUnitCarriesItsManaItsLegionSpellAndItsEffects()
    {
        var mudman = Mudman();
        mudman.Mana = 12.345f;
        mudman.MaxMana = 40f;
        mudman.Spell = "hero_powerup_id";
        mudman.Buffs = new Dictionary<string, int> { ["regen_buff_id"] = 1, ["energize_buff_id"] = 3 };
        var feed = new WorldFeed();
        var unit = Next(feed, Frame(mudman)).GetProperty("units")[0];
        Assert.Equal(12.3, unit.GetProperty("mana").GetDouble());
        Assert.Equal(40, unit.GetProperty("max_mana").GetDouble());
        Assert.Equal("hero_powerup_id", unit.GetProperty("spell").GetString());
        Assert.Equal(new[] { "energize_buff_id", "regen_buff_id" }, unit.GetProperty("buffs").EnumerateObject().Select(p => p.Name));
        Assert.Equal(3, unit.GetProperty("buffs").GetProperty("energize_buff_id").GetInt32());
        // The same effects in another order are no change.
        var again = Mudman();
        again.Mana = 12.345f;
        again.MaxMana = 40f;
        again.Spell = "hero_powerup_id";
        again.Buffs = new Dictionary<string, int> { ["energize_buff_id"] = 3, ["regen_buff_id"] = 1 };
        Assert.Null(feed.Next(Frame(again), () => Regions, false, "t"));
    }

    [Fact]
    public void APlayerCarriesTheirMastermindTheirRollAndTheirLegionSpell()
    {
        var frame = Frame(Mudman());
        frame.Players[0].Legion = "mastermind_legion_id";
        frame.Players[0].Mastermind = "greed_mastermind_id";
        frame.Players[0].Rolls = new[] { "proton_unit_id", "atom_unit_id" };
        frame.Players[0].Spell = "hero_powerup_id";
        var p = Next(new WorldFeed(), frame).GetProperty("players")[0];
        Assert.Equal("greed_mastermind_id", p.GetProperty("mastermind").GetString());
        Assert.Equal(new[] { "proton_unit_id", "atom_unit_id" }, p.GetProperty("rolls").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal("hero_powerup_id", p.GetProperty("spell").GetString());
    }

    [Fact]
    public void APlayerCarriesTheRerollsTheyMade()
    {
        var frame = Frame(Mudman());
        frame.Players[0].Rerolls = 2;
        Assert.Equal(2, Next(new WorldFeed(), frame).GetProperty("players")[0].GetProperty("rerolls").GetInt32());
    }

    [Fact]
    public void APlayersRerollsAreNullWithoutACount()
    {
        var frame = Frame(Mudman());
        frame.Players[0].Rerolls = -1;
        Assert.Equal(JsonValueKind.Null, Next(new WorldFeed(), frame).GetProperty("players")[0].GetProperty("rerolls").ValueKind);
    }

    [Fact]
    public void AnEnemysRerollsAreNull()
    {
        var frame = Frame(Mudman());
        frame.Players[0].Rerolls = 2;
        frame.Players[0].Secret = true;
        Assert.Equal(JsonValueKind.Null, Next(new WorldFeed(), frame).GetProperty("players")[0].GetProperty("rerolls").ValueKind);
    }

    [Fact]
    public void AnUpdateCarriesOnlyWhatChanged()
    {
        var feed = new WorldFeed();
        Next(feed, Frame(Mudman()));
        var m = Next(feed, Frame(Mudman(x: 11f, hp: 500f)));
        Assert.Equal("world.update", m.GetProperty("type").GetString());
        var unit = m.GetProperty("units").GetProperty("812");
        Assert.Equal(new[] { "x", "hp" }, unit.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(11, unit.GetProperty("x").GetDouble());
        Assert.False(m.TryGetProperty("players", out _));
        Assert.False(m.TryGetProperty("game", out _));
        Assert.False(m.TryGetProperty("map", out _));
    }

    [Fact]
    public void AReusedIdIsSentWhole()
    {
        var feed = new WorldFeed();
        Next(feed, Frame(Mudman(gen: 3)));
        var m = Next(feed, Frame(Mudman(gen: 4)));
        var unit = m.GetProperty("units").GetProperty("812");
        Assert.Equal(4, unit.GetProperty("gen").GetInt64());
        Assert.Equal("mudman_unit_id", unit.GetProperty("type").GetString());
        Assert.True(unit.TryGetProperty("x", out _));
    }

    [Fact]
    public void AMapThatLoadsAfterTheGameIsShownGoesOutOnceItHasRegions()
    {
        var feed = new WorldFeed();
        IReadOnlyDictionary<string, IReadOnlyList<float>> none = new Dictionary<string, IReadOnlyList<float>>();
        var first = JsonDocument.Parse(feed.Next(Frame(Mudman()), () => none, false, "t")!).RootElement;
        Assert.Empty(first.GetProperty("map").GetProperty("regions").EnumerateObject());
        Assert.Null(feed.Next(Frame(Mudman()), () => none, false, "t"));
        var update = Next(feed, Frame(Mudman()));
        Assert.Equal(77.5, update.GetProperty("map").GetProperty("regions").GetProperty("Lane1")[1].GetDouble());
        // Once sent, the regions are not read again.
        var reads = 0;
        Assert.Null(feed.Next(Frame(Mudman()), () => { reads++; return Regions; }, false, "t"));
        Assert.Equal(0, reads);
    }

    [Fact]
    public void AUnitThatLeftIsGone()
    {
        var feed = new WorldFeed();
        Next(feed, Frame(Mudman()));
        var m = Next(feed, Frame());
        Assert.Equal(812, m.GetProperty("gone")[0].GetInt32());
    }

    [Fact]
    public void ValuesAreRoundedSoAUnitStandingStillSendsNothing()
    {
        var feed = new WorldFeed();
        var first = Next(feed, Frame(Mudman(x: 10.123f, hp: 41.26f)));
        Assert.Equal(10.12, first.GetProperty("units")[0].GetProperty("x").GetDouble());
        Assert.Equal(41.3, first.GetProperty("units")[0].GetProperty("hp").GetDouble());
        Assert.Null(feed.Next(Frame(Mudman(x: 10.1201f, hp: 41.27f)), () => Regions, false, "t"));
    }

    [Fact]
    public void NoWorldAfterAGameEndsItOnce()
    {
        var feed = new WorldFeed();
        Assert.Null(feed.Next(null, () => Regions, false, "t"));
        Next(feed, Frame(Mudman()));
        Assert.Equal("world.end", Next(feed, null).GetProperty("type").GetString());
        Assert.Null(feed.Next(null, () => Regions, false, "t"));
        // The next game starts whole.
        Assert.Equal("world", Next(feed, Frame(Mudman())).GetProperty("type").GetString());
    }

    [Fact]
    public void AResetOrAFullRequestSendsTheNextWhole()
    {
        var feed = new WorldFeed();
        Next(feed, Frame(Mudman()));
        feed.Reset();
        Assert.Equal("world", Next(feed, Frame(Mudman())).GetProperty("type").GetString());
        Assert.Equal("world", Next(feed, Frame(Mudman()), full: true).GetProperty("type").GetString());
    }

    [Fact]
    public void AFighterFightingForAPlacedOneIsAWaveFighter()
    {
        var wave = Mudman();
        wave.Fights = true;
        Assert.Equal("wave_fighter", WorldFeed.Kind(wave));
        // Its placed fighter is in the fog: the client holds no unit for it.
        Assert.Equal(-1, wave.Tower);
        Assert.Equal("mercenary", WorldFeed.Kind(new UnitState { Class = "ai_attacker" }));
        Assert.Equal("wave", WorldFeed.Kind(new UnitState { Class = "ai_creature" }));
        Assert.Equal("other", WorldFeed.Kind(new UnitState { Class = "ai_dummy" }));
    }
}
