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
    // An issue reference GitHub links, and closes after "fixes" when a pull request merges.
    private static readonly Regex IssueRef = new(@"([A-Za-z0-9-]+/[A-Za-z0-9._-]+)?#[0-9]+|\bGH-[0-9]+", RegexOptions.CultureInvariant);

    /// <summary><paramref name="text"/> as a Markdown block quote, every line of it.</summary>
    public static string Block(string text) =>
        string.Join("\n", Inert(text.Replace("\r\n", "\n").Trim()).Split('\n').Select(l => l.Length == 0 ? ">" : "> " + l));

    /// <summary><paramref name="text"/> on one line, for the history.</summary>
    public static string Inline(string text) => Regex.Replace(Inert(text), @"\s+", " ").Trim();

    // Characters Markdown and HTML give no meaning to here.
    private static readonly Regex Special = new(@"[^\p{L}\p{N} .,:;'""!?()/%+-]+", RegexOptions.CultureInvariant);

    /// <summary>
    /// <paramref name="text"/> on one line, each run of characters other than letters, digits, spaces
    /// and <c>. , : ; ' " ! ? ( ) / % + -</c> turned into one space: a plugin's name or description.
    /// </summary>
    public static string Plain(string text) => Regex.Replace(Special.Replace(text, " "), @"\s+", " ").Trim();

    public const int MostNameChars = 100;

    /// <summary>
    /// A plugin's name as the bot writes it in titles, comments and history: plain, cut to
    /// <see cref="MostNameChars"/> characters, and the plugin's <paramref name="id"/> when nothing is left.
    /// </summary>
    public static string Name(string? name, string id)
    {
        var plain = Plain(name ?? "");
        if (plain.Length == 0) { return id; }
        return plain.Length <= MostNameChars ? plain : plain.Substring(0, MostNameChars).TrimEnd() + "...";
    }

    private static string Inert(string text)
    {
        var s = text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("`", "'");
        s = s.Replace("](", "] (").Replace("]:", "] :");
        s = IssueRef.Replace(s, m => "`" + m.Value + "`");
        return Mention.Replace(s, m => "`" + m.Value + "`");
    }
}
