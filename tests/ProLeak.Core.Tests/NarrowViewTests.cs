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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALiftMovesAPointUpByThatShareOfHalfThePane(bool orthographic)
    {
        // A point dead ahead lands in the middle (0); lifted by 0.2, it lands 0.2 up. The second
        // row of a projection: y' = m11 y + m12 z + m13 w, over w' = -z with perspective, 1 without.
        var (column, add) = NarrowView.Lift(orthographic, 0.2);
        double y = 0.0, z = -10.0;
        var row = new[] { 0.0, 1.5, 0.0, 0.0 };
        row[column] += add;
        var clip = row[1] * y + row[2] * z + row[3];
        var w = orthographic ? 1.0 : -z;
        Assert.Equal(0.2, clip / w, 6);
    }
}
