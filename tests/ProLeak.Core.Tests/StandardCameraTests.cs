using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class StandardCameraTests
{
    // The game's camera stands half its height short of the point it centres (CameraApi.FocusCameraOnPoint).
    [Fact]
    public void TheCameraCentresTheMapsMiddleFromItsHighestZoom() =>
        Assert.Equal((60.0, 50.0, 15.0), StandardCamera.Middle(60.0, 40.0, 50.0, inverted: false));

    [Fact]
    public void AnInvertedCameraStandsPastTheMiddle() =>
        Assert.Equal((60.0, 50.0, 65.0), StandardCamera.Middle(60.0, 40.0, 50.0, inverted: true));
}
