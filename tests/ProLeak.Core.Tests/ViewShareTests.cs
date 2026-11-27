using System;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ViewShareTests
{
    private const double Fov = 56.0;
    private const double Near = 0.3;
    private const double Far = 280.0;
    private const double Aspect = 16.0 / 9.0;

    // The game's own crop of its main camera to one half of the screen (GameCamera.HalfViewProjection).
    private static double[] GameHalf(bool leftHalf)
    {
        var top = Near * Math.Tan(Fov * 0.5 * Math.PI / 180.0);
        var right = top * Aspect;
        var l = leftHalf ? -right : 0.0;
        var r = leftHalf ? 0.0 : right;
        return new[]
        {
            2.0 * Near / (r - l), 0.0, (r + l) / (r - l), 0.0,
            0.0, 2.0 * Near / (2.0 * top), 0.0, 0.0,
            0.0, 0.0, -(Far + Near) / (Far - Near), -2.0 * Far * Near / (Far - Near),
            0.0, 0.0, -1.0, 0.0,
        };
    }

    private static void Same(double[] expected, double[] actual)
    {
        Assert.Equal(16, actual.Length);
        for (var i = 0; i < 16; i++) { Assert.Equal(expected[i], actual[i], 9); }
    }

    [Theory]
    [InlineData(true, 0.0, 0.5)]
    [InlineData(false, 0.5, 1.0)]
    public void AHalfPaneSeesItsHalfOfTheViewAsTheGameCropsItsCamera(bool leftHalf, double x0, double x1) =>
        Same(GameHalf(leftHalf), ViewShare.Projection(false, Fov, 0.0, Near, Far, Aspect, x0, 0.0, x1, 1.0));

    [Fact]
    public void APaneOverTheWholeScreenSeesThePlainView()
    {
        var m = ViewShare.Projection(false, Fov, 0.0, Near, Far, Aspect, 0.0, 0.0, 1.0, 1.0);
        var tan = Math.Tan(Fov * 0.5 * Math.PI / 180.0);
        Assert.Equal(1.0 / (tan * Aspect), m[0], 9);
        Assert.Equal(1.0 / tan, m[5], 9);
        Assert.Equal(0.0, m[2], 9);
        Assert.Equal(0.0, m[6], 9);
    }

    // Two panes side by side show one picture: a point on the screen's middle line lands on the
    // right edge of the left pane and the left edge of the right pane.
    [Fact]
    public void SidebySidePanesMeetInOnePicture()
    {
        var left = ViewShare.Projection(false, Fov, 0.0, Near, Far, Aspect, 0.0, 0.0, 0.5, 1.0);
        var right = ViewShare.Projection(false, Fov, 0.0, Near, Far, Aspect, 0.5, 0.0, 1.0, 1.0);
        // A point straight ahead of the camera, 10 units away: x 0, z -10 in view space.
        double ClipX(double[] m) => (m[0] * 0.0 + m[2] * -10.0) / 10.0;
        Assert.Equal(1.0, ClipX(left), 9);
        Assert.Equal(-1.0, ClipX(right), 9);
    }

    [Fact]
    public void AStraightDownPaneSeesItsPartOfTheSpan()
    {
        // 20 units tall (size 10), 16:9 across; the right half spans x 0 to 10 * aspect.
        var m = ViewShare.Projection(true, Fov, 10.0, Near, Far, Aspect, 0.5, 0.0, 1.0, 1.0);
        var r = 10.0 * Aspect;
        Assert.Equal(2.0 / r, m[0], 9);
        Assert.Equal(-1.0, m[3], 9);
        Assert.Equal(2.0 / 20.0, m[5], 9);
        Assert.Equal(0.0, m[7], 9);
        Assert.Equal(-2.0 / (Far - Near), m[10], 9);
        Assert.Equal(1.0, m[15], 9);
    }
}
