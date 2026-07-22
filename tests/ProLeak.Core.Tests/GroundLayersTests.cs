using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GroundLayersTests
{
    [Theory]
    [InlineData("card")]
    [InlineData("chevrons")]
    [InlineData("swords")]
    public void TheNameCardsAndTheirMarksDrawOverTheNightStillUnderTheUnits(string kind)
    {
        var layer = GroundLayers.Of(kind);
        Assert.True(GroundLayers.Queue(layer) > GroundLayers.Queue(GroundLayers.Of("night")));
        Assert.True(GroundLayers.DepthTested(layer));
    }

    [Fact]
    public void TheNightCoversTheGroundTheTintsAndTheFloor()
    {
        var night = GroundLayers.Queue(GroundLayers.Of("night"));
        Assert.False(GroundLayers.DepthTested(GroundLayers.Of("night")));
        Assert.True(GroundLayers.Queue(GroundLayers.Of("tint")) < night);
        Assert.True(GroundLayers.Queue(GroundLayers.Of("lit")) < night);
        Assert.Equal(GroundLayer.Floating, GroundLayers.Of("fighter"));
        Assert.Equal(GroundLayer.OverBars, GroundLayers.Of("leak"));
    }
}
