using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ProLeak.Core.Gating;

namespace ProLeak.Core.Events;

public interface IHandler
{
    string Owner { get; }
    int Priority { get; }
    void Invoke(EventContext ev);
}

public interface IHandlerFaults
{
    void OnHandlerException(string owner, string eventName, Exception error);
}

/// <summary>
/// Pre/post dispatch. Handler lists are immutable arrays replaced on change, so dispatch
/// never locks and a subscription made during dispatch applies from the next dispatch.
/// </summary>
public sealed class EventBus
{
    private static readonly string[] TrackedPrefixes = { "net.in.", "net.out." };

    private readonly EventRegistry _registry;
    private readonly Gate _gate;
    private readonly IHandlerFaults _faults;
    private readonly Func<string, int> _loadRank;
    private readonly object _write = new();
    private readonly Dictionary<string, int> _prefixCounts = new(StringComparer.Ordinal);
    private Dictionary<(string, Phase), Entry[]> _handlers = new();
    private long _seq;

    private sealed class Entry
    {
        public Entry(IHandler handler, long seq) { Handler = handler; Seq = seq; }
        public IHandler Handler { get; }
        public long Seq { get; }
    }

    public EventBus(EventRegistry registry, Gate gate, IHandlerFaults faults, Func<string, int> loadRank)
    {
        _registry = registry;
        _gate = gate;
        _faults = faults;
        _loadRank = loadRank;
        foreach (var p in TrackedPrefixes) { _prefixCounts[p] = 0; }
    }

    public Action<EventContext>? Completed { get; set; }

    /// <summary>
    /// Events something outside the plugins watches through <see cref="Completed"/> (the event
    /// stream). An observed event counts as handled in the post phase, so producers build it and
    /// <see cref="Post"/> dispatches it with no handler. Called on the game thread; must not block.
    /// </summary>
    public Func<string, bool>? Observed { get; set; }

    public IDisposable Subscribe(string eventName, Phase phase, IHandler handler)
    {
        if (!_registry.TryGet(eventName, out var spec)) { throw new UnknownEventException(eventName); }
        var reason = _registry.UnavailableReason(eventName);
        if (reason != null) { throw new EventUnavailableException(eventName, reason); }
        if (phase == Phase.Pre && spec.PostOnly) { throw new PostOnlyEventException(eventName); }

        Entry entry;
        lock (_write)
        {
            entry = new Entry(handler, ++_seq);
            var key = (eventName, phase);
            var copy = new Dictionary<(string, Phase), Entry[]>(_handlers);
            var list = copy.TryGetValue(key, out var existing) ? existing.ToList() : new List<Entry>();
            list.Add(entry);
            copy[key] = list
                .OrderByDescending(e => e.Handler.Priority)
                .ThenBy(e => _loadRank(e.Handler.Owner))
                .ThenBy(e => e.Seq)
                .ToArray();
            Volatile.Write(ref _handlers, copy);
            AdjustPrefix(eventName, +1);
        }
        return new Subscription(this, eventName, phase, entry);
    }

    public bool HasHandlers(string eventName, Phase phase) =>
        (Volatile.Read(ref _handlers).TryGetValue((eventName, phase), out var list) && list.Length > 0) ||
        (phase == Phase.Post && Observed?.Invoke(eventName) == true);

    public bool PrefixActive(string prefix)
    {
        lock (_write) { return _prefixCounts.TryGetValue(prefix, out var n) && n > 0; }
    }

    public EventContext? Pre(string eventName, IEventPayload payload, long frame, long netTicks = 0)
    {
        if (!Volatile.Read(ref _handlers).TryGetValue((eventName, Phase.Pre), out var list) || list.Length == 0)
        {
            return null;
        }
        var ctx = new EventContext(Spec(eventName), Phase.Pre, payload, _gate, frame, netTicks, null);
        foreach (var e in list)
        {
            Invoke(e.Handler, ctx);
            if (ctx.Cancelled) { break; }
        }
        Finish(ctx);
        return ctx;
    }

    public void Post(string eventName, IEventPayload payload, long frame, object? result = null, long netTicks = 0)
    {
        if (!Volatile.Read(ref _handlers).TryGetValue((eventName, Phase.Post), out var list) || list.Length == 0)
        {
            if (Observed?.Invoke(eventName) != true) { return; }
            list = Array.Empty<Entry>();
        }
        var ctx = new EventContext(Spec(eventName), Phase.Post, payload, _gate, frame, netTicks, result);
        foreach (var e in list) { Invoke(e.Handler, ctx); }
        Finish(ctx);
    }

    private EventSpec Spec(string name) =>
        _registry.TryGet(name, out var s) ? s : throw new UnknownEventException(name);

    private void Invoke(IHandler handler, EventContext ctx)
    {
        try
        {
            handler.Invoke(ctx);
        }
        catch (Exception e)
        {
            _faults.OnHandlerException(handler.Owner, ctx.Spec.Name, e);
        }
    }

    private void Finish(EventContext ctx)
    {
        try { Completed?.Invoke(ctx); }
        catch (Exception e) { _faults.OnHandlerException("core", ctx.Spec.Name, e); }
        ctx.Expire();
    }

    private void Remove(string eventName, Phase phase, Entry entry)
    {
        lock (_write)
        {
            var key = (eventName, phase);
            if (!_handlers.TryGetValue(key, out var list) || !list.Contains(entry)) { return; }
            var copy = new Dictionary<(string, Phase), Entry[]>(_handlers) { [key] = list.Where(e => e != entry).ToArray() };
            Volatile.Write(ref _handlers, copy);
            AdjustPrefix(eventName, -1);
        }
    }

    private void AdjustPrefix(string eventName, int delta)
    {
        foreach (var p in TrackedPrefixes)
        {
            if (eventName.StartsWith(p, StringComparison.Ordinal)) { _prefixCounts[p] += delta; }
        }
    }

    private sealed class Subscription : IDisposable
    {
        private readonly EventBus _bus;
        private readonly string _event;
        private readonly Phase _phase;
        private readonly Entry _entry;
        private int _disposed;

        public Subscription(EventBus bus, string ev, Phase phase, Entry entry)
        {
            _bus = bus;
            _event = ev;
            _phase = phase;
            _entry = entry;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) { _bus.Remove(_event, _phase, _entry); }
        }
    }
}
