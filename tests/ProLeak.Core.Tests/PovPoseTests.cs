using System;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class PovPoseTests
{
    private static void Near(float expected, float actual) => Assert.True(Math.Abs(expected - actual) < 1e-4, $"{expected} != {actual}");

    [Fact]
    public void NoOffsetSitsOnTheAnchor()
    {
        var (x, y, z) = PovPose.Position(1, 2, 3, 37, new PovOffset(0, 0, 0));
        Near(1, x);
        Near(2, y);
        Near(3, z);
    }

    [Fact]
    public void ForwardFollowsTheFacing()
    {
        var (x, _, z) = PovPose.Position(0, 0, 0, 0, new PovOffset(0, 0, 1));
        Near(0, x);
        Near(1, z);                                      // yaw 0 faces +z
        (x, _, z) = PovPose.Position(0, 0, 0, 90, new PovOffset(0, 0, 1));
        Near(1, x);                                      // yaw 90 faces +x
        Near(0, z);
    }

    [Fact]
    public void RightAndUpAreTheUnitsOwn()
    {
        var (x, y, z) = PovPose.Position(0, 0, 0, 90, new PovOffset(1, 2, 0));
        Near(0, x);
        Near(2, y);
        Near(-1, z);                                     // facing +x, the right hand points to -z
    }

    [Theory]
    [InlineData("{\"right\": 0.5, \"up\": -1, \"forward\": 2, \"pitch\": 10, \"show_unit\": true}", 0.5, -1, 2, 10, true)]
    [InlineData("{}", 0, 0, 0, 0, false)]
    public void ViewsParseFromJson(string json, double right, double up, double forward, double pitch, bool show)
    {
        var (view, error) = PovView.Parse(json);
        Assert.Null(error);
        Assert.Equal(new PovOffset(Convert.ToSingle(right), Convert.ToSingle(up), Convert.ToSingle(forward)), view!.Offset);
        Near(Convert.ToSingle(pitch), view.Pitch);
        Assert.Equal(show, view.ShowUnit);
    }

    [Theory]
    [InlineData("{\"right\": \"far\"}", "right")]
    [InlineData("{\"up\": 1e40}", "up")]
    [InlineData("{\"forward\": 51}", "forward")]
    [InlineData("{\"pitch\": 91}", "pitch")]
    [InlineData("{\"show_unit\": 3}", "show_unit")]
    [InlineData("{\"roll\": 1}", "roll")]
    [InlineData("[1]", "object")]
    public void BadViewsAreRefused(string json, string reason)
    {
        var (view, error) = PovView.Parse(json);
        Assert.Null(view);
        Assert.Contains(reason, error);
    }
}
