using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets;
using Assets.Api;
using PopcornFX;
using ProLeak.Core.Ui;
using UnityEngine;
using aag.Natives;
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
    private const string Owner = "swords";
    // The swords' side, in map units; the HUD's crossed swords (white, to take a colour).
    private const float Size = 4f;
    private const string Image = "ui/attack_wht.png";
    private const string Fight = "day";

    private static readonly FieldInfo? GameGlows = GameSurface.Field("watch.enemy-lane-glows");
    private static readonly List<PKFxEmitter> Glows = new();
    private static int? _glowing;

    public static void End()
    {
        Drop();
        GroundOverlay.Set(Owner, new List<object?>());
        GameOwn(start: HudApi.HudTheme == Fight);
    }

    /// <summary>Each frame while watching: the marks of the view shown.</summary>
    public static void Tick()
    {
        GameOwn(start: false);
        var playing = PlayerApi.GetPlayingPlayers().Select(p => System.Convert.ToInt32(p)).ToList();
        var (glow, swords) = HoverLanes.Of(WatchHud.HoveredOne, playing, p => WatchHud.Defender(System.Convert.ToUInt16(p)));
        if (glow != _glowing)
        {
            Drop();
            if (glow is { } lane && SquareApi.GetRegion("Lane" + lane).Area is var area && area.Width > 0f)
            {
                Glows.Add(Glow(area.TopLeft.x, area.Center.z));
                Glows.Add(Glow(area.TopRight.x, area.Center.z));
            }
            _glowing = glow;
        }
        GroundOverlay.Set(Owner, swords.Select(Swords).Where(i => i != null).ToList());
    }

    // White chevrons either side of a sender's name card, or on the floor of their cave while none lies there.
    private static object? Swords(int sender)
    {
        var cave = SquareApi.GetRegion("Spawn" + sender).Area;
        if (cave.Width <= 0f) { return null; }
        var data = new Dictionary<string, object?>
        {
            ["image"] = Image, ["color"] = "#" + Snapshot.PlayerProperties[System.Convert.ToUInt16(sender)].Color.Hex,
        };
        return GroundOverlay.At("swords", cave.Center.x, cave.Center.z, Size, Size, data);
    }

    // As GridOverlay makes one: an emitter at the point.
    private static PKFxEmitter Glow(float x, float z)
    {
        var go = new GameObject("ProLeak.LaneGlow");
        go.transform.position = new Vector3(x, 0f, z);
        var fx = go.AddComponent<PKFxEmitter>();
        fx.InitializeVfx(Effect);
        fx.StartEffect();
        return fx;
    }

    private static void Drop()
    {
        foreach (var fx in Glows.Where(f => f != null))
        {
            fx.KillEffect();
            Object.Destroy(fx.gameObject);
        }
        Glows.Clear();
        _glowing = null;
    }

    // The game's own glows: stopped while watching, started again at the end during a fight.
    private static void GameOwn(bool start)
    {
        if (GameGlows?.GetValue(null) is not List<PKFxEmitter> own) { return; }
        foreach (var fx in own.Where(f => f != null))
        {
            if (start && !fx.Alive) { fx.StartEffect(); } else if (!start && fx.Alive) { fx.StopEffect(); }
        }
    }
}
