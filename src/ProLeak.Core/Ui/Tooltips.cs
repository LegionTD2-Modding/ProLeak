using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProLeak.Core.Ui;

/// <summary>The fields of a tooltip.shown or tooltip.hidden event, from the page's message.</summary>
public static class Tooltips
{
    // The page cuts each text to this many characters.
    public const int MostText = 4000;

    /// <summary>The event's fields, or null for a message that names no action.</summary>
    public static Dictionary<string, object?>? Fields(string op, IReadOnlyDictionary<string, object?> m)
    {
        if (!m.TryGetValue("action", out var a) || a is not string text
            || !int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var action) || action < 1)
        {
            return null;
        }
        var fields = new Dictionary<string, object?>(StringComparer.Ordinal) { ["action"] = action };
        if (op == "tooltip.shown")
        {
            foreach (var key in new[] { "header", "subheader", "text", "long_text" })
            {
                var value = m.TryGetValue(key, out var v) ? v as string ?? "" : "";
                fields[key] = value.Length > MostText ? value.Substring(0, MostText) : value;
            }
        }
        return fields;
    }
}
