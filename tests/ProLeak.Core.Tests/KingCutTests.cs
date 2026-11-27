using ProLeak.Core.Ui;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class KingCutTests
{
    private static (ushort, float?)[] Results(float? first, float? second) => new (ushort, float?)[] { (1, first), (2, second) };

    [Fact]
    public void ASideCutsOnceEveryPlayerHasFinished()
    {
        var cut = new KingCut();
        Assert.False(cut.Shows(Results(0f, null), 10f, starting: false));
        Assert.True(cut.Shows(Results(0f, 0f), 10f, starting: false));
    }

    [Fact]
    public void ASideWaitsAfterItsLastFinisherLeaked()
    {
        var cut = new KingCut();
        Assert.False(cut.Shows(Results(0f, null), 10f, starting: false));
        Assert.False(cut.Shows(Results(0f, 12f), 11f, starting: false));
        Assert.True(cut.Due(14f));
        Assert.True(cut.Shows(Results(0f, 12f), 14f, starting: false));
        Assert.False(cut.Due(15f));
    }

    // The stream camera weighs only the result that came in last: an earlier leak by the other
    // player does not hold the cut back.
    [Fact]
    public void AnEarlierLeakDoesNotHoldTheCutBack()
    {
        var cut = new KingCut();
        Assert.False(cut.Shows(Results(5f, null), 10f, starting: false));
        Assert.True(cut.Shows(Results(5f, 0f), 11f, starting: false));
    }

    [Fact]
    public void ResultsComingInTogetherWeighTheLastPlayerInOrder()
    {
        Assert.False(new KingCut().Shows(Results(0f, 3f), 10f, starting: false));
        Assert.True(new KingCut().Shows(Results(3f, 0f), 10f, starting: false));
    }

    [Fact]
    public void AnOverviewStartingOnAFinishedSideCutsAtOnce() =>
        Assert.True(new KingCut().Shows(Results(0f, 12f), 10f, starting: true));

    [Fact]
    public void ResetForgetsWhoFinished()
    {
        var cut = new KingCut();
        Assert.True(cut.Shows(Results(0f, 0f), 10f, starting: false));
        cut.Reset();
        Assert.False(cut.Shows(Results(0f, null), 11f, starting: false));
        Assert.False(cut.Due(20f));
    }

    [Fact]
    public void ASideWithNobodyPlayingNeverCuts() =>
        Assert.False(new KingCut().Shows(System.Array.Empty<(ushort, float?)>(), 10f, starting: false));

    [Theory]
    [InlineData(true, false, 0f, 0.5f)]
    [InlineData(false, true, 0.5f, 0.5f)]
    [InlineData(true, true, 0f, 1f)]
    public void TheFadeCoversTheSidesThatChanged(bool west, bool east, float left, float width)
    {
        var area = KingCut.FadeArea(west, east);
        Assert.NotNull(area);
        Assert.Equal(left, area!.Value.Left);
        Assert.Equal(0f, area.Value.Top);
        Assert.Equal(width, area.Value.Width);
        Assert.Equal(1f, area.Value.Height);
    }

    [Fact]
    public void NoSideChangedNoFade() => Assert.Null(KingCut.FadeArea(false, false));
}
