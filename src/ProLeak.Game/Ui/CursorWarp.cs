using System;
using System.Runtime.InteropServices;
using ProLeak.Core.Ui;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// Puts the mouse on a point of the game's window (<see cref="ScreenPoint"/>): the game reads the
/// mouse through Unity's old input, which can only read it, so the window system moves it. Main
/// thread.
/// </summary>
internal static class CursorWarp
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Pixel
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr window, ref Pixel point);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    /// <summary>The mouse to (<paramref name="x"/>, <paramref name="y"/>), fractions of the window from its bottom left; false when it stays.</summary>
    public static bool To(double x, double y)
    {
        if (ScreenPoint.Of(x, y, Screen.width, Screen.height) is not { } at) { return false; }
        var window = GetActiveWindow();
        if (window == IntPtr.Zero) { return false; }
        var point = new Pixel { X = at.X, Y = at.Y };
        return ClientToScreen(window, ref point) && SetCursorPos(point.X, point.Y);
    }
}
