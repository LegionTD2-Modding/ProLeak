using System;
using System.Collections.Generic;
using ProLeak.Core.Curated;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using ProLeak.Core.Net;
using Xunit;

namespace ProLeak.Core.Tests;

public sealed class TestUnitsMessage : aag.Natives.Lib.Networking.Common.GenericMessage
{
    public short builder;
    public short[] units = Array.Empty<short>();
    public TestPoint point = new(1f, 2f);
}

public readonly struct TestPoint(float x, float z)
{
    public readonly float x = x;
    public readonly float z = z;
}

public class MappedPayloadWriterTests
{
    private sealed class Recording : IRequestChecker
    {
        public readonly List<string> Writes = new();
        public Func<string, string?> Refuse { get; set; } = _ => null;

        public void Write(IEventPayload message, string field, Action<IEventPayload> write)
        {
            var reason = Refuse(field);
            if (reason != null) { throw new EditRefusedException("test.buying", field, reason); }
            Writes.Add(field);
            write(message);
        }
    }

    private static readonly EventSpec Buying = new("test.buying", EventOrigin.Curated, new[]
    {
        new FieldSpec("type", FieldType.String, typeof(string), editable: true),
        new FieldSpec("builder", FieldType.Integer, typeof(int), editable: true),
        new FieldSpec("units", FieldType.List, typeof(IReadOnlyList<int>), editable: true),
        new FieldSpec("kind", FieldType.String, typeof(string), editable: true),
    }, cancellable: true);

    private int _built;
    private readonly Recording _checker = new();

    private CuratedMapping Mapping(bool checkedRequest, Action<IEventPayload, object?>? kindWriter = null) => new(
        "test.buying", "TestMessage",
        new Dictionary<string, string> { ["type"] = "unitType", ["builder"] = "builder", ["units"] = "units" },
        new Dictionary<string, object?>(),
        new Dictionary<string, Func<IEventPayload, object?>> { ["kind"] = m => "k:" + m.Get("pingType") },
        inverse: kindWriter == null ? null : new Dictionary<string, Action<IEventPayload, object?>> { ["kind"] = kindWriter },
        check: checkedRequest ? (_, _) => { _built++; return _checker; } : null);

    private static Dictionary<string, object?> Message() => new()
    {
        ["unitType"] = "snail_unit_id", ["builder"] = Convert.ToInt16(4), ["units"] = new short[] { 7 }, ["pingType"] = "Regular",
    };

    private static EventBus Bus(EventSpec spec)
    {
        var registry = new EventRegistry();
        registry.Register(spec);
        var conn = new FixedSource(ConnectionSnapshot.Menu);
        var m = new ConnectionStateMachine();
        m.OnWelcome("Normal", false, null);
        conn.Current = m.Current;
        return new EventBus(registry, Gate.From(conn), new FaultLog(), _ => 0);
    }

    [Fact]
    public void UneditedRequestNeverBuildsAChecker()
    {
        var payload = Mapping(checkedRequest: true).Wrap(new DictionaryPayload(Message()));
        Assert.Equal("snail_unit_id", payload.Get("type"));
        Assert.Equal("k:Regular", payload.Get("kind"));
        Assert.Equal(0, _built);
    }

    [Fact]
    public void FirstEditBuildsTheCheckerOnceAndEveryEditUsesIt()
    {
        var message = Message();
        var bus = Bus(Buying);
        bus.Subscribe("test.buying", Phase.Pre, new FnHandler("a", 10, ev => ev.SetString("type", "imp_unit_id")));
        bus.Subscribe("test.buying", Phase.Pre, new FnHandler("b", 0, ev => ev.SetLong("builder", 5)));
        bus.Pre("test.buying", Mapping(checkedRequest: true).Wrap(new DictionaryPayload(message)), 1);
        Assert.Equal(1, _built);
        Assert.Equal(new[] { "type", "builder" }, _checker.Writes);
        Assert.Equal("imp_unit_id", message["unitType"]);
        Assert.Equal(5, message["builder"]);
    }

