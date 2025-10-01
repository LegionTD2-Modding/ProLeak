using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class NameplateLayoutTests
{
    [Fact]
    public void AtTheStartingZoomTheLabelKeepsItsSize() =>
        Assert.Equal(1, NameplateLayout.LabelScale(NameplateLayout.ReferenceCanvasScale), 6);

    [Fact]
    public void TheLabelGrowsAndShrinksWithTheBar()
    {
        // Zooming out raises the bar canvas's scale; the label follows it in the same ratio.
        Assert.Equal(2.5, NameplateLayout.LabelScale(0.05), 6);
        Assert.Equal(0.6, NameplateLayout.LabelScale(0.012), 6);
    }

    [Fact]
    public void TheGapIsInHealthBarPixels()
    {
        // The gap above the bar scales with the canvas, like the bar itself.
        Assert.Equal(6 * 0.02 + 0.1, NameplateLayout.CentreAboveBar(6, 0.02, 0.1), 6);
        Assert.Equal(6 * 0.05 + 0.25, NameplateLayout.CentreAboveBar(6, 0.05, 0.25), 6);
    }

    [Fact]
    public void ANegativeSpacingMovesTheLabelOntoTheBar() =>
        Assert.True(NameplateLayout.CentreAboveBar(-30, 0.02, 0.1) < 0);

    [Fact]
    public void WithoutABarCanvasTheLabelKeepsItsSize() => Assert.Equal(1, NameplateLayout.LabelScale(0), 6);
}
