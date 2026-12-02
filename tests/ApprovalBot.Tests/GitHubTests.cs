using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ProLeak.ApprovalBot;
using ProLeak.Core.Distribution;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

// Answers each "METHOD url" from a table and records every request with its body.
internal sealed class FakeHandler : HttpMessageHandler
{
    public readonly Dictionary<string, (HttpStatusCode Status, byte[] Body)> Answers = new();
    public readonly List<(string Key, string Body, string? Auth)> Sent = new();

    public void Json(string key, string json, HttpStatusCode status = HttpStatusCode.OK) => Answers[key] = (status, Encoding.UTF8.GetBytes(json));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var key = request.Method.Method + " " + request.RequestUri!.AbsoluteUri;
        var body = request.Content == null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        Sent.Add((key, body, request.Headers.Authorization?.ToString()));
        return Answers.TryGetValue(key, out var a)
            ? new HttpResponseMessage(a.Status) { Content = new ByteArrayContent(a.Body) }
            : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{\"message\": \"Not Found\"}") };
    }
}

public class GitHubTests
{
    private const string Api = "https://api.github.com";
    private const string Registry_ = "LegionTD2-Modding/ProLeakApprovedPlugins";
    private readonly FakeHandler _h = new();
    private GitHub Gh() => new(new HttpClient(_h), "t0ken", Registry_);

    [Fact]
    public async Task ATeamReviewIsRequestedBySlug()
    {
        _h.Json($"POST {Api}/repos/{Registry_}/pulls/4/requested_reviewers", "{}", HttpStatusCode.Created);
        await Gh().RequestTeamReview(4, "reviewers");
        var sent = Assert.Single(_h.Sent);
        Assert.Equal("[\"reviewers\"]", Json.Write(Field(sent.Body, "team_reviewers")));
        Assert.Equal("Bearer t0ken", sent.Auth);
    }

    private static object? Field(string json, string key) =>
        Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(JsonTree.Parse(json))[key];

    [Fact]
    public async Task AutoMergeIsSquash()
    {
        _h.Json($"POST {Api}/graphql", "{\"data\": {}}");
        await Gh().EnableAutoMerge("PR_node");
        var body = Assert.Single(_h.Sent).Body;
        Assert.Contains("enablePullRequestAutoMerge", Field(body, "query") as string);
        Assert.Contains("SQUASH", Field(body, "query") as string);
        Assert.Equal("PR_node", Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(Field(body, "variables"))["id"]);
    }

    private const string Head = "eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";

    [Fact]
    public async Task AnApprovedPrWhoseChecksPassedMergesAtOnceAtTheReviewedCommit()
    {
        _h.Json($"PUT {Api}/repos/{Registry_}/pulls/4/merge", "{\"merged\": true}");
        Assert.Equal(MergeResult.Merged, await Gh().MergeWhenReady(4, "PR_node", Head));
        var put = Assert.Single(_h.Sent);
        Assert.Equal((Head, "squash"), (Field(put.Body, "sha") as string, Field(put.Body, "merge_method") as string));
    }

    [Fact]
    public async Task AnApprovedPrWithChecksPendingMergesWhenTheyPass()
    {
        _h.Json($"PUT {Api}/repos/{Registry_}/pulls/4/merge", "{\"message\": \"Base branch was modified\"}", HttpStatusCode.MethodNotAllowed);
        _h.Json($"POST {Api}/graphql", "{\"data\": {}}");
        Assert.Equal(MergeResult.Queued, await Gh().MergeWhenReady(4, "PR_node", Head));
        var vars = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(Field(_h.Sent.Last().Body, "variables"));
        Assert.Equal(Head, vars["head"]);
    }

