using ProLeak.Core.Versioning;
using Xunit;

namespace ProLeak.Core.Tests;

public class SemVerTests
{
    [Theory]
    [InlineData("1.2.3", 1, 2, 3, "")]
    [InlineData("1.2", 1, 2, 0, "")]
    [InlineData("1", 1, 0, 0, "")]
    [InlineData("0.3.0-beta.1", 0, 3, 0, "beta.1")]
    public void Parses(string text, int major, int minor, int patch, string pre)
    {
        var v = SemVer.Parse(text);
        Assert.Equal((major, minor, patch, pre), (v.Major, v.Minor, v.Patch, v.Prerelease));
    }

    [Theory]
    [InlineData("")]
    [InlineData("a.b")]
    [InlineData("1.2.3.4")]
    [InlineData("-1.0")]
    [InlineData("1.0-")]
    public void RejectsGarbage(string text) => Assert.False(SemVer.TryParse(text, out _));

    [Fact]
    public void PrereleaseSortsBeforeRelease() =>
        Assert.True(SemVer.Parse("0.3.0-beta") < SemVer.Parse("0.3.0"));

    [Theory]
    [InlineData(">=0.3,<0.4", "0.3.0", true)]
    [InlineData(">=0.3,<0.4", "0.3.9", true)]
    [InlineData(">=0.3,<0.4", "0.4.0", false)]
    [InlineData(">=0.3,<0.4", "0.2.9", false)]
    [InlineData(">=1.0", "2.0.0", true)]
    [InlineData("==1.2.0", "1.2.0", true)]
    [InlineData("1.2.0", "1.2.1", false)]
    [InlineData(">1.0 <2", "1.5.0", true)]
    public void RangeIncludes(string range, string version, bool expected)
    {
        Assert.True(SemVerRange.TryParse(range, out var r));
        Assert.Equal(expected, r.Includes(SemVer.Parse(version)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(">=")]
    [InlineData("~1.0")]
    [InlineData(">=1.0,,<2")]
    public void RangeRejectsGarbage(string range) => Assert.False(SemVerRange.TryParse(range, out _));
}
