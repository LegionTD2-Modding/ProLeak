using System.Collections.Generic;
using System.Linq;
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
        // The camera's place as the game or ProLeak left it, relative to its parent.
        public Vector3 Position;
        public Quaternion Rotation;
        // Where the top-down view put it, relative to its parent: anything else is a new place.
        public Vector3 WrittenPosition;
        public Quaternion WrittenRotation;
        public bool Orthographic;
        public float Size;
        public Matrix4x4 Projection;
    }

    private const string HudCamera = "HUDCamera";
    private static readonly Dictionary<Camera, Pose> Held = new();

    /// <summary>Whether the cameras look straight down.</summary>
    public static bool On { get; private set; }

    public static void Set(bool on)
    {
        On = on;
        if (!on) { ReleaseAll(); }
    }

    /// <summary>After the frame's updates, once every camera is placed: the top-down view over each camera that shows the map.</summary>
    public static void LateTick()
    {
        if (!On || !WatchHud.Watching)
        {
            ReleaseAll();
            return;
        }
        foreach (var gone in Held.Keys.Where(c => c == null || !c.enabled).ToList()) { Release(gone); }
        var cameras = Camera.allCameras;
        foreach (var camera in cameras.Where(ShowsMap)) { Hold(camera); }
        // A life bar overlay draws over its camera: it takes the same view.
        foreach (var overlay in cameras.Where(c => c.cullingMask == ScreenPanes.LifebarLayer))
        {
            if (overlay.transform.parent?.GetComponent<Camera>() is not { } source || !source.orthographic || !Held.ContainsKey(source)) { continue; }
            overlay.orthographic = true;
            overlay.orthographicSize = source.orthographicSize;
            overlay.ResetProjectionMatrix();
        }
    }

    /// <summary>Where a camera stands and looks as it was placed, without the top-down view.</summary>
    public static (Vector3 Position, Quaternion Rotation) Perspective(Camera camera)
    {
        var t = camera.transform;
        if (!Held.TryGetValue(camera, out var pose)) { return (t.position, t.rotation); }
        var parent = t.parent;
        return parent == null ? (pose.Position, pose.Rotation) : (parent.TransformPoint(pose.Position), parent.rotation * pose.Rotation);
    }

    /// <summary>
    /// Places a camera (its position and rotation in the world, either left as they are): while the
    /// top-down view holds it, its perspective moves, and the view follows at the frame's end.
    /// </summary>
    public static void Move(Camera camera, Vector3? position, Quaternion? rotation)
    {
        var t = camera.transform;
        if (!Held.TryGetValue(camera, out var pose))
        {
            if (position is { } p) { t.position = p; }
            if (rotation is { } r) { t.rotation = r; }
            return;
        }
        var parent = t.parent;
        if (position is { } at) { pose.Position = parent == null ? at : parent.InverseTransformPoint(at); }
        if (rotation is { } to) { pose.Rotation = parent == null ? to : Quaternion.Inverse(parent.rotation) * to; }
    }

    private static void Hold(Camera camera)
    {
        var t = camera.transform;
        if (!Held.TryGetValue(camera, out var pose))
        {
            pose = new Pose
            {
                Position = t.localPosition, Rotation = t.localRotation, Orthographic = camera.orthographic, Size = camera.orthographicSize,
                Projection = camera.projectionMatrix,
            };
            Held[camera] = pose;
        }
        else if (t.localPosition != pose.WrittenPosition || t.localRotation != pose.WrittenRotation)
        {
            // Placed anew since (a pane laid out again): that is its perspective now.
            pose.Position = t.localPosition;
            pose.Rotation = t.localRotation;
        }
        var (p, r) = Perspective(camera);
        var f = r * Vector3.forward;
        if (TopDownView.From(p.x, p.y, p.z, f.x, f.y, f.z, 0.0, camera.fieldOfView) is not { } view) { return; }
        t.SetPositionAndRotation(new Vector3(System.Convert.ToSingle(view.X), System.Convert.ToSingle(view.Height), System.Convert.ToSingle(view.Z)),
            Quaternion.Euler(90f, r.eulerAngles.y, 0f));
        pose.WrittenPosition = t.localPosition;
        pose.WrittenRotation = t.localRotation;
        camera.orthographic = true;
        camera.orthographicSize = System.Convert.ToSingle(view.Size);
        camera.ResetProjectionMatrix();
    }

    private static void Release(Camera camera)
    {
        if (!Held.TryGetValue(camera, out var pose)) { return; }
        Held.Remove(camera);
        if (camera == null) { return; }
        camera.transform.localPosition = pose.Position;
        camera.transform.localRotation = pose.Rotation;
        camera.orthographic = pose.Orthographic;
        camera.orthographicSize = pose.Size;
        camera.projectionMatrix = pose.Projection;
        foreach (var overlay in camera.GetComponentsInChildren<Camera>().Where(c => c != camera && c.cullingMask == ScreenPanes.LifebarLayer))
        {
            overlay.orthographic = false;
            overlay.projectionMatrix = pose.Projection;
        }
    }

    private static void ReleaseAll()
    {
        foreach (var camera in Held.Keys.ToList()) { Release(camera); }
    }

    // A camera that draws the map from the game camera's side, by its name (the minimap's is not
    // one): never one drawing to a texture or a life bar overlay (which follows its camera).
    private static bool ShowsMap(Camera camera)
    {
        if (camera.targetTexture != null || camera.cullingMask == ScreenPanes.LifebarLayer) { return false; }
        if (camera.orthographic && !Held.ContainsKey(camera)) { return false; }
        var name = camera.name;
        return camera == GameCamera.DebugMainCameraComponent || name == "SplitCamera" || name == HudCamera
            || name.StartsWith("ProLeakPane", System.StringComparison.Ordinal);
    }
}
