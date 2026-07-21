using System;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class NarrowViewTests
{
    [Fact]
    public void APerspectivePaneKeepsTheShareOfItsHorizontalAngle()
    {
        // 90 degrees across (45 each side): 72 across once narrowed.
        var m00 = 1.0 / Math.Tan(45.0 * Math.PI / 180.0);
        var scaled = m00 * NarrowView.Scale(m00, orthographic: false, NarrowView.Share);
        Assert.Equal(36.0, Math.Atan(1.0 / scaled) * 180.0 / Math.PI, 6);
    }

    [Fact]
    public void AStraightDownPaneKeepsTheShareOfItsWidthAboutItsCentre()
    {
        // 40 units across: 32 once narrowed, the centre where it was (the row's offset scales with it).
        var m00 = 2.0 / 40.0;
        Assert.Equal(32.0, 2.0 / (m00 * NarrowView.Scale(m00, orthographic: true, NarrowView.Share)), 6);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.0)]
    [InlineData(1.5)]
    public void AShareOfTheWholeViewOrNoneLeavesTheViewAlone(double share) =>
        Assert.Equal(1.0, NarrowView.Scale(1.2, orthographic: false, share));
}
