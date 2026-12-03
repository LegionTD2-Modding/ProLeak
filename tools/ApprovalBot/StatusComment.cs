using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ProLeak.Core.Text;

namespace ProLeak.ApprovalBot;

/// <summary>
/// The bot's first comment on a request: where it stands, the plugin, and its history in a
/// collapsed list. A hidden block keeps the bot's state; only the bot can edit the comment.
/// </summary>
internal static class StatusComment
{
    public const string Marker = "<!-- proleak-approval:status -->";
    private const string StatePrefix = "<!-- proleak-approval:state ";
    private static readonly Regex StateLine = new(@"^<!-- proleak-approval:state (?<json>.*) -->$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    private static readonly Dictionary<Phase, string> Said = new()
    {
        [Phase.New] = "Reading the request.",
        [Phase.Pending] = "Waiting for a maintainer's review.",
        [Phase.Changes] = "Changes are needed: see the latest comment, then edit the first post.",
        [Phase.Approved] = "Approved and listed. Edit the first post to request an update.",
        [Phase.Unapproved] = "Not approved. The decision is final.",
        [Phase.Withdrawn] = "Withdrawn by the author.",
        [Phase.Duplicate] = "Closed: the plugin's repository already has a request.",
    };

    /// <summary>The comment for <paramref name="s"/>; <paramref name="registryUrl"/> is the registry repository's page.</summary>
    public static string Render(BotState s, string registryUrl)
    {
        var sb = new StringBuilder();
        sb.Append(Marker).Append('\n');
        sb.Append("### Plugin approval\n\n");
        sb.Append("**Status:** ").Append(Said[s.Phase]).Append("\n\n");
        if (s.Id != null)
        {
            sb.Append("| | |\n|---|---|\n");
            sb.Append("| Plugin | ").Append(Quote.Name(s.Name, s.Id)).Append(" (`").Append(s.Id).Append("`) |\n");
            if (s.Repo != null) { sb.Append("| Repository | https://github.com/").Append(s.Repo).Append(" |\n"); }
            if (s.ListedVersion != null) { sb.Append("| Listed version | ").Append(s.ListedVersion).Append(" |\n"); }
            if (s.Phase is Phase.Pending or Phase.Changes && s.PendingVersion != null && s.PendingVersion != s.ListedVersion)
            {
                sb.Append("| Requested version | ").Append(s.PendingVersion).Append(" |\n");
            }
            if (s.OpenPr is { } pr) { sb.Append("| Pull request | ").Append(registryUrl).Append("/pull/").Append(pr).Append(" |\n"); }
            sb.Append('\n');
        }
        if (s.DuplicateOf is { } first) { sb.Append("**Request:** #").Append(first).Append("\n\n"); }
        if (s.History.Count > 0)
        {
            sb.Append("<details><summary>History</summary>\n\n");
            foreach (var h in s.History) { sb.Append(Line(h)).Append('\n'); }
            sb.Append("\n</details>\n\n");
        }
        sb.Append(StatePrefix).Append(Hide(State(s))).Append(" -->\n");
        return sb.ToString();
    }

    /// <summary>A history line as the comment shows it.</summary>
    public static string Line(HistoryLine h)
    {
        var links = new List<string>();
        if (h.CommentUrl != null) { links.Add($"[comment]({h.CommentUrl})"); }
        if (h.ReviewUrl != null) { links.Add($"[review]({h.ReviewUrl})"); }
        if (h.Pr is { } pr && h.PrUrl != null) { links.Add($"[PR #{pr}]({h.PrUrl})"); }
        return $"- {h.Date} {h.Text}" + (links.Count > 0 ? " (" + string.Join(", ", links) + ")" : "");
    }

    /// <summary>The state kept in a status comment, or null for any other comment.</summary>
    public static BotState? Read(string body)
    {
        if (!body.StartsWith(Marker, StringComparison.Ordinal)) { return null; }
        var m = StateLine.Match(body.Replace("\r\n", "\n"));
        if (!m.Success) { return null; }
        try
        {
            return JsonTree.Parse(m.Groups["json"].Value) is IReadOnlyDictionary<string, object?> o ? FromJson(o) : null;
        }
        catch (ArgumentException) { return null; }
    }

    // JSON keeps '<' and '>' only inside strings: as \u escapes they cannot end the HTML comment.
    private static string Hide(string json) => json.Replace("<", "\\u003c").Replace(">", "\\u003e");

    private static string State(BotState s) => Json.Write(new Dictionary<string, object?>
    {
        ["phase"] = s.Phase.ToString(), ["listed"] = s.Listed, ["listed_version"] = s.ListedVersion, ["open_pr"] = s.OpenPr,
        ["pr_count"] = s.PrCount, ["key"] = s.Key, ["id"] = s.Id, ["name"] = s.Name, ["pending_name"] = s.PendingName, ["repo"] = s.Repo,
        ["pending_version"] = s.PendingVersion, ["pending_change"] = s.PendingChange?.ToString(), ["approved_by"] = s.ApprovedBy,
        ["duplicate_of"] = s.DuplicateOf,
        ["history"] = s.History.Select(h => new Dictionary<string, object?>
        {
            ["date"] = h.Date, ["text"] = h.Text, ["comment"] = h.CommentUrl, ["pr"] = h.Pr, ["pr_url"] = h.PrUrl, ["review"] = h.ReviewUrl,
        }).ToList<object?>(),
    });

    private static BotState FromJson(IReadOnlyDictionary<string, object?> o)
    {
        var s = new BotState
        {
            Phase = Enum.TryParse<Phase>(JsonTree.Str(o, "phase"), out var p) ? p : Phase.New,
            Listed = JsonTree.Str(o, "listed") == "true",
            ListedVersion = JsonTree.Str(o, "listed_version"),
            OpenPr = Int(JsonTree.Str(o, "open_pr")),
            PrCount = Int(JsonTree.Str(o, "pr_count")) ?? 0,
            Key = JsonTree.Str(o, "key"),
            Id = JsonTree.Str(o, "id"),
            Name = JsonTree.Str(o, "name"),
            PendingName = JsonTree.Str(o, "pending_name"),
            Repo = JsonTree.Str(o, "repo"),
            PendingVersion = JsonTree.Str(o, "pending_version"),
            PendingChange = Enum.TryParse<Change>(JsonTree.Str(o, "pending_change"), out var c) ? c : null,
            ApprovedBy = JsonTree.Str(o, "approved_by"),
            DuplicateOf = Int(JsonTree.Str(o, "duplicate_of")),
        };
        if (o.TryGetValue("history", out var raw) && raw is IReadOnlyList<object?> list)
        {
            foreach (var item in list.OfType<IReadOnlyDictionary<string, object?>>())
            {
                s.History.Add(new HistoryLine(JsonTree.Str(item, "date") ?? "", JsonTree.Str(item, "text") ?? "", JsonTree.Str(item, "comment"),
                    Int(JsonTree.Str(item, "pr")), JsonTree.Str(item, "pr_url"), JsonTree.Str(item, "review")));
            }
        }
        return s;
    }

    private static int? Int(string? text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
}
