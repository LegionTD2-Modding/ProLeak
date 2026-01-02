using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProLeak.Core.Net;

namespace ProLeak.Core.Drift;

/// <summary>One message ProLeak could not account for: never seen at build, or read short by the game.</summary>
public sealed class UnknownMessage
{
    public UnknownMessage(string name, byte tag, ushort subject, int count, DateTime firstSeen, string detail)
    {
        Name = name;
        Tag = tag;
        Subject = subject;
        Count = count;
        FirstSeen = firstSeen;
        Detail = detail;
    }

    public string Name { get; }
    public byte Tag { get; }
    public ushort Subject { get; }
    public int Count { get; }
    public DateTime FirstSeen { get; }
    public string Detail { get; }
}

/// <summary>
/// What the server sent that ProLeak was not built for: messages whose tag and subject the build
/// does not know, and messages the game's own reader left bytes of (its format changed). A
/// message read short is broken for the session: a recording lists it and is not played back.
/// </summary>
public sealed class UnknownMessages
{
    private readonly object _gate = new();
    private readonly Dictionary<(byte, ushort), (string Name, int Count, DateTime First)> _unknown = new();
    private readonly Dictionary<string, int> _short = new(StringComparer.Ordinal);

    /// <summary>Counts one; true the first time this tag and subject is seen.</summary>
    public bool Seen(string name, byte tag, ushort subject, DateTime at)
    {
        lock (_gate)
        {
            if (_unknown.TryGetValue((tag, subject), out var known))
            {
                _unknown[(tag, subject)] = (known.Name, known.Count + 1, known.First);
                return false;
            }
            _unknown[(tag, subject)] = (name.Length > 0 ? name : $"({tag}, {subject})", 1, at);
            return true;
        }
    }

    /// <summary>The game's reader left <paramref name="leftover"/> bytes of a message; true the first time for that message.</summary>
    public bool ReadShort(string name, long leftover)
    {
        lock (_gate)
        {
            if (_short.ContainsKey(name)) { return false; }
            _short[name] = Convert.ToInt32(Math.Min(leftover, int.MaxValue));
            return true;
        }
    }

    public IReadOnlyList<string> Broken
    {
        get { lock (_gate) { return _short.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList(); } }
    }

    public IReadOnlyList<UnknownMessage> All
    {
        get
        {
            lock (_gate)
            {
                return _unknown.Select(kv => new UnknownMessage(kv.Value.Name, kv.Key.Item1, kv.Key.Item2, kv.Value.Count, kv.Value.First,
                        "ProLeak does not know it"))
                    .Concat(_short.Select(kv => new UnknownMessage(kv.Key, 0, 0, 1, DateTime.MinValue, $"the game left {kv.Value} bytes of it unread")))
                    .ToList();
            }
        }
    }
}

/// <summary>
/// The recorder withholds every handshake-tag message, the session ticket among them. It runs
/// only while the game's ticket message exists and still uses that tag.
/// </summary>
public static class RecorderSecurity
{
    public const string TicketName = "AuthenticateSessionTicketMessage";

    /// <summary>Null when the recorder may run, else why not.</summary>
    public static string? Check(Type? ticket)
    {
        if (ticket == null) { return $"the game's {TicketName} is missing, so the recorder cannot be sure to withhold it"; }
        var (tag, _) = MessageConstants.Read(ticket);
        if (tag == null) { return $"the tag of the game's {TicketName} cannot be read"; }
        return tag.Value == MessageSchema.HandshakeTag ? null
            : $"the game's {TicketName} moved to tag {tag.Value}, which the recorder does not withhold";
    }

    /// <summary>The ticket message in a game build, found by the full name the build recorded.</summary>
    public static Type? TicketIn(Assembly? natives)
    {
        var full = MessageTable.Embedded().Keys.FirstOrDefault(k => k.EndsWith("." + TicketName, StringComparison.Ordinal));
        return natives == null || full == null ? null : natives.GetType(full, throwOnError: false);
    }
}
