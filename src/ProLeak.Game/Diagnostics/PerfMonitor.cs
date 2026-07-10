using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Assets.Api;
using ProLeak.Core.Diagnostics;
using ProLeak.Game.GameAssets;
using Unity.Profiling;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;

namespace ProLeak.Game.Diagnostics;

/// <summary>
/// The performance monitor (perf: in dev mode): every frame of a game, its time and Unity's render
/// counters, the time the game spends in its main parts (its update, the snapshot, the logic, the
/// network, the HUD's views, the health bars and their canvases), each camera's render and
/// ProLeak's own time, each step of Unity's player loop (<see cref="LoopClock"/>); once a second,
/// how many units, health bars, canvases and lights there are. Frames group by wave, build or
/// fight, view and the rendering changes on (<see cref="RenderTuning"/>): each group ends with
/// summary lines in the log (its figures, its cameras, its slowest loop steps, the quality
/// settings), and every frame goes to ProLeak/logs/perf-&lt;time&gt;.csv.
/// </summary>
internal static class PerfMonitor
{
    private static readonly string[] Sections = { "perf.main", "perf.snapshot-refresh", "perf.game-logic", "perf.network", "perf.hud-system", "perf.hud-view", "perf.health-bars", "perf.bar-canvases" };
    private static readonly string[] SectionMetrics = { "game_main_ms", "snapshot_refresh_ms", "game_logic_ms", "network_ms", "hud_system_ms", "hud_view_ms", "health_bars_ms", "bar_canvases_ms" };
    private static readonly Dictionary<MethodBase, int> SectionOf = new();
    private static readonly long[] Ticks = new long[Sections.Length];
    private static readonly int[] Calls = new int[Sections.Length];
    private static readonly double TickMs = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    // Counting the scene costs a little: once a second, on a frame left out of the times.
    private const float SampleEvery = 1f;

    private static bool _on;
    private static PerfLedger? _ledger;
    private static string? _csv;
    private static string _group = "";
    private static Action<string>? _log;
    private static Func<string>? _view;
    private static readonly List<ProfilerRecorder> Recorders = new();
    private static ProfilerRecorder _mainThread, _renderThread, _batches, _setPass, _drawCalls, _triangles, _shadowCasters, _gcAlloc;
    private static readonly FrameTiming[] Timing = new FrameTiming[1];
    private static readonly Dictionary<int, long> CameraStart = new();
    // Each camera's name and render time: in the frame now, and summed over the group.
    private static readonly Dictionary<int, string> CameraNames = new();
    private static readonly Dictionary<int, long> FrameCameras = new();
    private static readonly Dictionary<int, long> GroupCameras = new();
    private static double[] _groupSteps = Array.Empty<double>();
    private static int _groupFrames;
    private static long _cameraTicks;
    private static int _cameras;
    private static long _proleakTicks;
    private static float _nextSample;
    private static bool _sampling;
    private static readonly Dictionary<string, double> Scene = new(StringComparer.Ordinal);

