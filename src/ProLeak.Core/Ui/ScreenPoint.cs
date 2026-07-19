using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// A point the game's page names as fractions of the screen from its bottom left, in the window's
/// pixels from its top left (where the mouse is put).
/// </summary>
public static class ScreenPoint
{
    /// <summary>
    /// The pixel at (<paramref name="x"/>, <paramref name="y"/>) on a window <paramref name="width"/>
    /// by <paramref name="height"/> pixels, or null for a point off the screen or not a number.
    /// </summary>
    public static (int X, int Y)? Of(double x, double y, int width, int height)
    {
        if (width <= 0 || height <= 0 || !(x >= 0.0 && x <= 1.0) || !(y >= 0.0 && y <= 1.0)) { return null; }
        var px = Math.Min(width - 1, Convert.ToInt32(Math.Floor(x * width)));
        var py = Math.Min(height - 1, Convert.ToInt32(Math.Floor((1.0 - y) * height)));
        return (px, py);
    }
}
