using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProLeak.Core.Lobby;

/// <summary>
/// A lobby chat line between ProLeak lobbies: <c>pl1 op to arg...</c>, where <c>to</c> is the
/// Steam ids it is for (comma-separated) or <c>-</c> for everyone.
/// </summary>
public sealed class LobbyLine
{
    private const string Prefix = "pl1";
    private const string Everyone = "-";

    /// <summary>A line is at most this many bytes.</summary>
    public const int MostBytes = 2048;

    /// <summary>Leave the lobby; argument: why (<c>removed</c>, <c>full</c> or <c>protocol</c>).</summary>
    public const string Leave = "leave";

    /// <summary>Install a plugin for a mode; arguments: plugin id, version, mode id.</summary>
    public const string Install = "install";

    /// <summary>A member invited someone (for the leader); argument: their Steam id.</summary>
    public const string Invited = "invited";

    /// <summary>A member declined to install a plugin and left; argument: the plugin id.</summary>
    public const string Declined = "declined";

    /// <summary>The leader moves a member; argument: the slot, <c>0</c> for no team.</summary>
    public const string Move = "move";

    /// <summary>A chat line for everyone; argument: the text, escaped with <see cref="Escape"/>.</summary>
    public const string Chat = "chat";

    private static readonly Dictionary<string, int> ArgCounts = new()
    {
        [Leave] = 1,
        [Install] = 3,
        [Invited] = 1,
        [Declined] = 1,
        [Move] = 1,
        [Chat] = 1,
    };

    /// <summary>A text as one argument: no spaces, and never empty for a non-empty text.</summary>
    public static string Escape(string text) => Uri.EscapeDataString(text);

    /// <summary>An escaped argument's text; null when it is not one.</summary>
    public static string? Unescape(string arg)
    {
        try { return Uri.UnescapeDataString(arg); }
        catch (UriFormatException) { return null; }
    }

    public LobbyLine(string op, IReadOnlyList<ulong> to, IReadOnlyList<string> args)
    {
        Op = op;
        To = to;
        Args = args;
    }

    public string Op { get; }

    /// <summary>The members it is for; empty for everyone.</summary>
    public IReadOnlyList<ulong> To { get; }

    public IReadOnlyList<string> Args { get; }

    /// <summary>The line is for <paramref name="member"/>.</summary>
    public bool For(ulong member) => To.Count == 0 || To.Contains(member);

    public string Format() =>
        string.Join(" ", new[] { Prefix, Op, To.Count == 0 ? Everyone : MemberData.WriteIds(To) }.Concat(Args));

    /// <summary>The line, or null for one of another format, an unknown op, or the wrong arguments.</summary>
    public static LobbyLine? Parse(string text)
    {
        if (Encoding.UTF8.GetByteCount(text) > MostBytes) { return null; }
        var parts = text.Split(' ');
        if (parts.Length < 3 || parts[0] != Prefix || !ArgCounts.TryGetValue(parts[1], out var count)) { return null; }
        if (parts.Length != 3 + count || parts.Skip(3).Any(a => a.Length == 0)) { return null; }
        IReadOnlyList<ulong> to = Array.Empty<ulong>();
        if (parts[2] != Everyone)
        {
            to = MemberData.ReadIds(parts[2]);
            if (to.Count != parts[2].Split(',').Length) { return null; }
        }
        return new LobbyLine(parts[1], to, parts.Skip(3).ToList());
    }
}
