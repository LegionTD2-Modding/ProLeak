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
    private static Camera? _was;

    public static void Patch(GameAssets.LatePatches late)
    {
        late.Around("panes.pick", "camera", typeof(PanePicking), nameof(Before), nameof(After));
        late.Around("panes.pick-held", "camera", typeof(PanePicking), nameof(Before), nameof(After));
    }

    [PatchBody]
    private static void Before(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (GameCameraOf == null || ScreenPanes.Shared.CameraAt(Input.mousePosition) is not { } under) { return; }
            var current = GameCameraOf.GetValue(null) as Camera;
            if (current == null || under == current) { return; }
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
        if (_was == null && !PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            if (_was == null) { return; }
            var was = _was;
            _was = null;
            GameCameraOf?.SetValue(null, was);
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }
}
