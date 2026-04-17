using System.Collections.Generic;
using System.Linq;
using Assets;
using Assets.Api;
using Assets.Features.Gameplay;
using Assets.States.Components;
using Coherent.UIGT;
using ProLeak.Core.World;
using UnityEngine;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// A lane's leak or clear marked on the ground in the middle of the lane while a game is watched
/// (<see cref="GroundOverlay"/>), as <c>replay_lane_marks:</c> says (<see cref="LaneMarkText"/>):
/// LEAK in red over the percent, the proleak emote over the percent in white for a pro leak, or
/// CLEARED in green, with how long into the fight it came and, on a clear, the share of the lane's
/// fighters still standing; over the units' life bars, until the fight ends (gone before the
/// fighters go back to their lanes). The marks make no sound; the game's own leak pings sound as
/// they always do. What a jump passes over is not marked. Main thread.
/// </summary>
internal static class LeakMarks
{
    private const string Prefab = "Extra/EmotePing";
    private const string Page = "proleak/leakmark.html";
    // As long as an emote shows.
    private const float Seconds = 3f;
    // Inside the lane, this far above its foot.
    private const float FromFoot = 1f;
    // An emote stands this high, a stream spectator's higher, in the floating layer and unlit (EmoteIconHandler).
    private const float Ground = 0.1f;
    private const float Floating = 3f;
    private const string Lit = "Coherent/TransparentDiffuse";
    private const string Unlit = "Coherent/TransparentUnlit";
    // The emote ping's own size, from the camera's height (EmoteIconHandler.AdaptToCamera).
    private const float LowestCamera = 6f;
    private const float HighestCamera = 24f;
    private static readonly Vector3 Hidden = new(500f, 500f, 500f);

    private sealed class Mark
    {
        public Mark(GameObject holder, CoherentUIGTView view, float degrees)
        {
            Holder = holder;
            View = view;
            Degrees = degrees;
            Layer = holder.layer;
        }

        public int Layer { get; }

        public GameObject Holder { get; }
        public CoherentUIGTView View { get; }
        public float Degrees { get; }
        public float Until { get; set; }
        public (string Kind, string Percent)? Waiting { get; set; }
    }

    private static readonly LaneLeaks Leaks = new();
    private static readonly Dictionary<ushort, Mark> Marks = new();

    /// <summary>A game is watched: each playing lane gets its mark, ready before its first leak.</summary>
    public static void Begin()
    {
        Leaks.Clear();
        Leaks.Skip(Leaked());
        foreach (var player in PlayerApi.GetPlayingPlayers())
        {
            if (!Marks.ContainsKey(player) && Create() is { } mark) { Marks[player] = mark; }
        }
    }

    /// <summary>The game is no longer watched: the marks go.</summary>
    public static void End()
    {
        foreach (var mark in Marks.Values)
        {
            if (mark.Holder != null) { UnityEngine.Object.Destroy(mark.Holder); }
        }
        Marks.Clear();
        Leaks.Clear();
    }

    /// <summary>Each frame while watching: new leaks and clears are marked; they all go when the fight ends.</summary>
    public static void Tick()
    {
        var leaked = Leaked();
        if (Recording.PlaybackAudio.Muted) { Leaks.Skip(leaked); }
        else
        {
            foreach (var leak in Leaks.Fresh(HudApi.GetWaveNumber(), leaked)) { Show(leak); }
        }
        foreach (var mark in Marks.Values)
        {
            if (mark.Holder == null) { continue; }
            if (mark.Waiting is { } waiting && mark.View.IsReadyForBindings && mark.View.View != null)
            {
                mark.View.View.TriggerEvent("proleakMark", waiting.Kind, waiting.Percent);
                mark.Waiting = null;
            }
            if (mark.Until > 0f && Time.unscaledTime >= mark.Until)
            {
                mark.Until = 0f;
                Say(mark, "", "");
                mark.Holder.transform.position = Hidden;
            }
            mark.Holder.transform.rotation = Quaternion.Euler(mark.Degrees, 0f, 0f);
            var size = Mathf.Clamp(GameCamera.CameraPosition.y, LowestCamera, HighestCamera) * global::Assets.Presets.Emote_Scaling_Size;
            mark.Holder.transform.localScale = new Vector3(-0.01f, 0.01f, 0.01f) * size;
        }
    }

    private static void Show(LaneLeak leak)
    {
        if (!Marks.TryGetValue(leak.Player, out var mark) || mark.Holder == null)
        {
            if (Create() is not { } made) { return; }
            Marks[leak.Player] = mark = made;
        }
        var lane = SquareApi.GetRegion("Lane" + leak.Player).Area;
        if (lane.Width <= 0f) { return; }
        var foot = EnvironmentApi.GetRenderPosition(new Point(lane.Center.x, lane.BottomLeft.z + FromFoot));
        var stream = SpectatorOverview.Shown;
        mark.Holder.transform.position = foot + new Vector3(0f, stream ? Floating : Ground, 0f);
        mark.Holder.layer = stream ? Helpers.LayerToInt(ClickLayer.Floating) : mark.Layer;
        if (mark.Holder.GetComponent<Renderer>() is { } renderer && renderer.material != null && Shader.Find(stream ? Unlit : Lit) is { } shader)
        {
            renderer.material.shader = shader;
        }
        mark.Until = Time.unscaledTime + Seconds;
        Say(mark, leak.Pro ? "pro" : "leak", Mathf.RoundToInt(leak.Percent).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%");
    }

    private static void Say(Mark mark, string kind, string percent)
    {
        if (mark.View.IsReadyForBindings && mark.View.View != null) { mark.View.View.TriggerEvent("proleakMark", kind, percent); }
        else { mark.Waiting = (kind, percent); }
    }

    // A copy of the game's emote ping showing ProLeak's page: its own handler goes, so no emote
    // reaches it and the game's events about its player never ask for a player it does not have.
    private static Mark? Create()
    {
        var holder = Extensions.LoadObject(Prefab);
        if (holder == null) { return null; }
        holder.name = "ProLeak Leak Mark";
        var degrees = 0f;
        if (holder.GetComponent<EmoteIconHandler>() is { } handler)
        {
            degrees = handler.degrees;
            UnityEngine.Object.DestroyImmediate(handler);
        }
        if (holder.GetComponent<CoherentUIGTView>() is not { } view)
        {
            UnityEngine.Object.Destroy(holder);
            return null;
        }
        var page = view.Page ?? "";
        view.Page = page.Substring(0, page.LastIndexOf('/') + 1) + Page;
        holder.SetParent(SceneManagement.UI_Objects);
        holder.transform.position = Hidden;
        return new Mark(holder, view, degrees);
    }

    // Each playing player's leaked percent per wave, as the game holds them.
    private static IReadOnlyDictionary<ushort, IReadOnlyDictionary<int, float>> Leaked() =>
        PlayerApi.GetPlayingPlayers().ToDictionary<ushort, ushort, IReadOnlyDictionary<int, float>>(p => p,
            p => new Dictionary<int, float>(Snapshot.PlayerProperties[p].LeakedPercentPerWave));
}
