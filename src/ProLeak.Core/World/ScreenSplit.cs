using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.World;

/// <summary>A part of the screen: its left, top, width and height as fractions of the screen, from its top-left corner.</summary>
public readonly struct ScreenArea
{
    public ScreenArea(float left, float top, float width, float height)
    {
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    public float Left { get; }
    public float Top { get; }
    public float Width { get; }
    public float Height { get; }

    public static ScreenArea Full => new(0f, 0f, 1f, 1f);

    /// <summary>The smallest area holding both <paramref name="a"/> and <paramref name="b"/>.</summary>
    public static ScreenArea Around(ScreenArea a, ScreenArea b)
    {
        var left = Math.Min(a.Left, b.Left);
        var top = Math.Min(a.Top, b.Top);
        return new ScreenArea(left, top, Math.Max(a.Left + a.Width, b.Left + b.Width) - left, Math.Max(a.Top + a.Height, b.Top + b.Height) - top);
    }

    /// <summary>The area as a camera's viewport takes it: from the bottom-left corner.</summary>
    public (float X, float Y, float Width, float Height) Viewport => (Left, 1f - Top - Height, Width, Height);

    /// <summary>
    /// The area in a JSON list <c>[left, top, width, height]</c>: each from 0 to 1, a width and
    /// height above 0, and inside the screen. Or the reason it is refused.
    /// </summary>
    public static (ScreenArea? Area, string? Error) Of(object? value)
    {
        const string Shape = "an area is [left, top, width, height], fractions of the screen from its top-left corner";
        if (value is not IReadOnlyList<object?> list || list.Count != 4) { return (null, Shape); }
        var n = new float[4];
        for (var i = 0; i < 4; i++)
        {
            if (!double.TryParse(list[i] as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || v < 0 || v > 1)
            {
                return (null, Shape + ", each from 0 to 1");
            }
            n[i] = Convert.ToSingle(v);
        }
        if (n[2] <= 0 || n[3] <= 0) { return (null, "an area's width and height are above 0"); }
        if (n[0] + n[2] > 1.0001f || n[1] + n[3] > 1.0001f) { return (null, "an area lies inside the screen"); }
        return (new ScreenArea(n[0], n[1], n[2], n[3]), null);
    }

    public IReadOnlyList<object?> ToList() => new object?[] { Left, Top, Width, Height };
}

/// <summary>
/// The screen split into panes, each showing the map through its own camera. The first pane is
/// the game camera's; the others are copies of it, looking the same way.
/// </summary>
public static class ScreenSplit
{
    /// <summary>The most panes at once: each draws the whole scene again.</summary>
    public const int MostPanes = 4;

    /// <summary>A grid of equal panes, in reading order (left to right, then top to bottom).</summary>
    public static (IReadOnlyList<ScreenArea>? Areas, string? Error) Grid(int columns, int rows)
    {
        if (columns < 1 || rows < 1 || columns * rows > MostPanes) { return (null, $"a split has 1 to {MostPanes} panes"); }
        var areas = new List<ScreenArea>();
        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < columns; c++) { areas.Add(new ScreenArea(Convert.ToSingle(c) / columns, Convert.ToSingle(r) / rows, 1f / columns, 1f / rows)); }
        }
        return (areas, null);
    }

    /// <summary>Panes from a JSON list of areas (<see cref="ScreenArea.Of"/>), 1 to <see cref="MostPanes"/>; or the reason it is refused.</summary>
    public static (IReadOnlyList<ScreenArea>? Areas, string? Error) Parse(string json)
    {
        object? root;
        try { root = JsonTree.Parse(json); }
        catch (ArgumentException e) { return (null, e.Message); }
        if (root is not IReadOnlyList<object?> list || list.Count < 1 || list.Count > MostPanes)
        {
            return (null, $"a split is a list of 1 to {MostPanes} areas");
        }
        var areas = new List<ScreenArea>();
        foreach (var item in list)
        {
            var (area, error) = ScreenArea.Of(item);
            if (area == null) { return (null, error); }
            areas.Add(area.Value);
        }
        return (areas, null);
    }
}

/// <summary>Where a pane looks: the map point at its centre, and its camera's height (as the game camera's zoom).</summary>
public sealed class PaneLook
{
    public const float MaxCoordinate = 1000;
    public const float MinZoom = 1;
    public const float MaxZoom = 300;

    private PaneLook(float x, float z, float? zoom)
    {
        X = x;
        Z = z;
        Zoom = zoom;
    }

    public float X { get; }
    public float Z { get; }
    /// <summary>The camera's height; null keeps the pane's.</summary>
    public float? Zoom { get; }

    /// <summary>A look from a JSON object with <c>x</c>, <c>z</c> and, if it changes, <c>zoom</c>; or the reason it is refused.</summary>
    public static (PaneLook? Look, string? Error) Parse(string json)
    {
        object? root;
        try { root = JsonTree.Parse(json); }
        catch (ArgumentException e) { return (null, e.Message); }
        if (root is not IReadOnlyDictionary<string, object?> obj) { return (null, "a look is a JSON object"); }
        var unknown = obj.Keys.FirstOrDefault(k => k is not ("x" or "z" or "zoom"));
        if (unknown != null) { return (null, $"unknown look key {unknown}"); }
        float? Number(string key, float low, float high, out string? error)
        {
            error = null;
            if (!obj.TryGetValue(key, out var raw) || raw == null) { return null; }
            if (!double.TryParse(raw as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || v < low || v > high)
            {
                error = $"{key} must be a number from {low.ToString(CultureInfo.InvariantCulture)} to {high.ToString(CultureInfo.InvariantCulture)}";
                return null;
            }
            return Convert.ToSingle(v);
        }
        var x = Number("x", -MaxCoordinate, MaxCoordinate, out var ex);
        var z = Number("z", -MaxCoordinate, MaxCoordinate, out var ez);
        var zoom = Number("zoom", MinZoom, MaxZoom, out var ezoom);
        var error = ex ?? ez ?? ezoom;
        if (error != null) { return (null, error); }
        if (x == null || z == null) { return (null, "a look needs x and z"); }
        return (new PaneLook(x.Value, z.Value, zoom), null);
    }

    public static PaneLook At(float x, float z, float? zoom) => new(x, z, zoom);
}
