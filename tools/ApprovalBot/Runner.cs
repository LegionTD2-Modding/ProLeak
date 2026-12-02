using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;

namespace ProLeak.ApprovalBot;

/// <summary>
/// One run of the bot: reads the event, the request's state from its status comment, decides,
/// acts on GitHub and the registry repository, and writes the status comment back.
/// </summary>
internal sealed class Runner
{
    private readonly GitHub _gh;
    private readonly string _registryRepo;
    private readonly string _registryDir;
    private readonly string _botLogin;
    private readonly string _botEmail;
    private readonly string _team;
    private readonly Func<DateTime> _now;

    public Runner(GitHub gh, string registryRepo, string registryDir, string botLogin, string botEmail, string team, Func<DateTime> now)
    {
        _gh = gh;
        _registryRepo = registryRepo;
        _registryDir = registryDir;
        _botLogin = botLogin;
        _botEmail = botEmail;
        _team = team;
        _now = now;
    }

    private string RegistryUrl => "https://github.com/" + _registryRepo;

    // The request fields an edit is compared by.
    internal static string Key(Request? r, string body) =>
        r == null ? "body:" + body.Trim() : string.Join("\n", r.Repo, r.Commit, r.Version, r.Description, r.Notes);

    /// <summary>Answers the event (none for a manual run), then every event of any request whose run GitHub dropped.</summary>
    public async Task Run(string eventName, string payload)
    {
        if (Incoming.Read(eventName, payload, _registryRepo) is { Issue: > 0 } e) { await Handle(e); }
        await CatchUp();
    }

    private async Task Handle(Incoming e)
    {
        var status = await _gh.StatusComment(e.Issue, _botLogin);
        var state = status is { } found ? StatusComment.Read(found.Body) : null;
        if (state == null && (e.Event != "issues" || !e.Body.Contains("### " + RequestForm.RepositoryField))) { return; }
        state ??= new BotState();

        Request? request = null;
        Checked? ok = null;
        BotEvent? ev = null;
        switch (e.Event, e.Action)
        {
            case ("issues", "opened" or "edited" or "reopened"):
                // An issue opens once: an "opened" after the bot already read it (a dropped run replayed first) changes nothing.
                var force = e.Action == "reopened";
                if (state.Final && e.Action != "reopened") { return; }
                if (!force && Key(RequestForm.Parse(e.Body).Request, e.Body) == state.Key)
                {
                    // The request is unchanged: only the title may need the bot's name back.
                    await Retitle(state, e);
                    return;
                }
                var read = await Check(e.Issue, e.Author, e.Body, state);
                (request, ok) = (read.Request, read.Ok);
                ev = e.Action == "reopened"
                    ? new Reopened(e.Author, read.Request, read.Ok, read.Problems, read.Key, read.DuplicateOf)
                    : new Edited(e.Author, read.Request, read.Ok, read.Problems, read.Key, force, read.DuplicateOf);
                break;
            case ("issues", "closed"):
                ev = new IssueClosed(e.Sender, e.Sender == e.Author, e.Sender == _botLogin);
                break;
            case ("pull_request", "closed"):
                ev = new PrClosed(e.Pr!.Value, e.Merged, e.Sender == _botLogin && !e.Merged, e.MergedBy ?? e.Sender);
                break;
            case ("pull_request_review", "submitted"):
                var by = e.Sender;
                var reviewer = by != _botLogin && await _gh.IsReviewer(by, _team);
                // An approval of a branch built before another plugin merged never merges: the branch is rebuilt first.
                if (e.ReviewKind == "approved" && reviewer && state.Phase == Phase.Pending && e.Pr == state.OpenPr
                    && !PrBranch.IsOnMain(_registryDir, BranchOf(e.Issue, state)))
                {
                    (ev, request, ok) = await Moved(e.Issue, state, approvalLost: true);
                    break;
                }
                var inline = e.ReviewKind == "changes_requested" ? await _gh.ReviewComments(e.Pr!.Value, e.ReviewId) : Array.Empty<InlineComment>();
                ev = new Reviewed(e.Pr!.Value, by, reviewer, e.ReviewKind ?? "", e.Body, inline, e.ReviewUrl ?? "", e.Draft, e.ReviewCommit ?? "");
                break;
        }
        if (ev == null) { return; }

        // A merge or close of the open pull request whose event never ran (a busy queue drops waiting
        // runs) is applied first, so the incoming event meets the request as it really is.
        var missed = new List<BotAction>();
        int? missedPr = null;
        var mainMoved = ev is PrClosed { Merged: true };
        if (state.OpenPr is { } open && !(ev is PrClosed c && c.Pr == open))
        {
            var (closed, merged, mergedBy) = await _gh.PrStatus(open);
            mainMoved |= closed && merged;
            if (closed)
            {
                (state, var caught) = Decide.Next(new PrClosed(open, merged, false, mergedBy ?? "a maintainer"), state);
                missed.AddRange(caught);
                missedPr = open;
            }
        }
        var (next, actions) = Decide.Next(ev, state);
        if (actions.Count > 0 || missed.Count > 0)
        {
            await _gh.EnsureLabels();
            var statusId = status is { } kept ? kept.Id : (await _gh.PostComment(e.Issue, StatusComment.Render(next, RegistryUrl))).Id;
            if (missed.Count > 0)
            {
                var caughtUp = state;
                await Execute(missed, caughtUp, e.Issue, statusId, missedPr, null, null);
                next.History = caughtUp.History;
            }
            await Execute(actions, next, e.Issue, statusId, next.OpenPr ?? e.Pr ?? state.OpenPr, request, ok);
            await _gh.EditComment(statusId, StatusComment.Render(next, RegistryUrl));
        }
        if (e.Event == "issues" && !actions.OfType<SetIssueTitle>().Any()) { await Retitle(next, e); }
        if (mainMoved) { await RebuildBehind(e.Issue); }
    }

