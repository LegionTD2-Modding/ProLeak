using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class OverviewAlarmsTests
{
    [Fact]
    public void TheKingAlarmStaysOffInTheOverview()
    {
        Assert.False(OverviewAlarms.Allowed("KingTakesDamage", enabled: true, spectatorOverview: true));
        Assert.True(OverviewAlarms.Allowed("KingTakesDamage", enabled: false, spectatorOverview: true));
    }

    [Fact]
    public void OutOfTheOverviewAndForOtherEffectsTheGameDecides()
    {
        Assert.True(OverviewAlarms.Allowed("KingTakesDamage", enabled: true, spectatorOverview: false));
        Assert.True(OverviewAlarms.Allowed("Victory", enabled: true, spectatorOverview: true));
    }
}
