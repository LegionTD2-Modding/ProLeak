using System;
using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Curated;

/// <summary>
/// Raises a curated event from a game message. <see cref="Map"/> names the message field behind an
/// event field (editable when the event allows it), <see cref="Constants"/> fixes a value, and
/// <see cref="Derived"/> computes a value from the message, which <see cref="Inverse"/> can write
/// back. <see cref="When"/>, if set, picks the messages that raise the event. <see cref="Check"/>
/// marks a request this client sends: its edits are checked (see <see cref="MappedPayload"/>).
/// </summary>
public sealed class CuratedMapping
{
    private static readonly IReadOnlyDictionary<string, Func<IEventPayload, object?>> NoDerived =
        new Dictionary<string, Func<IEventPayload, object?>>();
    private static readonly IReadOnlyDictionary<string, Action<IEventPayload, object?>> NoInverse =
        new Dictionary<string, Action<IEventPayload, object?>>();

    public CuratedMapping(string ev, string messageName, IReadOnlyDictionary<string, string> map,
        IReadOnlyDictionary<string, object?> constants, IReadOnlyDictionary<string, Func<IEventPayload, object?>>? derived = null,
        Func<IEventPayload, bool>? when = null,
        IReadOnlyDictionary<string, Action<IEventPayload, object?>>? inverse = null, RequestCheckFactory? check = null)
    {
        Event = ev;
        MessageName = messageName;
        Map = map;
        Constants = constants;
        Derived = derived ?? NoDerived;
        When = when;
        Inverse = inverse ?? NoInverse;
        Check = check;
    }

    public string Event { get; }
    public string MessageName { get; }
    public IReadOnlyDictionary<string, string> Map { get; }
    public IReadOnlyDictionary<string, object?> Constants { get; }
    public IReadOnlyDictionary<string, Func<IEventPayload, object?>> Derived { get; }
    public Func<IEventPayload, bool>? When { get; }
    public IReadOnlyDictionary<string, Action<IEventPayload, object?>> Inverse { get; }
    public RequestCheckFactory? Check { get; }

    /// <summary>True when <paramref name="message"/> raises this event.</summary>
    public bool Applies(IEventPayload message) => When == null || When(message);

    public MappedPayload Wrap(IEventPayload message) => new(message, Map, Constants, Derived, Inverse, Event, Check);
}
