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

    /// <summary>
    /// A third-person camera: <paramref name="distance"/> back from the anchor along a view that
    /// faces <paramref name="yawDegrees"/> and looks <paramref name="pitchDegrees"/> down, so the
    /// camera, turned to that yaw and pitch, looks at the anchor.
    /// </summary>
    public static (float X, float Y, float Z) Orbit(float anchorX, float anchorY, float anchorZ, float yawDegrees, float pitchDegrees,
        float distance)
    {
        var yaw = yawDegrees * Math.PI / 180.0;
        var pitch = pitchDegrees * Math.PI / 180.0;
        var flat = Math.Cos(pitch) * distance;
        return (Convert.ToSingle(anchorX - Math.Sin(yaw) * flat), Convert.ToSingle(anchorY + Math.Sin(pitch) * distance),
            Convert.ToSingle(anchorZ - Math.Cos(yaw) * flat));
    }
}

/// <summary>Turning a third-person view with the mouse.</summary>
public static class PovOrbit
{
    public const float MinPitch = -30;
    public const float MaxPitch = 85;
    public const float MinDistance = 1;

    // Each wheel notch forward brings the camera this much closer, so zooming feels the same near and far.
    private const double WheelFactor = 0.9;

    /// <summary>
    /// The view after the mouse moved: <paramref name="yawDelta"/> and <paramref name="pitchDelta"/>
    /// in degrees, <paramref name="wheel"/> in notches (forward is positive and comes closer).
    /// </summary>
    public static (float Yaw, float Pitch, float Distance) Turn(float yaw, float pitch, float distance, float yawDelta, float pitchDelta,
        float wheel)
    {
        var y = (yaw + yawDelta) % 360;
        if (y < 0) { y += 360; }
        var p = Math.Max(MinPitch, Math.Min(MaxPitch, pitch + pitchDelta));
        var d = Convert.ToSingle(distance * Math.Pow(WheelFactor, wheel));
        return (y, p, Math.Max(MinDistance, Math.Min(PovView.MaxDistance, d)));
    }
}

/// <summary>Looking around in first person, inside a cone around where the unit faces.</summary>
public static class PovLook
{
    public const float MaxRange = 180;

    /// <summary>
    /// The look offset after the mouse moved: <paramref name="yaw"/> and <paramref name="pitch"/>
    /// in degrees from the unit's facing, each kept within half of its range
    /// (<paramref name="rangeH"/>, <paramref name="rangeV"/>) either way.
    /// </summary>
    public static (float Yaw, float Pitch) Turn(float yaw, float pitch, float yawDelta, float pitchDelta, float rangeH, float rangeV) =>
        (Clamp(yaw + yawDelta, rangeH / 2), Clamp(pitch + pitchDelta, rangeV / 2));

    private static float Clamp(float v, float half) => Math.Max(-half, Math.Min(half, v));
}

/// <summary>When a mouse-look view takes the mouse and keys from the game.</summary>
public static class PovCapture
{
    /// <summary>
    /// True while a <paramref name="mouseLook"/> view runs and the player is in none of the game's
    /// menus, its chat or a popup, which need the cursor and the keys.
    /// </summary>
    public static bool Holds(bool mouseLook, bool menu, bool chat, string? popup) => mouseLook && !menu && !chat && string.IsNullOrEmpty(popup);

    /// <summary>
    /// True while the game's own hotkeys wait: a <paramref name="mouseLook"/> view, or one without
    /// <paramref name="gameKeys"/>, runs and the player is in none of the game's menus, its chat or
    /// a popup.
    /// </summary>
    public static bool HoldsKeys(bool mouseLook, bool gameKeys, bool menu, bool chat, string? popup) =>
        (mouseLook || !gameKeys) && !menu && !chat && string.IsNullOrEmpty(popup);
}

public enum PovMode { First, Third }

/// <summary>The settings of a unit view, as plugins pass them.</summary>
public sealed class PovView
{
    public const float MaxOffset = 50;
    public const float MaxPitch = 90;
    public const float MaxDistance = 50;
    public const float MaxYaw = 360;
    public const float DefaultDistance = 6;

    private PovView(PovMode mode, PovOffset offset, float pitch, bool showUnit, float distance, float? yaw, bool orbit,
        float lookH, float lookV, bool mouseLook, bool gameKeys)
    {
        MouseLook = mouseLook;
        GameKeys = gameKeys;
        LookH = lookH;
        LookV = lookV;
        Mode = mode;
        Offset = offset;
        Pitch = pitch;
        ShowUnit = showUnit;
        Distance = distance;
        Yaw = yaw;
        Orbit = orbit;
    }

