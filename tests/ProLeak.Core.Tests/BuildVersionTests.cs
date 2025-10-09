using System;
using System.IO;
using System.Text.RegularExpressions;
using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class BuildVersionTests
{
    private static string RepoFile(string relative)
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "versions.yml"))) { dir = Path.GetDirectoryName(dir)!; }
        return File.ReadAllText(Path.Combine(dir, relative));
    }

    [Fact]
    public void TheBuildVersionComesFromTheBuildProps()
    {
        var props = Regex.Match(RepoFile("Directory.Build.props"), "<Version>([^<]+)</Version>").Groups[1].Value;
        Assert.Equal(SemVer.Parse(props), BuildVersion.Of(typeof(SemVer).Assembly));
    }

    [Fact]
    public void PackagingStampsTheReleaseVersion() =>
        Assert.Contains("-p:Version=\"$version\"", RepoFile("tools/package.sh"));
}
