using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Assets;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Hud;
using Assets.States.Objects;
using ProLeak.Core.Ui;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Primitives;
using ProLeak.Game.LocalServer;
using ProLeak.Game.World;

namespace ProLeak.Game.Ui;

/// <summary>
/// The HUD of a game watched as a spectator (a replay, or a game spectated), in the standard view
/// and in the overview. The page learns whether a game is watched, where its boards go (under the
/// overview's panes, or across the bottom of the screen), each player's send target, sends and
/// king upgrades, the game's waves, and the lanes under the mouse. Space switches the camera
/// between the standard view and the overview; Tab, which shows the game's scoreboard otherwise,
/// asks the page for every lane at once, and in the overview autotab does through each build phase
/// (<c>-autotab</c> turns it off or on). The build grid stays on through the fights, and each
/// lane's leak is marked at its foot (LeakMarks). Main thread.
/// </summary>
internal static class WatchHud
{
    // How often the page follows the game.
    private const float HudSeconds = 0.25f;
    // How long autotab fades the lanes' marks in or out, as the page fades its part.
    private const float FadeSeconds = 0.5f;
    // The waves the game's top bar can show (HudMasthead.BuildWavesBar).
    private const int LastWave = 21;
    private const string Fight = "day";

    private static readonly MethodInfo? WaveTooltip = GameSurface.Method("watch.wave-tooltip");

    private static bool _watching;
    private static readonly KeptGrid Grid = new();
    private static bool _hooked;
    private static bool _wavesSent;
    private static bool _inGame;
    private static readonly HashSet<MethodInfo> Failed = new();
    private static float _next;
    private static string _state = "";
    private static string _layout = "";
    private static string _players = "";
    private static ushort _hover;
    private static bool _hoverAll;
    private static bool _hoverShown;
    // Every lane is shown through autotab: a player under the mouse is marked as a lone one is.
    private static bool _hoverAuto;
    // The mouse is on the hovered player's legion on a board: their fighters' spells show larger.
    private static bool _hoverLegion;
    // Ctrl is held: each fighter shown on the ground shows its types in place of its icon.
    private static bool _types;

    // Whether a fight is on, as the overview tracks it: the HUD's theme alone does not say, as a
    // spectator's comes back to night only through the recorded player's own wave.
    private static readonly ProLeak.Core.Ui.OverviewPhase Phase = new();

    /// <summary>A wave is being fought (from its start to the next build phase).</summary>
    internal static bool Fighting => Phase.Battle;

    /// <summary>
    /// Autotab: every lane shown through each build phase of the overview, as <c>replay_autotab:</c>
    /// says (<see cref="AutotabSetting"/>); set (<c>-autotab</c>), it holds until the next replay starts.
    /// </summary>
    public static bool AutoTab
    {
        get => _autoTab ?? AutotabSetting();
        set => _autoTab = value;
    }

    private static bool? _autoTab;

    /// <summary>Whether autotab is on (<c>replay_autotab:</c>), read each time.</summary>
    public static Func<bool> AutotabSetting { get; set; } = () => true;

    /// <summary>Where the fighters' icons show while autotab shows every lane (<c>replay_autotab_icons:</c>), read each time.</summary>
    public static Func<ProLeak.Core.Recording.AutotabIcons> IconsSetting { get; set; } = () => ProLeak.Core.Recording.AutotabIcons.Alone;

    /// <summary>
    /// The views a replay starts in and each build phase and each fight switch to
    /// (<c>replay_start_view:</c>, <c>replay_build_view:</c>, <c>replay_fight_view:</c>), read at each.
    /// </summary>
    public static Func<(ProLeak.Core.Recording.ReplayStartView Start, ProLeak.Core.Recording.PhaseView Build, ProLeak.Core.Recording.PhaseView Fight)> PhaseViews { get; set; } =
        () => (ProLeak.Core.Recording.ReplayStartView.TopDown, ProLeak.Core.Recording.PhaseView.TopDown, ProLeak.Core.Recording.PhaseView.Overview);

    /// <summary>
    /// The phase a replay plays, from its timeline (null outside a replay, or before its waves are
    /// known): the phase, whether it is the recording's first build phase, and whether a jump is
    /// still landing.
    /// </summary>
    public static Func<(ProLeak.Core.Recording.TimelineMark At, bool First, bool Loading)?> ReplayAt { get; set; } = () => null;

    /// <summary>The view a replay switches to by itself (<c>-autoview</c>).</summary>
    public static readonly ProLeak.Core.Recording.ReplayAutoView AutoView = new(() => PhaseViews());

    /// <summary><c>-autoview</c>: the replay's view switches by itself, or no more; on again, the phase's view now.</summary>
    public static bool ToggleAutoView()
    {
        var at = ReplayAt();
        if (AutoView.Toggle(at?.At, at?.First ?? false) is { } view) { Show(view); }
        return AutoView.On;
    }

    // A build phase is on: from a replay's timeline, else as the overview tracks it.
    private static bool Building => ReplayAt() is { } replay ? !replay.At.Fight : !Phase.Battle;

    // The phase the view last followed in a game watched live: a fight (true) or a build phase.
    private static bool _phaseSeen;

    // A replay: the view its phase asks for (ReplayAutoView). A game watched live: a build phase or
    // a fight started, the view its setting names, unless it is shown already.
    private static void PhaseView()
    {
        if (ReplayAt() is { } replay)
        {
            if (AutoView.Tick(replay.At, replay.First, replay.Loading) is { } wanted) { Show(wanted, fade: true); }
            return;
        }
        if (Phase.Battle == _phaseSeen) { return; }
        _phaseSeen = Phase.Battle;
        var (_, build, fight) = PhaseViews();
        if (ProLeak.Core.Recording.ReplayViews.Camera(_phaseSeen ? fight : build) is { } view) { Show(view, fade: true); }
    }

