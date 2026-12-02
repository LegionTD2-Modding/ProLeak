using ProLeak.ApprovalBot;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class IncomingTests
{
    private const string Registry = "LegionTD2-Modding/ProLeakApprovedPlugins";

    private static string Pr(string head, string headRepo = Registry, string action = "closed", string merged = "false") =>
        "{\"action\": \"" + action + "\", \"sender\": {\"login\": \"rev\"}, \"pull_request\": {\"number\": 12, \"merged\": " + merged +
        ", \"draft\": false, \"head\": {\"ref\": \"" + head + "\", \"repo\": {\"full_name\": \"" + headRepo + "\"}}, \"merged_by\": null}}";

    [Fact]
    public void APrBranchNamesItsIssue()
    {
        var i = Incoming.Read("pull_request", Pr("approval/7-2"), Registry)!;
        Assert.Equal((7, 12, "closed", "rev", false), (i.Issue, i.Pr, i.Action, i.Sender, i.Merged));
    }

    [Theory]
    [InlineData("feature/x", Registry)]
    [InlineData("approval/7-2", "someone/fork")]
    [InlineData("approval/x-2", Registry)]
    public void APrFromAnotherBranchOrAForkIsIgnored(string head, string repo) => Assert.Null(Incoming.Read("pull_request", Pr(head, repo), Registry));

    [Fact]
    public void AnIssueEventGivesItsAuthorBodyAndTitle()
    {
        var json = "{\"action\": \"edited\", \"sender\": {\"login\": \"kidev\"}, \"issue\": {\"number\": 3, \"body\": \"### Repository\", " +
            "\"title\": \"Plugin approval request\", \"user\": {\"login\": \"kidev\"}}}";
        var i = Incoming.Read("issues", json, Registry)!;
        Assert.Null(i.Pr);
        Assert.Equal((3, "edited", "kidev", "kidev", "### Repository", "Plugin approval request"), (i.Issue, i.Action, i.Sender, i.Author, i.Body, i.Title));
    }

    [Fact]
    public void APullRequestShownAsAnIssueIsIgnored()
    {
        var json = "{\"action\": \"edited\", \"sender\": {\"login\": \"x\"}, \"issue\": {\"number\": 3, \"body\": \"\", \"user\": {\"login\": \"x\"}, \"pull_request\": {}}}";
        Assert.Null(Incoming.Read("issues", json, Registry));
    }

    [Fact]
    public void AReviewGivesItsKindAuthorAndCommit()
    {
        var json = "{\"action\": \"submitted\", \"sender\": {\"login\": \"rev\"}, \"review\": {\"id\": 99, \"state\": \"APPROVED\", \"body\": null, " +
            "\"html_url\": \"https://r\", \"commit_id\": \"" + new string('e', 40) + "\", \"user\": {\"login\": \"rev\"}}, " +
            "\"pull_request\": {\"number\": 12, \"draft\": true, \"merged\": false, \"head\": {\"ref\": \"approval/7-1\", \"repo\": {\"full_name\": \"" + Registry + "\"}}}}";
        var i = Incoming.Read("pull_request_review", json, Registry)!;
        Assert.Equal(("approved", 99L, "", "https://r", new string('e', 40), true), (i.ReviewKind, i.ReviewId, i.Body, i.ReviewUrl, i.ReviewCommit, i.Draft));
    }
}
