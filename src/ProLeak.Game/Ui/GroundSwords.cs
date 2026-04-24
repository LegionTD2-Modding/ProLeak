using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets;
using Assets.Api;
using PopcornFX;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// The marks of who sends where. In the overview, while the mouse rests on one player's name
/// (HoverLanes): the lane the player sends to as the game shows its own player the lane they send
/// to, with the enemy lane glow along its walls (GridOverlay) and the crossed swords over the two
/// flags at its cave (the cave arrow effect the server attaches to them, in the attacker's colour),
/// and the game's crossed swords in white either side of that lane's name card; white chevrons
/// either side of the name card of each player sending to the player (at their cave while no card
/// lies there). The marks show whole, whatever their cards' look, drawn over the night. The
/// recorded player's own glow and swords never show in the overview. The standard view shows
/// those as the game does, and no hovered player's marks. Main thread.
/// </summary>
internal static class GroundSwords
{
    private const string Effect = "Particles/VFX/Environment/EnemyLaneGlow.pkfx";
    private const string Fight = "day";

    private static readonly FieldInfo? GameGlows = GameSurface.Field("watch.enemy-lane-glows");
    private static readonly Dictionary<(ushort Attacker, ushort Defender), GameObject[]> Glows = new();
    private static bool _told;

    // The swords' side, in map units; the HUD's crossed swords (white, to take a colour).
    public static event Action<string>? Told;

    public static void End()
    {
        foreach (var key in Glows.Keys.ToList()) { Drop(key); }
        GameOwn(start: HudApi.HudTheme == Fight);
    }

    // White chevrons either side of a sender's name card, or on the floor of their cave while none lies there.
    public static void Tick()
    {
        GameOwn(start: false);
        var wanted = new HashSet<(ushort, ushort)>();
        if (HudApi.HudTheme == Fight)
        {
            var playing = PlayerApi.GetPlayingPlayers().ToList();
            foreach (var attacker in playing)
            {
                var defender = WatchHud.Defender(attacker);
                if (playing.Contains(defender)) { wanted.Add((attacker, defender)); }
            }
        }
        foreach (var key in Glows.Keys.Where(k => !wanted.Contains(k)).ToList()) { Drop(key); }
        foreach (var key in wanted.Where(k => !Glows.ContainsKey(k)))
        {
            var lane = SquareApi.GetRegion("Lane" + key.Item2).Area;
            if (lane.Width <= 0f) { continue; }
            var color = ColorUtility.TryParseHtmlString("#" + Snapshot.PlayerProperties[key.Item1].Color.Hex, out var c) ? c : Color.white;
            Glows[key] = new[] { new Point(lane.TopLeft.x, lane.Center.z), new Point(lane.TopRight.x, lane.Center.z) }
                .Select(p => Glow(p, color)).ToArray();
        }
    }

    // As GridOverlay makes one: an emitter at the point.
    private static GameObject Glow(Point at, Color color)
    {
        var go = new GameObject("ProLeak.LaneGlow");
        go.transform.position = new Vector3(at.x, 0f, at.z);
        var fx = go.AddComponent<PKFxEmitter>();
        fx.InitializeVfx(Effect);
        Tint(fx, color);
        fx.StartEffect();
        return go;
    }

    /// <summary>Each frame while watching: the marks of the view shown.</summary>
    private static void Tint(PKFxEmitter fx, Color c)
    {
        var attributes = fx.EffectAsset?.m_AttributeDescs ?? new List<PKFxEffectAsset.AttributeDesc>();
        if (!_told)
        {
            _told = true;
            Told?.Invoke("enemy lane glow attributes: " + (attributes.Count == 0 ? "none" : string.Join(", ", attributes.Select(a => a.m_Name + " " + a.m_Type))));
        }
        foreach (var a in attributes.Where(a => a.m_Name.IndexOf("color", StringComparison.OrdinalIgnoreCase) >= 0
            || a.m_Name.IndexOf("colour", StringComparison.OrdinalIgnoreCase) >= 0 || a.m_Name.IndexOf("tint", StringComparison.OrdinalIgnoreCase) >= 0))
        {
            if (a.m_Type == EAttributeType.Float4) { fx.SetAttributeSafe(a.m_Name, c.r, c.g, c.b, 1f); }
            else if (a.m_Type == EAttributeType.Float3) { fx.SetAttributeSafe(a.m_Name, c.r, c.g, c.b); }
        }
    }

    private static void Drop((ushort, ushort) key)
    {
        if (!Glows.TryGetValue(key, out var glows)) { return; }
        Glows.Remove(key);
        foreach (var go in glows.Where(g => g != null))
        {
            var fx = go.GetComponent<PKFxEmitter>();
            if (fx != null) { fx.KillEffect(); }
            UnityEngine.Object.Destroy(go);
        }
    }

    // The game's own glows: stopped while watching, started again at the end during a fight.
    private static void GameOwn(bool start)
    {
        if (GameGlows?.GetValue(null) is not List<PKFxEmitter> own) { return; }
        foreach (var fx in own.Where(f => f != null))
        {
            if (start) { fx.StartEffect(); } else if (fx.Alive) { fx.StopEffect(); }
        }
    }
}
