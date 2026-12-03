using System.Text;
using ProLeak.Core.Distribution;

namespace ProLeak.ApprovalBot;

/// <summary>
/// The title and description of a request's pull request, for the maintainer who reviews it, and the
/// title of the request's issue.
/// </summary>
internal static class PrText
{
    /// <summary>
    /// The issue's title, after the plugin and its approved <paramref name="version"/> once it has one:
    /// <c>Plugin: Unit view (kidev.unit-pov)</c>, then <c>Plugin: Unit view v0.3.0 (kidev.unit-pov)</c>.
    /// </summary>
    public static string IssueTitle(string? name, string id, string? version = null) =>
        version == null ? $"Plugin: {Quote.Name(name, id)} ({id})" : $"Plugin: {Quote.Name(name, id)} v{version} ({id})";

    /// <summary>The issue's title until the request passes, after the repository it names.</summary>
    public static string TemporaryIssueTitle(string repo) => $"Plugin: {repo} (temporary title)";

    public static string Title(Checked c, Request r) => c.Kind switch
    {
        Change.Update => $"Update {Quote.Name(c.Manifest.Name, c.Id)} to v{r.Version} ({c.Id})",
        Change.Description => $"Change the description of {Quote.Name(c.Manifest.Name, c.Id)} ({c.Id})",
        _ => $"Approve {Quote.Name(c.Manifest.Name, c.Id)} v{r.Version} ({c.Id})",
    };

    /// <summary>The description; <paramref name="listed"/> is the plugin as the registry lists it, if it does.</summary>
    public static string Body(Checked c, Request r, int issue, RegistryEntry? listed)
    {
        var sb = new StringBuilder();
        sb.Append("<!-- proleak-approval:issue=").Append(issue).Append(" -->\n");
        sb.Append("Request: #").Append(issue).Append("\n\n");
        if (c.Kind == Change.Description)
        {
            sb.Append("This pull request changes only the description the registry lists; the code stays at the approved version.\n\n");
        }
        sb.Append("| | |\n|---|---|\n");
        sb.Append("| Plugin | ").Append(Quote.Name(c.Manifest.Name, c.Id)).Append(" (`").Append(c.Id).Append("`) |\n");
        sb.Append("| Author | ").Append(Quote.Plain(c.Manifest.Author)).Append(" |\n");
        if (c.Kind == Change.Description && listed is { } before)
        {
            sb.Append("| Listed description | ").Append(Quote.Plain(before.Description)).Append(" |\n");
        }
        sb.Append("| Description | ").Append(Quote.Plain(r.Description)).Append(" |\n");
        sb.Append("| Version | v").Append(r.Version).Append(" at `").Append(r.Commit).Append("` |\n");
        sb.Append("| ProLeak | `").Append(c.Manifest.CoreRange).Append("` |\n");
        sb.Append(c.Kind == Change.Update && listed is { } previous
            ? $"| Changes | https://github.com/{c.Repo}/compare/{previous.Latest.Commit}...{r.Commit} |\n"
            : $"| Source | https://github.com/{c.Repo}/tree/{r.Commit} |\n");
        if (c.Kind == Change.Description)
        {
            sb.Append("\n**Review**\n\n");
            sb.Append("- [ ] The description says what the plugin does\n\n");
            sb.Append("Approve in a review to merge it once the checks pass. Request changes in a review to send it back to the author.\n");
            return sb.ToString();
        }
        sb.Append("\n**What this version changes**\n\n").Append(Quote.Block(c.Notes)).Append("\n\n");
        sb.Append("**Review**\n\n");
        sb.Append("- [ ] The code does what the description says, and nothing else\n");
        sb.Append("- [ ] Nothing is sent to the game's official servers; no session ticket, account data or recording leaves the player's machine\n");
        sb.Append("- [ ] No obfuscated, minified or downloaded code\n\n");
        sb.Append("Approve in a review to merge it once the checks pass. Request changes in a review to send it back to the author. ");
        sb.Append("Closing this pull request rejects the plugin, and the decision is final.\n");
        return sb.ToString();
    }
}
