using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Core.Tests;

// Test-only source: composes the real factory, never a widened constructor.
internal sealed class FixedSource : IConnectionSource
{
    public FixedSource(ConnectionSnapshot s) => Current = s;
    public ConnectionSnapshot Current { get; set; }
}

public class GateTests
{
    private static Gate For(string queue, bool direct = false, string? build = null)
    {
        var m = new ConnectionStateMachine();
        m.OnGameServerReady();
        m.OnWelcome(queue, direct, build);
        return Gate.From(m);
    }

    public static IEnumerable<object[]> AllKinds() =>
        Enum.GetValues(typeof(ServerKind)).Cast<ServerKind>().Select(k => new object[] { k });

    private static readonly Capability[] Caps =
        { Capability.Observe, Capability.Actions, Capability.CosmeticsModify, Capability.RawAccess, Capability.ServerModify };

    // Expected table, one row per kind, in the order of Caps.
    private static readonly Dictionary<ServerKind, bool[]> Table = new()
    {
        [ServerKind.Menu] = new[] { true, false, false, false, false },
        [ServerKind.OfficialRanked] = new[] { true, false, false, false, false },
        [ServerKind.Unknown] = new[] { true, false, false, false, false },
        [ServerKind.OfficialCasual] = new[] { true, false, false, false, false },
        [ServerKind.Local] = new[] { true, true, true, true, true },
    };

    [Theory]
    [MemberData(nameof(AllKinds))]
    public void TableMatchesSpecForEveryKindAndCapability(ServerKind kind)
    {
        for (var i = 0; i < Caps.Length; i++)
        {
            Assert.Equal(Table[kind][i], Gate.Allows(kind, Caps[i]));
        }
    }

    [Theory]
    [MemberData(nameof(AllKinds))]
    public void DemandRefusesExactlyWhereTheTableSaysNo(ServerKind kind)
    {
        for (var i = 0; i < Caps.Length; i++)
        {
            var cap = Caps[i];
            var gate = GateOfKind(kind);
            Assert.Equal(kind, gate.Kind);
            if (Table[kind][i])
            {
                gate.Demand(cap);   // pass
            }
            else
            {
                var e = Assert.Throws<NotAllowedHereException>(() => gate.Demand(cap));   // refusal
                Assert.Equal(cap, e.Capability);
                Assert.Equal(kind, e.Kind);
            }
        }
    }

    private static Gate GateOfKind(ServerKind kind) => kind switch
    {
        ServerKind.Menu => Gate.From(new ConnectionStateMachine()),
        ServerKind.Unknown => Gate.From(Connecting()),
        ServerKind.OfficialRanked => For("Normal"),
        ServerKind.OfficialCasual => For("MediumBots"),
        ServerKind.Local => For("Custom", direct: true, build: "proleak-local:0.1"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    private static ConnectionStateMachine Connecting()
    {
        var m = new ConnectionStateMachine();
        m.OnGameServerReady();
        return m;
    }

    public static IEnumerable<object[]> QueueEntries() =>
        QueueKindTable.Entries.Select(kv => new object[] { kv.Key, kv.Value });

    [Theory]
    [MemberData(nameof(QueueEntries))]
    public void EveryQueueEntryClassifiesAsListed(string queue, ServerKind expected) =>
        Assert.Equal(expected, For(queue).Kind);

    [Fact]
    public void UnmappedQueueIsUnknown() => Assert.Equal(ServerKind.Unknown, For("BrandNewQueue2027").Kind);

    [Fact]
    public void LocalNeedsBothDirectConnectionAndMarker()
    {
        Assert.Equal(ServerKind.Local, For("Custom", true, "proleak-local:1").Kind);
        Assert.Equal(ServerKind.OfficialCasual, For("Custom", false, "proleak-local:1").Kind);
        Assert.Equal(ServerKind.Unknown, For("Normal", true, null).Kind);
        Assert.Equal(ServerKind.Unknown, For("Normal", true, "official-build").Kind);
    }

    [Fact]
    public void GateFollowsTheSourceOnEveryCall()
    {
        var source = new FixedSource(ConnectionSnapshot.Menu);
        var gate = Gate.From(source);
        Assert.Equal(ServerKind.Menu, gate.Kind);
        source.Current = ConnectionSnapshot.Connecting;
        Assert.Equal(ServerKind.Unknown, gate.Kind);
    }

    [Fact]
    public void CapabilityNamesParseAndRefuseUnknown()
    {
        Assert.Equal(Capability.CosmeticsModify, CapabilityNames.Parse("cosmetics.modify"));
        Assert.Equal(Capability.RawAccess, CapabilityNames.Parse("raw.access"));
        Assert.Equal("raw.access", CapabilityNames.Of(Capability.RawAccess));
        Assert.Throws<ArgumentException>(() => CapabilityNames.Parse("everything"));
        Assert.Equal("official_ranked", ServerKindNames.Of(ServerKind.OfficialRanked));
    }
}
