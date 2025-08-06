using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Gating;

namespace ProLeak.Core.Events;

public enum EventOrigin { Generated, Curated, Advanced }

public sealed class EventSpec
{
    private readonly Dictionary<string, FieldSpec> _byName;

    public EventSpec(string name, EventOrigin origin, IReadOnlyList<FieldSpec> fields, bool cancellable,
        Capability editCapability = Capability.Observe, Capability cancelCapability = Capability.Observe,
        bool cosmetic = false, string doc = "")
    {
        Name = name;
        Origin = origin;
        Fields = fields;
        Cancellable = cancellable;
        EditCapability = editCapability;
        CancelCapability = cancelCapability;
        Cosmetic = cosmetic;
        Doc = doc;
        _byName = fields.ToDictionary(f => f.Name, StringComparer.Ordinal);
    }

    public string Name { get; }
    public EventOrigin Origin { get; }
    public IReadOnlyList<FieldSpec> Fields { get; }
    public bool Cancellable { get; }
    public Capability EditCapability { get; }
    public Capability CancelCapability { get; }

    /// <summary>Whole event is cosmetic: every edit and cancel needs CosmeticsModify.</summary>
    public bool Cosmetic { get; }
    public string Doc { get; }

    public FieldSpec? Field(string name) => _byName.TryGetValue(name, out var f) ? f : null;
}
