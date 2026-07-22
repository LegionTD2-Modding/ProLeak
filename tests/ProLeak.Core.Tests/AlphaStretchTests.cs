using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class AlphaStretchTests
{
    [Fact]
    public void AFaintPictureBecomesSolidWithItsEdgesInProportion()
    {
        var rgba = new byte[] { 255, 255, 255, 89, 255, 255, 255, 44, 255, 255, 255, 0 };
        AlphaStretch.Solid(rgba);
        Assert.Equal(255, rgba[3]);
        Assert.Equal(126, rgba[7]);
        Assert.Equal(0, rgba[11]);
        Assert.Equal(255, rgba[0]);
    }

    [Fact]
    public void ASolidOrEmptyPictureStaysAsItIs()
    {
        var solid = new byte[] { 1, 2, 3, 255, 4, 5, 6, 10 };
        AlphaStretch.Solid(solid);
        Assert.Equal(new byte[] { 1, 2, 3, 255, 4, 5, 6, 10 }, solid);
        var empty = new byte[] { 1, 2, 3, 0 };
        AlphaStretch.Solid(empty);
        Assert.Equal(0, empty[3]);
    }
}
