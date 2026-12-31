using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Gameplay;
using ProLeak.Core.Ui;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// The screen split into panes, as the game's stream client splits it: the game camera keeps the
/// first pane, and each other pane is a copy of the game's own split camera (its effects and
/// post-processing included) looking the same way. While split, the cameras draw the units' life
/// bars themselves, each over its own pane, and the game animates units everywhere rather than
/// only around its camera. Main thread.
/// </summary>
internal sealed class ScreenPanes
{
    // The layer the game puts life bars in when its cameras draw them.
    internal const int LifebarLayer = 1 << 24;
    // How far above its camera a life bar overlay draws: above the panes, below everything the game
    // draws over its camera (the HUD, the intro's cards), which the game's stream client hides.
    internal const float OverlayAbove = 0.01f;
    // A pane fitted to a part of the map leaves this much room around it.
    private const float FitMargin = 1.1f;

    private static readonly MethodInfo? Overlay = GameSurface.Method("panes.lifebar-overlay");
    private static readonly FieldInfo? AllUnitsAnimate = GameSurface.Field("panes.aoi-off");
    // The game's keeper of a life bar overlay (its place, and which of two halves shows each emote).
    private static readonly Type? OverlaySync = GameSurface.Type("panes.lifebar-sync");
    // The cameras' motion blur (the game's post-processing volumes and their MotionBlur settings).
    private static readonly Type? BlurVolume = GameSurface.Type("panes.blur-volume");
    private static readonly PropertyInfo? BlurProfile = GameSurface.Property("panes.blur-profile");
    private static readonly FieldInfo? BlurSettings = GameSurface.Field("panes.blur-settings");
    private static readonly FieldInfo? BlurActive = GameSurface.Field("panes.blur-active");
    private static readonly Type? MotionBlur = GameSurface.Type("panes.motion-blur");
    // Frames a swap holds the motion blur off for: its own and the next.
    private const int BlurlessFrames = 2;

    /// <summary>The one split of the screen: a plugin's, or the overview's.</summary>
    public static ScreenPanes Shared { get; } = new();

    private readonly List<(ScreenArea Area, Camera? Camera)> _panes = new();
    // Whether each pane shows its part of one view across the whole screen (Whole).
    private readonly List<bool> _whole = new();
    private readonly List<(Camera Overlay, Camera Source)> _overlays = new();
    // The game's fog of war camera, kept to the game camera's pane, and a copy of it over each
    // other pane: it draws the fog from its own camera's view, never across the whole screen.
    private Camera? _fog;
    private readonly List<(Camera Fog, Camera Source)> _fogs = new();
    private Camera? _mainOverlay;
    private int _savedMask;
    private object? _savedAllAnimate;
    // The game camera moves to whichever pane the mouse is over, so the player's controls move that one.
    private bool _follow;
    // Whether each pane sees the shares of its view the camera tool keeps (NarrowView, PaneTuning),
    // and each camera narrowed with its projection as it was before.
    private bool _narrow;
    private readonly Dictionary<Camera, Matrix4x4> _plain = new();
    // Each camera seen from where the camera tool moves and turns it (its view matrix set).
    private readonly HashSet<Camera> _moved = new();

    public bool Split => _panes.Count > 0;

    /// <summary>Whether <paramref name="camera"/> draws one of the panes (the game camera among them).</summary>
    public bool Draws(Camera camera)
    {
        if (_panes.Count == 0) { return false; }
        foreach (var (_, pane) in _panes)
        {
            if (pane == camera) { return true; }
        }
        return camera == GameCamera.DebugMainCameraComponent;
    }

    public int Count => _panes.Count;

    /// <summary>
    /// Developer mode's trace of a pane swap: for a few frames after one, where the game camera,
    /// its anchor, the anchor's target and the swapped pane's camera stand.
    /// </summary>
    public event Action<string>? Traced;

