using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using ProLeak.Core.World;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// Cameras plugins add to the screen, each on its own part of it, and the part the game camera
/// keeps. An added camera is a copy of the game camera (what it draws, how far it sees) placed
/// where the plugin says and drawn over the game camera. Views end when the game does. Main thread.
/// </summary>
internal sealed class ScreenViews
{
    private sealed class Placed
    {
        public Camera Camera = null!;
        public ScreenView View = null!;
    }

    private readonly Dictionary<long, Placed> _views = new();
    private long _next;
    private ScreenArea? _mainArea;

    /// <summary>A view ended on its own (the game ended): its handle.</summary>
    public event Action<long>? Gone;

    public int Count => _views.Count;

    /// <summary>A new camera showing <paramref name="view"/>; 0 outside a game.</summary>
    public long Add(ScreenView view)
    {
        var main = GameCamera.DebugMainCameraComponent;
        if (main == null || HudApi.CurrentView != "game") { return 0; }
        var holder = new GameObject("ProLeak screen view");
        var camera = holder.AddComponent<Camera>();
        camera.CopyFrom(main);
        // Over the game camera, the latest on top.
        camera.depth = main.depth + 1 + _views.Count;
        var handle = ++_next;
        _views[handle] = new Placed { Camera = camera, View = view };
        Apply(camera, view, main);
        return handle;
    }

    public void Set(long handle, ScreenView view)
    {
        if (!_views.TryGetValue(handle, out var placed) || GameCamera.DebugMainCameraComponent is not { } main) { return; }
        placed.View = view;
        Apply(placed.Camera, view, main);
    }

    public void Remove(long handle)
    {
        if (!_views.TryGetValue(handle, out var placed)) { return; }
        _views.Remove(handle);
        if (placed.Camera != null) { UnityEngine.Object.Destroy(placed.Camera.gameObject); }
    }

    public ScreenView? View(long handle) => _views.TryGetValue(handle, out var placed) ? placed.View : null;

    public string Json(long handle)
    {
        if (!_views.TryGetValue(handle, out var placed)) { return "null"; }
        var main = GameCamera.DebugMainCameraComponent;
        return placed.View.Json(main != null ? main.fieldOfView : 60f);
    }

    /// <summary>The part of the screen the game camera shows on; null for all of it.</summary>
    public void MainArea(ScreenArea? area)
    {
        _mainArea = area;
        if (GameCamera.DebugMainCameraComponent is { } main) { Show(main, area ?? ScreenArea.Full); }
    }

    /// <summary>Each frame: views end with the game; the game camera keeps the part it was given.</summary>
    public void Tick()
    {
        if (_views.Count == 0 && _mainArea == null) { return; }
        if (HudApi.CurrentView != "game")
        {
            foreach (var handle in _views.Keys.ToList())
            {
                Remove(handle);
                Gone?.Invoke(handle);
            }
            return;
        }
        // The overview lays the game camera out itself.
        if (_mainArea is { } area && !SpectatorOverview.Shown && GameCamera.DebugMainCameraComponent is { } main) { Show(main, area); }
    }

    private static void Apply(Camera camera, ScreenView view, Camera main)
    {
        camera.transform.position = new Vector3(view.X, view.Y, view.Z);
        camera.transform.rotation = Quaternion.Euler(view.Pitch, view.Yaw, 0f);
        camera.fieldOfView = view.Fov ?? main.fieldOfView;
        camera.farClipPlane = main.farClipPlane;
        Show(camera, view.Area);
    }

    private static void Show(Camera camera, ScreenArea area)
    {
        var (x, y, w, h) = area.Viewport;
        var rect = new Rect(x, y, w, h);
        if (camera.rect == rect) { return; }
        camera.rect = rect;
        // A copied or split projection keeps the old shape: the camera's own follows its new area.
        camera.ResetProjectionMatrix();
    }
}