    /// <summary>Turns the monitor on: its patches wait for the game, its figures for a game.</summary>
    /// <param name="logs">The folder the CSV goes to.</param>
    /// <param name="view">The view now: standard, or the overview with its panes.</param>
    public static void Start(LatePatches late, string logs, Action<string> log, Func<string> view)
    {
        if (_on) { return; }
        _on = true;
        _log = log;
        _view = view;
        _ledger = new PerfLedger();
        Directory.CreateDirectory(logs);
        _csv = Path.Combine(logs, "perf-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".csv");
        File.WriteAllText(_csv, PerfLedger.Header + "\n");
        foreach (var id in Sections) { late.Around(id, "perf", typeof(PerfMonitor), nameof(Before), nameof(After)); }
        _mainThread = Record(ProfilerCategory.Internal, "Main Thread");
        _renderThread = Record(ProfilerCategory.Internal, "Render Thread");
        _batches = Record(ProfilerCategory.Render, "Batches Count");
        _setPass = Record(ProfilerCategory.Render, "SetPass Calls Count");
        _drawCalls = Record(ProfilerCategory.Render, "Draw Calls Count");
        _triangles = Record(ProfilerCategory.Render, "Triangles Count");
        _shadowCasters = Record(ProfilerCategory.Render, "Shadow Casters Count");
        _gcAlloc = Record(ProfilerCategory.Memory, "GC Allocated In Frame");
        Camera.onPreCull += CameraBegins;
        Camera.onPostRender += CameraEnds;
        var loop = LoopClock.Install() ? "player loop timed" : "player loop not timed";
        RenderTuning.Start(log);
        var keys = string.Join(", ", RenderTunes.All.Select(t => "Ctrl+Alt+" + t.Digit + " " + t.Name));
        log("PERF on: figures to " + _csv + "; Unity counters " + string.Join(", ", Available()) + "; " + loop + "; rendering changes: " + keys);
    }

    private static string Ms(double ms) => ms.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    private static ProfilerRecorder Record(ProfilerCategory category, string name)
    {
        var r = ProfilerRecorder.StartNew(category, name);
        Recorders.Add(r);
        return r;
    }

    private static IEnumerable<string> Available()
    {
        var names = new[] { "main thread", "render thread", "batches", "setpass", "draw calls", "triangles", "shadow casters", "gc alloc" };
        var all = new[] { _mainThread, _renderThread, _batches, _setPass, _drawCalls, _triangles, _shadowCasters, _gcAlloc };
        for (var i = 0; i < all.Length; i++) { yield return names[i] + (all[i].Valid ? "" : " (unavailable)"); }
    }

    [PatchBody]
    private static void Before(MethodBase __originalMethod, out long __state)
    {
        __state = 0;
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try { __state = System.Diagnostics.Stopwatch.GetTimestamp(); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // After the timed method, even when it threw: its time goes to its part of the frame.
    [PatchBody]
    private static void After(MethodBase __originalMethod, long __state)
    {
        if (__state == 0 || !PatchGuard.Active(__originalMethod)) { return; }
        try
        {
            var elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - __state;
            if (!SectionOf.TryGetValue(__originalMethod, out var i))
            {
                i = Array.IndexOf(Sections, Section(__originalMethod));
                SectionOf[__originalMethod] = i;
            }
            if (i < 0) { return; }
            Ticks[i] += elapsed;
            Calls[i]++;
        }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    // The surface entry of a timed method, by its type and name.
    private static string Section(MethodBase m) => (m.DeclaringType?.Name, m.Name) switch
    {
        ("Main", _) => "perf.main",
        ("Snapshot", _) => "perf.snapshot-refresh",
        ("Game", _) => "perf.game-logic",
        ("Multiplayer", _) => "perf.network",
        ("CoherentUIGTSystem", _) => "perf.hud-system",
        ("CoherentUIGTView", _) => "perf.hud-view",
        ("MOBAEnergyBar", _) => "perf.health-bars",
        ("WorldCanvas", _) => "perf.bar-canvases",
        _ => "",
    };

    private static void CameraBegins(Camera camera) => CameraStart[camera.GetInstanceID()] = System.Diagnostics.Stopwatch.GetTimestamp();

    private static void CameraEnds(Camera camera)
    {
        var id = camera.GetInstanceID();
        if (!CameraStart.TryGetValue(id, out var start)) { return; }
        var took = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        _cameraTicks += took;
        _cameras++;
        if (!CameraNames.ContainsKey(id)) { CameraNames[id] = camera.name; }
        FrameCameras[id] = (FrameCameras.TryGetValue(id, out var sum) ? sum : 0) + took;
    }

    /// <summary>ProLeak's own work in a frame, measured by its caller.</summary>
    public static void ProLeakTook(long ticks) => _proleakTicks += ticks;

    /// <summary>The parts of ProLeak's frame work, in <see cref="Lap"/>'s order.</summary>
    public enum Part { Plugins, Ui, World, Assets, Panes, Other, Late }

    private static readonly string[] PartMetrics = { "proleak_plugins_ms", "proleak_ui_ms", "proleak_world_ms", "proleak_assets_ms", "proleak_panes_ms", "proleak_other_ms", "proleak_late_ms" };
    private static readonly long[] PartTicks = new long[PartMetrics.Length];
    private static long _lap;

    /// <summary>A part of ProLeak's frame work starts.</summary>
    public static void LapStart()
    {
        if (_on) { _lap = System.Diagnostics.Stopwatch.GetTimestamp(); }
    }

    /// <summary>Part <paramref name="part"/> of ProLeak's frame work ended; the next starts.</summary>
    public static void Lap(Part part)
    {
        if (!_on) { return; }
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        PartTicks[Convert.ToInt32(part)] += now - _lap;
        _lap = now;
    }

    /// <summary>Whether a game shows, past its first wave's start. Before the game's UI is bound (<paramref name="started"/> false) it reads nothing of the game.</summary>
    public static bool InGame(bool started) => started && HudApi.CurrentView == "game" && HudApi.GetWaveNumber() >= 1;

    /// <summary>Each frame, first thing: the frame before goes to its group, and a new one starts.</summary>
    public static void Frame(bool started)
    {
        if (!_on || _ledger == null) { return; }
        try
        {
            var inGame = InGame(started);
            if (inGame) { RenderTuning.Tick(); }
            if (inGame && !_sampling) { Record(); }
            else if (!inGame && _group.Length > 0) { EndGroup(); }
            _sampling = false;
            if (inGame && Time.unscaledTime >= _nextSample)
            {
                _nextSample = Time.unscaledTime + SampleEvery;
                CountScene();
                _sampling = true;
            }
        }
        catch (Exception e)
        {
            _log?.Invoke("PERF stopped: " + e.Message);
            _on = false;
        }
        finally
        {
            Array.Clear(Ticks, 0, Ticks.Length);
            Array.Clear(Calls, 0, Calls.Length);
            _cameraTicks = 0;
            _cameras = 0;
            _proleakTicks = 0;
            FrameCameras.Clear();
            Array.Clear(PartTicks, 0, PartTicks.Length);
        }
    }

    private static void Record()
    {
        var group = $"wave {HudApi.GetWaveNumber()} {(VisibilityApi.CachedIsBattlePhase ? "fight" : "build")} {_view?.Invoke() ?? ""} {RenderTunes.Tag(RenderTuning.On)}".TrimEnd();
        if (group != _group)
        {
            if (_group.Length > 0) { EndGroup(); }
            _group = group;
        }
        var v = new Dictionary<string, double>(Scene, StringComparer.Ordinal)
        {
            ["frame_ms"] = Time.unscaledDeltaTime * 1000.0,
            ["cameras_ms"] = _cameraTicks * TickMs, ["cameras"] = _cameras, ["proleak_ms"] = _proleakTicks * TickMs,
            ["health_bar_updates"] = Calls[6], ["bar_canvas_updates"] = Calls[7],
        };
        for (var i = 0; i < Sections.Length; i++) { v[SectionMetrics[i]] = Ticks[i] * TickMs; }
        if (_mainThread.Valid) { v["main_thread_ms"] = _mainThread.LastValue / 1e6; }
        if (_renderThread.Valid) { v["render_thread_ms"] = _renderThread.LastValue / 1e6; }
        if (_batches.Valid) { v["batches"] = _batches.LastValue; }
        if (_setPass.Valid) { v["setpass"] = _setPass.LastValue; }
        if (_drawCalls.Valid) { v["draw_calls"] = _drawCalls.LastValue; }
        if (_triangles.Valid) { v["triangles"] = _triangles.LastValue; }
        if (_shadowCasters.Valid) { v["shadow_casters"] = _shadowCasters.LastValue; }
        if (_gcAlloc.Valid) { v["gc_alloc_kb"] = _gcAlloc.LastValue / 1024.0; }
        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, Timing) == 1 && Timing[0].gpuFrameTime > 0) { v["gpu_ms"] = Timing[0].gpuFrameTime; }
        for (var i = 0; i < PartMetrics.Length; i++) { v[PartMetrics[i]] = PartTicks[i] * TickMs; }
        LoopClock.Fill(v);
        _ledger!.Frame(_group, v);
        _groupFrames++;
        if (_groupSteps.Length != LoopClock.Steps.Count) { _groupSteps = new double[LoopClock.Steps.Count]; }
        for (var i = 0; i < _groupSteps.Length; i++) { _groupSteps[i] += LoopClock.LastFrame(i); }
        foreach (var (id, ticks) in FrameCameras) { GroupCameras[id] = (GroupCameras.TryGetValue(id, out var sum) ? sum : 0) + ticks; }
    }

    // How many units, health bars, bar canvases and lights the scene holds now.
    private static void CountScene()
    {
        var units = 0;
        for (var id = 0; id < Snapshot.UnitProperties.Length; id++) { if (Snapshot.CachedActive[id]) { units++; } }
        Scene["units"] = units;
        Scene["active_bar_canvases"] = UnityEngine.Object.FindObjectsOfType<Assets.States.Components.WorldCanvas>().Length;
        Scene["active_health_bars"] = UnityEngine.Object.FindObjectsOfType<MOBAEnergyBar>().Length;
        int realtime = 0, pixel = 0, directional = 0, shadows = 0;
        foreach (var light in UnityEngine.Object.FindObjectsOfType<Light>())
        {
            // A baked light lives in the lightmaps and costs nothing as the frame renders.
            if (!light.enabled || !RenderTuning.Realtime(light)) { continue; }
            realtime++;
            if (light.renderMode != LightRenderMode.ForceVertex) { pixel++; }
            if (light.type == LightType.Directional) { directional++; }
            if (light.shadows != LightShadows.None) { shadows++; }
        }
        Scene["realtime_lights"] = realtime;
        Scene["pixel_lights"] = pixel;
        Scene["directional_lights"] = directional;
        Scene["shadow_lights"] = shadows;
    }

    // A group ends (the wave, the phase or the view changed, or the game was left): its summary in
    // the log, its frames in the CSV.
    private static void EndGroup()
    {
        if (_ledger == null || _group.Length == 0) { return; }
        _log?.Invoke("PERF " + _ledger.Summary(_group));
        if (_groupFrames > 0)
        {
            var frames = Convert.ToDouble(_groupFrames);
            var cameras = GroupCameras.OrderByDescending(c => c.Value)
                .Select(c => (CameraNames.TryGetValue(c.Key, out var name) ? name : "camera") + " " + Ms(c.Value * TickMs / frames));
            _log?.Invoke("PERF cameras " + _group + ": " + string.Join(", ", cameras));
            var steps = Enumerable.Range(0, _groupSteps.Length).OrderByDescending(i => _groupSteps[i]).Take(15)
                .Select(i => LoopClock.Steps[i] + " " + Ms(_groupSteps[i] / frames));
            _log?.Invoke("PERF steps " + _group + ": " + string.Join(", ", steps));
        }
        _log?.Invoke("PERF setup: quality " + QualitySettings.names[QualitySettings.GetQualityLevel()] + ", pixel lights " + QualitySettings.pixelLightCount
            + ", shadows " + QualitySettings.shadows + " " + QualitySettings.shadowResolution + " " + Ms(QualitySettings.shadowDistance) + " m " + QualitySettings.shadowCascades + " cascades"
            + ", msaa " + QualitySettings.antiAliasing + ", vsync " + QualitySettings.vSyncCount + ", target fps " + Application.targetFrameRate
            + ", screen " + Screen.width + "x" + Screen.height);
        if (_csv != null) { File.AppendAllText(_csv, _ledger.TakeRows()); }
        _group = "";
        _groupFrames = 0;
        Array.Clear(_groupSteps, 0, _groupSteps.Length);
        GroupCameras.Clear();
    }

    /// <summary>The game is closing: the last group goes out.</summary>
    public static void Stop()
    {
        if (!_on) { return; }
        EndGroup();
        Camera.onPreCull -= CameraBegins;
        Camera.onPostRender -= CameraEnds;
        RenderTuning.Stop();
        LoopClock.Uninstall();
        foreach (var r in Recorders) { r.Dispose(); }
        Recorders.Clear();
        _on = false;
    }
}
