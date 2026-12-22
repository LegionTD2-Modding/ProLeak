using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Ui;

/// <summary>The fields of a profile.shown, profile.hidden or loading.player_shown event, from the page's message.</summary>
public static class ShownPlayers
{
    /// <summary>A name, id or queue is cut to this many characters.</summary>
    public const int MostText = 200;

    private const int Slots = 8;

    /// <summary>The event's fields, or null for a message that names no player.</summary>
    public static Dictionary<string, object?>? Fields(string op, IReadOnlyDictionary<string, object?> m)
    {
        var fields = new Dictionary<string, object?>(StringComparer.Ordinal);
        switch (op)
        {
            case "profile.shown":
                return Take(m, "name", fields) && Take(m, "player_id", fields) ? fields : null;
            case "profile.hidden":
                return Take(m, "player_id", fields) ? fields : null;
            case "loading.player_shown":
                if (!int.TryParse(Text(m, "slot"), NumberStyles.None, CultureInfo.InvariantCulture, out var slot) || slot < 1 || slot > Slots
                    || !Take(m, "name", fields))
                {
                    return null;
                }
                fields["slot"] = slot;
                fields["queue"] = Text(m, "queue");
                return fields;
            default:
                return null;
        }
    }

    private static bool Take(IReadOnlyDictionary<string, object?> m, string key, Dictionary<string, object?> fields)
    {
        var text = Text(m, key);
        fields[key] = text;
        return text.Length > 0;
    }

    private static string Text(IReadOnlyDictionary<string, object?> m, string key)
    {
        var text = m.TryGetValue(key, out var v) ? v as string ?? "" : "";
        return text.Length > MostText ? text.Substring(0, MostText) : text;
    }
}
