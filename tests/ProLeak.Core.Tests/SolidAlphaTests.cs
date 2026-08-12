using System.Linq;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class SolidAlphaTests
{
    // The game's shield tops out at 89, with specks of 1 around it: made fully opaque, each speck
    // would show as a white dot.
    [Fact]
    public void TheMostOpaquePixelsBecomeFullyOpaqueAndFaintSpecksStayFaint()
    {
        var rgba = new byte[] { 255, 255, 255, 89, 255, 255, 255, 1, 255, 255, 255, 0, 255, 255, 255, 45 };
        SolidAlpha.Apply(rgba);
        Assert.Equal(new byte[] { 255, 255, 255, 255, 255, 255, 255, 3, 255, 255, 255, 0, 255, 255, 255, 129 }, rgba);
    }

    [Fact]
    public void APictureAlreadyFullyOpaqueSomewhereStaysAsItIs()
    {
        var rgba = new byte[] { 1, 2, 3, 255, 4, 5, 6, 30 };
        SolidAlpha.Apply(rgba);
        Assert.Equal(new byte[] { 1, 2, 3, 255, 4, 5, 6, 30 }, rgba);
    }

    [Fact]
    public void AClearPictureStaysClear()
    {
        var empty = new byte[] { 1, 2, 3, 0, 4, 5, 6, 0 };
        SolidAlpha.Apply(empty);
        Assert.Equal(new byte[] { 1, 2, 3, 0, 4, 5, 6, 0 }, empty);
    }

    [Fact]
    public void TheSolidCopiesLieInProLeaksUiFolderUnderTheGamesNames()
    {
        Assert.Equal(new[] { "proleak/solid/ui/attack_wht.png", "proleak/solid/ui/defense_wht.png",
            "proleak/solid/small-icons/left-arrow.png", "proleak/solid/small-icons/right-arrow.png" },
            SolidAlpha.UiPictures.Select(p => SolidAlpha.Address("proleak", p)));
        Assert.Equal("proleak/solid/ui/attack_wht.png", SolidAlpha.Address("proleak", "ui/attack_wht.png"));
    }
}
