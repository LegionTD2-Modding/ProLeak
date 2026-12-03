using ProLeak.ApprovalBot;
using ProLeak.Core.Distribution;
using ProLeak.Core.Manifest;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class PrTextTests
{
    private const string Repo = "LegionTD2-Modding/Unit-POV";
    private static readonly string C030 = new('3', 40);
    private static readonly string C040 = new('4', 40);

    private static Checked Ok(bool update, string notes, string yml = "", Change? kind = null) =>
        new(Repo, "kidev.unit-pov", ManifestParser.Parse(yml.Length > 0 ? yml : RequestCheckTests.Yml("0.4.0"), "kidev.unit-pov").Manifest!,
            kind ?? (update ? Change.Update : Change.NewPlugin), notes);

    private static Request Req() => new(Repo, C040, SemVer.Parse("0.4.0"), "See @all <b>.", "");

    private static RegistryEntry Listed(string commit, string version) =>
        new("kidev.unit-pov", Repo, "See the game.", 7, new[] { new RegistryVersion(SemVer.Parse(version), commit, "First approved version.") });

    [Fact]
    public void TheIssueIsNamedAfterThePluginInPlainText()
    {
        Assert.Equal("Plugin: Unit view (kidev.unit-pov)", PrText.IssueTitle(Ok(false, "").Manifest.Name, "kidev.unit-pov"));
        var yml = RequestCheckTests.Yml("0.4.0").Replace("name: Unit view", "name: \"Unit <b>view</b> #1\"");
        Assert.Equal("Plugin: Unit b view /b 1 (kidev.unit-pov)", PrText.IssueTitle(Ok(false, "", yml).Manifest.Name, "kidev.unit-pov"));
        Assert.Equal("Plugin: Unit view v0.3.0 (kidev.unit-pov)", PrText.IssueTitle("Unit view", "kidev.unit-pov", "0.3.0"));
    }

    [Fact]
    public void ALongNameIsCutAndANameWithNothingLeftGivesTheId()
    {
        Assert.Equal("Unit view", Quote.Name("Unit view", "kidev.unit-pov"));
        Assert.Equal(new string('a', Quote.MostNameChars) + "...", Quote.Name(new string('a', 300), "kidev.unit-pov"));
        Assert.Equal("kidev.unit-pov", Quote.Name("@@ ## <>", "kidev.unit-pov"));
        Assert.Equal("kidev.unit-pov", Quote.Name(null, "kidev.unit-pov"));
        var ok = Ok(true, "x", RequestCheckTests.Yml("0.4.0").Replace("name: Unit view", "name: " + new string('a', 300)));
        Assert.Equal("Plugin: " + new string('a', Quote.MostNameChars) + "... (kidev.unit-pov)", PrText.IssueTitle(ok.Manifest.Name, ok.Id));
        Assert.StartsWith("Update " + new string('a', Quote.MostNameChars) + "... to", PrText.Title(ok, Req()));
    }

    [Fact]
    public void ThePrBodyLinksItsIssueAndComparesAnUpdate()
    {
        var body = PrText.Body(Ok(true, "Adds a free camera."), Req(), 7, Listed(C030, "0.3.0"));
        Assert.StartsWith("<!-- proleak-approval:issue=7 -->", body);
        Assert.Contains("Request: #7", body);
        Assert.DoesNotContain("Closes", body);
        Assert.Contains($"https://github.com/{Repo}/compare/{C030}...{C040}", body);
        Assert.Contains("> Adds a free camera.", body);
        Assert.DoesNotContain("@all", body);
        Assert.DoesNotContain("<b>", body);
        Assert.Equal("Update Unit view to v0.4.0 (kidev.unit-pov)", PrText.Title(Ok(true, "x"), Req()));
        Assert.Equal("Approve Unit view v0.4.0 (kidev.unit-pov)", PrText.Title(Ok(false, "x"), Req()));
    }

    [Fact]
    public void ANewPluginLinksItsTreeAtTheCommit()
    {
        var body = PrText.Body(Ok(false, "First approved version."), Req(), 7, null);
        Assert.Contains($"https://github.com/{Repo}/tree/{C040}", body);
        Assert.DoesNotContain("/compare/", body);
    }

    [Fact]
    public void ThePrTitleCannotCloseAnIssue()
    {
        var c = Ok(false, "n", RequestCheckTests.Yml("0.4.0").Replace("name: Unit view", "name: \"x fixes #5\""));
        Assert.DoesNotContain("#5", PrText.Title(c, Req()));
    }

    [Fact]
    public void ANameCannotBreakTheTable()
    {
        var c = Ok(false, "n", RequestCheckTests.Yml("0.4.0").Replace("name: Unit view", "name: \"Unit | view\""));
        Assert.Equal("Approve Unit view v0.4.0 (kidev.unit-pov)", PrText.Title(c, Req()));
        Assert.Contains("| Plugin | Unit view (`kidev.unit-pov`) |", PrText.Body(c, Req(), 7, null));
    }

    [Fact]
    public void ADescriptionChangeIsNoApprovalRequest()
    {
        var c = Ok(true, "First approved version.", kind: Change.Description);
        var r = new Request(Repo, C040, SemVer.Parse("0.4.0"), "See the game through the eyes of any unit.", "");
        Assert.Equal("Change the description of Unit view (kidev.unit-pov)", PrText.Title(c, r));
        var body = PrText.Body(c, r, 7, Listed(C040, "0.4.0"));
        Assert.Contains("| Listed description | See the game. |", body);
        Assert.Contains("| Description | See the game through the eyes of any unit. |", body);
        Assert.Contains("only the description", body);
        Assert.DoesNotContain("/compare/", body);
        Assert.DoesNotContain("What this version changes", body);
    }
}
