using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// The overview's lane panes see less to each side than their cameras would: the lanes beside
/// theirs and the void past the map stay out. Each pane camera keeps its place and its centre; its
/// horizontal reach shrinks to <see cref="Share"/> (and its vertical reach to a share of its own,
/// whole unless the camera tool turns it: <see cref="PaneTuning"/>), and the picture stretches to
/// fill the pane (past 1, a share sees more than the camera would). A camera with perspective sees
/// that share of its angle; a camera looking straight down (orthographic) sees that share of its
/// span, about its centre. The picture can also move up or down within its pane
/// (<see cref="Lift"/>).
/// </summary>
public static class NarrowView
{
    /// <summary>The part of a lane pane's horizontal view kept.</summary>
    public const double Share = 0.8;

    /// <summary>
    /// What a row of a camera's projection (the first for its width, the second for its height) is
    /// multiplied by to keep <paramref name="share"/> of that view, from the row's own entry on the
    /// diagonal (<paramref name="m00"/>: 1 / tan(half the angle) with perspective, 2 / the span seen
    /// without it). A share past 1 sees more than the camera would, a perspective camera at most
    /// <see cref="WidestHalf"/> degrees to each side.
    /// </summary>
    public static double Scale(double m00, bool orthographic, double share)
    {
        if (!(share > 0.0) || share == 1.0 || !(m00 > 0.0)) { return 1.0; }
        if (orthographic) { return 1.0 / share; }
        var half = Math.Atan(1.0 / m00);
        return Math.Tan(half) / Math.Tan(Math.Min(half * share, WidestHalf * Math.PI / 180.0));
    }

    /// <summary>The widest a perspective pane sees to each side of its centre, in degrees.</summary>
    public const double WidestHalf = 85.0;

    /// <summary>
    /// The entry of a projection's second row that moves the picture up by <paramref name="lift"/>
    /// (a share of half the pane's height), and what to add to it: the third column with
    /// perspective (subtracted, as the view looks down its negative z), the fourth without.
    /// </summary>
    public static (int Column, double Add) Lift(bool orthographic, double lift) => orthographic ? (3, lift) : (2, -lift);
}
