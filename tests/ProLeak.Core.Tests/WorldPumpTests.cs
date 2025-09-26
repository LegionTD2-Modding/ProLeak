using System.Collections.Generic;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class WorldPumpTests
{
    private readonly EventRegistry _registry = new();
    private readonly EventBus _bus;
    private int _reads;
    private long _frame = 1;
    private string _phase = "build";

    public WorldPumpTests()
    {
        foreach (var s in WorldSpecs.All) { _registry.Register(s); }
        _bus = new EventBus(_registry, Gate.From(new FixedSource(ConnectionSnapshot.Menu)), new FaultLog(), _ => 0);
    }

    private WorldPump Pump() => new(() =>
    {
        _reads++;
        return new WorldFrame { Frame = _frame, Phase = _phase };
    }, _bus, () => _frame);

    [Fact]
    public void DiffRunsOnlyWithSubscribers()
    {
        var pump = Pump();
        pump.Tick();
        pump.Tick();
        Assert.Equal(0, _reads);
        var seen = new List<string>();
        using (_bus.Subscribe("phase.changed", Phase.Post, new FnHandler("p", 0, ev => seen.Add(ev.Spec.Name))))
        {
            pump.Tick();                 // baseline
            _frame++;
            _phase = "fight";
            pump.Tick();
            Assert.Equal(new[] { "phase.changed" }, seen);
        }
        var before = _reads;
        _frame++;
        pump.Tick();
        Assert.Equal(before, _reads);
    }

    [Fact]
    public void JsonReadsOncePerFrame()
    {
        var pump = Pump();
        Assert.Contains("\"frame\":1", pump.Json());
        pump.Json();
        Assert.Equal(1, _reads);
        _frame++;
        pump.Json();
        Assert.Equal(2, _reads);
    }

    [Fact]
    public void ResetMakesTheNextFrameABaseline()
    {
        var pump = Pump();
        var seen = new List<string>();
        using var sub = _bus.Subscribe("phase.changed", Phase.Post, new FnHandler("p", 0, ev => seen.Add(ev.Spec.Name)));
        pump.Tick();
        pump.Reset();                    // a new game or a reconnect
        _frame++;
        _phase = "fight";
        pump.Tick();
        Assert.Empty(seen);
    }

    [Fact]
    public void InvalidateReadsAgainInTheSameFrame()
    {
        var pump = Pump();
        var before = pump.Stamp();
        pump.Json();
        Assert.Equal(before, pump.Stamp());
        pump.Invalidate();                 // a unit appeared or died after this frame's read
        Assert.NotEqual(before, pump.Stamp());
        pump.Json();
        Assert.Equal(2, _reads);
    }

    [Fact]
    public void TheStampMovesWithTheFrame()
    {
        var pump = Pump();
        var before = pump.Stamp();
        _frame++;
        Assert.NotEqual(before, pump.Stamp());
    }

    [Fact]
    public void NoGameMeansNoFrame()
    {
        var pump = new WorldPump(() => { _reads++; return null; }, _bus, () => _frame);
        Assert.Null(pump.Json());
    }
}
