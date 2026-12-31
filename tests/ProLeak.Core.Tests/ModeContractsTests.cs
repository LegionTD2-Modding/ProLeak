using System;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Modes;
using Xunit;

namespace ProLeak.Core.Tests;

public class ModeContractsTests
{
    [Fact]
    public void ServerModifyIsNamedAndParsed()
    {
        Assert.Equal("server.modify", CapabilityNames.Of(Capability.ServerModify));
        Assert.Equal(Capability.ServerModify, CapabilityNames.Parse("server.modify"));
    }

    [Fact]
    public void EverySystemStartsOnAndSwitchesByName()
    {
        var s = new ModeSystems();
        foreach (var name in ModeSystems.Names)
        {
            Assert.True(s[name]);
            s[name] = false;
            Assert.False(s[name]);
        }
        Assert.False(s.Waves);
        Assert.False(s.Combat);
    }

    [Theory]
    [InlineData("session")]
    [InlineData("x")]
    public void OnlyTheListedSystemsSwitch(string name)
    {
        var s = new ModeSystems();
        Assert.Throws<ArgumentException>(() => s[name] = false);
        Assert.Throws<ArgumentException>(() => s[name]);
    }

    [Fact]
    public void EveryPolicyBelongsToOneSystem()
    {
        var policies = typeof(ModePolicies).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => ModePolicies.NameOf(f.Name)).OrderBy(n => n).ToList();
        var listed = ModePolicies.BySystem.SelectMany(kv => kv.Value).OrderBy(n => n).ToList();
        Assert.Equal(policies, listed);
        Assert.All(ModePolicies.BySystem.Keys, k => Assert.Contains(k, ModeSystems.Names));
        Assert.Equal(new[] { "income", "bounty", "mythium_rate", "workers" }, ModePolicies.BySystem["economy"]);
    }

    [Fact]
    public void TheServerEventsAreRegisteredForServerScope()
    {
        var r = ServerEvents.Registry();
        Assert.Equal(new[] { "fighter.placed", "fighter.upgraded", "game.ended", "game.started", "game.tick", "gate.damaged", "gate.opened", "king.upgraded", "lane.cleared", "lane.leaked", "lane.reset", "mercenary.hired", "mode.message", "player.income", "unit.attacking",
            "unit.damaged", "unit.died", "unit.order_done", "unit.spawned", "unit.targeted", "wave.ended", "wave.leaked", "wave.spawned", "wave.started" }, r.All.Select(s => s.Name).OrderBy(n => n, StringComparer.Ordinal));
        Assert.True(r.TryGet("unit.damaged", out var damaged));
        Assert.True(damaged.Field("damage")!.Editable);
        Assert.True(damaged.Cancellable);
        Assert.Equal(Capability.ServerModify, damaged.EditCapability);
        Assert.Equal(Capability.ServerModify, damaged.CancelCapability);
        Assert.True(r.TryGet("game.tick", out var tick));
        Assert.True(tick.PostOnly);
        Assert.True(r.TryGet("player.income", out var income));
        Assert.True(income.Field("amount")!.Editable);
        Assert.False(income.PostOnly);
    }
}