    // The motion blur settings turned off, and when they stay off (a swap's frames, a paused replay).
    private readonly List<object> _blurOff = new();
    private readonly BlurHold _blur = new();
    // The panes stand either side of the middle, and the camera that draws the divider between them.
    private bool _parted;
    private Camera? _backdrop;
    private bool _blurHeld;

    /// <summary>The game's clock stands (a paused replay): the motion blur stays off meanwhile.</summary>
    public bool Still
    {
        get => _blur.Still;
        set
        {
            _blur.Still = value;
            if (value) { BlurOff(); }
        }
    }

    /// <summary>A replay jump loads: the motion blur stays off meanwhile and a few frames after.</summary>
    public bool Jumping
    {
        get => _blur.Jumping;
        set
        {
            _blur.Jumping = value;
            if (value) { BlurOff(); }
        }
    }

    // Frames of a swap still traced, and the pane camera it moved.
    private int _trace;
    private Camera? _traced;
    private const int TraceFrames = 12;

    /// <summary>Who split the screen: <c>overview</c>, or a plugin.</summary>
    public string? Holder { get; private set; }

    /// <summary>The split ended without its holder asking (the game ended, or the overview took the screen): its holder.</summary>
    public event Action<string>? Gone;

    /// <summary>What of the game this version lacks for splitting the screen, or null.</summary>
    public static string? Missing() => Overlay == null || AllUnitsAnimate == null ? "the stream camera's life bar overlay" : null;

    /// <summary>
    /// Splits the screen into <paramref name="areas"/>, the game camera in the first, or with
    /// <paramref name="followMouse"/> in whichever the mouse is over, each pane seeing, with
    /// <paramref name="narrow"/>, the shares of its view the camera tool keeps (<see cref="Narrow"/>);
    /// false outside a game.
    /// </summary>
    public bool Begin(IReadOnlyList<ScreenArea> areas, string holder, bool followMouse = false, bool narrow = false)
    {
        var main = GameCamera.DebugMainCameraComponent;
        if (main == null || HudApi.CurrentView != "game" || areas.Count == 0) { return false; }
        if (Holder is { } before && before != holder)
        {
            End();
            Gone?.Invoke(before);
        }
        End();
        Holder = holder;
        _follow = followMouse;
        _narrow = narrow;
        // Panes either side of the middle leave the divider between them (PaneGap), filled by a
        // camera under them all.
        _parted = PaneGap.Parted(areas.Select(a => (a.Left, a.Width)));
        if (_parted) { _backdrop = Backdrop(main.depth); }
        _savedMask = main.cullingMask;
        UnitLifebars.SetGameCameraRendering(enabled: true);
        _savedAllAnimate = AllUnitsAnimate?.GetValue(null);
        AllUnitsAnimate?.SetValue(null, true);
        main.cullingMask = _savedMask & ~LifebarLayer;
        _mainOverlay = Lifebars(main, 0);
        if (_mainOverlay != null) { _overlays.Add((_mainOverlay, main)); }
        Show(main, areas[0]);
        _panes.Add((areas[0], null));
        _whole.Add(false);
        var template = GameObject.Find("SplitCamera");
        for (var i = 1; i < areas.Count; i++)
        {
            var copy = template != null ? UnityEngine.Object.Instantiate(template) : new GameObject();
            copy.name = "ProLeakPane" + i.ToString(CultureInfo.InvariantCulture);
            copy.transform.SetParent(null, worldPositionStays: true);
            // The template's own overlays stay with the template.
            foreach (var child in copy.GetComponentsInChildren<Camera>(includeInactive: true).Where(c => c.gameObject != copy)) { UnityEngine.Object.Destroy(child.gameObject); }
            var camera = copy.GetComponent<Camera>() ?? copy.AddComponent<Camera>();
            if (template == null) { camera.CopyFrom(main); }
            // A copy of a camera the top-down view holds comes without perspective: a pane starts with it.
            camera.orthographic = false;
            camera.ResetProjectionMatrix();
            camera.enabled = true;
            // The panes do not overlap: drawn with the game camera, under what the game draws over it.
            camera.depth = main.depth;
            camera.cullingMask = main.cullingMask;
            // The mouse finds units through the pane under it, as through the game camera.
            camera.eventMask = main.eventMask;
            camera.fieldOfView = main.fieldOfView;
            camera.farClipPlane = main.farClipPlane;
            var (from, facing) = TopDown.Perspective(main);
            copy.transform.SetPositionAndRotation(from, facing);
            Show(camera, areas[i]);
            if (Lifebars(camera, i) is { } overlay) { _overlays.Add((overlay, camera)); }
            _panes.Add((areas[i], camera));
            _whole.Add(false);
            if (Fog() is { } fog)
            {
                var own = new GameObject("ProLeakPaneFog" + i.ToString(CultureInfo.InvariantCulture)).AddComponent<Camera>();
                own.CopyFrom(fog);
                own.eventMask = 0;
                _fogs.Add((own, camera));
            }
        }
        return true;
    }

