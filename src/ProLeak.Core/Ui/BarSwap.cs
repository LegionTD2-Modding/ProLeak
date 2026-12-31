using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ProLeak.Core.Text;

namespace ProLeak.Core.Ui;

/// <summary>
/// Another fighter in a place of the bottom bar, in debug mode. The server sets a player's bar from
/// the rolls of a saved build it loads (<c>-load</c>), so ProLeak asks it for the player's build
/// (<c>-save</c>), changes the rolls and has the server load it back: the fighters placed, their
/// stacks, the gold, the mythium and the wave return as saved. The server loads in the build phase only.
/// </summary>
public sealed class BarSwap
{
    /// <summary>The places of the bar.</summary>
    public const int Places = 6;

    /// <summary>The chat command that asks the server for the player's build.</summary>
    public const string Save = "-save";

    /// <summary>How long the server's answer is waited for, in seconds the game is not paused.</summary>
    public const double Patience = 5;

    private IReadOnlyList<string>? _rolls;
    private double _waited;

    /// <summary>A build was asked for, and the server has not answered yet.</summary>
    public bool Waiting => _rolls != null;

    /// <summary>The fighters that can take a place of <paramref name="bar"/>: those of <paramref name="pool"/> not on it.</summary>
    public static IReadOnlyList<string> Offered(IReadOnlyList<string> bar, IEnumerable<string> pool) =>
        pool.Where(u => !bar.Contains(u)).Distinct().ToList();

    /// <summary>
    /// Fighter <paramref name="unit"/> is picked for place <paramref name="place"/> (from 1) of
    /// <paramref name="bar"/>: whether the server is to be asked for the build (<see cref="Save"/>).
    /// False for a place or fighter that was not offered, and while an answer is awaited.
    /// </summary>
    public bool Ask(int place, string unit, IReadOnlyList<string> bar, IEnumerable<string> pool)
    {
        if (Waiting || place < 1 || place > bar.Count || bar.Count > Places || !Offered(bar, pool).Contains(unit)) { return false; }
        var rolls = bar.ToList();
        rolls[place - 1] = unit;
        _rolls = rolls;
        _waited = 0;
        return true;
    }

    /// <summary>Time passes: true when the server's answer is given up on.</summary>
    public bool Wait(double seconds, bool paused)
    {
        if (!Waiting || paused) { return false; }
        _waited += seconds;
        if (_waited < Patience) { return false; }
        Forget();
        return true;
    }

    /// <summary>The build the server saved, with the picked fighter on its bar, or null when none was asked for or it is not a build.</summary>
    public string? Answered(string? saved)
    {
        var rolls = _rolls;
        Forget();
        return rolls == null || saved == null ? null : WithRolls(saved, rolls);
    }

    /// <summary>The game is left.</summary>
    public void Forget() => _rolls = null;

    /// <summary>
    /// The saved build <paramref name="build"/> with <paramref name="rolls"/> as its bar. A save lists
    /// the newest tower first and a load builds in the order listed, so the towers are reversed
    /// into the order they were built. Everything else keeps its exact text. Null when it is not a build.
    /// </summary>
    public static string? WithRolls(string build, IReadOnlyList<string> rolls)
    {
        if (JsonShape.Check(build) != null || !build.TrimStart().StartsWith("{", StringComparison.Ordinal)) { return null; }
        var written = new List<string>();
        var found = false;
        foreach (var member in Parts(build))
        {
            var colon = End(member, 0);
            var value = member.Substring(member.IndexOf(':', colon) + 1).Trim();
            var key = member.Substring(0, colon);
            if (key == "\"Rolls\"")
            {
                found = true;
                value = Json.Write(rolls.Cast<object?>().ToList());
            }
            else if (key == "\"Towers\"" && value.StartsWith("[", StringComparison.Ordinal))
            {
                value = "[" + string.Join(",", Parts(value).AsEnumerable().Reverse()) + "]";
            }
            written.Add(key + ":" + value);
        }
        return found ? "{" + string.Join(",", written) + "}" : null;
    }

    // The members of an object or the items of an array, as written.
    private static List<string> Parts(string json)
    {
        var parts = new List<string>();
        var text = json.Trim();
        var part = new StringBuilder();
        var depth = 0;
        for (var i = 1; i < text.Length - 1; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                var end = End(text, i);
                part.Append(text, i, end - i);
                i = end - 1;
                continue;
            }
            if (c == '{' || c == '[') { depth++; }
            else if (c == '}' || c == ']') { depth--; }
            if (c == ',' && depth == 0)
            {
                parts.Add(part.ToString().Trim());
                part.Clear();
                continue;
            }
            part.Append(c);
        }
        if (part.ToString().Trim().Length > 0) { parts.Add(part.ToString().Trim()); }
        return parts;
    }

    // The index after the closing quote of the string that opens at start.
    private static int End(string text, int start)
    {
        var i = start + 1;
        while (text[i] != '"') { i += text[i] == '\\' ? 2 : 1; }
        return i + 1;
    }
}
