using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets;
using Assets.Api;
using PopcornFX;
using UnityEngine;
using aag.Natives.Api;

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
    private static readonly Dictionary<ushort, PKFxEmitter[]> Glows = new();
    private static bool _hooked;
    private static bool _watching;
    private static bool _fight;

    // The swords' side, in map units; the HUD's crossed swords (white, to take a colour).
    public static void Begin()
    {
        _watching = true;
        _fight = HudApi.HudTheme == Fight;
        if (_hooked) { return; }
        _hooked = true;
        // White chevrons either side of a sender's name card, or on the floor of their cave while none lies there.
        HudApi.OnSetHudTheme += theme =>
        {
            if (!_watching) { return; }
            _fight = theme == Fight;
            foreach (var fx in Glows.Values.SelectMany(g => g).Where(f => f != null))
            {
                if (_fight) { fx.StartEffect(); } else { fx.StopEffect(); }
            }
        };
    }

    public static void End()
    {
        _watching = false;
        foreach (var lane in Glows.Keys.ToList()) { Drop(lane); }
        GameOwn(start: HudApi.HudTheme == Fight);
    }

    /// <summary>Each frame while watching: the marks of the view shown.</summary>
    public static void Tick()
    {
        GameOwn(start: false);
        var playing = PlayerApi.GetPlayingPlayers().ToList();
        var lanes = playing.Select(WatchHud.Defender).Where(playing.Contains).ToHashSet();
        foreach (var lane in Glows.Keys.Where(l => !lanes.Contains(l)).ToList()) { Drop(lane); }
        foreach (var lane in lanes.Where(l => !Glows.ContainsKey(l)))
        {
            var area = SquareApi.GetRegion("Lane" + lane).Area;
            if (area.Width <= 0f) { continue; }
            Glows[lane] = new[] { Glow(area.TopLeft.x, area.Center.z), Glow(area.TopRight.x, area.Center.z) };
        }
    }

    // As GridOverlay makes one: an emitter at the point.
    private static PKFxEmitter Glow(float x, float z)
    {
        var go = new GameObject("ProLeak.LaneGlow");
        go.transform.position = new Vector3(x, 0f, z);
        var fx = go.AddComponent<PKFxEmitter>();
        fx.InitializeVfx(Effect);
        if (_fight) { fx.StartEffect(); }
        return fx;
    }

    private static void Drop(ushort lane)
    {
        if (!Glows.TryGetValue(lane, out var glows)) { return; }
        Glows.Remove(lane);
        foreach (var fx in glows.Where(f => f != null))
        {
            fx.KillEffect();
            Object.Destroy(fx.gameObject);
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
