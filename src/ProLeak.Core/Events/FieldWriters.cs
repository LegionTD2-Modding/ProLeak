using System;
using System.Collections.Generic;

namespace ProLeak.Core.Events;

/// <summary>
/// Checks each edit of one request before it reaches the message: <c>write</c> applies the edit
/// (the field's message write) to whatever payload it is given. A checker applies it to a pending
/// view of the message, checks the request as it would be, then writes the view through, or
/// throws <see cref="EditRefusedException"/> and leaves the message as it was.
/// </summary>
public interface IRequestChecker
{
    void Write(IEventPayload message, string field, Action<IEventPayload> write);
}

/// <summary>Builds the checker of one request, on its first edit.</summary>
public delegate IRequestChecker RequestCheckFactory(string ev, IEventPayload message);

/// <summary>
/// A message's fields with pending writes over them: reads see the writes, and <see cref="Commit"/>
/// writes them to the message in the order they were made.
/// </summary>
public sealed class RequestView : IEventPayload
{
    private readonly IEventPayload _message;
    private readonly List<string> _order = new();
    private readonly Dictionary<string, object?> _pending = new(StringComparer.Ordinal);
    private Dictionary<string, object?>? _intents;

    public RequestView(IEventPayload message) => _message = message;

    public object? Get(string field) => _pending.TryGetValue(field, out var v) ? v : _message.Get(field);

    /// <summary>A field of the message as it stands before this edit.</summary>
    public object? Before(string field) => _message.Get(field);

    public void Set(string field, object? value)
    {
        if (!_pending.ContainsKey(field)) { _order.Add(field); }
        _pending[field] = value;
    }

    /// <summary>
    /// Keeps an edited event field that no message field holds as such (a signal's unit type), for
    /// the check to turn into message fields. An intent never reaches the message by itself.
    /// </summary>
    public void Intend(string field, object? value) => (_intents ??= new(StringComparer.Ordinal))[field] = value;

    public bool Intended(string field, out object? value)
    {
        value = null;
        return _intents != null && _intents.TryGetValue(field, out value);
    }

    public void Commit()
    {
        foreach (var field in _order) { _message.Set(field, _pending[field]); }
    }
}
