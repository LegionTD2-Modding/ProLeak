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
}
