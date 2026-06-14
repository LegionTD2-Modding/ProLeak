using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ProLeak.Game.LocalServer;

/// <summary>
/// The local server's ports of game helpers that hold no game state, checked against the game's
/// own helpers on the same input: the ports run in local games, and a mismatch is logged.
/// </summary>
public static partial class NativeChecks
{
    private const int MostListed = 10;

    /// <summary>
    /// Compares <paramref name="port"/> and <paramref name="native"/> on each key: a line per
    /// mismatch (at most ten), then the count. A native that throws counts as a mismatch.
    /// </summary>
    public static IReadOnlyList<string> Compare(string name, IEnumerable<string> keys, Func<string, float> port, Func<string, float> native, float tolerance)
    {
        var lines = new List<string>();
        var count = 0;
        var differ = 0;
        foreach (var key in keys)
        {
            count++;
            var p = port(key);
            string? n;
            try
            {
                var value = native(key);
                n = Math.Abs(value - p) <= tolerance ? null : value.ToString("R", CultureInfo.InvariantCulture);
            }
            catch (Exception e)
            {
                n = e.GetType().Name + ": " + e.Message;
            }
            if (n == null) { continue; }
            differ++;
            if (lines.Count < MostListed) { lines.Add($"LOCAL native check {name}: {key} port {p.ToString("R", CultureInfo.InvariantCulture)} game {n}"); }
        }
        lines.Add($"LOCAL native check {name}: {differ}/{count} differ");
        return lines;
    }

    /// <summary>The fighters a Mastermind offer holds, as the game's autopicker expects at least.</summary>
    public const int OfferSize = 10;

    /// <summary>
    /// The autopick check's input: <paramref name="count"/> offers of <see cref="OfferSize"/> drawn
    /// in turn from <paramref name="pool"/> (the fighters the game offers: buildable and enabled),
    /// each keyed by its first <paramref name="sixesEach"/> sixes as <c>offer:six</c>. None when the
    /// pool cannot fill an offer.
    /// </summary>
    public static (IReadOnlyList<IReadOnlyList<string>> Offers, IReadOnlyList<string> Keys) AutoPickCases(IReadOnlyList<string> pool, int count, int sixesEach)
    {
        var distinct = pool.Distinct().ToList();
        if (distinct.Count < OfferSize) { return (Array.Empty<IReadOnlyList<string>>(), Array.Empty<string>()); }
        var offers = new List<IReadOnlyList<string>>();
        for (var i = 0; i < count; i++) { offers.Add(Enumerable.Range(0, OfferSize).Select(j => distinct[(i * OfferSize + j) % distinct.Count]).ToList()); }
        var keys = offers.SelectMany((o, i) => Sixes(o).Take(sixesEach).Select(six => i.ToString(CultureInfo.InvariantCulture) + ":" + string.Join(",", six))).ToList();
        return (offers, keys);
    }

    /// <summary>Every six of <paramref name="offer"/>, in a stable order.</summary>
    public static IEnumerable<IReadOnlyList<string>> Sixes(IReadOnlyList<string> offer)
    {
        var n = offer.Count;
        for (var mask = 0; mask < 1 << n; mask++)
        {
            if (Bits(mask) != 6) { continue; }
            yield return Enumerable.Range(0, n).Where(i => (mask & (1 << i)) != 0).Select(i => offer[i]).ToList();
        }
    }

    private static int Bits(int v)
    {
        var c = 0;
        for (; v != 0; v &= v - 1) { c++; }
        return c;
    }
}
