using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// The divider between the panes left of the screen's middle and those right of it: a gap
/// <see cref="Pixels"/> wide, each side's panes stopping short of the middle by half of it, which a
/// camera under the panes fills in <see cref="Red"/>, <see cref="Green"/>, <see cref="Blue"/> (the
/// boards' title colour). Drawn by the cameras, it lies under everything the game draws over them:
/// the top bar, its phase pictures, the page.
/// </summary>
public static class PaneGap
{
    public const int Pixels = 4;
    public const float Red = 24f / 255f;
    public const float Green = 52f / 255f;
    public const float Blue = 56f / 255f;

    // An edge this close to the middle (a share of the screen's width) stands on it.
    private const float OnMiddle = 0.001f;

    /// <summary>Whether panes in these areas (left and width, each a share of the screen) meet at the middle, so the gap shows.</summary>
    public static bool Parted(System.Collections.Generic.IEnumerable<(float Left, float Width)> areas)
    {
        var left = false;
        var right = false;
        foreach (var (x, w) in areas)
        {
            left |= Math.Abs(x + w - 0.5f) < OnMiddle;
            right |= Math.Abs(x - 0.5f) < OnMiddle;
        }
        return left && right;
    }

    /// <summary>
    /// A pane's viewport (x and width, shares of a screen <paramref name="screenWidth"/> pixels
    /// wide) stopping half the gap short of the middle where it meets it.
    /// </summary>
    public static (float X, float Width) Inset(float x, float width, int screenWidth)
    {
        if (screenWidth <= 0) { return (x, width); }
        var half = Pixels / 2f / screenWidth;
        if (Math.Abs(x - 0.5f) < OnMiddle) { return (x + half, Math.Max(0f, width - half)); }
        if (Math.Abs(x + width - 0.5f) < OnMiddle) { return (x, Math.Max(0f, width - half)); }
        return (x, width);
    }
}
