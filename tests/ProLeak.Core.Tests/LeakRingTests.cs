using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Leak;
using Xunit;

namespace ProLeak.Core.Tests;

public class LeakRingTests
{
    private static LeakRecord R(string name) =>
        new("event", name, "pre", false, new Dictionary<string, object?>(), 0, 0, 0);

    [Fact]
    public void ReadsInOrder()
    {
        var ring = new LeakRing(8);
        ring.Write(R("a"));
        ring.Write(R("b"));
        Assert.True(ring.TryRead(out var x));
        Assert.True(ring.TryRead(out var y));
        Assert.False(ring.TryRead(out _));
        Assert.Equal(("a", "b"), (x.Name, y.Name));
    }

    [Fact]
    public void OverflowDropsOldestAndCounts()
    {
        var ring = new LeakRing(4);
        for (var i = 0; i < 10; i++) { ring.Write(R(i.ToString())); }
        var names = new List<string>();
        while (ring.TryRead(out var r)) { names.Add(r.Name); }
        Assert.Equal(new[] { "6", "7", "8", "9" }, names);
        Assert.Equal(6, ring.Dropped);
    }

    [Fact]
    public void ManyProducersOneConsumerNeitherDuplicatesNorReorders()
    {
        var ring = new LeakRing(1 << 16);
        Parallel.For(0, 4, p => { for (var i = 0; i < 10000; i++) { ring.Write(R($"{p}:{i}")); } });
        var last = new int[] { -1, -1, -1, -1 };
        var count = 0;
        while (ring.TryRead(out var r))
        {
            var parts = r.Name.Split(':');
            var p = int.Parse(parts[0]);
            var i = int.Parse(parts[1]);
            Assert.True(i > last[p]);
            last[p] = i;
            count++;
        }
        Assert.Equal(40000 - ring.Dropped, count);
    }

    [Fact]
    public void WriterNeverWaitsOnASlowReader()
    {
        var ring = new LeakRing(16);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 100000; i++) { ring.Write(R("x")); }
        Assert.True(sw.ElapsedMilliseconds < 2000);
        Assert.True(ring.Dropped >= 100000 - 16);
    }

    [Fact]
    public void TapRecordsCancelledPreWithFinalFields()
    {
        var reg = new EventRegistry();
        reg.Register(new EventSpec("chat.send", EventOrigin.Curated,
            new[] { new FieldSpec("text", FieldType.String, typeof(string), editable: true) }, cancellable: true));
        var bus = new EventBus(reg, Gate.From(new FixedSource(ConnectionSnapshot.Menu)), new FaultLog(), _ => 0);
        var ring = new LeakRing(8);
        LeakTap.Attach(bus, ring, name => true);
        bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => { ev.SetString("text", "edited"); ev.Cancel(); }));
        bus.Pre("chat.send", new DictionaryPayload(new Dictionary<string, object?> { ["text"] = "orig" }), 5, netTicks: 77);
        Assert.True(ring.TryRead(out var r));
        object? text = "edited";
        Assert.Equal(("chat.send", "pre", true, text, 5L, 77L), (r.Name, r.Phase, r.Cancelled, r.Fields["text"], r.Frame, r.NetTicks));
    }

    [Fact]
    public void TheLogSinkWritesOnlyWhileSomeoneReadsTheLog()
    {
        var ring = new LeakRing(16);
        var wanted = false;
        var sink = LeakTap.LogSink(ring, () => 3, () => wanted);
        sink.Write(new ProLeak.Core.Logging.LogRecord(System.DateTime.UtcNow, "core", ProLeak.Core.Logging.LogLevel.Info, "unread"));
        Assert.False(ring.TryRead(out _));
        wanted = true;
        sink.Write(new ProLeak.Core.Logging.LogRecord(System.DateTime.UtcNow, "core", ProLeak.Core.Logging.LogLevel.Info, "read"));
        Assert.True(ring.TryRead(out var r));
        Assert.Equal("read", r.Fields["message"]);
    }
}
