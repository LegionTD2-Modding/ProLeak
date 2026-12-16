using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Events;
using ProLeak.Core.Gating;
using Xunit;

namespace ProLeak.Core.Tests;

internal sealed class FnHandler : IHandler
{
    private readonly Action<EventContext> _fn;
    public FnHandler(string owner, int priority, Action<EventContext> fn) { Owner = owner; Priority = priority; _fn = fn; }
    public string Owner { get; }
    public int Priority { get; }
    public void Invoke(EventContext ev) => _fn(ev);
}

internal sealed class FaultLog : IHandlerFaults
{
    public readonly List<(string Owner, string Event, Exception Error)> Items = new();
    public void OnHandlerException(string owner, string eventName, Exception error) => Items.Add((owner, eventName, error));
}

public class EventBusTests
{
    private readonly EventRegistry _registry = new();
    private readonly FaultLog _faults = new();
    private readonly FixedSource _conn = new(ConnectionSnapshot.Menu);
    private readonly Dictionary<string, int> _rank = new() { ["a"] = 0, ["b"] = 1, ["c"] = 2 };
    private readonly EventBus _bus;

    private enum Color { Red, Blue }

    public EventBusTests()
    {
        _registry.Register(new EventSpec("chat.send", EventOrigin.Curated, new[]
        {
            new FieldSpec("text", FieldType.String, typeof(string), editable: true),
            new FieldSpec("all_chat", FieldType.Bool, typeof(bool), editable: true),
            new FieldSpec("count", FieldType.Integer, typeof(ushort), editable: true),
            new FieldSpec("ratio", FieldType.Float, typeof(float), editable: true),
            new FieldSpec("color", FieldType.Enum, typeof(Color), editable: true, enumNames: new[] { "Red", "Blue" }),
            new FieldSpec("skin", FieldType.String, typeof(string), editable: true, cosmetic: true),
            new FieldSpec("sender", FieldType.Integer, typeof(int)),
        }, cancellable: true));
        _registry.Register(new EventSpec("net.out.Thing", EventOrigin.Generated,
            new[] { new FieldSpec("x", FieldType.Integer, typeof(int), editable: true) },
            cancellable: true, editCapability: Capability.Actions, cancelCapability: Capability.Actions));
        _registry.Register(new EventSpec("unit.spawned", EventOrigin.Curated,
            new[] { new FieldSpec("id", FieldType.Integer, typeof(int)) }, cancellable: false));
        _registry.Register(new EventSpec("wave.ended", EventOrigin.Curated,
            new[] { new FieldSpec("wave", FieldType.Integer, typeof(int)) }, cancellable: false, postOnly: true));
        _bus = new EventBus(_registry, Gate.From(_conn), _faults, o => _rank.TryGetValue(o, out var r) ? r : 99);
    }

    private static DictionaryPayload Chat() => new(new Dictionary<string, object?>
    {
        ["text"] = "gg ez", ["all_chat"] = false, ["count"] = Convert.ToUInt16(1), ["ratio"] = 0.5f,
        ["color"] = Color.Red, ["skin"] = "default", ["sender"] = 3,
    });

