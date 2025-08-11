using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using ProLeak.Core.Events;

namespace ProLeak.Core.Net;

public sealed class ObjectPayload : IEventPayload
{
    private static readonly ConcurrentDictionary<Type, Dictionary<string, FieldInfo>> Cache = new();

    private readonly object _target;
    private readonly EventSpec _spec;
    private readonly Dictionary<string, FieldInfo> _fields;
    private Dictionary<string, object?>? _edits;

    public ObjectPayload(object target, EventSpec spec)
    {
        _target = target;
        _spec = spec;
        _fields = Cache.GetOrAdd(target.GetType(), t =>
        {
            var d = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) { d[f.Name] = f; }
            return d;
        });
    }

    public object Target => _target;

    public IReadOnlyDictionary<string, object?>? Edits => _edits;

    public object? Get(string field)
    {
        var value = Field(field).GetValue(_target);
        return _spec.Field(field)?.Type switch
        {
            FieldType.Object or FieldType.List => PlainValue.Of(value),
            FieldType.Enum => value?.ToString(),
            _ => value,
        };
    }

    public void Set(string field, object? value)
    {
        Field(field).SetValue(_target, value);
        (_edits ??= new Dictionary<string, object?>(StringComparer.Ordinal))[field] = value;
    }

    public void ApplyEditsTo(object other)
    {
        if (_edits == null) { return; }
        foreach (var kv in _edits) { _fields[kv.Key].SetValue(other, kv.Value); }
    }

    private FieldInfo Field(string name) =>
        _fields.TryGetValue(name, out var f) ? f : throw new KeyNotFoundException($"{_target.GetType().Name} has no field {name}");
}
