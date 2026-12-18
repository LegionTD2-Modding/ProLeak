using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ProLeak.Core.Curated;

namespace ProLeak.Core.Ui;

/// <summary>What a player tells their team about a wave: they want to send on it, expect a send on it, or save for it.</summary>
public enum WaveSignal { Send, Expect, Save }

/// <summary>
/// The team chat messages about a wave. A signal goes out as the game's own whenever the game's
/// client offers it: the ping wheel sends on the next <see cref="WheelWaves"/> waves at most, and
/// the top bar expects a send on the five waves it shows. Anything else (a later wave, or saving
/// from a given wave on, which the game has no signal for) is a line of chat a player could type,
/// read back by <see cref="Read"/>.
/// </summary>
public static class WaveSignals
{
    /// <summary>The game's last wave; each sudden death plays it again.</summary>
    public const int LastWave = 21;

    /// <summary>How many waves the ping wheel offers at most, from the next one on (PingWheel.GetPingWheelItems).</summary>
    public const int WheelWaves = 10;

    // The waves the game's top bar shows (HudMasthead.BuildWavesBar).
    private const int BarWaves = 5;
    private const int BarBefore = 2;

    private static readonly Regex Typed = new(
        @"^\s*(?:(?<send>i want to send)|(?<expect>i expect a send)|(?<save>let'?s start saving)) on wave (?<wave>[0-9]{1,2})\s*[.!]?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>A message to the team: its text, and how the game files it.</summary>
    public readonly struct Message
    {
        public Message(string text, string type)
        {
            Text = text;
            Type = type;
        }

        public string Text { get; }

        /// <summary>The game's ChatMessageType, by name. The game plays a sound for each but Standard.</summary>
        public string Type { get; }
    }

    /// <summary>The line of chat that says <paramref name="signal"/> about <paramref name="wave"/>.</summary>
    public static string Line(WaveSignal signal, int wave) => signal switch
    {
        WaveSignal.Send => "I want to send",
        WaveSignal.Expect => "I expect a send",
        _ => "Let's start saving",
    } + " on wave " + wave.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The number a wave of the top bar counts as: every sudden death plays the last wave again, so
    /// the last one stands for the next of them (<paramref name="next"/>, 22 and up).
    /// </summary>
    public static int Round(int wave, int next) => wave == LastWave && next > LastWave ? next : wave;

    /// <summary>
    /// The message for <paramref name="signal"/> about <paramref name="wave"/>, or null for a wave
    /// already fought. <paramref name="shown"/> is the wave the top bar is at, <paramref name="next"/>
    /// the next one to fight (22 and up in sudden death). <paramref name="icon"/> and
    /// <paramref name="description"/> are the wave's icon path and description id.
    /// </summary>
    public static Message? For(WaveSignal signal, int wave, int shown, int next, string icon, string description)
    {
        var round = Round(wave, next);
        if (wave < 1 || wave > LastWave || next < 1 || round < next) { return null; }
        var number = round.ToString(CultureInfo.InvariantCulture);
        if (signal == WaveSignal.Send && round == next)
        {
            return new Message(Signal.Render("wants_to_send_now", new[] { icon, description }), "Alert");
        }
        if (signal == WaveSignal.Send && round < next + WheelWaves)
        {
            return new Message(Signal.Render("wants_to_send_on_wave", new[] { number, icon, description }), "Affirmative");
        }
        // The game shows a wave once fought as received, so its top bar expects nothing on it.
        var first = Math.Max(1, shown - BarBefore);
        if (signal == WaveSignal.Expect && round <= LastWave && round < first + BarWaves)
        {
            return new Message(Signal.Render("is_expecting_a_send_on", new[] { icon, number }), "ExpectingSend");
        }
        return new Message(Line(signal, round), "Standard");
    }

    /// <summary>
    /// What a team chat message says about a wave, or null when it says nothing. A signal naming no
    /// wave (sending now, saving, hiring a mercenary) is about <paramref name="next"/>.
    /// </summary>
    public static (WaveSignal Signal, int Wave)? Read(string? text, int next)
    {
        if (string.IsNullOrEmpty(text)) { return null; }
        if (Signal.Parse(text) is not { } signal)
        {
            var typed = Typed.Match(text!);
            if (!typed.Success || Number(typed.Groups["wave"].Value) is not { } wave) { return null; }
            return (typed.Groups["send"].Success ? WaveSignal.Send : typed.Groups["expect"].Success ? WaveSignal.Expect : WaveSignal.Save, wave);
        }
        return signal.Key switch
        {
            "wants_to_send_now" or "wants_to_power_send" or "wants_to_hire" or "wants_player_to_hire" => (WaveSignal.Send, next),
            "wants_to_send_on_wave" => At(WaveSignal.Send, signal.Args, 0),
            "is_thinking_about_sending_on" => At(WaveSignal.Send, signal.Args, 1),
            "is_expecting_a_send_on" => At(WaveSignal.Expect, signal.Args, 1),
            "wants_to_save_mythium" => (WaveSignal.Save, next),
            _ => null,
        };
    }

    private static (WaveSignal, int)? At(WaveSignal signal, IReadOnlyList<string> args, int index) =>
        args.Count > index && Number(args[index]) is { } wave ? (signal, wave) : null;

    private static int? Number(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is >= 1 and <= 99 ? n : null;
}
