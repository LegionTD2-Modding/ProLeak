using System.Text;

namespace ProLeak.ApprovalBot;

/// <summary>The title and description of a request's pull request, for the maintainer who reviews it.</summary>
internal static class PrText
{
    public static string Title(Checked c, Request r) =>
        c.IsUpdate ? $"Update {Quote.Inline(c.Manifest.Name)} to v{r.Version} ({c.Id})" : $"Approve {Quote.Inline(c.Manifest.Name)} v{r.Version} ({c.Id})";

    /// <summary>The description; <paramref name="listed"/> is the plugin as the registry lists it, if it does.</summary>
    public static string Body(Checked c, Request r, int issue, string? previousCommit)
    {
        var sb = new StringBuilder();
        sb.Append("<!-- proleak-approval:issue=").Append(issue).Append(" -->\n");
        sb.Append("Request: #").Append(issue).Append("\n\n");
        sb.Append("| | |\n|---|---|\n");
        sb.Append("| Plugin | ").Append(Quote.Inline(c.Manifest.Name)).Append(" (`").Append(c.Id).Append("`) |\n");
        sb.Append("| Author | ").Append(Quote.Inline(c.Manifest.Author)).Append(" |\n");
        sb.Append("| Description | ").Append(Quote.Inline(r.Description).Replace("|", "\\|")).Append(" |\n");
        sb.Append("| Version | v").Append(r.Version).Append(" at `").Append(r.Commit).Append("` |\n");
        sb.Append("| ProLeak | `").Append(c.Manifest.CoreRange).Append("` |\n");
        sb.Append(previousCommit != null
            ? $"| Changes | https://github.com/{c.Repo}/compare/{previousCommit}...{r.Commit} |\n"
            : $"| Source | https://github.com/{c.Repo}/tree/{r.Commit} |\n");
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
