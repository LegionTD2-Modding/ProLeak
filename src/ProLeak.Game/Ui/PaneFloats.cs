using System.Collections.Generic;
using System.Linq;
using Assets;
using Assets.Features.Hud;
using Assets.States.Components;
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
            .Concat(SpectatorOverview.FloatingIcons()).Where(r => r != null).ToList();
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