    // The divider's colour over the whole screen, drawn before every camera: the panes cover all of
    // it but the gap between them. It sees nothing.
    private static Camera Backdrop(float under)
    {
        var camera = new GameObject("ProLeakPaneDivider").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(PaneGap.Red, PaneGap.Green, PaneGap.Blue, 1f);
        camera.cullingMask = 0;
        camera.eventMask = 0;
        camera.depth = under - 1f;
        camera.rect = new Rect(0f, 0f, 1f, 1f);
        return camera;
    }

    // The game's fog of war camera (it draws the fog layer to the screen, following the game camera).
    private Camera? Fog()
    {
        if (_fog == null) { _fog = GameObject.Find("FogCamera")?.GetComponent<Camera>(); }
        return _fog != null && _fog.targetTexture == null ? _fog : null;
    }

    // The game's life bar overlay for a camera, drawn right above it. Its keeper goes: it chooses
    // between two halves only, so with more panes it shows each emote in all of them; ProLeak keeps
    // the overlay in place itself (LateTick), and one pane draws each floating thing (GroundView).
    private static Camera? Lifebars(Camera source, int pane)
    {
        if (Overlay?.Invoke(null, new object[] { source, "ProLeakPaneLifebars" + pane.ToString(CultureInfo.InvariantCulture) }) is not Camera overlay) { return null; }
        overlay.depth = source.depth + OverlayAbove;
        // The overlay draws over its pane; the mouse finds nothing through it.
        overlay.eventMask = 0;
        if (OverlaySync != null && overlay.GetComponent(OverlaySync) is { } keeper) { UnityEngine.Object.DestroyImmediate(keeper); }
        return overlay;
    }

    // The game animates, moves and draws effects for its units only around its own camera unless
    // told otherwise, and tells itself otherwise again as the HUD comes on, its options are saved
    // or its split camera turns: while split, every pane's units stay alive, whatever it last said.
    private static void KeepAllAnimating()
    {
        if (AllUnitsAnimate?.GetValue(null) is false) { AllUnitsAnimate.SetValue(null, true); }
    }

    /// <summary>After the frame's updates: each life bar overlay draws over its pane, as the game's keeper kept it.</summary>
    public void LateTick()
    {
        if (_panes.Count > 0 && GameCamera.DebugMainCameraComponent is { } shown && Fog() is { } fog && fog.rect != shown.rect)
        {
            fog.rect = shown.rect;
            fog.ResetProjectionMatrix();
        }
        foreach (var (own, source) in _fogs)
        {
            if (own == null || source == null) { continue; }
            own.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            own.rect = source.rect;
            own.fieldOfView = source.fieldOfView;
            own.projectionMatrix = source.projectionMatrix;
            own.enabled = source.enabled;
        }
        if (_blur.Next()) { BlurOff(); } else if (_blurHeld) { ReleaseBlur(); }
        if (_trace > 0 && GameCamera.DebugMainCameraComponent is { } traced)
        {
            _trace--;
            Trace(traced);
        }
        foreach (var (overlay, source) in _overlays)
        {
            if (overlay == null || source == null) { continue; }
            overlay.rect = source.rect;
            overlay.projectionMatrix = source.projectionMatrix;
            overlay.clearFlags = CameraClearFlags.Depth;
            overlay.cullingMask = LifebarLayer;
            overlay.enabled = source.enabled && source.rect.width >= 0.01f && source.rect.x < 1f;
        }
    }

