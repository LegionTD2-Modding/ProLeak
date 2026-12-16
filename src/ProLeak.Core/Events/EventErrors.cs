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

/// <summary>A ProLeak feature is off on this game version: what it depends on changed, and nobody forced it.</summary>
public class FeatureUnavailableException : InvalidOperationException
{
    public FeatureUnavailableException(string feature, string reason)
        : base($"{feature} is unavailable on this game version: {reason}. It can be run anyway from Mods > About > Game version")
    {
        Feature = feature;
    }

    public string Feature { get; }
}

/// <summary>A player action whose game calls changed on this game version.</summary>
public sealed class ActionUnavailableException : FeatureUnavailableException
{
    public ActionUnavailableException(string feature, string reason) : base(feature, reason) { }
}

/// <summary>An advanced API call on a game type that changed on this game version.</summary>
public sealed class AdvancedUnavailableException : FeatureUnavailableException
{
    public AdvancedUnavailableException(string feature, string reason) : base(feature, reason) { }
}

/// <summary>An edit of a request this client sends that the client itself could not have sent.</summary>
public sealed class EditRefusedException : EventException
{
    public EditRefusedException(string ev, string field, string reason) : base($"{ev}: {field}: {reason}") { }
}
