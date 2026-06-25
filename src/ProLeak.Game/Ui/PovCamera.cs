using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Api;
using Assets.Features.Gameplay;
using HarmonyLib;
using ProLeak.Core.World;
using ProLeak.Game.World;
using UnityEngine;

namespace ProLeak.Game.Ui;

/// <summary>
/// A camera riding one unit, from its head (first person) or orbiting it (third person). The pose is
/// applied just before the main camera culls, after the game's own camera update, so the game never
/// fights it. The game moves the camera's parent (its anchor) and never the camera itself, so the
/// camera's local pose is what a view saves and puts back. Main thread.
/// </summary>
internal sealed class PovCamera
{
    // Another camera drawing the same view as the game camera (an overlay for some layers): it
    // takes the view's pose too, or it keeps drawing what it holds from the top-down pose.
    private sealed class Follower
    {
        public Camera Camera = null!;
        public Vector3 SavedPosition;
        public Quaternion SavedRotation;
        public float SavedNear;
    }

    private sealed class Active
    {
        public long Handle;
        public short Unit;
        public PovView View = null!;
        public short Shown = -1;
        public string Anchor = "head";
        public Vector3 SavedPosition;
        public Quaternion SavedRotation;
        public float SavedNear;
        public Vector3 SavedTarget;
        public Vector3 LastPosition;
        public Quaternion LastRotation;
        public bool Placed;
        public float Yaw = float.NaN;
        public float Pitch;
        public float Distance;
        public float LookYaw;
        public float LookPitch;
        public Behaviour? BarHidden;
        public readonly List<Follower> Followers = new();
        public float BillboardsAt = float.NegativeInfinity;
        public BillBoard[] Billboards = Array.Empty<BillBoard>();
        public readonly List<Renderer> Hidden = new();
        public bool CursorTaken;
    }

    // Close enough to sit at a unit's head without cutting into what is in front of it.
    private const float NearClip = 0.05f;

    // Ground markers (selection rings) turn to face the camera every frame; from above that leaves
    // them close to flat, from a unit's head it stands them up. During a view they lie flat.
    private static readonly Quaternion Flat = Quaternion.Euler(90, 0, 0);
    private const float BillboardRefreshSeconds = 1;

    // Degrees the third-person camera turns per unit of mouse movement while the middle button is held.
    private const float OrbitSensitivity = 3;

    private static readonly System.Reflection.PropertyInfo? MenuOpen = GameSurface.Property("pov.menu-open");
    private static readonly System.Reflection.PropertyInfo? ChatOpen = GameSurface.Property("pov.chat-open");
    private static PovCamera? _shared;
    private GameObject? _crosshair;


    private readonly Action<string> _warn;
    private readonly Action<string> _info;
    private Active? _active;
    private long _next;

    public PovCamera(Action<string> warn, Action<string> info)
    {
        _warn = warn;
        _info = info;
        _shared = this;
        Camera.onPreCull += OnPreCull;
    }

    /// <summary>
    /// True while a mouse-look view has the mouse and keys: the game's own hotkeys and clicks on
    /// the world wait, and the mouse points from the screen's centre.
    /// </summary>
    public static bool Capturing()
    {
        if (_shared?._active is not { } a || !a.View.MouseLook) { return false; }
        return PovCapture.Holds(true, MenuOpen?.GetValue(null) is true, ChatOpen?.GetValue(null) is true, HudApi.CurrentPopup);
    }

    /// <summary>True while the view holds the game's own hotkeys: a mouse-look view, or one without the game's keys.</summary>
    public static bool HoldingKeys()
    {
        if (_shared?._active is not { } a) { return false; }
        return PovCapture.HoldsKeys(a.View.MouseLook, a.View.GameKeys, MenuOpen?.GetValue(null) is true, ChatOpen?.GetValue(null) is true, HudApi.CurrentPopup);
    }

    /// <summary>
    /// The game's key and world-click handling for one frame: its keys skipped while the view holds
    /// them, its clicks while a mouse-look view has the controls.
    /// </summary>
    public static void Patch(GameAssets.LatePatches late)
    {
        late.Prefix("pov.game-keys", "camera", typeof(PovCamera), nameof(GameKeysPrefix));
        late.Prefix("pov.game-clicks", "camera", typeof(PovCamera), nameof(GameClicksPrefix));
    }

