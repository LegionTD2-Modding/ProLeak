using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Api;
using Assets.Features.Hud;
using Assets.States.Objects;
using ProLeak.Core.Ui;
using aag.Natives;
using aag.Natives.Api;
using aag.Natives.Lib.Misc;
using aag.Natives.Lib.Primitives;

namespace ProLeak.Game.Ui;

/// <summary>
/// The top bar's waves in a game played. A click on a wave tells the team about it, the team's
/// signals are counted as votes (<see cref="WaveVotes"/>) and the page marks the waves they lead to,
/// and while the mouse is on a wave the fighter bar recommends the fighter for that one. Signals
/// are off in debug mode, where a click sets the wave. Main thread.
/// </summary>
internal static class WaveBar
{
    private static readonly WaveVotes Votes = new();
    private static readonly WaveRound Round = new();
    private static bool _hooked;
    private static string _looks = "";
    private static bool _playing;
    // The wave under the mouse (0: none), and whether the fighter bar is being filled for it.
    private static int _hovered;
    private static int _filling;

    /// <summary>Whether a setting of the top bar's waves is on (<see cref="WaveBarSettings"/>), read each time.</summary>
    public static Func<string, bool> Setting { get; set; } = _ => true;

    /// <summary>A message for the game's page.</summary>
    public static Action<Dictionary<string, object?>> Send { get; set; } = _ => { };

    private static bool Signalling => _playing && Setting(WaveBarSettings.Signals);

    /// <summary>
    /// Each frame: <paramref name="goesOn"/> a game goes on, <paramref name="debug"/> in its debug
    /// mode. The page hears the settings, the waves the votes lead to and the signals of the wave
    /// being built for.
    /// </summary>
    public static void Tick(bool goesOn, bool debug)
    {
        if (!_hooked)
        {
            _hooked = true;
            PlayerApi.OnChatMessageReceived += Heard;
        }
        _playing = goesOn && !debug && !ClientApi.IsSpectator();
        if (goesOn) { Round.Frame(HudApi.GetWaveNumber(), Snapshot.SuddenDeathCount, WatchPhase.Fight); }
        else { Round.Left(); }
        Looks(goesOn && !ClientApi.IsSpectator(), Round.Next);
        if (!Signalling)
        {
            if (Votes.Leading.Count > 0) { Lead(Array.Empty<WaveVotes.Lead>(), Array.Empty<WaveSignal>()); }
            Votes.Left();
            return;
        }
        if (Votes.Frame(Round.Next, Round.Fighting) is not { } change) { return; }
        Lead(change.Leads, change.Announce);
        foreach (var sound in change.Sounds) { SfxApi.PlayUISound(sound, announcer: true); }
    }

    private static void Looks(bool played, int next)
    {
        var signals = Signalling;
        var hover = played && Setting(WaveBarSettings.HoverFighter);
        if (!hover && _hovered != 0) { Hover(0); }
        var (timer, chart) = (Setting(WaveBarSettings.TimerTypes), Setting(WaveBarSettings.Chart));
        var looks = $"{signals} {hover} {timer} {chart} {(signals ? next : 0)}";
        if (looks == _looks) { return; }
        _looks = looks;
        Send(new Dictionary<string, object?>
        {
            ["op"] = "waves.looks", ["id"] = "core/waves", ["signals"] = signals, ["hover"] = hover, ["timer"] = timer, ["chart"] = chart,
            ["next"] = signals ? Math.Min(next, WaveSignals.LastWave) : 0,
        });
    }

    private static void Lead(IReadOnlyList<WaveVotes.Lead> leads, IReadOnlyList<WaveSignal> announce) => Send(new Dictionary<string, object?>
    {
        ["op"] = "waves.vote", ["id"] = "core/waves",
        ["votes"] = leads.Select<WaveVotes.Lead, object?>(l => new Dictionary<string, object?>
        {
            ["wave"] = l.Icon, ["signal"] = Name(l.Signal), ["votes"] = l.Votes, ["announce"] = announce.Contains(l.Signal),
        }).ToList(),
    });

    private static string Name(WaveSignal signal) => signal == WaveSignal.Send ? "send" : signal == WaveSignal.Expect ? "expect" : "save";

    // A chat line of the player's team, the player's own included, that the game shows: a muted
    // player has no vote.
    private static void Heard(ushort player, ChatMessage message)
    {
        if (!Signalling || message.AllChat) { return; }
        var me = ClientApi.GetLocalPlayer();
        var standard = message.MessageType == ChatMessageType.Standard;
        if (player != me)
        {
            if (!PlayerApi.IsPlayerAlly(me, player)) { return; }
            string name = Snapshot.PlayerProperties[player].Name;
            if (standard ? HudMute.IsPlayerMuted(name) : HudMute.IsPlayerPingMuted(name)) { return; }
        }
        Votes.Heard(player, message.Message, Round.Next, sounded: !standard);
    }

