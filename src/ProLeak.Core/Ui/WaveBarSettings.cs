using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Config;

namespace ProLeak.Core.Ui;

/// <summary>
/// The Mods menu's settings of the top bar's waves, each a key of proleak.yml, on unless set to
/// false: the team's signals (<c>wave_signals:</c>), the coming wave's types beside the timer
/// (<c>wave_timer_types:</c>), the damage chart in a wave's tooltip (<c>wave_type_chart:</c>), and
/// the fighter recommended for the wave under the mouse (<c>wave_hover_fighter:</c>).
/// </summary>
public static class WaveBarSettings
{
    public const string Signals = "wave_signals";
    public const string TimerTypes = "wave_timer_types";
    public const string Chart = "wave_type_chart";
    public const string HoverFighter = "wave_hover_fighter";

    public static readonly IReadOnlyList<string> Keys = new[] { Signals, TimerTypes, Chart, HoverFighter };

    /// <summary>
    /// Sets the key <paramref name="key"/> of <paramref name="config"/> to <paramref name="value"/>,
    /// as proleak.yml writes it. Null, or why not (an unknown key, or a value it does not take).
    /// </summary>
    public static string? Set(CoreConfig config, string key, string? value)
    {
        if (!Keys.Contains(key)) { return $"{key} is not a setting of the top bar's waves"; }
        if (value != "true" && value != "false") { return $"{key}: expected true or false"; }
        if (value == "true") { config.WaveBarOff.Remove(key); }
        else { config.WaveBarOff.Add(key); }
        return null;
    }

    /// <summary>Whether <paramref name="key"/> is on in <paramref name="config"/>.</summary>
    public static bool On(CoreConfig config, string key) =>
        Keys.Contains(key) ? !config.WaveBarOff.Contains(key) : throw new ArgumentException($"{key} is not a setting of the top bar's waves", nameof(key));
}
