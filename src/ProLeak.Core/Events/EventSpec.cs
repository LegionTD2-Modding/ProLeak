using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Gating;

namespace ProLeak.Core.Events;

public enum EventOrigin { Generated, Curated, Advanced, Server }

public sealed class EventSpec
{
    private readonly Dictionary<string, FieldSpec> _byName;

    public EventSpec(string name, EventOrigin origin, IReadOnlyList<FieldSpec> fields, bool cancellable,
        Capability editCapability = Capability.Observe, Capability cancelCapability = Capability.Observe,
        bool cosmetic = false, string doc = "", bool postOnly = false)
    {
        Name = name;
        Origin = origin;
        Fields = fields;
        Cancellable = cancellable;
        EditCapability = editCapability;
        CancelCapability = cancelCapability;
        Cosmetic = cosmetic;
        Doc = doc;
        PostOnly = postOnly;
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

    /// <summary>Raised after the game acts only (from a hook or the frame diff): no pre phase.</summary>
    public bool PostOnly { get; }

    public FieldSpec? Field(string name) => _byName.TryGetValue(name, out var f) ? f : null;
}
