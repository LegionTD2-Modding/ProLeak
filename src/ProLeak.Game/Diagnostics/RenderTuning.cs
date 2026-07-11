using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Diagnostics;
using ProLeak.Game.Ui;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProLeak.Game.Diagnostics;

/// <summary>
/// The rendering changes the performance monitor switches during a game (Ctrl+Alt and a digit, see
/// <see cref="RenderTunes"/>), so one session measures a wave with and without each. A switch lasts
/// for the session; the settings stay as they are. Main thread.
/// </summary>
internal static class RenderTuning
{
    private static readonly Dictionary<Light, LightRenderMode> SavedLights = new();
    private static readonly Dictionary<Camera, bool> SavedMsaa = new();
    private static int _litScene = -1;
    private static Camera? _shadowless;
    private static float _savedDistance;
    private static Action<string>? _log;
    private static int _savedCascades;

    /// <summary>The changes on now.</summary>
    public static RenderTune On { get; private set; }

    public static void Start(Action<string> log)
    {
        _log = log;
        Camera.onPreCull += PaneBegins;
        Camera.onPostRender += PaneEnds;
    }

    public static void Stop()
    {
        foreach (var (tune, _, _) in RenderTunes.All) { Switch(tune, false); }
        Camera.onPreCull -= PaneBegins;
        Camera.onPostRender -= PaneEnds;
    }

    /// <summary>Each frame of a game: the keys that switch a change.</summary>
    public static void Tick()
    {
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
        {
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
            {
                foreach (var (tune, name, digit) in RenderTunes.All)
                {
                    if (!Input.GetKeyDown(KeyCode.Alpha0 + digit)) { continue; }
                    Switch(tune, (On & tune) == 0);
                    var line = name + ((On & tune) != 0 ? " on" : " off") + LightsNote(tune);
                    _log?.Invoke("TUNE " + line);
                    // The player sees the switch take, in the chat (local, never sent).
                    SpectatorChat.Say("perf " + line + " (Ctrl+Alt+" + digit + ")");
                }
            }
        }
        if ((On & RenderTune.Lights) != 0 && SceneManager.GetActiveScene().handle != _litScene) { LightPerVertex(); }
        // The game camera back on the whole screen gets its anti-aliasing back.
        if (SavedMsaa.Count == 0) { return; }
        foreach (var camera in SavedMsaa.Keys.Where(c => c == null || !ScreenPanes.Shared.Draws(c)).ToList())
        {
            if (camera != null) { camera.allowMSAA = SavedMsaa[camera]; }
            // A destroyed camera compares equal to null, yet its key stays in the table.
            SavedMsaa.Remove(camera!);
        }
    }

    private static string LightsNote(RenderTune tune) => tune == RenderTune.Lights && (On & tune) != 0 ? ": " + SavedLights.Count + " lights per vertex" : "";

    private static void Switch(RenderTune tune, bool on)
    {
        if (on == ((On & tune) != 0)) { return; }
        On = on ? On | tune : On & ~tune;
        if (tune == RenderTune.Lights)
        {
            if (on) { LightPerVertex(); }
            else
            {
                foreach (var (light, mode) in SavedLights) { if (light != null) { light.renderMode = mode; } }
                SavedLights.Clear();
                _litScene = -1;
            }
        }
        else if (tune == RenderTune.Shadows)
        {
            if (on) { _savedCascades = QualitySettings.shadowCascades; }
            QualitySettings.shadowCascades = on ? 1 : _savedCascades;
        }
        else if (tune == RenderTune.Panes && !on)
        {
            foreach (var (camera, msaa) in SavedMsaa) { if (camera != null) { camera.allowMSAA = msaa; } }
            SavedMsaa.Clear();
        }
    }

    private static void LightPerVertex()
    {
        _litScene = SceneManager.GetActiveScene().handle;
        var lights = UnityEngine.Object.FindObjectsOfType<Light>().Where(l => l.enabled).ToList();
        var facts = lights.Select(l => (l.type == LightType.Directional, Realtime(l), l.shadows != LightShadows.None, l.intensity)).ToList();
        foreach (var i in RenderTunes.VertexLit(facts))
        {
            if (!SavedLights.ContainsKey(lights[i])) { SavedLights[lights[i]] = lights[i].renderMode; }
            lights[i].renderMode = LightRenderMode.ForceVertex;
        }
    }

    /// <summary>Whether a light lights the scene as it renders (a baked light lives in the lightmaps).</summary>
    public static bool Realtime(Light light)
    {
        var baking = light.bakingOutput;
        return !(baking.isBaked && baking.lightmapBakeType == LightmapBakeType.Baked);
    }

    // An overview pane renders with no shadow distance (so no shadows) and no anti-aliasing.
    private static void PaneBegins(Camera camera)
    {
        if ((On & RenderTune.Panes) == 0 || _shadowless != null || !ScreenPanes.Shared.Draws(camera)) { return; }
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
