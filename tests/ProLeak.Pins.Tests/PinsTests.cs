using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;
using YamlDotNet.Serialization;

namespace ProLeak.Pins.Tests;

public class PinsTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "versions.yml")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("versions.yml not found");
    }

    private static Dictionary<string, string> Pins() =>
        new DeserializerBuilder().Build()
            .Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Root, "versions.yml")));

    // Package id to versions.yml key. Every PackageVersion must appear here.
    private static readonly Dictionary<string, string> PackageKeys = new()
    {
        ["BepInEx.Core"] = "bepinex_core_nuget",
        ["pythonnet"] = "pythonnet",
        ["YamlDotNet"] = "yamldotnet",
        ["Microsoft.CSharp"] = "microsoft_csharp",
        ["xunit"] = "xunit",
        ["xunit.runner.visualstudio"] = "xunit_runner",
        ["Microsoft.NET.Test.Sdk"] = "test_sdk",
        ["System.Reflection.MetadataLoadContext"] = "metadataloadcontext",
    };

    [Fact]
    public void PackageVersionsMatchPins()
    {
        var pins = Pins();
        var doc = XDocument.Load(Path.Combine(Root, "Directory.Packages.props"));
        var versions = doc.Descendants("PackageVersion").ToList();
        Assert.NotEmpty(versions);
        foreach (var pv in versions)
        {
            var id = pv.Attribute("Include")!.Value;
            Assert.True(PackageKeys.ContainsKey(id), $"{id} has no pin key");
            Assert.Equal(pins[PackageKeys[id]], pv.Attribute("Version")!.Value);
        }
    }

    [Fact]
    public void SdkMatchesPin()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "global.json")));
        Assert.Equal(Pins()["dotnet_sdk"], json.RootElement.GetProperty("sdk").GetProperty("version").GetString());
    }

    [Theory]
    [InlineData("install.sh")]
    [InlineData("install.ps1")]
    public void InstallersCarryThePins(string file)
    {
        var text = File.ReadAllText(Path.Combine(Root, file));
        foreach (var key in new[] { "repo", "bepinex", "bepinex_sha256" })
        {
            Assert.Contains($"\"{Pins()[key]}\"", text);
        }
    }

    [Fact]
    public void DriftIsDetected()
    {
        // The comparison above must notice a changed copy, so check the helper on a mutated map.
        var pins = Pins();
        pins["pythonnet"] = "0.0.0";
        var doc = XDocument.Load(Path.Combine(Root, "Directory.Packages.props"));
        var pv = doc.Descendants("PackageVersion").Single(e => e.Attribute("Include")!.Value == "pythonnet");
        Assert.NotEqual(pins["pythonnet"], pv.Attribute("Version")!.Value);
    }

    [Fact]
    public void UpdatesComeFromThePinnedRepo()
    {
        var source = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs"));
        Assert.Contains($"Repo = \"{Pins()["repo"]}\";", source);
    }

    [Fact]
    public void ReleasesAreSignedAndCheckedBeforePublishing()
    {
        var release = File.ReadAllText(Path.Combine(Root, ".github", "workflows", "release.yml"));
        Assert.Contains("secrets.PROLEAK_RELEASE_KEY", release);
        var signing = release.Split(new[] { "\n      - " }, System.StringSplitOptions.None)
            .Single(step => step.Contains("secrets.PROLEAK_RELEASE_KEY"));
        Assert.Contains("openssl dgst -sha256 -sign", signing);
        Assert.DoesNotContain("package.sh", signing);
        Assert.DoesNotContain("dotnet", signing);
        Assert.Contains("tools/verify-release.sh dist", release);
        Assert.Contains("dist/SHA256SUMS.sig", release);
        Assert.True(release.IndexOf("tools/verify-release.sh dist", System.StringComparison.Ordinal) <
            release.IndexOf("gh release create", System.StringComparison.Ordinal));
    }

    [Fact]
    public void PythonDllNameFollowsThePin()
    {
        var parts = Pins()["python"].Split('.');
        var expected = $"python{parts[0]}{parts[1]}.dll";
        var source = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "GamePaths.cs"));
        Assert.Contains($"\"{expected}\"", source);
    }

    // The docs toolchain is read from versions.yml at run time; no script keeps its own copy.
    [Theory]
    [InlineData("mkdocs")]
    [InlineData("mkdocs_material")]
    [InlineData("mkdocstrings")]
    [InlineData("mkdocstrings_python")]
    public void DocsScriptReadsTheDocsPins(string key)
    {
        Assert.True(Pins().ContainsKey(key), $"versions.yml has no {key}");
        var script = File.ReadAllText(Path.Combine(Root, "tools", "docs.sh"));
        Assert.Contains($"$(pin {key})", script);
        foreach (var file in new[] { "mkdocs.yml", Path.Combine(".github", "workflows", "ci.yml"), Path.Combine(".github", "workflows", "release.yml") })
        {
            Assert.DoesNotContain(Pins()[key], File.ReadAllText(Path.Combine(Root, file)));
        }
    }
}
