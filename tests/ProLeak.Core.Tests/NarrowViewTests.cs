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
    [InlineData(-0.5)]
    public void AShareOfTheWholeViewOrNoneLeavesTheViewAlone(double share) =>
        Assert.Equal(1.0, NarrowView.Scale(1.2, orthographic: false, share));

    [Fact]
    public void AShareYetWiderSeesMoreThanTheCamera()
    {
        // 60 degrees across (30 each side): 90 across at a share of 1.5.
        var m00 = 1.0 / Math.Tan(30.0 * Math.PI / 180.0);
        var scaled = m00 * NarrowView.Scale(m00, orthographic: false, 1.5);
        Assert.Equal(45.0, Math.Atan(1.0 / scaled) * 180.0 / Math.PI, 6);
        Assert.Equal(1.0 / 1.5, NarrowView.Scale(0.05, orthographic: true, 1.5), 6);
    }

    [Fact]
    public void APerspectivePaneNeverSeesPastItsWidest()
    {
        var m00 = 1.0 / Math.Tan(60.0 * Math.PI / 180.0);
        var scaled = m00 * NarrowView.Scale(m00, orthographic: false, 2.0);
        Assert.Equal(NarrowView.WidestHalf, Math.Atan(1.0 / scaled) * 180.0 / Math.PI, 6);
    }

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
