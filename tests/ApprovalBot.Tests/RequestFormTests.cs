using ProLeak.ApprovalBot;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class RequestFormTests
{
    internal const string Commit = "8b96e20f0c1d2e3f4a5b6c7d8e9f0a1b2c3d4e5f";

    // An issue body as GitHub writes an issue form's answers.
    internal static string Body(string repo = "LegionTD2-Modding/Unit-POV", string commit = Commit, string version = "0.3.0",
        string description = "See the game through the eyes of any unit.", string notes = "_No response_", bool checkedBoxes = true) =>
        $"### Repository\n\n{repo}\n\n### Commit\n\n{commit}\n\n### Version\n\n{version}\n\n### Description\n\n{description}\n\n" +
        $"### What this version changes\n\n{notes}\n\n### Checklist\n\n" +
        $"- [{(checkedBoxes ? "X" : " ")}] I have read the publishing guide\n- [{(checkedBoxes ? "X" : " ")}] The plugin sends nothing to the game's official servers\n";

    [Fact]
    public void AFormWithUrlsCaseAndNoResponseParses()
    {
        var (r, problems) = RequestForm.Parse(Body(repo: "https://github.com/LegionTD2-Modding/Unit-POV.git/  ", commit: Commit.ToUpperInvariant() + "  ",
            version: "v0.3.0"));
        Assert.Empty(problems);
        Assert.Equal("LegionTD2-Modding/Unit-POV", r!.Repo);
        Assert.Equal(Commit, r.Commit);
        Assert.Equal("0.3.0", r.Version.ToString());
        Assert.Equal("See the game through the eyes of any unit.", r.Description);
        Assert.Equal("", r.Notes);
    }

    [Fact]
    public void TheDescriptionIsPlainText()
    {
        var (r, problems) = RequestForm.Parse(Body(description: "See | the [game]: <b>@all</b>"));
        Assert.Empty(problems);
        Assert.Equal("See the game : b all /b", r!.Description);
    }

    [Fact]
    public void TheRepositoryIsReadAlone()
    {
        Assert.Equal("LegionTD2-Modding/Unit-POV", RequestForm.RepoOf(Body(repo: "https://github.com/LegionTD2-Modding/Unit-POV", commit: "x")));
        Assert.Null(RequestForm.RepoOf(Body(repo: "not a repo")));
        Assert.Null(RequestForm.RepoOf("How do I install a plugin?"));
    }

    [Fact]
    public void NotesKeepTheirLines()
    {
        var (r, _) = RequestForm.Parse(Body(notes: "Adds a free camera.\r\n\r\nFixes the zoom."));
        Assert.Equal("Adds a free camera.\n\nFixes the zoom.", r!.Notes);
    }

    [Fact]
    public void AShortHashIsRefused()
    {
        var (r, problems) = RequestForm.Parse(Body(commit: "8b96e20"));
        Assert.Null(r);
        Assert.Contains(problems, p => p.Contains("the full 40-character hash"));
    }

    [Theory]
    [InlineData("_No response_", "Repository")]
    [InlineData("not a repo", "Repository")]
    [InlineData("https://gitlab.com/a/b", "Repository")]
    public void ABadRepositoryIsRefused(string repo, string field)
    {
        var (r, problems) = RequestForm.Parse(Body(repo: repo));
        Assert.Null(r);
        Assert.Contains(problems, p => p.StartsWith(field, System.StringComparison.Ordinal));
    }

    [Fact]
    public void EveryMissingFieldIsNamed()
    {
        var (r, problems) = RequestForm.Parse("Hello, please add my plugin.");
        Assert.Null(r);
        Assert.Equal(new[] { "Repository", "Commit", "Version", "Description" }, System.Linq.Enumerable.Select(problems, p => p.Split(':')[0]));
    }

    [Fact]
    public void AVersionThatIsNoVersionAndAnUncheckedListAreRefused()
    {
        Assert.Contains(RequestForm.Parse(Body(version: "latest")).Problems, p => p.StartsWith("Version", System.StringComparison.Ordinal));
        Assert.Contains(RequestForm.Parse(Body(checkedBoxes: false)).Problems, p => p.StartsWith("Checklist", System.StringComparison.Ordinal));
    }

    [Fact]
    public void ADescriptionIsOneLineOfAtMost200Characters()
    {
        Assert.Contains(RequestForm.Parse(Body(description: new string('a', 201))).Problems, p => p.StartsWith("Description", System.StringComparison.Ordinal));
        Assert.Contains(RequestForm.Parse(Body(description: "one\ntwo")).Problems, p => p.StartsWith("Description", System.StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("kidev", "Unit-POV", "kidev.unit-pov")]
    [InlineData("kidev", "unit-tags", "kidev.unit-tags")]
    [InlineData("Some One!", "my__Plugin", "some-one.my-plugin")]
    [InlineData("A.B", ".x.", "a-b.x")]
    public void TheIdIsTheAuthorAndTheRepositoryName(string author, string repoName, string id) =>
        Assert.Equal(id, PluginId.From(author, repoName));

    [Fact]
    public void NotesAreAtMost2000Characters() =>
        Assert.Contains(RequestForm.Parse(Body(notes: new string('a', 2001))).Problems, p => p.StartsWith("What this version changes", System.StringComparison.Ordinal));
}
