using System;
using System.Collections.Generic;
using System.IO;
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
        var (url, error) = Authority.Parse("{\"schema\": 1, \"registry\": \"https://example.org/plugins.json\"}", allowFile: false);
        Assert.Null(error);
        Assert.Equal("https://example.org/plugins.json", url);
    }

    [Theory]
    [InlineData("{\"schema\": 2, \"registry\": \"https://example.org/p.json\"}", "schema")]
    [InlineData("{\"registry\": \"https://example.org/p.json\"}", "schema")]
    [InlineData("{\"schema\": 1, \"registry\": \"http://example.org/p.json\"}", "https")]
    [InlineData("{\"schema\": 1, \"registry\": \"file:///tmp/p.json\"}", "https")]
    [InlineData("{\"schema\": 1}", "registry")]
    [InlineData("[1]", "object")]
    [InlineData("{oops", "JSON")]
    public void AuthorityRefusals(string json, string reason)
    {
        var (url, error) = Authority.Parse(json, allowFile: false);
        Assert.Null(url);
        Assert.Contains(reason, error);
    }

    [Fact]
    public void AuthorityAllowsFileOnlyWhenAsked()
    {
        var json = "{\"schema\": 1, \"registry\": \"file:///tmp/p.json\"}";
        Assert.Equal("file:///tmp/p.json", Authority.Parse(json, allowFile: true).Url);
        Assert.Null(Authority.Parse(json, allowFile: false).Url);
    }

    private const string Valid = @"{""schema"": 1, ""plugins"": [
        {""id"": ""kidev.names"", ""repo"": ""kidev/ltd2-names"", ""description"": ""Names.""},
        {""id"": ""other"", ""repo"": ""someone/other-plugin""}]}";

    [Fact]
    public void RegistryParsesEntries()
    {
        var (entries, error) = Registry.Parse(Valid);
        Assert.Null(error);
        Assert.Equal(2, entries.Count);
        Assert.Equal(new RegistryEntry("kidev.names", "kidev/ltd2-names", "Names."), entries[0]);
        Assert.Equal("", entries[1].Description);
    }

    [Theory]
    [InlineData("{\"schema\": 3, \"plugins\": []}", "schema")]
    [InlineData("{\"schema\": 1}", "plugins")]
    [InlineData("{\"schema\": 1, \"plugins\": [{\"id\": \"Bad Id\", \"repo\": \"a/b\"}]}", "id")]
    [InlineData("{\"schema\": 1, \"plugins\": [{\"id\": \"a\", \"repo\": \"nope\"}]}", "repo")]
    [InlineData("{\"schema\": 1, \"plugins\": [{\"id\": \"a\", \"repo\": \"a/b/c\"}]}", "repo")]
    [InlineData("{\"schema\": 1, \"plugins\": [{\"id\": \"a\", \"repo\": \"../b\"}]}", "repo")]
    [InlineData("{\"schema\": 1, \"plugins\": [{\"id\": \"a\", \"repo\": \"a/b\"}, {\"id\": \"a\", \"repo\": \"c/d\"}]}", "twice")]
    [InlineData("{\"schema\": 1, \"plugins\": [{\"id\": \"a\", \"repo\": \"a/b\"}, {\"id\": \"c\", \"repo\": \"A/B\"}]}", "twice")]
    [InlineData("{\"schema\": 1, \"plugins\": [\"a\"]}", "object")]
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
        var (url, error) = Authority.Parse(File.ReadAllText(Path.Combine(dir, "authority.json")), allowFile: false);
        Assert.Null(error);
        Assert.Equal(Authority.RawUrl(RegistryRepo, RegistryFile), url);
    }

    [Fact]
    public void ThePublishedRegistryValidates()
    {
        // ProLeakRegistryDir is a checkout of the registry's repository; CI sets it, a plain run without one skips.
        var dir = Environment.GetEnvironmentVariable("ProLeakRegistryDir");
        if (string.IsNullOrEmpty(dir)) { return; }
        Assert.Null(Registry.Parse(File.ReadAllText(Path.Combine(dir, RegistryFile))).Error);
    }
}
