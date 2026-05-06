using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class HudPicturesTests
{
    [Fact]
    public void APictureNamedFromTheHudFolderIsReadThere() => Assert.Equal("hud/img/icons/Proton.png", HudPictures.Path("icons/Proton.png"));

    [Fact]
    public void APictureNamedFromTheUiFolderKeepsItsPath() => Assert.Equal("hud/img/icons/Proton.png", HudPictures.Path("hud/img/icons/Proton.png"));
}
