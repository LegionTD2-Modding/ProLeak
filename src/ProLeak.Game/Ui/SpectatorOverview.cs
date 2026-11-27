using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Lobby;
using ProLeak.Core.Drift;
using ProLeak.Core.Ui;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// The overview of a game watched as a spectator (a replay, or a game spectated), as the game's own
/// stream camera (StreamCamera, which the game runs for a stream client set up in its config) lays
/// out its view, drawn through ProLeak's split screen (<see cref="ScreenPanes"/>). On the 2v2 map it
/// shows all four lanes from the stream camera's own place, high above; once every player of a side
/// has finished the wave, that side's half of the screen cuts to its king, from the stream camera's
/// place for that king, while the other half keeps its half of the high view. The stream camera
/// knows only that map; on the 4v4 map the overview splits the screen in four the same way, one pane
/// per pair of lanes (AB and CD on the left, EF and GH on the right), each cutting to its side's king
/// once its pair has finished. Each cut fades over the side that changed, with the stream camera's
/// fader. At the end both sides show their king with the result. The game hides its HUD in its
/// stream view, which also lets the camera rise above the highest zoom; the overview keeps the HUD
/// (a replay's bar is in it) and lets the camera rise as the game's cinematic mode does, without
/// that mode's HUD. Leaving it puts the camera back where it was. Main thread.
/// </summary>
internal static class SpectatorOverview
{
    private static readonly FieldInfo? Fader = GameSurface.Field("overview.fader");
    // The stream camera's places: its high view of the 2v2 map and each side's king, and the
    // shadows' reach it keeps while its high view shows.
    private static readonly FieldInfo? MainView = GameSurface.Field("overview.main-view");
    private static readonly FieldInfo? WestKing = GameSurface.Field("overview.west-king");
    private static readonly FieldInfo? EastKing = GameSurface.Field("overview.east-king");
    private static readonly FieldInfo? ShadowReach = GameSurface.Field("overview.shadow-reach");
    private static readonly FieldInfo? Locked = GameSurface.Field("overview.camera-locked");
    // Set, the camera goes where it is put, above the highest zoom and past the map's edges.
    private static readonly FieldInfo? Cinematic = GameSurface.Field("overview.camera-cinematic");
    private static readonly Type? FaderType = GameSurface.Type("overview.fader-type");
    private static readonly MethodInfo? Cancel = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-cancel");
    private static readonly MethodInfo? Banners = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-banners");
    private static readonly MethodInfo? Results = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-results");
    private static readonly MethodInfo? CrossFade = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-crossfade");
    // Without its HUD the game draws further: the high camera sees the far end of the lanes.
    private const float FarClip = 280f;
    // The only map the game's stream camera knows.
    private const string StreamMap = "legiontd2_2v2";

    private static bool _hooked;
    private static bool _shown;
    private static bool _two;
    private static Vector3 _cameraWas;
    private static float? _shadowWas;

    /// <summary>The overview lays out the game camera now.</summary>
    public static bool Shown => _shown;

    /// <summary>
    /// The overview was chosen; it stays chosen for the next game watched, this session. A game
    /// watched starts in it (<see cref="ViewCycle.Start"/>).
    /// </summary>
    public static bool On { get; private set; } = ViewCycle.Start.Overview;

    /// <summary>The game's camera failed in the overview, which turned off: why.</summary>
    public static event Action<string>? Failed;

    /// <summary>What of the stream camera this game version lacks, or null when it has it all.</summary>
    public static string? Missing() =>
        Fader == null || MainView == null || WestKing == null || EastKing == null || Locked == null || Cinematic == null || FaderType == null
        || Cancel == null || Banners == null || Results == null || CrossFade == null || ScreenPanes.Missing() != null
            ? "the stream camera"
            : null;

    /// <summary>Turns the overview on or off; null, or why it cannot be had. It shows while a game is watched as a spectator.</summary>
    public static string? Set(bool on)
    {
        if (on && Missing() is { } missing) { return $"this game version lacks {missing}"; }
        // A stream client runs the camera itself.
        if (on && ConfigApi.EnableStreamControlApi) { return "the game's stream camera is already on"; }
        On = on;
        if (on)
        {
            Hook();
            Begin();
        }
        else { End(); }
        return null;
    }

