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
    public static readonly (int Percent, int Red, int Green, int Blue)[] Stops =
    {
        (25, 0x1A, 0x98, 0x50), (20, 0x3D, 0xA6, 0x6A), (15, 0x69, 0xB5, 0x82), (5, 0xA1, 0xC9, 0xAA), (0, 0xA0, 0xA0, 0xA0),
        (-10, 0xD9, 0x8B, 0x82), (-15, 0xD6, 0x6C, 0x60), (-20, 0xD3, 0x4C, 0x3D), (-25, 0xD7, 0x30, 0x27),
    };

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
        var p = Math.Max(Stops[Stops.Length - 1].Percent, Math.Min(Stops[0].Percent, percent));
        for (var i = 0; i < Stops.Length - 1; i++)
        {
            var (hi, lo) = (Stops[i], Stops[i + 1]);
            if (p > hi.Percent || p < lo.Percent) { continue; }
            var t = Convert.ToDouble(hi.Percent - p) / (hi.Percent - lo.Percent);
            return Hex(Mix(hi.Red, lo.Red, t)) + Hex(Mix(hi.Green, lo.Green, t)).Substring(1) + Hex(Mix(hi.Blue, lo.Blue, t)).Substring(1);
        }
        return "#ffffff";
    }

    private static int Mix(int from, int to, double t) => Convert.ToInt32(Math.Round(from + (to - from) * t));

    private static string Hex(int value) => "#" + value.ToString("x2", CultureInfo.InvariantCulture);

    // As the game's relative bonus percent: the distance from 1 in whole percents, signed by whom it helps.
    private static int Signed(float multiplier, bool invert)
    {
        var percent = Convert.ToInt32(Math.Round(Math.Abs(1f - multiplier) * 100f));
        var helps = multiplier > 1f ? !invert : invert;
        return multiplier == 1f ? 0 : helps ? percent : -percent;
    }
}