    /// <summary>
    /// At the frame's very end, once the top-down view is laid: each pane's camera sees its part of
    /// the whole screen's view when it shows one (<see cref="Whole"/>), and in a split narrowed for
    /// the camera tool, the shares of its view the tool keeps, its picture lifted as the tool has it
    /// (<see cref="NarrowView"/>, <see cref="PaneTuning"/>), and seen from where the tool moves and
    /// turns it (its view matrix: the game and ProLeak go on placing the camera itself). Its life
    /// bars and fog see as it does, so what the mouse picks goes through the same view. A camera no
    /// longer cropped, narrowed or moved gets its own projection and view back.
    /// </summary>
    public void Narrow()
    {
        var narrowed = new HashSet<Camera>();
        var posed = new HashSet<Camera>();
        var tool = PaneTuning.Shared.Of(SpectatorOverview.TuningView);
        if (_panes.Count > 0 && (_narrow || _whole.Contains(true)) && GameCamera.DebugMainCameraComponent is { } main)
        {
            void Narrowed(Camera camera, bool whole)
            {
                camera.ResetProjectionMatrix();
                var m = whole ? Cropped(camera) : camera.projectionMatrix;
                _plain[camera] = m;
                if (_narrow)
                {
                    var wide = Convert.ToSingle(NarrowView.Scale(m[0, 0], camera.orthographic, tool.Width));
                    var tall = Convert.ToSingle(NarrowView.Scale(m[1, 1], camera.orthographic, tool.Height));
                    for (var c = 0; c < 4; c++)
                    {
                        m[0, c] *= wide;
                        m[1, c] *= tall;
                    }
                    var (column, add) = NarrowView.Lift(camera.orthographic, tool.Lift);
                    m[1, column] += Convert.ToSingle(add);
                }
                camera.projectionMatrix = m;
                narrowed.Add(camera);
            }
            void Posed(Camera camera, Matrix4x4? view)
            {
                if (view is { } copied) { camera.worldToCameraMatrix = copied; }
                else
                {
                    // Moved along the map's axes, turned about the map's up (yaw) and its own sides (pitch, roll).
                    var t = camera.transform;
                    var at = t.position + new Vector3(Convert.ToSingle(tool.X), Convert.ToSingle(tool.Y), Convert.ToSingle(tool.Z));
                    var turned = Quaternion.AngleAxis(Convert.ToSingle(tool.Yaw), Vector3.up) * t.rotation
                        * Quaternion.Euler(Convert.ToSingle(tool.Pitch), 0f, Convert.ToSingle(tool.Roll));
                    camera.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(at, turned, Vector3.one).inverse;
                }
                posed.Add(camera);
                _moved.Add(camera);
            }
            var mainWhole = false;
            for (var i = 0; i < _panes.Count; i++)
            {
                var pane = _panes[i].Camera;
                if (pane == null) { mainWhole = _whole[i]; }
                if (!_narrow && !_whole[i]) { continue; }
                var camera = pane != null ? pane : main;
                Narrowed(camera, _whole[i]);
                if (_narrow && tool.Posed) { Posed(camera, null); }
            }
            // The game's own fog camera draws over the game camera's pane.
            if (Fog() is { } fog && (_narrow || mainWhole))
            {
                Narrowed(fog, mainWhole);
                if (_narrow && tool.Posed) { Posed(fog, main.worldToCameraMatrix); }
            }
            foreach (var (overlay, source) in _overlays.Concat(_fogs))
            {
                if (overlay == null || source == null) { continue; }
                if (narrowed.Contains(source)) { overlay.projectionMatrix = source.projectionMatrix; }
                if (posed.Contains(source)) { Posed(overlay, source.worldToCameraMatrix); }
            }
        }
        foreach (var camera in _plain.Keys.Where(c => !narrowed.Contains(c)).ToList())
        {
            _plain.Remove(camera);
            if (camera != null) { camera.ResetProjectionMatrix(); }
        }
        foreach (var camera in _moved.Where(c => !posed.Contains(c)).ToList())
        {
            _moved.Remove(camera);
            if (camera != null) { camera.ResetWorldToCameraMatrix(); }
        }
    }

