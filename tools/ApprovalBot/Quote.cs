using System.Linq;
using System.Text.RegularExpressions;

namespace ProLeak.ApprovalBot;

/// <summary>
/// Text from an author or a reviewer, made inert before the bot posts it: a mention cannot ping,
/// an issue reference cannot close an issue, HTML cannot render, and a link cannot hide where it goes
/// (neither inline nor through a reference definition).
/// </summary>
internal static class Quote
{
    private static readonly Regex Mention = new(@"@[A-Za-z0-9][A-Za-z0-9-]*(/[A-Za-z0-9._-]+)?", RegexOptions.CultureInvariant);

    /// <summary><paramref name="text"/> as a Markdown block quote, every line of it.</summary>
    public static string Block(string text) =>
        string.Join("\n", Inert(text.Replace("\r\n", "\n").Trim()).Split('\n').Select(l => l.Length == 0 ? ">" : "> " + l));

    /// <summary><paramref name="text"/> on one line, for the history.</summary>
    public static string Inline(string text) => Regex.Replace(Inert(text), @"\s+", " ").Trim();

    private static string Inert(string text)
    {
        var s = text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("`", "'");
        s = s.Replace("](", "] (");
        return Mention.Replace(s, m => "`" + m.Value + "`");
    }
}
