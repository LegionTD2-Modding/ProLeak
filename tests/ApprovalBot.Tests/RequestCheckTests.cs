using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ProLeak.ApprovalBot;
using ProLeak.Core.Distribution;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.ApprovalBot.Tests;

// GitHub as the checks see it: repositories, commits, tags, files at a commit and archives.
internal sealed class FakeReader : IGitHubReader
{
    public readonly Dictionary<string, string> Repos = new(StringComparer.OrdinalIgnoreCase);
    public readonly HashSet<string> Commits = new();
    public readonly Dictionary<string, string> Tags = new();
    public readonly Dictionary<string, byte[]> Files = new();
    public readonly Dictionary<string, byte[]> Archives = new();

    public Task<string?> CanonicalRepo(string repo) => Task.FromResult(Repos.TryGetValue(repo, out var r) ? r : null);
    public Task<bool> CommitExists(string repo, string sha) => Task.FromResult(Commits.Contains(repo + "@" + sha));
    public Task<string?> TagCommit(string repo, string tag) => Task.FromResult(Tags.TryGetValue(repo + "@" + tag, out var c) ? c : null);
    public Task<byte[]?> FileAt(string repo, string sha, string path) => Task.FromResult(Files.TryGetValue($"{repo}@{sha}/{path}", out var b) ? b : null);
    public Task<byte[]?> ArchiveAt(string repo, string sha) => Task.FromResult(Archives.TryGetValue(repo + "@" + sha, out var b) ? b : null);
}

