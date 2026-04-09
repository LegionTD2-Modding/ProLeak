using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class ScreenViewTests
{
    [Fact]
    public void ANewViewNeedsWhereItStandsAndItsAreaAndStartsLookingDownTheMap()
    {
        var (view, error) = ScreenView.Parse("{\"x\": 20, \"z\": 80, \"area\": [0.5, 0, 0.5, 1]}");
        Assert.Null(error);
        Assert.Equal((20f, 30f, 80f, 0f, 60f), (view!.X, view.Y, view.Z, view.Yaw, view.Pitch));
        Assert.Null(view.Fov);
        Assert.Equal("a new view needs area", ScreenView.Parse("{\"x\": 20, \"z\": 80}").Error);
    }

    [Fact]
    public void AChangeKeepsWhatItDoesNotName()
    {
        var (view, _) = ScreenView.Parse("{\"x\": 20, \"z\": 80, \"fov\": 50, \"area\": [0, 0, 0.5, 0.5]}");
        var (moved, error) = ScreenView.Parse("{\"y\": 45, \"fov\": null}", view);
        Assert.Null(error);
        Assert.Equal((20f, 45f, 80f), (moved!.X, moved.Y, moved.Z));
        Assert.Null(moved.Fov);
        Assert.Equal(0.5f, moved.Area.Width);
    }

    [Theory]
    [InlineData("{\"x\": 1, \"z\": 1, \"area\": [0, 0, 0, 1]}", "an area's width and height are above 0")]
    [InlineData("{\"x\": 1, \"z\": 1, \"area\": [0.6, 0, 0.5, 1]}", "an area lies inside the screen")]
    [InlineData("{\"x\": 1, \"z\": 1, \"area\": [0, 0, 1]}", "an area is [left, top, width, height], fractions of the screen from its top-left corner")]
    [InlineData("{\"x\": 1, \"z\": 1, \"area\": [0, 0, 1, 1], \"pitch\": 95}", "pitch must be a number from -90 to 90")]
    [InlineData("{\"x\": 1, \"z\": 1, \"area\": [0, 0, 1, 1], \"roll\": 5}", "unknown view key roll")]
    public void AViewOutOfRangeIsRefusedSayingWhy(string json, string error)
    {
        Assert.Equal(error, ScreenView.Parse(json).Error);
    }

    [Fact]
    public void AnAreaFromTheTopIsAViewportFromTheBottom()
    {
        var (area, _) = ScreenArea.Of(new object?[] { "0", "0.25", "0.5", "0.25" });
        Assert.Equal((0f, 0.5f, 0.5f, 0.25f), area!.Value.Viewport);
    }
}
