using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace ProLeak.Core.Events;

public sealed class EventRegistry
{
    private readonly ConcurrentDictionary<string, EventSpec> _specs = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _unavailable = new(StringComparer.Ordinal);

    public void Register(EventSpec spec)
    {
        if (!_specs.TryAdd(spec.Name, spec))
        {
            throw new ArgumentException($"event {spec.Name} is already registered");
        }
    }

    public bool TryGet(string name, out EventSpec spec) => _specs.TryGetValue(name, out spec!);

    public IReadOnlyCollection<EventSpec> All => (IReadOnlyCollection<EventSpec>)_specs.Values;

    public void MarkUnavailable(string name, string reason) => _unavailable[name] = reason;

    public string? UnavailableReason(string name) => _unavailable.TryGetValue(name, out var r) ? r : null;
}