    [Fact]
    public void RefusedWriteLeavesTheMessageAndRaises()
    {
        var message = Message();
        _checker.Refuse = field => field == "type" ? "not in this builder's shop" : null;
        var bus = Bus(Buying);
        Exception? seen = null;
        bus.Subscribe("test.buying", Phase.Pre, new FnHandler("a", 10, ev =>
        {
            try { ev.SetString("type", "imp_unit_id"); }
            catch (EditRefusedException e) { seen = e; }
        }));
        bus.Subscribe("test.buying", Phase.Pre, new FnHandler("b", 0, ev => ev.SetLong("builder", 5)));
        bus.Pre("test.buying", Mapping(checkedRequest: true).Wrap(new DictionaryPayload(message)), 1);
        Assert.Equal("test.buying: type: not in this builder's shop", seen!.Message);
        Assert.Equal("snail_unit_id", message["unitType"]);
        Assert.Equal(1, _built);
        Assert.Equal(5, message["builder"]);
    }

    [Fact]
    public void DirectWriterWithoutCheck()
    {
        var message = Message();
        object? written = null;
        var payload = Mapping(checkedRequest: false, (m, v) => { written = v; m.Set("pingType", "Help"); })
            .Wrap(new DictionaryPayload(message));
        payload.Set("type", "imp_unit_id");
        payload.Set("kind", "help");
        Assert.Equal("imp_unit_id", message["unitType"]);
        Assert.Equal("help", written);
        Assert.Equal("Help", message["pingType"]);
        Assert.Equal(0, _built);
    }

    [Fact]
    public void ComputedFieldWithoutAWriterStaysReadOnly()
    {
        var payload = Mapping(checkedRequest: false).Wrap(new DictionaryPayload(Message()));
        Assert.Throws<ReadOnlyFieldException>(() => payload.Set("kind", "help"));
    }

    [Fact]
    public void ListFieldCoercesToIntArray()
    {
        var units = Buying.Field("units")!;
        Assert.Equal(new[] { 3, 4 }, units.Coerce(new long[] { 3, 4 }));
        Assert.Throws<FieldTypeException>(() => units.Coerce(new object[] { "x" }));
        Assert.Throws<FieldTypeException>(() => units.Coerce(new long[] { long.MaxValue }));
        Assert.Throws<ArgumentException>(() => new FieldSpec("o", FieldType.Object, typeof(object), editable: true));
    }

    [Fact]
    public void AMessageFieldTakesTheValueInItsOwnType()
    {
        var spec = MessageSchema.Events(new[] { new MessageInfo(typeof(TestUnitsMessage), 1, 1) }, CosmeticTable.Parse("{}"))[0];
        var m = new TestUnitsMessage();
        var p = new ObjectPayload(m, spec);
        p.Set("builder", 9);
        p.Set("units", new[] { 3, 4 });
        Assert.Equal(Convert.ToInt16(9), m.builder);
        Assert.Equal(new short[] { 3, 4 }, m.units);
        Assert.Throws<FieldTypeException>(() => p.Set("builder", 40000));
    }

    [Fact]
    public void AMessageStructTakesItsFieldsFromADictionary()
    {
        var spec = MessageSchema.Events(new[] { new MessageInfo(typeof(TestUnitsMessage), 1, 1) }, CosmeticTable.Parse("{}"))[0];
        var m = new TestUnitsMessage();
        var p = new ObjectPayload(m, spec);
        p.Set("point", new Dictionary<string, object?> { ["x"] = 5.0, ["z"] = 2f });
        Assert.Equal((5f, 2f), (m.point.x, m.point.z));
        Assert.Throws<FieldTypeException>(() => p.Set("point", new Dictionary<string, object?> { ["x"] = 5f, ["y"] = 2f }));
        Assert.Equal((5f, 2f), (m.point.x, m.point.z));
    }
}
