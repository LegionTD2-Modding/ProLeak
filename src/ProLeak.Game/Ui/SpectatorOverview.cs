using System;
using System.Reflection;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.Features.Lobby;
using ProLeak.Core.Drift;
using UnityEngine;
using aag.Natives;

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
    // Without its HUD the game draws further: the high camera sees the far end of the lanes.
    private const float FarClip = 280f;

    private static bool _hooked;
    private static bool _shown;

    /// <summary>The overview lays out the game camera now.</summary>
    public static bool Shown => _shown;

    /// <summary>
    /// The overview was chosen; it stays chosen for the next game watched, this session. A game
    /// watched starts in it (<see cref="ViewCycle.Start"/>).
    /// </summary>
    public static bool On { get; private set; }

    /// <summary>The game's camera failed in the overview, which turned off: why.</summary>
    public static event Action<string>? Failed;

    /// <summary>What of the stream camera this game version lacks, or null when it has it all.</summary>
    public static string? Missing() =>
        ApplyLayout == null || Refresh == null || Theme == null || Decided == null || Lifebars == null || Tracking == null || Fader == null
        || Array.Exists(Flags, f => f == null) || Locked == null || Cinematic == null || FaderType == null || Cancel == null || Banners == null
            ? "the stream camera"
            : null;

    /// <summary>Turns the overview on or off; null, or why it cannot be had. It shows while a game is watched as a spectator.</summary>
    public static string? Set(bool on)
    {
        if (on && Missing() is { } missing) { return $"this game version lacks {missing}"; }
        // A stream client runs the camera itself.
        if (on && ConfigApi.EnableStreamControlApi) { return "the game's stream camera is already on"; }
        On = on;
        if (on) { Hook(); }
        if (on) { Begin(); }
        if (!on) { End(); }
        return null;
    }

    /// <summary>A watched game began, or a replay moved: the overview is laid out again from the game's state.</summary>
    public static void Begin()
    {
        if (!On || HudApi.CurrentView != "game" || !ClientApi.IsSpectator() || Missing() != null) { return; }
        Hook();
        var fader = Fader!.GetValue(null);
        if (fader == null)
        {
            var holder = new GameObject("StreamCameraFader");
            UnityEngine.Object.DontDestroyOnLoad(holder);
            fader = holder.AddComponent(FaderType!);
            Fader.SetValue(null, fader);
        }
        // As the game resets its stream camera for a spectator, its HUD left on.
        foreach (var flag in Flags) { flag!.SetValue(null, false); }
        GameCamera.StreamKeepLocked = true;
        Cinematic!.SetValue(null, true);
        Tracking!.Invoke(null, new object[] { -1 });
        Cancel!.Invoke(fader, null);
        Banners!.Invoke(fader, null);
        UnitLifebars.SetGameCameraRendering(enabled: true);
        Lifebars!.Invoke(null, null);
        ApplyLayout!.Invoke(null, new object[] { false, false });
        _shown = true;
        // Then as it is now: in a fight, each side already finished cuts to its king.
        Battle!.SetValue(null, HudApi.HudTheme == "day");
        Refresh!.Invoke(null, null);
        SeeFar();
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
        Tracking?.Invoke(null, new object[] { -1 });
        var at = GameCamera.CameraPosition;
        GameCamera.SetLockedCameraLayout(at, splitEnabled: false, at, secondaryOnLeft: false, preservePrimaryFullScreen: false, animateTransition: false);
        GameCamera.StreamKeepLocked = false;
        Locked?.SetValue(null, false);
        Cinematic?.SetValue(null, false);
        Lifebars?.Invoke(null, null);
        UnitLifebars.SetGameCameraRendering(enabled: false);
        foreach (var flag in Flags) { flag?.SetValue(null, false); }
    }

    // The game's events the stream camera follows, as it subscribes to them itself.
    private static void Hook()
    {
        if (_hooked) { return; }
        _hooked = true;
        HudApi.OnSetHudTheme += theme => Run(Theme, theme);
        HudApi.OnSetWaveNumber += _ => Run(Refresh);
        HudApi.OnRefreshSpectatorLeaks += () => Run(Refresh);
        PostGameStats.OnGameDecidedInGame += m => Run(Decided, m);
        LevelData.OnGameBegun += _ => Guard(Begin);
        Snapshot.OnReset += End;
    }

    private static void Run(MethodInfo? method, params object?[] args)
    {
        if (!_shown || method == null) { return; }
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
}
