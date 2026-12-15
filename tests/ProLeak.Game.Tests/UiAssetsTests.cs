using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Xunit;

namespace ProLeak.Game.Tests;

// UiHost writes each page file it lists from ProLeak.Game's embedded resources, and ProLeak does
// not start when one is missing: every file it lists is embedded in the built assembly.
public class UiAssetsTests
{
    [Fact]
    public void EveryPageFileUiHostWritesIsEmbedded()
    {
        var root = Root();
        var source = File.ReadAllText(Path.Combine(root, "src", "ProLeak.Game", "Ui", "UiHost.cs"));
        var block = Regex.Match(source, @"string\[\] Assets =\s*\{(?<files>[^}]*)\}").Groups["files"].Value;
        var listed = Regex.Matches(block, "\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.Contains("hud.js", listed);
        var configuration = AppContext.BaseDirectory.Contains($"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}") ? "Release" : "Debug";
        var built = Path.Combine(root, "src", "ProLeak.Game", "bin", configuration, "netstandard2.1", "ProLeak.Game.dll");
        using var mlc = new MetadataLoadContext(new PathAssemblyResolver(Directory.GetFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll")));
        var embedded = mlc.LoadFromAssemblyPath(built).GetManifestResourceNames().ToHashSet();
        var missing = listed.Where(file => !embedded.Contains("ProLeak.Game.ui." + file)).ToList();
        Assert.True(missing.Count == 0, "not embedded: " + string.Join(", ", missing));
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "versions.yml"))) { dir = dir.Parent; }
        return dir?.FullName ?? throw new DirectoryNotFoundException("versions.yml not found");
    }
}
