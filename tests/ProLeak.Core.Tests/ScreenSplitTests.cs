using System.Linq;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class ScreenSplitTests
{
    [Fact]
    public void AGridIsInReadingOrder()
    {
        var (areas, error) = ScreenSplit.Grid(2, 2);
        Assert.Null(error);
        Assert.Equal(new[] { (0f, 0f), (0.5f, 0f), (0f, 0.5f), (0.5f, 0.5f) }, areas!.Select(a => (a.Left, a.Top)));
        Assert.All(areas!, a => Assert.Equal((0.5f, 0.5f), (a.Width, a.Height)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(5, 1)]
    [InlineData(3, 2)]
    public void AGridOfMoreThanFourPanesOrNoneIsRefused(int columns, int rows)
    {
        Assert.Equal("a split has 1 to 4 panes", ScreenSplit.Grid(columns, rows).Error);
    }

    [Theory]
    [InlineData("[[0, 0, 0.5, 1], [0.5, 0, 0.5, 0.5], [0.5, 0.5, 0.5, 0.5]]", null)]
    [InlineData("[]", "a split is a list of 1 to 4 areas")]
    [InlineData("[[0, 0, 0, 1]]", "an area's width and height are above 0")]
    [InlineData("[[0.6, 0, 0.5, 1]]", "an area lies inside the screen")]
    [InlineData("[[0, 0, 1]]", "an area is [left, top, width, height], fractions of the screen from its top-left corner")]
    public void ASplitOfAreasIsCheckedSayingWhy(string json, string? error)
    {
        Assert.Equal(error, ScreenSplit.Parse(json).Error);
    }

    [Fact]
    public void AnAreaFromTheTopIsAViewportFromTheBottom()
    {
        var (area, _) = ScreenArea.Of(new object?[] { "0", "0.25", "0.5", "0.25" });
        Assert.Equal((0f, 0.5f, 0.5f, 0.25f), area!.Value.Viewport);
    }
}

public class PaneLookTests
{
    [Fact]
    public void ALookNeedsAPointAndMayChangeTheZoom()
    {
        var (look, error) = PaneLook.Parse("{\"x\": 20, \"z\": 80}");
        Assert.Null(error);
        Assert.Equal((20f, 80f), (look!.X, look.Z));
        Assert.Null(look.Zoom);
        Assert.Equal(35f, PaneLook.Parse("{\"x\": 20, \"z\": 80, \"zoom\": 35}").Look!.Zoom);
    }

    [Theory]
    [InlineData("{\"x\": 20}", "a look needs x and z")]
    [InlineData("{\"x\": 20, \"z\": 1, \"zoom\": 0}", "zoom must be a number from 1 to 300")]
    [InlineData("{\"x\": 20, \"z\": 1, \"yaw\": 3}", "unknown look key yaw")]
    public void ALookOutOfRangeIsRefusedSayingWhy(string json, string error)
    {
        Assert.Equal(error, PaneLook.Parse(json).Error);
    }
}
