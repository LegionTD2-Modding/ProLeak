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
/// The overview of a game watched as a spectator (a replay, or a game spectated). On the 2v2 map
/// it is the game's own stream camera (StreamCamera, which the game runs for a stream client set up
/// in its config): one camera shows all four lanes from high above, and once every player of a
/// side has finished the wave, that side's half of the screen cuts to its king. The stream camera
/// knows only that map; on the 4v4 map the overview splits the screen in four the same way, one
/// pane per pair of lanes (AB and CD on the left, EF and GH on the right), each cutting to its
/// side's king once its pair has finished. At the end both sides show their king with the result.
/// The game hides its HUD in its stream view, which also lets the camera rise above the highest
/// zoom; the overview keeps the HUD (a replay's bar is in it) and lets the camera rise as the
/// game's cinematic mode does, without that mode's HUD. Leaving it puts the camera back where it
/// was. Main thread.
/// </summary>
internal static class SpectatorOverview
{
    private static readonly MethodInfo? ApplyLayout = GameSurface.Method("overview.apply-layout");
    // The layout raises the shadows' reach while the main camera shows; the game's own stream
    // stop puts it back, which never runs for the overview.
    private static readonly MethodInfo? RestoreShadows = GameSurface.Method("overview.restore-shadows");
    private static readonly MethodInfo? Refresh = GameSurface.Method("overview.refresh");
    private static readonly MethodInfo? Theme = GameSurface.Method("overview.theme");
    private static readonly MethodInfo? Lighting = GameSurface.Method("overview.lighting");
    private static readonly MethodInfo? Wave = GameSurface.Method("overview.wave");
    private static readonly MethodInfo? Decided = GameSurface.Method("overview.decided");
    private static readonly MethodInfo? Lifebars = GameSurface.Method("overview.lifebars");
    private static readonly MethodInfo? Tracking = GameSurface.Method("overview.tracking");
    private static readonly FieldInfo? Fader = GameSurface.Field("overview.fader");
    private static readonly FieldInfo?[] Flags =
    {
        GameSurface.Field("overview.battle"), GameSurface.Field("overview.split-left"),
        GameSurface.Field("overview.west-finished"), GameSurface.Field("overview.east-finished"),
        GameSurface.Field("overview.laid-out"), GameSurface.Field("overview.decided-flag"),
    };
    private static readonly FieldInfo? Battle = Flags[0];
    private static readonly FieldInfo? Locked = GameSurface.Field("overview.camera-locked");
    // Set, the camera goes where it is put, above the highest zoom and past the map's edges.
    private static readonly FieldInfo? Cinematic = GameSurface.Field("overview.camera-cinematic");
    private static readonly Type? FaderType = GameSurface.Type("overview.fader-type");
    private static readonly MethodInfo? Cancel = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-cancel");
    private static readonly MethodInfo? Banners = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-banners");
    private static readonly MethodInfo? Results = FaderType == null ? null : Surface.Method(FaderType, "overview.fader-results");
    // Without its HUD the game draws further: the high camera sees the far end of the lanes.
    private const float FarClip = 280f;
    // The only map the game's stream camera knows.
    private const string StreamMap = "legiontd2_2v2";

