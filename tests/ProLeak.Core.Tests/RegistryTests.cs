using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Distribution;
using ProLeak.Core.Text;
using Xunit;

namespace ProLeak.Core.Tests;

public class RegistryTests
{
    [Fact]
    public void JsonTreeReadsNestedValues()
    {
        var root = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(
            JsonTree.Parse("{\"a\": [1, \"x\", null, {\"b\": true}], \"c\": \"\"}"));
        var list = Assert.IsAssignableFrom<IReadOnlyList<object?>>(root["a"]);
        Assert.Equal("1", list[0]);
        Assert.Equal("x", list[1]);
        Assert.Null(list[2]);
        Assert.Equal("true", Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(list[3])["b"]);
        Assert.Equal("", root["c"]);
        Assert.Equal("null", Assert.IsAssignableFrom<IReadOnlyList<object?>>(JsonTree.Parse("[\"null\"]"))[0]);
    }

    [Fact]
    public void JsonTreeRefusesNonJson()
    {
        Assert.Throws<ArgumentException>(() => JsonTree.Parse("a: 1"));
        Assert.Throws<ArgumentException>(() => JsonTree.Parse(new string('[', 100) + new string(']', 100)));
    }

    [Fact]
    public void AuthorityGivesTheRegistryUrl()
    {
        var (url, donors, error) = Authority.Parse("{\"schema\": 1, \"registry\": \"https://example.org/plugins.json\"}", allowFile: false);
        Assert.Null(error);
        Assert.Equal("https://example.org/plugins.json", url);
        Assert.Null(donors);
    }

    [Fact]
    public void AuthorityGivesTheDonorsUrl()
    {
        var (_, donors, error) = Authority.Parse("{\"schema\": 1, \"registry\": \"https://example.org/p.json\", \"donors\": \"https://example.org/donors.json\"}", allowFile: false);
        Assert.Null(error);
        Assert.Equal("https://example.org/donors.json", donors);
    }

