using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets;
using Assets.Api;
using PopcornFX;
using ProLeak.Core.Ui;
using ProLeak.Game.World;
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
    // The server's cave arrow effect (cave_arrow_effect_id), attached to each cave flag.
    private const string Arrow = "Particles/VFX/Environment/CaveArrow.pkfx";
    private const string ArrowName = "CaveArrow";
    private const string CaveFlag = "cave_flag_unit_id";
    private const string Ours = "ProLeak.LaneGlow";
    private const string Owner = "swords";
    // The chevrons' side at a cave, in map units.
    private const float Size = 2f;
    private const string White = "#ffffff";
    private const string Fight = "day";
    // How often the cave flags are looked for again (the server makes new ones when a lane's attacker changes).
    private const float LookSeconds = 0.5f;

    private static readonly FieldInfo? GameGlows = GameSurface.Field("watch.enemy-lane-glows");
    private static readonly List<PKFxEmitter> Glows = new();
    private static List<short> _flags = new();
    private static IReadOnlyList<GroundBox> _marks = new List<GroundBox>();
    private static string _marked = "";
    private static bool? _overview;
    private static float _nextLook;

    public static void End()
    {
        Drop();
        _marks = new List<GroundBox>();
        GroundOverlay.Set(Owner, new List<object?>());
        Recorded(_flags, show: true);
        _flags = new List<short>();
        _overview = null;
        _nextLook = 0f;
        GameOwn(start: HudApi.HudTheme == Fight);
    }

    /// <summary>Each frame while watching: the marks of the view shown.</summary>
    public static void Tick()
    {
        var overview = SpectatorOverview.Shown;
        var recorded = HoverLanes.RecordedShown(overview);
        GameOwn(start: recorded && HudApi.HudTheme == Fight);
        if (overview != _overview || Time.unscaledTime >= _nextLook)
        {
            _flags = CaveFlags();
            Recorded(_flags, recorded);
            _overview = overview;
            _nextLook = Time.unscaledTime + LookSeconds;
        }
        var playing = PlayerApi.GetPlayingPlayers().Select(p => System.Convert.ToInt32(p)).ToList();
        var hovered = WatchHud.HoveredOne;
        var (glow, senders) = HoverLanes.Of(hovered, playing, p => WatchHud.Defender(System.Convert.ToUInt16(p)), overview);
        var flags = glow is { } attacked ? _flags.Where(f => Snapshot.UnitProperties[f].Owner.Get() == attacked).ToList() : new List<short>();
        var marked = glow + ":" + hovered + ":" + string.Join(",", flags);
        if (marked != _marked)
        {
            Drop();
            if (glow is { } lane && SquareApi.GetRegion("Lane" + lane).Area is var area && area.Width > 0f)
            {
                Glows.Add(Emitter(new Vector3(area.TopLeft.x, 0f, area.Center.z)));
                Glows.Add(Emitter(new Vector3(area.TopRight.x, 0f, area.Center.z)));
            }
            foreach (var flag in flags)
            {
                if (Swords(flag, System.Convert.ToUInt16(hovered)) is { } fx) { Glows.Add(fx); }
            }
            _marked = marked;
        }
        var cards = GroundCards.Shown();
        var marks = new List<object?>();
        var boxes = new List<GroundBox>();
        foreach (var sender in senders) { Chevrons(sender, cards, marks, boxes); }
        if (glow is { } target && GroundCards.BoxOf(target) is { } card) { Beside("swords", card, cards, new Dictionary<string, object?>(), marks, boxes); }
        _marks = boxes;
        GroundOverlay.Set(Owner, marks);
    }

    /// <summary>Where the marks lie now: the night leaves them out (LaneNight), whole whatever their cards' look.</summary>
    public static IReadOnlyList<GroundBox> Marks() => _marks;

    // White chevrons either side of a sender's name card, or on the floor of their cave while none lies there.
    private static void Chevrons(int sender, IReadOnlyList<GroundBox> cards, List<object?> marks, List<GroundBox> boxes)
    {
        var data = new Dictionary<string, object?> { ["color"] = White };
        if (GroundCards.BoxOf(sender) is { } card)
        {
            Beside("chevrons", card, cards, data, marks, boxes);
            return;
        }
        var cave = SquareApi.GetRegion("Spawn" + sender).Area;
        if (cave.Width <= 0f) { return; }
        marks.Add(GroundOverlay.At("chevrons", cave.Center.x, cave.Center.z, Size, Size, data));
        boxes.Add(new GroundBox(cave.Center.x - Size / 2f, cave.Center.z - Size / 2f, cave.Center.x + Size / 2f, cave.Center.z + Size / 2f));
    }

    private static void Beside(string kind, GroundBox card, IReadOnlyList<GroundBox> cards, Dictionary<string, object?> data, List<object?> marks, List<GroundBox> boxes)
    {
        foreach (var at in HoverLanes.BesideCard(card, cards))
        {
            marks.Add(GroundOverlay.Item(kind, at.Left, at.Near, at.Right, at.Far, data));
            boxes.Add(at);
        }
    }

    // As GridOverlay makes one: an emitter at the point.
    private static PKFxEmitter Emitter(Vector3 at)
    {
        var go = new GameObject(Ours);
        go.transform.position = at;
        var fx = go.AddComponent<PKFxEmitter>();
        fx.InitializeVfx(Effect);
        fx.StartEffect();
        return fx;
    }

    // The crossed swords on a cave flag, in the attacker's colour, as the game attaches its effect (EffectVfx).
    private static PKFxEmitter? Swords(short flag, ushort attacker)
    {
        var origin = GameWorld.UnitObject(flag)?.AttachmentPoints?.Origin;
        if (origin == null) { return null; }
        var go = new GameObject(Ours);
        var fx = go.AddComponent<PKFxEmitter>();
        fx.InitializeVfx(Arrow);
        fx.StartEffect();
        fx.UpdateAttribute("Scale", VfxApi.GetAttachmentPointScale(AttachmentPoint.Origin, Snapshot.UnitProperties[flag].VfxScaleMultiplier));
        fx.UpdateAttribute("PlayerColor", Snapshot.PlayerProperties[attacker].Color.Color);
        go.transform.SetParent(origin, worldPositionStays: false);
        return fx;
    }

    // The cave flags standing: one at each corner of every playing lane's cave.
    private static List<short> CaveFlags()
    {
        var flags = new List<short>();
        for (short unit = 0; unit < Snapshot.UnitProperties.Length; unit++)
        {
            var p = Snapshot.UnitProperties[unit];
            if (p != null && Snapshot.CachedActive[unit] && p.UnitType.Get() == CaveFlag) { flags.Add(unit); }
        }
        return flags;
    }

    // The recorded player's swords (the game's own effect on the flags of the lane they send to): shown or stopped.
    private static void Recorded(IEnumerable<short> flags, bool show)
    {
        foreach (var flag in flags)
        {
            var origin = GameWorld.UnitObject(flag)?.AttachmentPoints?.Origin;
            if (origin == null) { continue; }
            foreach (var fx in origin.GetComponentsInChildren<PKFxEmitter>(includeInactive: true))
            {
                if (fx == null || fx.gameObject.name == Ours || fx.EffectName?.Contains(ArrowName) != true) { continue; }
                if (show && !fx.Alive) { fx.StartEffect(); } else if (!show && fx.Alive) { fx.StopEffect(); }
            }
        }
    }

    private static void Drop()
    {
        foreach (var fx in Glows.Where(f => f != null))
        {
            fx.KillEffect();
            Object.Destroy(fx.gameObject);
        }
        Glows.Clear();
        _marked = "";
    }

    // The game's own glows (the recorded player's): stopped, or started during a fight as the game starts them.
    private static void GameOwn(bool start)
    {
        if (GameGlows?.GetValue(null) is not List<PKFxEmitter> own) { return; }
        foreach (var fx in own.Where(f => f != null))
        {
            if (start && !fx.Alive) { fx.StartEffect(); } else if (!start && fx.Alive) { fx.StopEffect(); }
        }
    }
}
