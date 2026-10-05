using ProLeakSetup.Core;
using Xunit;

namespace ProLeakSetup.Tests;

public class LatestReleaseTests
{
    [Fact]
    public void TheTagIsReadFromGithubsAnswer()
    {
        Assert.Equal("v0.4.2", LatestRelease.Tag("{\"url\": \"x\", \"tag_name\": \"v0.4.2\", \"name\": \"ProLeak 0.4.2\"}"));
        Assert.Null(LatestRelease.Tag("{\"message\": \"Not Found\"}"));
        Assert.Null(LatestRelease.Tag("{\"tag_name\": \"v0.4.2\\\"; rm\"}"));
    }

    [Fact]
    public void TheSumOfAFileIsReadFromSha256Sums()
    {
        var sha = new string('a', 64);
        Assert.Equal(sha, LatestRelease.Sum($"{new string('b', 64)}  other.zip\n{sha}  ProLeak_0.4.2.zip\n", "ProLeak_0.4.2.zip"));
        Assert.Null(LatestRelease.Sum($"{sha}  other.zip\n", "ProLeak_0.4.2.zip"));
        Assert.Null(LatestRelease.Sum("nothing  ProLeak_0.4.2.zip\n", "ProLeak_0.4.2.zip"));
    }

    [Theory]
    [InlineData("0.4.2", "0.4.1", true)]
    [InlineData("0.10.0", "0.9.9", true)]
    [InlineData("0.4.1", "0.4.1", false)]
    [InlineData("0.4.0", "0.4.1", false)]
    [InlineData("junk", "0.4.1", false)]
    public void ANewerReleaseIsOneWithAHigherVersion(string latest, string bundled, bool newer) =>
        Assert.Equal(newer, LatestRelease.Newer(latest, bundled));
}