    // The overview (straight down or not) or the standard view, unless it shows already; with
    // <paramref name="fade"/> (a phase switching it), under a fade across the screen (CameraFade).
    private static void Show((bool Overview, bool TopDown) view, bool fade = false)
    {
        if (SpectatorOverview.On == view.Overview && TopDown.On == view.TopDown) { return; }
        if (fade)
        {
            CameraFade.Run(ScreenArea.Full, () => Guard(() =>
            {
                Show(view);
                ScreenPanes.Shared.Cut();
            }));
            return;
        }
        if (SpectatorOverview.Set(view.Overview) is { } refused)
        {
            Problem?.Invoke("the overview: " + refused);
            return;
        }
        TopDown.Set(view.TopDown && SpectatorOverview.On);
        Changed();
    }

    /// <summary>A replay starts: autotab follows its setting again, and the view switches by itself again.</summary>
    public static void ReplayStarts()
    {
        _autoTab = null;
        AutoView.Start();
    }

    /// <summary>Whether developer mode is on, read each time: the overview then offers its camera tool.</summary>
    public static Func<bool> DevMode { get; set; } = () => false;

    /// <summary>A message for the game's page (JSON).</summary>
    public static event Action<string>? ToUi;

    /// <summary>Something went wrong (or Space could not switch the camera): why.</summary>
    public static event Action<string>? Problem;

    /// <summary>A game is watched as a spectator, its HUD in view.</summary>
    public static bool Watching => _watching;

    private static bool _gameGoesOn;
    private static readonly ProLeak.Core.Ui.GameViews.Span GameSpan = new();

    // The game's debug mode, which the top bar's waves follow, and what the page was last told.
    private static readonly DebugWaves Debug = new();
    private static bool _debugHooked;
    private static bool _debugShown;
    private static bool _lockShown;
    private static float _rateShown;
    private static bool _debugSent;
    private static bool _controlsShown;
    // The -wave of a wave clicked during a fight, asked for as the next build phase begins and sent
    // on the next frame.
    private static string? _waveAsked;

    /// <summary>
    /// Each frame: follows the game watched, and the keys the watching HUD takes. Nothing of the
    /// game is read until <paramref name="started"/> (its UI bound): reading its HUD earlier runs
    /// static constructors that need what the game has not loaded yet, and breaks them for good.
    /// </summary>
    public static void Tick(bool started)
    {
        if (!started) { return; }
        Guard(FollowDebug);
        var inGame = HudApi.CurrentView == "game";
        if (inGame != _inGame)
        {
            _inGame = inGame;
            _wavesSent = false;
            // The game is left: its waves, and the plugins' texts on them, go with it.
            if (!inGame) { Send(new Dictionary<string, object?> { ["op"] = "overview.waves", ["id"] = "core/overview", ["waves"] = new List<object?>() }); }
        }
        // A menu over the game (Escape, the options) keeps the marks; leaving the game takes them,
        // and the plugins' king bars, top bar buttons and hidden HUD parts with them.
        var gameGoesOn = GameSpan.Frame(HudApi.CurrentView);
        Guard(() => GroundMarks.Tick(gameGoesOn));
        Guard(GroundLines.Tick);
        Guard(SendIcons.TickHidden);
        Guard(ContinuousPlay.Tick);
        Guard(SellPrices.Tick);
        Guard(LegionChange.Tick);
        Guard(BarPicker.Tick);
        Guard(SandboxRefunds.Tick);
        if (gameGoesOn != _gameGoesOn)
        {
            _gameGoesOn = gameGoesOn;
            if (!gameGoesOn)
            {
                Send(new Dictionary<string, object?> { ["op"] = "hud.left", ["id"] = "core/hud" });
                // The page forgot debug mode and the hidden parts with the game: it hears debug mode
                // again on the next frame.
                _debugSent = false;
                SendIcons.Hidden.Clear();
                ContinuousPlay.Forget();
                Guard(LegionChange.Forget);
                BarPicker.Forget();
                SandboxRefunds.Forget();
            }
        }
        if (inGame) { Guard(Waves); }
        Guard(() => WaveBar.Tick(gameGoesOn, Debug.On));
        var watching = inGame && ClientApi.IsSpectator();
        if (watching != _watching)
        {
            if (watching) { Begin(); }
            else { End(); }
        }
        if (_watching) { Guard(Follow); }
    }

    // The game's debug mode, from the texts the server sends: the page's waves set and start a wave
    // while it is on, and show the wave locked. Its buttons show the lock, and its slider the game's
    // speed (Snapshot.RefreshRate, which the game's own debug plus and minus step from). The first
    // frame tells the page too, so
    // the game's log shows the page heard from ProLeak even while debug mode stays off.
    private static void FollowDebug()
    {
        if (!_debugHooked)
        {
            _debugHooked = true;
            HudApi.OnDisplayGameText += (header, content, _, _) => Debug.Heard(header, content);
            SpectatorChat.Written += Debug.Wrote;
            HudApi.OnSetWaveTimerEndTick += (_, _) => _waveAsked ??= Debug.BuildTimer(WatchPhase.Fight);
        }
        Debug.Viewed(HudApi.CurrentView);
        Debug.Fight(WatchPhase.Fight);
        if (_waveAsked is { } asked)
        {
            _waveAsked = null;
            Guard(() => HudApi.SendInGameChatMessage(asked));
        }
        var controls = Controls;
        var on = Debug.On && controls;
        var rate = on ? Snapshot.RefreshRate : 0f;
        if (_debugSent && on == _debugShown && Debug.Locked == _lockShown && rate == _rateShown && controls == _controlsShown) { return; }
        _debugSent = true;
        _debugShown = on;
        _lockShown = Debug.Locked;
        _rateShown = rate;
        _controlsShown = controls;
        Send(new Dictionary<string, object?>
        {
            ["op"] = "waves.debug", ["id"] = "core/waves", ["on"] = on, ["locked"] = Debug.Locked, ["rate"] = rate,
            ["rates"] = DebugWaves.Rates.Cast<object?>().ToList(), ["controls"] = controls,
        });
    }

