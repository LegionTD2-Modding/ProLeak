using ProLeak.Core.Requests;
using Xunit;

namespace ProLeak.Core.Tests;

public class MastermindStatusTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(4, true)]
    [InlineData(7, true)]
    [InlineData(9, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(5, false)]
    [InlineData(6, false)]
    [InlineData(8, false)]
    public void TheWindowTakesAClickOnSelectableGlowingSpecialAndHighlightedPlaystyles(int status, bool clickable) =>
        Assert.Equal(clickable, MastermindStatus.Clickable(status));

    [Theory]
    [InlineData(0, true, false)]
    [InlineData(1, true, false)]
    [InlineData(7, true, false)]
    [InlineData(5, false, true)]
    [InlineData(6, false, true)]
    [InlineData(2, false, false)]
    [InlineData(8, false, false)]
    public void TheMegamindWindowRollsAllButTheModesBansAndThoseItHides(int status, bool rolls, bool banned) =>
        Assert.Equal((rolls, banned), (MastermindStatus.Rolls(status), MastermindStatus.ModeBanned(status)));
}
