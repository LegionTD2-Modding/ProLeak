using System;
using System.Collections.Generic;

namespace ProLeak.Core.Text;

/// <summary>
/// The game words a lane ping as "pinged |c(colour):Name's|r lane", from the lane's player. A lane
/// no one holds has no player; it reads as an open lane instead.
/// </summary>
public static class LanePings
{
    private const string Lane = "|desc(lane)";
    private static readonly Dictionary<string, string> Verbs = new(StringComparer.Ordinal)
    {
        ["ping_something"] = "pinged",
        ["unsure_about_something"] = "is unsure about",
    };

    /// <summary>
    /// The chat line for a ping of a lane whose holder's name is one of <paramref name="openNames"/>;
    /// null when <paramref name="message"/> is no such ping.
    /// </summary>
    public static string? Rewrite(string message, ISet<string> openNames)
    {
        if (string.IsNullOrEmpty(message) || message[0] != '{') { return null; }
        object? parsed;
        try { parsed = JsonTree.Parse(message); }
        catch (ArgumentException) { return null; }
        if (parsed is not IReadOnlyDictionary<string, object?> o || JsonTree.Str(o, "apexId") is not { } apexId || !Verbs.TryGetValue(apexId, out var verb)) { return null; }
        if (!o.TryGetValue("customStringDynamicOverrides", out var v) || v is not IReadOnlyList<object?> args || args.Count < 2) { return null; }
        if (args[0] is not string name || !openNames.Contains(name) || args[1] as string != Lane) { return null; }
        // The game's styled text, as typed chat is rendered (HTML would show as text).
        return $"|c(ffebad): {verb}|r an open lane";
    }
}
