using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ScreenPointTests
{
    [Theory]
    [InlineData(0.45, 0.09, 1000, 1000, 450, 910)]
    [InlineData(0.0, 1.0, 1920, 1080, 0, 0)]
    [InlineData(1.0, 0.0, 1920, 1080, 1919, 1079)]
    public void APointOnTheScreenIsAPixelFromTheTopLeft(double x, double y, int width, int height, int px, int py)
    {
        Assert.Equal((px, py), ScreenPoint.Of(x, y, width, height));
    }

    [Theory]
    [InlineData(-0.1, 0.5, 1920, 1080)]
    [InlineData(0.5, 1.5, 1920, 1080)]
    [InlineData(double.NaN, 0.5, 1920, 1080)]
    [InlineData(0.5, double.PositiveInfinity, 1920, 1080)]
    [InlineData(0.5, 0.5, 0, 1080)]
    public void APointOffTheScreenIsNone(double x, double y, int width, int height)
    {
        Assert.Null(ScreenPoint.Of(x, y, width, height));
    }
}
