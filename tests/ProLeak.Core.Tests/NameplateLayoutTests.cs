using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class NameplateLayoutTests
{
    [Fact]
    public void TheGapToTheBarStaysTheSameWhenTheBarGrows()
    {
        // Zooming in makes the bar taller on screen: its top edge moves up, and the label with it.
        var normal = NameplateLayout.LabelCentreY(barTopY: 500, spacing: 10, screenHeight: 1080, labelHalfHeight: 12);
        var zoomed = NameplateLayout.LabelCentreY(barTopY: 540, spacing: 10, screenHeight: 1080, labelHalfHeight: 24);
        Assert.Equal(10, normal - 12 - 500);       // label bottom - bar top
        Assert.Equal(10, zoomed - 24 - 540);
    }

    [Fact]
    public void SpacingScalesWithTheScreen() =>
        Assert.Equal(20, NameplateLayout.LabelCentreY(0, 10, 2160, 0));

    [Fact]
    public void ANegativeSpacingPutsTheLabelOnTheBar() =>
        Assert.True(NameplateLayout.LabelCentreY(500, -30, 1080, 10) < 500);
}
