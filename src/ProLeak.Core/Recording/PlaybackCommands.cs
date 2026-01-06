using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Core.Recording;

/// <summary>
/// The chat lines that control a recording playing: the sandbox bar's buttons (<c>-playback N</c>
/// from its minus and plus, <c>-start</c>, <c>-clear</c>, <c>-help</c>) and typed lines
/// (<c>-speed N</c>, <c>-pause</c>, <c>-resume</c>, <c>-leave</c>, <c>-overview</c>,
/// <c>-standard</c>, <c>-timeline</c>, <c>-numbers</c>, <c>-autotab</c>, <c>-autoview</c>,
/// <c>-orthographic</c>, <c>-perspective</c>, and in developer mode <c>-cameras</c>).
/// </summary>
public static class PlaybackCommands
{
    /// <summary>The control a line asks for (op: rate, toggle, pause, resume, leave, help, overview: 1 on, 0 off, timeline: shown or hidden, numbers: the floating numbers shown or hidden, autotab: on or off, autoview: the view switching by itself or not, orthographic: the top-down view on or off, perspective: off, cameras: the camera tool shown or hidden for the game), or null.</summary>
    public static (string Op, float Value)? Parse(string line)
    {
        var parts = (line ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) { return null; }
        switch (parts[0])
        {
            case "-playback":
            case "-speed":
                if (parts.Length != 2 || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var rate) || float.IsNaN(rate))
                {
                    return null;
                }
                return ("rate", Math.Max(DemoPlayer.SlowestRate, Math.Min(DemoPlayer.FastestRate, rate)));
            case "-start":
                return ("toggle", 0f);
            case "-pause":
                return ("pause", 0f);
            case "-resume":
                return ("resume", 0f);
            case "-clear":
            case "-leave":
                return ("leave", 0f);
            case "-help":
                return ("help", 0f);
            default:
                return null;
        }
    }
}

/// <summary>What playback shows once a recording runs out.</summary>
public static class PlaybackEnd
{
    private const string EndScreen = "PostGameStatsMessage";

    /// <summary>
    /// The line shown when the recording ends, from the names of the messages it holds; null when it
    /// reached the end screen, which the game shows itself.
    /// </summary>
    public static string? Notice(IEnumerable<string> recorded) =>
        recorded.Contains(EndScreen) ? null : "The recording ends here: the game was left before it was over. Clear leaves.";
}
