using ProLeak.Core.Ui;
using ProLeak.Core.World;
using Xunit;

namespace ProLeak.Core.Tests;

public class CutFadeTests
{
    private static readonly ScreenArea TopLeft = new(0f, 0f, 0.5f, 0.5f);
    private static readonly ScreenArea BottomLeft = new(0f, 0.5f, 0.5f, 0.5f);
    private static readonly ScreenArea BottomRight = new(0.5f, 0.5f, 0.5f, 0.5f);

    private static void Same(ScreenArea expected, ScreenArea? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Left, actual!.Value.Left);
        Assert.Equal(expected.Top, actual.Value.Top);
        Assert.Equal(expected.Width, actual.Value.Width);
        Assert.Equal(expected.Height, actual.Value.Height);
    }

    // A pane moving to a pair's shared middle fades over that pane alone.
    [Fact]
    public void APaneThatLooksElsewhereFadesOverItself() =>
        Same(BottomLeft, CutFade.Area(new[] { (true, false, BottomLeft) }));

    // A king cut fades over its side's half, as the stream camera fades it.
    [Fact]
    public void AKingCutFadesOverItsSide() =>
        Same(new ScreenArea(0f, 0f, 0.5f, 1f), CutFade.Area(new[] { (true, true, TopLeft) }));

    [Fact]
    public void ChangesInSeveralPanesFadeOverTheAreaAroundThem()
    {
        Same(new ScreenArea(0f, 0f, 0.5f, 1f), CutFade.Area(new[] { (true, false, TopLeft), (true, false, BottomLeft) }));
        Same(ScreenArea.Full, CutFade.Area(new[] { (true, false, TopLeft), (false, false, BottomRight) }));
        Same(ScreenArea.Full, CutFade.Area(new[] { (true, true, TopLeft), (false, false, BottomRight) }));
    }

    [Fact]
    public void NothingChangedNoFade() => Assert.Null(CutFade.Area(System.Array.Empty<(bool, bool, ScreenArea)>()));

    [Fact]
    public void TheAreaAroundTwoAreasHoldsBoth()
    {
        Same(new ScreenArea(0f, 0f, 1f, 1f), ScreenArea.Around(TopLeft, BottomRight));
        Same(TopLeft, ScreenArea.Around(TopLeft, TopLeft));
    }
}