    [PatchBody]
    private static bool GameKeysPrefix(System.Reflection.MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !HoldingKeys(); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    [PatchBody]
    private static bool GameClicksPrefix(System.Reflection.MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !Capturing(); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    /// <summary>Raised when a view ends by itself (its unit left the game).</summary>
    public event Action<long>? Gone;

    public long Start(short unit, PovView view)
    {
        if (GameWorld.TypeOf(unit).Length == 0) { return 0; }
        if (_active != null) { Restore(); }
        var cam = Camera.main;
        if (cam == null) { return 0; }
        var t = cam.transform;
        _active = new Active
        {
            // A wave copy stands for its placed fighter, which outlives it.
            Handle = ++_next, Unit = GameWorld.TowerOf(unit) >= 0 ? GameWorld.TowerOf(unit) : unit, View = view,
            SavedPosition = t.localPosition, SavedRotation = t.localRotation, SavedNear = cam.nearClipPlane,
            SavedTarget = GameCamera.CameraPosition,
        };
        Seed(_active, view);
        FindFollowers(_active, cam);
        return _active.Handle;
    }

    private void FindFollowers(Active a, Camera main)
    {
        var lines = new List<string>();
        foreach (var c in Camera.allCameras)
        {
            var t = c.transform;
            var same = c != main && (t.position - main.transform.position).sqrMagnitude < 1e-4f &&
                Quaternion.Angle(t.rotation, main.transform.rotation) < 0.01f;
            lines.Add($"{c.name} depth {c.depth} mask 0x{c.cullingMask:x} parent {(t.parent != null ? t.parent.name : "-")}{(c == main ? " (main)" : "")}{(same ? " (follows)" : "")}");
            if (same)
            {
                a.Followers.Add(new Follower { Camera = c, SavedPosition = t.localPosition, SavedRotation = t.localRotation, SavedNear = c.nearClipPlane });
            }
        }
        _info("unit view cameras: " + string.Join("; ", lines));
    }

    public void Set(long handle, PovView view)
    {
        if (_active == null || _active.Handle != handle) { return; }
        _active.View = view;
        Seed(_active, view);
        (_active.LookYaw, _active.LookPitch) = PovLook.Turn(_active.LookYaw, _active.LookPitch, 0, 0, view.LookH, view.LookV);
    }

    private static void Seed(Active a, PovView view)
    {
        a.Yaw = view.Yaw ?? float.NaN;          // NaN: behind the unit, once it is placed
        a.Pitch = view.Pitch;
        a.Distance = view.Distance;
    }

    public void End(long handle)
    {
        if (_active != null && _active.Handle == handle) { Restore(); }
    }

    public string Json(long handle)
    {
        var a = _active;
        if (a == null || a.Handle != handle) { return "null"; }
        var shown = a.Shown >= 0 ? a.Shown : a.Unit;
        return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["unit"] = Convert.ToInt32(shown), ["type"] = GameWorld.TypeOf(a.Unit), ["anchor"] = a.Anchor,
            ["mode"] = a.View.Mode == PovMode.Third ? "third" : "first",
            ["yaw"] = float.IsNaN(a.Yaw) ? null : a.Yaw, ["pitch"] = a.Pitch, ["distance"] = a.Distance,
        });
    }

    private void OnPreCull(Camera cam)
    {
        var a = _active;
        if (a == null || cam != Camera.main) { return; }
        try
        {
            Place(a, cam);
        }
        catch (Exception e)
        {
            _warn("first-person view stopped: " + e.Message);
            var handle = a.Handle;
            Restore();
            Gone?.Invoke(handle);
        }
    }

