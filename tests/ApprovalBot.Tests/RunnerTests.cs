using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using ProLeak.ApprovalBot;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class RunnerTests : IDisposable
{
    private const string Api = "https://api.github.com";
    private const string Reg = "LegionTD2-Modding/ProLeakApprovedPlugins";
    private const string Plugin = "kidev/Unit-POV";
    private const string Bot = "proleak-dev-coach[bot]";
    private static readonly string Sha = RequestFormTests.Commit;
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-approval-run-" + Guid.NewGuid().ToString("N"));
    private readonly FakeHandler _h = new();

    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories)) { File.SetAttributes(f, FileAttributes.Normal); }
        Directory.Delete(_dir, true);
    }

    private static void Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "-c", "user.name=t", "-c", "user.email=t@example.com" }.Concat(args)) { psi.ArgumentList.Add(a); }
        using var p = Process.Start(psi)!;
        p.StandardOutput.ReadToEnd();
        var error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) { throw new InvalidOperationException(error); }
    }

    // A registry repository with an empty registry on main, and the bot's clone of it.
    private string Registry_()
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
        return work;
    }

    private void PluginOnGitHub()
    {
        _h.Json($"GET {Api}/repos/{Plugin}", "{\"full_name\": \"" + Plugin + "\", \"private\": false}");
        _h.Json($"GET {Api}/repos/{Plugin}/commits/{Sha}", "{\"sha\": \"" + Sha + "\"}");
        _h.Json($"GET {Api}/repos/{Plugin}/git/ref/tags/v0.3.0", "{\"object\": {\"type\": \"commit\", \"sha\": \"" + Sha + "\"}}");
        _h.Answers[$"GET https://raw.githubusercontent.com/{Plugin}/{Sha}/plugin.yml"] = (HttpStatusCode.OK, Encoding.UTF8.GetBytes(RequestCheckTests.Yml("0.3.0")));
        _h.Answers[$"GET https://codeload.github.com/{Plugin}/zip/{Sha}"] = (HttpStatusCode.OK,
            RequestCheckTests.Zip(("Unit-POV-x/plugin.yml", RequestCheckTests.Yml("0.3.0")), ("Unit-POV-x/main.py", "x = 1")));
    }

    private void RegistryOnGitHub()
    {
        _h.Json($"GET {Api}/repos/{Reg}/issues/3/comments?per_page=100&page=1", "[]");
        _h.Json($"GET {Api}/repos/{Reg}/issues?state=all&per_page=100&page=1", "[]");
        _h.Json($"GET {Api}/repos/{Reg}/pulls?state=open&per_page=100&page=1", "[]");
        _h.Json($"GET {Api}/repos/{Reg}/labels?per_page=100&page=1", "[]");
        _h.Json($"POST {Api}/repos/{Reg}/labels", "{}", HttpStatusCode.Created);
        _h.Json($"POST {Api}/repos/{Reg}/issues/3/comments", "{\"id\": 501, \"html_url\": \"https://github.com/" + Reg + "/issues/3#c501\"}", HttpStatusCode.Created);
        _h.Json($"PATCH {Api}/repos/{Reg}/issues/comments/501", "{}");
        _h.Json($"POST {Api}/repos/{Reg}/pulls", "{\"number\": 4, \"html_url\": \"https://github.com/" + Reg + "/pull/4\"}", HttpStatusCode.Created);
        _h.Json($"POST {Api}/repos/{Reg}/pulls/4/requested_reviewers", "{}", HttpStatusCode.Created);
        IssueTitled("Plugin approval request");
        _h.Json($"PATCH {Api}/repos/{Reg}/issues/3", "{}");
        foreach (var n in new[] { 3, 4 })
        {
            _h.Json($"GET {Api}/repos/{Reg}/issues/{n}/labels?per_page=100", "[]");
            _h.Json($"PUT {Api}/repos/{Reg}/issues/{n}/labels", "[]");
        }
    }

    private void IssueTitled(string title) => _h.Json($"GET {Api}/repos/{Reg}/issues/3",
        "{\"user\": {\"login\": \"kidev\"}, \"body\": \"\", \"title\": \"" + title + "\"}");

    private static string Opened(string body, string by = "kidev", string action = "opened", string title = "Plugin approval request") =>
        ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["action"] = action,
            ["sender"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = by },
            ["issue"] = new System.Collections.Generic.Dictionary<string, object?>
            {
                ["number"] = 3, ["body"] = body, ["title"] = title, ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = by },
            },
        });

    // Issue 3's status comment, holding this state.
    private void StatusOnGitHub(BotState state) =>
        _h.Json($"GET {Api}/repos/{Reg}/issues/3/comments?per_page=100&page=1", "[" + ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["id"] = 501, ["body"] = StatusComment.Render(state, "https://github.com/" + Reg), ["html_url"] = "https://c/501",
            ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = Bot },
        }) + "]");

    [Fact]
    public async Task ATitleEditOfAPassedRequestIsUndone()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var body = RequestFormTests.Body(repo: Plugin);
        StatusOnGitHub(new BotState
        {
            Phase = Phase.Pending, OpenPr = 4, PrCount = 1, Key = Runner.Key(RequestForm.Parse(body).Request, body), Id = "kidev.unit-pov",
            Name = "Unit view", Repo = Plugin, PendingVersion = "0.3.0",
        });
        await Runner_(work).Run("issues", Opened(body, action: "edited", title: "My plugin"));

        Assert.Equal("{\"title\":\"Plugin: Unit view (kidev.unit-pov)\"}", _h.Sent.Single(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/3").Body);
        Assert.DoesNotContain(_h.Sent, s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/comments/501");
    }

    [Fact]
    public async Task ARequestThatNeverPassedIsNamedAfterItsRepositoryForNow()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var body = RequestFormTests.Body(repo: Plugin);
        StatusOnGitHub(new BotState { Phase = Phase.Changes, Key = Runner.Key(RequestForm.Parse(body).Request, body) });
        await Runner_(work).Run("issues", Opened(body, action: "edited", title: "My plugin"));

        Assert.Equal("{\"title\":\"Plugin: " + Plugin + " (temporary title)\"}", _h.Sent.Single(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/3").Body);
    }

    [Fact]
    public async Task ARequestWithNoReadableRepositoryKeepsItsTitle()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var body = RequestFormTests.Body(repo: "not a repository");
        StatusOnGitHub(new BotState { Phase = Phase.Changes, Key = Runner.Key(RequestForm.Parse(body).Request, body) });
        await Runner_(work).Run("issues", Opened(body, action: "edited", title: "My plugin"));

        Assert.DoesNotContain(_h.Sent, s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/3");
    }

    [Fact]
    public async Task AValidRequestGetsItsStatusThenItsPrAndItsHistory()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        var runner = new Runner(new GitHub(new HttpClient(_h), "t", Reg), Reg, work, Bot, "bot@example.com", "reviewers",
            () => new DateTime(2026, 10, 27, 12, 0, 0, DateTimeKind.Utc));
        await runner.Run("issues", Opened(RequestFormTests.Body(repo: Plugin)));

        var posts = _h.Sent.Where(s => s.Key == $"POST {Api}/repos/{Reg}/issues/3/comments").ToList();
        Assert.StartsWith("{\"body\":\"" + StatusComment.Marker, posts[0].Body);
        Assert.Equal(2, posts.Count);
        var pr = _h.Sent.Single(s => s.Key == $"POST {Api}/repos/{Reg}/pulls").Body;
        Assert.Contains("\"head\":\"approval/3-1\"", pr);
        Assert.Contains("\"title\":\"Approve Unit view v0.3.0 (kidev.unit-pov)\"", pr);
        Assert.Contains($"POST {Api}/repos/{Reg}/pulls/4/requested_reviewers", _h.Sent.Select(s => s.Key));
        var status = _h.Sent.Last(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/comments/501").Body;
        Assert.Contains("2026-10-27 kidev requests approval for Unit view v0.3.0 (8b96e20): See the game through the eyes of any unit.", status);
        Assert.Contains($"[PR #4](https://github.com/{Reg}/pull/4)", status);
        Assert.Contains("\\\"open_pr\\\":4", status.Replace("\\u0022", "\\\""));
        var labels = _h.Sent.Where(s => s.Key == $"PUT {Api}/repos/{Reg}/issues/3/labels").Select(s => s.Body).Last();
        Assert.Equal("{\"labels\":[\"Pending review\"]}", labels);
        Assert.Equal("{\"title\":\"Plugin: Unit view (kidev.unit-pov)\"}", _h.Sent.Single(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/3").Body);
    }

    [Fact]
    public async Task AnIssueAlreadyNamedAfterThePluginKeepsItsTitle()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        IssueTitled("Plugin: Unit view (kidev.unit-pov)");
        await Runner_(work).Run("issues", Opened(RequestFormTests.Body(repo: Plugin)));

        Assert.Contains($"POST {Api}/repos/{Reg}/pulls", _h.Sent.Select(s => s.Key));
        Assert.DoesNotContain(_h.Sent, s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/3");
    }

    [Fact]
    public async Task AnIssueThatIsNoRequestIsLeftAlone()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var runner = new Runner(new GitHub(new HttpClient(_h), "t", Reg), Reg, work, Bot, "bot@example.com", "reviewers", () => DateTime.UtcNow);
        await runner.Run("issues", Opened("How do I install a plugin?"));
        Assert.DoesNotContain(_h.Sent, s => !s.Key.StartsWith("GET", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AMissedMergeIsAppliedBeforeTheNextEvent()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var state = new BotState
        {
            Phase = Phase.Pending, OpenPr = 4, PrCount = 1, Key = "k", Id = "kidev.unit-pov", Name = "Unit view", Repo = Plugin, PendingVersion = "0.3.0",
            ApprovedBy = "rev",
        };
        var status = StatusComment.Render(state, "https://github.com/" + Reg);
        _h.Json($"GET {Api}/repos/{Reg}/issues/3/comments?per_page=100&page=1", "[" + ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["id"] = 501, ["body"] = status, ["html_url"] = "https://c/501",
            ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = Bot },
        }) + "]");
        _h.Json($"GET {Api}/repos/{Reg}/pulls/4", "{\"state\": \"closed\", \"merged\": true, \"merged_by\": {\"login\": \"" + Bot + "\"}, \"node_id\": \"n\", \"draft\": false}");
        var runner = new Runner(new GitHub(new HttpClient(_h), "t", Reg), Reg, work, Bot, "bot@example.com", "reviewers",
            () => new DateTime(2026, 10, 28, 12, 0, 0, DateTimeKind.Utc));
        var closed = Opened("x").Replace("\"opened\"", "\"closed\"");
        await runner.Run("issues", closed);

        Assert.DoesNotContain(_h.Sent, s => s.Key == $"PATCH {Api}/repos/{Reg}/pulls/4");
        var final = _h.Sent.Last(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/comments/501").Body;
        Assert.Contains("Plugin Unit view (v0.3.0) approved by rev and added", final);
        Assert.Contains("Request withdrawn by the author", final);
        Assert.Equal("{\"labels\":[\"Approved\",\"Withdrawn\"]}", _h.Sent.Last(s => s.Key == $"PUT {Api}/repos/{Reg}/issues/3/labels").Body);
    }

    private Runner Runner_(string work) => new(new GitHub(new HttpClient(_h), "t", Reg), Reg, work, Bot, "bot@example.com", "reviewers",
        () => new DateTime(2026, 10, 28, 12, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task ASecondRequestForARepositoryIsClosedAsADuplicate()
    {
        var work = Registry_();
        RegistryOnGitHub();
        _h.Json($"GET {Api}/repos/{Reg}/issues?state=all&per_page=100&page=1", "[" + ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["number"] = 2, ["state"] = "closed", ["body"] = RequestFormTests.Body(repo: Plugin),
            ["labels"] = new System.Collections.Generic.List<object?> { new System.Collections.Generic.Dictionary<string, object?> { ["name"] = "Withdrawn" } },
            ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "kidev" },
        }) + "]");
        _h.Json($"GET {Api}/repos/{Reg}/issues?state=all&per_page=100&page=2", "[]");
        _h.Json($"PATCH {Api}/repos/{Reg}/issues/3", "{}");
        await Runner_(work).Run("issues", Opened(RequestFormTests.Body(repo: Plugin)));

        Assert.DoesNotContain(_h.Sent, s => s.Key == $"POST {Api}/repos/{Reg}/pulls");
        Assert.Equal("{\"state\":\"closed\"}", _h.Sent.Single(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/3").Body);
        Assert.Equal("{\"labels\":[\"Duplicate\"]}", _h.Sent.Last(s => s.Key == $"PUT {Api}/repos/{Reg}/issues/3/labels").Body);
        Assert.Contains("#2", _h.Sent.Where(s => s.Key == $"POST {Api}/repos/{Reg}/issues/3/comments").Last().Body);
    }

    [Fact]
    public async Task AnApprovalOfAnOlderCommitSaysSoOnThePr()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var state = new BotState
        {
            Phase = Phase.Pending, OpenPr = 4, PrCount = 1, Key = "k", Id = "kidev.unit-pov", Name = "Unit view", Repo = Plugin, PendingVersion = "0.3.0",
        };
        _h.Json($"GET {Api}/repos/{Reg}/issues/3/comments?per_page=100&page=1", "[" + ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["id"] = 501, ["body"] = StatusComment.Render(state, "https://github.com/" + Reg), ["html_url"] = "https://c/501",
            ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = Bot },
        }) + "]");
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/rev", "{\"state\": \"active\"}");
        _h.Json($"GET {Api}/repos/{Reg}/pulls/4", "{\"state\": \"open\", \"merged\": false, \"node_id\": \"n\", \"draft\": false}");
        _h.Json($"PUT {Api}/repos/{Reg}/pulls/4/merge", "{\"message\": \"Head branch was modified\"}", HttpStatusCode.Conflict);
        PrBranch.Build(work, "approval/3-1", "kidev.unit-pov", Plugin, Sha, Registry.Write(Array.Empty<RegistryEntry>()), "Approve", Bot, "bot@example.com");
        _h.Json($"POST {Api}/repos/{Reg}/issues/4/comments", "{\"id\": 9, \"html_url\": \"https://c/9\"}", HttpStatusCode.Created);
        var review = ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["action"] = "submitted",
            ["sender"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "rev" },
            ["review"] = new System.Collections.Generic.Dictionary<string, object?>
            {
                ["id"] = 11, ["state"] = "approved", ["body"] = "ok", ["html_url"] = "https://r/11", ["commit_id"] = new string('e', 40),
            },
            ["pull_request"] = new System.Collections.Generic.Dictionary<string, object?>
            {
                ["number"] = 4, ["draft"] = false, ["merged"] = false,
                ["head"] = new System.Collections.Generic.Dictionary<string, object?>
                {
                    ["ref"] = "approval/3-1", ["repo"] = new System.Collections.Generic.Dictionary<string, object?> { ["full_name"] = Reg },
                },
            },
        });
        await Runner_(work).Run("pull_request_review", review);

        Assert.Contains("not applied", _h.Sent.Single(s => s.Key == $"POST {Api}/repos/{Reg}/issues/4/comments").Body);
    }

    [Fact]
    public async Task AReviewerMayRequestARepositoryTheyDoNotOwn()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/rev", "{\"state\": \"active\"}");
        await Runner_(work).Run("issues", Opened(RequestFormTests.Body(repo: Plugin), by: "rev"));
        Assert.Contains(_h.Sent, s => s.Key == $"POST {Api}/repos/{Reg}/pulls");
    }

    [Fact]
    public async Task SomeoneElseMayNotRequestARepositoryTheyDoNotOwn()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        await Runner_(work).Run("issues", Opened(RequestFormTests.Body(repo: Plugin), by: "stranger"));
        Assert.DoesNotContain(_h.Sent, s => s.Key == $"POST {Api}/repos/{Reg}/pulls");
        Assert.Contains("only kidev can request it", _h.Sent.Last(s => s.Key == $"POST {Api}/repos/{Reg}/issues/3/comments").Body);
    }

    // Another plugin merged: main moves on, and every branch built before falls behind it.
    private void MoveMain()
    {
        var seed = Path.Combine(_dir, "seed");
        File.WriteAllText(Path.Combine(seed, "other.txt"), "another merge");
        Git(seed, "add", "other.txt");
        Git(seed, "commit", "-m", "another merge");
        Git(seed, "push", Path.Combine(_dir, "origin.git"), "main");
    }

    // A request of issue n waiting for review in pull request pr, its branch built on main as it was.
    private void PendingRequest(string work, int n, int pr, long statusId, bool approved = false)
    {
        var body = RequestFormTests.Body(repo: Plugin);
        var state = new BotState
        {
            Phase = Phase.Pending, OpenPr = pr, PrCount = 1, Key = Runner.Key(RequestForm.Parse(body).Request, body), Id = "kidev.unit-pov",
            Name = "Unit view", Repo = Plugin, PendingVersion = "0.3.0", PendingChange = Change.NewPlugin, ApprovedBy = approved ? "rev" : null,
        };
        _h.Json($"GET {Api}/repos/{Reg}/issues/{n}/comments?per_page=100&page=1", "[" + ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["id"] = statusId, ["body"] = StatusComment.Render(state, "https://github.com/" + Reg), ["html_url"] = "https://c/" + statusId,
            ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = Bot },
        }) + "]");
        _h.Json($"PATCH {Api}/repos/{Reg}/issues/comments/{statusId}", "{}");
        _h.Json($"GET {Api}/repos/{Reg}/issues/{n}", ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["body"] = body, ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "kidev" },
        }));
        _h.Json($"GET {Api}/repos/{Reg}/pulls/{pr}", "{\"state\": \"open\", \"merged\": false, \"node_id\": \"n" + pr + "\", \"draft\": false}");
        _h.Json($"PATCH {Api}/repos/{Reg}/pulls/{pr}", "{}");
        _h.Json($"POST {Api}/repos/{Reg}/pulls/{pr}/requested_reviewers", "{}", HttpStatusCode.Created);
        _h.Json($"POST {Api}/repos/{Reg}/issues/{pr}/comments", "{\"id\": 9, \"html_url\": \"https://c/9\"}", HttpStatusCode.Created);
        PrBranch.Build(work, $"approval/{n}-1", "kidev.unit-pov", Plugin, Sha, Registry.Write(Array.Empty<RegistryEntry>()), "Approve", Bot, "bot@example.com");
    }

    private static string ReviewOf(int pr, int issue, string head) => ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
    {
        ["action"] = "submitted",
        ["sender"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "rev" },
        ["review"] = new System.Collections.Generic.Dictionary<string, object?>
        {
            ["id"] = 11, ["state"] = "approved", ["body"] = "ok", ["html_url"] = "https://r/11", ["commit_id"] = head,
        },
        ["pull_request"] = new System.Collections.Generic.Dictionary<string, object?>
        {
            ["number"] = pr, ["draft"] = false, ["merged"] = false,
            ["head"] = new System.Collections.Generic.Dictionary<string, object?>
            {
                ["ref"] = $"approval/{issue}-1", ["repo"] = new System.Collections.Generic.Dictionary<string, object?> { ["full_name"] = Reg },
            },
        },
    });

    [Fact]
    public async Task AnApprovalOfABranchBehindMainRebuildsItAndMergesNothing()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        PendingRequest(work, 3, 4, 501);
        MoveMain();
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/rev", "{\"state\": \"active\"}");
        await Runner_(work).Run("pull_request_review", ReviewOf(4, 3, new string('e', 40)));

        Assert.DoesNotContain(_h.Sent, s => s.Key.EndsWith("/pulls/4/merge", StringComparison.Ordinal));
        Assert.Contains(_h.Sent, s => s.Key == $"PATCH {Api}/repos/{Reg}/pulls/4");
        Assert.Contains("approve again", _h.Sent.Single(s => s.Key == $"POST {Api}/repos/{Reg}/issues/4/comments").Body);
        Assert.True(PrBranch.IsOnMain(work, "approval/3-1"));
    }

    [Fact]
    public async Task AMergeRebuildsEveryOtherPendingRequestBehindMain()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        PendingRequest(work, 3, 4, 501);
        PendingRequest(work, 5, 6, 502);
        MoveMain();
        var url = $"GET {Api}/repos/{Reg}/pulls?state=open&per_page=100&page=";
        _h.Json(url + "1", "[{\"number\": 6, \"head\": {\"ref\": \"approval/5-1\", \"repo\": {\"full_name\": \"" + Reg + "\"}}}]");
        _h.Json(url + "2", "[]");
        var merged = ProLeak.Core.Text.Json.Write(new System.Collections.Generic.Dictionary<string, object?>
        {
            ["action"] = "closed",
            ["sender"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "rev" },
            ["pull_request"] = new System.Collections.Generic.Dictionary<string, object?>
            {
                ["number"] = 4, ["draft"] = false, ["merged"] = true,
                ["merged_by"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "rev" },
                ["head"] = new System.Collections.Generic.Dictionary<string, object?>
                {
                    ["ref"] = "approval/3-1", ["repo"] = new System.Collections.Generic.Dictionary<string, object?> { ["full_name"] = Reg },
                },
            },
        });
        await Runner_(work).Run("pull_request", merged);

        Assert.Contains(_h.Sent, s => s.Key == $"PATCH {Api}/repos/{Reg}/pulls/6");
        Assert.True(PrBranch.IsOnMain(work, "approval/5-1"));
        Assert.Contains("rebuilt on the registry", _h.Sent.Last(s => s.Key == $"PATCH {Api}/repos/{Reg}/issues/comments/502").Body);
        Assert.DoesNotContain(_h.Sent, s => s.Key == $"POST {Api}/repos/{Reg}/issues/6/comments");
    }

    // The registry's issues as GitHub lists them: number, state, first post and labels, all opened by kidev.
    private void IssuesOnGitHub(params (int Number, string State, string Body, string[] Labels)[] issues)
    {
        _h.Json($"GET {Api}/repos/{Reg}/issues?state=all&per_page=100&page=1", ProLeak.Core.Text.Json.Write(issues.Select(i =>
            new System.Collections.Generic.Dictionary<string, object?>
            {
                ["number"] = i.Number, ["state"] = i.State, ["title"] = "Plugin approval request", ["body"] = i.Body,
                ["labels"] = i.Labels.Select(l => new System.Collections.Generic.Dictionary<string, object?> { ["name"] = l }).Cast<object?>().ToList(),
                ["user"] = new System.Collections.Generic.Dictionary<string, object?> { ["login"] = "kidev" },
            }).Cast<object?>().ToList()));
        _h.Json($"GET {Api}/repos/{Reg}/issues?state=all&per_page=100&page=2", "[]");
    }

    private void OpenPrOnGitHub(int pr, int issue)
    {
        var url = $"GET {Api}/repos/{Reg}/pulls?state=open&per_page=100&page=";
        _h.Json(url + "1", "[{\"number\": " + pr + ", \"head\": {\"ref\": \"approval/" + issue + "-1\", \"repo\": {\"full_name\": \"" + Reg + "\"}}}]");
        _h.Json(url + "2", "[]");
    }

    // Pull request pr at its head commit, with one review by rev of the given kind at the given commit.
    private void ReviewedOnGitHub(int pr, string head, string state, string reviewed)
    {
        _h.Json($"GET {Api}/repos/{Reg}/pulls/{pr}", "{\"state\": \"open\", \"merged\": false, \"node_id\": \"n" + pr + "\", \"draft\": false, " +
            "\"head\": {\"sha\": \"" + head + "\"}}");
        _h.Json($"GET {Api}/repos/{Reg}/pulls/{pr}/reviews?per_page=100&page=1", "[{\"id\": 11, \"user\": {\"login\": \"rev\"}, \"state\": \"" + state +
            "\", \"commit_id\": \"" + reviewed + "\", \"body\": \"ok\", \"html_url\": \"https://r/11\"}]");
        _h.Json($"GET {Api}/repos/{Reg}/pulls/{pr}/reviews?per_page=100&page=2", "[]");
        _h.Json($"GET {Api}/orgs/LegionTD2-Modding/teams/reviewers/memberships/rev", "{\"state\": \"active\"}");
        _h.Json($"PUT {Api}/repos/{Reg}/pulls/{pr}/merge", "{\"merged\": true}");
    }

    private string HeadOf(string work, string branch)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = work, RedirectStandardOutput = true };
        foreach (var a in new[] { "rev-parse", "origin/" + branch }) { psi.ArgumentList.Add(a); }
        using var p = Process.Start(psi)!;
        var sha = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        return sha;
    }

    [Fact]
    public async Task ARequestWhoseOpeningRunWasDroppedIsAnsweredByTheNextRun()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        IssuesOnGitHub((3, "open", RequestFormTests.Body(repo: Plugin), Array.Empty<string>()));
        await Runner_(work).Run("workflow_dispatch", "{}");

        Assert.Contains("\"head\":\"approval/3-1\"", _h.Sent.Single(s => s.Key == $"POST {Api}/repos/{Reg}/pulls").Body);
        Assert.StartsWith("{\"body\":\"" + StatusComment.Marker, _h.Sent.First(s => s.Key == $"POST {Api}/repos/{Reg}/issues/3/comments").Body);
    }

    [Fact]
    public async Task ARequestTheBotAlreadyReadIsLeftAlone()
    {
        var work = Registry_();
        RegistryOnGitHub();
        var body = RequestFormTests.Body(repo: Plugin);
        StatusOnGitHub(new BotState
        {
            Phase = Phase.Approved, Listed = true, ListedVersion = "0.3.0", Key = Runner.Key(RequestForm.Parse(body).Request, body), Id = "kidev.unit-pov",
            Name = "Unit view", Repo = Plugin, PendingVersion = "0.3.0",
        });
        IssuesOnGitHub((3, "open", body, new[] { "Approved" }));
        await Runner_(work).Run("workflow_dispatch", "{}");

        Assert.DoesNotContain(_h.Sent, s => !s.Key.StartsWith("GET", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnEditWhoseRunWasDroppedIsReadByTheNextRun()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        StatusOnGitHub(new BotState { Phase = Phase.Changes, Key = "an older request" });
        IssuesOnGitHub((3, "open", RequestFormTests.Body(repo: Plugin), new[] { "Changes required" }));
        await Runner_(work).Run("workflow_dispatch", "{}");

        Assert.Contains("\"head\":\"approval/3-1\"", _h.Sent.Single(s => s.Key == $"POST {Api}/repos/{Reg}/pulls").Body);
    }

    [Fact]
    public async Task AnApprovalWhoseRunWasDroppedMergesOnTheNextRun()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        PendingRequest(work, 3, 4, 501);
        IssuesOnGitHub((3, "open", RequestFormTests.Body(repo: Plugin), new[] { "Pending review" }));
        OpenPrOnGitHub(4, 3);
        var head = HeadOf(work, "approval/3-1");
        ReviewedOnGitHub(4, head, "APPROVED", head);
        await Runner_(work).Run("workflow_dispatch", "{}");

        var merge = Assert.Single(_h.Sent, s => s.Key == $"PUT {Api}/repos/{Reg}/pulls/4/merge");
        Assert.Contains("\"sha\":\"" + head + "\"", merge.Body);
    }

    [Fact]
    public async Task AnApprovalOfAnOlderCommitIsNotReplayed()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        PendingRequest(work, 3, 4, 501);
        IssuesOnGitHub((3, "open", RequestFormTests.Body(repo: Plugin), new[] { "Pending review" }));
        OpenPrOnGitHub(4, 3);
        ReviewedOnGitHub(4, HeadOf(work, "approval/3-1"), "APPROVED", new string('e', 40));
        await Runner_(work).Run("workflow_dispatch", "{}");

        Assert.DoesNotContain(_h.Sent, s => !s.Key.StartsWith("GET", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AWithdrawalWhoseRunWasDroppedClosesThePullRequest()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        PendingRequest(work, 3, 4, 501);
        _h.Json($"GET {Api}/repos/{Reg}/issues/3", "{\"user\": {\"login\": \"kidev\"}, \"body\": \"\", \"title\": \"t\", \"closed_by\": {\"login\": \"kidev\"}}");
        IssuesOnGitHub((3, "closed", RequestFormTests.Body(repo: Plugin), new[] { "Pending review" }));
        OpenPrOnGitHub(4, 3);
        await Runner_(work).Run("workflow_dispatch", "{}");

        Assert.Equal("{\"state\":\"closed\"}", _h.Sent.Single(s => s.Key == $"PATCH {Api}/repos/{Reg}/pulls/4").Body);
        Assert.Equal("{\"labels\":[\"Withdrawn\"]}", _h.Sent.Last(s => s.Key == $"PUT {Api}/repos/{Reg}/issues/3/labels").Body);
    }

    [Fact]
    public async Task AnOpeningRunAfterItsReplayChangesNothing()
    {
        var work = Registry_();
        PluginOnGitHub();
        RegistryOnGitHub();
        PendingRequest(work, 3, 4, 501);
        await Runner_(work).Run("issues", Opened(RequestFormTests.Body(repo: Plugin), title: "Plugin: Unit view (kidev.unit-pov)"));

        Assert.DoesNotContain(_h.Sent, s => !s.Key.StartsWith("GET", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AClosedRequestWithAFinalLabelIsNotRead()
    {
        var work = Registry_();
        RegistryOnGitHub();
        IssuesOnGitHub((3, "closed", RequestFormTests.Body(repo: Plugin), new[] { "Withdrawn" }));
        await Runner_(work).Run("workflow_dispatch", "{}");

        Assert.DoesNotContain(_h.Sent, s => s.Key.Contains("/issues/3/comments", StringComparison.Ordinal));
    }
}