    /// <summary>
    /// Has pane <paramref name="pane"/> show its part of one view across the whole screen, as a camera
    /// filling the screen from where the pane's camera stands would show it there (<see cref="ViewShare"/>),
    /// or (<paramref name="whole"/> false) its own view of the scene, fitted to the pane.
    /// </summary>
    public void Whole(int pane, bool whole)
    {
        if (pane >= 0 && pane < _whole.Count) { _whole[pane] = whole; }
    }

    // The camera's projection for its part of the whole screen's view, its viewport where the pane has it.
    private static Matrix4x4 Cropped(Camera camera)
    {
        var r = camera.rect;
        var e = ViewShare.Projection(camera.orthographic, camera.fieldOfView, camera.orthographicSize, camera.nearClipPlane, camera.farClipPlane,
            Convert.ToDouble(Screen.width) / Math.Max(Screen.height, 1), r.xMin, r.yMin, r.xMax, r.yMax);
        var m = new Matrix4x4();
        for (var i = 0; i < 16; i++) { m[i / 4, i % 4] = Convert.ToSingle(e[i]); }
        return m;
    }

    /// <summary>A narrowed camera's projection as it was before (<see cref="Narrow"/>), or null.</summary>
    public Matrix4x4? Plain(Camera camera) => _plain.TryGetValue(camera, out var m) ? m : null;

    /// <summary>Back to the game camera alone, on the whole screen.</summary>
    public void End()
    {
        if (_panes.Count == 0) { return; }
        Holder = null;
        foreach (var (_, camera) in _panes)
        {
            if (camera != null) { UnityEngine.Object.Destroy(camera.gameObject); }
        }
        _panes.Clear();
        _whole.Clear();
        _overlays.Clear();
        _parted = false;
        if (_backdrop != null) { UnityEngine.Object.Destroy(_backdrop.gameObject); }
        _backdrop = null;
        foreach (var (own, _) in _fogs)
        {
            if (own != null) { UnityEngine.Object.Destroy(own.gameObject); }
        }
        _fogs.Clear();
        if (_fog != null)
        {
            _fog.rect = new Rect(0f, 0f, 1f, 1f);
            _fog.ResetProjectionMatrix();
        }
        if (_mainOverlay != null) { UnityEngine.Object.Destroy(_mainOverlay.gameObject); }
        _mainOverlay = null;
        if (GameCamera.DebugMainCameraComponent is { } main)
        {
            main.cullingMask = _savedMask;
            Show(main, ScreenArea.Full);
        }
        UnitLifebars.SetGameCameraRendering(enabled: false);
        if (_savedAllAnimate != null) { AllUnitsAnimate?.SetValue(null, _savedAllAnimate); }
        ReleaseBlur();
        PaneFloats.Overlays();
    }

    /// <summary>Points pane <paramref name="pane"/> at a map point, from the height given or its own.</summary>
    public void Look(int pane, PaneLook look)
    {
        if (!Pane(pane, out var camera) || GameCamera.DebugMainCameraComponent is not { } main) { return; }
        var zoom = look.Zoom ?? TopDown.Perspective(camera).Position.y - Offset(main).y;
        Place(pane, camera, Placed(main, look.X, look.Z, zoom), main);
    }