    /// <summary>A watched game began, or a replay moved: the overview is laid out again from the game's state.</summary>
    public static void Begin()
    {
        if (!On || HudApi.CurrentView != "game" || !ClientApi.IsSpectator() || Missing() != null || ConfigApi.EnableStreamControlApi) { return; }
        Hook();
        var fader = TheFader();
        if (!_shown) { _cameraWas = GameCamera.CameraPosition; }
        GameCamera.StreamKeepLocked = true;
        Cancel!.Invoke(fader, null);
        Banners!.Invoke(fader, null);
        _two = Snapshot.CurrentMap == StreamMap;
        // Before the panes copy the game camera's reach.
        SeeFar();
        Lanes.Begin();
        _shown = true;
        SpectatorAlarms.Quiet();
        WatchHud.Changed();
    }

    /// <summary>The overview was turned off or the game left: the camera is the player's again, where it was.</summary>
    public static void End()
    {
        if (!_shown) { return; }
        _shown = false;
        if (Fader?.GetValue(null) is { } fader)
        {
            Cancel?.Invoke(fader, null);
            Banners?.Invoke(fader, null);
        }
        Lanes.End();
        GameCamera.StreamKeepLocked = false;
        Cinematic?.SetValue(null, false);
        // Within the player's zoom again, where the camera was when the overview began.
        GameCamera.SetLockedCameraLayout(_cameraWas, splitEnabled: false, _cameraWas, secondaryOnLeft: false, preservePrimaryFullScreen: false,
            animateTransition: false);
        Locked?.SetValue(null, false);
        Reach(false);
        WatchHud.Changed();
    }

    /// <summary>
    /// Each frame: the overview ends once the game is left (its banners with it); otherwise it
    /// follows the game (who built where, who has finished).
    /// </summary>
    public static void Tick()
    {
        if (!_shown) { return; }
        if (HudApi.CurrentView != "game")
        {
            End();
            return;
        }
        Guard(Lanes.Tick);
    }

    /// <summary>Whether the camera tool turns the panes now: the 4v4 overview shows (the 2v2 one stands where the stream camera stands).</summary>
    public static bool Tunable => _shown && !_two;

    /// <summary>A setting of the camera tool turned (developer mode, the view's settings on one line).</summary>
    public static event Action<string>? Tuned;

    /// <summary>
    /// Developer mode's camera tool: turns setting <paramref name="key"/> of the view shown (the
    /// overview, or looking straight down) by <paramref name="steps"/> (<see cref="PaneTuning.Turn"/>)
    /// and places the panes again at once. Nothing outside developer mode (<paramref name="dev"/>),
    /// before <c>-cameras</c>, or outside the 4v4 overview.
    /// </summary>
    public static void Tune(bool dev, string key, int steps)
    {
        if (!Tunable || !PaneTuning.Shared.Turn(dev, TopDown.On, key, steps)) { return; }
        Guard(Lanes.Again);
        Tuned?.Invoke(PaneTuning.Shared.Line(TopDown.On));
    }

    /// <summary>The wheel turned over the 4v4 overview: its panes zoom together.</summary>
    public static void Zoom(float notches)
    {
        if (Tunable && notches != 0f) { Guard(() => Lanes.Zoom(notches)); }
    }


    /// <summary>The panes as the page places its boards: each pane's area, whose lanes it shows, and whether it shows a king in their place.</summary>
    public static List<object?> Panes() => PaneList().Select<(ScreenArea Area, List<ushort> Players, bool King), object?>(p => WatchHud.Pane(p.Area, p.Players, p.King)).ToList();

    /// <summary>
    /// The panes: each one's area, whose lanes it shows, and whether it shows a king in their place.
    /// On the 2v2 map, a half per side, the high view across both halves counting as two.
    /// </summary>
    public static List<(ScreenArea Area, List<ushort> Players, bool King)> PaneList() => Lanes.Panes();

