using System.Text;

namespace ProLeak.Core.Lobby;

/// <summary>A line of the lobby chat: who said it and what.</summary>
public sealed class LobbyChat
{
    /// <summary>A line keeps at most this many characters.</summary>
    public const int MostChars = 200;

    /// <summary>The lobby keeps its last this many lines.</summary>
    public const int MostLines = 50;

    public LobbyChat(long seq, ulong steam, string name, string text)
    {
        Seq = seq;
        Steam = steam;
        Name = name;
        Text = text;
    }

    /// <summary>The line's place among every line this player heard in the lobby.</summary>
    public long Seq { get; }

    public ulong Steam { get; }
    public string Name { get; }
    public string Text { get; }

    /// <summary>
    /// The text as the lobby shows it: tabs and line breaks become spaces, other control
    /// characters go, the ends are trimmed and the rest is cut to <see cref="MostChars"/>.
    /// </summary>
    public static string Clean(string text)
    {
        var b = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is '\t' or '\n' or '\r') { b.Append(' '); }
            else if (!char.IsControl(c)) { b.Append(c); }
        }
        var clean = b.ToString().Trim();
        if (clean.Length <= MostChars) { return clean; }
        var cut = char.IsHighSurrogate(clean[MostChars - 1]) ? MostChars - 1 : MostChars;
        return clean.Substring(0, cut);
    }
}
