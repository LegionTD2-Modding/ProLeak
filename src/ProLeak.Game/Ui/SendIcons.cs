using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.States.Components;
using UnityEngine;
using Assets.Api;
using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// The sends' icons the game shows for each lane stay over its cave while a game is watched, where
/// the game places them outside its stream view (its stream view puts them under the lane), larger
/// than the game's and nearer the lane (the name cards past the lane's top leave the room). In the
/// overview they are larger still, and float (PaneFloats): the cave's geometry never hides them.
/// They are hidden while a plugin hides the lane_mercenaries HUD part, watching or playing. Main
/// thread.
/// </summary>
internal static class SendIcons
{
    // Where and how the game shows them outside its stream view (MercenaryIconHandler), and how
    // much nearer the lane they stand while watching.
    private const float OverCave2v2 = 4f;
    private const float OverCave = 3f;
    private const float InFront = -2.75f;
    private const float NearerLane = -1.25f;
    private const float Tilt = -30f;
    // Their size while watching, and in the overview, to the game's.
    private const float Watching = 1.75f;
    private const float Larger = 2.75f;
    private const float FindSeconds = 1f;

    private static readonly FieldInfo? Owner = GameSurface.Field("watch.merc-icon-player");
    private static readonly Dictionary<MercenaryIconHandler, (Vector3 Scale, float Tilt, int Layer, Shader? Shader)> Known = new();
    private static float _nextFind;
    private static bool _large;
    // The renderers turned off for the plugins, and when the game's icons are looked for again.
    private static readonly HashSet<Renderer> Unseen = new();
    private static float _nextHide;

    /// <summary>The HUD parts the plugins hide, from the messages sent to the game's page.</summary>
    public static readonly ProLeak.Core.Ui.HiddenParts Hidden = new();

    /// <summary>
    /// Each frame: while a plugin hides the lane_mercenaries part, the icons' renderers stay off
    /// (the game makes its icons as the map loads), and are on again once none hides it.
    /// </summary>
    public static void TickHidden()
    {
        if (!Hidden.Hides(ProLeak.Core.Ui.HiddenParts.LaneMercenaries))
        {
            foreach (var renderer in Unseen.Where(r => r != null)) { renderer.enabled = true; }
            Unseen.Clear();
            _nextHide = 0f;
            return;
        }
        if (Time.unscaledTime < _nextHide) { return; }
        _nextHide = Time.unscaledTime + FindSeconds;
        foreach (var icon in Object.FindObjectsOfType<MercenaryIconHandler>())
        {
            foreach (var renderer in icon.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled))
            {
                renderer.enabled = false;
                Unseen.Add(renderer);
            }
        }
    }

    /// <summary>Each frame while watching: every icon over its cave, as large as the view wants.</summary>
    public static void Tick()
    {
        if (Time.unscaledTime >= _nextFind)
        {
            _nextFind = Time.unscaledTime + FindSeconds;
            foreach (var icon in Object.FindObjectsOfType<MercenaryIconHandler>().Where(i => !Known.ContainsKey(i)))
            {
                var renderer = icon.GetComponent<Renderer>();
                Known[icon] = (icon.transform.localScale, icon.degrees, icon.gameObject.layer,
                    renderer != null && renderer.material != null ? renderer.material.shader : null);
                Size(icon, _large);
            }
        }
        var large = SpectatorOverview.Shown;
        foreach (var icon in Known.Keys.Where(i => i != null).ToList())
        {
            if (large != _large) { Size(icon, large); }
            if (Owner?.GetValue(icon) is not ushort player) { continue; }
            var spawn = SquareApi.GetRegion("Spawn" + player).Area;
            if (spawn.Width <= 0f) { continue; }
            var over = new Vector3(spawn.Center.x, ClientApi.Is2v2Map() ? OverCave2v2 : OverCave, spawn.Center.z + InFront + NearerLane);
            icon.degrees = Tilt;
            if (icon.transform.position != over) { icon.transform.position = over; }
        }
        _large = large;
    }

    /// <summary>The game is no longer watched: the icons are the game's again.</summary>
    public static void End()
    {
        foreach (var icon in Known.Keys.Where(i => i != null).ToList())
        {
            var was = Known[icon];
            icon.transform.localScale = was.Scale;
            icon.degrees = was.Tilt;
            icon.gameObject.layer = was.Layer;
            if (was.Shader != null && icon.GetComponent<Renderer>() is { } renderer && renderer.material != null) { renderer.material.shader = was.Shader; }
        }
        Known.Clear();
        _large = false;
        _nextFind = 0f;
    }

    /// <summary>The icons floating in the overview.</summary>
    public static IEnumerable<Renderer> Floating() =>
        _large ? Known.Keys.Where(i => i != null).Select(i => i.GetComponent<Renderer>()).Where(r => r != null) : Enumerable.Empty<Renderer>();

    private static void Size(MercenaryIconHandler icon, bool large)
    {
        var was = Known[icon];
        icon.transform.localScale = was.Scale * (large ? Larger : Watching);
        icon.gameObject.layer = large ? PaneFloats.Layer : was.Layer;
        var renderer = icon.GetComponent<Renderer>();
        if (large) { PaneFloats.Unlight(renderer); }
        else if (was.Shader != null && renderer != null && renderer.material != null) { renderer.material.shader = was.Shader; }
    }
}