    private static object TheFader()
    {
        var fader = Fader!.GetValue(null);
        if (fader != null) { return fader; }
        var holder = new GameObject("StreamCameraFader");
        UnityEngine.Object.DontDestroyOnLoad(holder);
        fader = holder.AddComponent(FaderType!);
        Fader.SetValue(null, fader);
        return fader;
    }

    /// <summary>The game's sound player and versus screen, stepped in front of once the game has started.</summary>
    public static void Patch(GameAssets.LatePatches late)
    {
        late.Prefix("overview.hearing", "camera", typeof(SpectatorOverview), nameof(HearingPrefix));
        late.Prefix("watch.versus", "camera", typeof(SpectatorOverview), nameof(VersusPrefix));
    }

    // In the overview a world sound carries as far, and as loud, as in the game's stream view.
    [PatchBody]
    private static bool HearingPrefix(AudioSource source, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            if (!OverviewHearing.Applies(_shown, ConfigApi.EnableStreamControlApi, ClientApi.IsSpectator())) { return true; }
            source.maxDistance = OverviewHearing.Range;
            source.volume *= OverviewHearing.VolumeFor(ClientApi.Is2v2Map());
            return false;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // In the overview the versus screen at the game's start, and its sound, are left out.
    [PatchBody]
    private static bool VersusPrefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return OverviewVersus.Shows(_shown, ClientApi.IsSpectator()); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // The game's events the stream camera follows, as it subscribes to them itself.
    private static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        HudApi.OnSetHudTheme += theme => Each(theme);
        EnvironmentApi.OnSetLightingTheme += theme => Each(theme);
        HudApi.OnSetWaveNumber += wave => Each(wave);
        HudApi.OnRefreshSpectatorLeaks += () => Each(null);
        PostGameStats.OnGameDecidedInGame += m => Each(m);
        LevelData.OnGameBegun += _ => Guard(Begin);
        Snapshot.OnReset += End;
    }

    // A game event the stream camera follows: a theme, a wave number, new leak results or the end.
    private static void Each(object? arg)
    {
        if (!_shown) { return; }
        Guard(() =>
        {
            Lanes.Event(arg);
            SeeFar();
        });
    }

