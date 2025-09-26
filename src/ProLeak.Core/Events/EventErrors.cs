using System;

namespace ProLeak.Core.Events;

public abstract class EventException : InvalidOperationException
{
    protected EventException(string message) : base(message) { }
}

public sealed class ReadOnlyFieldException : EventException
{
    public ReadOnlyFieldException(string ev, string field, string why) : base($"{ev}.{field} is read-only ({why})") { }
}

public sealed class NotCancellableException : EventException
{
    public NotCancellableException(string ev, string why) : base($"{ev} cannot be cancelled ({why})") { }
}

public sealed class FieldTypeException : EventException
{
    public FieldTypeException(string field, string expected, object? got)
        : base($"{field} expects {expected}, got {(got == null ? "None" : got.GetType().Name + " " + got)}") { }
}

public sealed class UnknownFieldException : EventException
{
    public UnknownFieldException(string ev, string field) : base($"{ev} has no field '{field}'") { }
}

public sealed class EventExpiredException : EventException
{
    public EventExpiredException(string ev) : base($"{ev}: the event was already dispatched; keep values, not the event") { }
}

public sealed class UnknownEventException : EventException
{
    public UnknownEventException(string ev) : base($"no event named '{ev}'") { }
}

public sealed class EventUnavailableException : EventException
{
    public EventUnavailableException(string ev, string reason) : base($"{ev} is unavailable on this game version: {reason}") { }
}

public sealed class PostOnlyEventException : EventException
{
    public PostOnlyEventException(string ev) : base($"{ev} is raised after the game acts only; subscribe without pre=True") { }
}

public sealed class WrongThreadException : EventException
{
    public WrongThreadException(string ev) : base($"{ev}: only the thread that dispatches the event may use it") { }
}
