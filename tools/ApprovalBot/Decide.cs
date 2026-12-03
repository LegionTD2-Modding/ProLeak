using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.ApprovalBot;

/// <summary>Something that happened to a request: on its issue or on one of its pull requests.</summary>
internal abstract record BotEvent;

/// <summary>
/// The issue was opened, or its first post edited: the request read from it (null when the form
/// could not be read), the checks' result, and the fields' key. <c>Force</c> reads it even unchanged.
/// <c>DuplicateOf</c> is the earlier request that already holds the repository.
/// </summary>
internal sealed record Edited(string Author, Request? Request, Checked? Ok, IReadOnlyList<string> Problems, string Key, bool Force,
    int? DuplicateOf = null) : BotEvent;

/// <summary>The issue was reopened; the request is read and checked again.</summary>
internal sealed record Reopened(string Author, Request? Request, Checked? Ok, IReadOnlyList<string> Problems, string Key,
    int? DuplicateOf = null) : BotEvent;

internal sealed record IssueClosed(string By, bool ByAuthor, bool ByBot) : BotEvent;

internal sealed record InlineComment(string Path, int Line, string Text);

/// <summary>
/// A review was submitted on pull request <c>Pr</c> at commit <c>Head</c>; <c>Kind</c> is approved,
/// changes_requested or commented.
/// </summary>
internal sealed record Reviewed(int Pr, string By, bool IsReviewer, string Kind, string Body, IReadOnlyList<InlineComment> Inline, string Url,
    bool PrIsDraft, string Head) : BotEvent;

internal sealed record PrClosed(int Pr, bool Merged, bool ByBot, string By) : BotEvent;

/// <summary>
/// The registry's main moved past the open pull request's branch (another plugin merged): the
/// request as its first post reads now, checked again against main. <c>ApprovalLost</c>: a
/// reviewer approved the branch built before.
/// </summary>
internal sealed record MainMoved(string Author, Request? Request, Checked? Ok, IReadOnlyList<string> Problems, string Key, bool ApprovalLost) : BotEvent;

/// <summary>Something the bot does on GitHub.</summary>
internal abstract record BotAction;

/// <summary>Opens the request's <c>Sequence</c>-th pull request and asks the Reviewers team.</summary>
internal sealed record OpenPr(int Sequence) : BotAction;

/// <summary>Rebuilds the open pull request's branch from the current request.</summary>
internal sealed record UpdatePr(int Pr) : BotAction;

internal sealed record MarkDraft(int Pr) : BotAction;

internal sealed record MarkReady(int Pr) : BotAction;

internal sealed record RequestReview(int Pr) : BotAction;

/// <summary>Merges the pull request at <c>Head</c>, the reviewed commit: at once, or once its checks pass.</summary>
internal sealed record EnableAutoMerge(int Pr, string Head) : BotAction;

/// <summary>Stops a pending auto-merge: the pull request is about to change, or is no longer approved.</summary>
internal sealed record DisableAutoMerge(int Pr) : BotAction;

internal sealed record ClosePr(int Pr) : BotAction;

/// <summary>A comment on the pull request, for its reviewers.</summary>
internal sealed record PrComment(int Pr, string Text) : BotAction;

internal sealed record CloseIssue : BotAction;

internal sealed record LockIssue : BotAction;

internal sealed record UnlockIssue : BotAction;

/// <summary>The issue's bot labels become exactly these.</summary>
internal sealed record SetIssueLabels(IReadOnlyList<string> Labels) : BotAction;

/// <summary>The issue's title becomes this.</summary>
internal sealed record SetIssueTitle(string Title) : BotAction;

/// <summary>The open pull request's bot label.</summary>
internal sealed record SetPrLabel(string Label) : BotAction;

/// <summary>
/// A history line, and a comment to the author first when <c>Comment</c> is set. The line links
/// to that comment, to the review, and to the pull request when <c>LinkPr</c>.
/// </summary>
internal sealed record Note(string? Comment, string History, bool LinkPr, string? ReviewUrl = null) : BotAction;

/// <summary>What the bot does for each event. Pure: the state comes in, the next state and the actions go out.</summary>
internal static class Decide
{
    private const string EditHint = "Edit the first post of this issue to change the request.";

    public static (BotState Next, IReadOnlyList<BotAction> Actions) Next(BotEvent e, BotState s) => e switch
    {
        Edited ed => Edit(ed, s),
        Reopened r => Reopen(r, s),
        Reviewed r => Review(r, s),
        PrClosed c => ClosePr(c, s),
        IssueClosed c => CloseIssue(c, s),
        MainMoved m => Rebuild(m, s),
        _ => (s, Array.Empty<BotAction>()),
    };

