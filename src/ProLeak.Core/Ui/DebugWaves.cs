using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Ui;

/// <summary>
/// The top bar's waves while the game's debug mode is on (the sandbox, or <c>-debug</c> in a
/// custom game): a click on a wave sets the game to it (<c>-wave</c>), a click on the current wave
/// starts it (<c>-start</c>). During a fight a click clears the lanes (<c>-clear</c>), and the wave
/// is set once the next build phase begins: the wave's end moves the game one wave on, so a
/// <c>-wave</c> sent before it would land one past the wave clicked. The game shows the wave clicked
/// from the click on (<see cref="Shown"/>). A right click locks the wave or unlocks it (<c>-lockwave</c>). The server tells a
/// player debug mode is on with a game text under the "debug" header: debug_mode_enabled when it
/// turns on (a sandbox's at wave 1), or "Debug mode already enabled" when <c>-debug</c> is typed
/// again. Debug mode stays on until the game is left. The server answers <c>-lockwave</c> with a
/// chat line, lock_wave_on or lock_wave_off. The Sandbox's speed slider sets the game's speed to
/// one of the rates the game's own debug plus and minus step through (<c>-playback</c>).
/// </summary>
public sealed class DebugWaves
{
    /// <summary>The game's last wave, the highest <c>-wave</c> a click sends.</summary>
    public const int LastWave = 21;

    private const string Header = "debug";
    private const string EnabledApex = "debug_mode_enabled";
    private const string AlreadyEnabled = "Debug mode already enabled";
    private const string LockedApex = "lock_wave_on";
    private const string UnlockedApex = "lock_wave_off";

    /// <summary>The speeds the Sandbox's slider sets, slowest first: the replay bar's.</summary>
    public static IReadOnlyList<float> Rates => ProLeak.Core.Recording.PlaybackBar.Rates;

    /// <summary>The game's debug mode is on.</summary>
    public bool On { get; private set; }

    /// <summary>The wave is locked: the game plays it again until it is unlocked.</summary>
    public bool Locked { get; private set; }

    /// <summary>A game text the server sent (HudApi.DisplayGameText).</summary>
    public void Heard(string? header, string? content)
    {
        if (header != Header || content == null) { return; }
        if (content.StartsWith(AlreadyEnabled, StringComparison.Ordinal) || ApexOf(content) == EnabledApex) { On = true; }
    }

    /// <summary>A line the game wrote in its chat (HudApi.WriteGameChatOutput).</summary>
    public void Wrote(string? line)
    {
        if (!On || line == null) { return; }
        var apex = ApexOf(line);
        if (apex == LockedApex) { Locked = true; }
        else if (apex == UnlockedApex) { Locked = false; }
    }

    /// <summary>The game is left.</summary>
    public void Left()
    {
        On = false;
        Locked = false;
        Pending = null;
        _asked = false;
        _between = false;
        _fought = false;
    }

    /// <summary>The wave clicked during a fight, set once the next build phase begins.</summary>
    public int? Pending { get; private set; }

    // The pending wave was asked for, and the server's answer is awaited.
    private bool _asked;
    // A fight ended and the next build phase has not begun yet.
    private bool _between;
    private bool _fought;

    /// <summary>Each frame: whether the game shows a fight. A fight's end leads to the next build phase.</summary>
    public void Fight(bool fighting)
    {
        if (_fought && !fighting) { _between = true; }
        if (fighting) { _between = false; }
        _fought = fighting;
    }

    /// <summary>
    /// A build timer from the server (HudApi.SetWaveTimerEndTick): once a fight has ended it begins
    /// the next build phase, and the wave clicked during the fight is asked for now. Null when no
    /// wave waits.
    /// </summary>
    public string? BuildTimer(bool fighting)
    {
        if (fighting) { return null; }
        _between = false;
        if (Pending is not { } wave || _asked) { return null; }
        _asked = true;
        return "-wave " + wave.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The wave number the game shows when the server sets <paramref name="wave"/>: the wave clicked
    /// until the server answers its <c>-wave</c>, the server's own from then on.
    /// </summary>
    public int Shown(int wave)
    {
        if (Pending is not { } pending) { return wave; }
        if (!_asked) { return pending; }
        Pending = null;
        _asked = false;
        return wave;
    }

    /// <summary>Each frame, the game's view: one meaning the game is over or not begun turns debug mode off.</summary>
    public void Viewed(string? view)
    {
        if (GameViews.GameOver(view)) { Left(); }
    }

    /// <summary>
    /// The chat commands, in order, that a click on wave <paramref name="clicked"/> sends while the
    /// game is at <paramref name="current"/>, <paramref name="fighting"/> or building. During a fight,
    /// or between its end and the next build phase, the wave waits (<see cref="Pending"/>) and only
    /// a fight is cleared. None while debug mode is off, or for a wave the game does not have.
    /// </summary>
    public IReadOnlyList<string> Commands(int clicked, int current, bool fighting)
    {
        if (!On || clicked < 1 || clicked > LastWave) { return Array.Empty<string>(); }
        if (fighting || _between || (Pending != null && !_asked))
        {
            Pending = clicked;
            _asked = false;
            return fighting ? new[] { "-clear" } : Array.Empty<string>();
        }
        return new[] { clicked == current ? "-start" : "-wave " + clicked.ToString(CultureInfo.InvariantCulture) };
    }

    /// <summary>The chat command a right click on a wave sends, or null while debug mode is off.</summary>
    public string? Lock() => On ? "-lockwave" : null;

    /// <summary>
    /// The chat command of the Sandbox's button <paramref name="name"/> (start, clear or help, as the
    /// game's own debug links send them), or null while debug mode is off or for another name.
    /// </summary>
    public string? Command(string? name) => On && name is "start" or "clear" or "help" ? "-" + name : null;

    /// <summary>
    /// The chat command that sets the game's speed to <paramref name="rate"/>, written as the
    /// game's plus and minus write it (one decimal at least, as many as the rate needs), or null
    /// while debug mode is off or for a rate outside <see cref="Rates"/>.
    /// </summary>
    public string? Rate(float rate)
    {
        if (!On || !Rates.Contains(rate)) { return null; }
        return "-playback " + rate.ToString("0.0##", CultureInfo.InvariantCulture);
    }

    private static string? ApexOf(string content)
    {
        if (!content.StartsWith("{", StringComparison.Ordinal)) { return null; }
        try
        {
            return JsonTree.Parse(content) is IReadOnlyDictionary<string, object?> text ? JsonTree.Str(text, "apexId") : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
