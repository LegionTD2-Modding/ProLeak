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
internal sealed record Edited(string Author, Request? Request, Checked? Ok, IReadOnlyList<string> Problems, string Key, bool Force) : BotEvent;

/// <summary>The issue was reopened; the request is read and checked again.</summary>
internal sealed record Reopened(string Author, Request? Request, Checked? Ok, IReadOnlyList<string> Problems, string Key) : BotEvent;

internal sealed record IssueClosed(string By, bool ByAuthor, bool ByBot) : BotEvent;

internal sealed record InlineComment(string Path, int Line, string Text);

/// <summary>
/// A review was submitted on pull request <c>Pr</c> at commit <c>Head</c>; <c>Kind</c> is approved,
/// changes_requested or commented.
/// </summary>
internal sealed record Reviewed(int Pr, string By, bool IsReviewer, string Kind, string Body, IReadOnlyList<InlineComment> Inline, string Url,
    bool PrIsDraft, string Head) : BotEvent;

internal sealed record PrClosed(int Pr, bool Merged, bool ByBot, string By) : BotEvent;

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

internal sealed record CloseIssue : BotAction;

internal sealed record LockIssue : BotAction;

internal sealed record UnlockIssue : BotAction;

/// <summary>The issue's bot labels become exactly these.</summary>
internal sealed record SetIssueLabels(IReadOnlyList<string> Labels) : BotAction;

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
        _ => (s, Array.Empty<BotAction>()),
    };

    private static (BotState, IReadOnlyList<BotAction>) None(BotState s) => (s, Array.Empty<BotAction>());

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
        var wasPending = s.Phase == Phase.Pending && s.OpenPr != null;
        if (ok.IsUpdate) { n.Listed = true; }
        n.Phase = Phase.Pending;
        n.Id = ok.Id;
        n.Name = ok.Manifest.Name;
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
        actions.Add(new SetPrLabel(ok.IsUpdate ? BotLabels.PluginUpdate : BotLabels.NewPlugin));
        actions.Add(new SetIssueLabels(n.Listed ? new[] { BotLabels.Approved, BotLabels.UpdatePending } : new[] { BotLabels.Pending }));
        var history = ok.IsUpdate
            ? $"{e.Author} requests approval for updating {Quote.Inline(ok.Manifest.Name)} to v{r.Version} ({Short(r.Commit)}): {Brief(ok.Notes)}"
            : $"{e.Author} requests approval for {Quote.Inline(ok.Manifest.Name)} v{r.Version} ({Short(r.Commit)}): {Brief(r.Description)}";
        var comment = wasPending ? null
            : ok.IsUpdate
                ? $"The update to v{r.Version} passed every check and waits for a maintainer's review. {EditHint}"
                : $"Every check passed: the request waits for a maintainer's review. {EditHint}";
        actions.Add(new Note(comment, history, true));
        return (n, actions);
    }

    private static (BotState, IReadOnlyList<BotAction>) Reopen(Reopened e, BotState s)
    {
        var edit = new Edited(e.Author, e.Request, e.Ok, e.Problems, e.Key, Force: true);
        if (!s.Final) { return Edit(edit, s); }
        var n = s.Copy();
        var unlocked = n.Phase == Phase.Unapproved;
        n.Phase = n.Listed ? Phase.Approved : Phase.New;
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

    private static (BotState, IReadOnlyList<BotAction>) ClosePr(PrClosed c, BotState s)
    {
        if (s.Final || c.Pr != s.OpenPr || (c.ByBot && !c.Merged)) { return None(s); }
        var n = s.Copy();
        if (c.Merged)
        {
            n.Listed = true;
            n.ListedVersion = n.PendingVersion;
            n.Phase = Phase.Approved;
            n.OpenPr = null;
            return (n, new BotAction[]
            {
                new SetIssueLabels(new[] { BotLabels.Approved }),
                new Note($"Approved: {Quote.Inline(n.Name ?? n.Id ?? "")} v{n.ListedVersion} is in the registry. Players can install it from the Mods menu, and installed copies " +
                    "update at their next game start. To publish an update, edit the first post of this issue with the new commit, its version " +
                    "and what it changes.",
                    $"Plugin {Quote.Inline(n.Name ?? n.Id ?? "")} (v{n.ListedVersion}) approved by {n.ApprovedBy ?? c.By} and added", true),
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
