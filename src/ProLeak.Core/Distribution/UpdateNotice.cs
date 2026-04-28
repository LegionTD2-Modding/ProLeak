using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ProLeak.Core.Text;

namespace ProLeak.Core.Distribution;

/// <summary>The menu card that says an update was applied: its title and what the update changes.</summary>
public sealed class UpdateNotice
{
    private const int MostNoteChars = 300;
    private const string Restart = "Restart the game to use it.";
    private static readonly Regex Link = new(@"\[([^\]]*)\]\([^)]*\)", RegexOptions.CultureInvariant);
    private static readonly Regex Spaces = new(@"\s+", RegexOptions.CultureInvariant);

    private UpdateNotice(string header, string text)
    {
        Header = header;
        Text = text;
    }

    public string Header { get; }
    public string Text { get; }

    /// <summary>The UI's toast message: a card in the menus, in the update tone, that stays until the player closes it.</summary>
    public string ToastJson() => Json.Write(new Dictionary<string, object?>
    {
        ["op"] = "toast", ["header"] = Header, ["text"] = Text, ["seconds"] = 15, ["until_closed"] = true, ["tone"] = "update",
    });

    /// <summary>A plugin updated to <paramref name="version"/>: its notes, as approved.</summary>
    public static UpdateNotice ForPlugin(string name, RegistryVersion version) =>
        new($"{name} updated to {version.Version}", version.Notes);

    /// <summary>ProLeak updated to <paramref name="release"/>: the first paragraph of its notes, as plain text, and a restart.</summary>
    public static UpdateNotice ForCore(Release release)
    {
        var notes = Plain(FirstParagraph(release.Body));
        return new UpdateNotice($"ProLeak updated to {release.Version}", notes.Length == 0 ? Restart : notes + " " + Restart);
    }

    // The first paragraph that is more than a heading.
    private static string FirstParagraph(string body) =>
        Regex.Split(body.Replace("\r\n", "\n"), @"\n\s*\n")
            .Select(p => p.Trim())
            .FirstOrDefault(p => p.Length > 0 && !p.StartsWith("#", StringComparison.Ordinal)) ?? "";

    private static string Plain(string markdown)
    {
        var text = Link.Replace(markdown, "$1");
        text = new string(text.Where(c => c != '*' && c != '_' && c != '`' && c != '#').ToArray());
        text = Spaces.Replace(text, " ").Trim();
        if (text.Length <= MostNoteChars) { return text; }
        var cut = text.LastIndexOf(' ', MostNoteChars);
        return text.Substring(0, cut > 0 ? cut : MostNoteChars) + "...";
    }
}
