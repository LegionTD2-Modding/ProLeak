using ProLeak.Core.GameAssets;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneSpaceTests
{
    // A lane 10 wide (x) and 20 long (z) whose mesh lies in its own x and y, turned flat on the map
    // at height 3: plane a is the world's x, plane b the world's z, offset by the lane's corner.
    private static readonly PlaneUv Uv = PlaneUv.Fit(new[] { (0f, 0f, 0f, 0f), (10f, 0f, 1f, 0f), (0f, 20f, 0f, 1f) })!;
    private static readonly float[] A = { 1f, 0f, 0f, -40f };
    private static readonly float[] B = { 0f, 0f, 1f, -60f };

    private static (float U, float V, float H) At(float[] m, float x, float y, float z) =>
        (m[0] * x + m[1] * y + m[2] * z + m[3], m[4] * x + m[5] * y + m[6] * z + m[7], m[8] * x + m[9] * y + m[10] * z + m[11]);

    [Fact]
    public void APointOfTheLaneGivesItsPlaceOnTheTextureAndNoHeight()
    {
        var m = LaneSpace.FromWorld(Uv, A, B, (0f, 1f, 0f), (45f, 3f, 70f))!;
        var (u, v, h) = At(m, 45f, 3f, 70f);
        Assert.Equal(0.5f, u, 5);
        Assert.Equal(0.5f, v, 5);
        Assert.Equal(0f, h, 5);
        Assert.Equal(new[] { 0f, 0f, 0f, 1f }, m[12..]);
    }

    [Fact]
    public void HeightCountsMapUnitsTowardTheSkyWhicheverWayTheNormalFaces()
    {
        var up = LaneSpace.FromWorld(Uv, A, B, (0f, 2f, 0f), (45f, 3f, 70f))!;
        var down = LaneSpace.FromWorld(Uv, A, B, (0f, -1f, 0f), (45f, 3f, 70f))!;
        Assert.Equal(2f, At(up, 45f, 5f, 70f).H, 5);
        Assert.Equal(-4f, At(down, 41f, -1f, 62f).H, 5);
    }

    [Fact]
    public void ANormalWithNoLengthGivesNothing() =>
        Assert.Null(LaneSpace.FromWorld(Uv, A, B, (0f, 0f, 0f), (0f, 0f, 0f)));
}
