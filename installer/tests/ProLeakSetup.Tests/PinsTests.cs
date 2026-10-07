using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ProLeakSetup.Tests;

// Each pin in versions.yml is the one the build uses; a copy elsewhere must match it.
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

    [Fact]
    public void TheSdkAndTestPackagesAreThePinnedOnes()
    {
        Assert.Contains($"\"version\": \"{Pin("dotnet_sdk")}\"", File.ReadAllText(Path.Combine(Root(), "global.json")));
        var tests = File.ReadAllText(Path.Combine(Root(), "tests", "ProLeakSetup.Tests", "ProLeakSetup.Tests.csproj"));
        Assert.Contains($"Include=\"xunit\" Version=\"{Pin("xunit")}\"", tests);
        Assert.Contains($"Include=\"xunit.runner.visualstudio\" Version=\"{Pin("xunit_runner")}\"", tests);
        Assert.Contains($"Include=\"Microsoft.NET.Test.Sdk\" Version=\"{Pin("test_sdk")}\"", tests);
    }

    [Fact]
    public void TheWindowsPackagesAreThePinnedAvalonia()
    {
        var window = File.ReadAllText(Path.Combine(Root(), "src", "ProLeakSetup", "ProLeakSetup.csproj"));
        foreach (var package in new[] { "Avalonia", "Avalonia.Desktop", "Avalonia.Themes.Fluent" })
        {
            Assert.Contains($"Include=\"{package}\" Version=\"{Pin("avalonia")}\"", window);
        }
    }

    [Fact]
    public void TheAppImageToolsArePinnedAndCheckedBeforeTheyRun()
    {
        var build = File.ReadAllText(Path.Combine(Root(), "tools", "build.sh"));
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
        var build = File.ReadAllText(Path.Combine(Root(), "tools", "build.sh"));
        Assert.Contains("cp \"$out/exe/ProLeakSetup.exe\" \"$out/ProLeakSetup.exe\"", build);
        Assert.Contains("\"$out/ProLeakSetup-x86_64.AppImage\" >/dev/null 2>&1", build);
        var workflow = File.ReadAllText(Path.Combine(Root(), ".github", "workflows", "installers.yml"));
        Assert.Contains("gh release create \"$TAG\" out/ProLeakSetup.exe ", workflow);
        Assert.Contains("gh release upload \"$TAG\" out/ProLeakSetup-x86_64.AppImage", workflow);
        Assert.DoesNotContain("ProLeakSetup-$package", build);
    }
}
