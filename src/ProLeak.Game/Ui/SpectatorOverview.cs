using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Lobby;
using ProLeak.Core.Drift;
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
    private static readonly MethodInfo? Refresh = GameSurface.Method("overview.refresh");
    private static readonly MethodInfo? Theme = GameSurface.Method("overview.theme");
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

    /// <summary>The overview lays out the game camera now.</summary>
    public static bool Shown => _shown;

    /// <summary>
    /// The overview was chosen; it stays chosen for the next game watched, this session. A game
    /// watched starts in it (<see cref="ViewCycle.Start"/>).
    /// </summary>
    public static bool On { get; private set; }

    /// <summary>The game's camera failed in the overview, which turned off: why.</summary>
    public static event Action<string>? Failed;

    /// <summary>A message for the game's page (JSON): the overview shows or not, its panes, a player's lane under the mouse.</summary>
    public static event Action<bool>? ShownChanged;

    /// <summary>What of the stream camera this game version lacks, or null when it has it all.</summary>
    public static string? Missing() =>
        ApplyLayout == null || Refresh == null || Theme == null || Decided == null || Lifebars == null || Tracking == null || Fader == null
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
        if (!On || HudApi.CurrentView != "game" || !ClientApi.IsSpectator() || Missing() != null) { return; }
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
            Battle!.SetValue(null, HudApi.HudTheme == "day");
            Refresh!.Invoke(null, null);
        }
        var was = _shown;
        _shown = true;
        SeeFar();
        if (!was) { ShownChanged?.Invoke(true); }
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
        }
        GameCamera.StreamKeepLocked = false;
        Cinematic?.SetValue(null, false);
        // Within the player's zoom again, where the camera was when the overview began.
        GameCamera.SetLockedCameraLayout(_cameraWas, splitEnabled: false, _cameraWas, secondaryOnLeft: false, preservePrimaryFullScreen: false,
            animateTransition: false);
        Locked?.SetValue(null, false);
        ShownChanged?.Invoke(false);
    }

    /// <summary>
    /// Each frame: the overview ends once the game is left (its banners with it); the 4v4 overview
    /// follows the game (who built where, who has finished).
    /// </summary>
    public static void Tick()
    {
        if (_shown && _lanes) { Guard(Lanes.Tick); }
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

    // The game's events the stream camera follows, as it subscribes to them itself.
    private static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        HudApi.OnSetHudTheme += theme => Each(() => Theme, theme);
        HudApi.OnSetWaveNumber += _ => Each(() => Refresh);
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
    private static void SeeFar()
    {
        Cinematic?.SetValue(null, true);
        if (GameCamera.DebugMainCameraComponent is { } main) { main.farClipPlane = FarClip; }
        if (GameObject.Find("SplitCamera")?.GetComponent<Camera>() is { } split) { split.farClipPlane = FarClip; }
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
        private static readonly (ushort A, ushort B)[] Pairs = { (1, 2), (5, 6), (3, 4), (7, 8) };
        // The king camera of the game's stream camera, from its 2v2 king: its anchor stands this far
        // from the king, this high.
        private static readonly Vector3 FromKing = new(-0.14f, 23.44f, -6.59f);
        // From the build area's foot to the far end of the spawn.
        private const float LaneFoot = 3.5f;
        private const float SpawnTop = 10.5f;
        // How long after the last of a pair leaked its pane cuts to the king, as the stream camera waits.
        private const float AfterLeak = 3f;
        // How often the panes follow who builds where.
        private const float FollowSeconds = 1f;

        private static readonly float?[] KingAt = new float?[4];
        private static int _wave = -1;
        private static bool _decided;
        private static float _nextFollow;

        public static void Begin()
        {
            _decided = false;
            _wave = -1;
            Array.Clear(KingAt, 0, KingAt.Length);
            var (grid, _) = ScreenSplit.Grid(2, 2);
            ScreenPanes.Shared.Begin(grid!, "overview");
            Layout();
        }

        public static void End()
        {
            if (ScreenPanes.Shared.Holder == "overview") { ScreenPanes.Shared.End(); }
        }

        public static void Event(object? arg)
        {
            if (arg is aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m)
            {
                Decide(m);
                return;
            }
            Layout();
        }

        public static void Tick()
        {
            if (_decided || Time.unscaledTime < _nextFollow) { return; }
            _nextFollow = Time.unscaledTime + FollowSeconds;
            Layout();
        }

        private static void Layout()
        {
            if (_decided) { return; }
            var wave = HudApi.GetWaveNumber();
            var battle = HudApi.HudTheme == "day";
            if (wave != _wave || !battle)
            {
                _wave = wave;
                Array.Clear(KingAt, 0, KingAt.Length);
            }
            for (var pane = 0; pane < Pairs.Length; pane++)
            {
                if (battle && Finished(pane, wave)) { Look(pane, West(pane) ? HudSection.LeftKing : HudSection.RightKing); }
                else { Show(pane); }
            }
        }

        // Both players of the pair finished the wave, the cut waiting a moment after a leak.
        private static bool Finished(int pane, int wave)
        {
            var (a, b) = Pairs[pane];
            var playing = PlayerApi.GetPlayingPlayers().Where(p => p == a || p == b).ToList();
            if (playing.Count == 0) { return false; }
            var leaked = 0f;
            foreach (var p in playing)
            {
                if (!Snapshot.PlayerProperties[p].LeakedPercentPerWave.TryGetValue(wave, out var percent)) { return false; }
                leaked += percent;
            }
            KingAt[pane] ??= Time.unscaledTime + (leaked > 0f ? AfterLeak : 0f);
            return Time.unscaledTime >= KingAt[pane];
        }

        private static bool West(int pane) => Pairs[pane].A <= 4;

        private static void Look(int pane, HudSection side)
        {
            var king = HudApi.GetHudSourceUnit(side);
            if (king < 0) { return; }
            var at = Snapshot.UnitProperties[king].Position.GetMostRecentPosition();
            ScreenPanes.Shared.LookFrom(pane, new Vector3(at.x, 0f, at.z) + FromKing);
        }

        // The pair's lanes, or the one it builds on together.
        private static void Show(int pane)
        {
            var (a, b) = Pairs[pane];
            var lanes = new[] { SquareApi.GetRegion("Lane" + a).Area, SquareApi.GetRegion("Lane" + b).Area }.Where(r => r.Width > 0f).ToArray();
            if (lanes.Length == 0) { return; }
            if (lanes.Length == 2 && (Snapshot.PlayerProperties[a].IsDualBuilding.Get() || Snapshot.PlayerProperties[b].IsDualBuilding.Get()))
            {
                var built = lanes.Where(r => BuiltOn(r, a, b)).ToArray();
                if (built.Length == 1) { lanes = built; }
            }
            ScreenPanes.Shared.Fit(pane, lanes.Min(r => r.BottomLeft.x), lanes.Min(r => r.BottomLeft.z) - LaneFoot,
                lanes.Max(r => r.TopRight.x), lanes.Max(r => r.TopRight.z) + SpawnTop);
        }

        private static bool BuiltOn(Rectangle lane, ushort a, ushort b)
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

        // The end: each side's king in its half, with the game's banners.
        private static void Decide(aag.Natives.Lib.Networking.Messages.PostGameStatsMessage m)
        {
            _decided = true;
            var (halves, _) = ScreenSplit.Grid(2, 1);
            ScreenPanes.Shared.Begin(halves!, "overview");
            Look(0, HudSection.LeftKing);
            Look(1, HudSection.RightKing);
            if (m.postGameResult == PostGameResult.LeftTeamWon || m.postGameResult == PostGameResult.RightTeamWon)
            {
                Results!.Invoke(TheFader(), new object[] { m.postGameResult == PostGameResult.LeftTeamWon });
            }
        }
    }
}
