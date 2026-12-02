using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ProLeak.Core.Text;

namespace ProLeak.ApprovalBot;

/// <summary>
/// The parts of a GitHub event the bot reads: which request it concerns, who acted and how. A pull
/// request belongs to a request through its branch, <c>approval/&lt;issue&gt;-&lt;n&gt;</c>, in the
/// registry repository itself.
/// </summary>
internal sealed record Incoming(string Event, string Action, int Issue, int? Pr, string Sender, string Author, string Body, bool Merged,
    string? MergedBy, bool Draft, string? ReviewKind, long ReviewId, string? ReviewUrl, string? ReviewCommit, string Title = "")
{
    /// <summary>A request's branch: <c>approval/&lt;issue&gt;-&lt;n&gt;</c>.</summary>
    public static readonly Regex Branch = new(@"^approval/(?<issue>[1-9][0-9]*)-[1-9][0-9]*$", RegexOptions.CultureInvariant);

    /// <summary>The event, or null when it concerns no request.</summary>
    public static Incoming? Read(string eventName, string payload, string registryRepo)
    {
        if (JsonTree.Parse(payload) is not IReadOnlyDictionary<string, object?> p) { return null; }
        var action = JsonTree.Str(p, "action") ?? "";
        var sender = Login(Obj(p, "sender"));
        if (eventName == "issues")
        {
            var issue = Obj(p, "issue");
            if (issue == null || issue.ContainsKey("pull_request")) { return null; }
            return new Incoming(eventName, action, Int(JsonTree.Str(issue, "number")), null, sender, Login(Obj(issue, "user")),
                JsonTree.Str(issue, "body") ?? "", false, null, false, null, 0, null, null, JsonTree.Str(issue, "title") ?? "");
        }
        if (eventName is not ("pull_request" or "pull_request_review")) { return null; }
        var pr = Obj(p, "pull_request");
        var head = pr == null ? null : Obj(pr, "head");
        var m = Branch.Match(head == null ? "" : JsonTree.Str(head, "ref") ?? "");
        var headRepo = head == null ? null : Obj(head, "repo");
        if (pr == null || !m.Success || headRepo == null || JsonTree.Str(headRepo, "full_name") != registryRepo) { return null; }
        var review = Obj(p, "review");
        return new Incoming(eventName, action, Int(m.Groups["issue"].Value), Int(JsonTree.Str(pr, "number")), sender, "",
            review == null ? "" : JsonTree.Str(review, "body") ?? "", JsonTree.Str(pr, "merged") == "true", Login(Obj(pr, "merged_by")),
            JsonTree.Str(pr, "draft") == "true", review == null ? null : (JsonTree.Str(review, "state") ?? "").ToLowerInvariant(),
            review == null ? 0 : long.Parse(JsonTree.Str(review, "id") ?? "0", CultureInfo.InvariantCulture),
            review == null ? null : JsonTree.Str(review, "html_url"), review == null ? null : JsonTree.Str(review, "commit_id"));
    }

    private static IReadOnlyDictionary<string, object?>? Obj(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) ? v as IReadOnlyDictionary<string, object?> : null;

    private static string Login(IReadOnlyDictionary<string, object?>? user) => user == null ? "" : JsonTree.Str(user, "login") ?? "";

    private static int Int(string? text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
}
