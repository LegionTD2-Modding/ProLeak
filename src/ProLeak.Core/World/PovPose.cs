using System;
using System.Collections.Generic;
using System.Globalization;
using ProLeak.Core.Text;

namespace ProLeak.Core.World;

/// <summary>A camera offset in a unit's own frame: to its right, up, and ahead of it.</summary>
public readonly struct PovOffset : IEquatable<PovOffset>
{
    public PovOffset(float right, float up, float forward)
    {
        Right = right;
        Up = up;
        Forward = forward;
    }

    public float Right { get; }
    public float Up { get; }
    public float Forward { get; }

    public bool Equals(PovOffset o) => Right.Equals(o.Right) && Up.Equals(o.Up) && Forward.Equals(o.Forward);
    public override bool Equals(object? obj) => obj is PovOffset o && Equals(o);
    public override int GetHashCode() => (Right, Up, Forward).GetHashCode();
}

/// <summary>Where a unit view's camera sits relative to the unit it rides.</summary>
public static class PovPose
{
    /// <summary>
    /// The camera position: the anchor point (the unit's head, or the top of its model) moved by
    /// <paramref name="offset"/> in the frame of a unit facing <paramref name="yawDegrees"/>
    /// (Unity's convention: 0 looks along +z, 90 along +x).
    /// </summary>
    public static (float X, float Y, float Z) Position(float anchorX, float anchorY, float anchorZ, float yawDegrees, PovOffset offset)
    {
        var yaw = yawDegrees * Math.PI / 180.0;
        var sin = Math.Sin(yaw);
        var cos = Math.Cos(yaw);
        var x = anchorX + offset.Right * cos + offset.Forward * sin;
        var z = anchorZ - offset.Right * sin + offset.Forward * cos;
        return (Convert.ToSingle(x), anchorY + offset.Up, Convert.ToSingle(z));
    }
}

/// <summary>The settings of a unit view, as plugins pass them.</summary>
public sealed class PovView
{
    public const float MaxOffset = 50;
    public const float MaxPitch = 90;

    private PovView(PovOffset offset, float pitch, bool showUnit)
    {
        Offset = offset;
        Pitch = pitch;
        ShowUnit = showUnit;
    }

    public PovOffset Offset { get; }
    public float Pitch { get; }
    public bool ShowUnit { get; }

    /// <summary>
    /// The view in a JSON object with any of <c>mode</c> (<c>first</c> or <c>third</c>),
    /// <c>right</c>, <c>up</c>, <c>forward</c> (at most <see cref="MaxOffset"/> each way),
    /// <c>pitch</c> (degrees down, at most <see cref="MaxPitch"/> each way) and <c>show_unit</c>; a
    /// third-person view also takes <c>distance</c>, <c>yaw</c>, <c>orbit</c>, <c>mouse_look</c> and
    /// <c>game_keys</c>, a first-person view <c>look_h</c> and <c>look_v</c> (0 to
    /// <see cref="PovLook.MaxRange"/>). Or the reason it is refused.
    /// </summary>
    public static (PovView? View, string? Error) Parse(string json)
    {
        object? root;
        try
        {
            root = JsonTree.Parse(json);
        }
        catch (ArgumentException e)
        {
            return (null, e.Message);
        }
        if (root is not IReadOnlyDictionary<string, object?> obj) { return (null, "the view must be a JSON object"); }
        float right = 0, up = 0, forward = 0, pitch = 0;
        var show = false;
        foreach (var kv in obj)
        {
            var text = kv.Value as string;
            switch (kv.Key)
            {
                case "right":
                case "up":
                case "forward":
                case "pitch":
                    var limit = kv.Key == "pitch" ? MaxPitch : MaxOffset;
                    if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || Math.Abs(v) > limit)
                    {
                        return (null, $"{kv.Key} must be a number from -{limit} to {limit}");
                    }
                    var f = Convert.ToSingle(v);
                    if (kv.Key == "right") { right = f; }
                    else if (kv.Key == "up") { up = f; }
                    else if (kv.Key == "forward") { forward = f; }
                    else { pitch = f; }
                    break;
                case "show_unit":
                    if (text != "true" && text != "false") { return (null, "show_unit must be true or false"); }
                    show = text == "true";
                    break;
                default:
                    return (null, $"unknown view key {kv.Key}");
            }
        }
        return (new PovView(new PovOffset(right, up, forward), pitch, show), null);
    }
}
