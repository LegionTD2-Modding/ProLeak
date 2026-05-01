using ProLeak.ApprovalBot;
using ProLeak.Core.Manifest;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class PrTextTests
{
    private const string Repo = "LegionTD2-Modding/Unit-POV";

    private static Checked Ok(bool update, string notes) =>
        new(Repo, "kidev.unit-pov", ManifestParser.Parse(RequestCheckTests.Yml("0.4.0"), "kidev.unit-pov").Manifest!, update, notes);

    private static Request Req() => new(Repo, new string('4', 40), SemVer.Parse("0.4.0"), "See @all <b>.", "");

    [Fact]
    public void ThePrBodyLinksItsIssueAndComparesAnUpdate()
    {
        var body = PrText.Body(Ok(true, "Adds a free camera."), Req(), 7, new string('3', 40));
        Assert.StartsWith("<!-- proleak-approval:issue=7 -->", body);
        Assert.Contains("Request: #7", body);
        Assert.DoesNotContain("Closes", body);
        Assert.Contains($"https://github.com/{Repo}/compare/{new string('3', 40)}...{new string('4', 40)}", body);
        Assert.Contains("> Adds a free camera.", body);
        Assert.Contains("`@all`", body);
        Assert.DoesNotContain("<b>", body);
        Assert.Equal("Update Unit view to v0.4.0 (kidev.unit-pov)", PrText.Title(Ok(true, "x"), Req()));
        Assert.Equal("Approve Unit view v0.4.0 (kidev.unit-pov)", PrText.Title(Ok(false, "x"), Req()));
    }

    [Fact]
    public void ANewPluginLinksItsTreeAtTheCommit()
    {
        var body = PrText.Body(Ok(false, "First approved version."), Req(), 7, null);
        Assert.Contains($"https://github.com/{Repo}/tree/{new string('4', 40)}", body);
        Assert.DoesNotContain("/compare/", body);
    }

    [Fact]
    public void ThePrTitleCannotCloseAnIssue()
    {
        var c = new Checked(Repo, "kidev.unit-pov", ManifestParser.Parse(RequestCheckTests.Yml("0.4.0").Replace("name: Unit view", "name: \"x fixes #5\""),
            "kidev.unit-pov").Manifest!, false, "n");
        Assert.Contains("`#5`", PrText.Title(c, Req()));
    }
}
