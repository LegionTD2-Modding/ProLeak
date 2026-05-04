using System;
using ProLeak.ApprovalBot;
using ProLeak.Core.Distribution;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

public class DuplicatesTests
{
    private const string Repo = "kidev/Unit-POV";

    private static IssueSummary Issue(int number, string repo, params string[] labels) =>
        new(number, "kidev", RequestFormTests.Body(repo: repo), labels);

    private static RegistryEntry Listed(string repo, int? issue) =>
        new("kidev.unit-pov", repo, "", issue, new[] { new RegistryVersion(SemVer.Parse("0.3.0"), RequestFormTests.Commit, "x") });

    private static int? Of(int issue, string? canonical, IssueSummary[] issues, params RegistryEntry[] all) =>
        Duplicates.Of(issue, Repo, canonical, issues, all, _ => false);

    [Fact]
    public void AnEarlierRequestForTheSameRepositoryMakesADuplicate()
    {
        Assert.Equal(3, Of(9, Repo, new[] { Issue(5, "https://github.com/KIDEV/unit-pov"), Issue(3, Repo), Issue(9, Repo) }));
    }

    [Fact]
    public void ALaterRequestOrAnotherRepositoryMakesNone()
    {
        Assert.Null(Of(9, Repo, new[] { Issue(12, Repo), Issue(4, "kidev/other"), new IssueSummary(2, "kidev", "How do I install a plugin?", Array.Empty<string>()) }));
    }

    [Fact]
    public void ARequestClosedAsADuplicateIsNotTheFirst()
    {
        Assert.Null(Of(9, Repo, new[] { Issue(5, Repo, "duplicate") }));
    }

    [Fact]
    public void ARenamedRepositoryMatchesByItsCurrentName()
    {
        Assert.Equal(3, Duplicates.Of(9, "kidev/old-pov", Repo, new[] { Issue(3, Repo) }, Array.Empty<RegistryEntry>(), _ => false));
    }

    [Fact]
    public void APluginListedThroughAnotherRequestMakesADuplicate()
    {
        Assert.Equal(2, Of(9, Repo, Array.Empty<IssueSummary>(), Listed(Repo, 2)));
        Assert.Null(Of(9, Repo, Array.Empty<IssueSummary>(), Listed(Repo, null)));
        Assert.Null(Of(9, Repo, Array.Empty<IssueSummary>(), Listed(Repo, 9)));
    }

    [Fact]
    public void ARequestFromSomeoneElseThanTheOwnerHoldsNothing()
    {
        var squat = new IssueSummary(2, "troll", RequestFormTests.Body(repo: Repo), Array.Empty<string>());
        Assert.Null(Of(9, Repo, new[] { squat }));
        Assert.Equal(2, Of(9, Repo, new[] { squat with { Author = "KIDEV" } }));
    }

    [Fact]
    public void ARequestFromAReviewerOrMaintainerHoldsTheRepository()
    {
        var made = new IssueSummary(2, "rev", RequestFormTests.Body(repo: Repo), Array.Empty<string>());
        Assert.Equal(2, Duplicates.Of(9, Repo, Repo, new[] { made }, Array.Empty<RegistryEntry>(), user => user == "rev"));
    }
}
