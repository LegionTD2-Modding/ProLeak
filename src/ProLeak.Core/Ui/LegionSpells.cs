using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// A legion spell that goes on a fighter, as the map's tables describe it: the ability that places
/// it (<c>powerupfighterability</c>), the abilities it leaves on the fighter it is placed on (that
/// ability's linked abilities) and the buff it gives that fighter (the ability's caster buff).
/// </summary>
public sealed class FighterSpell
{
    public FighterSpell(string spell, string ability, IReadOnlyCollection<string> marks, string buff)
    {
        Spell = spell;
        Ability = ability;
        Marks = marks;
        Buff = buff;
    }

    public string Spell { get; }
    public string Ability { get; }
    public IReadOnlyCollection<string> Marks { get; }
    public string Buff { get; }
}

/// <summary>
/// Which legion spells a player and each of their fighters have. A player picks one in a game; a
/// special mode can hand out more (Superhero after waves 6 and 16, Mini &amp; Wumbo four at the
/// start), each as the ability that places it, given to every tower of the player until it is
/// placed on one. A spell placed on a fighter stays on it as the abilities and the buff it leaves.
/// </summary>
public static class LegionSpells
{
    /// <summary>
    /// The spells placed on a unit with <paramref name="abilities"/> and <paramref name="buffs"/>,
    /// in the order of <paramref name="spells"/>. The ability that places a spell does not count:
    /// every tower carries it until the spell is placed.
    /// </summary>
    public static IReadOnlyList<string> On(IEnumerable<string> abilities, IEnumerable<string> buffs, IReadOnlyList<FighterSpell> spells)
    {
        var has = new HashSet<string>(abilities, StringComparer.Ordinal);
        var wears = new HashSet<string>(buffs, StringComparer.Ordinal);
        return spells.Where(s => s.Marks.Any(has.Contains) || (s.Buff.Length > 0 && wears.Contains(s.Buff))).Select(s => s.Spell).ToList();
    }

    /// <summary>
    /// A player's spells: those they picked, in order, then each spell one of their units carries
    /// (<paramref name="units"/>: each unit's abilities and buffs), placed or still to place.
    /// </summary>
    public static IReadOnlyList<string> Of(IEnumerable<string> picked, IEnumerable<(IReadOnlyCollection<string> Abilities, IReadOnlyCollection<string> Buffs)> units,
        IReadOnlyList<FighterSpell> spells)
    {
        var all = new List<string>();
        foreach (var spell in picked.Where(s => s.Length > 0)) { if (!all.Contains(spell)) { all.Add(spell); } }
        var carried = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (abilities, buffs) in units)
        {
            foreach (var spell in On(abilities, buffs, spells)) { carried.Add(spell); }
            foreach (var s in spells.Where(s => s.Ability.Length > 0 && abilities.Contains(s.Ability))) { carried.Add(s.Spell); }
        }
        all.AddRange(spells.Select(s => s.Spell).Where(s => carried.Contains(s) && !all.Contains(s)));
        return all;
    }
}