    private async Task Retitle(BotState state, Incoming e)
    {
        if (Decide.Retitle(state, e.Title, RequestForm.RepoOf(e.Body)) is { } named) { await _gh.SetIssueTitle(e.Issue, named); }
    }

    private static string BranchOf(int issue, BotState s) => $"approval/{issue}-{s.PrCount}";

    // The request in an issue's first post, read and checked against main: the duplicate check
    // first, while the request holds no repository yet.
    private async Task<(Request? Request, Checked? Ok, IReadOnlyList<string> Problems, string Key, int? DuplicateOf)> Check(int issue, string author,
        string body, BotState state)
    {
        var (r, problems) = RequestForm.Parse(body);
        var key = Key(r, body);
        if (r == null) { return (null, null, problems, key, null); }
        var entries = Registry.Parse(PrBranch.MainRegistry(_registryDir)).Entries;
        // A request holds its repository once it passed; until then another request may hold it first.
        if (state.Repo == null)
        {
            var canonical = await _gh.CanonicalRepo(r.Repo);
            var issues = await _gh.Issues();
            // Who, among those who opened an earlier request for the repository, may request any repository.
            var named = issues.Where(i => i.Number < issue && RequestForm.RepoOf(i.Body) is { } x
                && (string.Equals(x, r.Repo, StringComparison.OrdinalIgnoreCase) || string.Equals(x, canonical, StringComparison.OrdinalIgnoreCase)));
            var privileged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var who in named.Select(i => i.Author).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (await _gh.MayRequestAny(who, _team)) { privileged.Add(who); }
            }
            if (Duplicates.Of(issue, r.Repo, canonical, issues, entries, privileged.Contains) is { } first) { return (r, null, problems, key, first); }
        }
        var anyOwner = await _gh.MayRequestAny(author, _team);
        var (ok, checkProblems) = await RequestCheck.Run(r, issue, author, anyOwner, state.Repo, entries, _gh);
        return (r, ok, checkProblems, key, null);
    }

    // Main moved past an issue's open pull request: its request, as the issue reads now, checked again.
    private async Task<(BotEvent Event, Request? Request, Checked? Ok)> Moved(int issue, BotState state, bool approvalLost)
    {
        var (author, body, _, _) = await _gh.Issue(issue);
        var read = await Check(issue, author, body, state);
        return (new MainMoved(author, read.Request, read.Ok, read.Problems, read.Key, approvalLost), read.Request, read.Ok);
    }

    // How many dropped events of one request a run replays.
    private const int MostReplays = 4;

    // GitHub keeps one waiting run per concurrency group, the newest, and cancels the one it
    // replaces, so events that come close together are dropped. Each run then compares every
    // request with what GitHub shows and replays what its status comment never saw: the last run
    // of a burst catches up on the whole burst.
    private async Task CatchUp()
    {
        IReadOnlyList<(int Pr, int Issue, string Branch)>? open = null;
        foreach (var issue in await _gh.Issues())
        {
            if (!issue.Body.Contains("### " + RequestForm.RepositoryField)) { continue; }
            if (!issue.Open && issue.Labels.Any(l => BotLabels.Final.Contains(l, StringComparer.OrdinalIgnoreCase))) { continue; }
            Incoming? last = null;
            for (var pass = 0; pass < MostReplays; pass++)
            {
                open ??= await _gh.OpenApprovalPrs();
                // The same event again means the last replay changed nothing: the request saw it after all.
                if (await Dropped(issue, open) is not { } missed || missed == last) { break; }
                await Handle(missed);
                last = missed;
                open = null;
            }
        }
    }

    // The event of the issue's request that its status comment never saw, or null when it saw them all.
    private async Task<Incoming?> Dropped(IssueSummary issue, IReadOnlyList<(int Pr, int Issue, string Branch)> open)
    {
        if (await _gh.StatusComment(issue.Number, _botLogin) is not { } status) { return issue.Open ? IssueEvent(issue, "opened", issue.Author) : null; }
        if (StatusComment.Read(status.Body) is not { } state || state.Final) { return null; }
        if (!issue.Open) { return IssueEvent(issue, "closed", (await _gh.Issue(issue.Number)).ClosedBy ?? ""); }
        if (state.OpenPr is { } pr && !open.Any(o => o.Pr == pr))
        {
            var (_, merged, mergedBy) = await _gh.PrStatus(pr);
            return new Incoming("pull_request", "closed", issue.Number, pr, mergedBy ?? "a maintainer", "", "", merged, mergedBy, false, null, 0, null, null);
        }
        if (Key(RequestForm.Parse(issue.Body).Request, issue.Body) != state.Key) { return IssueEvent(issue, "edited", issue.Author); }
        if (state.Phase == Phase.Pending && state.ApprovedBy == null && state.OpenPr is { } waiting
            && open.Any(o => o.Pr == waiting && o.Branch == BranchOf(issue.Number, state)))
        {
            return await DroppedReview(issue.Number, waiting);
        }
        return null;
    }

    // A reviewer's decision on the pull request's current commit: each reviewer's latest approval,
    // change request or dismissal counts, and a change request goes before an approval.
    private async Task<Incoming?> DroppedReview(int issue, int pr)
    {
        var (head, draft) = await _gh.PrHead(pr);
        var latest = (await _gh.Reviews(pr))
            .Where(r => r.Kind is "approved" or "changes_requested" or "dismissed" && r.By != _botLogin)
            .GroupBy(r => r.By, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Last())
            .Where(r => r.Commit == head && r.Kind != "dismissed");
        var decisions = new List<PrReview>();
        foreach (var r in latest)
        {
            if (await _gh.IsReviewer(r.By, _team)) { decisions.Add(r); }
        }
        var pick = decisions.LastOrDefault(r => r.Kind == "changes_requested") ?? decisions.LastOrDefault();
        return pick == null ? null
            : new Incoming("pull_request_review", "submitted", issue, pr, pick.By, "", pick.Body, false, null, draft, pick.Kind, pick.Id, pick.Url, pick.Commit);
    }

    private static Incoming IssueEvent(IssueSummary issue, string action, string sender) =>
        new("issues", action, issue.Number, null, sender, issue.Author, issue.Body, false, null, false, null, 0, null, null, issue.Title);

    // After a merge: every other request waiting for review whose branch main left behind is rebuilt
    // on main, so its review sees, and its approval merges, what main would get.
    private async Task RebuildBehind(int merged)
    {
        foreach (var (pr, issue, branch) in await _gh.OpenApprovalPrs())
        {
            if (issue == merged || PrBranch.IsOnMain(_registryDir, branch)) { continue; }
            if (await _gh.StatusComment(issue, _botLogin) is not { } status || StatusComment.Read(status.Body) is not { } state
                || state.Phase != Phase.Pending || state.OpenPr != pr || BranchOf(issue, state) != branch)
            {
                continue;
            }
            var (ev, request, ok) = await Moved(issue, state, approvalLost: false);
            var (next, actions) = Decide.Next(ev, state);
            if (actions.Count == 0) { continue; }
            await Execute(actions, next, issue, status.Id, pr, request, ok);
            await _gh.EditComment(status.Id, StatusComment.Render(next, RegistryUrl));
        }
    }

    // Carries out the actions in order on GitHub and the registry repository, recording history in next.
    private async Task Execute(IReadOnlyList<BotAction> actions, BotState next, int issue, long statusId, int? pr, Request? request, Checked? ok)
    {
        foreach (var action in actions)
        {
            switch (action)
            {
                case OpenPr open:
                    var branch = $"approval/{issue}-{open.Sequence}";
                    Build(branch, ok!, request!, issue);
                    var (number, _) = await _gh.CreatePr(PrText.Title(ok!, request!), branch, PrText.Body(ok!, request!, issue, Listed(ok!)));
                    next.OpenPr = pr = number;
                    // The new number is kept at once: a later failure must not open a second pull request.
                    await _gh.EditComment(statusId, StatusComment.Render(next, RegistryUrl));
                    await _gh.RequestTeamReview(number, _team);
                    break;
                case UpdatePr update:
                    Build($"approval/{issue}-{next.PrCount}", ok!, request!, issue);
                    await _gh.EditPr(update.Pr, PrText.Title(ok!, request!), PrText.Body(ok!, request!, issue, Listed(ok!)));
                    break;
                case MarkDraft d:
                    var (draftNode, isDraft, _) = await _gh.Pr(d.Pr);
                    if (!isDraft) { await _gh.MarkDraft(draftNode); }
                    break;
                case MarkReady ready:
                    var (readyNode, wasDraft, _) = await _gh.Pr(ready.Pr);
                    if (wasDraft) { await _gh.MarkReady(readyNode); }
                    break;
                case DisableAutoMerge off:
                    var (offNode, _, merging) = await _gh.Pr(off.Pr);
                    if (merging) { await _gh.DisableAutoMerge(offNode); }
                    break;
                case EnableAutoMerge on:
                    if (await _gh.MergeWhenReady(on.Pr, (await _gh.Pr(on.Pr)).NodeId, on.Head) == MergeResult.Stale)
                    {
                        await _gh.PostComment(on.Pr, "This approval is not applied: the pull request changed after the review. Review its current commit.");
                    }
                    break;
                case PrComment said:
                    await _gh.PostComment(said.Pr, said.Text);
                    break;
                case RequestReview rr:
                    await _gh.RequestTeamReview(rr.Pr, _team);
                    break;
                case ClosePr close:
                    await _gh.ClosePr(close.Pr);
                    break;
                case CloseIssue:
                    await _gh.CloseIssue(issue);
                    break;
                case LockIssue:
                    await _gh.Lock(issue);
                    break;
                case UnlockIssue:
                    await _gh.Unlock(issue);
                    break;
                case SetIssueLabels labels:
                    await _gh.SetBotLabels(issue, labels.Labels, BotLabels.Issue);
                    break;
                case SetIssueTitle title:
                    if ((await _gh.Issue(issue)).Title != title.Title) { await _gh.SetIssueTitle(issue, title.Title); }
                    break;
                case SetPrLabel label when pr is { } labelled:
                    await _gh.SetBotLabels(labelled, new[] { label.Label }, BotLabels.Pr);
                    break;
                case Note note:
                    string? url = null;
                    if (note.Comment != null) { url = (await _gh.PostComment(issue, note.Comment)).Url; }
                    var linked = note.LinkPr ? pr : null;
                    next.History.Add(new HistoryLine(_now().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), note.History, url,
                        linked, linked is { } n ? $"{RegistryUrl}/pull/{n}" : null, note.ReviewUrl));
                    break;
            }
        }
    }

    private void Build(string branch, Checked ok, Request r, int issue)
    {
        var json = RegistryEdit.Apply(PrBranch.MainRegistry(_registryDir), ok, r, issue);
        var message = ok.Kind switch
        {
            Change.Update => $"Update {ok.Id} {r.Version}",
            Change.Description => $"Describe {ok.Id}",
            _ => $"Approve {ok.Id} {r.Version}",
        };
        PrBranch.Build(_registryDir, branch, ok.Id, ok.Repo, r.Commit, json, message, _botLogin, _botEmail);
    }

    // The plugin as main lists it, or null for a new plugin.
    private RegistryEntry? Listed(Checked ok)
    {
        var entries = Registry.Parse(PrBranch.MainRegistry(_registryDir)).Entries;
        return entries.Any(x => x.Id == ok.Id) ? entries.First(x => x.Id == ok.Id) : null;
    }
}
