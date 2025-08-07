using System;
using System.Collections.Generic;
using System.Threading;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;

namespace ProLeak.Core.Leak;

/// <summary>
/// Bounded multi-producer, single-consumer ring. A writer claims a ticket and overwrites
/// its slot without waiting; the reader detects overwritten records by their tickets and
/// counts them as dropped.
/// </summary>
public sealed class LeakRing
{
    private readonly LeakRecord?[] _slots;
    private long _head;    // last claimed ticket
    private long _tail = 1;
    private long _dropped;

    public LeakRing(int capacity)
    {
        if (capacity < 2) { throw new ArgumentOutOfRangeException(nameof(capacity)); }
        _slots = new LeakRecord?[capacity];
    }

    /// <summary>Records lost to overflow: those the reader skipped plus those overwritten and not yet reached.</summary>
    public long Dropped
    {
        get
        {
            var unread = Interlocked.Read(ref _head) - (Volatile.Read(ref _tail) - 1) - _slots.Length;
            return Interlocked.Read(ref _dropped) + Math.Max(0, unread);
        }
    }

    public void Write(LeakRecord record)
    {
        var ticket = Interlocked.Increment(ref _head);
        record.Ticket = ticket;
        Volatile.Write(ref _slots[ticket % _slots.Length], record);
    }

    public bool TryRead(out LeakRecord record)
    {
        while (true)
        {
            // Records still in the ring are tickets head - capacity + 1 .. head.
            var oldest = Interlocked.Read(ref _head) - _slots.Length + 1;
            if (_tail < oldest)
            {
                Interlocked.Add(ref _dropped, oldest - _tail);
                _tail = oldest;
            }
            var slot = Volatile.Read(ref _slots[_tail % _slots.Length]);
            if (slot != null && slot.Ticket == _tail)
            {
                record = slot;
                _tail++;
                return true;
            }
            if (slot != null && slot.Ticket > _tail)
            {
                continue;   // lapped while reading; recompute the oldest ticket
            }
            record = null!;
            return false;   // claimed but not written yet, or nothing new
        }
    }
}

public static class LeakTap
{
    public static void Attach(EventBus bus, LeakRing ring, Func<string, bool> wants)
    {
        bus.Completed = ctx =>
        {
            if (!wants(ctx.Spec.Name)) { return; }
            ring.Write(new LeakRecord("event", ctx.Spec.Name, ctx.Phase == Phase.Pre ? "pre" : "post",
                ctx.Cancelled, ctx.Snapshot(), DateTime.UtcNow.Ticks, ctx.Frame, ctx.NetTicks));
        };
    }

    public static ILogSink LogSink(LeakRing ring, Func<long> frame) => new RingLogSink(ring, frame);

    private sealed class RingLogSink : ILogSink
    {
        private readonly LeakRing _ring;
        private readonly Func<long> _frame;

        public RingLogSink(LeakRing ring, Func<long> frame)
        {
            _ring = ring;
            _frame = frame;
        }

        public void Write(in LogRecord r) =>
            _ring.Write(new LeakRecord("log", r.Source, r.Level.ToString().ToLowerInvariant(), false,
                new Dictionary<string, object?> { ["message"] = r.Message }, r.Utc.Ticks, _frame(), 0));
    }
}
