using System;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class TopDownViewTests
{
    [Fact]
    public void TheViewLooksStraightDownOnThePointTheCameraLookedAtFromAsFar()
    {
        // A camera 20 up and 10 back, looking down at 63.4 degrees, onto the ground at y 0.
        var (x, y, z) = (5.0, 20.0, -10.0);
        var (fx, fy, fz) = (0.0, -2.0 / Math.Sqrt(5.0), 1.0 / Math.Sqrt(5.0));
        var view = TopDownView.From(x, y, z, fx, fy, fz, groundY: 0.0, fieldOfView: 40.0);
        Assert.NotNull(view);
        var v = view!.Value;
        Assert.Equal((5.0, 0.0), (v.X, v.Z));
        Assert.Equal(Math.Sqrt(500.0), v.Height, 6);
        Assert.Equal(Math.Sqrt(500.0) * Math.Tan(20.0 * Math.PI / 180.0), v.Size, 6);
    }

    [Fact]
    public void ACameraThatDoesNotLookDownKeepsItsView() =>
        Assert.Null(TopDownView.From(0, 10, 0, 0, 0.1, 1, groundY: 0, fieldOfView: 40));
}
