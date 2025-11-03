using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
        public short BarHidden = -1;
        public float BillboardsAt = float.NegativeInfinity;
        public BillBoard[] Billboards = Array.Empty<BillBoard>();
        public readonly List<Renderer> Hidden = new();
    }

    // Close enough to sit at a unit's head without cutting into what is in front of it.
    private const float NearClip = 0.05f;

    // Ground markers (selection rings) turn to face the camera every frame; from above that leaves
    // them close to flat, from a unit's head it stands them up. During a view they lie flat.
    private static readonly Quaternion Flat = Quaternion.Euler(90, 0, 0);
    private const float BillboardRefreshSeconds = 1;

    private static readonly MethodInfo? RefreshLifebars = AccessTools.Method(typeof(UnitLifebars), "RefreshLifebars");

    private readonly Action<string> _warn;
    private Active? _active;
    private long _next;

    public PovCamera(Action<string> warn)
    {
        _warn = warn;
        Camera.onPreCull += OnPreCull;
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
            Handle = ++_next, Unit = unit, View = view,
            SavedPosition = t.localPosition, SavedRotation = t.localRotation, SavedNear = cam.nearClipPlane,
        };
        return _active.Handle;
    }

    public void Set(long handle, PovView view)
    {
        if (_active != null && _active.Handle == handle) { _active.View = view; }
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
        // A placed fighter hides during a wave while another unit fights for it: ride that one.
        var shown = a.Unit;
        var unit = GameWorld.UnitObject(shown);
        if (unit == null)
        {
            shown = GameWorld.FighterOf(a.Unit);
            unit = shown >= 0 ? GameWorld.UnitObject(shown) : null;
        }
        if (unit == null)
        {
            if (GameWorld.TypeOf(a.Unit).Length > 0) { return; }     // still in the game, between models
            var handle = a.Handle;
            Restore();
            Gone?.Invoke(handle);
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
        var yaw = body.eulerAngles.y;
        var (x, y, z) = PovPose.Position(anchor.x, anchor.y, anchor.z, yaw, a.View.Offset);
        cam.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(a.View.Pitch, yaw, 0));
        cam.nearClipPlane = NearClip;
        // The unit's own health bar sits at the camera. Its canvas is switched off, which the game
        // never touches (it shows and hides the bar's object instead).
        UnitLifebars.HideLifebars(shown);
        a.BarHidden = shown;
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
        if (a.BarHidden < 0) { return; }
        RefreshLifebars?.Invoke(null, new object[] { a.BarHidden });
        a.BarHidden = -1;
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
        ShowAgain(a);
        ShowBar(a);
        var cam = Camera.main;
        if (cam == null) { return; }
        cam.transform.localPosition = a.SavedPosition;
        cam.transform.localRotation = a.SavedRotation;
        cam.nearClipPlane = a.SavedNear;
    }
}