    /// <summary>
    /// A click on wave <paramref name="wave"/> of the top bar: the team hears the signal
    /// (<see cref="WaveSignals.For"/>), throttled as the game's own pings. The same signal again says
    /// nothing more, and is not sent.
    /// </summary>
    public static void Signal(string? name, int wave)
    {
        if (!Signalling || name is not ("send" or "expect" or "save") || wave < 1 || wave > WaveSignals.LastWave) { return; }
        var info = WaveInfo.GetWaveInfo(wave);
        var signal = name == "send" ? WaveSignal.Send : name == "expect" ? WaveSignal.Expect : WaveSignal.Save;
        if (WaveSignals.For(signal, wave, HudApi.GetWaveNumber(), Round.Next, info.Icon, info.DescriptionId) is not { } message) { return; }
        if (!Enum.TryParse<ChatMessageType>(message.Type, out var type)) { return; }
        if (!Votes.Ask(ClientApi.GetLocalPlayer(), signal, wave, Round.Next, TimeSpan.FromSeconds(UnityEngine.Time.realtimeSinceStartup))) { return; }
        HudApi.SendThrottledPingMessage(message.Text, type);
    }

    /// <summary>The mouse on wave <paramref name="wave"/> of the top bar, or off them (0): the fighter bar is filled again.</summary>
    public static void Hover(int wave)
    {
        var on = wave >= 1 && wave <= WaveSignals.LastWave && Setting(WaveBarSettings.HoverFighter) && !ClientApi.IsSpectator() ? wave : 0;
        if (on == _hovered) { return; }
        _hovered = on;
        HudApi.RefreshHudSource(HudSection.Dashboard);
    }

    /// <summary>
    /// A wave's types for the page: its attack and armor, how each type fares against them, and the
    /// two lines of the game's tooltip that name them, as the game writes them.
    /// </summary>
    public static Dictionary<string, object?> Types(WaveInfo info)
    {
        var attack = MapApi.GetUnitAttackType(info.UnitType);
        var armor = MapApi.GetUnitArmorType(info.UnitType);
        return new Dictionary<string, object?>
        {
            ["attack"] = attack.ToString(),
            ["armor"] = armor.ToString(),
            ["lines"] = StyledText.Create($"|img(icons/{attack}.png) {Localization.FetchAttackTypeProperName(attack)}|n"
                + $"|img(icons/{armor}.png) {Localization.FetchArmorTypeProperName(armor)}").ToString(),
            ["against"] = Row(TypeChart.Against(t => Enum.TryParse<AttackType>(t, out var type) ? MapApi.GetAttackTypeMultiplier(type, armor) : 1f)),
            ["under"] = Row(TypeChart.Under(t => Enum.TryParse<ArmorType>(t, out var type) ? MapApi.GetAttackTypeMultiplier(attack, type) : 1f)),
        };
    }

    private static List<object?> Row(IReadOnlyList<(string Type, int Percent)> row) =>
        row.Select<(string Type, int Percent), object?>(r => new Dictionary<string, object?> { ["type"] = r.Type, ["percent"] = r.Percent }).ToList();

    public static void Patch(GameAssets.LatePatches late)
    {
        late.Around("waves.fighter-bar", "ui", typeof(WaveBar), nameof(Filling), nameof(Filled));
        late.Prefix("waves.next-wave", "ui", typeof(WaveBar), nameof(NextWavePrefix));
    }

    // HudApi.RefreshHudSource: while it fills the fighter bar, the next wave is the one under the mouse.
    [PatchBody]
    private static void Filling(HudSection section, MethodBase __originalMethod)
    {
        if (!PatchGuard.Active(__originalMethod)) { return; }
        try { _filling = section == HudSection.Dashboard ? _hovered : 0; }
        catch (Exception e) { PatchGuard.Fail(__originalMethod, e); }
    }

    [PatchBody(Total = true)]
    private static void Filled(MethodBase __originalMethod) => _filling = 0;

    // HudApi.GetNextWaveNumber, which the fighter bar's recommendation goes by.
    [PatchBody]
    private static bool NextWavePrefix(MethodBase __originalMethod, ref int __result)
    {
        if (_filling == 0 || !PatchGuard.Active(__originalMethod)) { return true; }
        try
        {
            __result = _filling;
            return false;
        }
        catch (Exception e)
        {
            PatchGuard.Fail(__originalMethod, e);
            return true;
        }
    }
}