    [Fact]
    public async Task AnApprovalOfAnOlderCommitMergesNothing()
    {
        _h.Json($"PUT {Api}/repos/{Registry_}/pulls/4/merge", "{\"message\": \"Head branch was modified\"}", HttpStatusCode.Conflict);
        Assert.Equal(MergeResult.Stale, await Gh().MergeWhenReady(4, "PR_node", Head));
        Assert.DoesNotContain(_h.Sent, s => s.Key.Contains("graphql", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AGraphQlErrorFailsTheRun()
    {
        _h.Json($"POST {Api}/graphql", "{\"errors\": [{\"message\": \"auto-merge is not allowed\"}]}");
        var e = await Assert.ThrowsAsync<GitHubException>(() => Gh().EnableAutoMerge("PR_node"));
        Assert.Contains("auto-merge is not allowed", e.Message);
    }

    private static string Comment(long id, string user, string body) => Json.Write(new Dictionary<string, object?>
    {
        ["id"] = id, ["body"] = body, ["html_url"] = "https://c/" + id, ["user"] = new Dictionary<string, object?> { ["login"] = user },
    });

    [Fact]
    public async Task TheStatusCommentIsTheBotsFirstAndEndsTheSearch()
    {
        const string bot = "proleak-dev-coach[bot]";
        var url = $"GET {Api}/repos/{Registry_}/issues/3/comments?per_page=100&page=";
        _h.Json(url + "1", "[" + Comment(1, "kidev", "hi") + "]");
        _h.Json(url + "2", "[" + Comment(2, bot, StatusComment.Marker + "\nx") + "," + Comment(3, "kidev", "more") + "]");
        Assert.Equal(2, (await Gh().StatusComment(3, bot))!.Value.Id);
        Assert.DoesNotContain(_h.Sent, s => s.Key == url + "3");
        _h.Json(url + "2", "[" + Comment(2, bot, "not the status") + "]");
        Assert.Null(await Gh().StatusComment(3, bot));
        Assert.DoesNotContain(_h.Sent, s => s.Key == url + "3");
    }

    [Fact]
    public async Task AnIssueIsReadWithItsAuthorAndTitle()
    {
        _h.Json($"GET {Api}/repos/{Registry_}/issues/5", "{\"user\": {\"login\": \"kidev\"}, \"body\": \"b\", \"title\": \"t\"}");
        var (author, body, title, closedBy) = await Gh().Issue(5);
        Assert.Equal(("kidev", "b", "t"), (author, body, title));
        Assert.Null(closedBy);
    }

    [Fact]
    public async Task AClosedIssueSaysWhoClosedIt()
    {
        _h.Json($"GET {Api}/repos/{Registry_}/issues/5", "{\"user\": {\"login\": \"kidev\"}, \"body\": \"b\", \"title\": \"t\", \"closed_by\": {\"login\": \"rev\"}}");
        Assert.Equal("rev", (await Gh().Issue(5)).ClosedBy);
    }

    [Fact]
    public async Task ReviewsAreReadAcrossPagesWithTheirKindInLowerCase()
    {
        var url = $"GET {Api}/repos/{Registry_}/pulls/4/reviews?per_page=100&page=";
        _h.Json(url + "1", "[{\"id\": 1, \"user\": {\"login\": \"rev\"}, \"state\": \"CHANGES_REQUESTED\", \"commit_id\": \"a\", \"body\": \"no\", \"html_url\": \"u1\"}]");
        _h.Json(url + "2", "[{\"id\": 2, \"user\": {\"login\": \"rev\"}, \"state\": \"APPROVED\", \"commit_id\": \"b\", \"body\": \"\", \"html_url\": \"u2\"}]");
        _h.Json(url + "3", "[]");
        Assert.Equal(new[] { new PrReview(1, "rev", "changes_requested", "a", "no", "u1"), new PrReview(2, "rev", "approved", "b", "", "u2") },
            await Gh().Reviews(4));
    }

    [Fact]
    public async Task AnIssueTitleIsSetAlone()
    {
        _h.Json($"PATCH {Api}/repos/{Registry_}/issues/5", "{}");
        await Gh().SetIssueTitle(5, "Plugin: Unit view (kidev.unit-pov)");
        var sent = Assert.Single(_h.Sent);
        Assert.Equal("{\"title\":\"Plugin: Unit view (kidev.unit-pov)\"}", sent.Body);
    }

    [Fact]
    public async Task OpenApprovalPullRequestsAreTheBotsOwnBranches()
    {
        var url = $"GET {Api}/repos/{Registry_}/pulls?state=open&per_page=100&page=";
        _h.Json(url + "1", "[" +
            "{\"number\": 6, \"head\": {\"ref\": \"approval/5-2\", \"repo\": {\"full_name\": \"" + Registry_ + "\"}}}," +
            "{\"number\": 7, \"head\": {\"ref\": \"approval/8-1\", \"repo\": {\"full_name\": \"someone/fork\"}}}," +
            "{\"number\": 9, \"head\": {\"ref\": \"docs\", \"repo\": {\"full_name\": \"" + Registry_ + "\"}}}]");
        _h.Json(url + "2", "[]");
        Assert.Equal(new[] { (6, 5, "approval/5-2") }, await Gh().OpenApprovalPrs());
    }

    [Fact]
    public async Task IssuesAreListedWithoutPullRequests()
    {
        var url = $"GET {Api}/repos/{Registry_}/issues?state=all&per_page=100&page=";
        _h.Json(url + "1", "[{\"number\": 3, \"user\": {\"login\": \"kidev\"}, \"body\": \"b\", \"labels\": [{\"name\": \"Duplicate\"}]}, {\"number\": 4, \"body\": null, \"pull_request\": {}}]");
        _h.Json(url + "2", "[]");
        var issue = Assert.Single(await Gh().Issues());
        Assert.Equal((3, "kidev", "b", "Duplicate"), (issue.Number, issue.Author, issue.Body, Assert.Single(issue.Labels)));
    }

    [Fact]
    public async Task AnAnnotatedTagIsPeeled()
    {
        var commit = new string('c', 40);
        _h.Json($"GET {Api}/repos/a/b/git/ref/tags/v1.0.0", "{\"object\": {\"type\": \"tag\", \"sha\": \"" + new string('t', 40) + "\"}}");
        _h.Json($"GET {Api}/repos/a/b/git/tags/{new string('t', 40)}", "{\"object\": {\"type\": \"commit\", \"sha\": \"" + commit + "\"}}");
        Assert.Equal(commit, await Gh().TagCommit("a/b", "v1.0.0"));
        _h.Json($"GET {Api}/repos/a/b/git/ref/tags/v2.0.0", "{\"object\": {\"type\": \"commit\", \"sha\": \"" + commit + "\"}}");
        Assert.Equal(commit, await Gh().TagCommit("a/b", "v2.0.0"));
        Assert.Null(await Gh().TagCommit("a/b", "v3.0.0"));
    }

    [Fact]
    public async Task APrivateOrMissingRepositoryHasNoName()
    {
        _h.Json($"GET {Api}/repos/a/b", "{\"full_name\": \"A/B\", \"private\": false}");
        _h.Json($"GET {Api}/repos/a/secret", "{\"full_name\": \"a/secret\", \"private\": true}");
        Assert.Equal("A/B", await Gh().CanonicalRepo("a/b"));
        Assert.Null(await Gh().CanonicalRepo("a/secret"));
        Assert.Null(await Gh().CanonicalRepo("a/missing"));
    }

    [Fact]
    public async Task AnArchiveLargerThanTheLimitIsRefused()
    {
        var sha = new string('c', 40);
        _h.Answers[$"GET https://codeload.github.com/a/b/zip/{sha}"] = (HttpStatusCode.OK, new byte[Archive.MaxBytes + 1]);
        Assert.Null(await Gh().ArchiveAt("a/b", sha));
        _h.Answers[$"GET https://codeload.github.com/a/b/zip/{sha}"] = (HttpStatusCode.OK, new byte[10]);
        Assert.Equal(10, (await Gh().ArchiveAt("a/b", sha))!.Length);
        // Plugin repositories are public: their files are read without the bot's token.
        Assert.All(_h.Sent, s => Assert.Null(s.Auth));
    }

    [Fact]
    public async Task MissingLabelsAreCreatedOnce()
    {
        _h.Json($"GET {Api}/repos/{Registry_}/labels?per_page=100&page=1", "[{\"name\": \"Approved\"}, {\"name\": \"bug\"}]");
        _h.Json($"GET {Api}/repos/{Registry_}/labels?per_page=100&page=2", "[]");
        foreach (var l in BotLabels.Issue.Concat(BotLabels.Pr)) { _h.Json($"POST {Api}/repos/{Registry_}/labels", "{}", HttpStatusCode.Created); }
        await Gh().EnsureLabels();
        var created = _h.Sent.Where(s => s.Key.StartsWith("POST", StringComparison.Ordinal)).Select(s => Field(s.Body, "name") as string).ToList();
        Assert.Equal(BotLabels.Issue.Concat(BotLabels.Pr).Where(l => l != "Approved"), created);
    }

    [Fact]
    public async Task SettingLabelsKeepsOtherLabels()
    {
        _h.Json($"GET {Api}/repos/{Registry_}/issues/3/labels?per_page=100", "[{\"name\": \"Pending review\"}, {\"name\": \"good first plugin\"}]");
        _h.Json($"PUT {Api}/repos/{Registry_}/issues/3/labels", "[]");
        await Gh().SetBotLabels(3, new[] { BotLabels.Approved }, BotLabels.Issue);
        var put = _h.Sent.Single(s => s.Key.StartsWith("PUT", StringComparison.Ordinal));
        Assert.Equal("[\"good first plugin\",\"Approved\"]", Json.Write(Field(put.Body, "labels")));
    }

    [Fact]
    public async Task AReviewerOrAMaintainerMayRequestAnyRepository()
    {
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/rev", "{\"state\": \"active\"}");
        _h.Json($"GET {Api}/repos/{Registry_}/collaborators/maint/permission", "{\"permission\": \"write\", \"role_name\": \"maintain\"}");
        _h.Json($"GET {Api}/repos/{Registry_}/collaborators/owner/permission", "{\"permission\": \"admin\", \"role_name\": \"admin\"}");
        _h.Json($"GET {Api}/repos/{Registry_}/collaborators/writer/permission", "{\"permission\": \"write\", \"role_name\": \"write\"}");
        Assert.True(await Gh().MayRequestAny("rev", "reviewers"));
        Assert.True(await Gh().MayRequestAny("maint", "reviewers"));
        Assert.True(await Gh().MayRequestAny("owner", "reviewers"));
        Assert.False(await Gh().MayRequestAny("writer", "reviewers"));
        Assert.False(await Gh().MayRequestAny("stranger", "reviewers"));
    }

    [Fact]
    public async Task OnlyAnActiveTeamMemberOrAnAdminReviews()
    {
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/rev", "{\"state\": \"active\"}");
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/invited", "{\"state\": \"pending\"}");
        _h.Json($"GET {Api}/repos/{Registry_}/collaborators/owner/permission", "{\"permission\": \"admin\"}");
        _h.Json($"GET {Api}/repos/{Registry_}/collaborators/someone/permission", "{\"permission\": \"read\"}");
        Assert.True(await Gh().IsReviewer("rev", "reviewers"));
        Assert.False(await Gh().IsReviewer("invited", "reviewers"));
        Assert.True(await Gh().IsReviewer("owner", "reviewers"));
        Assert.False(await Gh().IsReviewer("someone", "reviewers"));
    }
}

public class PrBranchTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-approval-git-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories)) { File.SetAttributes(f, FileAttributes.Normal); }
        Directory.Delete(_dir, true);
    }

    private static string Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "-c", "user.name=t", "-c", "user.email=t@example.com", "-c", "init.defaultBranch=main" }.Concat(args)) { psi.ArgumentList.Add(a); }
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        var error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) { throw new InvalidOperationException($"git {string.Join(" ", args)}: {error}"); }
        return output;
    }

    [Fact]
    public void TheBranchPinsTheCommitWithoutFetchingThePlugin()
    {
        var origin = Path.Combine(_dir, "origin.git");
        var seed = Path.Combine(_dir, "seed");
        var work = Path.Combine(_dir, "work");
        Directory.CreateDirectory(seed);
        Git(_dir, "init", "--bare", "-b", "main", origin);
        Git(seed, "init", "-b", "main");
        File.WriteAllText(Path.Combine(seed, "approved.json"), Registry.Write(Array.Empty<RegistryEntry>()));
        Git(seed, "add", "approved.json");
        Git(seed, "commit", "-m", "seed");
        Git(seed, "push", origin, "main");
        Git(_dir, "clone", origin, work);

        var commit = new string('8', 40);
        var json = Registry.Write(new[] { new RegistryEntry("kidev.unit-pov", "LegionTD2-Modding/Unit-POV", "d", 3,
            new[] { new RegistryVersion(SemVer.Parse("0.3.0"), commit, "First approved version.") }) });
        Assert.Equal(Registry.Write(Array.Empty<RegistryEntry>()), PrBranch.MainRegistry(work));
        PrBranch.Build(work, "approval/3-1", "kidev.unit-pov", "LegionTD2-Modding/Unit-POV", commit, json, "Approve kidev.unit-pov 0.3.0",
            "proleak-dev-coach[bot]", "bot@example.com");

        var tree = Git(work, "ls-tree", "origin/approval/3-1", "plugins/kidev.unit-pov");
        Assert.StartsWith($"160000 commit {commit}\tplugins/kidev.unit-pov", tree);
        Assert.Equal(json, Git(work, "show", "origin/approval/3-1:approved.json"));
        Assert.Contains("url = https://github.com/LegionTD2-Modding/Unit-POV", Git(work, "show", "origin/approval/3-1:.gitmodules"));
        Assert.Empty(Directory.Exists(Path.Combine(work, "plugins", "kidev.unit-pov"))
            ? Directory.EnumerateFileSystemEntries(Path.Combine(work, "plugins", "kidev.unit-pov")) : Array.Empty<string>());
        Assert.Equal("proleak-dev-coach[bot]", Git(work, "log", "-1", "--format=%an", "origin/approval/3-1").Trim());

        // Built again from main, the branch is replaced, not stacked.
        PrBranch.Build(work, "approval/3-1", "kidev.unit-pov", "LegionTD2-Modding/Unit-POV", commit, json, "Approve kidev.unit-pov 0.3.0",
            "proleak-dev-coach[bot]", "bot@example.com");
        Assert.Equal("2", Git(work, "rev-list", "--count", "origin/approval/3-1").Trim());
        }

    [Fact]
    public void ABranchKnowsWhetherItIsBuiltOnTheCurrentMain()
    {
        var origin = Path.Combine(_dir, "origin.git");
        var seed = Path.Combine(_dir, "seed");
        var work = Path.Combine(_dir, "work");
        Directory.CreateDirectory(seed);
        Git(_dir, "init", "--bare", "-b", "main", origin);
        Git(seed, "init", "-b", "main");
        File.WriteAllText(Path.Combine(seed, "approved.json"), Registry.Write(Array.Empty<RegistryEntry>()));
        Git(seed, "add", "approved.json");
        Git(seed, "commit", "-m", "seed");
        Git(seed, "push", origin, "main");
        Git(_dir, "clone", origin, work);
        var json = Registry.Write(Array.Empty<RegistryEntry>());
        PrBranch.Build(work, "approval/3-1", "kidev.unit-pov", "kidev/Unit-POV", new string('8', 40), json, "m", "bot", "bot@example.com");
        Assert.True(PrBranch.IsOnMain(work, "approval/3-1"));
        File.WriteAllText(Path.Combine(seed, "other.txt"), "x");
        Git(seed, "add", "other.txt");
        Git(seed, "commit", "-m", "another merge");
        Git(seed, "push", origin, "main");
        Assert.False(PrBranch.IsOnMain(work, "approval/3-1"));
        PrBranch.Build(work, "approval/3-1", "kidev.unit-pov", "kidev/Unit-POV", new string('8', 40), json, "m", "bot", "bot@example.com");
        Assert.True(PrBranch.IsOnMain(work, "approval/3-1"));
    }
}
