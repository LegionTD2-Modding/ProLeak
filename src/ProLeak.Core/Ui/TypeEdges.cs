using System;
using System.Globalization;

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
    public const int Full = 25;

    /// <summary>One edge: its percent signed by whom it helps, as written, and its colour (#rrggbb).</summary>
    public readonly struct Edge
    {
        public Edge(int percent)
        {
            Percent = percent;
        }

        /// <summary>Positive when it helps the unit, negative when it hurts, 0 when even.</summary>
        public int Percent { get; }

        public string Text => (Percent > 0 ? "+" : Percent < 0 ? "-" : "") + Math.Abs(Percent).ToString(CultureInfo.InvariantCulture) + "%";

        public string Color => Shade(Percent);
    }

    /// <summary>The unit's attack against the wave's armor, by the game's multiplier for the two.</summary>
    public static Edge Attack(float multiplier) => new(Signed(multiplier, invert: false));

    /// <summary>The wave's attack against the unit's armor, by the game's multiplier for the two.</summary>
    public static Edge Defense(float multiplier) => new(Signed(multiplier, invert: true));

    /// <summary>The colour of a signed percent (#rrggbb): a stop's own, mixed linearly between two, the end ones past them.</summary>
    public static string Shade(int percent)
    {
        var t = Math.Min(1.0, Math.Abs(percent) / Convert.ToDouble(Full));
        var faded = Convert.ToInt32(Math.Round((1.0 - t) * 255.0));
        var (r, g, b) = percent > 0 ? (faded, 255, faded) : percent < 0 ? (255, faded, faded) : (255, 255, 255);
        return "#" + r.ToString("x2", CultureInfo.InvariantCulture) + g.ToString("x2", CultureInfo.InvariantCulture) + b.ToString("x2", CultureInfo.InvariantCulture);
    }

    // As the game's relative bonus percent: the distance from 1 in whole percents, signed by whom it helps.
    private static int Signed(float multiplier, bool invert)
    {
        var percent = Convert.ToInt32(Math.Round(Math.Abs(1f - multiplier) * 100f));
        var helps = multiplier > 1f ? !invert : invert;
        return multiplier == 1f ? 0 : helps ? percent : -percent;
    }
}
