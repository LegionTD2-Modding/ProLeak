using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class RefileWatchTests
{
    [Fact]
    public void TheTowersSettleOnceTwoReadsAgreePastTheLeastWait()
    {
        var w = new RefileWatch();
        w.Begin(10f);
        Assert.True(w.Due(10f));
        w.Read(10f, "a");
        Assert.False(w.Due(10.1f));
        w.Read(10.25f, "a");
        // Agreeing, but sooner than the least wait.
        Assert.True(w.Active);
        w.Read(10.5f, "a");
        Assert.False(w.Active);
        Assert.False(w.GaveUp);
    }

    [Fact]
    public void TowersStillChangingKeepItLoading()
    {
        var w = new RefileWatch();
        w.Begin(0f);
        w.Read(0f, "a");
        w.Read(0.25f, "b");
        w.Read(0.5f, "c");
        w.Read(0.75f, "d");
        Assert.True(w.Active);
        w.Read(1f, "d");
        Assert.False(w.Active);
    }

    [Fact]
    public void ReadsThatNeverAgreeStopAtTheMostWait()
    {
        var w = new RefileWatch();
        w.Begin(0f);
        for (var i = 0; i < 30; i++) { w.Read(i * 0.25f, i.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
        Assert.False(w.Active);
        Assert.True(w.GaveUp);
    }
}
