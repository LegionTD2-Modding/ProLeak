using System;
using System.IO;
using System.Reflection;
using ProLeak.Core.Versioning;
using Xunit;

[assembly: AssemblyMetadata("BuildTime", "202612151830")]

namespace ProLeak.Core.Tests;

public class BuildVersionTests
{
    private static string RepoFile(string relative)
    {
        var dir = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(dir, "versions.yml"))) { dir = Path.GetDirectoryName(dir)!; }
        return File.ReadAllText(Path.Combine(dir, relative));
    }

    // Releases and deploys pass the version on the command line. A plain build has the SDK's default.
    [Fact]
    public void ABuildWithoutAVersionHasTheSdkDefault()
    {
        Assert.DoesNotMatch("<Version>", RepoFile("Directory.Build.props"));
        Assert.Equal(SemVer.Parse("1.0.0"), BuildVersion.Of(typeof(SemVer).Assembly));
    }

    [Fact]
    public void TheBuildTimeComesFromTheAssemblyMetadata() =>
        Assert.Equal("202612151830", BuildVersion.TimeOf(typeof(BuildVersionTests).Assembly));

    [Fact]
    public void AnAssemblyWithoutABuildTimeHasNone() => Assert.Equal("", BuildVersion.TimeOf(typeof(SemVer).Assembly));

    [Fact]
    public void PackagingStampsTheReleaseVersion() =>
        Assert.Contains("-p:Version=\"$version\"", RepoFile("tools/package.sh"));
}
