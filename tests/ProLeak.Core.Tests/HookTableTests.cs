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
}
