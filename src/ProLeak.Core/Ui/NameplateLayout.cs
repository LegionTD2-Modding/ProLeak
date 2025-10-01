namespace ProLeak.Core.Ui;

/// <summary>
/// Sizes and places a label so it behaves like the unit's health bar. The game draws the bar on a
/// world canvas whose scale it raises as the camera zooms out (0.01 x clamp(height, 6, 28) x 0.2),
/// so the bar shrinks on screen less than the world does. A label scaled by the same canvas scale,
/// with its gap measured in the canvas's own pixels, grows and shrinks exactly like the bar.
/// </summary>
public static class NameplateLayout
{
    /// <summary>The bar canvas's scale at the game's starting camera height (10).</summary>
    public const double ReferenceCanvasScale = 0.02;

    /// <summary>The label's scale: 1 at the starting camera height, then following the bar.</summary>
    public static double LabelScale(double canvasScale) => canvasScale > 0 ? canvasScale / ReferenceCanvasScale : 1;

    /// <summary>
    /// How far above the top of the bar the label's centre goes, in world units: the gap of
    /// <paramref name="spacing"/> health bar pixels, plus half the label's own height.
    /// </summary>
    public static double CentreAboveBar(double spacing, double canvasScale, double labelHalfHeight) =>
        spacing * canvasScale + labelHalfHeight;
}
