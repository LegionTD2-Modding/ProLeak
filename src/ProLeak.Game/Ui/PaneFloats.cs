using System.Collections.Generic;
using System.Linq;
using Assets;
using Assets.Features.Gameplay;
using Assets.Features.Hud;
using Assets.States.Components;
using Assets.States.Objects;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// What floats over the map in the overview, as the game's stream view floats a spectator's
/// emotes: in the layer the life bars are drawn in over every pane, unlit, so the map's geometry
/// never hides it; and drawn by one pane only, the nearest that sees it (<see cref="PaneOwner"/>).
/// The players' emotes float so, and the sends a lane receives (over its cave). Main thread.
/// </summary>
internal static class PaneFloats
{
    private static readonly System.Reflection.FieldInfo?[] Circles =
    {
        GameSurface.Field("panes.range-circles"), GameSurface.Field("panes.ability-range-circles"), GameSurface.Field("panes.aura-containers"),
    };
    // What Overlays moved to the floating layer, each from the HUD camera's layer.
    private static readonly List<GameObject> Moved = new();

    // A stream spectator's emote floats this high (EmoteIconHandler).
    private const float Floating = 3f;
    private const string Unlit = "Coherent/TransparentUnlit";

    private static bool _hooked;

    /// <summary>Once the game has started: emotes float in the overview, and each pane draws only what it owns.</summary>
    public static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        Camera.onPreCull += BeforeCull;
        HudPlayerStackrank.OnTriggerEmote += (player, _, _, point) => FloatEmote(player, point);
    }

    /// <summary>The floating layer, as a game object's layer.</summary>
    public static int Layer => Helpers.LayerToInt(ClickLayer.Floating);

    /// <summary>The layer the HUD camera draws over the whole screen, as a game object's layer.</summary>
    public static int HudLayer => Hud;

    /// <summary>
    /// Each frame: while the screen is split (the overview, or a plugin's split), what the game
    /// draws over the map through its HUD camera (the floating damage, healing and gold, the range
    /// circles and auras of a selected unit or of a fighter being placed) is drawn in the floating
    /// layer, by every pane over its own part of the screen (<see cref="PaneOwner.FloatsOverPanes"/>).
    /// Once the split ends they go back.
    /// </summary>
    public static void Overlays()
    {
        if (!PaneOwner.FloatsOverPanes(SpectatorOverview.Shown, ScreenPanes.Shared.Count))
        {
            foreach (var o in Moved.Where(o => o != null)) { o.layer = Hud; }
            Moved.Clear();
            return;
        }
        if (SceneManagement.Texts is { } texts)
        {
            foreach (Transform t in texts.transform) { Float(t.gameObject); }
        }
        if (!PaneOwner.CirclesOverPanes(SpectatorOverview.Shown, ScreenPanes.Shared.Count)) { return; }
        // The circles round a fighter being placed or moved, under its preview model.
        foreach (var preview in BuildAimer.previewUnits)
        {
            if (preview?.Container == null) { continue; }
            // CursorExtras itself is a plain holder (the default layer): its circles are what float.
            if (preview.Container.transform.Find(CursorExtras) is { } extras)
            {
                foreach (Transform circle in extras) { Float(circle.gameObject); }
            }
            TracePreview(preview.Container);
        }
        foreach (var field in Circles)
        {
            if (field?.GetValue(null) is not GameObject[] all) { continue; }
            foreach (var o in all)
            {
                if (o != null && o.activeSelf) { Float(o); }
            }
        }
    }

    private static int Hud => Helpers.LayerToInt(ClickLayer.Menu);

    /// <summary>
    /// Developer mode's trace of a build preview in a split: each renderer under it, its layer,
    /// where it stands and whether it draws; once for each preview.
    /// </summary>
    public static event System.Action<string>? Traced;

    private static readonly HashSet<int> TracedPreviews = new();

    private static void TracePreview(GameObject container)
    {
        if (Traced == null || !TracedPreviews.Add(container.GetInstanceID())) { return; }
        static string At(Vector3 v) => v.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ","
            + v.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "," + v.z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        Traced($"preview {container.name} at {At(container.transform.position)}");
        foreach (var r in container.GetComponentsInChildren<Renderer>(includeInactive: true))
        {
            var path = r.transform == container.transform ? "." : r.transform.name;
            for (var t = r.transform.parent; t != null && t != container.transform; t = t.parent) { path = t.name + "/" + path; }
            Traced($"  {path} {r.GetType().Name} layer {r.gameObject.layer} at {At(r.transform.position)} bounds {At(r.bounds.center)}"
                + $" {(r.enabled && r.gameObject.activeInHierarchy ? "drawn" : "off")}");
        }
    }

    /// <summary>What the game hangs under a preview model: its range circles and aura (RangeCircles).</summary>
    public const string CursorExtras = "CursorExtras";

    private static void Float(GameObject root)
    {
        if (root.layer != Hud) { return; }
        var layer = Layer;
        foreach (var t in root.GetComponentsInChildren<Transform>(includeInactive: true))
        {
            if (t.gameObject.layer != Hud) { continue; }
            t.gameObject.layer = layer;
            Moved.Add(t.gameObject);
        }
    }

    /// <summary>Draws a renderer unlit, as floating things are.</summary>
    public static void Unlight(Renderer? renderer)
    {
        if (renderer != null && renderer.material != null && Shader.Find(Unlit) is { } shader) { renderer.material.shader = shader; }
    }

    // In the overview a player's emote floats: its handler has just placed it on the ground.
    private static void FloatEmote(ushort player, Point point)
    {
        if (!SpectatorOverview.Shown || point == Point.Zero) { return; }
        foreach (var emote in EmoteIconHandler.Active.Where(e => e != null && e.player == player))
        {
            emote.transform.position = point + new Vector3(0f, Floating, 0f);
            emote.gameObject.layer = Layer;
            Unlight(emote.Renderer);
        }
    }

    // A pane's life bar camera is about to draw the floating layer: each floating thing shows in it
    // only when it is the pane that owns it.
    private static void BeforeCull(Camera camera)
    {
        if (camera.cullingMask != ScreenPanes.LifebarLayer) { return; }
        var layer = Layer;
        var shown = EmoteIconHandler.Active.Where(e => e != null && e.gameObject.layer == layer).Select(e => e.Renderer)
            .Concat(SendIcons.Floating()).Where(r => r != null).ToList();
        if (shown.Count == 0) { return; }
        var panes = Camera.allCameras.Where(c => c.enabled && c.cullingMask == ScreenPanes.LifebarLayer).ToList();
        foreach (var renderer in shown)
        {
            var at = renderer.transform.position;
            var owner = PaneOwner.Of(panes.Select(c => (InView(c, at), (c.transform.position - at).sqrMagnitude)).ToList());
            renderer.enabled = owner >= 0 && panes[owner] == camera;
        }
    }

    private static bool InView(Camera camera, Vector3 at)
    {
        var p = camera.WorldToViewportPoint(at);
        return p.z > 0f && p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;
    }
}
