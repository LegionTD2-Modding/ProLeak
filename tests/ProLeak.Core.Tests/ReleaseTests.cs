using System.Security.Cryptography;
using System.Text;
using ProLeak.Core.Distribution;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class ReleaseTests
{
    private static string ReleaseJson(string tag, string zip = "https://api.github.com/repos/a/b/zipball/v1.2.0") => $@"{{
        ""tag_name"": ""{tag}"", ""zipball_url"": ""{zip}"", ""html_url"": ""https://github.com/a/b/releases/tag/{tag}"",
        ""body"": ""Notes"", ""draft"": false, ""prerelease"": false, ""id"": 5,
        ""assets"": [{{""name"": ""ProLeak_1.2.0.zip"", ""browser_download_url"": ""https://github.com/a/b/releases/download/{tag}/ProLeak_1.2.0.zip"", ""size"": 10}}]}}";

    [Fact]
    public void ParsesAGithubRelease()
    {
        var (r, error) = Release.Parse(ReleaseJson("v1.2.0"), allowFile: false);
        Assert.Null(error);
        Assert.Equal("v1.2.0", r!.Tag);
        Assert.Equal(SemVer.Parse("1.2.0"), r.Version);
        Assert.Equal("https://api.github.com/repos/a/b/zipball/v1.2.0", r.ZipballUrl);
        Assert.Equal("https://github.com/a/b/releases/tag/v1.2.0", r.HtmlUrl);
        Assert.Equal("Notes", r.Body);
        Assert.Equal("https://github.com/a/b/releases/download/v1.2.0/ProLeak_1.2.0.zip", r.Asset("ProLeak_1.2.0.zip"));
        Assert.Null(r.Asset("SHA256SUMS"));
    }

    [Theory]
    [InlineData("1.2.0", "tag")]
    [InlineData("vnext", "tag")]
    [InlineData("release-3", "tag")]
    public void RefusesTagsThatAreNotVersions(string tag, string reason)
    {
        var (r, error) = Release.Parse(ReleaseJson(tag), allowFile: false);
        Assert.Null(r);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void RefusesPlainHttpDownloads()
    {
        Assert.Contains("https", Release.Parse(ReleaseJson("v1.2.0", "http://x/zip"), allowFile: false).Error);
        Assert.Contains("https", Release.Parse(ReleaseJson("v1.2.0", "file:///x.zip"), allowFile: false).Error);
        Assert.NotNull(Release.Parse(ReleaseJson("v1.2.0", "file:///x.zip"), allowFile: true).Release);
    }

    private static readonly RegistryEntry Entry = new("kidev.names", "kidev/ltd2-names", "Names.", null,
        new[] { new RegistryVersion(SemVer.Parse("1.2.0"), new string('a', 40), "First approved version.") });
    private static readonly SemVer Core = SemVer.Parse("0.3.0");

    private static string Yml(string version = "1.2.0", string id = "kidev.names", string range = ">=0.3", string github = "kidev/ltd2-names") =>
        $"id: {id}\nname: Names\nauthor: kidev\nversion: {version}\nproleak: \"{range}\"\nentry: main.py\n" +
        (github.Length > 0 ? $"update:\n  github: {github}\n" : "");

    private static Release Rel(string tag = "v1.2.0") => Release.Parse(ReleaseJson(tag), allowFile: false).Release!;

    [Fact]
    public void AMatchingVersionPasses()
    {
        var (m, reason) = InstallCheck.Check(Yml(), Entry, Entry.Latest, Core);
        Assert.Null(reason);
        Assert.Equal("kidev.names", m!.Id);
        Assert.Null(InstallCheck.Check(Yml(github: ""), Entry, Entry.Latest, Core).Reason);
        Assert.Null(InstallCheck.Check(Yml(version: "1.2"), Entry, Entry.Latest, Core).Reason);
    }

    [Theory]
    [InlineData("1.1.0", "kidev.names", ">=0.3", "kidev/ltd2-names", "plugin.yml 1.1.0 is not the approved 1.2.0")]
    [InlineData("1.2.0", "kidev.other", ">=0.3", "kidev/ltd2-names", "id")]
    [InlineData("1.2.0", "kidev.names", ">=0.3", "someone/else", "update.github")]
    [InlineData("1.2.0", "kidev.names", ">=0.4", "kidev/ltd2-names", "needs ProLeak >=0.4")]
    [InlineData("1.2.0", "kidev.names", ">=0.1,<0.3", "kidev/ltd2-names", "needs ProLeak >=0.1,<0.3")]
    public void MismatchesAreRefusedWithTheirReason(string version, string id, string range, string github, string reason)
    {
        var (m, why) = InstallCheck.Check(Yml(version, id, range, github), Entry, Entry.Latest, Core);
        Assert.Null(m);
        Assert.Contains(reason, why);
    }

    [Fact]
    public void AnInvalidManifestIsRefused()
    {
        Assert.Contains("plugin.yml", InstallCheck.Check("id: kidev.names\n", Entry, Entry.Latest, Core).Reason);
        Assert.Contains("plugin.yml", InstallCheck.Check(null, Entry, Entry.Latest, Core).Reason);
    }

    private static string Hex(byte[] data)
    {
        using var sha = SHA256.Create();
        var sb = new StringBuilder();
        foreach (var b in sha.ComputeHash(data)) { sb.Append(b.ToString("x2")); }
        return sb.ToString();
    }

    [Fact]
    public void Sha256SumsMatchesOnlyTheNamedFile()
    {
        var data = Encoding.UTF8.GetBytes("zip bytes");
        var sums = $"{Hex(new byte[] { 1 })}  other.zip\n{Hex(data)}  ProLeak_1.2.0.zip\n";
        Assert.True(Sha256Sums.Matches(sums, "ProLeak_1.2.0.zip", data));
        Assert.True(Sha256Sums.Matches(sums.ToUpperInvariant().Replace("PROLEAK_1.2.0.ZIP", "*ProLeak_1.2.0.zip"), "ProLeak_1.2.0.zip", data));
        Assert.False(Sha256Sums.Matches(sums, "ProLeak_1.2.0.zip", Encoding.UTF8.GetBytes("tampered")));
        Assert.False(Sha256Sums.Matches(sums, "missing.zip", data));
        Assert.False(Sha256Sums.Matches("", "ProLeak_1.2.0.zip", data));
    }
}
