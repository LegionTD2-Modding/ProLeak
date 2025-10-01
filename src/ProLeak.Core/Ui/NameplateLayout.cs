namespace ProLeak.Core.Ui;

/// <summary>Where a label goes on screen above a unit's health bar.</summary>
public static class NameplateLayout
{
    /// <summary>
    /// The screen y (pixels, up) of the label's centre: <paramref name="spacing"/> pixels at 1080p
    /// above the top edge of the health bar, plus half the label's own height, so the gap between
    /// the bar and the text stays the same at every zoom.
    /// </summary>
    public static double LabelCentreY(double barTopY, double spacing, double screenHeight, double labelHalfHeight) =>
        barTopY + spacing * screenHeight / 1080.0 + labelHalfHeight;
}
