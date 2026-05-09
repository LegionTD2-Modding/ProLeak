using System;
using System.Reflection;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// While the screen is split, the mouse finds what it points at through the pane under it: the
/// game looks through its game camera, which draws the first pane only. For the length of the
/// game's handling of a key, a click or a box selection, the game camera it looks through is that
/// pane's; a box selection keeps the pane it started in until it ends. Main thread.
/// </summary>
internal static class PanePicking
{
    private static readonly PropertyInfo? GameCameraOf = GameSurface.Property("panes.game-camera");
    private const string BoxStart = "StartBoxSelection";
    private const string BoxEnd = "EndBoxSelection";
    private static Camera? _was;
    // The camera turned top-down for the length of a handling.
    private static Camera? _topDown;
    private static Camera? _box;
    // Handlings under way (a click's may run a key's): the camera is the game's again once all end.
    private static int _depth;

    public static void Patch(GameAssets.LatePatches late)
    {
        foreach (var id in new[] { "panes.pick", "panes.pick-held", "panes.click", "panes.box-start", "panes.box-begin", "panes.box-drag", "panes.box-end" })
        {
            late.Around(id, "camera", typeof(PanePicking), nameof(Before), nameof(After));
        }
    }

    [PatchBody]
    private static void Before(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_depth++ > 0 || GameCameraOf == null) { return; }
            var under = ScreenPanes.Shared.CameraAt(Input.mousePosition);
            if (__originalMethod.Name == BoxStart) { _box = under; }
            else if (_box != null && __originalMethod.DeclaringType?.Name == "SelectionApi") { under = _box; }
            var current = GameCameraOf.GetValue(null) as Camera;
            var looking = under ?? current;
            if (TopDown.On && WatchHud.Watching && looking != null)
            {
                TopDown.Hold(looking);
                _topDown = looking;
            }
            if (under == null || current == null || under == current) { return; }
            _was = current;
            GameCameraOf.SetValue(null, under);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // After the game's handling, even when it threw: the game camera is the game's again, also when
    // the feature went off in between.
    [PatchBody]
    private static void After(MethodBase __originalMethod)
    {
        if (_depth == 0 && !PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_depth > 0 && --_depth > 0) { return; }
            if (__originalMethod.Name == BoxEnd) { _box = null; }
            if (_topDown != null)
            {
                TopDown.Release(_topDown);
                _topDown = null;
            }
            if (_was == null) { return; }
            var was = _was;
            _was = null;
            GameCameraOf?.SetValue(null, was);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
