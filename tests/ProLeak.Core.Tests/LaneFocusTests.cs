using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class LaneFocusTests
{
    [Fact]
    public void TheCameraGoesToTheMiddleOfTheFightersOnTheLane()
    {
        // A lane from (10, 20); two fighters on its grid, at cells (2, 4) and (6, 8).
        var middle = LaneFocus.Middle(10f, 20f, new[] { LaneFocus.Cell(2, 4), LaneFocus.Cell(6, 8) });
        Assert.NotNull(middle);
        Assert.Equal(12f, middle!.Value.X, 4);
        Assert.Equal(23f, middle.Value.Z, 4);
    }

    [Fact]
    public void ALaneWithoutFightersHasNoMiddle()
    {
        Assert.Null(LaneFocus.Middle(10f, 20f, new (float, float)[0]));
    }
}
