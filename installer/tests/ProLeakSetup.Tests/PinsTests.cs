using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ProLeakSetup.Tests;

// Each pin in ProLeak's versions.yml is the one the installer's build uses; a copy elsewhere must
// match it.
public class PinsTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "versions.yml"))) { dir = dir.Parent; }
        return dir?.FullName ?? throw new DirectoryNotFoundException("versions.yml not found");
    }

    private static string Pin(string key) =>
        File.ReadAllLines(Path.Combine(Root(), "versions.yml")).Select(l => Regex.Match(l, "^" + Regex.Escape(key) + ": *(.+)$"))
            .First(m => m.Success).Groups[1].Value.Trim();

    private static string Build() => File.ReadAllText(Path.Combine(Root(), "installer", "tools", "build.sh"));

    [Fact]
    public void ReleasesComeFromThePinnedRepo()
    {
        var source = File.ReadAllText(Path.Combine(Root(), "installer", "src", "ProLeakSetup.Core", "LatestRelease.cs"));
        Assert.Contains($"Repo = \"{Pin("repo")}\";", source);
        Assert.Contains("repo=$(pin repo)", Build());
    }

    [Fact]
    public void TheAppImageToolsArePinnedAndCheckedBeforeTheyRun()
    {
        var build = Build();
        Assert.DoesNotContain("/continuous/", build);
        Assert.Contains("\"$(pin appimagetool_sha256)\"", build);
        Assert.Contains("\"$(pin appimage_runtime_sha256)\"", build);
        Assert.Contains("--runtime-file", build);
        Assert.Matches("^[0-9a-f]{64}$", Pin("appimagetool_sha256"));
        Assert.Matches("^[0-9a-f]{64}$", Pin("appimage_runtime_sha256"));
    }

    // Every release carries the installers under the same two names, which ProLeak's site links.
    [Fact]
    public void EveryReleaseNamesItsInstallersTheSame()
    {
        var build = Build();
        Assert.Contains("cp \"$out/exe/ProLeakSetup.exe\" \"$out/ProLeakSetup.exe\"", build);
        Assert.Contains("\"$out/ProLeakSetup-x86_64.AppImage\" >/dev/null 2>&1", build);
        Assert.DoesNotContain("ProLeakSetup-$package", build);
        var release = File.ReadAllText(Path.Combine(Root(), ".github", "workflows", "release.yml")).Replace("\r\n", "\n");
        var create = release.Split('\n').Single(line => line.Contains("gh release create"));
        Assert.Contains(" dist/ProLeakSetup.exe ", create);
        Assert.Contains(" dist/ProLeakSetup-x86_64.AppImage ", create);
        Assert.Contains("path: installer/out/ProLeakSetup.exe\n", release);
        Assert.Contains("path: installer/out/ProLeakSetup-x86_64.AppImage\n", release);
    }
}