    private static bool _hooked;
    private static bool _shown;
    private static bool _lanes;
    private static Vector3 _cameraWas;
    private static float? _splitDepth;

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
        ApplyLayout == null || Refresh == null || Theme == null || Lighting == null || Wave == null || Decided == null || Lifebars == null || Tracking == null || Fader == null
        || Array.Exists(Flags, f => f == null) || Locked == null || Cinematic == null || FaderType == null || Cancel == null || Banners == null
        || Results == null || ScreenPanes.Missing() != null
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
        Cinematic!.SetValue(null, true);
        Cancel!.Invoke(fader, null);
        Banners!.Invoke(fader, null);
        _lanes = Snapshot.CurrentMap != StreamMap;
        if (_lanes) { Lanes.Begin(); }
        else
        {
            // As the game resets its stream camera for a spectator, its HUD left on.
            foreach (var flag in Flags) { flag!.SetValue(null, false); }
            Tracking!.Invoke(null, new object[] { -1 });
            UnitLifebars.SetGameCameraRendering(enabled: true);
            Lifebars!.Invoke(null, null);
            ApplyLayout!.Invoke(null, new object[] { false, false });
            // Then as it is now: in a fight, each side already finished cuts to its king.
            Battle!.SetValue(null, WatchPhase.Fight);
            Refresh!.Invoke(null, null);
        }
        var was = _shown;
        _shown = true;
        SpectatorAlarms.Quiet();
        SeeFar();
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
        if (_lanes) { Lanes.End(); }
        else
        {
            Tracking?.Invoke(null, new object[] { -1 });
            Lifebars?.Invoke(null, null);
            UnitLifebars.SetGameCameraRendering(enabled: false);
            foreach (var flag in Flags) { flag?.SetValue(null, false); }
            RestoreShadows?.Invoke(null, null);
        }
        GameCamera.StreamKeepLocked = false;
        Cinematic?.SetValue(null, false);
        // Within the player's zoom again, where the camera was when the overview began.
        GameCamera.SetLockedCameraLayout(_cameraWas, splitEnabled: false, _cameraWas, secondaryOnLeft: false, preservePrimaryFullScreen: false,
            animateTransition: false);
        Locked?.SetValue(null, false);
        if (_splitDepth is { } depth && GameObject.Find("SplitCamera")?.GetComponent<Camera>() is { } half) { half.depth = depth; }
        _splitDepth = null;
        WatchHud.Changed();
    }

    /// <summary>
    /// Each frame: the overview ends once the game is left (its banners with it); the 4v4 overview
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
        if (_lanes) { Guard(Lanes.Tick); }
    }

    /// <summary>Whether the camera tool turns the panes now: the 4v4 overview shows.</summary>
    public static bool Tunable => _shown && _lanes;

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

    /// <summary>The wheel turned over the overview: its 4v4 panes zoom together.</summary>
    public static void Zoom(float notches)
    {
        if (_shown && _lanes && notches != 0f) { Guard(() => Lanes.Zoom(notches)); }
    }


    /// <summary>The panes as the page places its boards: each pane's area, whose lanes it shows, and whether it shows a king in their place.</summary>
    public static List<object?> Panes() => PaneList().Select<(ScreenArea Area, List<ushort> Players, bool King), object?>(p => WatchHud.Pane(p.Area, p.Players, p.King)).ToList();

    /// <summary>The panes: each one's area, whose lanes it shows, and whether it shows a king in their place.</summary>
    public static List<(ScreenArea Area, List<ushort> Players, bool King)> PaneList() => _lanes ? Lanes.Panes() : StreamPanes();

    // The stream camera's two halves: the west team on the left, the east team on the right.
    private static List<(ScreenArea Area, List<ushort> Players, bool King)> StreamPanes()
    {
        var decided = Flags[5]?.GetValue(null) is true;
        var west = decided || Flags[2]?.GetValue(null) is true;
        var east = decided || Flags[3]?.GetValue(null) is true;
        var playing = PlayerApi.GetPlayingPlayers().ToList();
        return new List<(ScreenArea Area, List<ushort> Players, bool King)>
        {
            (new ScreenArea(0f, 0f, 0.5f, 1f), playing.Where(p => p <= 4).ToList(), west),
            (new ScreenArea(0.5f, 0f, 0.5f, 1f), playing.Where(p => p > 4).ToList(), east),
        };
    }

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
        HudApi.OnSetHudTheme += theme => Each(() => Theme, theme);
        EnvironmentApi.OnSetLightingTheme += theme => Each(() => Lighting, theme);
        HudApi.OnSetWaveNumber += wave => Each(() => Wave, wave);
        HudApi.OnRefreshSpectatorLeaks += () => Each(() => Refresh);
        PostGameStats.OnGameDecidedInGame += m => Each(() => Decided, m);
        LevelData.OnGameBegun += _ => Guard(Begin);
        Snapshot.OnReset += End;
    }

    // A game event: the stream camera's handler on the 2v2 map, the lanes' own on the 4v4 map.
    private static void Each(Func<MethodInfo?> stream, params object?[] args)
    {
        if (!_shown) { return; }
        if (_lanes)
        {
            Guard(() => Lanes.Event(args.FirstOrDefault()));
            return;
        }
        var method = stream();
        if (method == null) { return; }
        Guard(() =>
        {
            method.Invoke(null, method.GetParameters().Length == 0 ? null : args);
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

    // The game's cinematic mode can be left (Escape): the overview stays above the highest zoom.
    // The stream camera draws its life bar overlays ten steps over their cameras, over the HUD it
    // hides; the overview keeps the HUD, so they go right above their cameras, and the HUD (Tab's
    // scoreboard included) over all of them.
    private static void SeeFar()
    {
        Cinematic?.SetValue(null, true);
        // The halves do not overlap: the split camera draws with the game camera, under the HUD.
        if (GameCamera.DebugMainCameraComponent is { } game && GameObject.Find("SplitCamera")?.GetComponent<Camera>() is { } half)
        {
            _splitDepth ??= half.depth;
            half.depth = game.depth;
        }
        foreach (var name in new[] { "StreamLifebarOverlayMain", "StreamLifebarOverlaySplit" })
        {
            if (GameObject.Find(name) is { } overlay && overlay.GetComponent<Camera>() is { } camera && overlay.transform.parent?.GetComponent<Camera>() is { } source)
            {
                camera.depth = source.depth + ScreenPanes.OverlayAbove;
            }
        }
        if (GameCamera.DebugMainCameraComponent is { } main) { main.farClipPlane = FarClip; }
        if (GameObject.Find("SplitCamera")?.GetComponent<Camera>() is { } split) { split.farClipPlane = FarClip; }
    }

    /// <summary>Whether either player has a tower standing in the lane.</summary>
    internal static bool BuiltOn(Rectangle lane, ushort a, ushort b)
    {
        for (short unit = 0; unit < Snapshot.UnitProperties.Length; unit++)
        {
            var p = Snapshot.UnitProperties[unit];
            if (p == null || !Snapshot.CachedActive[unit] || (p.Flags.Get() & TargetFilter.Building) == 0) { continue; }
            var owner = p.Owner.Get();
            if ((owner == a || owner == b) && lane.ContainsPoint(Snapshot.CachedPosition[unit])) { return true; }
        }
        return false;
    }

    /// <summary>
    /// The 4v4 overview: four panes, one per pair of lanes, laid out as the stream camera lays out
    /// its two halves. A pair's pane shows its two lanes from the build area to where the wave
    /// spawns, or only the lane it builds on when its players build together; once both players
    /// have finished the wave it cuts to its side's king (three seconds later when the last of them
    /// leaked), and back at the next build phase. When both pairs of a side show their king, the
    /// side's two panes become one. At the end, each side's king shows in its half, with the game's
    /// victory and defeat banners.
    /// </summary>
    private static class Lanes
    {
        // The pairs: AB and CD on the left (west), top then bottom; EF and GH on the right (east).
        private static readonly (ushort A, ushort B)[] Pairs = { (1, 2), (3, 4), (5, 6), (7, 8) };
        // The king camera of the game's stream camera, from its 2v2 king: its anchor stands this far
        // from the king, this high.
        private static readonly Vector3 FromKing = new(-0.14f, 23.44f, -6.59f);
        // From the build area's foot to the far end of the spawn.
        private const float LaneFoot = 3.5f;
        private const float SpawnTop = 10.5f;
        // How often the panes follow who builds where.
        private const float FollowSeconds = 1f;
        // The wheel zooms every pane (PaneTuning.Zoom); each shows as far toward its king as the
        // camera tool has it.
        private static float ZoomNow => Convert.ToSingle(PaneTuning.Shared.Zoom);

        private sealed class Slot
        {
            public ScreenArea Area;
            public int[] Pairs = Array.Empty<int>();
            public bool King;
            public bool West;
        }

        private static readonly float?[] KingAt = new float?[4];
        private static readonly OverviewPhase Phase = new();
        private static int _wave = -1;
        private static bool _decided;
        // The first layout of an overview started: the pairs already finished show their king at once.
        private static bool _starting;
        private static float _nextFollow;
        private static string _split = "";
        private static List<Slot> _slots = new();

        public static void Begin()
        {
            Phase.Reset(WatchPhase.Fight);
            _decided = false;
            _wave = -1;
            _split = "";
            Array.Clear(KingAt, 0, KingAt.Length);
            _starting = true;
            try { Layout(); }
            finally { _starting = false; }
        }

        public static void End()
        {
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

        public static void Tick()
        {
            if (_decided || Time.unscaledTime < _nextFollow) { return; }
            _nextFollow = Time.unscaledTime + FollowSeconds;
            Layout();
        }

        public static List<(ScreenArea Area, List<ushort> Players, bool King)> Panes()
        {
            var playing = PlayerApi.GetPlayingPlayers().ToList();
            return _slots.Select(slot => (slot.Area, slot.Pairs.SelectMany(i => new[] { Pairs[i].A, Pairs[i].B }).Where(playing.Contains).ToList(), slot.King)).ToList();
        }

        private static void Layout()
        {
            if (_decided) { return; }
            var wave = HudApi.GetWaveNumber();
            var battle = Phase.Battle;
            if (wave != _wave || !battle)
            {
                _wave = wave;
                Array.Clear(KingAt, 0, KingAt.Length);
            }
            if (Phase.ForgetStaleLeaks(wave))
            {
                Array.Clear(KingAt, 0, KingAt.Length);
                foreach (var p in PlayerApi.GetPlayingPlayers()) { Snapshot.PlayerProperties[p].LeakedPercentPerWave.Remove(wave); }
            }
            var king = Enumerable.Range(0, Pairs.Length).Select(i => battle && Finished(i, wave)).ToArray();
            var slots = new List<Slot>();
            foreach (var (west, top, bottom, left) in new[] { (true, 0, 1, 0f), (false, 2, 3, 0.5f) })
            {
                if (king[top] && king[bottom])
                {
                    slots.Add(new Slot { Area = new ScreenArea(left, 0f, 0.5f, 1f), Pairs = new[] { top, bottom }, King = true, West = west });
                    continue;
                }
                slots.Add(new Slot { Area = new ScreenArea(left, 0f, 0.5f, 0.5f), Pairs = new[] { top }, King = king[top], West = west });
                slots.Add(new Slot { Area = new ScreenArea(left, 0.5f, 0.5f, 0.5f), Pairs = new[] { bottom }, King = king[bottom], West = west });
            }
            Place(slots);
        }

        // Splits the screen again when the panes change, then points each.
        private static void Place(List<Slot> slots)
        {
            var split = string.Join(";", slots.Select(s => $"{s.Area.Left},{s.Area.Top},{s.Area.Width},{s.Area.Height}"));
            if (split != _split || !ScreenPanes.Shared.Split)
            {
                _split = split;
                ScreenPanes.Shared.Begin(slots.Select(s => s.Area).ToList(), "overview", narrow: true);
            }
            _slots = slots;
            for (var pane = 0; pane < slots.Count; pane++)
            {
                if (slots[pane].King) { Look(pane, slots[pane].West ? HudSection.LeftKing : HudSection.RightKing); }
                else { Show(pane, slots[pane].Pairs[0]); }
            }
        }

        // Both players of the pair finished the wave, the cut waiting a moment after a leak.
        private static bool Finished(int pair, int wave)
        {
            var (a, b) = Pairs[pair];
            var playing = PlayerApi.GetPlayingPlayers().Where(p => p == a || p == b).ToList();
            if (playing.Count == 0) { return false; }
            var leaked = 0f;
            foreach (var p in playing)
            {
                if (!Snapshot.PlayerProperties[p].LeakedPercentPerWave.TryGetValue(wave, out var percent)) { return false; }
                leaked += percent;
            }
            KingAt[pair] ??= Time.unscaledTime + OverviewPhase.CutAfter(leaked > 0f, _starting);
            return Time.unscaledTime >= KingAt[pair];
        }

        private static void Look(int pane, HudSection side)
        {
            var king = HudApi.GetHudSourceUnit(side);
            if (king < 0) { return; }
            var at = Snapshot.UnitProperties[king].Position.GetMostRecentPosition();
            ScreenPanes.Shared.LookFrom(pane, new Vector3(at.x, 0f, at.z) + FromKing * ZoomNow);
        }

        // The pair's lanes, or the one it builds on together.
        private static void Show(int pane, int pair)
        {
            var (a, b) = Pairs[pair];
            var lanes = new[] { SquareApi.GetRegion("Lane" + a).Area, SquareApi.GetRegion("Lane" + b).Area }.Where(r => r.Width > 0f).ToArray();
            if (lanes.Length == 0) { return; }
            if (lanes.Length == 2 && (Snapshot.PlayerProperties[a].IsDualBuilding.Get() || Snapshot.PlayerProperties[b].IsDualBuilding.Get()))
            {
                var built = lanes.Where(r => BuiltOn(r, a, b)).ToArray();
                if (built.Length == 1) { lanes = built; }
            }
            var tool = PaneTuning.Shared.Of(TopDown.On);
            var toward = Convert.ToSingle(tool.TowardKing);
            ScreenPanes.Shared.Fit(pane, lanes.Min(r => r.BottomLeft.x), lanes.Min(r => r.BottomLeft.z) - LaneFoot - toward,
                lanes.Max(r => r.TopRight.x), lanes.Max(r => r.TopRight.z) + SpawnTop - toward, ZoomNow * Convert.ToSingle(tool.Distance));
        }

        // The end: each side's king in its half, with the game's banners.
        private static void Decide(aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m)
        {
            _decided = true;
            Place(new List<Slot>
            {
                new() { Area = new ScreenArea(0f, 0f, 0.5f, 1f), Pairs = new[] { 0, 1 }, King = true, West = true },
                new() { Area = new ScreenArea(0.5f, 0f, 0.5f, 1f), Pairs = new[] { 2, 3 }, King = true, West = false },
            });
            if (m.postGameResult == PostGameResult.LeftTeamWon || m.postGameResult == PostGameResult.RightTeamWon)
            {
                Results!.Invoke(TheFader(), new object[] { m.postGameResult == PostGameResult.LeftTeamWon });
            }
        }
    }
}
