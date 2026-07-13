using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// A split screen's panes render without shadows or anti-aliasing (<c>render_savings:</c>, on by
/// default): about nine shadow casters in ten fewer while the overview shows. A pane's camera
/// renders with no shadow distance, which is put back once it has rendered; a camera's
/// anti-aliasing comes back once it no longer draws a pane. Main thread.
/// </summary>
internal static class PaneSavings
{
    private static readonly Dictionary<Camera, bool> SavedMsaa = new();
    private static Func<bool> _wanted = () => false;
    private static bool? _forced;
    private static Camera? _shadowless;
    private static float _savedDistance;

    /// <summary>Whether the panes render without shadows and anti-aliasing now.</summary>
    public static bool On => _forced ?? _wanted();

    /// <summary>Starts with <paramref name="wanted"/> (the setting, read each frame).</summary>
    public static void Start(Func<bool> wanted)
    {
        _wanted = wanted;
        Camera.onPreCull += PaneBegins;
        Camera.onPostRender += PaneEnds;
    }

    public static void Stop()
    {
        Camera.onPreCull -= PaneBegins;
        Camera.onPostRender -= PaneEnds;
        GiveBack(_ => true);
    }

    /// <summary>The performance monitor's switch: the other way from now, for this session only.</summary>
    public static void Flip() => _forced = !On;

    /// <summary>Each frame: anti-aliasing back for every camera that no longer draws a pane, or for all with the savings off.</summary>
    public static void Tick()
    {
        if (SavedMsaa.Count == 0) { return; }
        var on = On;
        GiveBack(c => !on || !ScreenPanes.Shared.Draws(c));
    }

    private static void GiveBack(Func<Camera, bool> which)
    {
        foreach (var camera in SavedMsaa.Keys.Where(c => c == null || which(c)).ToList())
        {
            if (camera != null) { camera.allowMSAA = SavedMsaa[camera]; }
            // A destroyed camera compares equal to null, yet its key stays in the table.
            SavedMsaa.Remove(camera!);
        }
    }

    private static void PaneBegins(Camera camera)
    {
        if (_shadowless != null || !ScreenPanes.Shared.Split || !On || !ScreenPanes.Shared.Draws(camera)) { return; }
        if (!SavedMsaa.ContainsKey(camera)) { SavedMsaa[camera] = camera.allowMSAA; }
        camera.allowMSAA = false;
        _savedDistance = QualitySettings.shadowDistance;
        QualitySettings.shadowDistance = 0;
        _shadowless = camera;
    }

    private static void PaneEnds(Camera camera)
    {
        if (camera != _shadowless) { return; }
        QualitySettings.shadowDistance = _savedDistance;
        _shadowless = null;
    }
}