public class RequestCheckTests
{
    private const string Repo = "kidev/Unit-POV";
    private const string Id = "kidev.unit-pov";
    private static readonly string C030 = RequestFormTests.Commit;
    private static readonly string C040 = new('4', 40);
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1 };
    private readonly FakeReader _gh = new();

    internal static string Yml(string version, string id = Id, string extra = "") =>
        $"id: {id}\nname: Unit view\nversion: {version}\nauthor: kidev\nproleak: \">=0.1\"\nentry: main.py\n{extra}";

    internal static byte[] Zip(params (string Name, string Text)[] entries)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var (name, text) in entries)
            {
                using var w = new StreamWriter(z.CreateEntry(name).Open());
                w.Write(text);
            }
        }
        return ms.ToArray();
    }

    // A version of the plugin on GitHub: its commit, its tag, its plugin.yml and its archive.
    private void Publish(string version, string commit, string? yml = null)
    {
        _gh.Repos[Repo] = Repo;
        _gh.Commits.Add(Repo + "@" + commit);
        _gh.Tags[Repo + "@v" + version] = commit;
        _gh.Files[$"{Repo}@{commit}/plugin.yml"] = Encoding.UTF8.GetBytes(yml ?? Yml(version));
        _gh.Archives[Repo + "@" + commit] = Zip(("Unit-POV-" + commit + "/plugin.yml", yml ?? Yml(version)), ("Unit-POV-" + commit + "/main.py", "x = 1"));
    }

    private static Request Req(string version, string commit, string notes = "") =>
        new(Repo, commit, SemVer.Parse(version), "See the game through the eyes of any unit.", notes);

    private static RegistryEntry Listed(int? issue, string repo = Repo) =>
        new(Id, repo, "See the game.", issue, new[] { new RegistryVersion(SemVer.Parse("0.3.0"), C030, "First approved version.") });

    private Task<(Checked? Ok, IReadOnlyList<string> Problems)> Run(Request r, int issue = 7, params RegistryEntry[] all) =>
        RequestCheck.Run(r, issue, "kidev", false, null, all, _gh);

    [Fact]
    public async Task AValidFirstRequestPasses()
    {
        Publish("0.3.0", C030);
        var (ok, problems) = await Run(Req("0.3.0", C030));
        Assert.Empty(problems);
        Assert.Equal((Repo, Id, Change.NewPlugin, "First approved version."), (ok!.Repo, ok.Id, ok.Kind, ok.Notes));
        Assert.Equal("Unit view", ok.Manifest.Name);
    }

    [Fact]
    public async Task AValidUpdatePasses()
    {
        Publish("0.3.0", C030);
        Publish("0.4.0", C040);
        var (ok, problems) = await Run(Req("0.4.0", C040, "Adds a free camera."), 7, Listed(7));
        Assert.Empty(problems);
        Assert.Equal(Change.Update, ok!.Kind);
        Assert.Equal("Adds a free camera.", ok.Notes);
    }

    [Fact]
    public async Task AMissingOrPrivateRepositoryStopsTheChecks()
    {
        var (ok, problems) = await Run(Req("0.3.0", C030));
        Assert.Null(ok);
        Assert.Equal(new[] { $"Repository: {Repo} does not exist or is not public" }, problems);
    }

    [Fact]
    public async Task ARenamedRepositoryIsKeptUnderItsCurrentName()
    {
        Publish("0.3.0", C030);
        _gh.Repos["kidev/old-pov"] = Repo;
        var (ok, problems) = await Run(Req("0.3.0", C030) with { Repo = "kidev/old-pov" });
        Assert.Empty(problems);
        Assert.Equal(Repo, ok!.Repo);
    }

    [Fact]
    public async Task AnUnknownCommitIsRefused()
    {
        Publish("0.3.0", C030);
        var (_, problems) = await Run(Req("0.3.0", C040));
        Assert.Contains(problems, p => p.StartsWith("Commit:", StringComparison.Ordinal) && p.Contains("not in"));
    }

    [Fact]
    public async Task ATagMissingOrOnAnotherCommitIsRefused()
    {
        Publish("0.3.0", C030);
        _gh.Tags.Remove(Repo + "@v0.3.0");
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("no tag v0.3.0"));
        _gh.Tags[Repo + "@v0.3.0"] = C040;
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("tag v0.3.0 points at 4444444"));
    }

    [Fact]
    public async Task APluginYmlThatDisagreesIsRefused()
    {
        Publish("0.3.0", C030, Yml("0.2.0"));
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("plugin.yml says version 0.2.0"));
        Publish("0.3.0", C030, Yml("0.3.0", id: "kidev.pov"));
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("plugin.yml id must be kidev.unit-pov"));
        _gh.Files.Remove($"{Repo}@{C030}/plugin.yml");
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("no plugin.yml"));
        _gh.Files[$"{Repo}@{C030}/plugin.yml"] = Encoding.UTF8.GetBytes("id: kidev.unit-pov\n");
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.StartsWith("plugin.yml:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnIconThatIsMissingOrNoPictureIsRefused()
    {
        Publish("0.3.0", C030, Yml("0.3.0", extra: "icon: art/icon.png\n"));
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("art/icon.png"));
        _gh.Files[$"{Repo}@{C030}/art/icon.png"] = Encoding.UTF8.GetBytes("<svg/>");
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.Contains("art/icon.png"));
        _gh.Files[$"{Repo}@{C030}/art/icon.png"] = Png;
        Assert.Empty((await Run(Req("0.3.0", C030))).Problems);
    }

    [Fact]
    public async Task AnArchiveProLeakWouldRefuseIsRefused()
    {
        Publish("0.3.0", C030);
        _gh.Archives[Repo + "@" + C030] = Zip(("top/plugin.yml", Yml("0.3.0")), ("top/../../evil.py", "x"));
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.StartsWith("Archive:", StringComparison.Ordinal));
        _gh.Archives.Remove(Repo + "@" + C030);
        Assert.Contains((await Run(Req("0.3.0", C030))).Problems, p => p.StartsWith("Archive:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnIdOrRepositoryListedForAnotherRequestIsRefused()
    {
        Publish("0.3.0", C030);
        Assert.Contains((await Run(Req("0.3.0", C030), 9, Listed(7))).Problems, p => p.Contains("already listed") && p.Contains("#7"));
        var other = new RegistryEntry("kidev.other", Repo, "", 5, Listed(5).Versions);
        Assert.Contains((await Run(Req("0.3.0", C030), 9, other)).Problems, p => p.Contains("kidev.other"));
    }

    [Fact]
    public async Task AListedPluginWithoutAnIssueIsTakenOverByARequestFromItsRepo()
    {
        Publish("0.3.0", C030);
        Publish("0.4.0", C040);
        var (ok, problems) = await Run(Req("0.4.0", C040, "Adds a free camera."), 9, Listed(null));
        Assert.Empty(problems);
        Assert.Equal(Change.Update, ok!.Kind);
        Assert.Contains((await Run(Req("0.4.0", C040, "x"), 9, Listed(null, "someone/else"))).Problems, p => p.Contains("already listed"));
    }

    [Fact]
    public async Task AnUpdateMustBeHigherAndSayWhatChanges()
    {
        Publish("0.3.0", C030);
        Publish("0.3.0", C040);
        Assert.Contains((await Run(Req("0.3.0", C040, "Again."), 7, Listed(7))).Problems, p => p.Contains("higher than 0.3.0"));
        Publish("0.4.0", C040);
        Assert.Contains((await Run(Req("0.4.0", C040), 7, Listed(7))).Problems, p => p.StartsWith("What this version changes", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnUpdateIsRefusedWhenAnEarlierTagMoved()
    {
        Publish("0.3.0", C030);
        Publish("0.4.0", C040);
        _gh.Tags[Repo + "@v0.3.0"] = new string('9', 40);
        Assert.Contains((await Run(Req("0.4.0", C040, "x"), 7, Listed(7))).Problems, p => p.Contains("v0.3.0") && p.Contains("approved"));
        _gh.Tags[Repo + "@v0.3.0"] = C030;
        _gh.Commits.Remove(Repo + "@" + C030);
        Assert.Contains((await Run(Req("0.4.0", C040, "x"), 7, Listed(7))).Problems, p => p.Contains("0.3.0") && p.Contains("approved"));
    }

    [Fact]
    public async Task ANewDescriptionForTheListedVersionIsADescriptionChange()
    {
        Publish("0.3.0", C030);
        var (ok, problems) = await Run(Req("0.3.0", C030), 7, Listed(7));
        Assert.Empty(problems);
        Assert.Equal(Change.Description, ok!.Kind);
    }

    [Fact]
    public async Task TheListedVersionAndDescriptionChangeNothing()
    {
        Publish("0.3.0", C030);
        var (ok, problems) = await Run(Req("0.3.0", C030) with { Description = "See the game." }, 7, Listed(7));
        Assert.Empty(problems);
        Assert.Equal(Change.Unchanged, ok!.Kind);
    }

    [Fact]
    public async Task AnApprovedCommitCannotComeBackAsAnotherVersion()
    {
        Publish("0.3.0", C030);
        Assert.Contains((await Run(Req("0.4.0", C030, "x"), 7, Listed(7))).Problems, p => p.Contains("8b96e20 is already approved as v0.3.0"));
    }

    [Fact]
    public async Task AnUpdateCannotMoveTheListedPluginToAnotherRepository()
    {
        Publish("0.3.0", C030);
        Publish("0.4.0", C040);
        _gh.Repos["someone/Unit-POV"] = "someone/Unit-POV";
        Assert.Contains((await Run(Req("0.4.0", C040, "x"), 7, Listed(7, "someone/Unit-POV"))).Problems,
            p => p.StartsWith("Repository:", StringComparison.Ordinal) && p.Contains("someone/Unit-POV"));
    }

    [Fact]
    public async Task AListedPluginKeepsItsIdWhenItsRepositoryOrAuthorIsRenamed()
    {
        // Listed as kidev.old-pov, from the repository's name before it became Unit-POV.
        _gh.Repos["kidev/old-pov"] = Repo;
        var listed = new RegistryEntry("kidev.old-pov", "kidev/old-pov", "See the game.", 7,
            new[] { new RegistryVersion(SemVer.Parse("0.3.0"), C030, "First approved version.") });
        Publish("0.3.0", C030, Yml("0.3.0", id: "kidev.old-pov"));
        Publish("0.4.0", C040, Yml("0.4.0", id: "kidev.old-pov").Replace("author: kidev", "author: Kidev Team"));
        var (ok, problems) = await Run(Req("0.4.0", C040, "Renames the repository."), 7, listed);
        Assert.Empty(problems);
        Assert.Equal((Repo, "kidev.old-pov", Change.Update), (ok!.Repo, ok.Id, ok.Kind));

        Publish("0.4.0", C040, Yml("0.4.0"));
        Assert.Contains((await Run(Req("0.4.0", C040, "x"), 7, listed)).Problems, p => p.Contains("plugin.yml id must stay kidev.old-pov"));
    }

    [Fact]
    public async Task ARequestStaysOnItsFirstRepository()
    {
        Publish("0.3.0", C030);
        _gh.Repos["kidev/other"] = "kidev/other";
        var (ok, problems) = await RequestCheck.Run(Req("0.3.0", C030), 7, "kidev", false, "kidev/other", Array.Empty<RegistryEntry>(), _gh);
        Assert.Null(ok);
        Assert.Contains(problems, p => p.StartsWith("Repository:", StringComparison.Ordinal) && p.Contains("kidev/other"));
        _gh.Repos["kidev/old-pov"] = Repo;
        Assert.Empty((await RequestCheck.Run(Req("0.3.0", C030), 7, "kidev", false, "kidev/old-pov", Array.Empty<RegistryEntry>(), _gh)).Problems);
    }

    [Fact]
    public async Task OnlyTheRepositorysOwnerCanRequestIt()
    {
        Publish("0.3.0", C030);
        var (ok, problems) = await RequestCheck.Run(Req("0.3.0", C030), 7, "troll", false, null, Array.Empty<RegistryEntry>(), _gh);
        Assert.Null(ok);
        Assert.Equal(new[] { $"Repository: {Repo} belongs to kidev; only kidev can request it" }, problems);
        _gh.Repos["LegionTD2-Modding/Unit-POV"] = "LegionTD2-Modding/Unit-POV";
        Assert.Contains((await RequestCheck.Run(Req("0.3.0", C030) with { Repo = "LegionTD2-Modding/Unit-POV" }, 7, "kidev", false, null,
            Array.Empty<RegistryEntry>(), _gh)).Problems, p => p.Contains("only LegionTD2-Modding can request it"));
        Assert.Empty((await RequestCheck.Run(Req("0.3.0", C030), 7, "KiDev", false, null, Array.Empty<RegistryEntry>(), _gh)).Problems);
    }

    [Fact]
    public async Task AReviewerOrMaintainerMayRequestARepositoryOfAnyOwner()
    {
        Publish("0.3.0", C030);
        Assert.Empty((await RequestCheck.Run(Req("0.3.0", C030), 7, "rev", true, null, Array.Empty<RegistryEntry>(), _gh)).Problems);
    }
}