    private static (BotState, IReadOnlyList<BotAction>) None(BotState s) => (s, Array.Empty<BotAction>());

    /// <summary>
    /// The title the issue takes when it reads <paramref name="title"/>, while the request lasts: after the
    /// plugin and its approved version once listed, after the plugin alone once the request passed, until
    /// then after <paramref name="repo"/>, the repository the request names. Null when the title stays.
    /// </summary>
    public static string? Retitle(BotState s, string title, string? repo)
    {
        if (s.Final) { return null; }
        var named = Title(s) ?? (repo is { } r ? PrText.TemporaryIssueTitle(r) : null);
        return named == title ? null : named;
    }

    // The issue's title after the plugin, or null until the request passed.
    private static string? Title(BotState s) => s.Id is { } id ? PrText.IssueTitle(s.Name, id, s.Listed ? s.ListedVersion : null) : null;

    private static IReadOnlyList<string> With(bool listed, string label) => listed ? new[] { BotLabels.Approved, label } : new[] { label };

    private static string Short(string sha) => sha.Substring(0, 7);

    private const int MostHistoryChars = 200;

    // Author text in a history line: its first line, cut short, so the status comment stays small.
    private static string Brief(string text)
    {
        var line = Quote.Inline(text.Replace("\r\n", "\n").Split('\n')[0]);
        return line.Length <= MostHistoryChars ? line : line.Substring(0, MostHistoryChars) + "...";
    }

    private static (BotState, IReadOnlyList<BotAction>) Edit(Edited e, BotState s)
    {
        if (s.Final || (!e.Force && e.Key == s.Key)) { return None(s); }
        var n = s.Copy();
        n.Key = e.Key;
        var actions = new List<BotAction>();
        if (e.DuplicateOf is { } first)
        {
            n.Phase = Phase.Duplicate;
            n.DuplicateOf = first;
            if (n.OpenPr is { } open)
            {
                actions.Add(new DisableAutoMerge(open));
                actions.Add(new ClosePr(open));
                n.OpenPr = null;
            }
            actions.Add(new SetIssueLabels(new[] { BotLabels.Duplicate }));
            actions.Add(new Note($"This plugin's repository already has a request: #{first}. Each plugin keeps one request for its whole life, " +
                $"so this issue is closed. Continue in #{first}; if its author withdrew it, they can reopen it.",
                $"Closed as a duplicate of #{first}", false));
            actions.Add(new CloseIssue());
            return (n, actions);
        }
        if (e.Ok is not { } ok || e.Request is not { } r)
        {
            n.Phase = Phase.Changes;
            if (n.OpenPr is { } draft)
            {
                actions.Add(new DisableAutoMerge(draft));
                actions.Add(new MarkDraft(draft));
            }
            n.ApprovedBy = null;
            actions.Add(new SetIssueLabels(With(n.Listed, BotLabels.Changes)));
            var list = string.Join("\n", e.Problems.Select(p => "- " + Quote.Inline(p)));
            var next = n.OpenPr != null
                ? "The pull request is a draft until the request passes."
                : "No pull request is opened until the request passes.";
            actions.Add(new Note($"This request cannot go to review yet:\n\n{list}\n\n{next} {EditHint}",
                $"The request cannot go to review yet: {e.Problems.Count} problem(s) to fix", n.OpenPr != null));
            return (n, actions);
        }
        if (ok.Kind == Change.Unchanged) { return BackToListing(n, actions); }
        var wasPending = s.Phase == Phase.Pending && s.OpenPr != null;
        if (ok.Kind != Change.NewPlugin) { n.Listed = true; }
        n.Phase = Phase.Pending;
        n.PendingChange = ok.Kind;
        n.Id = ok.Id;
        n.PendingName = ok.Manifest.Name;
        // A listed plugin keeps its approved name until the change merges.
        if (!n.Listed || n.Name == null) { n.Name = ok.Manifest.Name; }
        n.Repo = ok.Repo;
        n.PendingVersion = r.Version.ToString();
        n.ApprovedBy = null;
        if (n.OpenPr is { } pr)
        {
            // An approval covered the commit reviewed, not the one this edit brings.
            actions.Add(new DisableAutoMerge(pr));
            actions.Add(new UpdatePr(pr));
            actions.Add(new MarkReady(pr));
            actions.Add(new RequestReview(pr));
        }
        else
        {
            n.PrCount++;
            actions.Add(new OpenPr(n.PrCount));
        }
        actions.Add(new SetPrLabel(ok.Kind switch
        {
            Change.Update => BotLabels.PluginUpdate,
            Change.Description => BotLabels.DescriptionChange,
            _ => BotLabels.NewPlugin,
        }));
        actions.Add(new SetIssueLabels(n.Listed ? new[] { BotLabels.Approved, BotLabels.UpdatePending } : new[] { BotLabels.Pending }));
        actions.Add(new SetIssueTitle(Title(n)!));
        var name = Quote.Name(ok.Manifest.Name, ok.Id);
        var history = ok.Kind switch
        {
            Change.Update => $"{e.Author} requests approval for updating {name} to v{r.Version} ({Short(r.Commit)}): {Brief(ok.Notes)}",
            Change.Description => $"{e.Author} requests a description change for {name}: {Brief(r.Description)}",
            _ => $"{e.Author} requests approval for {name} v{r.Version} ({Short(r.Commit)}): {Brief(r.Description)}",
        };
        var comment = wasPending ? null : ok.Kind switch
        {
            Change.Update => $"The update to v{r.Version} passed every check and waits for a maintainer's review. {EditHint}",
            Change.Description => $"The new description waits for a maintainer's review. {EditHint}",
            _ => $"Every check passed: the request waits for a maintainer's review. {EditHint}",
        };
        actions.Add(new Note(comment, history, true));
        return (n, actions);
    }

