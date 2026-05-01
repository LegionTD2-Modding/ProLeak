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
    private static string Key(Request? r, string body) =>
        r == null ? "body:" + body.Trim() : string.Join("\n", r.Repo, r.Commit, r.Version, r.Description, r.Notes);

    public async Task Run(string eventName, string payload)
    {
        if (Incoming.Read(eventName, payload, _registryRepo) is not { } e || e.Issue <= 0) { return; }
        var comments = await _gh.Comments(e.Issue);
        var status = comments.FirstOrDefault(c => c.User == _botLogin && c.Body.StartsWith(StatusComment.Marker, StringComparison.Ordinal));
        var state = status.Body == null ? null : StatusComment.Read(status.Body);
        if (state == null && (e.Event != "issues" || !e.Body.Contains("### " + RequestForm.RepositoryField))) { return; }
        state ??= new BotState();

        Request? request = null;
        Checked? ok = null;
        BotEvent? ev = null;
        switch (e.Event, e.Action)
        {
            case ("issues", "opened" or "edited" or "reopened"):
                var (r, problems) = RequestForm.Parse(e.Body);
                var key = Key(r, e.Body);
                var force = e.Action != "edited";
                if (!force && key == state.Key) { return; }
                if (r != null)
                {
                    var (passed, checkProblems) = await RequestCheck.Run(r, e.Issue, Registry.Parse(PrBranch.MainRegistry(_registryDir)).Entries, _gh);
                    (ok, problems) = (passed, checkProblems);
                }
                request = r;
                ev = e.Action == "reopened"
                    ? new Reopened(e.Author, r, ok, problems, key)
                    : new Edited(e.Author, r, ok, problems, key, force);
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
                var inline = e.ReviewKind == "changes_requested" ? await _gh.ReviewComments(e.Pr!.Value, e.ReviewId) : Array.Empty<InlineComment>();
                ev = new Reviewed(e.Pr!.Value, by, reviewer, e.ReviewKind ?? "", e.Body, inline, e.ReviewUrl ?? "", e.Draft, e.ReviewCommit ?? "");
                break;
        }
        if (ev == null) { return; }

        // A merge or close of the open pull request whose event never ran (a busy queue drops waiting
        // runs) is applied first, so the incoming event meets the request as it really is.
        var missed = new List<BotAction>();
        int? missedPr = null;
        if (state.OpenPr is { } open && !(ev is PrClosed c && c.Pr == open))
        {
            var (closed, merged, mergedBy) = await _gh.PrStatus(open);
            if (closed)
            {
                (state, var caught) = Decide.Next(new PrClosed(open, merged, false, mergedBy ?? "a maintainer"), state);
                missed.AddRange(caught);
                missedPr = open;
            }
        }
        var (next, actions) = Decide.Next(ev, state);
        if (actions.Count == 0 && missed.Count == 0) { return; }

        await _gh.EnsureLabels();
        var statusId = status.Body != null ? status.Id : (await _gh.PostComment(e.Issue, StatusComment.Render(next, RegistryUrl))).Id;
        if (missed.Count > 0)
        {
            var caughtUp = state;
            await Execute(missed, caughtUp, e, statusId, missedPr, null, null);
            next.History = caughtUp.History;
        }
        await Execute(actions, next, e, statusId, next.OpenPr ?? e.Pr ?? state.OpenPr, request, ok);
        await _gh.EditComment(statusId, StatusComment.Render(next, RegistryUrl));
    }

    // Carries out the actions in order on GitHub and the registry repository, recording history in next.
    private async Task Execute(IReadOnlyList<BotAction> actions, BotState next, Incoming e, long statusId, int? pr, Request? request, Checked? ok)
    {
        foreach (var action in actions)
        {
            switch (action)
            {
                case OpenPr open:
                    var branch = $"approval/{e.Issue}-{open.Sequence}";
                    Build(branch, ok!, request!, e.Issue);
                    var (number, _) = await _gh.CreatePr(PrText.Title(ok!, request!), branch, PrText.Body(ok!, request!, e.Issue, PreviousCommit(ok!)));
                    next.OpenPr = pr = number;
                    // The new number is kept at once: a later failure must not open a second pull request.
                    await _gh.EditComment(statusId, StatusComment.Render(next, RegistryUrl));
                    await _gh.RequestTeamReview(number, _team);
                    break;
                case UpdatePr update:
                    Build($"approval/{e.Issue}-{next.PrCount}", ok!, request!, e.Issue);
                    await _gh.EditPr(update.Pr, PrText.Title(ok!, request!), PrText.Body(ok!, request!, e.Issue, PreviousCommit(ok!)));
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
                    await _gh.MergeWhenReady(on.Pr, (await _gh.Pr(on.Pr)).NodeId, on.Head);
                    break;
                case RequestReview rr:
                    await _gh.RequestTeamReview(rr.Pr, _team);
                    break;
                case ClosePr close:
                    await _gh.ClosePr(close.Pr);
                    break;
                case CloseIssue:
                    await _gh.CloseIssue(e.Issue);
                    break;
                case LockIssue:
                    await _gh.Lock(e.Issue);
                    break;
                case UnlockIssue:
                    await _gh.Unlock(e.Issue);
                    break;
                case SetIssueLabels labels:
                    await _gh.SetBotLabels(e.Issue, labels.Labels, BotLabels.Issue);
                    break;
                case SetPrLabel label when pr is { } labelled:
                    await _gh.SetBotLabels(labelled, new[] { label.Label }, BotLabels.Pr);
                    break;
                case Note note:
                    string? url = null;
                    if (note.Comment != null) { url = (await _gh.PostComment(e.Issue, note.Comment)).Url; }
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
        PrBranch.Build(_registryDir, branch, ok.Id, ok.Repo, r.Commit, json, $"{(ok.IsUpdate ? "Update" : "Approve")} {ok.Id} {r.Version}",
            _botLogin, _botEmail);
    }

    private string? PreviousCommit(Checked ok) =>
        ok.IsUpdate ? Registry.Parse(PrBranch.MainRegistry(_registryDir)).Entries.Where(x => x.Id == ok.Id).Select(x => x.Latest.Commit).FirstOrDefault() : null;
}
