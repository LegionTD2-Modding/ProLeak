using Assets.Api;
using Assets.Features.Gameplay;
using ProLeak.Core.World;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// What plugins changed of the game camera's way of looking (its turn, the game's inverted
/// camera), undone once the game is left so the next game starts as the game sets it. Main thread.
/// </summary>
internal static class PluginCamera
{
    // The anchor's rotation before a plugin first turned it this game, and whether a plugin
    // inverted the camera.
    private static Quaternion? _before;
    private static bool _inverted;
    // Whether the game has been on screen since a plugin changed the camera.
    private static bool _shown;

    /// <summary>
    /// Turns the game camera to <paramref name="look"/> (its own rotation): the camera hangs under
    /// its anchor with a tilt of its own, so the anchor takes what is left of the turn.
    /// </summary>
    public static void Turn(Camera camera, Quaternion look)
    {
        var anchor = camera.transform.parent;
        if (anchor != null) { _before ??= anchor.rotation; }
        CameraApi.SetCameraRotation(anchor != null ? look * Quaternion.Inverse(camera.transform.localRotation) : look);
    }

    /// <summary>The game's inverted camera (the map seen from the other end, its panning turned with it) on or off.</summary>
    public static void Invert(bool on)
    {
        if (on == GameCamera.IsInverted) { return; }
        if (on)
        {
            CameraApi.InvertCamera();
            _inverted = true;
        }
        else
        {
            CameraApi.InvertCameraOff();
            _inverted = false;
        }
    }

    /// <summary>Each frame once the game has started: leaving the game undoes the plugins' changes.</summary>
    public static void Tick(bool started)
    {
        if (!started || (_before == null && !_inverted)) { return; }
        if (!_shown && HudApi.CurrentView == "game")
        {
            _shown = true;
            // The game sets its camera up as it shows: an inversion asked for while it loaded is made again.
            if (_inverted && !GameCamera.IsInverted) { CameraApi.InvertCamera(); }
        }
        if (!PaneOwner.UndoCamera(_shown, HudApi.CurrentView)) { return; }
        if (_inverted && GameCamera.IsInverted) { CameraApi.InvertCameraOff(); }
        else if (_before is { } before) { CameraApi.SetCameraRotation(before); }
        _inverted = false;
        _before = null;
        _shown = false;
    }
}