    private void Local()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("Custom", true, "proleak-local:1");
        _conn.Current = m.Current;
    }

    private void Ranked()
    {
        var m = new ConnectionStateMachine();
        m.OnWelcome("Normal", false, null);
        _conn.Current = m.Current;
    }

    [Fact]
    public void NoHandlersMeansNoContext()
    {
        Assert.False(_bus.HasHandlers("chat.send", Phase.Pre));
        Assert.Null(_bus.Pre("chat.send", Chat(), 1));
    }

    [Fact]
    public void PreHandlersRunByPriorityThenLoadRankThenSubscriptionOrder()
    {
        var order = new List<string>();
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("c", 0, _ => order.Add("c0")));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, _ => order.Add("a0")));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("b", 10, _ => order.Add("b10")));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, _ => order.Add("a0-second")));
        _bus.Pre("chat.send", Chat(), 1);
        Assert.Equal(new[] { "b10", "a0", "a0-second", "c0" }, order);
    }

    [Fact]
    public void EditsReachThePayloadAndLaterHandlers()
    {
        var payload = Chat();
        string? seen = null;
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 10, ev => ev.SetString("text", "well played")));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("b", 0, ev => seen = (ev.Get("text") as string)));
        _bus.Pre("chat.send", payload, 1);
        Assert.Equal("well played", seen);
        Assert.Equal("well played", payload.Get("text"));
    }

    [Fact]
    public void CancelStopsRemainingPreHandlers()
    {
        var ran = new List<string>();
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 10, ev => { ran.Add("a"); ev.Cancel(); }));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("b", 0, _ => ran.Add("b")));
        var ctx = _bus.Pre("chat.send", Chat(), 1)!;
        Assert.True(ctx.Cancelled);
        Assert.Equal(new[] { "a" }, ran);
    }

    [Fact]
    public void PostHandlersSeeResultAndCannotEdit()
    {
        object? result = null;
        Exception? error = null;
        _bus.Subscribe("chat.send", Phase.Post, new FnHandler("a", 0, ev =>
        {
            result = ev.Result;
            try { ev.SetString("text", "x"); } catch (Exception e) { error = e; }
        }));
        _bus.Post("chat.send", Chat(), 1, result: 42);
        Assert.Equal(42, result);
        Assert.IsType<ReadOnlyFieldException>(error);
    }

    [Fact]
    public void ReadOnlyFieldRefusesAndEditableFieldPasses()
    {
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev =>
        {
            Assert.Throws<ReadOnlyFieldException>(() => ev.SetLong("sender", 4));
            ev.SetBool("all_chat", true);
        }));
        var payload = Chat();
        _bus.Pre("chat.send", payload, 1);
        Assert.Equal(true, payload.Get("all_chat"));
        Assert.Empty(_faults.Items);
    }

    [Fact]
    public void NotCancellableRefusesAndCancellablePasses()
    {
        _bus.Subscribe("unit.spawned", Phase.Pre, new FnHandler("a", 0, ev => Assert.Throws<NotCancellableException>(() => ev.Cancel())));
        _bus.Pre("unit.spawned", new DictionaryPayload(new Dictionary<string, object?> { ["id"] = 1 }), 1);
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => ev.Cancel()));
        Assert.True(_bus.Pre("chat.send", Chat(), 1)!.Cancelled);
        Assert.Empty(_faults.Items);
    }

    [Theory]
    [InlineData("text", 5L)]
    [InlineData("all_chat", 1L)]
    [InlineData("count", 70000L)]
    [InlineData("count", -1L)]
    [InlineData("count", "3")]
    [InlineData("count", true)]
    [InlineData("ratio", "0.5")]
    [InlineData("color", "Green")]
    [InlineData("color", 7L)]
    public void WrongTypesRaiseAtAssignment(string field, object value)
    {
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => Assert.Throws<FieldTypeException>(() => ev.Set(field, value))));
        var payload = Chat();
        var before = payload.Get(field);
        _bus.Pre("chat.send", payload, 1);
        Assert.Equal(before, payload.Get(field));
        Assert.Empty(_faults.Items);
    }

    public static readonly IEnumerable<object?[]> Conversions = new[]
    {
        new object?[] { "count", 7L, Convert.ToUInt16(7) },
        new object?[] { "ratio", 2L, 2f },
        new object?[] { "ratio", 0.25, 0.25f },
        new object?[] { "color", "Blue", "Blue" },
        new object?[] { "color", 1L, "Blue" },
        new object?[] { "text", null, null },
    };

    [Theory]
    [MemberData(nameof(Conversions))]
    public void RightTypesAreConverted(string field, object? value, object? stored)
    {
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => ev.Set(field, value)));
        var payload = Chat();
        _bus.Pre("chat.send", payload, 1);
        var actual = payload.Get(field);
        Assert.Equal(stored, actual is Enum e ? e.ToString() : actual);
    }

    [Fact]
    public void CosmeticFieldRefusedOutsideLocalAndAllowedInLocal()
    {
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => ev.SetString("skin", "gold")));
        var payload = Chat();
        Ranked();
        _bus.Pre("chat.send", payload, 1);
        Assert.Equal("default", payload.Get("skin"));
        Assert.IsType<NotAllowedHereException>(_faults.Items.Single().Error);
        Local();
        _bus.Pre("chat.send", payload, 2);
        Assert.Equal("gold", payload.Get("skin"));
    }

    [Fact]
    public void OutgoingEditAndCancelRefusedInRankedAndAllowedInLocal()
    {
        _bus.Subscribe("net.out.Thing", Phase.Pre, new FnHandler("a", 0, ev => { ev.SetLong("x", 9); ev.Cancel(); }));
        var payload = new DictionaryPayload(new Dictionary<string, object?> { ["x"] = 1 });
        Ranked();
        var ctx = _bus.Pre("net.out.Thing", payload, 1)!;
        Assert.False(ctx.Cancelled);
        Assert.Equal(1, payload.Get("x"));
        Local();
        ctx = _bus.Pre("net.out.Thing", payload, 2)!;
        Assert.True(ctx.Cancelled);
        Assert.Equal(9, payload.Get("x"));
    }

    [Fact]
    public void PlayerRequestsCancelInRankedWhileTheirMessagesStayLocked()
    {
        var registry = new EventRegistry();
        foreach (var spec in Curated.PlayerActionSpecs.All) { registry.Register(spec); }
        _registry.TryGet("net.out.Thing", out var outgoing);
        registry.Register(outgoing);
        var bus = new EventBus(registry, Gate.From(_conn), _faults, _ => 0);
        var requests = Curated.PlayerActionSpecs.All.Where(s => s.Cancellable).Select(s => s.Name).ToList();
        Assert.Contains("ability.using", requests);
        foreach (var name in requests.Append("net.out.Thing"))
        {
            bus.Subscribe(name, Phase.Pre, new FnHandler("a", 0, ev => ev.Cancel()));
        }
        var empty = new Dictionary<string, object?>();
        Ranked();
        Assert.All(requests, name => Assert.True(bus.Pre(name, new DictionaryPayload(empty), 1)!.Cancelled, name));
        Assert.Empty(_faults.Items);
        Assert.False(bus.Pre("net.out.Thing", new DictionaryPayload(empty), 1)!.Cancelled);
        Assert.IsType<NotAllowedHereException>(_faults.Items.Single().Error);
    }

    [Fact]
    public void HandlerExceptionIsReportedAndOthersStillRun()
    {
        var ran = false;
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 10, _ => throw new InvalidOperationException("boom")));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("b", 0, _ => ran = true));
        var ctx = _bus.Pre("chat.send", Chat(), 1)!;
        Assert.True(ran);
        Assert.False(ctx.Cancelled);
        Assert.Equal(("a", "chat.send"), (_faults.Items.Single().Owner, _faults.Items.Single().Event));
    }

    [Fact]
    public void ContextExpiresAfterDispatch()
    {
        EventContext? kept = null;
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => kept = ev));
        var payload = Chat();
        _bus.Pre("chat.send", payload, 1);
        Assert.False(kept!.IsLive);
        Assert.Throws<EventExpiredException>(() => kept.SetString("text", "late"));
        Assert.Throws<EventExpiredException>(() => kept.Get("text"));
        Assert.Throws<EventExpiredException>(() => kept.Cancel());
        Assert.Equal("gg ez", payload.Get("text"));
    }

    [Fact]
    public void UnsubscribeStopsDelivery()
    {
        var n = 0;
        var sub = _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, _ => n++));
        _bus.Pre("chat.send", Chat(), 1);
        sub.Dispose();
        sub.Dispose();
        Assert.Null(_bus.Pre("chat.send", Chat(), 2));
        Assert.Equal(1, n);
    }

    [Fact]
    public void SubscribingDuringDispatchAffectsOnlyLaterDispatches()
    {
        var n = 0;
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, _ =>
            _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("b", 0, _ => n++))));
        _bus.Pre("chat.send", Chat(), 1);
        Assert.Equal(0, n);
        _bus.Pre("chat.send", Chat(), 2);
        Assert.Equal(1, n);
    }

    [Fact]
    public void UnknownAndUnavailableEventsRefuseSubscription()
    {
        Assert.Throws<UnknownEventException>(() => _bus.Subscribe("nope", Phase.Pre, new FnHandler("a", 0, _ => { })));
        _registry.MarkUnavailable("unit.spawned", "target Assets.Api.UnitApi:Spawn not found");
        var e = Assert.Throws<EventUnavailableException>(() => _bus.Subscribe("unit.spawned", Phase.Post, new FnHandler("a", 0, _ => { })));
        Assert.Contains("UnitApi:Spawn", e.Message);
    }

    [Fact]
    public void APostOnlyEventRefusesAPreHandler()
    {
        var e = Assert.Throws<PostOnlyEventException>(() => _bus.Subscribe("wave.ended", Phase.Pre, new FnHandler("a", 0, _ => { })));
        Assert.Contains("wave.ended", e.Message);
        using var post = _bus.Subscribe("wave.ended", Phase.Post, new FnHandler("a", 0, _ => { }));
        using var pre = _bus.Subscribe("unit.spawned", Phase.Pre, new FnHandler("a", 0, _ => { }));
    }

    [Fact]
    public void PrefixActiveTracksNetSubscriptions()
    {
        Assert.False(_bus.PrefixActive("net.out."));
        var sub = _bus.Subscribe("net.out.Thing", Phase.Post, new FnHandler("a", 0, _ => { }));
        Assert.True(_bus.PrefixActive("net.out."));
        sub.Dispose();
        Assert.False(_bus.PrefixActive("net.out."));
    }

    [Fact]
    public void UnknownFieldRaises()
    {
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => Assert.Throws<UnknownFieldException>(() => ev.Get("nope"))));
        _bus.Pre("chat.send", Chat(), 1);
        Assert.Empty(_faults.Items);
    }

    [Fact]
    public void CompletedSeesFinalValuesAndCancellation()
    {
        var records = new List<(string Name, Phase Phase, bool Cancelled, object? Text)>();
        _bus.Completed = ev => records.Add((ev.Spec.Name, ev.Phase, ev.Cancelled, ev.Snapshot()["text"]));
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev => { ev.SetString("text", "x"); ev.Cancel(); }));
        _bus.Pre("chat.send", Chat(), 1);
        object? text = "x";
        Assert.Equal(("chat.send", Phase.Pre, true, text), records.Single());
    }

    [Fact]
    public void WorkerThreadCannotTouchALiveEvent()
    {
        Exception? fromWorker = null;
        _bus.Subscribe("chat.send", Phase.Pre, new FnHandler("a", 0, ev =>
        {
            var t = new System.Threading.Thread(() =>
            {
                try { ev.SetString("text", "from worker"); } catch (Exception e) { fromWorker = e; }
            });
            t.Start();
            t.Join();
            ev.SetString("text", "from dispatcher");   // pass: the dispatching thread
        }));
        var payload = Chat();
        _bus.Pre("chat.send", payload, 1);
        Assert.IsType<WrongThreadException>(fromWorker);
        Assert.Equal("from dispatcher", payload.Get("text"));
    }

    [Fact]
    public void AnObservedEventIsDispatchedWithoutHandlers()
    {
        var seen = new List<string>();
        _bus.Completed = ctx => seen.Add($"{ctx.Spec.Name}:{ctx.Phase}");
        Assert.False(_bus.HasHandlers("chat.send", Phase.Post));
        _bus.Post("chat.send", Chat(), 1);
        Assert.Empty(seen);                                          // nobody listens: nothing is built
        _bus.Observed = name => name == "chat.send";
        Assert.True(_bus.HasHandlers("chat.send", Phase.Post));
        Assert.False(_bus.HasHandlers("chat.send", Phase.Pre));      // observers get the post phase
        Assert.Null(_bus.Pre("chat.send", Chat(), 1));
        _bus.Post("chat.send", Chat(), 1);
        Assert.Equal(new[] { "chat.send:Post" }, seen);
    }
}