    /// <summary>The debug_controls setting: off, the game played keeps the game's own debug links.</summary>
    public static Func<bool> DebugControls { get; set; } = () => true;

    // ProLeak's debug controls show in debug mode unless the setting turns them off. A plugin's mode
    // keeps them whatever the setting.
    private static bool Controls => DebugControls() || LocalHost.PluginMode;

    /// <summary>The game played is in debug mode.</summary>
    public static bool DebugMode => Debug.On;

    /// <summary>The game played is in debug mode, with ProLeak's debug controls.</summary>
    public static bool DebugShown => Debug.On && Controls;

    /// <summary>
    /// A click on wave <paramref name="wave"/> of the top bar while debug mode is on: the game goes
    /// to it (<c>-wave</c>), or starts it if it is the current one (<c>-start</c>), as the game's own
    /// debug buttons send their commands. During a fight the lanes are cleared (<c>-clear</c>) and
    /// the wave is asked for as the next build phase begins, the game showing it from the click on
    /// (<see cref="WaveNumberPrefix"/>). Nothing while debug mode is off.
    /// </summary>
    public static void DebugWave(int wave)
    {
        if (!Controls) { return; }
        foreach (var line in Debug.Commands(wave, HudApi.GetWaveNumber(), WatchPhase.Fight))
        {
            Guard(() => HudApi.SendInGameChatMessage(line));
        }
        if (Debug.Pending is { } pending && pending != HudApi.GetWaveNumber()) { Guard(() => HudApi.SetWaveNumber(pending)); }
    }

    // HudApi.SetWaveNumber: a wave clicked during a fight shows until the server sets it.
    [PatchBody]
    private static void WaveNumberPrefix(System.Reflection.MethodBase __originalMethod, ref int n)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try { n = Debug.Shown(n); }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    /// <summary>A right click on a wave of the top bar while debug mode is on: the wave locks or unlocks (<c>-lockwave</c>).</summary>
    public static void DebugLock()
    {
        if (Controls && Debug.Lock() is { } line) { Guard(() => HudApi.SendInGameChatMessage(line)); }
    }

    /// <summary>The Sandbox's button <paramref name="name"/> pressed while debug mode is on: its command goes to the server.</summary>
    public static void DebugCommand(string? name)
    {
        if (Controls && Debug.Command(name) is { } line) { Guard(() => HudApi.SendInGameChatMessage(line)); }
    }

    /// <summary>The Sandbox's speed slider let go on <paramref name="rate"/> while debug mode is on: the game goes at that speed (<c>-playback</c>).</summary>
    public static void DebugRate(float rate)
    {
        if (Controls && Debug.Rate(rate) is { } line) { Guard(() => HudApi.SendInGameChatMessage(line)); }
    }

    // A frame of the game watched: the marks on its ground, the build grid, and the page every so often.
    private static void Follow()
    {
        // One notch a turn of the wheel, whatever size the system gives it.
        // The camera tool reads the zoom at once.
        if (SpectatorOverview.Shown && Input.mouseScrollDelta.y != 0f)
        {
            SpectatorOverview.Zoom(Mathf.Sign(Input.mouseScrollDelta.y));
            Guard(State);
        }
        Guard(LeakMarks.Tick);
        Guard(GroundCards.Tick);
        Guard(GroundSwords.Tick);
        Guard(LaneNight.Tick);
        Guard(SendIcons.Tick);
        Guard(WatchHides.Tick);
        Guard(FighterBars.Tick);
        Guard(FighterBodies.Tick);
        Guard(ScoreboardRebuild.Tick);
        // Ctrl let go (its press goes through the game's input, which leaves it out in menus and the chat).
        if (_types && !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) { Types(false); }
        Guard(PaneFloats.Overlays);
        Guard(GroundOverlay.Tick);
        Guard(GoIfDue);
        Guard(PhaseView);
        if (Grid.Take()) { Guard(() => EnvironmentApi.EnableGridOverlay(enabled: true)); }
        if (Time.unscaledTime < _next) { return; }
        _next = Time.unscaledTime + HudSeconds;
        Guard(Publish);
    }

    /// <summary>The overview turned on or off: the page lays out its boards again now.</summary>
    public static void Changed()
    {
        _layout = "";
        _state = "";
        if (_watching) { Guard(Publish); }
    }

    /// <summary>The mouse to a point of the screen (fractions from its bottom left), while watching.</summary>
    public static void PutMouse(double x, double y)
    {
        if (!_watching) { return; }
        Guard(() => CursorWarp.To(x, y));
    }

    /// <summary>
    /// A click on a player's line: the standard view (never looking straight down), panned where the
    /// game's camera bookmark for that player points.
    /// </summary>
    public static void Go(int player)
    {
        if (!_watching || player < 1 || player > 8) { return; }
        Guard(() =>
        {
            var leaving = SpectatorOverview.On;
            var (overview, topDown) = ProLeak.Core.Ui.ViewCycle.Standard;
            if (leaving && SpectatorOverview.Set(overview) is { } refused)
            {
                Problem?.Invoke("the overview: " + refused);
                return;
            }
            // The game points its camera for its own slanted view: the standard view never looks straight down.
            TopDown.Set(topDown);
            // Leaving the overview lays the game camera out again over the next frames: the camera
            // goes once that is done.
            _going = Convert.ToUInt16(player);
            _goAt = Time.frameCount + (leaving ? GoAfterFrames : 0);
            GoIfDue();
            Changed();
        });
    }