    [Theory]
    [InlineData("{\"schema\": 2, \"registry\": \"https://example.org/p.json\"}", "schema")]
    [InlineData("{\"registry\": \"https://example.org/p.json\"}", "schema")]
    [InlineData("{\"schema\": 1, \"registry\": \"http://example.org/p.json\"}", "https")]
    [InlineData("{\"schema\": 1, \"registry\": \"file:///tmp/p.json\"}", "https")]
    [InlineData("{\"schema\": 1}", "registry")]
    [InlineData("{\"schema\": 1, \"registry\": \"https://example.org/p.json\", \"donors\": \"http://example.org/d.json\"}", "donors URL must be https")]
    [InlineData("[1]", "object")]
    [InlineData("{oops", "JSON")]
    public void AuthorityRefusals(string json, string reason)
    {
        var (url, donors, error) = Authority.Parse(json, allowFile: false);
        Assert.Null(url);
        Assert.Null(donors);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void AuthorityAllowsFileOnlyWhenAsked()
    {
        var json = "{\"schema\": 1, \"registry\": \"file:///tmp/p.json\"}";
        Assert.Equal("file:///tmp/p.json", Authority.Parse(json, allowFile: true).Url);
        Assert.Null(Authority.Parse(json, allowFile: false).Url);
    }

    private static readonly string A = new('a', 40);
    private static readonly string B = new('b', 40);

    private static string One(string id, string repo, string versions, string extra = "") =>
        $"{{\"id\": \"{id}\", \"repo\": \"{repo}\"{extra}, \"versions\": [{versions}]}}";

    private static string V(string version, string commit, string notes = "Notes.") =>
        $"{{\"version\": \"{version}\", \"commit\": \"{commit}\", \"notes\": \"{notes}\"}}";

    private static string Reg(params string[] plugins) => "{\"schema\": 2, \"plugins\": [" + string.Join(", ", plugins) + "]}";

    private const string Sha = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static string Built(string bundle) =>
        $"{{\"version\": \"1.0.0\", \"commit\": \"{A}\", \"bundle\": {bundle}, \"notes\": \"Notes.\"}}";

    [Fact]
    public void AVersionKeepsTheBundleTheRegistryBuiltAndWritesItBack()
    {
        var json = Reg(One("a", "a/b", Built($"{{\"url\": \"https://example.org/a-1.0.0.bundle\", \"sha256\": \"{Sha}\", \"size\": 2048}}")));
        var (entries, error) = Registry.Parse(json);
        Assert.Null(error);
        var bundle = entries[0].Versions[0].Bundle!;
        Assert.Equal(("https://example.org/a-1.0.0.bundle", Sha, 2048L), (bundle.Url, bundle.Sha256, bundle.Size));
        Assert.Equal(entries, Registry.Parse(Registry.Write(entries)).Entries);
        Assert.Null(Registry.Parse(Reg(One("a", "a/b", V("1.0.0", A)))).Entries[0].Versions[0].Bundle);
    }

    public static IEnumerable<object[]> RefusedBundles() => new[]
    {
        new object[] { Built("\"x\""), "bundle must be an object" },
        new object[] { Built($"{{\"url\": \"http://example.org/a\", \"sha256\": \"{Sha}\", \"size\": 1}}"), "https" },
        new object[] { Built("{\"url\": \"https://example.org/a\", \"sha256\": \"abc\", \"size\": 1}"), "sha256" },
        new object[] { Built($"{{\"url\": \"https://example.org/a\", \"sha256\": \"{Sha.ToUpperInvariant()}\", \"size\": 1}}"), "sha256" },
        new object[] { Built($"{{\"url\": \"https://example.org/a\", \"sha256\": \"{Sha}\", \"size\": 0}}"), "size" },
        new object[] { Built($"{{\"url\": \"https://example.org/a\", \"sha256\": \"{Sha}\", \"size\": 268435457}}"), "size" },
    };

    [Theory]
    [MemberData(nameof(RefusedBundles))]
    public void ABadBundleRefusesTheRegistry(string version, string reason)
    {
        var (entries, error) = Registry.Parse(Reg(One("a", "a/b", version)));
        Assert.Empty(entries);
        Assert.Contains(reason, error);
    }

    // The registry as the bot writes it.
    private const string Sample = """
        {
          "schema": 2,
          "plugins": [
            {
              "id": "kidev.unit-pov",
              "repo": "LegionTD2-Modding/Unit-POV",
              "description": "See the game through the eyes of any unit.",
              "issue": 3,
              "versions": [
                {
                  "version": "0.3.0",
                  "commit": "8b96e2000000000000000000000000000000beef",
                  "notes": "First approved version."
                },
                {
                  "version": "0.4.0",
                  "commit": "1a2b3c4000000000000000000000000000000000",
                  "notes": "Adds a free camera."
                }
              ]
            },
            {
              "id": "kidev.unit-tags",
              "repo": "LegionTD2-Modding/unit-tags",
              "description": "",
              "versions": [
                {
                  "version": "0.1.1",
                  "commit": "86ddd3c000000000000000000000000000000000",
                  "notes": "First approved version."
                }
              ]
            }
          ]
        }

        """;

    [Fact]
    public void ASchema2EntryGivesItsVersionsOldestFirst()
    {
        var (entries, error) = Registry.Parse(Sample);
        Assert.Null(error);
        Assert.Equal(2, entries.Count);
        var pov = entries[0];
        Assert.Equal(("kidev.unit-pov", "LegionTD2-Modding/Unit-POV", 3), (pov.Id, pov.Repo, pov.Issue));
        Assert.Equal(new[] { "0.3.0", "0.4.0" }, pov.Versions.Select(v => v.Version.ToString()));
        Assert.Equal("0.4.0", pov.Latest.Version.ToString());
        Assert.Equal("1a2b3c4000000000000000000000000000000000", pov.Latest.Commit);
        Assert.Equal("Adds a free camera.", pov.Latest.Notes);
        Assert.Null(entries[1].Issue);
        Assert.Equal("", entries[1].Description);
    }

    [Fact]
    public void WriteThenParseIsTheSameRegistry()
    {
        var entries = Registry.Parse(Sample).Entries;
        Assert.Equal(Sample, Registry.Write(entries));
        Assert.Equal(entries, Registry.Parse(Registry.Write(entries)).Entries);
        Assert.Equal("{\n  \"schema\": 2,\n  \"plugins\": []\n}\n", Registry.Write(Array.Empty<RegistryEntry>()));
    }

    public static IEnumerable<object[]> Refused() => new[]
    {
        new object[] { "{\"schema\": 1, \"plugins\": []}", "unknown schema" },
        new object[] { "{\"schema\": 3, \"plugins\": []}", "schema" },
        new object[] { "{\"schema\": 2}", "plugins" },
        new object[] { Reg(One("Bad Id", "a/b", V("1.0.0", A))), "id" },
        new object[] { Reg(One("a", "nope", V("1.0.0", A))), "repo" },
        new object[] { Reg(One("a", "a/b/c", V("1.0.0", A))), "repo" },
        new object[] { Reg(One("a", "../b", V("1.0.0", A))), "repo" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A)), One("a", "c/d", V("1.0.0", A))), "twice" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A)), One("c", "A/B", V("1.0.0", A))), "twice" },
        new object[] { "{\"schema\": 2, \"plugins\": [\"a\"]}", "object" },
        new object[] { Reg(One("a", "a/b", "")), "no versions" },
        new object[] { Reg("{\"id\": \"a\", \"repo\": \"a/b\"}"), "no versions" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A) + ", " + V("1.0.0", B))), "increasing" },
        new object[] { Reg(One("a", "a/b", V("1.1.0", A) + ", " + V("1.0.0", B))), "increasing" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", "8b96e20"))), "commit" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A.ToUpperInvariant()))), "commit" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A, ""))), "notes" },
        new object[] { Reg(One("a", "a/b", V("one", A))), "version" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A), ", \"issue\": 0")), "issue" },
        new object[] { Reg(One("a", "a/b", V("1.0.0", A), ", \"issue\": \"x\"")), "issue" },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void RegistryRefusals(string json, string reason)
    {
        var (entries, error) = Registry.Parse(json);
        Assert.Empty(entries);
        Assert.Contains(reason, error);
    }

    // The registry's repository (the `registry` pin) and its file, which the authority file names.
    public const string RegistryRepo = "LegionTD2-Modding/ProLeakApprovedPlugins";
    public const string RegistryFile = "approved.json";

    [Fact]
    public void ThePublishedAuthorityFileValidates()
    {
        // ProLeakAuthorityDir is a checkout's authority/ folder; CI sets it, a plain run without one skips.
        var dir = Environment.GetEnvironmentVariable("ProLeakAuthorityDir");
        if (string.IsNullOrEmpty(dir)) { return; }
        var (url, donors, error) = Authority.Parse(File.ReadAllText(Path.Combine(dir, "authority.json")), allowFile: false);
        Assert.Null(error);
        Assert.Equal(Authority.RawUrl(RegistryRepo, RegistryFile), url);
        // The donors file it links to sits beside it, and every donor in it is taken.
        Assert.Equal(Authority.RawUrl("LegionTD2-Modding/.github", "authority/donors.json"), donors);
        var (list, skipped, bad) = Donors.Parse(File.ReadAllText(Path.Combine(dir, "donors.json")));
        Assert.Null(bad);
        Assert.Empty(skipped);
        Assert.NotEmpty(list);
    }

    [Fact]
    public void DonorsAreReadWithTheGamesOwnAnimationsOnly()
    {
        var json = "{\"schema\": 1, \"donors\": [{\"name\": \"Kidev\", \"animation\": \"buttonSS.webm\"},"
            + " {\"name\": \"Far\", \"animation\": \"https://example.org/x.webm\"}, {\"name\": \"Up\", \"animation\": \"../../x.webm\"},"
            + " {\"name\": \"\", \"animation\": \"buttonPE.webm\"}, {\"name\": \"Gif\", \"animation\": \"x.gif\"}, 3]}";
        var (donors, skipped, error) = Donors.Parse(json);
        Assert.Null(error);
        Assert.Equal(new[] { ("Kidev", "buttonSS.webm") }, donors.Select(d => (d.Name, d.Animation)));
        Assert.Equal(5, skipped.Count);
    }

    [Theory]
    [InlineData("{\"schema\": 2, \"donors\": []}", "schema")]
    [InlineData("{\"schema\": 1}", "no list")]
    [InlineData("{oops", "JSON")]
    public void DonorsRefusals(string json, string reason)
    {
        var (donors, _, error) = Donors.Parse(json);
        Assert.Empty(donors);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void ThePublishedRegistryValidates()
    {
        // ProLeakRegistryDir is a checkout of the registry's repository; CI sets it, a plain run without one skips.
        var dir = Environment.GetEnvironmentVariable("ProLeakRegistryDir");
        if (string.IsNullOrEmpty(dir)) { return; }
        var (entries, error) = Registry.Parse(File.ReadAllText(Path.Combine(dir, RegistryFile)));
        Assert.Null(error);
        if (!Directory.Exists(Path.Combine(dir, ".git"))) { return; }
        // Each plugin's submodule is its latest approved commit, and no other submodule is there.
        Assert.Equal(entries.Select(e => $"160000 commit {e.Latest.Commit}\tplugins/{e.Id}").OrderBy(l => l, StringComparer.Ordinal),
            GitLinks(dir).OrderBy(l => l, StringComparer.Ordinal));
    }

    private static IEnumerable<string> GitLinks(string dir)
    {
        var psi = new System.Diagnostics.ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "-C", dir, "ls-tree", "HEAD", "plugins/" }) { psi.ArgumentList.Add(a); }
        using var p = System.Diagnostics.Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        Assert.Equal(0, p.ExitCode);
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
}
