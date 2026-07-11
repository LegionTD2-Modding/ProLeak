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

    private int _headers;
    private int _units;

    private WorldPump Light() => new(() =>
    {
        _reads++;
        return new WorldFrame { Frame = _frame, Phase = _phase, Units = new[] { new UnitState { Id = 7, Type = "crab_unit_id" } } };
    }, _bus, () => _frame, readHeader: () =>
    {
        _headers++;
        return new WorldFrame { Frame = _frame, Phase = _phase };
    }, readUnit: id =>
    {
        _units++;
        return id == 7 ? new UnitState { Id = 7, Type = "crab_unit_id" } : null;
    });

    [Fact]
    public void AHeaderOrOneUnitNeverReadsTheWholeWorld()
    {
        var pump = Light();
        Assert.Contains("\"phase\":\"build\"", pump.HeaderJson());
        Assert.Contains("\"units\":[]", pump.HeaderJson());
        Assert.Contains("crab_unit_id", pump.UnitJson(7));
        Assert.Equal("null", pump.UnitJson(8));
        Assert.Equal((0, 1, 2), (_reads, _headers, _units));
    }

    [Fact]
    public void AHeaderIsReadOncePerFrameAndAgainAfterAUnitCameOrWent()
    {
        var pump = Light();
        pump.HeaderJson();
        pump.HeaderJson();
        Assert.Equal(1, _headers);
        pump.Invalidate();
        pump.HeaderJson();
        Assert.Equal(2, _headers);
        _frame++;
        pump.HeaderJson();
        Assert.Equal(3, _headers);
    }

    [Fact]
    public void OnceTheWholeWorldIsReadTheHeaderAndUnitsComeFromIt()
    {
        var pump = Light();
        pump.Json();
        Assert.Contains("\"units\":[]", pump.HeaderJson());
        Assert.Contains("crab_unit_id", pump.UnitJson(7));
        Assert.Equal((1, 0, 0), (_reads, _headers, _units));
        Assert.Equal(1, pump.LastUnits);
    }

    [Fact]
    public void EventsOfPlayersAndPhasesReadOnlyTheHeader()
    {
        var pump = Light();
        var seen = new List<string>();
        using var sub = _bus.Subscribe("wave.ended", Phase.Post, new FnHandler("p", 0, ev => seen.Add(ev.Spec.Name)));
        pump.Tick();
        _frame++;
        _phase = "fight";
        pump.Tick();
        _frame++;
        _phase = "build";
        pump.Tick();
        Assert.Equal(new[] { "wave.ended" }, seen);
        Assert.Equal((0, 3), (_reads, _headers));
    }

    [Fact]
    public void EventsOfPlacedFightersReadTheWholeWorld()
    {
        var pump = Light();
        using var sub = _bus.Subscribe("unit.upgraded", Phase.Post, new FnHandler("p", 0, _ => { }));
        pump.Tick();
        _frame++;
        pump.Tick();
        Assert.Equal((2, 0), (_reads, _headers));
    }

    [Fact]
    public void AWholeWorldReadThisFrameServesTheEvents()
    {
        var pump = Light();
        using var sub = _bus.Subscribe("wave.ended", Phase.Post, new FnHandler("p", 0, _ => { }));
        pump.Json();
        pump.Tick();
        Assert.Equal((1, 0), (_reads, _headers));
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
