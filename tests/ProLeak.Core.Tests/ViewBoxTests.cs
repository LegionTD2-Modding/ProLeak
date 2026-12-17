using System;
using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class ViewBoxTests
{
    // A camera at x = camX looking down -z, 90 degrees wide and high, seeing from 0.1 to 100 away.
    private static float[] Perspective(float camX = 0f)
    {
        const float near = 0.1f, far = 100f;
        var projection = new[]
        {
            1f, 0f, 0f, 0f,
            0f, 1f, 0f, 0f,
            0f, 0f, (far + near) / (near - far), 2f * far * near / (near - far),
            0f, 0f, -1f, 0f,
        };
        var worldToCamera = new[]
        {
            1f, 0f, 0f, -camX,
            0f, 1f, 0f, 0f,
            0f, 0f, 1f, 0f,
            0f, 0f, 0f, 1f,
        };
        return Multiply(projection, worldToCamera);
    }

    // A camera above the origin looking straight down (-y), seeing 10 either way and 50 down.
    private static float[] TopDown()
    {
        var projection = new[]
        {
            0.1f, 0f, 0f, 0f,
            0f, 0.1f, 0f, 0f,
            0f, 0f, -2f / 50f, -1f,
            0f, 0f, 0f, 1f,
        };
        // Camera space: x along world x, y along world -z, looking down its -z (world -y), from y = 20.
        var worldToCamera = new[]
        {
            1f, 0f, 0f, 0f,
            0f, 0f, -1f, 0f,
            0f, 1f, 0f, -20f,
            0f, 0f, 0f, 1f,
        };
        return Multiply(projection, worldToCamera);
    }

    private static float[] Multiply(float[] a, float[] b)
    {
        var m = new float[16];
        for (var r = 0; r < 4; r++)
        {
            for (var c = 0; c < 4; c++)
            {
                for (var k = 0; k < 4; k++) { m[r * 4 + c] += a[r * 4 + k] * b[k * 4 + c]; }
            }
        }
        return m;
    }

    [Fact]
    public void ABoxAheadOfTheCameraIsSeen()
    {
        Assert.True(ViewBox.Seen(Perspective(), (0f, 0f, -10f), (1f, 0.01f, 3f), 0f));
    }

    [Fact]
    public void ABoxBehindTheCameraOrBesideItsViewIsNot()
    {
        Assert.False(ViewBox.Seen(Perspective(), (0f, 0f, 10f), (1f, 0.01f, 3f), 0f));
        Assert.False(ViewBox.Seen(Perspective(), (30f, 0f, -10f), (1f, 0.01f, 3f), 0f));
        Assert.False(ViewBox.Seen(Perspective(), (0f, 0f, -150f), (1f, 0.01f, 3f), 0f));
    }

    [Fact]
    public void ABoxAcrossTheViewsEdgeIsSeen()
    {
        // At 10 away the view reaches 10 either side: this box spans 9 to 13.
        Assert.True(ViewBox.Seen(Perspective(), (11f, 0f, -10f), (2f, 0.01f, 0.5f), 0f));
    }

    [Fact]
    public void TheMarginCountsABoxJustOutsideAsSeen()
    {
        // This box spans 10.5 to 11.5 at 10 away, just past the view's edge.
        Assert.False(ViewBox.Seen(Perspective(), (11f, 0f, -10f), (0.5f, 0.01f, 0.01f), 0f));
        Assert.True(ViewBox.Seen(Perspective(), (11f, 0f, -10f), (0.5f, 0.01f, 0.01f), 1f));
    }

    [Fact]
    public void TheCamerasPlaceMoves()
    {
        Assert.True(ViewBox.Seen(Perspective(camX: 100f), (100f, 0f, -10f), (1f, 0.01f, 3f), 0f));
        Assert.False(ViewBox.Seen(Perspective(camX: 100f), (0f, 0f, -10f), (1f, 0.01f, 3f), 0f));
    }

    [Fact]
    public void AnOrthographicViewFromAboveSeesWhatLiesUnderIt()
    {
        Assert.True(ViewBox.Seen(TopDown(), (5f, 0f, -5f), (2f, 0.01f, 4f), 0f));
        Assert.False(ViewBox.Seen(TopDown(), (25f, 0f, 0f), (2f, 0.01f, 4f), 0f));
        Assert.False(ViewBox.Seen(TopDown(), (0f, 30f, 0f), (2f, 0.01f, 4f), 0f));
    }

    [Fact]
    public void AMatrixTheTestCannotReadCountsAsSeen()
    {
        Assert.True(ViewBox.Seen(new float[9], (500f, 0f, 0f), (1f, 1f, 1f), 0f));
        var broken = Perspective();
        Array.Fill(broken, float.NaN);
        Assert.True(ViewBox.Seen(broken, (500f, 0f, 0f), (1f, 1f, 1f), 0f));
    }
}