    /// <summary>Puts pane <paramref name="pane"/>'s camera where the game camera stands for its anchor at <paramref name="anchor"/>.</summary>
    public void LookFrom(int pane, Vector3 anchor)
    {
        if (!Pane(pane, out var camera) || GameCamera.DebugMainCameraComponent is not { } main) { return; }
        Place(pane, camera, anchor + Offset(main), main);
    }

    /// <summary>Points pane <paramref name="pane"/> so a part of the map fills it, from <paramref name="zoom"/> times as far.</summary>
    public void Fit(int pane, float minX, float minZ, float maxX, float maxZ, float zoom = 1f)
    {
        if (!Pane(pane, out var camera) || GameCamera.DebugMainCameraComponent is not { } main) { return; }
        var forward = TopDown.Perspective(main).Rotation * Vector3.forward;
        var halfV = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        var halfH = Mathf.Atan(Mathf.Tan(halfV) * camera.aspect);
        var down = Mathf.Asin(Mathf.Clamp(-forward.y, 0.05f, 1f));
        var forWidth = (maxX - minX) * 0.5f / Mathf.Tan(halfH);
        var forDepth = (maxZ - minZ) * 0.5f * Mathf.Sin(down) / Mathf.Tan(halfV);
        var distance = Mathf.Max(forWidth, forDepth) * FitMargin * zoom;
        var x = (minX + maxX) * 0.5f;
        var z = (minZ + maxZ) * 0.5f;
        var centre = new Vector3(x, Ground(x, z), z);
        Place(pane, camera, centre - forward * distance, main);
    }

    /// <summary>The camera drawing the pane under a screen point (pixels from the bottom left), or null when the screen is not split.</summary>
    public Camera? CameraAt(Vector3 screen)
    {
        if (_panes.Count == 0 || GameCamera.DebugMainCameraComponent is not { } main) { return null; }
        foreach (var (_, pane) in _panes)
        {
            var camera = pane != null ? pane : main;
            if (camera.enabled && camera.pixelRect.Contains(screen)) { return camera; }
        }
        return null;
    }

