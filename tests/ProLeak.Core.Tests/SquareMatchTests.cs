using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class SquareMatchTests
{
    // A planned fighter of the team a replay never saw takes the spells of the tower on its square.
    [Fact]
    public void APlannedFighterFindsTheUnitOnItsSquareOnly()
    {
        var standing = new (float X, float Z, short Unit)[] { (3f, 5f, 12), (5f, 5f, 14) };
        Assert.Equal(12, SquareMatch.On(3f, 5f, standing));
        Assert.Equal(14, SquareMatch.On(5.2f, 4.8f, standing));
        Assert.Equal(-1, SquareMatch.On(4f, 5f, standing));
        Assert.Equal(-1, SquareMatch.On(3f, 7f, standing));
    }
}
