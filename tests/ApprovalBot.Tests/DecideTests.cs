using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.ApprovalBot;
using ProLeak.Core.Manifest;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class DecideTests
{
    private const string Repo = "LegionTD2-Modding/Unit-POV";
    private static readonly string C030 = RequestFormTests.Commit;
    private static readonly string C040 = new('4', 40);

    private static Request Req(string version = "0.3.0", string commit = "", string notes = "") =>
        new(Repo, commit.Length > 0 ? commit : C030, SemVer.Parse(version), "See the game.", notes);

    private static Checked Ok(string version = "0.3.0", bool update = false, string notes = "First approved version.", Change? kind = null) =>
        new(Repo, "kidev.unit-pov", ManifestParser.Parse(RequestCheckTests.Yml(version), "kidev.unit-pov").Manifest!,
            kind ?? (update ? Change.Update : Change.NewPlugin), notes);

    private static Edited Edit(Request r, Checked? ok, params string[] problems) =>
        new Edited("kidev", r, ok, problems, Key: r.Repo + r.Commit + r.Version + r.Description + r.Notes, Force: false);

    private static T One<T>(IReadOnlyList<BotAction> actions) => Assert.Single(actions.OfType<T>());

    private static IReadOnlyList<string> Labels(IReadOnlyList<BotAction> actions) => One<SetIssueLabels>(actions).Labels;

    // A request whose PR is open and waiting for review.
    private static BotState Pending(bool listed = false)
    {
        var s = Decide.Next(Edit(Req(), Ok()), new BotState()).Next;
        s.OpenPr = 4;
        if (listed) { s.Listed = true; s.ListedVersion = "0.3.0"; s.Phase = Phase.Pending; }
        return s;
    }

    [Fact]
    public void AValidFirstRequestOpensAPrAndAsksTheReviewers()
    {
        var (s, actions) = Decide.Next(Edit(Req(), Ok()), new BotState());
        Assert.Equal(1, One<OpenPr>(actions).Sequence);
        Assert.Equal(new[] { BotLabels.Pending }, Labels(actions));
        Assert.Equal(BotLabels.NewPlugin, One<SetPrLabel>(actions).Label);
        var note = One<Note>(actions);
        Assert.NotNull(note.Comment);
        Assert.Equal("kidev requests approval for Unit view v0.3.0 (8b96e20): See the game.", note.History);
        Assert.True(note.LinkPr);
        Assert.Equal(Phase.Pending, s.Phase);
        Assert.Equal(1, s.PrCount);
        Assert.Equal("Plugin: Unit view (kidev.unit-pov)", One<SetIssueTitle>(actions).Title);
    }

    [Fact]
    public void AnEditWithAnOpenPrUpdatesIt()
    {
        var s = Pending();
        var (_, actions) = Decide.Next(Edit(Req(commit: C040), Ok()), s);
        Assert.Empty(actions.OfType<OpenPr>());
        Assert.Equal(4, One<UpdatePr>(actions).Pr);
        Assert.Equal(4, One<MarkReady>(actions).Pr);
        Assert.Equal(4, One<RequestReview>(actions).Pr);
        Assert.Null(One<Note>(actions).Comment);
    }

    [Fact]
    public void AnEditAfterAMergeOpensANewPr()
    {
        var s = Decide.Next(new PrClosed(4, Merged: true, ByBot: false, By: "reviewer"), Pending()).Next;
        var (next, actions) = Decide.Next(Edit(Req("0.4.0", C040, "Adds a free camera."), Ok("0.4.0", true, "Adds a free camera.")), s);
        Assert.Equal(2, One<OpenPr>(actions).Sequence);
        Assert.Equal(new[] { BotLabels.Approved, BotLabels.UpdatePending }, Labels(actions));
        Assert.Equal(BotLabels.PluginUpdate, One<SetPrLabel>(actions).Label);
        Assert.Equal("kidev requests approval for updating Unit view to v0.4.0 (4444444): Adds a free camera.", One<Note>(actions).History);
        Assert.Null(next.OpenPr);
    }

    [Fact]
    public void TheIssueIsNamedAfterItsRepositoryUntilItPassesThenAfterItsPlugin()
    {
        const string Named = "Plugin: Unit view (kidev.unit-pov)";
        const string Temporary = "Plugin: " + Repo + " (temporary title)";
        var failed = Decide.Next(Edit(Req(), null, "Commit: missing"), new BotState()).Next;
        Assert.Equal(Temporary, Decide.Retitle(new BotState(), "My plugin", Repo));
        Assert.Equal(Temporary, Decide.Retitle(failed, "My plugin", Repo));
        Assert.Null(Decide.Retitle(failed, Temporary, Repo));
        Assert.Null(Decide.Retitle(failed, "My plugin", null));
        Assert.Equal(Named, Decide.Retitle(Pending(), "My plugin", Repo));
        Assert.Equal(Named, Decide.Retitle(Pending(), "My plugin", null));
        Assert.Null(Decide.Retitle(Pending(), Named, Repo));
        var withdrawn = Decide.Next(new IssueClosed("kidev", ByAuthor: true, ByBot: false), Pending()).Next;
        Assert.Null(Decide.Retitle(withdrawn, "My plugin", Repo));
        Assert.Equal("Plugin: Unit view v0.3.0 (kidev.unit-pov)", Decide.Retitle(Listed(), Named, Repo));
    }

    [Fact]
    public void TheIssueTitleTakesTheVersionAndNameOfEachApprovedUpdateWhenItMerges()
    {
        var (listed, merged) = Decide.Next(new PrClosed(4, Merged: true, ByBot: false, By: "reviewer"), Pending());
        Assert.Equal("Plugin: Unit view v0.3.0 (kidev.unit-pov)", One<SetIssueTitle>(merged).Title);

        // The update renames the plugin by case only; the title keeps the approved name and version meanwhile.
        var yml = RequestCheckTests.Yml("0.4.0").Replace("name: Unit view", "name: Unit View");
        var renamed = new Checked(Repo, "kidev.unit-pov", ManifestParser.Parse(yml, "kidev.unit-pov").Manifest!, Change.Update, "Renames it.");
        var (pending, edited) = Decide.Next(Edit(Req("0.4.0", C040, "Renames it."), renamed), listed);
        Assert.Equal("Plugin: Unit view v0.3.0 (kidev.unit-pov)", One<SetIssueTitle>(edited).Title);
        Assert.Null(Decide.Retitle(pending, "Plugin: Unit view v0.3.0 (kidev.unit-pov)", Repo));
        pending.OpenPr = 5;
        var (changes, _) = Decide.Next(Review("changes_requested", pr: 5), pending);
        Assert.Equal("Plugin: Unit view v0.3.0 (kidev.unit-pov)", Decide.Retitle(changes, "x", Repo));

        var (updated, done) = Decide.Next(new PrClosed(5, Merged: true, ByBot: false, By: "reviewer"), pending);
        Assert.Equal("Plugin: Unit View v0.4.0 (kidev.unit-pov)", One<SetIssueTitle>(done).Title);
        Assert.Equal("Plugin Unit View (v0.4.0) approved by reviewer and added", One<Note>(done).History);
        Assert.Null(Decide.Retitle(updated, "Plugin: Unit View v0.4.0 (kidev.unit-pov)", Repo));
    }

    [Fact]
    public void AFailedRequestOpensNoPrAndSaysSo()
    {
        var (s, actions) = Decide.Next(Edit(Req(), null, "Commit: missing"), new BotState());
        Assert.Empty(actions.OfType<OpenPr>());
        Assert.Equal(new[] { BotLabels.Changes }, Labels(actions));
        var comment = One<Note>(actions).Comment!;
        Assert.Contains("Commit: missing", comment);
        Assert.Contains("No pull request is opened until the request passes", comment);
        Assert.Equal(Phase.Changes, s.Phase);
        Assert.Empty(actions.OfType<SetIssueTitle>());
    }

    [Fact]
    public void AFailedEditMakesTheOpenPrADraft()
    {
        var (_, actions) = Decide.Next(Edit(Req(commit: C040), null, "Commit: not in the repo"), Pending());
        Assert.Equal(4, One<MarkDraft>(actions).Pr);
        Assert.Empty(actions.OfType<ClosePr>());
        Assert.Contains("draft", One<Note>(actions).Comment!);
    }

    [Fact]
    public void OnlyAReviewerApprovingAReadyPrMerges()
    {
        var s = Pending();
        Assert.Empty(Decide.Next(Review("approved", isReviewer: false), s).Actions);
        Assert.Empty(Decide.Next(Review("approved", draft: true), s).Actions.OfType<EnableAutoMerge>());
        Assert.Empty(Decide.Next(Review("approved", pr: 9), s).Actions);
        Assert.Empty(Decide.Next(Review("commented"), s).Actions);
        var (next, actions) = Decide.Next(Review("approved"), s);
        Assert.Equal(new EnableAutoMerge(4, Head), One<EnableAutoMerge>(actions));
        Assert.Equal("reviewer", next.ApprovedBy);
    }

    private static Reviewed Review(string kind, bool isReviewer = true, bool draft = false, int pr = 4, string body = "Looks good.",
        IReadOnlyList<InlineComment>? inline = null) =>
        new(pr, "reviewer", isReviewer, kind, body, inline ?? Array.Empty<InlineComment>(), "https://github.com/x/pull/4#review-1", draft, Head);

    private static readonly string Head = new('e', 40);

    [Fact]
    public void AMergeLabelsApprovedAndAddsTheHistoryLine()
    {
        var s = Decide.Next(Review("approved"), Pending()).Next;
        var (next, actions) = Decide.Next(new PrClosed(4, Merged: true, ByBot: false, By: "reviewer"), s);
        Assert.Equal(new[] { BotLabels.Approved }, Labels(actions));
        var note = One<Note>(actions);
        Assert.Equal("Plugin Unit view (v0.3.0) approved by reviewer and added", note.History);
        Assert.True(note.LinkPr);
        Assert.NotNull(note.Comment);
        Assert.True(next.Listed);
        Assert.Equal("0.3.0", next.ListedVersion);
        Assert.Null(next.OpenPr);
        Assert.Equal(Phase.Approved, next.Phase);
    }

    [Fact]
    public void RequestedChangesAreRelayedFromTheReview()
    {
        var inline = new[] { new InlineComment("main.py", 12, "This reads the session ticket.") };
        var (s, actions) = Decide.Next(Review("changes_requested", body: "Two things first.\nSee below.", inline: inline), Pending());
        Assert.Empty(actions.OfType<ClosePr>());
        Assert.Equal(new[] { BotLabels.Changes }, Labels(actions));
        var note = One<Note>(actions);
        Assert.Contains("> Two things first.", note.Comment!);
        Assert.Contains("`main.py:12`", note.Comment!);
        Assert.Contains("> This reads the session ticket.", note.Comment!);
        Assert.Equal("Plugin approval denied, the maintainer requests changes first: Two things first.", note.History);
        Assert.Equal("https://github.com/x/pull/4#review-1", note.ReviewUrl);
        Assert.Equal(Phase.Changes, s.Phase);
        Assert.Equal(4, s.OpenPr);
    }

    [Fact]
    public void ClosingThePrUnapprovesClosesAndLocks()
    {
        var (s, actions) = Decide.Next(new PrClosed(4, Merged: false, ByBot: false, By: "reviewer"), Pending());
        Assert.Single(actions.OfType<CloseIssue>());
        Assert.Single(actions.OfType<LockIssue>());
        Assert.Equal(new[] { BotLabels.Unapproved }, Labels(actions));
        Assert.Equal("Plugin unapproved, decision is final", One<Note>(actions).History);
        Assert.Equal(Phase.Unapproved, s.Phase);
    }

    [Fact]
    public void AMaintainerClosingTheIssueUnapprovesClosesThePrAndLocks()
    {
        var (s, actions) = Decide.Next(new IssueClosed("reviewer", ByAuthor: false, ByBot: false), Pending());
        Assert.Equal(4, One<ClosePr>(actions).Pr);
        Assert.Single(actions.OfType<LockIssue>());
        Assert.Empty(actions.OfType<CloseIssue>());
        Assert.Equal(new[] { BotLabels.Unapproved }, Labels(actions));
        Assert.Equal(Phase.Unapproved, s.Phase);
    }

    [Fact]
    public void TheAuthorClosingWithdrawsWithoutLocking()
    {
        var (s, actions) = Decide.Next(new IssueClosed("kidev", ByAuthor: true, ByBot: false), Pending());
        Assert.Equal(4, One<ClosePr>(actions).Pr);
        Assert.Empty(actions.OfType<LockIssue>());
        Assert.Equal(new[] { BotLabels.Withdrawn }, Labels(actions));
        Assert.Equal("Request withdrawn by the author", One<Note>(actions).History);
        Assert.Equal(Phase.Withdrawn, s.Phase);
    }

    [Fact]
    public void AWithdrawnListedPluginKeepsItsApprovedLabel()
    {
        var (_, actions) = Decide.Next(new IssueClosed("kidev", ByAuthor: true, ByBot: false), Pending(listed: true));
        Assert.Equal(new[] { BotLabels.Approved, BotLabels.Withdrawn }, Labels(actions));
    }

    [Fact]
    public void TheBotsOwnCloseChangesNothing()
    {
        Assert.Empty(Decide.Next(new PrClosed(4, Merged: false, ByBot: true, By: "bot"), Pending()).Actions);
        Assert.Empty(Decide.Next(new IssueClosed("bot", ByAuthor: false, ByBot: true), Pending()).Actions);
        Assert.Empty(Decide.Next(new PrClosed(9, Merged: false, ByBot: false, By: "x"), Pending()).Actions);
    }

    [Fact]
    public void AnEditThatChangesNoFieldIsIgnored()
    {
        var s = Pending();
        Assert.Empty(Decide.Next(Edit(Req(), Ok()), s).Actions);
        Assert.NotEmpty(Decide.Next(Edit(Req(), Ok()) with { Force = true }, s).Actions);
    }

    [Fact]
    public void EditsAfterUnapprovedOrWithdrawnAreIgnored()
    {
        var unapproved = Decide.Next(new PrClosed(4, Merged: false, ByBot: false, By: "reviewer"), Pending()).Next;
        Assert.Empty(Decide.Next(Edit(Req(commit: C040), Ok()), unapproved).Actions);
        var withdrawn = Decide.Next(new IssueClosed("kidev", ByAuthor: true, ByBot: false), Pending()).Next;
        Assert.Empty(Decide.Next(Edit(Req(commit: C040), Ok()), withdrawn).Actions);
    }

    [Fact]
    public void AReopenRunsTheChecksAgain()
    {
        var unapproved = Decide.Next(new PrClosed(4, Merged: false, ByBot: false, By: "reviewer"), Pending()).Next;
        var (s, actions) = Decide.Next(new Reopened("kidev", Req(), Ok(), Array.Empty<string>(), "key"), unapproved);
        Assert.Single(actions.OfType<UnlockIssue>());
        Assert.Equal(2, One<OpenPr>(actions).Sequence);
        Assert.Equal(Phase.Pending, s.Phase);
    }

    [Fact]
    public void QuotedTextCannotMentionOrInjectMarkup()
    {
        var block = Quote.Block("Ping @kidev and @org/team\n<img src=x onerror=alert(1)>\n```\n</details>");
        Assert.DoesNotContain("<", block);
        Assert.Contains("`@kidev`", block);
        Assert.Contains("`@org/team`", block);
        Assert.All(block.Split('\n'), line => Assert.StartsWith(">", line));
        var inline = Quote.Inline("a\nb @x <b> [y](javascript:z)");
        Assert.DoesNotContain("\n", inline);
        Assert.DoesNotContain("<", inline);
        Assert.Contains("`@x`", inline);
        Assert.DoesNotContain("](", inline);
    }

    [Fact]
    public void TheAuthorsTextIsQuotedInTheHistory()
    {
        var (_, actions) = Decide.Next(Edit(Req() with { Description = "Hi @everyone <b>" }, Ok()), new BotState());
        var history = One<Note>(actions).History;
        Assert.Contains("`@everyone`", history);
        Assert.DoesNotContain("<", history);
    }

    [Fact]
    public void AnEditOfAnApprovedPrStopsItsAutoMergeBeforeTheNewCommitLands()
    {
        var approved = Decide.Next(Review("approved"), Pending()).Next;
        var (_, actions) = Decide.Next(Edit(Req(commit: C040), Ok()), approved);
        var order = actions.Select(a => a.GetType().Name).ToList();
        Assert.True(order.IndexOf(nameof(DisableAutoMerge)) >= 0 && order.IndexOf(nameof(DisableAutoMerge)) < order.IndexOf(nameof(UpdatePr)));
        var (_, failed) = Decide.Next(Edit(Req(commit: C040), null, "Commit: not in the repo"), approved);
        Assert.Equal(4, One<DisableAutoMerge>(failed).Pr);
        Assert.Null(Decide.Next(Edit(Req(commit: C040), Ok()), approved).Next.ApprovedBy);
    }

    [Fact]
    public void RequestedChangesStopAnAutoMergeAnEarlierApprovalStarted()
    {
        var approved = Decide.Next(Review("approved"), Pending()).Next;
        Assert.Equal(4, One<DisableAutoMerge>(Decide.Next(Review("changes_requested"), approved).Actions).Pr);
    }

    [Fact]
    public void PlainTextKeepsOnlyLettersDigitsAndPunctuation()
    {
        Assert.Equal("Unit view", Quote.Plain("Unit | view"));
        Assert.Equal("Shows DPS : per wave (beta), 50% faster!", Quote.Plain("Shows *DPS*: per wave (beta), 50% faster!"));
        var plain = Quote.Plain("a [x]: <b> @all #5 `c` _e_ ~f~ \\ | {g}\nh");
        foreach (var c in "[]<>@#`_~\\|{}\n") { Assert.DoesNotContain(c, plain); }
    }

    [Fact]
    public void AQuoteCannotDefineAReferenceLink()
    {
        var block = Quote.Block("See [the docs][1].\n[1]: https://example.com/evil\n  [docs]:https://example.com/evil");
        Assert.DoesNotContain("]:", block);
        Assert.DoesNotContain("]:", Quote.Inline("[1]: https://example.com/evil"));
    }

    [Fact]
    public void IssueReferencesCannotCloseOtherRequests()
    {
        var block = Quote.Block("Fixes #5 and closes LegionTD2-Modding/x#6, resolves GH-7");
        Assert.Contains("`#5`", block);
        Assert.Contains("`LegionTD2-Modding/x#6`", block);
        Assert.Contains("`GH-7`", block);
        Assert.Contains("`#5`", Quote.Inline("fixes #5"));
    }

    [Fact]
    public void TheApprovedCommentShowsThePluginsNameAsPlainText()
    {
        var s = Pending();
        s.PendingName = "@org/reviewers <b>";
        var comment = One<Note>(Decide.Next(new PrClosed(4, Merged: true, ByBot: false, By: "reviewer"), s).Actions).Comment!;
        Assert.Contains("Approved: org/reviewers b v0.3.0", comment);
    }

    [Fact]
    public void AHistoryLineKeepsTheFirstLineOfLongNotes()
    {
        var notes = "Adds a free camera.\n\n" + new string('x', 3000);
        var listed = Decide.Next(new PrClosed(4, Merged: true, ByBot: false, By: "reviewer"), Pending()).Next;
        var history = One<Note>(Decide.Next(Edit(Req("0.4.0", C040, notes), Ok("0.4.0", true, notes)), listed).Actions).History;
        Assert.EndsWith(": Adds a free camera.", history);
        var long_ = new string('y', 500);
        var h2 = One<Note>(Decide.Next(Edit(Req("0.4.0", C040, long_), Ok("0.4.0", true, long_)), listed).Actions).History;
        Assert.True(h2.Length < 400, h2.Length.ToString());
    }

    // A listed plugin with nothing pending.
    private static BotState Listed() => Decide.Next(new PrClosed(4, Merged: true, ByBot: false, By: "reviewer"), Pending()).Next;

    [Fact]
    public void ADescriptionChangeIsFlaggedAsSuchAndKeepsTheVersion()
    {
        var edit = Edit(Req() with { Description = "See it all." }, Ok(kind: Change.Description));
        var (s, actions) = Decide.Next(edit, Listed());
        Assert.Equal(2, One<OpenPr>(actions).Sequence);
        Assert.Equal(BotLabels.DescriptionChange, One<SetPrLabel>(actions).Label);
        Assert.Equal(new[] { BotLabels.Approved, BotLabels.UpdatePending }, Labels(actions));
        Assert.Equal("kidev requests a description change for Unit view: See it all.", One<Note>(actions).History);
        s.OpenPr = 5;
        var (merged, done) = Decide.Next(new PrClosed(5, Merged: true, ByBot: false, By: "reviewer"), s);
        Assert.Equal("Description of Unit view approved by reviewer and changed", One<Note>(done).History);
        Assert.Equal("0.3.0", merged.ListedVersion);
    }

    [Fact]
    public void ARequestBackToTheListingClosesThePendingChange()
    {
        var s = Listed();
        s.OpenPr = 5;
        s.Phase = Phase.Changes;
        var (next, actions) = Decide.Next(Edit(Req() with { Notes = "typo" }, Ok(kind: Change.Unchanged)), s);
        Assert.Equal(5, One<ClosePr>(actions).Pr);
        Assert.Equal(5, One<DisableAutoMerge>(actions).Pr);
        Assert.Equal(new[] { BotLabels.Approved }, Labels(actions));
        Assert.Equal(Phase.Approved, next.Phase);
        Assert.Null(next.OpenPr);
        Assert.Empty(Decide.Next(Edit(Req() with { Notes = "typo" }, Ok(kind: Change.Unchanged)), Listed()).Actions);
    }

    [Fact]
    public void ADuplicateRequestIsClosedAndPointsToTheFirst()
    {
        var (s, actions) = Decide.Next(Edit(Req(), null, "ignored") with { DuplicateOf = 3 }, new BotState());
        Assert.Single(actions.OfType<CloseIssue>());
        Assert.Empty(actions.OfType<OpenPr>());
        Assert.Empty(actions.OfType<LockIssue>());
        Assert.Equal(new[] { BotLabels.Duplicate }, Labels(actions));
        var note = One<Note>(actions);
        Assert.Contains("#3", note.Comment!);
        Assert.Equal("Closed as a duplicate of #3", note.History);
        Assert.Equal((Phase.Duplicate, 3), (s.Phase, s.DuplicateOf));
        Assert.Empty(Decide.Next(Edit(Req(commit: C040), Ok()), s).Actions);
        Assert.Empty(Decide.Next(new IssueClosed("kidev", ByAuthor: true, ByBot: false), s).Actions);
        var (reopened, again) = Decide.Next(new Reopened("kidev", Req(), Ok(), Array.Empty<string>(), "key"), s);
        Assert.Equal(1, One<OpenPr>(again).Sequence);
        Assert.Equal(Phase.Pending, reopened.Phase);
    }

    [Fact]
    public void AnApprovalThatCannotApplySaysSoOnThePr()
    {
        var changes = Decide.Next(Review("changes_requested"), Pending()).Next;
        var (_, actions) = Decide.Next(Review("approved"), changes);
        Assert.Empty(actions.OfType<EnableAutoMerge>());
        var said = One<PrComment>(actions);
        Assert.Equal(4, said.Pr);
        Assert.Contains("not applied", said.Text);
        Assert.Equal(4, One<PrComment>(Decide.Next(Review("approved", draft: true), Pending()).Actions).Pr);
    }

    private static MainMoved Moved(BotState s, bool lost = false, Checked? ok = null, string? key = null) =>
        new("kidev", Req(), ok ?? Ok(), Array.Empty<string>(), key ?? s.Key!, lost);

    [Fact]
    public void APendingPrBehindMainIsRebuiltWithItsQueuedMergeStoppedFirst()
    {
        var s = Pending();
        var (next, actions) = Decide.Next(Moved(s), s);
        var order = actions.Select(a => a.GetType().Name).ToList();
        Assert.True(order.IndexOf(nameof(DisableAutoMerge)) >= 0 && order.IndexOf(nameof(DisableAutoMerge)) < order.IndexOf(nameof(UpdatePr)));
        Assert.Equal(4, One<UpdatePr>(actions).Pr);
        Assert.Empty(actions.OfType<PrComment>());
        Assert.Null(One<Note>(actions).Comment);
        Assert.Equal("Pull request rebuilt on the registry's updated main", One<Note>(actions).History);
        Assert.Equal(Phase.Pending, next.Phase);
    }

    [Fact]
    public void AnApprovalOfTheOldBuildIsAskedAgain()
    {
        var approved = Decide.Next(Review("approved"), Pending()).Next;
        var (next, actions) = Decide.Next(Moved(approved), approved);
        Assert.Null(next.ApprovedBy);
        Assert.Equal(4, One<RequestReview>(actions).Pr);
        Assert.Contains("approve again", One<PrComment>(actions).Text);
        Assert.Contains("approve again", One<PrComment>(Decide.Next(Moved(Pending(), lost: true), Pending()).Actions).Text);
    }

    [Fact]
    public void ARebuildThatNoLongerPassesMakesTheDraftAndTellsTheAuthor()
    {
        var s = Pending();
        var (next, actions) = Decide.Next(new MainMoved("kidev", Req(), null, new[] { "Commit: gone" }, s.Key!, false), s);
        Assert.Equal(4, One<MarkDraft>(actions).Pr);
        Assert.Contains("Commit: gone", One<Note>(actions).Comment!);
        Assert.Equal(Phase.Changes, next.Phase);
    }

    [Fact]
    public void OnlyAPendingPrIsRebuilt()
    {
        var changes = Decide.Next(Review("changes_requested"), Pending()).Next;
        Assert.Empty(Decide.Next(Moved(changes), changes).Actions);
        var listed = Listed();
        Assert.Empty(Decide.Next(Moved(listed), listed).Actions);
    }
}
