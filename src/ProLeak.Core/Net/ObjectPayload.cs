using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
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
        var info = Field(field);
        value = InFieldType(info.FieldType, field, value);
        info.SetValue(_target, value);
        (_edits ??= new Dictionary<string, object?>(StringComparer.Ordinal))[field] = value;
    }

    public void ApplyEditsTo(object other)
    {
        if (_edits == null) { return; }
        foreach (var kv in _edits) { _fields[kv.Key].SetValue(other, kv.Value); }
    }

    // A value in the message field's own type: a curated event hands int ids where a message keeps
    // shorts, and an enum by name.
    private static object? InFieldType(Type type, string field, object? value)
    {
        if (value == null || type.IsInstanceOfType(value)) { return value; }
        if (type.IsArray && value is Array items)
        {
            var element = type.GetElementType()!;
            var array = Array.CreateInstance(element, items.Length);
            for (var i = 0; i < items.Length; i++) { array.SetValue(InFieldType(element, field, items.GetValue(i)), i); }
            return array;
        }
        if (value is IDictionary<string, object?> fields && !type.IsPrimitive && type != typeof(string))
        {
            return FromFields(type, field, fields);
        }
        if (type.IsEnum)
        {
            if (value is string name && Enum.GetNames(type).Contains(name)) { return Enum.Parse(type, name); }
            throw new FieldTypeException(field, "one of " + string.Join(", ", Enum.GetNames(type)), value);
        }
        try { return Convert.ChangeType(value, type, System.Globalization.CultureInfo.InvariantCulture); }
        catch (Exception e) when (e is OverflowException or InvalidCastException or FormatException)
        {
            throw new FieldTypeException(field, type.Name, value);
        }
    }

    // A struct or class built through the constructor whose parameters are exactly the given fields.
    private static object FromFields(Type type, string field, IDictionary<string, object?> values)
    {
        foreach (var ctor in type.GetConstructors())
        {
            var parameters = ctor.GetParameters();
            if (parameters.Length != values.Count || !parameters.All(p => p.Name != null && values.ContainsKey(p.Name))) { continue; }
            return ctor.Invoke(parameters.Select(p => InFieldType(p.ParameterType, field, values[p.Name!])).ToArray());
        }
        throw new FieldTypeException(field, type.Name, values);
    }

    private FieldInfo Field(string name) =>
        _fields.TryGetValue(name, out var f) ? f : throw new KeyNotFoundException($"{_target.GetType().Name} has no field {name}");
}