    private static void Guard(Action step)
    {
        try { step(); }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            // The game's own event goes on; the overview does not.
            On = false;
            End();
            Failed?.Invoke(e.GetBaseException().Message);
        }
    }

    // The game's cinematic mode can be left (Escape): the overview stays above the highest zoom,
    // and sees as far as the stream view.
    private static void SeeFar()
    {
        Cinematic?.SetValue(null, true);
        if (GameCamera.DebugMainCameraComponent is { } main) { main.farClipPlane = FarClip; }
    }

    // While the stream camera's high view shows, the shadows reach as far as the stream camera has
    // them (never shorter than they were); otherwise as they were.
    private static void Reach(bool high)
    {
        if (high && ShadowReach?.GetValue(null) is float reach)
        {
            _shadowWas ??= QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = Math.Max(_shadowWas.Value, reach);
            return;
        }
        if (_shadowWas is { } was) { QualitySettings.shadowDistance = was; }
        _shadowWas = null;
    }

    /// <summary>
    /// The panes. On the 4v4 map, one per pair of lanes: it shows its two lanes from the build area
    /// to where the wave spawns, or the middle it builds in when its players build together; once
    /// both players have finished the wave it cuts to its side's king, and back at the next build
    /// phase. When both pairs of a side show their king, the side's two panes become one. On the 2v2
    /// map, the high view fills the screen; once a team has finished, its half cuts to its king
    /// while the other half keeps its half of the high view. A cut waits as the stream camera waits
    /// (<see cref="KingCut"/>) and fades over the side that changed. At the end, each side's king
    /// shows in its half, with the game's victory and defeat banners.
    /// </summary>
    private static class Lanes
    {
        // The sides' groups, west first: on the 4v4 map the pairs AB and CD on the left (top, then
        // bottom) and EF and GH on the right; on the 2v2 map each team, as the stream camera counts
        // them (players 1 to 4 on the left, 5 to 8 on the right).
        private static readonly ushort[][] FourGroups = { new ushort[] { 1, 2 }, new ushort[] { 3, 4 }, new ushort[] { 5, 6 }, new ushort[] { 7, 8 } };
        private static readonly ushort[][] TwoGroups = { new ushort[] { 1, 2, 3, 4 }, new ushort[] { 5, 6, 7, 8 } };
        // The king camera of the game's stream camera, from its 2v2 king: its anchor stands this far
        // from the king, this high.
        private static readonly Vector3 FromKing = new(-0.14f, 23.44f, -6.59f);
        // From the build area's foot to the far end of the spawn.
        private const float LaneFoot = 3.5f;
        private const float SpawnTop = 10.5f;
        // How often the panes follow who builds where.
        private const float FollowSeconds = 1f;
        // The wheel zooms every 4v4 pane (PaneTuning.Zoom); each shows as far toward its king as the
        // camera tool has it.
        private static float ZoomNow => Convert.ToSingle(PaneTuning.Shared.Zoom);

        private sealed class Slot
        {
            public ScreenArea Area;
            public int[] Groups = Array.Empty<int>();
            public bool King;
            public bool West;
        }

        private static readonly OverviewPhase Phase = new();
        private static KingCut[] _cuts = Array.Empty<KingCut>();
        private static int _wave = -1;
        private static bool _decided;
        // The first layout of an overview started: the sides already finished show their king at once.
        private static bool _starting;
        private static float _nextFollow;
        private static string _split = "";
        private static List<Slot> _slots = new();
        // Which groups show their king on screen, and those a fade under way leads to (with its panes).
        private static bool[]? _shownKing;
        private static bool[]? _pending;
        private static List<Slot>? _pendingSlots;

        private static ushort[][] Groups => _two ? TwoGroups : FourGroups;

        private static bool West(int group) => group < Groups.Length / 2;

        public static void Begin()
        {
            Phase.Reset(WatchPhase.Fight);
            _decided = false;
            _wave = -1;
            _split = "";
            _cuts = Groups.Select(_ => new KingCut()).ToArray();
            _shownKing = null;
            _pending = null;
            _pendingSlots = null;
            _starting = true;
            try { Layout(); }
            finally { _starting = false; }
            ScreenPanes.Shared.Cut();
        }

        public static void End()
        {
            StopFade();
            _split = "";
            if (ScreenPanes.Shared.Holder == "overview") { ScreenPanes.Shared.End(); }
        }

        public static void Event(object? arg)
        {
            if (arg is aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m)
            {
                Decide(m);
                return;
            }
            if (arg is string theme) { Phase.Theme(theme); }
            if (arg is int) { Phase.Wave(); }
            Layout();
        }

        /// <summary>The wheel turned: every pane comes closer (up) or goes farther (down), at once.</summary>
        public static void Zoom(float notches)
        {
            PaneTuning.Shared.Wheel(notches);
            Again();
        }

        /// <summary>Every pane pointed again, as the wheel and the camera tool have them.</summary>
        public static void Again()
        {
            if (_decided) { Place(_slots); } else { Layout(); }
        }

        // Every second the panes follow who builds where; a side whose wait for its cut ends cuts then.
        public static void Tick()
        {
            if (_decided) { return; }
            var now = Time.unscaledTime;
            if (now < _nextFollow && !_cuts.Any(c => c.Due(now))) { return; }
            _nextFollow = now + FollowSeconds;
            Layout();
        }

        public static List<(ScreenArea Area, List<ushort> Players, bool King)> Panes()
        {
            var playing = PlayerApi.GetPlayingPlayers().ToList();
            List<ushort> Of(IEnumerable<int> groups) => groups.SelectMany(g => Groups[g]).Where(playing.Contains).ToList();
            if (_two)
            {
                return new List<(ScreenArea Area, List<ushort> Players, bool King)>
                {
                    (new ScreenArea(0f, 0f, 0.5f, 1f), Of(new[] { 0 }), _shownKing?[0] ?? false),
                    (new ScreenArea(0.5f, 0f, 0.5f, 1f), Of(new[] { 1 }), _shownKing?[1] ?? false),
                };
            }
            return _slots.Select(slot => (slot.Area, Of(slot.Groups), slot.King)).ToList();
        }

        private static void Layout()
        {
            if (_decided) { return; }
            var wave = HudApi.GetWaveNumber();
            var battle = Phase.Battle;
            if (wave != _wave || !battle)
            {
                _wave = wave;
                foreach (var cut in _cuts) { cut.Reset(); }
            }
            if (Phase.ForgetStaleLeaks(wave))
            {
                foreach (var cut in _cuts) { cut.Reset(); }
                foreach (var p in PlayerApi.GetPlayingPlayers()) { Snapshot.PlayerProperties[p].LeakedPercentPerWave.Remove(wave); }
            }
            var now = Time.unscaledTime;
            var king = Enumerable.Range(0, Groups.Length).Select(g => battle && _cuts[g].Shows(Leaks(g, wave), now, _starting)).ToArray();
            Apply(_two ? TwoSlots(king) : FourSlots(king), king);
        }

        // Each playing player of the group with its leak for the wave, in the game's player order.
        private static IEnumerable<(ushort Player, float? Leaked)> Leaks(int group, int wave) =>
            PlayerApi.GetPlayingPlayers().Where(Groups[group].Contains).Select(p =>
                (p, Snapshot.PlayerProperties[p].LeakedPercentPerWave.TryGetValue(wave, out var percent) ? Convert.ToSingle(percent) : default(float?)));

        private static List<Slot> FourSlots(bool[] king)
        {
            var slots = new List<Slot>();
            foreach (var (west, top, bottom, left) in new[] { (true, 0, 1, 0f), (false, 2, 3, 0.5f) })
            {
                if (king[top] && king[bottom])
                {
                    slots.Add(new Slot { Area = new ScreenArea(left, 0f, 0.5f, 1f), Groups = new[] { top, bottom }, King = true, West = west });
                    continue;
                }
                slots.Add(new Slot { Area = new ScreenArea(left, 0f, 0.5f, 0.5f), Groups = new[] { top }, King = king[top], West = west });
                slots.Add(new Slot { Area = new ScreenArea(left, 0.5f, 0.5f, 0.5f), Groups = new[] { bottom }, King = king[bottom], West = west });
            }
            return slots;
        }

        // The high view across the whole screen until a team has finished; then a half per team.
        private static List<Slot> TwoSlots(bool[] king)
        {
            if (!king[0] && !king[1]) { return new List<Slot> { new() { Area = ScreenArea.Full, Groups = new[] { 0, 1 } } }; }
            return new List<Slot>
            {
                new() { Area = new ScreenArea(0f, 0f, 0.5f, 1f), Groups = new[] { 0 }, King = king[0], West = true },
                new() { Area = new ScreenArea(0.5f, 0f, 0.5f, 1f), Groups = new[] { 1 }, King = king[1], West = false },
            };
        }

        // The panes as laid out: at once when no group's king changes (or the overview starts), else
        // once the stream camera's fader has caught the side that changes.
        private static void Apply(List<Slot> slots, bool[] king)
        {
            if (_pending != null)
            {
                if (king.SequenceEqual(_pending))
                {
                    _pendingSlots = slots;
                    return;
                }
                StopFade();
            }
            var shown = _shownKing;
            var west = shown != null && Enumerable.Range(0, king.Length).Any(g => West(g) && king[g] != shown[g]);
            var east = shown != null && Enumerable.Range(0, king.Length).Any(g => !West(g) && king[g] != shown[g]);
            if (_starting || KingCut.FadeArea(west, east) is not { } area)
            {
                _shownKing = king;
                Place(slots);
                return;
            }
            _pending = king;
            _pendingSlots = slots;
            var (x, y, w, h) = area.Viewport;
            CrossFade!.Invoke(TheFader(), new object[] { new Rect(x, y, w, h), new Action(() => Guard(Faded)) });
        }

        // The fader caught the screen as it was: the panes change under it as it fades.
        private static void Faded()
        {
            if (_pending == null || _pendingSlots == null || !_shown) { return; }
            _shownKing = _pending;
            var slots = _pendingSlots;
            _pending = null;
            _pendingSlots = null;
            Place(slots);
            ScreenPanes.Shared.Cut();
        }

        private static void StopFade()
        {
            if (_pending != null && Fader?.GetValue(null) is { } fader) { Cancel?.Invoke(fader, null); }
            _pending = null;
            _pendingSlots = null;
        }

        // Splits the screen again when the panes change, then points each.
        private static void Place(List<Slot> slots)
        {
            var split = string.Join(";", slots.Select(s => $"{s.Area.Left},{s.Area.Top},{s.Area.Width},{s.Area.Height}"));
            if (split != _split || !ScreenPanes.Shared.Split)
            {
                _split = split;
                ScreenPanes.Shared.Begin(slots.Select(s => s.Area).ToList(), "overview", narrow: !_two);
            }
            _slots = slots;
            // The stream camera's places hold for the camera turned as it turns it at each layout.
            if (_two) { CameraApi.SetCameraRotation(Quaternion.identity); }
            for (var pane = 0; pane < slots.Count; pane++)
            {
                var slot = slots[pane];
                if (_two)
                {
                    ScreenPanes.Shared.Whole(pane, !slot.King);
                    var place = !slot.King ? MainView : slot.West ? WestKing : EastKing;
                    if (place?.GetValue(null) is Vector3 anchor) { ScreenPanes.Shared.LookFrom(pane, anchor); }
                }
                else if (slot.King) { Look(pane, slot.West ? HudSection.LeftKing : HudSection.RightKing); }
                else { Show(pane, slot.Groups[0]); }
            }
            Reach(_two && slots.Any(s => !s.King));
        }

        private static void Look(int pane, HudSection side)
        {
            var king = HudApi.GetHudSourceUnit(side);
            if (king < 0) { return; }
            var at = Snapshot.UnitProperties[king].Position.GetMostRecentPosition();
            ScreenPanes.Shared.LookFrom(pane, new Vector3(at.x, 0f, at.z) + FromKing * ZoomNow);
        }

        // The pair's lanes, or the middle it builds in together.
        private static void Show(int pane, int group)
        {
            var lanes = Groups[group].Select(World.BuildRegions.RegionOf).Distinct().Select(r => SquareApi.GetRegion(r).Area).Where(r => r.Width > 0f).ToArray();
            if (lanes.Length == 0) { return; }
            var tool = PaneTuning.Shared.Of(TopDown.On);
            var toward = Convert.ToSingle(tool.TowardKing);
            ScreenPanes.Shared.Fit(pane, lanes.Min(r => r.BottomLeft.x), lanes.Min(r => r.BottomLeft.z) - LaneFoot - toward,
                lanes.Max(r => r.TopRight.x), lanes.Max(r => r.TopRight.z) + SpawnTop - toward, ZoomNow * Convert.ToSingle(tool.Distance));
        }

        // The end: each side's king in its half, with the game's banners.
        private static void Decide(aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m)
        {
            _decided = true;
            StopFade();
            _shownKing = Groups.Select(_ => true).ToArray();
            var half = Groups.Length / 2;
            Place(new List<Slot>
            {
                new() { Area = new ScreenArea(0f, 0f, 0.5f, 1f), Groups = Enumerable.Range(0, half).ToArray(), King = true, West = true },
                new() { Area = new ScreenArea(0.5f, 0f, 0.5f, 1f), Groups = Enumerable.Range(half, half).ToArray(), King = true, West = false },
            });
            ScreenPanes.Shared.Cut();
            if (m.postGameResult == PostGameResult.LeftTeamWon || m.postGameResult == PostGameResult.RightTeamWon)
            {
                Results!.Invoke(TheFader(), new object[] { m.postGameResult == PostGameResult.LeftTeamWon });
            }
        }
    }
}
