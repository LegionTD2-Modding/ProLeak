using System;
using System.Collections.Generic;

namespace ProLeak.Core.Events;

/// <summary>Presents a curated event's field names over another payload, plus constant fields.</summary>
public sealed class MappedPayload : IEventPayload
{
    private static readonly IReadOnlyDictionary<string, object?> NoConstants = new Dictionary<string, object?>();

    private readonly IEventPayload _inner;
    private readonly IReadOnlyDictionary<string, string> _map;
    private readonly IReadOnlyDictionary<string, object?> _constants;
    private readonly IReadOnlyDictionary<string, Func<IEventPayload, object?>>? _derived;

    public MappedPayload(IEventPayload inner, IReadOnlyDictionary<string, string> map,
        IReadOnlyDictionary<string, object?>? constants = null,
        IReadOnlyDictionary<string, Func<IEventPayload, object?>>? derived = null)
    {
        _inner = inner;
        _map = map;
        _constants = constants ?? NoConstants;
        _derived = derived;
    }

    public object? Get(string field)
    {
        if (_constants.TryGetValue(field, out var c)) { return c; }
        if (_derived != null && _derived.TryGetValue(field, out var d)) { return d(_inner); }
        return _map.TryGetValue(field, out var source) ? _inner.Get(source) : throw new KeyNotFoundException(field);
    }

    public void Set(string field, object? value)
    {
        if (_map.TryGetValue(field, out var source))
        {
            _inner.Set(source, value);
            return;
        }
        throw new ReadOnlyFieldException("event", field, "fixed for this message kind");
    }
}