    // Frames the camera waits after the overview ends before it goes to a player.
    private const int GoAfterFrames = 3;
    private static ushort _going;
    private static int _goAt;

    private static void GoIfDue()
    {
        if (_going == 0 || Time.frameCount < _goAt) { return; }
        var owner = _going;
        _going = 0;
        // The game asks its server where a camera bookmark points; a recording plays without one.
        var point = Bookmark(owner);
        if (point != Point.Zero) { CameraApi.FocusCameraOnPoint(point, GameCamera.CameraPosition.y, BookmarkPan); }
    }

    // How long the camera pans to a bookmark, as the game pans to the point its server sends.
    private const float BookmarkPan = 0.2f;
    // Just after a wave starts the fighters are not out yet: a bookmark points at the lane.
    private const long FightersOut = 2000;
    private static long _fightFrom;

    /// <summary>When the fight playing started, in the game's milliseconds (its "day" theme).</summary>
    internal static long FightFrom => _fightFrom;

    /// <summary>
    /// Where the game's server points a player's camera bookmark: the centre of the player's
    /// fighters (in the build phase, the fighters on their lane, each where the lane shows it:
    /// <see cref="LaneFocus"/>; in a fight, the units fighting); without any, the lane in the build
    /// phase or just after a wave starts, else their side's gate.
    /// </summary>
    internal static Point Bookmark(ushort owner)
    {
        var fight = WatchPhase.Fight;
        if (!fight)
        {
            var lane = World.BuildRegions.AreaOf(owner);
            var places = PlannedBuilds.For(owner, HudApi.GetWaveNumber()) is { } plan
                ? plan.Select(f => (f.X, f.Y))
                : Scoreboard.GetGridData(owner).Keys.Select(c => LaneFocus.Cell(c.x, c.y));
            return LaneFocus.Middle(lane.BottomLeft.x, lane.BottomLeft.z, places) is { } middle ? new Point(middle.X, middle.Z) : lane.Center;
        }
        var fighters = GameWorld.LiveUnits().Where(u =>
        {
            var p = Snapshot.UnitProperties[u];
            if (p.Owner.Get() != owner) { return false; }
            if (fight && (p.Flags.Get() & TargetFilter.Building) != 0) { return false; }
            return MapApi.Get("units", p.UnitType.Get(), "unitclass") == "ai_fighter";
        }).ToList();
        if (fighters.Count > 0) { return Extensions.GetCenterOfMass(fighters); }
        if (Snapshot.CurrentTime - _fightFrom <= FightersOut) { return World.BuildRegions.AreaOf(owner).Center; }
        return SquareApi.GetRegion(PlayerApi.IsPlayerAlly(owner, 1) ? "LCorridorTop" : "RCorridorTop").Area.Center;
    }

    /// <summary>
    /// The page has the mouse over something a click acts on (the timeline's line): the game's
    /// pointing cursor (the one it shows over a unit), then its standard one again.
    /// </summary>
    public static void ShowPointer(bool on)
    {
        if (on == _pointing) { return; }
        _pointing = on;
        Guard(() => Assets.Features.Hud.MouseCursor.Set(on ? PointingCursor : StandardCursor));
    }

    private static bool _pointing;
    private const string PointingCursor = "UI/Sprites/ExcitedCursor";
    private const string StandardCursor = "UI/Sprites/StandardCursor";

    /// <summary>
    /// The one player whose name the mouse rests on, or 0: none, or every lane asked for by Tab.
    /// While autotab shows every lane, the player under the mouse is still the one.
    /// </summary>
    internal static int HoveredOne => _hoverAll && !_hoverAuto ? 0 : _hover;

    /// <summary>Whether every lane is asked for (Tab, or autotab) while watching.</summary>
    internal static bool EveryLaneAsked => _watching && _hoverAll;

    /// <summary>The player whose name the mouse rests on (0: none), Tab or not.</summary>
    internal static int MouseOn => _hover;

    /// <summary>The players whose lanes show their marks (fighters, name cards, sends): every one, the one under the mouse, or none.</summary>
    internal static IReadOnlyList<ushort> Asked() =>
        !_watching ? Array.Empty<ushort>() : _hoverAll ? PlayerApi.GetPlayingPlayers().ToList() : _hover > 0 ? new List<ushort> { _hover } : new List<ushort>();

    /// <summary>
    /// The mouse rests on a player's name (0: on none), or every lane is asked for, by autotab
    /// (<paramref name="auto"/>) or Tab; autotab fades the lanes' marks "in" or "out", and Tab or the
    /// mouse shows them at once. With <paramref name="legion"/>, the mouse is on that player's
    /// legion: the spells on their fighters show larger.
    /// </summary>
    public static void Hover(int player, bool all, string fade = "", bool auto = false, bool legion = false)
    {
        _hover = Convert.ToUInt16(player >= 1 && player <= 8 ? player : 0);
        _hoverAll = all;
        _hoverAuto = all && auto;
        _hoverLegion = legion && _hover > 0;
        if (!_watching) { return; }
        // The fade first: marks drawn now start at its opacity.
        Guard(() =>
        {
            foreach (var owner in Faded)
            {
                if (fade == "in") { GroundOverlay.Fade(owner, 0f, 1f, FadeSeconds); }
                else if (fade == "out") { GroundOverlay.Fade(owner, GroundOverlay.Opacity(owner), 0f, FadeSeconds); }
                else { GroundOverlay.Fade(owner, 1f, 1f, 0f); }
            }
        });
        Guard(SendHover);
    }

