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

/// <summary>A camera a plugin adds to the screen: where it stands, where it looks, and the part of the screen it shows on.</summary>
public sealed class ScreenView
{
    /// <summary>The most cameras plugins may add at once: each draws the whole scene again.</summary>
    public const int Most = 4;
    public const float MaxCoordinate = 1000;
    public const float MaxHeight = 500;
    public const float MaxYaw = 360;
    public const float MaxPitch = 90;
    public const float MinFov = 10;
    public const float MaxFov = 120;

    private ScreenView(float x, float y, float z, float yaw, float pitch, float? fov, ScreenArea area)
    {
        X = x;
        Y = y;
        Z = z;
        Yaw = yaw;
        Pitch = pitch;
        Fov = fov;
        Area = area;
    }

    public float X { get; }
    /// <summary>Height above the ground.</summary>
    public float Y { get; }
    public float Z { get; }
    /// <summary>The direction it faces, in degrees (0 looks along +z).</summary>
    public float Yaw { get; }
    /// <summary>Degrees it looks down.</summary>
    public float Pitch { get; }
    /// <summary>Its vertical field of view in degrees; null for the game camera's.</summary>
    public float? Fov { get; }
    public ScreenArea Area { get; }

    /// <summary>
    /// A view from a JSON object with any of <c>x</c>, <c>y</c>, <c>z</c>, <c>yaw</c>,
    /// <c>pitch</c>, <c>fov</c> (null: the game camera's) and <c>area</c>
    /// (<see cref="ScreenArea.Of"/>), over <paramref name="current"/>; a new view needs
    /// <c>x</c>, <c>z</c> and <c>area</c>, and starts 30 high, facing +z, looking 60 degrees down.
    /// Or the reason it is refused.
    /// </summary>
    public static (ScreenView? View, string? Error) Parse(string json, ScreenView? current = null)
    {
        object? root;
        try { root = JsonTree.Parse(json); }
        catch (ArgumentException e) { return (null, e.Message); }
        if (root is not IReadOnlyDictionary<string, object?> obj) { return (null, "a view must be a JSON object"); }
        if (current == null)
        {
            var missing = new[] { "x", "z", "area" }.FirstOrDefault(k => !obj.ContainsKey(k));
            if (missing != null) { return (null, $"a new view needs {missing}"); }
        }
        float x = current?.X ?? 0, y = current?.Y ?? 30, z = current?.Z ?? 0, yaw = current?.Yaw ?? 0, pitch = current?.Pitch ?? 60;
        var fov = current?.Fov;
        var area = current?.Area ?? ScreenArea.Full;
        foreach (var kv in obj)
        {
            if (kv.Key == "area")
            {
                var (a, error) = ScreenArea.Of(kv.Value);
                if (a == null) { return (null, error); }
                area = a.Value;
                continue;
            }
            if (kv.Key == "fov" && kv.Value == null)
            {
                fov = null;
                continue;
            }
            var (low, high) = kv.Key switch
            {
                "x" or "z" => (-MaxCoordinate, MaxCoordinate),
                "y" => (0f, MaxHeight),
                "yaw" => (-MaxYaw, MaxYaw),
                "pitch" => (-MaxPitch, MaxPitch),
                "fov" => (MinFov, MaxFov),
                _ => (float.NaN, float.NaN),
            };
            if (float.IsNaN(low)) { return (null, $"unknown view key {kv.Key}"); }
            if (!double.TryParse(kv.Value as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || v < low || v > high)
            {
                return (null, $"{kv.Key} must be a number from {low.ToString(CultureInfo.InvariantCulture)} to {high.ToString(CultureInfo.InvariantCulture)}");
            }
            var f = Convert.ToSingle(v);
            switch (kv.Key)
            {
                case "x": x = f; break;
                case "y": y = f; break;
                case "z": z = f; break;
                case "yaw": yaw = f; break;
                case "pitch": pitch = f; break;
                default: fov = f; break;
            }
        }
        return (new ScreenView(x, y, z, yaw, pitch, fov, area), null);
    }

    /// <summary>The view as plugins read it.</summary>
    public string Json(float fov) => Text.Json.Write(new Dictionary<string, object?>
    {
        ["x"] = X, ["y"] = Y, ["z"] = Z, ["yaw"] = Yaw, ["pitch"] = Pitch, ["fov"] = Fov ?? fov, ["area"] = Area.ToList(),
    });
}