    public PovMode Mode { get; }
    public PovOffset Offset { get; }
    /// <summary>Degrees the camera looks down.</summary>
    public float Pitch { get; }
    public bool ShowUnit { get; }

    /// <summary>Third person: how far the camera is from the anchor.</summary>
    public float Distance { get; }

    /// <summary>Third person: the direction the camera faces, or null to start behind the unit.</summary>
    public float? Yaw { get; }

    /// <summary>Third person: whether a middle-button drag turns the camera and the wheel moves it.</summary>
    public bool Orbit { get; }

    /// <summary>
    /// Third person: the mouse turns the camera without a button, the cursor stays hidden at the
    /// screen's centre under a crosshair, and the game's own hotkeys and clicks on the world wait
    /// (menus and chat free the cursor and work as usual).
    /// </summary>
    public bool MouseLook { get; }

    /// <summary>
    /// Third person: whether the game's own hotkeys work during the view. Without them the
    /// game's clicks on the world still select, and the keys are the plugin's.
    /// </summary>
    public bool GameKeys { get; }

    /// <summary>First person: the horizontal angle, in degrees, a middle-button drag looks across (0: off).</summary>
    public float LookH { get; }

    /// <summary>First person: the vertical angle, in degrees, a middle-button drag looks across (0: off).</summary>
    public float LookV { get; }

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
        float right = 0, up = 0, forward = 0, pitch = 0, distance = DefaultDistance, lookH = 0, lookV = 0;
        float? yaw = null;
        var show = false;
        var orbit = true;
        var mouseLook = false;
        var gameKeys = true;
        var mode = PovMode.First;
        var thirdOnly = new List<string>();
        var firstOnly = new List<string>();
        foreach (var kv in obj)
        {
            var text = kv.Value as string;
            switch (kv.Key)
            {
                case "mode":
                    if (text == "first") { mode = PovMode.First; }
                    else if (text == "third") { mode = PovMode.Third; }
                    else { return (null, "mode must be first or third"); }
                    break;
                case "right":
                case "up":
                case "forward":
                case "pitch":
                case "distance":
                case "yaw":
                case "look_h":
                case "look_v":
                    var (low, high) = kv.Key switch
                    {
                        "pitch" => (-MaxPitch, MaxPitch),
                        "look_h" or "look_v" => (0f, PovLook.MaxRange),
                        "distance" => (PovOrbit.MinDistance, MaxDistance),
                        "yaw" => (-MaxYaw, MaxYaw),
                        _ => (-MaxOffset, MaxOffset),
                    };
                    if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || v < low || v > high)
                    {
                        return (null, $"{kv.Key} must be a number from {low.ToString(CultureInfo.InvariantCulture)} to {high.ToString(CultureInfo.InvariantCulture)}");
                    }
                    var f = Convert.ToSingle(v);
                    if (kv.Key == "right") { right = f; }
                    else if (kv.Key == "up") { up = f; }
                    else if (kv.Key == "forward") { forward = f; }
                    else if (kv.Key == "pitch") { pitch = f; }
                    else if (kv.Key == "distance") { distance = f; thirdOnly.Add(kv.Key); }
                    else if (kv.Key == "look_h") { lookH = f; firstOnly.Add(kv.Key); }
                    else if (kv.Key == "look_v") { lookV = f; firstOnly.Add(kv.Key); }
                    else { yaw = f; thirdOnly.Add(kv.Key); }
                    break;
                case "show_unit":
                case "orbit":
                case "mouse_look":
                case "game_keys":
                    if (text != "true" && text != "false") { return (null, $"{kv.Key} must be true or false"); }
                    if (kv.Key == "show_unit") { show = text == "true"; }
                    else if (kv.Key == "orbit") { orbit = text == "true"; thirdOnly.Add(kv.Key); }
                    else if (kv.Key == "game_keys") { gameKeys = text == "true"; thirdOnly.Add(kv.Key); }
                    else { mouseLook = text == "true"; thirdOnly.Add(kv.Key); }
                    break;
                default:
                    return (null, $"unknown view key {kv.Key}");
            }
        }
        if (mode == PovMode.First && thirdOnly.Count > 0) { return (null, $"{thirdOnly[0]} applies to the third person view only"); }
        if (mode == PovMode.Third && firstOnly.Count > 0) { return (null, $"{firstOnly[0]} applies to the first person view only"); }
        return (new PovView(mode, new PovOffset(right, up, forward), pitch, show, distance, yaw, orbit, lookH, lookV, mouseLook, gameKeys), null);
    }
}