    private static void Begin()
    {
        _watching = true;
        // The page forgets the waves when a watched game ends: they go again.
        _wavesSent = false;
        Grid.Begin();
        _state = _layout = _players = "";
        _next = 0f;
        Hook();
        Phase.Reset(WatchPhase.Fight);
        // The phase a game is watched from never switches the view: only one starting while it plays.
        _phaseSeen = Phase.Battle;
        Guard(LeakMarks.Begin);
        // A game watched starts in the overview (ViewCycle.Start) until Space or -standard leaves it.
        if (SpectatorOverview.On && !SpectatorOverview.Shown) { Guard(() => SpectatorOverview.Begin()); }
    }

    private static void End()
    {
        _watching = false;
        PaneTuning.Shared.GameOver();
        _hover = 0;
        _hoverAll = false;
        _hoverShown = false;
        _types = false;
        _going = 0;
        ShowPointer(false);
        LeakMarks.End();
        GroundCards.End();
        GroundSwords.End();
        LaneNight.End();
        SendIcons.End();
        WatchHides.End();
        GroundOverlay.Set(Fighters, new List<object?>());
        FighterBars.End();
        FighterBodies.Hide(Enumerable.Empty<short>());
        ScoreboardRebuild.End();
        GroundOverlay.Set(Fighters, new List<object?>());
        GroundOverlay.Set(Sends, new List<object?>());
        Send(new Dictionary<string, object?> { ["op"] = "overview.shown", ["id"] = "core/overview", ["shown"] = false, ["watching"] = false });
        _state = "";
    }

    private static void Publish()
    {
        State();
        Layout();
        Players();
        if (_hoverAll || _hover > 0 || _hoverShown) { SendHover(); }
    }