    /// <summary>
    /// Where the mouse is, as plugins read it: its place on the screen (fractions from the top
    /// left), the pane under it (null when the screen is not split, or between panes) and the map
    /// point it points at through that pane's camera (null off the map). While a mouse-look view
    /// has the cursor, the mouse is the screen's centre, under the view's crosshair. The unit is the
    /// living one under the cursor, null when there is none or the mouse is over the HUD.
    /// </summary>
    public string MouseJson()
    {
        var main = GameCamera.DebugMainCameraComponent;
        var mouse = PovCamera.Capturing() ? new Vector3(Screen.width / 2f, Screen.height / 2f, 0) : Input.mousePosition;
        int? pane = null;
        var camera = main;
        for (var i = 0; i < _panes.Count; i++)
        {
            var c = _panes[i].Camera ?? main;
            if (c != null && c.enabled && c.pixelRect.Contains(mouse))
            {
                pane = i;
                camera = c;
            }
        }
        if (_panes.Count > 0 && pane == null) { camera = null; }
        object? point = null;
        if (camera != null && HudApi.CurrentView == "game")
        {
            var ray = camera.ScreenPointToRay(mouse);
            // The ground's height where the ray meets it, found again from where it met the last guess.
            var height = 0f;
            for (var i = 0; i < 3 && Mathf.Abs(ray.direction.y) > 1e-4f; i++)
            {
                var at = ray.origin + ray.direction * ((height - ray.origin.y) / ray.direction.y);
                height = Ground(at.x, at.z);
                if (i == 2) { point = new List<object?> { at.x, at.z }; }
            }
        }
        return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["x"] = mouse.x / Mathf.Max(Screen.width, 1), ["y"] = 1f - mouse.y / Mathf.Max(Screen.height, 1), ["pane"] = pane, ["map"] = point,
            ["over_hud"] = MouseAim.OverHud, ["aiming"] = MouseAim.Aiming, ["unit"] = !MouseAim.OverHud && MouseAim.Unit is var unit && unit >= 0 ? unit : null,
        });
    }

    /// <summary>Where pane <paramref name="pane"/> looks, as plugins read it.</summary>
    public string Json(int pane)
    {
        if (!Pane(pane, out var camera) || GameCamera.DebugMainCameraComponent is not { } main) { return "null"; }
        var (x, z) = Centre(camera);
        return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["x"] = x, ["z"] = z, ["zoom"] = TopDown.Perspective(camera).Position.y - Offset(main).y, ["area"] = _panes[pane].Area.ToList(),
        });
    }

    /// <summary>Each frame: the split ends with the game; copies keep the game camera's way of looking.</summary>
    public void Tick()
    {
        if (_panes.Count == 0) { return; }
        if (!PaneOwner.SplitHolds(HudApi.CurrentView) || GameCamera.DebugMainCameraComponent is not { } main)
        {
            var holder = Holder ?? "";
            End();
            Gone?.Invoke(holder);
            return;
        }
        Show(main, _panes[0].Area);
        KeepAllAnimating();
        foreach (var (_, camera) in _panes)
        {
            if (camera == null) { continue; }
            TopDown.Move(camera, null, TopDown.Perspective(main).Rotation);
            camera.fieldOfView = main.fieldOfView;
            camera.farClipPlane = main.farClipPlane;
        }
        // A menu over the game (Escape, the options) keeps the split as it is, the mouse in the menu.
        if (_follow && HudApi.CurrentView == "game") { FollowMouse(main); }
        PaneFloats.Overlays();
    }

    // The mouse went over another pane, no button held: the game camera takes that pane's place
    // and view, and the pane's camera takes the game camera's, so the picture stays and the
    // player's controls move the pane under the mouse. While a button is held, a drag stays with
    // the pane it started in (the game steers its camera from where the drag began).
    private void FollowMouse(Camera main)
    {
        var mouse = Input.mousePosition;
        var under = -1;
        for (var i = 1; i < _panes.Count; i++)
        {
            if (_panes[i].Camera is { } c && c.pixelRect.Contains(mouse)) { under = i; }
        }
        var held = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
        if (!PaneOwner.Follows(under >= 0 && !main.pixelRect.Contains(mouse), held)) { return; }
        var copy = _panes[under].Camera!;
        var (from, _) = TopDown.Perspective(main);
        // The cameras trade places exactly: a centre found on the ground and placed again would
        // move by the ground's slope between the two points at every swap.
        var (to, _) = TopDown.Perspective(copy);
        Place(0, main, to, main);
        // The game eases its camera toward a near position over a few frames (camera smoothing):
        // a swap is a cut, so the anchor goes there at once.
        if (main.transform.parent is { } anchor) { anchor.position = GameCamera.CameraPosition; }
        TopDown.Move(copy, from, null);
        // Both cameras jump: their motion blur would smear the jump over the next frames.
        HoldBlur();
        if (Traced != null)
        {
            _trace = TraceFrames;
            _traced = copy;
            Trace(main);
        }
        (_panes[0], _panes[under]) = ((_panes[under].Area, null), (_panes[0].Area, copy));
        (_whole[0], _whole[under]) = (_whole[under], _whole[0]);
        Show(main, _panes[0].Area);
        Show(copy, _panes[under].Area);
    }

    private bool Pane(int pane, out Camera camera)
    {
        camera = null!;
        if (pane < 0 || pane >= _panes.Count) { return false; }
        camera = _panes[pane].Camera ?? GameCamera.DebugMainCameraComponent;
        return camera != null;
    }

    // The game camera moves by its anchor, within the zoom the player has (or anywhere while the
    // overview holds it); a copy moves itself.
    private static void Place(int pane, Camera camera, Vector3 position, Camera main)
    {
        if (pane != 0)
        {
            TopDown.Move(camera, position, null);
            return;
        }
        var anchor = position - Offset(main);
        if (GameCamera.StreamKeepLocked)
        {
            GameCamera.SetLockedCameraLayout(anchor, splitEnabled: false, anchor, secondaryOnLeft: false, preservePrimaryFullScreen: false, animateTransition: false);
        }
        else { CameraApi.SetCameraPosition(anchor); }
    }

    // Where a camera looking the game camera's way stands to centre (x, z) from a height (the anchor's, as the game's zoom).
    private static Vector3 Placed(Camera main, float x, float z, float zoom)
    {
        var forward = TopDown.Perspective(main).Rotation * Vector3.forward;
        var y = zoom + Offset(main).y;
        var along = (Ground(x, z) - y) / Mathf.Min(forward.y, -0.05f);
        return new Vector3(x - forward.x * along, y, z - forward.z * along);
    }

    /// <summary>The picture jumps (a replay went elsewhere): motion blur stays off for a few frames.</summary>
    public void Cut() => HoldBlur();

    // Every post-processing volume's motion blur off for a few frames; each comes back as it was.
    private void HoldBlur()
    {
        _blur.Hold(BlurlessFrames);
        BlurOff();
    }

    private void BlurOff()
    {
        if (_blurHeld) { return; }
        _blurHeld = true;
        if (BlurVolume == null || BlurProfile == null || BlurSettings == null || BlurActive == null || MotionBlur == null) { return; }
        foreach (var volume in UnityEngine.Object.FindObjectsOfType(BlurVolume))
        {
            if (BlurProfile.GetValue(volume) is not { } profile || BlurSettings.GetValue(profile) is not System.Collections.IEnumerable settings) { continue; }
            foreach (var setting in settings)
            {
                if (setting == null || !MotionBlur.IsInstanceOfType(setting) || BlurActive.GetValue(setting) is not true) { continue; }
                BlurActive.SetValue(setting, false);
                _blurOff.Add(setting);
            }
        }
    }

    private void ReleaseBlur()
    {
        foreach (var setting in _blurOff)
        {
            if (setting is UnityEngine.Object live && live == null) { continue; }
            BlurActive?.SetValue(setting, true);
        }
        _blurOff.Clear();
        _blurHeld = false;
    }

    private void Trace(Camera main)
    {
        static string At(Vector3 v) => v.x.ToString("F2", CultureInfo.InvariantCulture) + "," + v.y.ToString("F2", CultureInfo.InvariantCulture) + ","
            + v.z.ToString("F2", CultureInfo.InvariantCulture);
        var parent = main.transform.parent;
        Traced?.Invoke($"swap frame {TraceFrames - _trace} t {Time.frameCount}: main {At(main.transform.position)} parent {(parent != null ? parent.name + " " + At(parent.position) : "-")}"
            + $" target {At(GameCamera.CameraPosition)} pane {(_traced != null ? At(_traced.transform.position) : "-")}");
    }

    private static (float X, float Z) Centre(Camera camera)
    {
        var (p, facing) = TopDown.Perspective(camera);
        var forward = facing * Vector3.forward;
        var along = (Ground(p.x, p.z) - p.y) / Mathf.Min(forward.y, -0.05f);
        return (p.x + forward.x * along, p.z + forward.z * along);
    }

    // The game camera sits below its anchor, which the game moves.
    private static Vector3 Offset(Camera main) =>
        main.transform.parent != null ? TopDown.Perspective(main).Position - main.transform.parent.position : Vector3.zero;

    private static float Ground(float x, float z) => EnvironmentApi.GetRenderPosition(new Point(x, z)).y;

    private void Show(Camera camera, ScreenArea area)
    {
        var (x, y, w, h) = area.Viewport;
        if (_parted) { (x, w) = PaneGap.Inset(x, w, Screen.width); }
        var rect = new Rect(x, y, w, h);
        if (camera.rect == rect) { return; }
        camera.rect = rect;
        // A copied or split projection keeps the old shape: the camera's own follows its new area.
        camera.ResetProjectionMatrix();
    }
}
