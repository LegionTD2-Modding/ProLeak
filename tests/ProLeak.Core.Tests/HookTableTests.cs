using System;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Hooks;
using Xunit;

namespace ProLeak.Core.Tests;

public class HookTableTests
{
    private static EventSpec Spec(string name) => new(name, EventOrigin.Generated, Array.Empty<FieldSpec>(), true);

    [Fact]
    public void UnresolvedTargetMarksOnlyItsEvents()
    {
        var reg = new EventRegistry();
        foreach (var n in new[] { "net.in.A", "net.in.B", "net.out.A", "chat.received", "chat.send" }) { reg.Register(Spec(n)); }
        var receive = HookTable.All.Single(h => h.Id == "net.receive");
        HookTable.MarkUnavailable(reg, receive, "gone");
        Assert.Equal("gone", reg.UnavailableReason("net.in.A"));
        Assert.Equal("gone", reg.UnavailableReason("net.in.B"));
        Assert.Equal("gone", reg.UnavailableReason("chat.received"));
        Assert.Null(reg.UnavailableReason("net.out.A"));
        Assert.Null(reg.UnavailableReason("chat.send"));
    }

    [Fact]
    public void UnresolvedUnitHooksMarkEveryEventTheyPost()
    {
        var reg = new EventRegistry();
        foreach (var n in new[] { "unit.died", "fighter.died", "unit.sold", "unit.spawned" }) { reg.Register(Spec(n)); }
        HookTable.MarkUnavailable(reg, HookTable.All.Single(h => h.Id == "unit.kill"), "gone");
        HookTable.MarkUnavailable(reg, HookTable.All.Single(h => h.Id == "unit.removed"), "gone");
        Assert.Equal("gone", reg.UnavailableReason("unit.died"));
        Assert.Equal("gone", reg.UnavailableReason("fighter.died"));
        Assert.Equal("gone", reg.UnavailableReason("unit.sold"));
        Assert.Null(reg.UnavailableReason("unit.spawned"));
    }

    [Fact]
    public void UnresolvedListsMissingTargets()
    {
        var missing = HookTable.Unresolved(HookTable.All, (type, method) => method != "SendMessage");
        Assert.Equal(new[] { "net.send" }, missing.Select(h => h.Id));
        Assert.Empty(HookTable.Unresolved(HookTable.All, (_, _) => true));
    }

    [Fact]
    public void AFailingInstallDisablesOnlyItsOwnEvents()
    {
        var reg = new EventRegistry();
        foreach (var n in new[] { "unit.spawned", "unit.died" }) { reg.Register(Spec(n)); }
        var warnings = new System.Collections.Generic.List<string>();
        var installed = HookInstaller.InstallEach(
            HookTable.UnitHooksAtStartup,
            Array.Empty<HookTarget>(),
            t => { if (t.Id == "unit.activate") { throw new InvalidOperationException("type initializer failed"); } },
            reg, warnings.Add);
        Assert.Equal(new[] { "unit.kill" }, installed.Select(h => h.Id));
        Assert.Contains("type initializer failed", reg.UnavailableReason("unit.spawned"));
        Assert.Null(reg.UnavailableReason("unit.died"));
        Assert.Single(warnings);
    }

    [Fact]
    public void InstallEachSkipsUnresolvedAndInstallsTheRest()
    {
        var reg = new EventRegistry();
        var calls = new System.Collections.Generic.List<string>();
        var units = HookTable.UnitHooksAtStartup.ToList();
        var installed = HookInstaller.InstallEach(units, units.Where(h => h.Id == "unit.kill").ToList(),
            t => calls.Add(t.Id), reg, _ => { });
        Assert.Equal(new[] { "unit.activate" }, calls);
        Assert.Equal(new[] { "unit.activate" }, installed.Select(h => h.Id));
    }

    [Fact]
    public void TheStartupUnitHooksLeaveOutTheLateOnes()
    {
        Assert.Equal(new[] { "unit.activate", "unit.kill" }, HookTable.UnitHooksAtStartup.Select(h => h.Id).OrderBy(i => i, StringComparer.Ordinal));
    }

    [Fact]
    public void HooksOnStaticGameTypesWaitForTheGameToStart()
    {
        // Patching InputApi or NewTower during startup runs their type initializers before the
        // game can load its resources, which breaks the type for the whole session.
        var late = HookTable.All.Where(h => h.AfterGameStart).Select(h => h.Id).ToArray();
        Assert.Equal(new[]
        {
            "unit.built", "unit.removed", "hud.name", "input.click", "input.hover", "input.unhover", "input.unitmenu", "input.cameramove",
            "input.camerajump.focus", "input.camerajump.minimap", "input.camerajump.reset", "input.camerajump.bookmark",
        }, late);
    }
}

public class EventDriftTests
{
    [Fact]
    public void AnEventThatChangedIsUnavailableUntilForced()
    {
        var reg = new ProLeak.Core.Events.EventRegistry();
        var forced = false;
        reg.Drift = name => name == "unit.died" && !forced ? "`UnitApi::KillUnit` changed" : null;
        Assert.Equal("`UnitApi::KillUnit` changed", reg.UnavailableReason("unit.died"));
        Assert.Null(reg.UnavailableReason("unit.spawned"));
        forced = true;
        Assert.Null(reg.UnavailableReason("unit.died"));
        // A hook that is missing outright stays the reason, whatever the drift says.
        reg.MarkUnavailable("unit.died", "gone");
        Assert.Equal("gone", reg.UnavailableReason("unit.died"));
    }
}
