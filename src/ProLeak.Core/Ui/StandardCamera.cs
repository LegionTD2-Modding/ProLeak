namespace ProLeak.Core.Ui;

/// <summary>
/// Where the standard view's camera starts in a game watched, once the overview first gives the
/// camera back: over the middle of the map, as high as the player's zoom goes, so it shows as much
/// of the map as it can.
/// </summary>
public static class StandardCamera
{
    /// <summary>
    /// The camera's place (its anchor, as the game moves it) centring the map point
    /// (<paramref name="x"/>, <paramref name="z"/>) from <paramref name="height"/>: half the height
    /// short of the point along the map's length, past it when the camera is inverted, as the game
    /// centres a point (CameraApi.FocusCameraOnPoint).
    /// </summary>
    public static (double X, double Y, double Z) Middle(double x, double z, double height, bool inverted) =>
        (x, height, z - 0.5 * (inverted ? -height : height));
}
