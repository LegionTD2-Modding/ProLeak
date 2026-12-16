using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProLeak.Core.World;

/// <summary>How the game names things the world reader reports.</summary>
public static class GameIds
{
    /// <summary>
    /// The masterminds data entity of a chosen playstyle (the game's MastermindVariant name), or
    /// "" when none is chosen yet. The game builds it the same way: snake case plus "_mastermind_id".
    /// </summary>
    public static string Mastermind(string variant) =>
        variant.Length == 0 || variant == "None" ? "" : Snake(variant) + "_mastermind_id";

    /// <summary>
    /// Whether a unit present in the world is alive. The client never fills the game's alive cache,
    /// so this reads the Dead flag and the unit's health; a unit without health (a builder) is alive.
    /// </summary>
    public static bool Alive(bool dead, float hp, float maxHp) => !dead && (hp > 0 || maxHp <= 0);

    // The game's own table for a player whose opponent the server has not set yet.
    private static readonly ushort[] Fallback = { 0, 5, 6, 7, 8, 2, 1, 4, 3 };

    private const ushort NoPlayer = 0;

    private static bool Unset(ushort slot) => slot == 0 || slot == ushort.MaxValue;

    /// <summary>The player <paramref name="player"/> sends mercenaries to (the game's DefenderPlayer).</summary>
    public static ushort Attacked(ushort player, ushort set) =>
        !Unset(set) ? set : player < Fallback.Length ? Fallback[player] : NoPlayer;

    /// <summary>The player who sends mercenaries to <paramref name="player"/> (the game's AttackerPlayer).</summary>
    public static ushort Attacker(ushort player, ushort set)
    {
        if (!Unset(set)) { return set; }
        var i = Array.IndexOf(Fallback, player);
        return i > 0 ? Convert.ToUInt16(i) : NoPlayer;
    }

    /// <summary>
    /// The rerolls a player made, from their roll's values in order (the game's Rolls timeline,
    /// fighter ids joined by commas). A reroll is a roll that brings in a fighter the one before
    /// lacked: a Mastermind's first pick keeps six of the fighters its window offered (the game
    /// sets those as the roll first) and brings none. An empty roll is skipped.
    /// </summary>
    public static int Rerolls(IEnumerable<string> rolls)
    {
        HashSet<string>? before = null;
        var count = 0;
        foreach (var raw in rolls)
        {
            if (raw.Length == 0) { continue; }
            var now = new HashSet<string>(raw.Split(','), StringComparer.Ordinal);
            if (before != null && !now.IsSubsetOf(before)) { count++; }
            before = now;
        }
        return count;
    }

    /// <summary>A game enum name in snake case, as the game spells its ids: OnMyWay becomes on_my_way.</summary>
    public static string Snake(string name)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (i > 0 && c >= 'A' && c <= 'Z') { sb.Append('_'); }
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    /// <summary>A snake case id back as the game enum name it came from: on_my_way becomes OnMyWay.</summary>
    public static string Pascal(string snake)
    {
        var sb = new StringBuilder();
        var upper = true;
        foreach (var c in snake)
        {
            if (c == '_') { upper = true; continue; }
            sb.Append(upper ? char.ToUpperInvariant(c) : c);
            upper = false;
        }
        return sb.ToString();
    }

    /// <summary>
    /// Whether the game hiding a tower is a sale. A snapshot reset hides every unit with tick -1, and
    /// an enemy tower leaves view whenever its lane goes dark; only your team's towers stay in view.
    /// </summary>
    public static bool IsSale(long tick, bool friendly) => tick >= 0 && friendly;
}
