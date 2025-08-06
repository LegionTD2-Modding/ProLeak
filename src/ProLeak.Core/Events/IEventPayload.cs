using System;
using System.Collections.Generic;

namespace ProLeak.Core.Events;

/// <summary>Raw field access over whatever object an event wraps. Values are already the field's CLR type.</summary>
public interface IEventPayload
{
    object? Get(string field);
    void Set(string field, object? value);
}

public sealed class DictionaryPayload : IEventPayload
{
    private readonly IDictionary<string, object?> _values;

    public DictionaryPayload(IDictionary<string, object?> values) => _values = values;

    public object? Get(string field) =>
        _values.TryGetValue(field, out var v) ? v : throw new KeyNotFoundException(field);

    public void Set(string field, object? value) => _values[field] = value;
}