    // The request matches the listed plugin again: a pending change is dropped, and nothing else happens.
    private static (BotState, IReadOnlyList<BotAction>) BackToListing(BotState n, List<BotAction> actions)
    {
        var wasChanging = n.Phase is Phase.Pending or Phase.Changes;
        n.Phase = Phase.Approved;
        n.PendingVersion = n.ListedVersion;
        n.PendingName = n.Name;
        n.PendingChange = null;
        n.ApprovedBy = null;
        if (!wasChanging) { return (n, actions); }
        var hadPr = n.OpenPr != null;
        if (n.OpenPr is { } pr)
        {
            actions.Add(new DisableAutoMerge(pr));
            actions.Add(new ClosePr(pr));
        }
        actions.Add(new SetIssueLabels(new[] { BotLabels.Approved }));
        actions.Add(new Note(hadPr ? "The request matches the listed version again: the bot dropped the pending change and closed its pull request." : null,
            "The request matches the listed version again: nothing to change", hadPr));
        n.OpenPr = null;
        return (n, actions);
    }

    private static (BotState, IReadOnlyList<BotAction>) Reopen(Reopened e, BotState s)
    {
        var edit = new Edited(e.Author, e.Request, e.Ok, e.Problems, e.Key, Force: true, e.DuplicateOf);
        if (!s.Final) { return Edit(edit, s); }
        var n = s.Copy();
        var unlocked = n.Phase == Phase.Unapproved;
        n.Phase = n.Listed ? Phase.Approved : Phase.New;
        n.DuplicateOf = null;
        var (next, actions) = Edit(edit, n);
        return (next, unlocked ? new BotAction[] { new UnlockIssue() }.Concat(actions).ToList() : actions);
    }