    private void Place(Active a, Camera cam)
    {
        TakeCursor(a, Capturing());
        // The ridden unit died: the view ends (a wave copy cleared at the end of its wave is not
        // marked dead, and the view follows the placed fighter again).
        if (a.Shown >= 0 && GameWorld.MarkedDead(a.Shown))
        {
            _info($"unit view ended: unit {a.Shown} is dead");
            End(a);
            return;
        }
        var shown = PovTarget.Ride(a.Unit, GameWorld.TowerOf, GameWorld.FighterOf, GameWorld.IsAlive);
        var unit = shown == PovTarget.Hold ? null : GameWorld.UnitObject(shown);
        if (unit == null)
        {
            if (GameWorld.TypeOf(a.Unit).Length == 0)
            {
                var handle = a.Handle;
                Restore();
                Gone?.Invoke(handle);
                return;
            }
            // Dead, or between a wave and the next: stay where the view was. The game moves the
            // camera's parent, so the pose is set again each frame.
            if (a.Placed) { Pose(a, cam, a.LastPosition, a.LastRotation); }
            LayFlat(a);
            return;
        }
        if (shown != a.Shown)
        {
            ShowAgain(a);
            ShowBar(a);
            a.Shown = shown;
        }
        var renderers = Renderers(unit);
        var head = unit.AttachmentPoints?.Head;
        Vector3 anchor;
        if (head != null)
        {
            anchor = head.position;
            a.Anchor = "head";
        }
        else
        {
            anchor = TopCenter(renderers, unit.Container.transform.position);
            a.Anchor = "top";
        }
        var body = unit.Model != null ? unit.Model.transform : unit.Container.transform;
        var facing = body.eulerAngles.y;
        if (a.View.Mode == PovMode.Third)
        {
            if (float.IsNaN(a.Yaw)) { a.Yaw = facing; }
            if (a.View.MouseLook) { Aim(a); }
            else if (a.View.Orbit) { Turn(a); }
            var (ox, oy, oz) = PovPose.Orbit(anchor.x, anchor.y, anchor.z, a.Yaw, a.Pitch, a.Distance);
            cam.transform.SetPositionAndRotation(new Vector3(ox, oy, oz), Quaternion.Euler(a.Pitch, a.Yaw, 0));
        }
        else
        {
            var (x, y, z) = PovPose.Position(anchor.x, anchor.y, anchor.z, facing, a.View.Offset);
            if (a.View.LookH > 0 || a.View.LookV > 0) { Look(a); }
            cam.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(a.View.Pitch + a.LookPitch, facing + a.LookYaw, 0));
            // The unit's own health bar sits at the camera. Its canvas is switched off, which the game
            // never touches (it shows and hides the bar's object instead).
            if (a.BarHidden == null && GameWorld.LifebarOf(shown)?.GetComponent("Canvas") is Behaviour bar && bar.enabled)
            {
                bar.enabled = false;
                a.BarHidden = bar;
            }
        }
        Pose(a, cam, cam.transform.position, cam.transform.rotation);
        a.LastPosition = cam.transform.position;
        a.LastRotation = cam.transform.rotation;
        a.Placed = true;
        LayFlat(a);
        if (a.View.ShowUnit)
        {
            ShowAgain(a);
            return;
        }
        // The game turns renderers back on as it updates a unit, so they are hidden again each frame.
        foreach (var r in renderers.Where(r => r.enabled))
        {
            r.enabled = false;
            a.Hidden.Add(r);
        }
    }

    private static List<Renderer> Renderers(Assets.States.Objects.Unit unit)
    {
        var list = new List<Renderer>();
        if (unit.MeshRenderers != null) { list.AddRange(unit.MeshRenderers.Where(r => r != null)); }
        if (unit.SkinnedMeshRenderers != null) { list.AddRange(unit.SkinnedMeshRenderers.Where(r => r != null)); }
        return list;
    }

    private static Vector3 TopCenter(List<Renderer> renderers, Vector3 fallback)
    {
        if (renderers.Count == 0) { return fallback; }
        var bounds = renderers[0].bounds;
        foreach (var r in renderers.Skip(1)) { bounds.Encapsulate(r.bounds); }
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    // A middle-button drag turns the camera around the unit; the wheel moves it closer or further.
    private static void Turn(Active a)
    {
        var dx = 0f;
        var dy = 0f;
        if (Input.GetMouseButton(2))
        {
            dx = Input.GetAxis("Mouse X") * OrbitSensitivity;
            dy = -Input.GetAxis("Mouse Y") * OrbitSensitivity;
        }
        var wheel = Input.mouseScrollDelta.y;
        if (dx == 0 && dy == 0 && wheel == 0) { return; }
        (a.Yaw, a.Pitch, a.Distance) = PovOrbit.Turn(a.Yaw, a.Pitch, a.Distance, dx, dy, wheel);
    }

    // Mouse look: the mouse turns the camera with no button held, while the view has the cursor.
    private static void Aim(Active a)
    {
        if (!a.CursorTaken) { return; }
        var dx = Input.GetAxis("Mouse X") * OrbitSensitivity;
        var dy = -Input.GetAxis("Mouse Y") * OrbitSensitivity;
        var wheel = Input.mouseScrollDelta.y;
        if (dx == 0 && dy == 0 && wheel == 0) { return; }
        (a.Yaw, a.Pitch, a.Distance) = PovOrbit.Turn(a.Yaw, a.Pitch, a.Distance, dx, dy, wheel);
    }

    // The cursor is locked at the screen's centre under a crosshair while the view has it, and the
    // game's own lock setting is put back once it lets go (a menu, the chat, the view's end).
    private void TakeCursor(Active a, bool take)
    {
        if (take)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            a.CursorTaken = true;
        }
        else if (a.CursorTaken)
        {
            a.CursorTaken = false;
            Cursor.visible = true;
            Assets.Features.Hud.MouseCursor.RefreshCursorLock();
        }
        Crosshair(take);
    }

    private void Crosshair(bool show)
    {
        if (!show)
        {
            if (_crosshair != null) { _crosshair.SetActive(false); }
            return;
        }
        if (_crosshair == null)
        {
            _crosshair = new GameObject("ProLeak crosshair");
            UnityEngine.Object.DontDestroyOnLoad(_crosshair);
            var canvas = _crosshair.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            foreach (var size in new[] { new Vector2(2, 16), new Vector2(16, 2) })
            {
                var bar = new GameObject("bar");
                bar.transform.SetParent(_crosshair.transform, false);
                var image = bar.AddComponent<UnityEngine.UI.Image>();
                image.color = Color.white;
                image.raycastTarget = false;
                bar.AddComponent<UnityEngine.UI.Outline>().effectColor = new Color(0, 0, 0, 0.8f);
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = size;
                rect.anchoredPosition = Vector2.zero;
            }
        }
        _crosshair.SetActive(true);
    }

    private static void Pose(Active a, Camera cam, Vector3 position, Quaternion rotation)
    {
        cam.transform.SetPositionAndRotation(position, rotation);
        cam.nearClipPlane = NearClip;
        foreach (var f in a.Followers)
        {
            if (f.Camera == null) { continue; }
            f.Camera.transform.SetPositionAndRotation(position, rotation);
            f.Camera.nearClipPlane = NearClip;
        }
    }

    /// <summary>
    /// Main thread. A killed unit ends the view riding it, and the camera goes back to the top-down
    /// view; a wave copy cleared at the end of its wave is not killed and the view stays.
    /// </summary>
    public void UnitDied(short unit)
    {
        var a = _active;
        if (a == null || (unit != a.Shown && unit != a.Unit)) { return; }
        _info($"unit view ended: unit {unit} was killed");
        End(a);
    }

    private void End(Active a)
    {
        var handle = a.Handle;
        Restore();
        Gone?.Invoke(handle);
    }

    /// <summary>Main thread. The player moves the camera elsewhere: the view ends, as if left.</summary>
    public void Leave()
    {
        var a = _active;
        if (a == null) { return; }
        _info("unit view ended: the camera jumped");
        End(a);
    }

    /// <summary>True while a unit view holds the camera: the game's own camera moves wait.</summary>
    public bool Holding => _active != null;

    // First person: a middle-button drag looks around, inside the view's cone.
    private static void Look(Active a)
    {
        if (!Input.GetMouseButton(2)) { return; }
        var dx = Input.GetAxis("Mouse X") * OrbitSensitivity;
        var dy = -Input.GetAxis("Mouse Y") * OrbitSensitivity;
        if (dx == 0 && dy == 0) { return; }
        (a.LookYaw, a.LookPitch) = PovLook.Turn(a.LookYaw, a.LookPitch, dx, dy, a.View.LookH, a.View.LookV);
    }

    private static void LayFlat(Active a)
    {
        var now = Time.unscaledTime;
        if (now - a.BillboardsAt >= BillboardRefreshSeconds)
        {
            a.BillboardsAt = now;
            a.Billboards = UnityEngine.Object.FindObjectsOfType<BillBoard>();
        }
        foreach (var b in a.Billboards)
        {
            if (b != null && b.isActiveAndEnabled) { b.transform.rotation = Flat; }
        }
    }

    private static void ShowBar(Active a)
    {
        if (a.BarHidden != null) { a.BarHidden.enabled = true; }
        a.BarHidden = null;
    }

    private static void ShowAgain(Active a)
    {
        foreach (var r in a.Hidden.Where(r => r != null)) { r.enabled = true; }
        a.Hidden.Clear();
    }

    private void Restore()
    {
        var a = _active;
        if (a == null) { return; }
        _active = null;
        TakeCursor(a, false);
        ShowAgain(a);
        ShowBar(a);
        var cam = Camera.main;
        if (cam == null) { return; }
        cam.transform.localPosition = a.SavedPosition;
        cam.transform.localRotation = a.SavedRotation;
        foreach (var f in a.Followers)
        {
            if (f.Camera == null) { continue; }
            f.Camera.transform.localPosition = f.SavedPosition;
            f.Camera.transform.localRotation = f.SavedRotation;
            f.Camera.nearClipPlane = f.SavedNear;
        }
        // The game may have panned or zoomed under the view (the wheel, a middle-button drag): put it back.
        CameraApi.SetCameraPosition(a.SavedTarget);
        cam.nearClipPlane = a.SavedNear;
    }
}
