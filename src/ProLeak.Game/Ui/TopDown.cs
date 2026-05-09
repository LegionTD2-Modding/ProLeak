using System.Collections.Generic;
using Assets.Features.Gameplay;
using ProLeak.Core.Ui;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// <c>-orthographic</c>: while a game is watched, every camera that shows the map (the game camera,
/// its split camera, the HUD camera that draws the floating texts, the overview's panes, and their
/// life bar overlays with them) looks from straight above the point it would look at, without
/// perspective (<see cref="TopDownView"/>). Each frame, once the game and ProLeak have placed their
/// cameras, the view is laid over each one, and stays until the next frame: what the game draws, and
/// what the mouse picks and hovers, both go through it. The perspective the camera was given is kept
/// (<see cref="Perspective"/>), so what places cameras goes on from it. <c>-perspective</c> turns it
/// off. Main thread.
/// </summary>
internal static class TopDown
{
    private sealed class Pose
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public bool Orthographic;
        public float Size;
        public Matrix4x4 Projection;
    }

    private const string HudCamera = "HUDCamera";
    private static readonly Dictionary<Camera, Pose> Held = new();
    private static bool _hooked;

    /// <summary>Whether the cameras look straight down.</summary>
    public static bool On { get; private set; }

    public static void Set(bool on)
    {
        On = on;
        if (on && !_hooked)
        {
            _hooked = true;
            Camera.onPreCull += c => { if (On && WatchHud.Watching) { Hold(c); } };
            Camera.onPostRender += Release;
        }
    }

    /// <summary>The camera, if it shows the map, looks straight down until <see cref="Release"/>.</summary>
    public static void Hold(Camera? camera)
    {
        if (camera == null || Held.ContainsKey(camera) || !ShowsMap(camera)) { return; }
        var t = camera.transform;
        var p = t.position;
        var f = t.forward;
        if (TopDownView.From(p.x, p.y, p.z, f.x, f.y, f.z, 0.0, camera.fieldOfView) is not { } view) { return; }
        Held[camera] = new Pose
        {
            Position = p, Rotation = t.rotation, Orthographic = camera.orthographic, Size = camera.orthographicSize, Projection = camera.projectionMatrix,
        };
        t.SetPositionAndRotation(new Vector3(System.Convert.ToSingle(view.X), System.Convert.ToSingle(view.Height), System.Convert.ToSingle(view.Z)), Quaternion.Euler(90f, t.eulerAngles.y, 0f));
        camera.orthographic = true;
        camera.orthographicSize = System.Convert.ToSingle(view.Size);
        camera.ResetProjectionMatrix();
    }

    /// <summary>The camera as it was before <see cref="Hold"/>.</summary>
    public static void Release(Camera? camera)
    {
        if (camera == null || !Held.TryGetValue(camera, out var pose)) { return; }
        Held.Remove(camera);
        camera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
        camera.orthographic = pose.Orthographic;
        camera.orthographicSize = pose.Size;
        camera.projectionMatrix = pose.Projection;
    }

    // A camera that draws the map from the game camera's side, by its name (the minimap's is not
    // one): never one drawing to a texture or a life bar overlay (which follows its camera).
    private static bool ShowsMap(Camera camera)
    {
        if (camera.orthographic || camera.targetTexture != null) { return false; }
        var name = camera.name;
        return camera == GameCamera.DebugMainCameraComponent || name == "SplitCamera" || name == HudCamera
            || name.StartsWith("ProLeakPane", System.StringComparison.Ordinal) || camera.cullingMask == ScreenPanes.LifebarLayer;
    }
}