    private static (BotState, IReadOnlyList<BotAction>) Review(Reviewed r, BotState s)
    {
        if (s.Final || r.Pr != s.OpenPr || !r.IsReviewer) { return None(s); }
        var n = s.Copy();
        switch (r.Kind)
        {
            case "approved" when !r.PrIsDraft && s.Phase == Phase.Pending:
                n.ApprovedBy = r.By;
                return (n, new BotAction[] { new EnableAutoMerge(r.Pr, r.Head) });
            case "approved":
                return (s, new BotAction[]
                {
                    new PrComment(r.Pr, "This approval is not applied: the request waits for the author's changes, so this pull request can still change. " +
                        "Approve again once the bot marks it ready for review."),
                });
            case "changes_requested":
                n.Phase = Phase.Changes;
                n.ApprovedBy = null;
                var parts = new List<string> { "A maintainer asked for changes before approving:" };
                if (r.Body.Trim().Length > 0) { parts.Add(Quote.Block(r.Body)); }
                foreach (var c in r.Inline)
                {
                    parts.Add($"`{c.Path.Replace("`", "'")}:{c.Line}`");
                    parts.Add(Quote.Block(c.Text));
                }
                parts.Add("Once they are made, edit the first post of this issue with the new commit and version: the pull request follows it.");
                var summary = r.Body.Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
                return (n, new BotAction[]
                {
                    new DisableAutoMerge(r.Pr),
                    new SetIssueLabels(With(n.Listed, BotLabels.Changes)),
                    new Note(string.Join("\n\n", parts),
                        "Plugin approval denied, the maintainer requests changes first: " + (summary == null ? "see the review" : Brief(summary)), true, r.Url),
                });
            default:
                return None(s);
        }
    }

    // A pending pull request is rebuilt on main as it is now. An approval covered the commit it saw,
    // so it is asked again; a queued merge of the old commit stops before the branch changes.
    private static (BotState, IReadOnlyList<BotAction>) Rebuild(MainMoved m, BotState s)
    {
        if (s.Final || s.Phase != Phase.Pending || s.OpenPr is not { } pr) { return None(s); }
        var lost = m.ApprovalLost || s.ApprovedBy != null;
        BotState n;
        List<BotAction> actions;
        if (m.Key != s.Key || m.Ok == null)
        {
            // The first post changed since it was last read, or no longer passes: read as an edit.
            var (edited, editActions) = Edit(new Edited(m.Author, m.Request, m.Ok, m.Problems, m.Key, Force: true), s);
            (n, actions) = (edited, editActions.ToList());
        }
        else
        {
            n = s.Copy();
            n.ApprovedBy = null;
            actions = new List<BotAction> { new DisableAutoMerge(pr), new UpdatePr(pr) };
            if (lost) { actions.Add(new RequestReview(pr)); }
            actions.Add(new Note(null, "Pull request rebuilt on the registry's updated main", true));
        }
        if (lost && actions.OfType<UpdatePr>().Any())
        {
            actions.Add(new PrComment(pr, "Another plugin merged first, so this pull request was rebuilt on the registry's updated main. " +
                "An approval covers the commit it saw: review the new commit and approve again."));
        }
        return (n, actions);
    }

    private static (BotState, IReadOnlyList<BotAction>) ClosePr(PrClosed c, BotState s)
    {
        if (s.Final || c.Pr != s.OpenPr || (c.ByBot && !c.Merged)) { return None(s); }
        var n = s.Copy();
        if (c.Merged)
        {
            var described = n.PendingChange == Change.Description;
            n.Listed = true;
            n.ListedVersion = n.PendingVersion;
            n.Name = n.PendingName ?? n.Name;
            var name = Quote.Name(n.Name, n.Id ?? "");
            n.Phase = Phase.Approved;
            n.OpenPr = null;
            n.PendingChange = null;
            return (n, new BotAction[]
            {
                new SetIssueLabels(new[] { BotLabels.Approved }),
                new SetIssueTitle(PrText.IssueTitle(n.Name, n.Id ?? "", n.ListedVersion)),
                described
                    ? new Note($"Approved: the new description of {name} is in the registry.",
                        $"Description of {name} approved by {n.ApprovedBy ?? c.By} and changed", true)
                    : new Note($"Approved: {name} v{n.ListedVersion} is in the registry. Players can install it from the Mods menu, and installed copies " +
                        "update at their next game start. To publish an update, edit the first post of this issue with the new commit, its version " +
                        "and what it changes.",
                        $"Plugin {name} (v{n.ListedVersion}) approved by {n.ApprovedBy ?? c.By} and added", true),
            });
        }
        n.Phase = Phase.Unapproved;
        n.OpenPr = null;
        return (n, Unapprove(n, closeIssue: true));
    }

    private static IReadOnlyList<BotAction> Unapprove(BotState n, bool closeIssue)
    {
        var actions = new List<BotAction>
        {
            new SetIssueLabels(new[] { BotLabels.Unapproved }),
            new Note("A maintainer closed this request: it is not approved, and the decision is final.", "Plugin unapproved, decision is final", true),
        };
        if (closeIssue) { actions.Add(new CloseIssue()); }
        actions.Add(new LockIssue());
        return actions;
    }

    private static (BotState, IReadOnlyList<BotAction>) CloseIssue(IssueClosed c, BotState s)
    {
        if (s.Final || c.ByBot) { return None(s); }
        var n = s.Copy();
        var actions = new List<BotAction>();
        if (n.OpenPr is { } pr) { actions.Add(new ClosePr(pr)); }
        n.OpenPr = null;
        if (c.ByAuthor)
        {
            n.Phase = Phase.Withdrawn;
            actions.Add(new SetIssueLabels(With(n.Listed, BotLabels.Withdrawn)));
            actions.Add(new Note("Withdrawn. Reopen this issue to take the request up again.", "Request withdrawn by the author", s.OpenPr != null));
            return (n, actions);
        }
        n.Phase = Phase.Unapproved;
        actions.AddRange(Unapprove(n, closeIssue: false));
        return (n, actions);
    }
}
