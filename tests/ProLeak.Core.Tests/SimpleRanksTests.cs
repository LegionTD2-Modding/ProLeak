using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class SimpleRanksTests
{
    [Theory]
    [InlineData(999, "icons/Ranks/Simple/Unranked.png")]
    [InlineData(1000, "icons/Ranks/Simple/Bronze.png")]
    [InlineData(1399, "icons/Ranks/Simple/Silver.png")]
    [InlineData(1400, "icons/Ranks/Simple/Gold.png")]
    [InlineData(1600, "icons/Ranks/Simple/Platinum.png")]
    [InlineData(1800, "icons/Ranks/Simple/Diamond.png")]
    [InlineData(2000, "icons/Ranks/Simple/Expert.png")]
    [InlineData(2200, "icons/Ranks/Simple/Master.png")]
    [InlineData(2400, "icons/Ranks/Simple/SeniorMaster.png")]
    [InlineData(2600, "icons/Ranks/Simple/GrandMaster.png")]
    [InlineData(2800, "icons/Ranks/Simple/Legend.png")]
    public void ARatingTakesTheLoadingScreensSimpleIcon(int rating, string icon) => Assert.Equal(icon, SimpleRanks.Icon(rating));

    [Fact]
    public void NoRatingHasNoIcon() => Assert.Null(SimpleRanks.Icon(0));
}
