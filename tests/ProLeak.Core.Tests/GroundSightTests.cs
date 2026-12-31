using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GroundSightTests
{
    private static readonly (float, float, float) Eye = (10f, 20f, 0f);

    [Fact]
    public void ASightMeetsTheGroundWhereItsHeightIs()
    {
        Assert.Equal((10f, 20f), GroundSight.Meets(Eye, (0f, -1f, 1f), (_, _) => 0f));
        // Lower ground is met farther on.
        Assert.Equal((10f, 21.5f), GroundSight.Meets(Eye, (0f, -1f, 1f), (_, z) => z > 15f ? -1.5f : 0f));
    }

    [Fact]
    public void ASightAtTheSkyMeetsNothing()
    {
        Assert.Null(GroundSight.Meets(Eye, (0f, 0f, 1f), (_, _) => 0f));
        Assert.Null(GroundSight.Meets(Eye, (0f, 1f, 1f), (_, _) => 0f));
        Assert.Null(GroundSight.Meets((10f, -5f, 0f), (0f, -1f, 1f), (_, _) => 0f));
    }

    [Fact]
    public void ARaisedPointStaysOnItsLineToTheEye()
    {
        var (x, y, z) = GroundSight.Raise((10f, 0f, 20f), Eye, 2f);
        Assert.Equal((10f, 2f, 18f), (x, y, z));
        Assert.Equal((10f, 21f, 20f), GroundSight.Raise((10f, 19f, 20f), Eye, 2f));
    }
}
