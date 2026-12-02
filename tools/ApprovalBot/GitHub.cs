using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;
using ProLeak.Core.Manifest;
using ProLeak.Core.Text;

namespace ProLeak.ApprovalBot;

/// <summary>A review submitted on a pull request: who left it, its kind, the commit it covers, its text and link.</summary>
internal sealed record PrReview(long Id, string By, string Kind, string Commit, string Body, string Url);

/// <summary>What an approval did: merged now, merges once the checks pass, or nothing (the head moved since the review).</summary>
internal enum MergeResult
{
    Merged,
    Queued,
    Stale,
}

/// <summary>A GitHub call that failed: the run stops, and the next event starts again from the stored state.</summary>
internal sealed class GitHubException : Exception
{
    public GitHubException(string message) : base(message) { }
}

/// <summary>
/// The GitHub calls the bot makes. The token goes only to the API; plugin files and archives are
/// read from public repositories without it, each within a size limit.
/// </summary>
internal sealed class GitHub : IGitHubReader
{
    private const string Api = "https://api.github.com";
    private const string Raw = "https://raw.githubusercontent.com";
    private const string Codeload = "https://codeload.github.com";

    // The labels' colours on GitHub.
    private static readonly Dictionary<string, string> Colours = new()
    {
        [BotLabels.Pending] = "fbca04", [BotLabels.Approved] = "2ea043", [BotLabels.UpdatePending] = "fbca04", [BotLabels.Changes] = "d93f0b",
        [BotLabels.Unapproved] = "b60205", [BotLabels.Withdrawn] = "8b949e", [BotLabels.NewPlugin] = "1f6feb", [BotLabels.PluginUpdate] = "5319e7",
        [BotLabels.Duplicate] = "cfd3d7", [BotLabels.DescriptionChange] = "0e8a16",
    };

    private readonly HttpClient _http;
    private readonly string _token;
    private readonly string _registry;

    public GitHub(HttpClient http, string token, string registryRepo)
    {
        _http = http;
        _token = token;
        _registry = registryRepo;
    }

    private string Org => _registry.Split('/')[0];

    private string Repo(string path) => $"{Api}/repos/{_registry}{path}";

