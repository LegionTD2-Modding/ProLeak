using System.Collections.Generic;
using ProLeak.Core.Text;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class WorldFrameTests
{
    public static WorldFrame Sample() => new()
    {
        Frame = 10, Wave = 3, Phase = "fight",
        Players = new[]
        {
            new PlayerState
            {
                Slot = 1, Name = "Kidev", Team = 0, Gold = 120, Mythium = 40, Income = 22, Workers = 3.5f,
                Food = 5, FoodCap = 15, Value = 300, Connected = true, Attacking = 5, Defending = 6,
                Legion = "element_legion_id", Mastermind = "", Spell = "",
                Rolls = new[] { "peewee_unit_id" },
                SpellChoices = new[] { "titan_powerup_id", "hero_powerup_id" },
                KingUpgrades = new Dictionary<string, int> { ["attack"] = 2 },
                MercsSent = new Dictionary<int, IReadOnlyList<string>> { [2] = new[] { "snail_unit_id" } },
                Leaked = new Dictionary<int, float> { [2] = 12.5f },
                Selected = new short[] { 6 },
                Lane = new[] { 0f, 1f, 10f, 20f },
            },
        },
        Teams = new[] { new TeamState { Id = 0, Players = new ushort[] { 1 }, King = 2 } },
        Units = new[]
        {
            new UnitState
            {
                Id = 6, Type = "mudman_unit_id", Owner = 1, Class = "ai_fighter", Hp = 50, MaxHp = 100, X = 1.5f, Z = 2,
                Alive = true, Hidden = true, Generation = 4, Buffs = new Dictionary<string, int> { ["hero_aura_buff"] = 1 },
            },
        },
    };

    [Fact]
    public void FrameJsonUsesSnakeCaseAndPlainShapes()
    {
        var json = Sample().ToJson();
        Assert.Null(JsonShape.Check(json));
        foreach (var key in new[] { "\"frame\":10", "\"wave\":3", "\"phase\":\"fight\"", "\"food_cap\":15", "\"king_upgrades\":{\"attack\":2}",
                     "\"mercs_sent\":{\"2\":[\"snail_unit_id\"]}", "\"leaked\":{\"2\":12.5}", "\"lane\":[0,1,10,20]",
                     "\"max_hp\":100", "\"buffs\":{\"hero_aura_buff\":1}", "\"placed\":-1", "\"generation\":4", "\"king\":2", "\"hidden\":true",
                     "\"spell_choices\":[\"titan_powerup_id\",\"hero_powerup_id\"]" })
        {
            Assert.Contains(key, json);
        }
    }

    [Fact]
    public void SentMercenariesAreWhatTheAttackedPlayerReceived()
    {
        // The client only receives each player's incoming mercenaries.
        var west = new PlayerState { Slot = 1, Attacking = 5 };
        var east = new PlayerState
        {
            Slot = 5, Attacking = 1,
            MercsReceived = new Dictionary<int, IReadOnlyList<string>> { [3] = new[] { "snail_unit_id" } },
        };
        var f = new WorldFrame { Players = new[] { west, east } };
        f.FillSentFromReceived();
        Assert.Equal(new[] { "snail_unit_id" }, west.MercsSent[3]);
        Assert.Empty(east.MercsSent);
    }

    [Fact]
    public void NonFiniteNumbersBecomeZero()
    {
        var f = Sample();
        f.Units[0].Hp = float.NaN;
        Assert.Contains("\"hp\":0", f.ToJson());
    }
}
