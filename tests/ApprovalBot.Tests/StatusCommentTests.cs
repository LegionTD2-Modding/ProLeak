using System.Linq;
using ProLeak.ApprovalBot;
using ProLeak.Core.Distribution;
using ProLeak.Core.Manifest;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class StatusCommentTests
{
    private static BotState State()
    {
        var s = new BotState
        {
            Phase = Phase.Pending, Listed = true, ListedVersion = "0.3.0", OpenPr = 7, PrCount = 2, Key = "k --> <x>",
            Id = "kidev.unit-pov", Name = "Unit view", PendingName = "Unit View", Repo = "LegionTD2-Modding/Unit-POV", PendingVersion = "0.4.0", ApprovedBy = "reviewer",
            PendingChange = Change.Description, DuplicateOf = 2,
        };
        s.History.Add(new HistoryLine("2026-10-27", "kidev requests approval for Unit view v0.3.0 (8b96e20): See the game.", "https://c/1", 4, "https://p/4", null));
        s.History.Add(new HistoryLine("2026-11-03", "Plugin approval denied, the maintainer requests changes first: `@x` --> end", "https://c/2", 7, "https://p/7", "https://r/1"));
        return s;
    }

    [Fact]
    public void TheStatusCommentKeepsItsStateAndHistory()
    {
        var s = State();
        var text = StatusComment.Render(s, "https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins");
        Assert.StartsWith(StatusComment.Marker, text);
        var back = StatusComment.Read(text)!;
        Assert.Equal((s.Phase, s.Listed, s.ListedVersion, s.OpenPr, s.PrCount, s.Key, s.Id, s.Name, s.Repo, s.PendingVersion, s.ApprovedBy),
            (back.Phase, back.Listed, back.ListedVersion, back.OpenPr, back.PrCount, back.Key, back.Id, back.Name, back.Repo, back.PendingVersion, back.ApprovedBy));
        Assert.Equal(s.History, back.History);
        Assert.Equal((s.PendingChange, s.DuplicateOf, s.PendingName), (back.PendingChange, back.DuplicateOf, back.PendingName));
    }

    [Fact]
    public void TheHistoryIsACollapsedListWithItsLinks()
    {
        var text = StatusComment.Render(State(), "https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins");
        Assert.Contains("<details><summary>History</summary>", text);
        Assert.Contains("- 2026-10-27 kidev requests approval for Unit view v0.3.0 (8b96e20): See the game. ([comment](https://c/1), [PR #4](https://p/4))", text);
        Assert.Contains("- 2026-11-03 Plugin approval denied, the maintainer requests changes first: `@x` --> end ([comment](https://c/2), [review](https://r/1), [PR #7](https://p/7))", text);
        // The state block is one HTML comment that the text it holds cannot end early.
        var state = text.Split('\n').Single(l => l.StartsWith("<!-- proleak-approval:state", System.StringComparison.Ordinal));
        Assert.EndsWith(" -->", state);
        Assert.Equal(2, state.Split("-->").Length);
        Assert.DoesNotContain("<x>", state);
    }

    [Fact]
    public void ACommentWithoutTheMarkerIsNoStatus()
    {
        Assert.Null(StatusComment.Read("Thanks, looks great!"));
        Assert.Null(StatusComment.Read(StatusComment.Marker + "\nno state here"));
    }
}

public class RegistryEditTests
{
    private const string Repo = "LegionTD2-Modding/Unit-POV";

    private static Checked Ok(string version, bool update, string notes, Change? kind = null) =>
        new(Repo, "kidev.unit-pov", ManifestParser.Parse(RequestCheckTests.Yml(version), "kidev.unit-pov").Manifest!,
            kind ?? (update ? Change.Update : Change.NewPlugin), notes);

    private static Request Req(string version, string commit, string description = "See the game.") =>
        new(Repo, commit, SemVer.Parse(version), description, "");

    [Fact]
    public void ANewPluginIsAppended()
    {
        var other = new RegistryEntry("a.b", "a/b", "", null, new[] { new RegistryVersion(SemVer.Parse("1.0.0"), new string('a', 40), "x") });
        var json = RegistryEdit.Apply(Registry.Write(new[] { other }), Ok("0.3.0", false, "First approved version."), Req("0.3.0", new string('3', 40)), 7);
        var entries = Registry.Parse(json).Entries;
        Assert.Equal(new[] { "a.b", "kidev.unit-pov" }, entries.Select(e => e.Id));
        Assert.Equal((7, "See the game.", "0.3.0", "First approved version."),
            (entries[1].Issue, entries[1].Description, entries[1].Latest.Version.ToString(), entries[1].Latest.Notes));
    }

    [Fact]
    public void AnUpdateAppendsOneVersionAndKeepsTheOthers()
    {
        var first = RegistryEdit.Apply(Registry.Write(System.Array.Empty<RegistryEntry>()), Ok("0.3.0", false, "First approved version."), Req("0.3.0", new string('3', 40)), 7);
        var json = RegistryEdit.Apply(first, Ok("0.4.0", true, "Adds a free camera."), Req("0.4.0", new string('4', 40), "Now with a camera."), 7);
        var e = Assert.Single(Registry.Parse(json).Entries);
        Assert.Equal(new[] { "0.3.0", "0.4.0" }, e.Versions.Select(v => v.Version.ToString()));
        Assert.Equal("Now with a camera.", e.Description);
        Assert.Equal(new string('3', 40), e.Versions[0].Commit);
    }

    [Fact]
    public void ADescriptionChangeKeepsTheVersions()
    {
        var first = RegistryEdit.Apply(Registry.Write(System.Array.Empty<RegistryEntry>()), Ok("0.3.0", false, "First approved version."), Req("0.3.0", new string('3', 40)), 7);
        var json = RegistryEdit.Apply(first, Ok("0.3.0", true, "ignored", Change.Description), Req("0.3.0", new string('3', 40), "See it all."), 7);
        var e = Assert.Single(Registry.Parse(json).Entries);
        Assert.Equal("See it all.", e.Description);
        Assert.Equal(("0.3.0", "First approved version."), (Assert.Single(e.Versions).Version.ToString(), e.Versions[0].Notes));
    }

    [Fact]
    public void AnUpdateTakesOverAnEntryListedByHand()
    {
        var listed = new RegistryEntry("kidev.unit-pov", Repo, "", null, new[] { new RegistryVersion(SemVer.Parse("0.3.0"), new string('3', 40), "x") });
        var json = RegistryEdit.Apply(Registry.Write(new[] { listed }), Ok("0.4.0", true, "Adds a free camera."), Req("0.4.0", new string('4', 40)), 9);
        Assert.Equal(9, Assert.Single(Registry.Parse(json).Entries).Issue);
    }
}
