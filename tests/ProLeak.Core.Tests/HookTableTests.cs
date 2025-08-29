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
            HookTable.All.Where(h => h.Id.StartsWith("unit.", StringComparison.Ordinal)),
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
        var units = HookTable.All.Where(h => h.Id.StartsWith("unit.", StringComparison.Ordinal)).ToList();
        var installed = HookInstaller.InstallEach(units, units.Where(h => h.Id == "unit.kill").ToList(),
            t => calls.Add(t.Id), reg, _ => { });
        Assert.Equal(new[] { "unit.activate" }, calls);
        Assert.Equal(new[] { "unit.activate" }, installed.Select(h => h.Id));
    }

    [Fact]
    public void InputHooksWaitForTheGameToStart()
    {
        // Patching InputApi or NewTower during startup runs their type initializers before the
        // game can load its resources, which breaks the type for the whole session.
        var input = HookTable.All.Where(h => h.Id.StartsWith("input.", StringComparison.Ordinal)).ToList();
        Assert.Equal(new[] { "input.click", "input.hover", "input.unhover" }, input.Select(h => h.Id));
        Assert.All(input, h => Assert.True(h.AfterGameStart, h.Id));
        Assert.All(HookTable.All.Where(h => !h.Id.StartsWith("input.", StringComparison.Ordinal)),
            h => Assert.False(h.AfterGameStart, h.Id));
    }
}