    // The game's own events that turn the grid off or build it again: it comes back on.
    private static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        EnvironmentApi.OnEnableGridOverlay += enabled => Grid.Turned(enabled, _watching);
        LevelData.OnFloorplansDoneLoading += Grid.Rebuilt;
        Snapshot.OnReset += Grid.Rebuilt;
        BindKeys();
        PaneFloats.Hook();
        HudApi.OnSetHudTheme += theme =>
        {
            if (theme == Fight) { _fightFrom = Snapshot.CurrentTime; }
            Phase.Theme(theme);
        };
        EnvironmentApi.OnSetLightingTheme += Phase.Theme;
        HudApi.OnSetWaveNumber += _ => Phase.Wave();
    }

    private static void State()
    {
        var json = Json(new Dictionary<string, object?>
        {
            ["op"] = "overview.shown", ["id"] = "core/overview", ["shown"] = SpectatorOverview.Shown, ["watching"] = true,
            ["build"] = Building, ["autotab"] = AutoTab,
            // Developer mode's camera tool, once -cameras asked for it this game, while the overview's lane panes show.
            ["cameras"] = PaneTuning.Shared.Shown(DevMode(), SpectatorOverview.Tunable)
                ? new Dictionary<string, object?>
                {
                    ["view"] = SpectatorOverview.TuningView, ["knobs"] = PaneTuning.Shared.Listed(SpectatorOverview.TuningView),
                    ["stretch"] = PaneTuning.Shared.Of(SpectatorOverview.TuningView).Stretch.ToString("0.00", CultureInfo.InvariantCulture),
                }
                : null,
        });
        if (json == _state) { return; }
        _state = json;
        ToUi?.Invoke(json);
    }

    // The boards' places: one under each pane of the overview, or one for the whole game across
    // the bottom of the screen in the standard view.
    private static void Layout()
    {
        var panes = SpectatorOverview.Shown ? SpectatorOverview.Panes()
            : new List<object?> { Pane(ScreenArea.Full, PlayerApi.GetPlayingPlayers(), king: false) };
        var json = Json(new Dictionary<string, object?>
        {
            ["op"] = "overview.layout", ["id"] = "core/overview", ["panes"] = panes, ["standard"] = !SpectatorOverview.Shown,
        });
        if (json == _layout) { return; }
        _layout = json;
        ToUi?.Invoke(json);
    }

    /// <summary>A pane as the page lays out its board: its area, its players as their lanes stand from left to right, and whether it shows a king.</summary>
    public static Dictionary<string, object?> Pane(ScreenArea area, IEnumerable<ushort> players, bool king) => new()
    {
        ["area"] = area.ToList(), ["players"] = LeftToRight(players).Select<ushort, object?>(p => Convert.ToInt32(p)).ToList(), ["king"] = king,
    };

    /// <summary>Players in the order their lanes stand on the map, from left to right.</summary>
    public static IEnumerable<ushort> LeftToRight(IEnumerable<ushort> players) =>
        players.OrderBy(p => SquareApi.GetRegion("Lane" + p).Area.Center.x).ThenBy(p => p);

    // How many of each kind of fighter stand on a player's lane, in the order of their roll, each
    // upgrade after the fighter it comes from (LaneCounts), each with its icon as it shows now.
    private static List<object?> LaneFighters(ushort player)
    {
        var rolls = (Snapshot.PlayerProperties[player].Rolls.Get() ?? Enumerable.Empty<string>())
            .Select(r => (r, HudPictures.Path(MapApi.Get("units", r, "iconpath").Value ?? ""))).ToList();
        var towers = Scoreboard.GetGridData(player).Values.Where(g => !string.IsNullOrEmpty(g.UnitType) && !string.IsNullOrEmpty(g.Image))
            .OrderBy(g => g.PlacedAt).Select(g => (g.UnitType, HudPictures.Path(g.Image))).ToList();
        return LaneCounts.Of(rolls, towers, UpgradesTo).Select<LaneCount, object?>(c => new Dictionary<string, object?>
        {
            ["icon"] = c.Icon, ["count"] = c.Count, ["first"] = c.First,
        }).ToList();
    }

    private static readonly Dictionary<string, IReadOnlyList<string>> Upgrades = new(StringComparer.Ordinal);

    private static IReadOnlyList<string> UpgradesTo(string type)
    {
        if (Upgrades.TryGetValue(type, out var known)) { return known; }
        var list = MapApi.Get("units", type, "upgradesto").ToStringList()?.Where(t => !string.IsNullOrEmpty(t)).ToList() ?? new List<string>();
        Upgrades[type] = list;
        return list;
    }

    // Each player's send target and attacker, how they send (save, or automatically for income or
    // for power), their sends and king upgrades of the wave, the mythium sent to them each wave,
    // and their rating at the game's start as the loading screen showed it.
    private static void Players()
    {
        var playing = PlayerApi.GetPlayingPlayers().ToList();
        var wave = HudApi.GetWaveNumber();
        var fight = WatchPhase.Fight;
        var defenders = playing.ToDictionary(p => p, Defender);
        // Every unit of the game, by its owner, for the spells it carries.
        var units = GameWorld.LiveUnits().ToLookup(u => Snapshot.UnitProperties[u].Owner.Get());
        var players = new List<object?>();
        foreach (var p in playing)
        {
            var defender = defenders[p];
            var attacker = playing.FirstOrDefault(q => q != p && defenders[q] == p);
            players.Add(new Dictionary<string, object?>
            {
                ["player"] = Convert.ToInt32(p), ["name"] = StyledName.Plain(Scoreboard.GetName(p)), ["color"] = "#" + Snapshot.PlayerProperties[p].Color.Hex,
                ["recommended"] = Recommended(p),
                ["legion"] = Snapshot.PlayerProperties[p].Image.Get(),
                ["spells"] = Spells(p, units),
                ["rating"] = GroundCards.Sticker(p)?.rating ?? 0, ["showRanks"] = GroundCards.Sticker(p)?.showRanks ?? true,
                ["rankIcon"] = ProLeak.Core.Ui.SimpleRanks.Icon(GroundCards.Sticker(p)?.rating ?? 0) is { } rank ? "hud/img/" + rank : null,
                ["defender"] = Convert.ToInt32(defender), ["attacker"] = Convert.ToInt32(attacker),
                ["decision"] = Convert.ToInt32(HudAutosend.GetPlayerSendDecision(p)),
                ["mercenaries"] = Mercenaries(p, defender, wave, fight), ["king"] = KingUpgrades(p, defender, wave, fight),
                ["lane"] = LaneFighters(p),
                ["queuedWorkers"] = p < UnitPurchasingQueues.AlliedWorkerQueueCounts.Length && UnitPurchasingQueues.AlliedWorkerQueueCounts[p] is { } workers ? workers.Values.Sum() : 0,
                // Only the waves reached: a replay knows a wave's sends from its build phase on.
                ["received"] = Snapshot.PlayerProperties[p].MythiumReceivedPerWave.Where(kv => kv.Key < wave || (kv.Key == wave && fight))
                    .ToDictionary<KeyValuePair<int, int>, string, object?>(kv => kv.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), kv => kv.Value),
            });
        }
        // The sudden deaths so far: each plays wave 21 again, a wave 21 more on the top bar.
        var json = Json(new Dictionary<string, object?>
        {
            ["op"] = "overview.players", ["id"] = "core/overview", ["players"] = players, ["suddenDeath"] = Snapshot.SuddenDeathCount,
        });
        if (json == _players) { return; }
        _players = json;
        ToUi?.Invoke(json);
    }

    /// <summary>The map's legion spells that go on a fighter (the data catalog's), set as ProLeak starts.</summary>
    public static Func<IReadOnlyList<FighterSpell>> FighterSpells { get; set; } = () => Array.Empty<FighterSpell>();

    // Every legion spell a player has, as icon paths: those they chose so far, in order (a pick
    // made again keeps its place in the same timeline), then those a special mode gave them, which
    // their towers carry until placed and the fighter keeps once placed (LegionSpells). The game's
    // own board shows only the last pick.
    private static List<object?> Spells(ushort player, ILookup<ushort, short> units)
    {
        var chosen = Snapshot.PlayerProperties[player].PowerupSelected;
        var now = Snapshot.RenderTime;
        var picked = new List<string>();
        for (var i = 0; i < chosen.Keys.Count; i++)
        {
            if (chosen.Keys[i] <= now && !string.IsNullOrEmpty(chosen.Values[i])) { picked.Add(chosen.Values[i]); }
        }
        var spells = new List<object?>();
        foreach (var spell in LegionSpells.Of(picked, units[player].Select(Carries), FighterSpells()))
        {
            var icon = SpellIcon(spell);
            if (icon.Length > 0 && !spells.Contains(icon)) { spells.Add(icon); }
        }
        return spells;
    }

    /// <summary>A unit's abilities and buffs, as the legion spells it carries read them.</summary>
    internal static (IReadOnlyCollection<string> Abilities, IReadOnlyCollection<string> Buffs) Carries(short unit)
    {
        var p = Snapshot.UnitProperties[unit];
        return (p.ExtraAbilities.Get()?.ToList() ?? new List<string>(), p.Buffs.UniqueBuffTypes.ToList());
    }

    /// <summary>A legion spell's icon path, or empty for one the map does not know.</summary>
    internal static string SpellIcon(string spell)
    {
        string icon = MapApi.Get("powerups", spell, "iconpath");
        return icon ?? "";
    }

    // The value the game recommends a player for the next wave, as its thresholds (HudRecommendedValue).
    private static Dictionary<string, object?>? Recommended(ushort player)
    {
        var next = HudApi.GetNextWaveNumber();
        if (next < 1) { return null; }
        var recommended = Snapshot.PlayerProperties[player].GetRecommendedValue(next);
        var t = WaveInfo.GetWaveInfo(next).GetRecommendedValueThresholds(player, recommended);
        return new Dictionary<string, object?> { ["yellowMin"] = t.yellowMin, ["greenMin"] = t.greenMin, ["greenMax"] = t.greenMax, ["yellowMax"] = t.yellowMax };
    }

    // The player whose lane a player sends to, with the game's own fallback while the game has not said.
    internal static ushort Defender(ushort player)
    {
        var defender = Snapshot.PlayerProperties[player].DefenderPlayer.Get();
        return defender == ushort.MaxValue ? Extensions.GetFallbackDefenderPlayer(player) : defender;
    }

    // What the target lane receives for the wave, as the game files it: in a replay, from the
    // start of the build phase (the recording's sends of the wave, sent ahead); shown faded, as the
    // game shows a queued send, until the wave starts. Without it, as the game's teammates block
    // lists them: the sends shown for the wave, then those still queued.
    private static List<object?> Mercenaries(ushort player, ushort defender, int wave, bool fight)
    {
        var list = new List<object?>();
        if (defender <= 8 && Snapshot.PlayerProperties[defender].MercenariesReceivedPerWave.TryGetValue(wave, out var received))
        {
            foreach (var g in received.GroupBy(t => t)) { list.Add(Icon(CosmeticInfo.GetCosmeticInfo(g.Key).Icon, g.Count(), queued: !fight)); }
            return list;
        }
        foreach (var box in Scoreboard.GetBottomBoxData(player).Values) { list.Add(Icon(box.Image, box.Amount, queued: false)); }
        if (player < UnitPurchasingQueues.AlliedMercenaryQueueCounts.Length && UnitPurchasingQueues.AlliedMercenaryQueueCounts[player] is { } queued)
        {
            foreach (var kv in queued) { list.Add(Icon(MapApi.Get("units", kv.Key, "iconpath"), kv.Value, queued: true)); }
        }
        return list;
    }

    // The king upgrades a player bought for the wave, from what the target lane receives as for
    // the sends; without it, those still queued.
    private static List<object?> KingUpgrades(ushort player, ushort defender, int wave, bool fight)
    {
        var list = new List<object?>();
        if (defender <= 8 && Snapshot.PlayerProperties[defender].OpponentKingUpgradesPerWave.TryGetValue(wave, out var bought))
        {
            foreach (var g in bought.GroupBy(t => t)) { list.Add(Icon(MapApi.Get("researches", g.Key, "iconpath"), g.Count(), queued: !fight)); }
            return list;
        }
        if (player < UnitPurchasingQueues.AlliedResearchQueueCounts.Length && UnitPurchasingQueues.AlliedResearchQueueCounts[player] is { } queued)
        {
            foreach (var kv in queued) { list.Add(Icon(MapApi.Get("researches", kv.Key, "iconpath"), kv.Value, queued: true)); }
        }
        return list;
    }

    private static Dictionary<string, object?> Icon(string image, int amount, bool queued) =>
        new() { ["image"] = image, ["amount"] = amount, ["queued"] = queued };

    // The game's waves, as its top bar shows them, once a game: each one's icon, tooltip and types. The
    // game reads them from the map once it has loaded; asked before, it would keep empty ones.
    private static void Waves()
    {
        if (_wavesSent || !aag.GameData.Reader.ReaderApi.Loaded || HudApi.GetWaveNumber() < 1) { return; }
        var waves = new List<object?>();
        for (var i = 1; i <= LastWave; i++)
        {
            var info = WaveInfo.GetWaveInfo(i);
            if (info == null || string.IsNullOrEmpty(info.Icon)) { continue; }
            var tooltip = WaveTooltip?.Invoke(null, new object[] { i }) is string text ? StyledText.Create(text).ToString() : "";
            waves.Add(new Dictionary<string, object?>
            {
                ["waveNumber"] = info.WaveNumber, ["icon"] = info.Icon, ["tooltipText"] = tooltip, ["types"] = WaveBar.Types(info),
            });
        }
        if (waves.Count == 0) { return; }
        _wavesSent = true;
        Send(new Dictionary<string, object?> { ["op"] = "overview.waves", ["id"] = "core/overview", ["waves"] = waves });
    }

    private const string Fighters = "fighters";
    private const string Sends = "sends";
    // The marks autotab fades with the lanes (the name cards stay, each changing its look).
    private static readonly string[] Faded = { Fighters, Sends };

    // The lanes asked for: their fighters on the ground (GroundOverlay), and with every lane asked
    // for (Tab, or autotab), the game's bars hidden over each fighter whose icon shows (FighterBars)
    // and each lane's sends and king upgrades of the wave under it (the boards show them beside
    // each line too).
    // Ctrl held shows each fighter's types against the wave in place of its icon (TypeMarks).
    // While autotab shows every lane, the icons lie where replay_autotab_icons says: over the units,
    // alone (the units and what they carry hidden: FighterBodies), or on the ground under the units.
    private static void SendHover()
    {
        var players = Asked();
        var placed = _hoverAuto ? IconsSetting() : ProLeak.Core.Recording.AutotabIcons.Over;
        var ground = placed == ProLeak.Core.Recording.AutotabIcons.Ground;
        GroundOverlay.Set(Fighters, players.SelectMany(p => OverviewHover.Fighters(p, bars: _hoverAll, _types, grown: _hoverLegion && p == _hover, ground: ground)).ToList());
        GroundOverlay.Set(Sends, _hoverAll ? SendRows(players) : new List<object?>());
        FighterBodies.Hide(placed == ProLeak.Core.Recording.AutotabIcons.Alone ? players.SelectMany(OverviewHover.Units) : Enumerable.Empty<short>());
        _hoverShown = players.Count > 0;
    }

    private static void Types(bool held)
    {
        if (held == _types) { return; }
        _types = held;
        Guard(SendHover);
    }

    // Under the lane each asked player builds in (BuildRegions): what its players send to their
    // targets and the king upgrades they bought, for the wave, as one row. Past the cards of a pair
    // building together: what the pair receives, as one row.
    private static List<object?> SendRows(IReadOnlyList<ushort> players)
    {
        var wave = HudApi.GetWaveNumber();
        var fight = WatchPhase.Fight;
        var rows = new List<object?>();
        foreach (var lane in players.Select(World.BuildRegions.RegionOf).Distinct())
        {
            var area = SquareApi.GetRegion(lane).Area;
            if (area.Width <= 0f) { continue; }
            var members = PlayerApi.GetPlayingPlayers().Where(p => World.BuildRegions.RegionOf(p) == lane).ToList();
            var sent = LaneRows.Merge(members.SelectMany(p => Mercenaries(p, Defender(p), wave, fight).Concat(KingUpgrades(p, Defender(p), wave, fight))));
            if (sent.Count > 0)
            {
                var (near, far) = LaneRows.Sends(area.BottomLeft.z);
                rows.Add(GroundOverlay.Item("sends", area.BottomLeft.x, near, area.TopRight.x, far, new Dictionary<string, object?> { ["icons"] = sent }));
            }
            var received = members.Count > 1 || members.Any(p => World.BuildRegions.Partner(p) != null)
                ? LaneRows.Merge(members.SelectMany(p => Received(p, wave, fight)))
                : new List<object?>();
            if (received.Count > 0)
            {
                var (near, far) = LaneRows.Received(area.TopRight.z);
                rows.Add(GroundOverlay.Item("sends", area.BottomLeft.x, near, area.TopRight.x, far, new Dictionary<string, object?> { ["icons"] = received }));
            }
        }
        return rows;
    }

    // What a player receives for the wave: as the game files it once known, else what their
    // attackers show sent and queued.
    private static IEnumerable<object?> Received(ushort player, int wave, bool fight)
    {
        if (Snapshot.PlayerProperties[player].MercenariesReceivedPerWave.ContainsKey(wave)) { return Mercenaries(player, player, wave, fight); }
        return PlayerApi.GetPlayingPlayers().Where(s => s != player && Defender(s) == player).SelectMany(s => Mercenaries(s, player, wave, fight));
    }

    // Space, Tab, Q and Ctrl, through the game's own input, which leaves out its keys while a menu,
    // the chat or a popup is open.
    private static void BindKeys()
    {
        InputApi.BindHardcodedKey(KeyCode.Space, InputPressedType.Down, InputType.DisabledIfMenuOrChat, () =>
        {
            if (!_watching) { return; }
            Guard(() =>
            {
                // Standard, overview, overview straight down, standard again.
                var (overview, topDown) = ProLeak.Core.Ui.ViewCycle.Next(SpectatorOverview.On, TopDown.On);
                if (SpectatorOverview.Set(overview) is { } refused) { Problem?.Invoke("the overview: " + refused); }
                TopDown.Set(topDown && SpectatorOverview.On);
                Changed();
            });
        });
        InputApi.BindHardcodedKey(KeyCode.Tab, InputPressedType.Down, InputType.DisabledIfMenuOrChat, () =>
        {
            if (_watching) { Send(new Dictionary<string, object?> { ["op"] = "overview.key", ["id"] = "core/overview", ["key"] = "tab" }); }
        });
        // Q: the boards' leak totals in place of their resources, and back.
        InputApi.BindHardcodedKey(KeyCode.Q, InputPressedType.Down, InputType.DisabledIfMenuOrChat, () =>
        {
            if (_watching) { Send(new Dictionary<string, object?> { ["op"] = "overview.key", ["id"] = "core/overview", ["key"] = "q" }); }
        });
        // Ctrl held: the fighters on the ground show their types (let go in Follow).
        foreach (var ctrl in new[] { KeyCode.LeftControl, KeyCode.RightControl })
        {
            InputApi.BindHardcodedKey(ctrl, InputPressedType.Down, InputType.DisabledIfMenuOrChat, () =>
            {
                if (_watching) { Types(true); }
            });
        }
        // Let go whatever is open, so a Tab held never stays held.
        InputApi.BindHardcodedKey(KeyCode.Tab, InputPressedType.Up, InputType.Hardcoded, () =>
        {
            if (_watching) { Send(new Dictionary<string, object?> { ["op"] = "overview.key", ["id"] = "core/overview", ["key"] = "tab-up" }); }
        });
    }

    // While a game is watched, Tab shows every lane in place of the game's scoreboard.
    [PatchBody]
    private static bool ScoreboardPrefix(bool enabled, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !(enabled && _watching); }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    // While a game is watched, Space switches the camera rather than jumping to the selected unit.
    [PatchBody]
    private static bool FocusPrefix(MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return true; }
        try { return !_watching; }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }

    /// <summary>The game's methods the watching HUD and debug mode step in front of, installed once the game has started.</summary>
    public static void Patch(GameAssets.LatePatches late)
    {
        WaveBar.Send = Send;
        WaveBar.Patch(late);
        late.Prefix("watch.scoreboard", "camera", typeof(WatchHud), nameof(ScoreboardPrefix));
        late.Prefix("watch.focus", "camera", typeof(WatchHud), nameof(FocusPrefix));
        late.Prefix("debug.wave-number", "ui", typeof(WatchHud), nameof(WaveNumberPrefix));
    }

    private static void Send(Dictionary<string, object?> message) => ToUi?.Invoke(Json(message));

    private static string Json(Dictionary<string, object?> message) => ProLeak.Core.Text.Json.Write(message);

    // Each step's first failure is told, naming the step; the game and the rest of the HUD go on.
    private static void Guard(Action step)
    {
        try { step(); }
        catch (Exception e) when (!(e is OutOfMemoryException))
        {
            if (!Failed.Add(step.Method)) { return; }
            Problem?.Invoke(step.Method.Name + ": " + e.GetBaseException());
        }
    }
}
