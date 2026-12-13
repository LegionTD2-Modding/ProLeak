using System;
using System.Collections.Generic;
using System.Globalization;
using ProLeak.Core.Text;

namespace ProLeak.Core.Ui;

/// <summary>
/// The top bar's waves while the game's debug mode is on (the sandbox, or <c>-debug</c> in a
/// custom game): a click on a wave sets the game to it (<c>-wave</c>), a click on the current wave
/// starts it (<c>-start</c>), and during a fight a click clears the lanes first (<c>-clear</c>, then
/// <c>-wave</c>). A right click locks the wave or unlocks it (<c>-lockwave</c>). The server tells a
/// player debug mode is on with a game text under the "debug" header: debug_mode_enabled when it
/// turns on (a sandbox's at wave 1), or "Debug mode already enabled" when <c>-debug</c> is typed
/// again. Debug mode stays on until the game is left. The server answers <c>-lockwave</c> with a
/// chat line, lock_wave_on or lock_wave_off.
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
    }

    /// <summary>Each frame, the game's view: one meaning the game is over or not begun turns debug mode off.</summary>
    public void Viewed(string? view)
    {
        if (GameViews.GameOver(view)) { Left(); }
    }

    /// <summary>
    /// The chat commands, in order, that a click on wave <paramref name="clicked"/> sends while the
    /// game is at <paramref name="current"/>, <paramref name="fighting"/> or building. None while
    /// debug mode is off, or for a wave the game does not have.
    /// </summary>
    public IReadOnlyList<string> Commands(int clicked, int current, bool fighting)
    {
        if (!On || clicked < 1 || clicked > LastWave) { return Array.Empty<string>(); }
        var wave = "-wave " + clicked.ToString(CultureInfo.InvariantCulture);
        if (fighting) { return new[] { "-clear", wave }; }
        return new[] { clicked == current ? "-start" : wave };
    }

    /// <summary>The chat command a right click on a wave sends, or null while debug mode is off.</summary>
    public string? Lock() => On ? "-lockwave" : null;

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