    // An API call: the status and the parsed answer (null when empty or not JSON).
    private async Task<(HttpStatusCode Status, object? Json)> Call(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("proleak-approval-bot", "1"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (body != null) { request.Content = new StringContent(Json.Write(body), Encoding.UTF8, "application/json"); }
        using var response = await _http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        object? json = null;
        if (text.Length > 0)
        {
            try { json = JsonTree.Parse(text); }
            catch (ArgumentException) { json = null; }
        }
        return (response.StatusCode, json);
    }

    // A call that must succeed.
    private async Task<object?> Must(HttpMethod method, string url, object? body = null)
    {
        var (status, json) = await Call(method, url, body);
        if (Convert.ToInt32(status) / 100 != 2)
        {
            var message = json is IReadOnlyDictionary<string, object?> o ? JsonTree.Str(o, "message") : null;
            throw new GitHubException($"{method} {url}: {Convert.ToInt32(status)} {message}");
        }
        return json;
    }

    private static IReadOnlyDictionary<string, object?> Obj(object? json) =>
        json as IReadOnlyDictionary<string, object?> ?? throw new GitHubException("GitHub answered something other than an object");

    private static IReadOnlyList<object?> List(object? json) =>
        json as IReadOnlyList<object?> ?? throw new GitHubException("GitHub answered something other than a list");

    private static IReadOnlyDictionary<string, object?>? Sub(IReadOnlyDictionary<string, object?> o, string key) =>
        o.TryGetValue(key, out var v) ? v as IReadOnlyDictionary<string, object?> : null;

    // A public file, read without the token, or null when missing or larger than maxBytes.
    private async Task<byte[]?> Download(string url, long maxBytes)
    {
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode) { return null; }
        using var stream = await response.Content.ReadAsStreamAsync();
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, 0, chunk.Length)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > maxBytes) { return null; }
        }
        return buffer.ToArray();
    }

    public async Task<string?> CanonicalRepo(string repo)
    {
        var (status, json) = await Call(HttpMethod.Get, $"{Api}/repos/{repo}");
        if (status != HttpStatusCode.OK || json is not IReadOnlyDictionary<string, object?> o || JsonTree.Str(o, "private") != "false") { return null; }
        return JsonTree.Str(o, "full_name");
    }

    public async Task<bool> CommitExists(string repo, string sha)
    {
        var (status, json) = await Call(HttpMethod.Get, $"{Api}/repos/{repo}/commits/{sha}");
        return status == HttpStatusCode.OK && json is IReadOnlyDictionary<string, object?> o && JsonTree.Str(o, "sha") == sha;
    }

    public async Task<string?> TagCommit(string repo, string tag)
    {
        var (status, json) = await Call(HttpMethod.Get, $"{Api}/repos/{repo}/git/ref/tags/{tag}");
        if (status != HttpStatusCode.OK || json is not IReadOnlyDictionary<string, object?> o) { return null; }
        // An annotated tag points at a tag object; follow it to the commit.
        for (var depth = 0; depth < 5 && Sub(o, "object") is { } target; depth++)
        {
            var sha = JsonTree.Str(target, "sha");
            if (JsonTree.Str(target, "type") == "commit") { return sha; }
            if (JsonTree.Str(target, "type") != "tag") { return null; }
            var (s, j) = await Call(HttpMethod.Get, $"{Api}/repos/{repo}/git/tags/{sha}");
            if (s != HttpStatusCode.OK || j is not IReadOnlyDictionary<string, object?> next) { return null; }
            o = next;
        }
        return null;
    }

    public Task<byte[]?> FileAt(string repo, string sha, string path) =>
        Download($"{Raw}/{repo}/{sha}/{path}", Math.Max(PluginManifest.MostIconBytes, ManifestParser.MaxBytes));

    public Task<byte[]?> ArchiveAt(string repo, string sha) => Download($"{Codeload}/{repo}/zip/{sha}", Archive.MaxBytes);

    /// <summary>
    /// The request's status comment: the first comment <paramref name="bot"/> made on the issue, when
    /// it is one. Comments after the bot's first are never read.
    /// </summary>
    public async Task<(long Id, string Body)?> StatusComment(int issue, string bot)
    {
        for (var page = 1; ; page++)
        {
            var list = List(await Must(HttpMethod.Get, Repo($"/issues/{issue}/comments?per_page=100&page={page}")));
            if (list.Count == 0) { return null; }
            foreach (var c in list.OfType<IReadOnlyDictionary<string, object?>>())
            {
                if ((Sub(c, "user") is { } u ? JsonTree.Str(u, "login") : null) != bot) { continue; }
                var body = JsonTree.Str(c, "body") ?? "";
                if (!body.StartsWith(ApprovalBot.StatusComment.Marker, StringComparison.Ordinal)) { return null; }
                return (long.Parse(JsonTree.Str(c, "id") ?? "0", System.Globalization.CultureInfo.InvariantCulture), body);
            }
        }
    }

    /// <summary>An issue's author, first post, title, and who closed it (null when nobody did).</summary>
    public async Task<(string Author, string Body, string Title, string? ClosedBy)> Issue(int issue)
    {
        var o = Obj(await Must(HttpMethod.Get, Repo($"/issues/{issue}")));
        return (Sub(o, "user") is { } u ? JsonTree.Str(u, "login") ?? "" : "", JsonTree.Str(o, "body") ?? "", JsonTree.Str(o, "title") ?? "",
            Sub(o, "closed_by") is { } c ? JsonTree.Str(c, "login") : null);
    }

    public Task SetIssueTitle(int issue, string title) =>
        Must(HttpMethod.Patch, Repo($"/issues/{issue}"), new Dictionary<string, object?> { ["title"] = title });

    /// <summary>The open pull requests of requests: each one's number, its request's issue and its branch.</summary>
    public async Task<IReadOnlyList<(int Pr, int Issue, string Branch)>> OpenApprovalPrs()
    {
        var all = new List<(int, int, string)>();
        for (var page = 1; ; page++)
        {
            var list = List(await Must(HttpMethod.Get, Repo($"/pulls?state=open&per_page=100&page={page}")));
            if (list.Count == 0) { return all; }
            foreach (var p in list.OfType<IReadOnlyDictionary<string, object?>>())
            {
                var head = Sub(p, "head");
                var branch = head == null ? "" : JsonTree.Str(head, "ref") ?? "";
                var m = Incoming.Branch.Match(branch);
                if (!m.Success || head == null || Sub(head, "repo") is not { } repo || JsonTree.Str(repo, "full_name") != _registry) { continue; }
                all.Add((int.Parse(JsonTree.Str(p, "number") ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(m.Groups["issue"].Value, System.Globalization.CultureInfo.InvariantCulture), branch));
            }
        }
    }

    /// <summary>Every issue of the registry repository, open or closed, without its pull requests.</summary>
    public async Task<IReadOnlyList<IssueSummary>> Issues()
    {
        var all = new List<IssueSummary>();
        for (var page = 1; ; page++)
        {
            var list = List(await Must(HttpMethod.Get, Repo($"/issues?state=all&per_page=100&page={page}")));
            if (list.Count == 0) { return all; }
            foreach (var i in list.OfType<IReadOnlyDictionary<string, object?>>().Where(i => !i.ContainsKey("pull_request")))
            {
                var labels = i.TryGetValue("labels", out var raw) && raw is IReadOnlyList<object?> l
                    ? l.OfType<IReadOnlyDictionary<string, object?>>().Select(x => JsonTree.Str(x, "name") ?? "").ToList()
                    : new List<string>();
                all.Add(new IssueSummary(int.Parse(JsonTree.Str(i, "number") ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Sub(i, "user") is { } u ? JsonTree.Str(u, "login") ?? "" : "", JsonTree.Str(i, "body") ?? "", labels,
                    JsonTree.Str(i, "state") == "open", JsonTree.Str(i, "title") ?? ""));
            }
        }
    }

    public async Task<(long Id, string Url)> PostComment(int issue, string body)
    {
        var o = Obj(await Must(HttpMethod.Post, Repo($"/issues/{issue}/comments"), new Dictionary<string, object?> { ["body"] = body }));
        return (long.Parse(JsonTree.Str(o, "id") ?? "0", System.Globalization.CultureInfo.InvariantCulture), JsonTree.Str(o, "html_url") ?? "");
    }

    public Task EditComment(long id, string body) =>
        Must(HttpMethod.Patch, Repo($"/issues/comments/{id}"), new Dictionary<string, object?> { ["body"] = body });

    /// <summary>The issue's or pull request's labels from <paramref name="botSet"/> become <paramref name="labels"/>; others stay.</summary>
    public async Task SetBotLabels(int number, IReadOnlyList<string> labels, IReadOnlyList<string> botSet)
    {
        var current = List(await Must(HttpMethod.Get, Repo($"/issues/{number}/labels?per_page=100")))
            .OfType<IReadOnlyDictionary<string, object?>>().Select(l => JsonTree.Str(l, "name") ?? "").ToList();
        var kept = current.Where(l => !botSet.Contains(l, StringComparer.OrdinalIgnoreCase)).Concat(labels).Distinct().ToList<object?>();
        await Must(HttpMethod.Put, Repo($"/issues/{number}/labels"), new Dictionary<string, object?> { ["labels"] = kept });
    }

    /// <summary>Creates each bot label the repository lacks.</summary>
    public async Task EnsureLabels()
    {
        var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var page = 1; ; page++)
        {
            var list = List(await Must(HttpMethod.Get, Repo($"/labels?per_page=100&page={page}")));
            if (list.Count == 0) { break; }
            foreach (var l in list.OfType<IReadOnlyDictionary<string, object?>>()) { have.Add(JsonTree.Str(l, "name") ?? ""); }
        }
        foreach (var name in BotLabels.Issue.Concat(BotLabels.Pr).Where(n => !have.Contains(n)))
        {
            await Must(HttpMethod.Post, Repo("/labels"), new Dictionary<string, object?> { ["name"] = name, ["color"] = Colours[name] });
        }
    }

    public Task Lock(int issue) => Must(HttpMethod.Put, Repo($"/issues/{issue}/lock"), new Dictionary<string, object?> { ["lock_reason"] = "resolved" });

    public Task Unlock(int issue) => Must(HttpMethod.Delete, Repo($"/issues/{issue}/lock"));

    public Task CloseIssue(int issue) => Must(HttpMethod.Patch, Repo($"/issues/{issue}"), new Dictionary<string, object?> { ["state"] = "closed" });

    public Task ClosePr(int pr) => Must(HttpMethod.Patch, Repo($"/pulls/{pr}"), new Dictionary<string, object?> { ["state"] = "closed" });

    public async Task<(int Number, string Url)> CreatePr(string title, string head, string body)
    {
        var o = Obj(await Must(HttpMethod.Post, Repo("/pulls"), new Dictionary<string, object?>
        {
            ["title"] = title, ["head"] = head, ["base"] = "main", ["body"] = body, ["maintainer_can_modify"] = false,
        }));
        return (int.Parse(JsonTree.Str(o, "number") ?? "0", System.Globalization.CultureInfo.InvariantCulture), JsonTree.Str(o, "html_url") ?? "");
    }

    public Task EditPr(int pr, string title, string body) =>
        Must(HttpMethod.Patch, Repo($"/pulls/{pr}"), new Dictionary<string, object?> { ["title"] = title, ["body"] = body });

    /// <summary>A pull request's node id (for GraphQL), whether it is a draft, and whether auto-merge is on.</summary>
    public async Task<(string NodeId, bool Draft, bool AutoMerge)> Pr(int pr)
    {
        var o = Obj(await Must(HttpMethod.Get, Repo($"/pulls/{pr}")));
        return (JsonTree.Str(o, "node_id") ?? "", JsonTree.Str(o, "draft") == "true", Sub(o, "auto_merge") != null);
    }

    /// <summary>A pull request's head commit, and whether it is a draft.</summary>
    public async Task<(string Head, bool Draft)> PrHead(int pr)
    {
        var o = Obj(await Must(HttpMethod.Get, Repo($"/pulls/{pr}")));
        return (Sub(o, "head") is { } h ? JsonTree.Str(h, "sha") ?? "" : "", JsonTree.Str(o, "draft") == "true");
    }

    /// <summary>A pull request's submitted reviews, oldest first; <c>Kind</c> is GitHub's state in lower case (approved, changes_requested, ...).</summary>
    public async Task<IReadOnlyList<PrReview>> Reviews(int pr)
    {
        var all = new List<PrReview>();
        for (var page = 1; ; page++)
        {
            var list = List(await Must(HttpMethod.Get, Repo($"/pulls/{pr}/reviews?per_page=100&page={page}")));
            if (list.Count == 0) { return all; }
            foreach (var r in list.OfType<IReadOnlyDictionary<string, object?>>())
            {
                all.Add(new PrReview(long.Parse(JsonTree.Str(r, "id") ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    Sub(r, "user") is { } u ? JsonTree.Str(u, "login") ?? "" : "", (JsonTree.Str(r, "state") ?? "").ToLowerInvariant(),
                    JsonTree.Str(r, "commit_id") ?? "", JsonTree.Str(r, "body") ?? "", JsonTree.Str(r, "html_url") ?? ""));
            }
        }
    }

    public Task RequestTeamReview(int pr, string team) =>
        Must(HttpMethod.Post, Repo($"/pulls/{pr}/requested_reviewers"), new Dictionary<string, object?> { ["team_reviewers"] = new List<object?> { team } });

    /// <summary>An active member of the reviewers team, or an admin of the registry repository.</summary>
    public async Task<bool> IsReviewer(string user, string team)
    {
        var (status, json) = await Call(HttpMethod.Get, $"{Api}/orgs/{Org}/teams/{team}/memberships/{user}");
        if (status == HttpStatusCode.OK && json is IReadOnlyDictionary<string, object?> m && JsonTree.Str(m, "state") == "active") { return true; }
        var (s, j) = await Call(HttpMethod.Get, Repo($"/collaborators/{user}/permission"));
        return s == HttpStatusCode.OK && j is IReadOnlyDictionary<string, object?> p && JsonTree.Str(p, "permission") == "admin";
    }

    /// <summary>
    /// An active member of the reviewers team, or a maintainer or admin of the registry repository:
    /// someone who may request a plugin from a repository they do not own.
    /// </summary>
    public async Task<bool> MayRequestAny(string user, string team)
    {
        var (status, json) = await Call(HttpMethod.Get, $"{Api}/orgs/{Org}/teams/{team}/memberships/{user}");
        if (status == HttpStatusCode.OK && json is IReadOnlyDictionary<string, object?> m && JsonTree.Str(m, "state") == "active") { return true; }
        var (s, j) = await Call(HttpMethod.Get, Repo($"/collaborators/{user}/permission"));
        return s == HttpStatusCode.OK && j is IReadOnlyDictionary<string, object?> p
            && (JsonTree.Str(p, "permission") == "admin" || JsonTree.Str(p, "role_name") is "admin" or "maintain");
    }

    /// <summary>The comments a review left on lines of the pull request.</summary>
    public async Task<IReadOnlyList<InlineComment>> ReviewComments(int pr, long review)
    {
        var list = List(await Must(HttpMethod.Get, Repo($"/pulls/{pr}/reviews/{review}/comments?per_page=100")));
        return list.OfType<IReadOnlyDictionary<string, object?>>().Select(c => new InlineComment(JsonTree.Str(c, "path") ?? "",
            int.TryParse(JsonTree.Str(c, "line") ?? JsonTree.Str(c, "original_line"), out var n) ? n : 0, JsonTree.Str(c, "body") ?? "")).ToList();
    }

    private async Task GraphQl(string query, Dictionary<string, object?> variables)
    {
        var o = Obj(await Must(HttpMethod.Post, $"{Api}/graphql", new Dictionary<string, object?> { ["query"] = query, ["variables"] = variables }));
        if (o.TryGetValue("errors", out var errors) && errors is IReadOnlyList<object?> list && list.Count > 0)
        {
            throw new GitHubException("GraphQL: " + string.Join("; ", list.OfType<IReadOnlyDictionary<string, object?>>().Select(e => JsonTree.Str(e, "message"))));
        }
    }

    /// <summary>
    /// Squash-merges an approved pull request at <paramref name="head"/>, the reviewed commit: at once
    /// when it can merge, else once its checks pass. A head that moved since the review merges nothing.
    /// </summary>
    public async Task<MergeResult> MergeWhenReady(int pr, string nodeId, string head)
    {
        var (status, json) = await Call(HttpMethod.Put, Repo($"/pulls/{pr}/merge"),
            new Dictionary<string, object?> { ["sha"] = head, ["merge_method"] = "squash" });
        switch (status)
        {
            case HttpStatusCode.OK:
                return MergeResult.Merged;
            case HttpStatusCode.Conflict:
                return MergeResult.Stale;
            case HttpStatusCode.MethodNotAllowed:
                await EnableAutoMerge(nodeId, head);
                return MergeResult.Queued;
            default:
                throw new GitHubException($"PUT /pulls/{pr}/merge: {Convert.ToInt32(status)} " +
                    (json is IReadOnlyDictionary<string, object?> o ? JsonTree.Str(o, "message") : ""));
        }
    }

    /// <summary>Whether a pull request is closed, whether it was merged, and by whom.</summary>
    public async Task<(bool Closed, bool Merged, string? MergedBy)> PrStatus(int pr)
    {
        var o = Obj(await Must(HttpMethod.Get, Repo($"/pulls/{pr}")));
        return (JsonTree.Str(o, "state") == "closed", JsonTree.Str(o, "merged") == "true", Sub(o, "merged_by") is { } u ? JsonTree.Str(u, "login") : null);
    }

    /// <summary>Squash-merges once the checks pass, only while the head is still <paramref name="expectedHead"/>.</summary>
    public Task EnableAutoMerge(string nodeId, string? expectedHead = null) => GraphQl(
        "mutation($id: ID!, $head: GitObjectID) { enablePullRequestAutoMerge(input: {pullRequestId: $id, mergeMethod: SQUASH, expectedHeadOid: $head}) { clientMutationId } }",
        new Dictionary<string, object?> { ["id"] = nodeId, ["head"] = expectedHead });

    public Task DisableAutoMerge(string nodeId) => GraphQl(
        "mutation($id: ID!) { disablePullRequestAutoMerge(input: {pullRequestId: $id}) { clientMutationId } }",
        new Dictionary<string, object?> { ["id"] = nodeId });

    public Task MarkDraft(string nodeId) => GraphQl(
        "mutation($id: ID!) { convertPullRequestToDraft(input: {pullRequestId: $id}) { clientMutationId } }",
        new Dictionary<string, object?> { ["id"] = nodeId });

    public Task MarkReady(string nodeId) => GraphQl(
        "mutation($id: ID!) { markPullRequestReadyForReview(input: {pullRequestId: $id}) { clientMutationId } }",
        new Dictionary<string, object?> { ["id"] = nodeId });
}
