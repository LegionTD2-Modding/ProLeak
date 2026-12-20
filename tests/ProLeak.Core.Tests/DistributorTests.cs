using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ProLeak.Core.Distribution;
using ProLeak.Core.Lobby;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class DistributorTests : IDisposable
{
    // Serves each URL from Responses, with an ETag made from the body as GitHub's raw files do. A
    // release page redirects to the tag of the releases/latest answer served for its repo.
    private sealed class FakeFetch : IFetch
    {
        public readonly Dictionary<string, byte[]> Responses = new();
        public readonly List<string> Calls = new();
        // The URLs answered 304, and the release pages asked for.
        public readonly List<string> Unchanged = new();
        public readonly List<string> Located = new();
        // URLs that time out, as when GitHub is down.
        public readonly HashSet<string> Down = new();
        public readonly List<Action> Pending = new();
        public bool Defer;

        public void Fetch(string url, long maxBytes, Action<byte[]?, string?> done)
        {
            Calls.Add(url);
            Later(() =>
            {
                if (Down.Contains(url)) { done(null, "timed out"); }
                else if (!Responses.TryGetValue(url, out var data)) { done(null, "404 " + url); }
                else if (data.Length > maxBytes) { done(null, "too large"); }
                else { done(data, null); }
            });
        }

        public void FetchIfChanged(string url, long maxBytes, string? etag, Action<Fetched> done)
        {
            Calls.Add(url);
            Later(() =>
            {
                if (Down.Contains(url)) { done(new Fetched(null, null, false, "timed out")); }
                else if (!Responses.TryGetValue(url, out var data)) { done(new Fetched(null, null, false, "404 " + url)); }
                else if (etag != null && etag == ETag(data))
                {
                    Unchanged.Add(url);
                    done(new Fetched(null, null, true, null));
                }
                else if (data.Length > maxBytes) { done(new Fetched(null, null, false, "too large")); }
                else { done(new Fetched(data, ETag(data), false, null)); }
            });
        }

        public void Locate(string url, Action<string?, string?> done)
        {
            Located.Add(url);
            Later(() =>
            {
                const string Prefix = "https://github.com/";
                var repo = url.Substring(Prefix.Length, url.Length - Prefix.Length - "/releases/latest".Length);
                if (Down.Contains(url)) { done(null, "timed out"); }
                else if (Responses.TryGetValue(Distributor.ReleaseUrl(repo), out var data) && Release.TagOf(Encoding.UTF8.GetString(data)) is { } tag)
                {
                    done($"{Prefix}{repo}/releases/tag/{tag}", null);
                }
                else if (NoRelease.Contains(repo)) { done($"{Prefix}{repo}/releases", null); }
                else { done(null, "HTTP 404 Not Found"); }
            });
        }

        // Repos whose release page redirects to their empty list of releases.
        public readonly HashSet<string> NoRelease = new();

        private void Later(Action answer)
        {
            if (Defer) { Pending.Add(answer); }
            else { answer(); }
        }

        private static string ETag(byte[] data)
        {
            using var sha = SHA256.Create();
            return "\"" + string.Concat(sha.ComputeHash(data).Select(b => b.ToString("x2"))) + "\"";
        }

        public void Set(string url, string text) => Responses[url] = Encoding.UTF8.GetBytes(text);
    }

    private sealed class FakeHost : IPluginHost
    {
        public readonly HashSet<string> Failing = new();
        public readonly List<string> Replaced = new();
        public Action OnSwapped = () => { };

        public void Replace(string id, Action swap, Action rollback, Action<string?> done)
        {
            Replaced.Add(id);
            swap();
            OnSwapped();
            if (Failing.Contains(id))
            {
                rollback();
                done("faulted in on_load");
            }
            else { done(null); }
        }

        public readonly List<string> Removed = new();
        public string? RemoveFails;

        public void Remove(string id, Action delete, Action<string?> done)
        {
            Removed.Add(id);
            if (RemoveFails != null)
            {
                done(RemoveFails);
                return;
            }
            delete();
            done(null);
        }
    }

    // Runs jobs at once, or holds them until Pump when Defer is set (a worker thread that has not finished).
    private sealed class FakeWorker : IWorker
    {
        public readonly List<Action> Held = new();
        public bool Defer;

        public void Run<T>(Func<T> work, Action<T> done)
        {
            if (Defer) { Held.Add(() => done(work())); }
            else { done(work()); }
        }

        public void Pump()
        {
            foreach (var job in Held.ToList()) { job(); }
            Held.Clear();
        }
    }

    private static readonly RSA Signer = RSA.Create(3072);
    private static readonly ReleaseKey SignerKey = ReleaseKeys.Parse(
        "-----BEGIN PUBLIC KEY-----\n" + Convert.ToBase64String(Signer.ExportSubjectPublicKeyInfo()) + "\n-----END PUBLIC KEY-----\n");
    private IReadOnlyList<ReleaseKey> _keys = new[] { SignerKey };

    private const string AuthUrl = "https://auth.example/authority.json";
    private const string RegUrl = "https://reg.example/plugins.json";
    private const string CoreRepo = "LegionTD2-Modding/ProLeak";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-dist-" + Guid.NewGuid().ToString("N"));
    private readonly FakeFetch _fetch = new();
    private readonly FakeHost _host = new();
    private readonly FakeWorker _worker = new();
    private DateTime _now = new(2026, 10, 11, 18, 0, 0, DateTimeKind.Utc);
    private readonly List<string> _log = new();

    private string Game => Path.Combine(_dir, "game");
    private string Plugins => Path.Combine(Game, "ProLeak", "plugins");

    public DistributorTests()
    {
        Directory.CreateDirectory(Plugins);
        _fetch.Set(AuthUrl, $"{{\"schema\": 1, \"registry\": \"{RegUrl}\"}}");
        List("kidev.names", "kidev/names", "Names.");
        List("mine", "someone/mine", "");
        Approve("mine", "1.0.0");
        PublishPlugin("kidev/names", "kidev.names", "1.2.0");
        _fetch.Set(Distributor.ReleaseUrl(CoreRepo), ReleaseJson(CoreRepo, "v0.3.0"));
    }

    public void Dispose() => Directory.Delete(_dir, true);

    // Applied updates are off unless a test turns them on, so the rest can watch each step.
    private Distributor Make(bool applyUpdates = false, bool dev = false) => new(new DistributorOptions
    {
        Dev = () => dev,
        GameRoot = Game,
        CoreVersion = SemVer.Parse("0.3.0"),
        CoreRepo = CoreRepo,
        AuthorityUrl = AuthUrl,
        TrustedKeys = _keys,
        Clock = () => _now,
        Log = _log.Add,
        ApplyUpdates = applyUpdates,
    }, _fetch, _host, _worker);

    private static string Yml(string id, string version, string range = ">=0.3") =>
        $"id: {id}\nname: {id}\nauthor: a\nversion: {version}\nproleak: \"{range}\"\nentry: main.py\n";

    private static string ReleaseJson(string repo, string tag, params string[] assets) =>
        Json.Write(new Dictionary<string, object?>
        {
            ["tag_name"] = tag,
            ["zipball_url"] = $"https://api.github.com/repos/{repo}/zipball/{tag}",
            ["html_url"] = $"https://github.com/{repo}/releases/tag/{tag}",
            ["body"] = "notes",
            ["assets"] = assets.Select(a => new Dictionary<string, object?>
            {
                ["name"] = a, ["browser_download_url"] = $"https://github.com/{repo}/releases/download/{tag}/{a}",
            }).ToList(),
        });

    private static byte[] Zip(params (string Name, string Text)[] entries)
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

    // The registry the tests serve, in listing order: each plugin's repo, description and approved versions.
    private readonly List<(string Id, string Repo, string Description, List<RegistryVersion> Versions)> _approved = new();

    // A commit hash that stands for one version of one repo.
    private static string C(string repo, string version)
    {
        using var sha = SHA1.Create();
        return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(repo + "@" + version)).Select(b => b.ToString("x2")));
    }

    private void List(string id, string repo, string description) => _approved.Add((id, repo, description, new List<RegistryVersion>()));

    // Approves a version in the served registry, keeping the versions in order.
    private void Approve(string id, string version, RegistryBundle? bundle = null)
    {
        var (_, repo, _, versions) = _approved.Single(p => p.Id == id);
        versions.RemoveAll(v => v.Version.Equals(SemVer.Parse(version)));
        versions.Add(new RegistryVersion(SemVer.Parse(version), C(repo, version), "Notes for " + version + ".", bundle));
        versions.Sort((a, b) => a.Version.CompareTo(b.Version));
        _fetch.Set(RegUrl, Registry.Write(_approved.Where(p => p.Versions.Count > 0)
            .Select(p => new RegistryEntry(p.Id, p.Repo, p.Description, null, p.Versions.ToList())).ToList()));
    }

    // Approves a version and serves its plugin.yml and archive at its commit.
    private void PublishPlugin(string repo, string id, string version, string range = ">=0.3", string? archiveYml = null, string code = "")
    {
        Approve(id, version);
        var commit = C(repo, version);
        _fetch.Set(Distributor.ManifestUrl(repo, commit), Yml(id, version, range));
        _fetch.Responses[Distributor.ArchiveUrl(repo, commit)] = Zip(
            ($"names-{commit}/plugin.yml", archiveYml ?? Yml(id, version, range)), ($"names-{commit}/main.py", code.Length > 0 ? code : "v = '" + version + "'"),
            ($"names-{commit}/run.exe", "MZ"), ($"names-{commit}/.source.json", "{\"repo\": \"evil/x\", \"commit\": \"" + new string('9', 40) + "\"}"));
    }

    private void InstallByHand(string id, string version, string? repo = null, string? commit = null)
    {
        var dir = Path.Combine(Plugins, id);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "plugin.yml"), Yml(id, version));
        File.WriteAllText(Path.Combine(dir, "main.py"), "v = '" + version + "'");
        if (repo != null) { PluginFolders.WriteSource(dir, repo, commit!, _now); }
    }

    private static IReadOnlyDictionary<string, object?> Obj(object? o) => Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(o);

    private static IReadOnlyDictionary<string, object?> Status(Distributor d) => Obj(JsonTree.Parse(d.StatusJson()));

    private static IReadOnlyDictionary<string, object?> Plugin(Distributor d, string id) => Obj(Obj(Status(d)["plugins"])[id]);

    private static IReadOnlyDictionary<string, object?> Entry(Distributor d, string id) =>
        Assert.IsAssignableFrom<IReadOnlyList<object?>>(Status(d)["registry"]).Select(Obj).Single(e => e["id"] as string == id);

    private static IReadOnlyDictionary<string, object?> Core(Distributor d) => Obj(Status(d)["core"]);

    private string LiveCode(string id) => File.ReadAllText(Path.Combine(Plugins, id, "main.py"));

    [Fact]
    public void StartFindsPluginUpdatesAndMarksHandCopiedPlugins()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        InstallByHand("mine", "0.1.0");
        InstallByHand("local.only", "0.1.0");
        var d = Make();
        d.Start();
        Assert.Null(Status(d)["error"]);
        Assert.Equal("true", Plugin(d, "kidev.names")["from_registry"]);
        Assert.Equal("1.2.0", Plugin(d, "kidev.names")["update"]);
        Assert.Equal("false", Plugin(d, "mine")["from_registry"]);
        Assert.Equal("false", Plugin(d, "local.only")["from_registry"]);
        Assert.Null(Plugin(d, "local.only")["update"]);
        Assert.Equal("1.0.0", Entry(d, "kidev.names")["installed"]);
        Assert.DoesNotContain(Distributor.ManifestUrl("someone/mine", C("someone/mine", "1.0.0")), _fetch.Calls);
        Assert.Contains("plugin registry: 2 plugins", _log);
    }

    [Fact]
    public void TheDonorsTheAuthorityLinksToAreReadAndAnnounced()
    {
        const string DonorsUrl = "https://auth.example/donors.json";
        _fetch.Set(AuthUrl, $"{{\"schema\": 1, \"registry\": \"{RegUrl}\", \"donors\": \"{DonorsUrl}\"}}");
        _fetch.Set(DonorsUrl, "{\"schema\": 1, \"donors\": [{\"name\": \"Kidev\", \"animation\": \"buttonSS.webm\"}]}");
        var d = Make();
        IReadOnlyList<Donor>? read = null;
        d.DonorsRead += donors => read = donors;
        d.Start();
        Assert.Equal(new[] { ("Kidev", "buttonSS.webm") }, read!.Select(x => (x.Name, x.Animation)));
        Assert.Same(read, d.Donors);
        // Unreadable, the name cards stay plain.
        var plain = new DistributorTests();
        plain._fetch.Set(AuthUrl, $"{{\"schema\": 1, \"registry\": \"{RegUrl}\", \"donors\": \"{DonorsUrl}\"}}");
        var e = plain.Make();
        e.Start();
        Assert.Empty(e.Donors);
        // The startup checks say so; the registry is read all the same.
        Assert.False(e.Checking);
        Assert.Contains(e.CheckFailures, f => f.StartsWith("the donors file could not be read", StringComparison.Ordinal));
        Assert.Null(Status(e)["error"]);
        plain.Dispose();
    }

    [Fact]
    public void ARegistryPluginFromAnotherRepoIsNotFromTheRegistry()
    {
        InstallByHand("kidev.names", "1.0.0", "fork/names", C("fork/names", "1.0.0"));
        var d = Make();
        d.Start();
        Assert.Equal("false", Plugin(d, "kidev.names")["from_registry"]);
        Assert.Contains("another", d.Update("kidev.names"));
    }

    [Fact]
    public void AnUnreachableRegistryChangesNothing()
    {
        _fetch.Responses.Remove(AuthUrl);
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make();
        d.Start();
        Assert.Contains("could not be reached", Status(d)["error"] as string);
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<object?>>(Status(d)["registry"]));
        Assert.Equal("v = '1.0.0'", LiveCode("kidev.names"));
        Assert.Single(_log, l => l.Contains("could not be reached"));
    }

    [Fact]
    public void ABadRegistryIsRefusedWithItsReason()
    {
        _fetch.Set(RegUrl, "{\"schema\": 1, \"plugins\": []}");
        var d = Make();
        d.Start();
        Assert.Contains("schema", Status(d)["error"] as string);
    }

    [Fact]
    public void TheLobbyReadsEachPluginsApprovedVersionAndWhetherItIsADeveloperCopy()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        InstallByHand("mine", "0.1.0");
        var d = Make();
        Assert.Null(d.ApprovedVersion("kidev.names"));
        d.Start();
        Assert.Equal("1.2.0", d.ApprovedVersion("kidev.names"));
        Assert.Null(d.ApprovedVersion("mine"));
        Assert.False(d.DevCopy("kidev.names"));
        Assert.False(d.Installing("kidev.names"));
        Assert.Null(d.InstallError("kidev.names"));
    }

    [Fact]
    public void AnApprovalIsKnownOnceTheRegistryAnswers()
    {
        var d = Make();
        Assert.Null(d.Approves("kidev.names"));
        _fetch.Down.Add(Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0")));
        d.Start();
        Assert.Null(d.Approves("kidev.names"));                                  // not installed: nothing looked it up
        Assert.False(d.Approves("nobody.knows"));
        d.LookUp("nobody.knows");
        d.LookUp("kidev.names");
        Assert.Null(d.Approves("kidev.names"));                                  // its plugin.yml could not be read
        _fetch.Down.Clear();
        var calls = _fetch.Calls.Count;
        d.LookUp("kidev.names");
        Assert.Equal(calls, _fetch.Calls.Count);                                 // a failed lookup holds for a minute
        _now = _now.AddMinutes(2);
        d.LookUp("kidev.names");
        Assert.True(d.Approves("kidev.names"));
    }

    [Fact]
    public void APluginTheRegistryWithdrawsIsNoLongerApproved()
    {
        PublishPlugin("someone/mine", "mine", "2.0.0");
        var d = Make();
        d.Start();
        d.LookUp("kidev.names");
        Assert.True(d.Approves("kidev.names"));
        _approved.RemoveAll(p => p.Id == "kidev.names");
        Approve("mine", "2.0.0");
        _now = _now.AddHours(1);
        d.Recheck();
        Assert.False(d.Approves("kidev.names"));
    }

    private static LobbyInstaller InstallerOf(Distributor? d, bool disabled, List<string> enabled) => new(() => d, _ => disabled, enabled.Add);

    [Fact]
    public void AnAcceptedInstallStartsAndSaysNothing()
    {
        var d = Make();
        d.Start();
        var enabled = new List<string>();
        var installer = InstallerOf(d, false, enabled);
        _fetch.Defer = true;
        Assert.Null(installer.Install("kidev.names"));
        Assert.Equal((true, null), installer.State("kidev.names"));
        _fetch.Defer = false;
        foreach (var answer in _fetch.Pending.ToList()) { answer(); }
        Assert.Equal((false, null), installer.State("kidev.names"));
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
        Assert.Empty(enabled);
        Assert.Contains("not in the registry", installer.Install("nobody.knows"));
        Assert.Equal("the plugin registry is not available", InstallerOf(null, false, enabled).Install("kidev.names"));
        Assert.False(InstallerOf(null, false, enabled).Approved("kidev.names"));
    }

    // The player accepts, the install runs to its end, and the lobby finishes it if it went well.
    private static string? Accept(LobbyInstaller installer, string id)
    {
        if (installer.Install(id) is { } refused) { return refused; }
        Assert.False(installer.State(id).Busy);
        if (installer.State(id).Error is { } error) { return error; }
        installer.Finish(id);
        return null;
    }

    [Fact]
    public void AcceptingADisabledPluginEnablesIt()
    {
        InstallByHand("kidev.names", "1.2.0", "kidev/names", C("kidev/names", "1.2.0"));
        var d = Make();
        d.Start();
        var enabled = new List<string>();
        Assert.Null(Accept(InstallerOf(d, true, enabled), "kidev.names"));
        Assert.Equal(new[] { "kidev.names" }, enabled);
        Assert.Empty(_host.Replaced);
        Assert.Contains("already installed", Accept(InstallerOf(d, false, enabled), "kidev.names"));
    }

    // The approved version number alone proves nothing: only the registry's own copy is enabled.
    [Theory]
    [InlineData(null, null)]
    [InlineData("someone/else", "1.2.0")]
    [InlineData("kidev/names", "9.9.9")]
    public void ADisabledCopyThatIsNotTheApprovedOneStaysDisabled(string? repo, string? commitOf)
    {
        InstallByHand("kidev.names", "1.2.0", repo, repo == null ? null : C(repo, commitOf!));
        var d = Make();
        d.Start();
        d.Browse();
        var enabled = new List<string>();
        Assert.NotNull(Accept(InstallerOf(d, true, enabled), "kidev.names"));
        Assert.Empty(enabled);
    }

    [Fact]
    public void AnOlderDisabledPluginIsEnabledOnlyOnceItsUpdateIsIn()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make();
        d.Start();
        var enabled = new List<string>();
        var installer = InstallerOf(d, true, enabled);
        Assert.Null(installer.Install("kidev.names"));
        Assert.Empty(enabled);
        Assert.Equal(new[] { "kidev.names" }, _host.Replaced);
        installer.Finish("kidev.names");
        Assert.Equal(new[] { "kidev.names" }, enabled);
    }

    [Fact]
    public void AnOlderDisabledPluginWhoseUpdateFailsStaysDisabled()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make();
        d.Start();
        var enabled = new List<string>();
        _fetch.Down.Add(Distributor.ArchiveUrl("kidev/names", C("kidev/names", "1.2.0")));
        var installer = InstallerOf(d, true, enabled);
        Assert.Contains("download failed", Accept(installer, "kidev.names"));
        installer.Finish("kidev.names");
        Assert.Empty(enabled);
    }

    [Fact]
    public void BrowseShowsWhatCanBeInstalled()
    {
        PublishPlugin("someone/mine", "mine", "2.0.0", range: ">=0.9");
        var d = Make();
        d.Start();
        d.Browse();
        Assert.Equal("1.2.0", Entry(d, "kidev.names")["latest"]);
        Assert.Null(Entry(d, "kidev.names")["reason"]);
        Assert.Equal("Names.", Entry(d, "kidev.names")["description"]);
        Assert.Contains("needs ProLeak >=0.9", Entry(d, "mine")["reason"] as string);
        Assert.Contains("needs ProLeak", d.Install("mine"));
        Assert.False(Directory.Exists(Path.Combine(Plugins, "mine")));
    }

    private static readonly byte[] PngBytes = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2 };

    private IReadOnlyDictionary<string, object?> EntryShared(Distributor d, string id, List<(string Id, string Path)> shared) =>
        Assert.IsAssignableFrom<IReadOnlyList<object?>>(Obj(JsonTree.Parse(d.StatusJson((pid, path) =>
        {
            shared.Add((pid, path));
            return "proleak/icons/" + pid + "/" + Path.GetFileName(path);
        })))["registry"]).Select(Obj).Single(e => e["id"] as string == id);

    [Fact]
    public void ARegistryPluginsIconNameAndAuthorComeFromItsApprovedCommit()
    {
        _fetch.Set(Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0")), Yml("kidev.names", "1.2.0").Replace("name: kidev.names", "name: Names") + "icon: art/icon.png\n");
        _fetch.Responses[Distributor.IconUrl("kidev/names", C("kidev/names", "1.2.0"), "art/icon.png")] = PngBytes;
        var d = Make();
        d.Start();
        d.Browse();
        var shared = new List<(string, string)>();
        var entry = EntryShared(d, "kidev.names", shared);
        Assert.Equal(("Names", "a"), (entry["name"], entry["author"]));
        Assert.Equal("proleak/icons/kidev.names/kidev.names-1.2.0.png", entry["icon"]);
        Assert.Equal(PngBytes, File.ReadAllBytes(Assert.Single(shared).Item2));
    }

    [Fact]
    public void APluginWithoutAnIconFetchesNoPicture()
    {
        var d = Make();
        d.Start();
        d.Browse();
        var shared = new List<(string, string)>();
        Assert.Null(EntryShared(d, "kidev.names", shared)["icon"]);
        Assert.Empty(shared);
        Assert.DoesNotContain(_fetch.Calls, url => url.Contains(".png", StringComparison.Ordinal));
    }

    [Fact]
    public void AnIconThatIsNoPictureIsLeftOut()
    {
        _fetch.Set(Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0")), Yml("kidev.names", "1.2.0") + "icon: icon.png\n");
        _fetch.Set(Distributor.IconUrl("kidev/names", C("kidev/names", "1.2.0"), "icon.png"), "<script>alert(1)</script>");
        var d = Make();
        d.Start();
        d.Browse();
        var shared = new List<(string, string)>();
        Assert.Null(EntryShared(d, "kidev.names", shared)["icon"]);
        Assert.Empty(shared);
        // The rest of the entry is unharmed.
        Assert.Equal("1.2.0", Entry(d, "kidev.names")["latest"]);
    }

    [Fact]
    public void AFailedLookupIsTriedAgain()
    {
        var url = Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0"));
        var release = _fetch.Responses[url];
        _fetch.Responses.Remove(url);
        var d = Make();
        d.Start();
        d.Browse();
        Assert.Contains("lookup failed", Entry(d, "kidev.names")["reason"] as string);
        d.Browse();
        Assert.Single(_fetch.Calls, url);                     // not again while the page redraws
        _fetch.Responses[url] = release;
        _now = _now.AddMinutes(2);
        d.Browse();
        Assert.Equal("1.2.0", Entry(d, "kidev.names")["latest"]);
    }

    [Fact]
    public void InstallFetchesAgainAfterAFailedLookup()
    {
        var url = Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0"));
        var release = _fetch.Responses[url];
        _fetch.Responses.Remove(url);
        var d = Make();
        d.Start();
        d.Browse();
        _fetch.Responses[url] = release;
        Assert.Null(d.Install("kidev.names"));
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
    }

    [Fact]
    public void APluginInstallsFromItsApprovedCommit()
    {
        var d = Make();
        d.Start();
        var changes = 0;
        d.Changed += () => changes++;
        Assert.Null(d.Install("kidev.names"));
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
        Assert.False(File.Exists(Path.Combine(Plugins, "kidev.names", "run.exe")));
        var source = new PluginFolders(Path.Combine(Game, "ProLeak")).ReadSource("kidev.names");
        Assert.Equal("kidev/names", source!.Repo);
        Assert.Equal(C("kidev/names", "1.2.0"), source.Commit);
        Assert.Contains(Distributor.ArchiveUrl("kidev/names", C("kidev/names", "1.2.0")), _fetch.Calls);
        Assert.DoesNotContain(_fetch.Calls, c => c.StartsWith("https://api.github.com/repos/kidev/", StringComparison.Ordinal));
        Assert.Equal(new[] { "kidev.names" }, _host.Replaced);
        Assert.Equal("1.2.0", Entry(d, "kidev.names")["installed"]);
        Assert.Equal("true", Plugin(d, "kidev.names")["from_registry"]);
        Assert.Null(Plugin(d, "kidev.names")["update"]);
        Assert.True(changes >= 2);
        Assert.Contains(_log, l => l.Contains("run.exe"));
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "staging", "kidev.names")));
    }

    private const string BundleUrl = "https://example.org/bundles/kidev.names-1.3.0.bundle";
    private static readonly byte[] Built = Encoding.UTF8.GetBytes("UnityFS the built bundle");

    // Version 1.3.0 of kidev.names, whose sources hold a bundle folder; approved with the bundle
    // the registry built (`recorded`), which the registry serves as `served`.
    private void PublishWithBundle(byte[]? recorded, byte[]? served)
    {
        PublishPlugin("kidev/names", "kidev.names", "1.3.0");
        var commit = C("kidev/names", "1.3.0");
        _fetch.Responses[Distributor.ArchiveUrl("kidev/names", commit)] = Zip(($"names-{commit}/plugin.yml", Yml("kidev.names", "1.3.0")),
            ($"names-{commit}/main.py", "v = '1.3.0'"), ($"names-{commit}/bundle/Lanes/Water.shader", "Shader \"Water\" {}"));
        if (recorded != null) { Approve("kidev.names", "1.3.0", new RegistryBundle(BundleUrl, Sha256Sums.Hex(recorded), recorded.Length)); }
        if (served != null) { _fetch.Responses[BundleUrl] = served; }
    }

    [Fact]
    public void APluginInstallsWithTheBundleTheRegistryBuilt()
    {
        PublishWithBundle(Built, Built);
        var d = Make();
        d.Start();
        Assert.Null(d.Install("kidev.names"));
        Assert.Equal("v = '1.3.0'", LiveCode("kidev.names"));
        Assert.Equal(Built, File.ReadAllBytes(Path.Combine(Plugins, "kidev.names", "plugin.bundle")));
        Assert.False(Directory.Exists(Path.Combine(Plugins, "kidev.names", "bundle")));
    }

    [Fact]
    public void ABundleThatIsNotTheOneTheRegistryBuiltRefusesTheInstall()
    {
        var other = Built.ToArray();
        other[^1] ^= 1;
        PublishWithBundle(Built, other);
        var d = Make();
        d.Start();
        Assert.Null(d.Install("kidev.names"));
        Assert.Contains("checksum", Entry(d, "kidev.names")["error"] as string);
        Assert.False(File.Exists(Path.Combine(Plugins, "kidev.names", "plugin.bundle")));
    }

    [Fact]
    public void APluginWithABundleFolderWaitsForTheRegistryToBuildIt()
    {
        PublishWithBundle(null, null);
        var d = Make();
        d.Start();
        Assert.Null(d.Install("kidev.names"));
        Assert.Contains("not built its bundle yet", Entry(d, "kidev.names")["error"] as string);
        Assert.False(File.Exists(Path.Combine(Plugins, "kidev.names", "main.py")));
    }

    [Fact]
    public void UninstallRemovesAnInstalledPluginsFolder()
    {
        var d = Make();
        d.Start();
        Assert.Null(d.Install("kidev.names"));
        Assert.Null(d.Uninstall("kidev.names"));
        Assert.Equal(new[] { "kidev.names" }, _host.Removed);
        Assert.False(Directory.Exists(Path.Combine(Plugins, "kidev.names")));
        Assert.Null(Entry(d, "kidev.names")["installed"]);
    }

    [Fact]
    public void UninstallRemovesAPluginPutInByHand()
    {
        var d = Make();
        d.Start();
        Directory.CreateDirectory(Path.Combine(Plugins, "kidev.hand"));
        File.WriteAllText(Path.Combine(Plugins, "kidev.hand", "plugin.yml"), Yml("kidev.hand", "0.1.0"));
        Assert.Null(d.Uninstall("kidev.hand"));
        Assert.False(Directory.Exists(Path.Combine(Plugins, "kidev.hand")));
    }

    [Fact]
    public void UninstallRefusesWhatIsNotThereAndSaysWhyFilesStayed()
    {
        var d = Make();
        d.Start();
        Assert.Equal("kidev.names is not installed", d.Uninstall("kidev.names"));
        Assert.Empty(_host.Removed);
        Assert.Null(d.Install("kidev.names"));
        _host.RemoveFails = "could not remove its files: in use";
        Assert.Null(d.Uninstall("kidev.names"));
        Assert.True(Directory.Exists(Path.Combine(Plugins, "kidev.names")));
        Assert.Equal("could not remove its files: in use", Plugin(d, "kidev.names")["error"]);
    }

    [Fact]
    public void TheArchiveIsCheckedAgainEvenWhenTheTagWasCompatible()
    {
        PublishPlugin("kidev/names", "kidev.names", "1.2.0", archiveYml: Yml("kidev.names", "1.2.0", ">=0.9"));
        var d = Make();
        d.Start();
        d.Browse();
        Assert.Null(d.Install("kidev.names"));
        Assert.Contains("needs ProLeak >=0.9", Entry(d, "kidev.names")["error"] as string);
        Assert.False(Directory.Exists(Path.Combine(Plugins, "kidev.names")));
        Assert.Empty(_host.Replaced);
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "staging", "kidev.names")));
    }

    [Fact]
    public void UpdateReplacesTheInstalledVersion()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make();
        d.Start();
        Assert.Null(d.Update("kidev.names"));
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
        Assert.Null(Plugin(d, "kidev.names")["update"]);
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "previous", "kidev.names")));
    }

    [Fact]
    public void AFailedLoadRollsBackToThePreviousVersion()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        _host.Failing.Add("kidev.names");
        var d = Make();
        d.Start();
        Assert.Null(d.Update("kidev.names"));
        Assert.Equal("v = '1.0.0'", LiveCode("kidev.names"));
        Assert.Contains("faulted", Plugin(d, "kidev.names")["error"] as string);
        Assert.Equal("1.2.0", Plugin(d, "kidev.names")["update"]);
    }

    [Fact]
    public void ASecondRequestForTheSamePluginWaitsForTheFirst()
    {
        var d = Make();
        d.Start();
        _fetch.Defer = true;
        Assert.Null(d.Install("kidev.names"));
        Assert.Contains("busy", d.Install("kidev.names"));
        Assert.Equal("true", Entry(d, "kidev.names")["busy"]);
        while (_fetch.Pending.Count > 0)
        {
            var next = _fetch.Pending[0];
            _fetch.Pending.RemoveAt(0);
            next();
        }
        Assert.Equal("false", Entry(d, "kidev.names")["busy"]);
        Assert.Single(_host.Replaced);
        _fetch.Defer = false;
        Assert.Contains("already installed", d.Install("kidev.names"));   // free again once the first finished
    }

    [Fact]
    public void ASecondProLeakUpdateWaitsForTheFirst()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        _fetch.Defer = true;
        Assert.Null(d.UpdateCore());
        Assert.Contains("busy", d.UpdateCore());
        Assert.Equal("updating", Core(d)["state"]);
    }

    // The game's start waits for the startup checks: the registry, ProLeak's release and the
    // installed registry plugins' releases.
    [Fact]
    public void TheStartupChecksRunUntilEveryAnswerIsIn()
    {
        var d = Make();
        _fetch.Defer = true;
        d.Start();
        Assert.True(d.Checking);
        while (_fetch.Pending.Count > 0)
        {
            Assert.True(d.Checking);
            var next = _fetch.Pending[0];
            _fetch.Pending.RemoveAt(0);
            next();
        }
        Assert.False(d.Checking);
    }

    [Fact]
    public void FailedStartupChecksAreOverToo()
    {
        _fetch.Responses.Clear();
        var d = Make();
        d.Start();
        Assert.False(d.Checking);
    }

    [Fact]
    public void EachFailedStartupCheckSaysWhy()
    {
        _fetch.Responses.Clear();
        var d = Make();
        d.Start();
        Assert.Contains(d.CheckFailures, f => f.StartsWith("the plugin registry could not be reached", StringComparison.Ordinal));
        Assert.Contains(d.CheckFailures, f => f.StartsWith("ProLeak's latest release could not be looked up", StringComparison.Ordinal));
        Assert.StartsWith("ProLeak's latest release could not be looked up", Core(d)["check_error"] as string);
    }

    [Fact]
    public void StartupChecksThatAnsweredLeaveNoFailure()
    {
        var d = Make();
        d.Start();
        Assert.Empty(d.CheckFailures);
        Assert.Null(Core(d)["check_error"]);
    }

    [Fact]
    public void UpdateNeedsTheInstalledPlugin()
    {
        var d = Make();
        d.Start();
        Assert.Contains("not installed", d.Update("kidev.names"));
        Assert.Empty(_host.Replaced);
    }

    [Fact]
    public void InstallRefusesAPluginFromAnotherRepo()
    {
        InstallByHand("kidev.names", "1.0.0", "fork/names", C("fork/names", "1.0.0"));
        var d = Make();
        d.Start();
        Assert.Contains("another repo", d.Install("kidev.names"));
        Assert.Equal("v = '1.0.0'", LiveCode("kidev.names"));
    }

    [Fact]
    public void InstallRefusesAnIdAPluginCopiedByHandUses()
    {
        InstallByHand("kidev.names", "0.5.0");
        var d = Make();
        d.Start();
        Assert.Contains("by hand", d.Install("kidev.names"));
        Assert.Contains("by hand", d.Update("kidev.names"));
        Assert.Equal("v = '0.5.0'", LiveCode("kidev.names"));
    }

    [Fact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public void AnInstallThatCannotCleanUpStillFinishes()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        File.WriteAllText(Path.Combine(Plugins, "kidev.names", "keep.txt"), "x");
        var d = Make();
        d.Start();
        var locked = Path.Combine(Game, "ProLeak", "previous", "kidev.names");
        _host.OnSwapped = () => File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Assert.Null(d.Update("kidev.names"));
            Assert.Equal("false", Plugin(d, "kidev.names")["busy"]);
            Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
            Assert.Contains(_log, l => l.Contains("previous"));
        }
        finally
        {
            File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Theory]
    [InlineData("nope", "not in the registry")]
    public void InstallRefusesUnknownIds(string id, string reason)
    {
        var d = Make();
        d.Start();
        Assert.Contains(reason, d.Install(id));
    }

    [Fact]
    public void RequestsBeforeTheRegistryLoadsAreRefused() => Assert.Contains("registry", Make().Install("kidev.names"));

    private static string Sha(byte[] data)
    {
        using var sha = SHA256.Create();
        return string.Concat(sha.ComputeHash(data).Select(b => b.ToString("x2")));
    }

    private byte[] PublishCore(string version, bool goodSum = true, RSA? signer = null, bool signed = true)
    {
        var zip = Zip(("BepInEx/plugins/ProLeak/ProLeak.Core.dll", "core-" + version), ("ProLeak/lib/proleak/__init__.py", "init-" + version),
            ("ProLeak/plugins/", ""), ("BepInEx/core/BepInEx.dll", "not ours"));
        var tag = "v" + version;
        var name = $"ProLeak_{version}.zip";
        var assets = signed ? new[] { name, "SHA256SUMS", "SHA256SUMS.sig" } : new[] { name, "SHA256SUMS" };
        _fetch.Set(Distributor.ReleaseUrl(CoreRepo), ReleaseJson(CoreRepo, tag, assets));
        _fetch.Responses[$"https://github.com/{CoreRepo}/releases/download/{tag}/{name}"] = zip;
        var sums = Encoding.UTF8.GetBytes($"{(goodSum ? Sha(zip) : Sha(new byte[] { 0 }))}  {name}\n");
        _fetch.Responses[$"https://github.com/{CoreRepo}/releases/download/{tag}/SHA256SUMS"] = sums;
        _fetch.Responses[$"https://github.com/{CoreRepo}/releases/download/{tag}/SHA256SUMS.sig"] =
            (signer ?? Signer).SignData(sums, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return zip;
    }

    private void InstallCore()
    {
        var core = Path.Combine(Game, "BepInEx", "plugins", "ProLeak");
        Directory.CreateDirectory(core);
        File.WriteAllText(Path.Combine(core, "ProLeak.Core.dll"), "core-0.3.0");
    }

    [Fact]
    public void ANewerProLeakIsOffered()
    {
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        Assert.Equal("0.3.0", Core(d)["current"]);
        Assert.Equal("0.4.0", Core(d)["latest"]);
        Assert.Equal($"https://github.com/{CoreRepo}/releases/tag/v0.4.0", Core(d)["notes"]);
        Assert.Equal("idle", Core(d)["state"]);
    }

    [Fact]
    public void TheSameProLeakIsNotOffered()
    {
        var d = Make();
        d.Start();
        Assert.Null(Core(d)["latest"]);
        Assert.Contains("no newer", d.UpdateCore());
    }

    [Fact]
    public void UpdateCoreSwapsFilesAndAsksForARestart()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        Assert.False(d.RestartPending);
        Assert.Null(d.UpdateCore());
        Assert.Equal("restart", Core(d)["state"]);
        Assert.True(d.RestartPending);
        Assert.Equal("core-0.4.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.False(File.Exists(Path.Combine(Game, "BepInEx", "core", "BepInEx.dll")));
        Assert.Contains("restart", d.UpdateCore());
    }

    [Fact]
    public void UpdateCoreRefusesAChecksumMismatch()
    {
        InstallCore();
        PublishCore("0.4.0", goodSum: false);
        var d = Make();
        d.Start();
        Assert.Null(d.UpdateCore());
        Assert.Equal("failed", Core(d)["state"]);
        Assert.False(d.RestartPending);
        Assert.Contains("checksum", Core(d)["error"] as string);
        Assert.Equal("core-0.3.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "update")));
    }

    [Fact]
    public void AProLeakReleaseSignedByAnotherKeyIsRefused()
    {
        InstallCore();
        using var stranger = RSA.Create(3072);
        PublishCore("0.4.0", signer: stranger);
        var d = Make();
        d.Start();
        Assert.Null(d.UpdateCore());
        Assert.Equal("failed", Core(d)["state"]);
        Assert.Contains("signature", Core(d)["error"] as string);
        Assert.Equal("core-0.3.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.DoesNotContain(_fetch.Calls, c => c.EndsWith("ProLeak_0.4.0.zip", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnsignedProLeakReleaseIsNotOffered()
    {
        PublishCore("0.4.0", signed: false);
        var d = Make();
        d.Start();
        Assert.Null(Core(d)["latest"]);
        Assert.Contains(_log, l => l.Contains("SHA256SUMS.sig"));
    }

    [Fact]
    public void ABuildWithoutReleaseKeysCannotUpdateItself()
    {
        _keys = Array.Empty<ReleaseKey>();
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        Assert.Equal("0.4.0", Core(d)["latest"]);
        Assert.Contains("installer", d.UpdateCore());
        Assert.DoesNotContain(_fetch.Calls, c => c.Contains("/releases/download/"));
    }

    [Fact]
    public void ACoreOnlyCheckInstallsANewerProLeakAndLeavesThePluginsAlone()
    {
        InstallCore();
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        PublishCore("0.4.0");
        var notices = new List<UpdateNotice>();
        var d = Make(applyUpdates: true);
        d.Updated += notices.Add;
        d.StartCoreOnly();
        Assert.True(d.RestartPending);
        Assert.Equal("core-0.4.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.Equal("ProLeak updated to 0.4.0", Assert.Single(notices).Header);
        _now = _now.AddMinutes(5);
        d.Recheck();
        Assert.DoesNotContain(AuthUrl, _fetch.Calls);
        Assert.DoesNotContain(RegUrl, _fetch.Calls);
        Assert.Empty(_host.Replaced);
    }

    [Fact]
    public void ACoreOnlyCheckWithoutReleaseKeysInstallsNothing()
    {
        _keys = Array.Empty<ReleaseKey>();
        InstallCore();
        PublishCore("0.4.0");
        var d = Make(applyUpdates: true);
        d.StartCoreOnly();
        Assert.False(d.RestartPending);
        Assert.Equal("core-0.3.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.DoesNotContain(_fetch.Calls, c => c.Contains("/releases/download/"));
    }

    [Fact]
    public void AFileAtACommitIsReadOnce()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        Make().Start();
        var url = Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0"));
        _now = _now.AddDays(20);
        var d = Make();
        d.Start();
        Assert.Single(_fetch.Calls, url);
        Assert.Equal("1.2.0", Plugin(d, "kidev.names")["update"]);
    }

    [Fact]
    public void EachStartAsksWhetherTheRegistryChanged()
    {
        Make().Start();
        Approve("kidev.names", "1.3.0");
        PublishPlugin("kidev/names", "kidev.names", "1.3.0");
        var d = Make();
        d.Start();
        d.Browse();
        Assert.Equal("1.3.0", Entry(d, "kidev.names")["latest"]);
        Assert.Equal(2, _fetch.Calls.Count(c => c == RegUrl));
        Assert.Contains(AuthUrl, _fetch.Unchanged);
        Assert.DoesNotContain(RegUrl, _fetch.Unchanged);
    }

    [Fact]
    public void AnUnchangedRegistryIsServedFromTheSavedCopy()
    {
        Make().Start();
        var d = Make();
        d.Start();
        d.Browse();
        Assert.Contains(RegUrl, _fetch.Unchanged);
        Assert.Equal("1.2.0", Entry(d, "kidev.names")["latest"]);
        Assert.Null(Status(d)["error"]);
    }

    [Fact]
    public void AnUnchangedReleaseCostsNoApiRequest()
    {
        var api = Distributor.ReleaseUrl(CoreRepo);
        Make().Start();
        var d = Make();
        d.Start();
        Assert.Equal(2, _fetch.Located.Count(c => c == Distributor.LatestPageUrl(CoreRepo)));
        Assert.Single(_fetch.Calls, api);
        Assert.Null(Core(d)["check_error"]);
    }

    [Fact]
    public void ANewReleaseTagAsksTheApi()
    {
        var api = Distributor.ReleaseUrl(CoreRepo);
        Make().Start();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        Assert.Equal(2, _fetch.Calls.Count(c => c == api));
        Assert.Equal("0.4.0", Core(d)["latest"]);
    }

    [Fact]
    public void WhenGitHubIsDownTheSavedAnswersStandIn()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        PublishCore("0.4.0");
        Make().Start();
        _fetch.Down.UnionWith(new[] { AuthUrl, RegUrl, Distributor.LatestPageUrl(CoreRepo), Distributor.ReleaseUrl(CoreRepo) });
        var d = Make();
        d.Start();
        Assert.False(d.Checking);
        Assert.Empty(d.CheckFailures);
        Assert.Equal("1.2.0", Plugin(d, "kidev.names")["update"]);
        Assert.Equal("0.4.0", Core(d)["latest"]);
        Assert.Contains(_log, l => l.StartsWith("kept the saved answer of " + RegUrl, StringComparison.Ordinal));
    }

    [Fact]
    public void WhenGitHubIsDownWithoutSavedAnswersTheChecksFail()
    {
        _fetch.Down.UnionWith(new[] { AuthUrl, RegUrl, Distributor.LatestPageUrl(CoreRepo), Distributor.ReleaseUrl(CoreRepo) });
        var d = Make();
        d.Start();
        Assert.False(d.Checking);
        Assert.Contains(d.CheckFailures, f => f.StartsWith("the plugin registry could not be reached (timed out)", StringComparison.Ordinal));
        Assert.Contains(d.CheckFailures, f => f.StartsWith("ProLeak's latest release could not be looked up (timed out)", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnreadableReleasePageServesTheSavedRelease()
    {
        Make().Start();
        _fetch.Down.Add(Distributor.LatestPageUrl(CoreRepo));
        var d = Make();
        d.Start();
        Assert.Single(_fetch.Calls, Distributor.ReleaseUrl(CoreRepo));
        Assert.Null(Core(d)["check_error"]);
    }

    [Fact]
    public void AnUnreadableReleasePageWithoutASavedReleaseAsksTheApi()
    {
        _fetch.Down.Add(Distributor.LatestPageUrl(CoreRepo));
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        Assert.Single(_fetch.Calls, Distributor.ReleaseUrl(CoreRepo));
        Assert.Equal("0.4.0", Core(d)["latest"]);
    }

    [Fact]
    public void ARepoWithoutAReleaseIsToldWithoutTheApi()
    {
        Make(dev: true).Import(DevFolder("dev.thing", "1.0.0", "me/thing"));
        _fetch.NoRelease.Add("me/thing");
        var d = Make(dev: true);
        d.Start();
        Assert.DoesNotContain(Distributor.ReleaseUrl("me/thing"), _fetch.Calls);
        Assert.Contains("no release", Plugin(d, "dev.thing")["check_error"] as string);
    }

    [Fact]
    public void TheMainMenuChecksAgain()
    {
        InstallByHand("kidev.names", "1.2.0", "kidev/names", C("kidev/names", "1.2.0"));
        var d = Make(applyUpdates: true);
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        Assert.Empty(_host.Replaced);
        PublishPlugin("kidev/names", "kidev.names", "1.3.0");
        PublishCore("0.4.0");
        _now = _now.AddMinutes(2);
        d.Recheck();
        Assert.Equal("1.3.0", Entry(d, "kidev.names")["latest"]);
        Assert.Equal("0.4.0", Core(d)["latest"]);
        Assert.Equal("restart", Core(d)["state"]);
        Assert.Equal(new[] { "ProLeak updated to 0.4.0" }, notices.Select(n => n.Header));
    }

    [Fact]
    public void TheMainMenuAppliesAPluginUpdate()
    {
        InstallByHand("kidev.names", "1.2.0", "kidev/names", C("kidev/names", "1.2.0"));
        var d = Make(applyUpdates: true);
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        PublishPlugin("kidev/names", "kidev.names", "1.3.0");
        _now = _now.AddMinutes(2);
        d.Recheck();
        Assert.Equal("v = '1.3.0'", LiveCode("kidev.names"));
        Assert.Equal(new[] { "kidev.names updated to 1.3.0" }, notices.Select(n => n.Header));
    }

    [Fact]
    public void ARecheckWithinAMinuteOfTheLastCheckIsSkipped()
    {
        var d = Make();
        d.Start();
        var calls = _fetch.Calls.Count + _fetch.Located.Count;
        _now = _now.AddSeconds(50);
        d.Recheck();
        Assert.Equal(calls, _fetch.Calls.Count + _fetch.Located.Count);
    }

    [Fact]
    public void ARecheckWaitsForTheRunningCheck()
    {
        var d = Make();
        _fetch.Defer = true;
        d.Start();
        var calls = _fetch.Calls.Count + _fetch.Located.Count;
        _now = _now.AddMinutes(2);
        d.Recheck();
        Assert.Equal(calls, _fetch.Calls.Count + _fetch.Located.Count);
    }

    [Fact]
    public void ARecheckBeforeTheStartDoesNothing()
    {
        Make().Recheck();
        Assert.Empty(_fetch.Calls);
        Assert.Empty(_fetch.Located);
    }

    [Fact]
    public void ARecheckDoesNotUpdateProLeakAgain()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make(applyUpdates: true);
        d.Start();
        Assert.Equal("restart", Core(d)["state"]);
        _now = _now.AddMinutes(2);
        d.Recheck();
        Assert.Single(_fetch.Calls, c => c.EndsWith("/ProLeak_0.4.0.zip", StringComparison.Ordinal));
        Assert.DoesNotContain(_log, l => l.StartsWith("ProLeak update:", StringComparison.Ordinal));
    }

    // A plugin.yml from the cache answers at once; the updates wait until every installed
    // plugin's lookup is in, even when ProLeak's own check answered first.
    [Fact]
    public void LookupsFromTheCacheWaitForEachOtherBeforeUpdating()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        PublishPlugin("someone/mine", "mine", "1.0.0");
        InstallByHand("mine", "0.9.0", "someone/mine", C("someone/mine", "0.9.0"));
        Make().Start();
        var d = Make(applyUpdates: true);
        _fetch.Defer = true;
        d.Start();
        var core = _fetch.Pending[_fetch.Pending.Count - 1];
        _fetch.Pending.Remove(core);
        core();
        while (_fetch.Pending.Count > 0)
        {
            var next = _fetch.Pending[0];
            _fetch.Pending.RemoveAt(0);
            next();
        }
        Assert.Equal(new[] { "kidev.names", "mine" }, _host.Replaced.OrderBy(id => id, StringComparer.Ordinal));
    }

    [Fact]
    public void LocalFilesAreReadEveryTime()
    {
        var url = Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0"), "/r");
        _fetch.Set(url, Yml("kidev.names", "1.2.0"));
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        Distributor Local() => new(new DistributorOptions
        {
            GameRoot = Game, CoreVersion = SemVer.Parse("0.3.0"), CoreRepo = CoreRepo, AuthorityUrl = AuthUrl,
            AllowFile = true, ReleasesOverride = "/r", Clock = () => _now, Log = _log.Add,
        }, _fetch, _host, _worker);
        Local().Start();
        Local().Start();
        Assert.Equal(2, _fetch.Calls.Count(c => c == url));
    }

    [Fact]
    public void AnInvalidAnswerIsNotCached()
    {
        _fetch.Set(RegUrl, "<html>sign in to the wifi</html>");
        Make().Start();
        _fetch.Set(RegUrl, Registry.Write(Array.Empty<RegistryEntry>()));
        var d = Make();
        d.Start();
        Assert.Null(Status(d)["error"]);
        Assert.Equal(2, _fetch.Calls.Count(c => c == RegUrl));
    }

    [Fact]
    public void CacheEntriesUnusedForAMonthAreDropped()
    {
        var old = Distributor.ManifestUrl("kidev/names", C("kidev/names", "1.2.0"));
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        Make().Start();
        var cache = Path.Combine(Game, "ProLeak", "cache", "registry.json");
        PublishPlugin("kidev/names", "kidev.names", "1.3.0");
        _now = _now.AddDays(29);
        Make().Start();
        Assert.Contains(old, File.ReadAllText(cache));
        _now = _now.AddDays(2);
        Make().Start();
        Assert.DoesNotContain(old, File.ReadAllText(cache));
        Assert.Contains(AuthUrl, File.ReadAllText(cache));
    }

    [Fact]
    public void PluginInstallsWaitForTheRestartAfterAProLeakUpdate()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        Assert.Null(d.UpdateCore());
        Assert.Contains("restart", d.Install("kidev.names"));
        Assert.Empty(_host.Replaced);
    }

    [Fact]
    public void PluginInstallsWaitWhileProLeakUpdates()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        _worker.Defer = true;
        Assert.Null(d.UpdateCore());
        Assert.Contains("ProLeak is updating", d.Install("kidev.names"));
        _worker.Pump();
        Assert.Empty(_host.Replaced);
    }

    [Fact]
    public void AProLeakUpdateWaitsForPluginInstalls()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        _worker.Defer = true;
        Assert.Null(d.Install("kidev.names"));
        Assert.Contains("plugin", d.UpdateCore());
        _worker.Pump();
        Assert.Equal(new[] { "kidev.names" }, _host.Replaced);
        Assert.Null(d.UpdateCore());                          // free once the install finished
    }

    [Fact]
    public void AnUpToDatePluginIsNotReinstalled()
    {
        InstallByHand("kidev.names", "1.2.0", "kidev/names", C("kidev/names", "1.2.0"));
        var d = Make();
        d.Start();
        Assert.Contains("already installed", d.Install("kidev.names"));
        Assert.Contains("already installed", d.Update("kidev.names"));
        Assert.Empty(_host.Replaced);
    }

    [Fact]
    public void AnOlderApprovedVersionIsNotADowngrade()
    {
        InstallByHand("kidev.names", "1.5.0", "kidev/names", C("kidev/names", "1.5.0"));
        var d = Make();
        d.Start();
        Assert.Null(Plugin(d, "kidev.names")["update"]);
        Assert.Contains("1.5.0 is already installed", d.Update("kidev.names"));
        Assert.Equal("v = '1.5.0'", LiveCode("kidev.names"));
    }

    [Fact]
    public void APluginInstallUnpacksOffTheMainThread()
    {
        var d = Make();
        d.Start();
        _worker.Defer = true;
        Assert.Null(d.Install("kidev.names"));
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "staging", "kidev.names")));
        Assert.Empty(_host.Replaced);
        Assert.Single(_worker.Held);
        _worker.Pump();
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
    }

    [Fact]
    public void AProLeakUpdateHashesAndSwapsOffTheMainThread()
    {
        InstallCore();
        PublishCore("0.4.0");
        var d = Make();
        d.Start();
        _worker.Defer = true;
        Assert.Null(d.UpdateCore());
        Assert.Equal("core-0.3.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
        Assert.Equal("updating", Core(d)["state"]);
        _worker.Pump();
        Assert.Equal("restart", Core(d)["state"]);
        Assert.Equal("core-0.4.0", File.ReadAllText(Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll")));
    }

    [Fact]
    public void AnUnexpectedErrorOnTheWorkerEndsTheInstall()
    {
        var d = Make();
        d.Start();
        File.WriteAllText(Path.Combine(Game, "ProLeak", "staging"), "a file where the folder goes");
        Assert.Null(d.Install("kidev.names"));
        Assert.Equal("false", Entry(d, "kidev.names")["busy"]);
        Assert.NotNull(Entry(d, "kidev.names")["error"]);
    }

    [Fact]
    public void ACorruptCacheIsIgnored()
    {
        Directory.CreateDirectory(Path.Combine(Game, "ProLeak", "cache"));
        File.WriteAllText(Path.Combine(Game, "ProLeak", "cache", "registry.json"), "{nope");
        var d = Make();
        d.Start();
        Assert.Null(Status(d)["error"]);
    }

    [Fact]
    public void TheReleasesOverrideReadsALocalFolder()
    {
        var c = new string('c', 40);
        Assert.Equal("file:///r/LegionTD2-Modding/ProLeak/release.json", Distributor.ReleaseUrl(CoreRepo, "/r"));
        Assert.Equal($"file:///r/kidev/names/{c}/plugin.yml", Distributor.ManifestUrl("kidev/names", c, "/r"));
        Assert.Equal($"file:///r/kidev/names/{c}.zip", Distributor.ArchiveUrl("kidev/names", c, "/r"));
        Assert.Equal($"file:///r/kidev/names/{c}/art/i.png", Distributor.IconUrl("kidev/names", c, "art/i.png", "/r"));
        Assert.Equal($"https://raw.githubusercontent.com/kidev/names/{c}/plugin.yml", Distributor.ManifestUrl("kidev/names", c));
        Assert.Equal($"https://codeload.github.com/kidev/names/zip/{c}", Distributor.ArchiveUrl("kidev/names", c));
    }

    [Fact]
    public void AnUpdateIsTheRegistrysLatestVersion()
    {
        PublishPlugin("kidev/names", "kidev.names", "1.1.0");
        InstallByHand("kidev.names", "1.1.0", "kidev/names", C("kidev/names", "1.1.0"));
        var d = Make();
        d.Start();
        Assert.Equal("1.2.0", Plugin(d, "kidev.names")["update"]);
        Assert.Null(d.Update("kidev.names"));
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
        Assert.Equal(C("kidev/names", "1.2.0"), new PluginFolders(Path.Combine(Game, "ProLeak")).ReadSource("kidev.names")!.Commit);
    }

    [Fact]
    public void APluginYmlWhoseVersionIsNotTheApprovedOneIsRefused()
    {
        PublishPlugin("kidev/names", "kidev.names", "1.2.0", archiveYml: Yml("kidev.names", "1.1.0"));
        var d = Make();
        d.Start();
        Assert.Null(d.Install("kidev.names"));
        Assert.Contains("is not the approved 1.2.0", Entry(d, "kidev.names")["error"] as string);
        Assert.False(Directory.Exists(Path.Combine(Plugins, "kidev.names")));
    }

    [Fact]
    public void ASourceFileWithoutACommitIsNotFromTheRegistry()
    {
        InstallByHand("kidev.names", "1.1.0");
        File.WriteAllText(Path.Combine(Plugins, "kidev.names", PluginFolders.SourceFile), "{\"repo\": \"kidev/names\", \"tag\": \"v1.1.0\"}");
        var d = Make();
        d.Start();
        Assert.Equal("false", Plugin(d, "kidev.names")["from_registry"]);
    }

    [Fact]
    public void AtStartEveryInstalledPluginWithAnApprovedUpdateUpdates()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        PublishPlugin("someone/mine", "mine", "1.0.0");
        InstallByHand("mine", "1.0.0", "someone/mine", C("someone/mine", "1.0.0"));
        var d = Make(applyUpdates: true);
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        Assert.Equal(new[] { "kidev.names" }, _host.Replaced);
        Assert.Equal("v = '1.2.0'", LiveCode("kidev.names"));
        var notice = Assert.Single(notices);
        Assert.Equal(("kidev.names updated to 1.2.0", "Notes for 1.2.0."), (notice.Header, notice.Text));
    }

    [Fact]
    public void AnUpdateThatNeedsANewerProLeakWaits()
    {
        PublishPlugin("kidev/names", "kidev.names", "1.3.0", range: ">=0.9");
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make(applyUpdates: true);
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        Assert.Empty(_host.Replaced);
        Assert.Empty(notices);
        Assert.Contains("needs ProLeak", Entry(d, "kidev.names")["reason"] as string);
    }

    [Fact]
    public void ANewerProLeakAppliesAtStartAndPluginsWaitForTheRestart()
    {
        InstallCore();
        PublishCore("0.4.0");
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make(applyUpdates: true);
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        Assert.Equal("restart", Core(d)["state"]);
        Assert.Empty(_host.Replaced);
        var notice = Assert.Single(notices);
        Assert.Equal("ProLeak updated to 0.4.0", notice.Header);
        Assert.Equal("Restart the game to use it.", notice.Text);
        Assert.Equal("Restart the game", notice.Restart);
    }

    [Fact]
    public void WithoutUpdatesAtStartNothingIsReplaced()
    {
        InstallCore();
        PublishCore("0.4.0");
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        var d = Make();
        d.Start();
        Assert.Empty(_host.Replaced);
        Assert.Equal("idle", Core(d)["state"]);
    }

    [Fact]
    public void AFailedUpdateGivesNoNotice()
    {
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        _host.Failing.Add("kidev.names");
        var d = Make(applyUpdates: true);
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        Assert.Empty(notices);
        Assert.Contains("faulted", Plugin(d, "kidev.names")["error"] as string);
    }

    [Fact]
    public void AFreshInstallGivesNoUpdateNotice()
    {
        var d = Make();
        var notices = new List<UpdateNotice>();
        d.Updated += notices.Add;
        d.Start();
        Assert.Null(d.Install("kidev.names"));
        Assert.Empty(notices);
    }

    // A plugin's folder on the player's computer, outside the game.
    private string DevFolder(string id, string version, string? github = null)
    {
        var dir = Path.Combine(_dir, "work", id);
        Directory.CreateDirectory(Path.Combine(dir, ".git"));
        File.WriteAllText(Path.Combine(dir, "plugin.yml"), Yml(id, version) + (github == null ? "" : $"update:\n  github: {github}\n"));
        File.WriteAllText(Path.Combine(dir, "main.py"), "v = '" + version + "'");
        File.WriteAllText(Path.Combine(dir, "run.exe"), "MZ");
        File.WriteAllText(Path.Combine(dir, ".git", "HEAD.py"), "");
        return dir;
    }

    [Fact]
    public void ADevImportCopiesTheFolderIntoPluginsMarkedAsDev()
    {
        var d = Make(dev: true);
        string? finished = "not yet";
        Assert.Null(d.Import(DevFolder("dev.thing", "1.0.0"), e => finished = e));
        Assert.Null(finished);
        Assert.Equal(new[] { "dev.thing" }, _host.Replaced);
        Assert.Equal("v = '1.0.0'", LiveCode("dev.thing"));
        Assert.False(File.Exists(Path.Combine(Plugins, "dev.thing", "run.exe")));
        Assert.False(Directory.Exists(Path.Combine(Plugins, "dev.thing", ".git")));
        Assert.Equal("true", Plugin(d, "dev.thing")["dev"]);
        // Importing it again replaces it.
        Assert.Null(d.Import(DevFolder("dev.thing", "1.0.1")));
        Assert.Equal("v = '1.0.1'", LiveCode("dev.thing"));
    }

    [Fact]
    public void ADevImportRefusesTheGamesFoldersAnotherPluginsIdAndABadPluginYml()
    {
        var d = Make(dev: true);
        var inGame = Path.Combine(Game, "mine");
        Directory.CreateDirectory(inGame);
        File.WriteAllText(Path.Combine(inGame, "plugin.yml"), Yml("dev.in", "1.0.0"));
        Assert.Contains("game", d.Import(inGame));
        InstallByHand("kidev.names", "1.0.0", "kidev/names", C("kidev/names", "1.0.0"));
        Assert.Contains("already installed", d.Import(DevFolder("kidev.names", "2.0.0")));
        var bad = DevFolder("dev.bad", "1.0.0");
        File.WriteAllText(Path.Combine(bad, "plugin.yml"), "id: dev.bad\n");
        Assert.Contains("plugin.yml", d.Import(bad));
        Assert.Contains("developer mode", Make(dev: false).Import(DevFolder("dev.off", "1.0.0")));
        Assert.Empty(_host.Replaced);
    }

    [Fact]
    public void ADevPluginOffersItsNewerGithubReleaseAndUpdatesOnlyWhenAsked()
    {
        Make(dev: true).Import(DevFolder("dev.thing", "1.0.0", "me/thing"));
        _fetch.Set(Distributor.ReleaseUrl("me/thing"), ReleaseJson("me/thing", "v1.1.0"));
        _fetch.Responses["https://api.github.com/repos/me/thing/zipball/v1.1.0"] = Zip(
            ("me-thing-abc/plugin.yml", Yml("dev.thing", "1.1.0") + "update:\n  github: me/thing\n"), ("me-thing-abc/main.py", "v = '1.1.0'"));
        var d = Make(applyUpdates: true, dev: true);
        d.Start();
        Assert.Equal("1.1.0", Plugin(d, "dev.thing")["update"]);
        Assert.Equal("v = '1.0.0'", LiveCode("dev.thing"));
        Assert.Null(d.Update("dev.thing"));
        Assert.Equal("v = '1.1.0'", LiveCode("dev.thing"));
        Assert.Equal("true", Plugin(d, "dev.thing")["dev"]);
        Assert.Null(Plugin(d, "dev.thing")["update"]);
    }

    [Fact]
    public void WithoutDeveloperModeADevPluginIsNotCheckedForUpdates()
    {
        Make(dev: true).Import(DevFolder("dev.thing", "1.0.0", "me/thing"));
        _fetch.Set(Distributor.ReleaseUrl("me/thing"), ReleaseJson("me/thing", "v1.1.0"));
        var d = Make(dev: false);
        d.Start();
        Assert.DoesNotContain(Distributor.ReleaseUrl("me/thing"), _fetch.Calls);
        Assert.Null(Plugin(d, "dev.thing")["update"]);
    }

    [Fact]
    public void TheModsMenuRedrawingOnEachChangeLooksADevPluginUpOnlyOnce()
    {
        Make(dev: true).Import(DevFolder("dev.thing", "1.0.0", "me/thing"));
        var d = Make(dev: true);
        var redraws = 0;
        // The Mods menu asks for lookups each time it draws, and draws again on each change.
        d.Changed += () => { if (++redraws < 50) { d.Browse(); } };
        d.Browse();
        Assert.True(redraws < 50, $"redrew {redraws} times");
        Assert.Single(_fetch.Calls, c => c == Distributor.ReleaseUrl("me/thing"));
        // A failed lookup is tried again a minute later, as a registry plugin's is.
        _now = _now.AddMinutes(2);
        d.Browse();
        Assert.Equal(2, _fetch.Calls.Count(c => c == Distributor.ReleaseUrl("me/thing")));
    }
}

