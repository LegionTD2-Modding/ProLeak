using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// How a unit's attack and armor types fare against a wave's, as the game's unit tooltip reckons
/// them: the attack's damage against the wave's armor (more is better), and the damage the wave's
/// attack deals the unit's armor (less is better), each as a relative percent signed by whom it
/// helps (+ helps the unit), 0% when even. Its colour comes from <see cref="Stops"/>, mixed
/// between the two around it, the end ones past them.
/// </summary>
public static class TypeEdges
{
    /// <summary>Each signed percent's colour, from the most for the unit to the most against it.</summary>
    public const string Good = "#8ff110";
    public const string Bad = "#ff3333";

    /// <summary>One edge: its percent signed by whom it helps, as written, and its colour (#rrggbb).</summary>
    public readonly struct Edge
    {
        public Edge(string text, bool? good)
        {
            Text = text;
            Good = good;
        }

        public string Text { get; }
        public bool? Good { get; }

        /// <summary>Positive when it helps the unit, negative when it hurts, 0 when even.</summary>
        public string? Color => Good is { } g ? (g ? TypeEdges.Good : Bad) : null;
    }

    /// <summary>The unit's attack against the wave's armor, by the game's multiplier for the two.</summary>
    public static Edge Attack(float multiplier) => Of(multiplier, invert: false);

    /// <summary>The wave's attack against the unit's armor, by the game's multiplier for the two.</summary>
    public static Edge Defense(float multiplier) => Of(multiplier, invert: true);

    // As the game's relative bonus percent: the distance from 1 in whole percents, signed by whom it helps.
    private static Edge Of(float multiplier, bool invert)
    {
        var percent = Convert.ToInt32(Math.Round(Math.Abs(1f - multiplier) * 100f));
        if (multiplier > 1f) { return new Edge((invert ? "-" : "+") + percent + "%", !invert); }
        if (multiplier < 1f) { return new Edge((invert ? "+" : "-") + percent + "%", invert); }
        return new Edge("", null);
    }
}
