using System;
using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class ChevronsTests
{
    private const int Side = 64;

    private static byte At(byte[] mask, double x, double y) =>
        mask[Convert.ToInt32(Math.Floor(y * (Side - 1))) * Side + Convert.ToInt32(Math.Floor(x * (Side - 1)))];

    [Fact]
    public void TwoChevronsPointDownTheMiddle()
    {
        var mask = Chevrons.Mask(Side);
        Assert.Equal(Side * Side, mask.Length);
        // Down the middle, from the top: clear, the upper chevron's tip, clear, the lower chevron's tip, clear.
        var middle = Enumerable.Range(0, Side).Select(y => mask[y * Side + Side / 2] > 127).ToArray();
        var runs = middle.Zip(middle.Skip(1), (a, b) => a != b).Count(c => c);
        Assert.Equal(4, runs);
        Assert.False(middle[0]);
        Assert.False(middle[Side - 1]);
        // An arm rises toward the sides: the upper chevron's arms reach the top corners' height.
        Assert.True(At(mask, 0.15, 0.2) > 127);
        Assert.True(At(mask, 0.85, 0.2) > 127);
        Assert.Equal(0, At(mask, 0.02, 0.98));
    }

    [Fact]
    public void TheChevronsAreMirrored()
    {
        var mask = Chevrons.Mask(Side);
        for (var y = 0; y < Side; y++)
        {
            for (var x = 0; x < Side; x++) { Assert.Equal(mask[y * Side + x], mask[y * Side + Side - 1 - x]); }
        }
    }
}
