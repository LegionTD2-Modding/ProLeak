using System;
using System.Collections.Generic;

namespace ProLeak.Core.Events;

/// <summary>
/// Presents a curated event's field names over another payload, plus constant fields. A mapped
/// field writes its message field, a computed field its inverse writer. A request (one with a
/// check) writes directly until its first edit, which builds its checker and swaps the writer, so
/// an unedited request never builds one.
/// </summary>
public sealed class MappedPayload : IEventPayload
{
    private static readonly IReadOnlyDictionary<string, object?> NoConstants = new Dictionary<string, object?>();

    private readonly IEventPayload _inner;
    private readonly IReadOnlyDictionary<string, string> _map;
    private readonly IReadOnlyDictionary<string, object?> _constants;
    private readonly IReadOnlyDictionary<string, Func<IEventPayload, object?>>? _derived;
    private readonly IReadOnlyDictionary<string, Action<IEventPayload, object?>>? _inverse;
    private Action<string, Action<IEventPayload>> _write;

    public MappedPayload(IEventPayload inner, IReadOnlyDictionary<string, string> map,
        IReadOnlyDictionary<string, object?>? constants = null,
        IReadOnlyDictionary<string, Func<IEventPayload, object?>>? derived = null,
        IReadOnlyDictionary<string, Action<IEventPayload, object?>>? inverse = null,
        string ev = "", RequestCheckFactory? check = null)
    {
        _inner = inner;
        _map = map;
        _constants = constants ?? NoConstants;
        _derived = derived;
        _inverse = inverse;
        _write = check == null ? WriteDirect : FirstEdit(ev, check);
    }

    public object? Get(string field)
    {
        if (_constants.TryGetValue(field, out var c)) { return c; }
        if (_derived != null && _derived.TryGetValue(field, out var d)) { return d(_inner); }
        return _map.TryGetValue(field, out var source) ? _inner.Get(source) : throw new KeyNotFoundException(field);
    }

    public void Set(string field, object? value) => _write(field, Writer(field, value));

    private Action<IEventPayload> Writer(string field, object? value)
    {
        if (_map.TryGetValue(field, out var source)) { return m => m.Set(source, value); }
        if (_inverse != null && _inverse.TryGetValue(field, out var inverse)) { return m => inverse(m, value); }
        throw new ReadOnlyFieldException("event", field, "fixed for this message kind");
    }

    private void WriteDirect(string field, Action<IEventPayload> write) => write(_inner);

    private Action<string, Action<IEventPayload>> FirstEdit(string ev, RequestCheckFactory check) => (field, write) =>
    {
        var checker = check(ev, _inner);
        _write = (f, w) => checker.Write(_inner, f, w);
        _write(field, write);
    };
}
