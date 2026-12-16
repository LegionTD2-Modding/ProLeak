using System.Collections.Generic;
using ProLeak.Core.Gating;
using ProLeak.Core.Text;

namespace ProLeak.Core.Events;

public enum Phase { Pre, Post }

/// <summary>The event object handlers receive. Valid only during its dispatch.</summary>
public sealed class EventContext
{
    private readonly IEventPayload _payload;
    private readonly Gate _gate;
    private readonly int _thread = System.Threading.Thread.CurrentThread.ManagedThreadId;

    internal EventContext(EventSpec spec, Phase phase, IEventPayload payload, Gate gate, long frame, long netTicks,
        object? result)
    {
        Spec = spec;
        Phase = phase;
        _payload = payload;
        _gate = gate;
        Frame = frame;
        NetTicks = netTicks;
        Result = result;
        IsLive = true;
    }

    public EventSpec Spec { get; }
    public Phase Phase { get; }
    public long Frame { get; }
    public long NetTicks { get; }
    public object? Result { get; }
    public bool Cancelled { get; private set; }
    public bool IsLive { get; private set; }

    public object? Get(string field)
    {
        EnsureLive();
        _ = Spec.Field(field) ?? throw new UnknownFieldException(Spec.Name, field);
        return _payload.Get(field);
    }

    public string GetJson(string field) => Json.Write(Get(field));

    public void Set(string field, object? value)
    {
        EnsureLive();
        var spec = Spec.Field(field) ?? throw new UnknownFieldException(Spec.Name, field);
        if (Phase == Phase.Post) { throw new ReadOnlyFieldException(Spec.Name, field, "post handlers observe only"); }
        if (!spec.Editable) { throw new ReadOnlyFieldException(Spec.Name, field, "not editable"); }
        var converted = spec.Coerce(value);
        _gate.Demand(Spec.EditCapability);
        if (spec.Cosmetic || Spec.Cosmetic) { _gate.Demand(Capability.CosmeticsModify); }
        _payload.Set(field, converted);
    }

    public void SetBool(string field, bool value) => Set(field, value);
    public void SetLong(string field, long value) => Set(field, value);
    public void SetDouble(string field, double value) => Set(field, value);
    public void SetString(string field, string? value) => Set(field, value);
    public void SetNull(string field) => Set(field, null);
    public void SetLongs(string field, long[] values) => Set(field, values);
    public void SetStrings(string field, string[] values) => Set(field, values);

    public void Cancel()
    {
        EnsureLive();
        if (Phase == Phase.Post) { throw new NotCancellableException(Spec.Name, "post handlers run after the fact"); }
        if (!Spec.Cancellable) { throw new NotCancellableException(Spec.Name, "this event cannot be stopped"); }
        _gate.Demand(Spec.CancelCapability);
        if (Spec.Cosmetic) { _gate.Demand(Capability.CosmeticsModify); }
        Cancelled = true;
    }

    public IReadOnlyDictionary<string, object?> Snapshot()
    {
        EnsureLive();
        var d = new Dictionary<string, object?>();
        foreach (var f in Spec.Fields) { d[f.Name] = _payload.Get(f.Name); }
        return d;
    }

    internal void Expire() => IsLive = false;

    // Only the dispatching thread may use the event: it is also the thread that expires it,
    // so a check and the write that follows cannot straddle the expiry.
    private void EnsureLive()
    {
        if (System.Threading.Thread.CurrentThread.ManagedThreadId != _thread) { throw new WrongThreadException(Spec.Name); }
        if (!IsLive) { throw new EventExpiredException(Spec.Name); }
    }
}
