using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class WorldDiffTests
{
    private static PlayerState P(ushort slot, int team = 0) => new() { Slot = slot, Team = team, Connected = true, Attacking = Convert.ToUInt16(slot + 4) };

    private static UnitState U(short id, string type, ushort owner = 1, string cls = "ai_fighter", float hp = 100, long gen = 1) =>
        new() { Id = id, Type = type, Owner = owner, Class = cls, Hp = hp, MaxHp = 100, Alive = true, Generation = gen };

    private static WorldFrame F(string phase = "build", int wave = 1, PlayerState[]? players = null, UnitState[]? units = null,
        TeamState[]? teams = null) => new()
    {
        Phase = phase, Wave = wave,
        Players = players ?? new[] { P(1) },
        Units = units ?? new UnitState[0],
        Teams = teams ?? new[] { new TeamState { Id = 0, Players = new ushort[] { 1 }, King = -1 } },
    };

    private static List<string> Names(WorldFrame? before, WorldFrame now) =>
        WorldDiff.Compare(before, now).Select(e => e.Event).ToList();

    private static IReadOnlyDictionary<string, object?> Only(WorldFrame? before, WorldFrame now, string name) =>
        WorldDiff.Compare(before, now).Single(e => e.Event == name).Fields;

    [Fact]
    public void OnlyTheUnitEventsNeedMoreThanTheKings()
    {
        // A fighter upgrades, a spell moves between fighters, and the king loses health.
        var king = U(2, "king", cls: "ai_king", hp: 100);
        var hurt = U(2, "king", cls: "ai_king", hp: 60);
        var before = F("fight", 3, units: new[] { king, U(6, "mudman_unit_id"), U(7, "crab_unit_id") },
            teams: new[] { new TeamState { Id = 0, Players = new ushort[] { 1 }, King = 2 } });
        var now = F("build", 4, units: new[] { hurt, U(6, "golem_unit_id"), U(7, "crab_unit_id") },
            teams: new[] { new TeamState { Id = 0, Players = new ushort[] { 1 }, King = 2 } });
        before.Units[1].Spell = "spell_a";
        now.Units[2].Spell = "spell_a";
        static WorldFrame Kings(WorldFrame f)
        {
            var header = f.WithoutUnits();
            header.Units = f.Units.Where(u => u.Class == "ai_king").ToList();
            return header;
        }
        var whole = Names(before, now);
        var header = Names(Kings(before), Kings(now));
        Assert.Equal(whole.Where(e => !WorldPump.UnitEvents.Contains(e)), header);
        Assert.Contains("king.damaged", header);
        Assert.Equal(WorldPump.UnitEvents.OrderBy(e => e).Where(e => e != "unit.downgraded"), whole.Where(WorldPump.UnitEvents.Contains).OrderBy(e => e));
    }

    [Fact]
    public void FirstFrameIsABaseline() =>
        Assert.Empty(Names(null, F("fight", 5, units: new[] { U(2, "king", cls: "ai_king", hp: 10) })));

    [Fact]
    public void AnUnchangedFrameFiresNothing() => Assert.Empty(Names(F(), F()));

    [Fact]
    public void WaveEndsWhenFightTurnsToBuild()
    {
        Assert.Equal(3, Only(F("fight", 3), F("build", 4), "wave.ended")["wave"]);
        Assert.Equal("build", Only(F("fight", 3), F("build", 4), "phase.changed")["phase"]);
        Assert.DoesNotContain("wave.ended", Names(F("build", 3), F("fight", 3)));
    }

    [Fact]
    public void TowerTypeChangeIsAnUpgrade()
    {
        var f = Only(F(units: new[] { U(6, "mudman_unit_id") }), F(units: new[] { U(6, "golem_unit_id") }), "unit.upgraded");
        Assert.Equal(("mudman_unit_id", "golem_unit_id", 1, 6),
            (Assert.IsType<string>(f["old_type"]), Assert.IsType<string>(f["new_type"]), Assert.IsType<int>(f["player"]), Assert.IsType<int>(f["unit"])));
    }

    [Fact]
    public void GoingBackDownTheChainIsADowngrade()
    {
        static bool Into(string from, string to) => (from, to) == ("mudman_unit_id", "golem_unit_id");
        var before = F(units: new[] { U(6, "golem_unit_id") });
        var after = F(units: new[] { U(6, "mudman_unit_id") });
        var events = WorldDiff.Compare(before, after, upgradesInto: Into);
        var e = Assert.Single(events);
        Assert.Equal("unit.downgraded", e.Event);
        Assert.Equal(("golem_unit_id", "mudman_unit_id"), (Assert.IsType<string>(e.Fields["old_type"]), Assert.IsType<string>(e.Fields["new_type"])));
        Assert.Equal("unit.upgraded", Assert.Single(WorldDiff.Compare(after, before, upgradesInto: Into)).Event);
    }

    [Fact]
    public void OnlyALivingPlacedFighterUpgrades()
    {
        Assert.DoesNotContain("unit.upgraded",
            Names(F(units: new[] { U(6, "a_unit_id", cls: "ai_worker") }), F(units: new[] { U(6, "b_unit_id", cls: "ai_worker") })));
        var dead = U(6, "golem_unit_id");
        dead.Alive = false;
        Assert.DoesNotContain("unit.upgraded", Names(F(units: new[] { U(6, "mudman_unit_id") }), F(units: new[] { dead })));
    }

    [Fact]
    public void ABoughtKingUpgradeNamesTheUpgradeAndLevel()
    {
        var before = P(1);
        before.KingUpgrades = new Dictionary<string, int> { ["attack"] = 1, ["regen"] = 0 };
        var after = P(1);
        after.KingUpgrades = new Dictionary<string, int> { ["attack"] = 2, ["regen"] = 0 };
        var f = Only(F(players: new[] { before }), F(players: new[] { after }), "king.upgraded");
        Assert.Equal((1, 0, "attack", 2), (Assert.IsType<int>(f["player"]), Assert.IsType<int>(f["team"]), Assert.IsType<string>(f["upgrade"]), Assert.IsType<int>(f["level"])));
        Assert.DoesNotContain("king.upgraded", Names(F(players: new[] { after }), F(players: new[] { after })));
    }

    [Fact]
    public void ReusedIdIsNotAnUpgrade() =>
        Assert.DoesNotContain("unit.upgraded",
            Names(F(units: new[] { U(6, "mudman_unit_id") }), F(units: new[] { U(6, "golem_unit_id", gen: 9) })));

    [Fact]
    public void KingHpDropIsDamageAndZeroIsDeath()
    {
        var teams = new[] { new TeamState { Id = 0, Players = new ushort[] { 1 }, King = 2 } };
        WorldFrame K(float hp) => F(teams: teams, units: new[] { U(2, "king_unit_id", owner: 9, cls: "ai_king", hp: hp) });
        var d = Only(K(100), K(70), "king.damaged");
        Assert.Equal((30.0, 70.0, 0), (Convert.ToDouble(Assert.IsType<float>(d["amount"])), Convert.ToDouble(Assert.IsType<float>(d["hp"])), Assert.IsType<int>(d["team"])));
        Assert.Empty(Names(K(70), K(90)));                                   // regeneration is no event
        Assert.Contains("king.died", Names(K(10), K(0)));
        Assert.DoesNotContain("king.died", Names(K(0), K(0)));
    }

    [Fact]
    public void TeamLeakSumsItsPlayers()
    {
        var teams = new[] { new TeamState { Id = 0, Players = new ushort[] { 1, 2 } } };
        PlayerState L(ushort slot, float pct) { var p = P(slot); p.Leaked = new Dictionary<int, float> { [4] = pct }; return p; }
        var before = F(wave: 4, teams: teams, players: new[] { P(1), P(2) });
        var after = F(wave: 4, teams: teams, players: new[] { L(1, 20), L(2, 10) });
        var f = Only(before, after, "team.leaked");
        Assert.Equal((0, 4, 30f), (Assert.IsType<int>(f["team"]), Assert.IsType<int>(f["wave"]), Assert.IsType<float>(f["percent"])));
        Assert.Equal(new[] { 1, 2 }, Assert.IsAssignableFrom<IEnumerable<int>>(f["players"]));
        Assert.DoesNotContain("team.leaked", Names(after, after));
    }

    [Fact]
    public void NewSendListEntriesAreSends()
    {
        PlayerState S(params string[] sent) { var p = P(1); p.MercsSent = new Dictionary<int, IReadOnlyList<string>> { [2] = sent }; return p; }
        var events = WorldDiff.Compare(F(players: new[] { S("snail_unit_id") }), F(players: new[] { S("snail_unit_id", "snail_unit_id", "robo_unit_id") }))
            .Where(e => e.Event == "mercenary.sent").ToList();
        Assert.Equal(new[] { "snail_unit_id", "robo_unit_id" }, events.Select(e => Assert.IsType<string>(e.Fields["type"])));
        Assert.All(events, e => Assert.Equal(5, e.Fields["target"]));
        Assert.All(events, e => Assert.Equal(1, e.Fields["sender"]));
    }

    [Fact]
    public void ChoosingASpellAndPlacingItAreTwoEvents()
    {
        PlayerState Sp(string spell) { var p = P(1); p.Spell = spell; return p; }
        var chosen = Only(F(players: new[] { Sp("") }), F(players: new[] { Sp("titan_powerup_id") }), "spell.chosen");
        Assert.Equal("titan_powerup_id", chosen["spell"]);
        var before = U(6, "mudman_unit_id");
        var hero = U(6, "mudman_unit_id");
        hero.Spell = "titan_powerup_id";             // the reader saw the spell's hero ability on it
        var placed = Only(F(players: new[] { Sp("titan_powerup_id") }, units: new[] { before }),
            F(players: new[] { Sp("titan_powerup_id") }, units: new[] { hero }), "spell.placed");
        Assert.Equal((1, "titan_powerup_id", 6), (Assert.IsType<int>(placed["player"]), Assert.IsType<string>(placed["spell"]), Assert.IsType<int>(placed["unit"])));
        Assert.DoesNotContain("spell.placed", Names(F(units: new[] { hero }), F(units: new[] { hero })));
        var removed = Only(F(units: new[] { hero }), F(units: new[] { before }), "spell.removed");
        Assert.Equal(("titan_powerup_id", 6), (Assert.IsType<string>(removed["spell"]), Assert.IsType<int>(removed["unit"])));
    }

    [Fact]
    public void MastermindRerollAndConnectionChangesFire()
    {
        PlayerState M(string mm, string[] rolls, bool connected = true, bool afk = false)
        {
            var p = P(1); p.Mastermind = mm; p.Rolls = rolls; p.Connected = connected; p.Afk = afk; return p;
        }
        var a = new[] { "a_unit_id" };
        var b = new[] { "b_unit_id" };
        Assert.Equal("greed", Only(F(players: new[] { M("", a) }), F(players: new[] { M("greed", a) }), "mastermind.chosen")["mastermind"]);
        var r = Only(F(players: new[] { M("greed", a) }), F(players: new[] { M("greed", b) }), "roll.rerolled");
        Assert.Equal(a, Assert.IsAssignableFrom<IEnumerable<string>>(r["old"]));
        Assert.Equal(b, Assert.IsAssignableFrom<IEnumerable<string>>(r["new"]));
        Assert.DoesNotContain("roll.rerolled", Names(F(players: new[] { M("greed", new string[0]) }), F(players: new[] { M("greed", a) })));
        Assert.Contains("player.disconnected", Names(F(players: new[] { M("", a) }), F(players: new[] { M("", a, connected: false) })));
        Assert.Contains("player.reconnected", Names(F(players: new[] { M("", a, connected: false) }), F(players: new[] { M("", a) })));
        Assert.Contains("player.afk", Names(F(players: new[] { M("", a) }), F(players: new[] { M("", a, afk: true) })));
    }

    [Fact]
    public void EveryDiffEventHasASpec()
    {
        var names = ProLeak.Core.Curated.WorldSpecs.All.Select(s => s.Name).ToHashSet();
        foreach (var e in new[] { "wave.ended", "phase.changed", "unit.upgraded", "team.leaked", "king.damaged", "king.died",
                     "mercenary.sent", "spell.chosen", "spell.placed", "spell.removed", "unit.downgraded", "mastermind.chosen", "roll.rerolled", "player.disconnected",
                     "player.reconnected", "player.afk" })
        {
            Assert.Contains(e, names);
        }
    }
}
