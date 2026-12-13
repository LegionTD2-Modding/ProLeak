using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// The text of the game's steering inspector panels (PropertyInspector), which the shipped game
/// registers but leaves empty: a line per property with its name and value, and a legend line per
/// pin, line and arrow in its own colour.
/// </summary>
public static class InspectorText
{
    /// <summary>The properties panel: one "Name: value" line per row, in the order given.</summary>
    public static string Panel(IEnumerable<(string Name, string Value)> rows) =>
        string.Join("\n", rows.Select(r => Label(r.Name) + " " + r.Value));

    /// <summary>The legend: each name in its colour, an RGB hex such as <c>FF8800</c>.</summary>
    public static string Legend(IEnumerable<(string Name, string Hex)> rows) =>
        string.Join("\n", rows.Select(r => $"<color=#{r.Hex}>{r.Name}</color>"));

    // A few of the game's names carry their colon already ("Hp/Mana: ").
    private static string Label(string name)
    {
        var trimmed = name.TrimEnd();
        return trimmed.EndsWith(":", System.StringComparison.Ordinal) ? trimmed : trimmed + ":";
    }
}
