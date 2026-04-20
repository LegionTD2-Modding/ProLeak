using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class PaneOwnerTests
{
    [Fact]
    public void TheNearestPaneThatSeesItDrawsIt()
    {
        // A mark at the edge of the top-left quarter, also seen from the bottom-left one.
        Assert.Equal(1, PaneOwner.Of(new[] { (true, 900f), (true, 400f), (false, 100f), (false, 50f) }));
        Assert.Equal(0, PaneOwner.Of(new[] { (true, 400f), (true, 400f) }));
        Assert.Equal(-1, PaneOwner.Of(new[] { (false, 1f), (false, 2f) }));
    }
}
