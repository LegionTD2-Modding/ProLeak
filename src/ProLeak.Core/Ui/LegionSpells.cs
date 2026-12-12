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
    // The game gives a ranged fighter these abilities' ranged forms in place of the melee ones the
    // map links to the spell.
    private static readonly IReadOnlyDictionary<string, string> RangedForms = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["villainy_ability_id"] = "villainy_ranged_ability_id",
        ["villain_melee_boss_ability_id"] = "villainy_ranged_boss_ability_id",
        ["pulverize_melee_ability_id"] = "pulverize_ranged_ability_id",
        ["executioner_melee_ability_id"] = "executioner_ranged_ability_id",
    };

    /// <summary>
    /// The abilities a spell leaves on its fighter, from its fighter ability's linked abilities
    /// (<paramref name="linked"/>): each of them, then the ranged form of each that has one.
    /// </summary>
    public static IReadOnlyList<string> Marks(IEnumerable<string> linked)
    {
        var marks = linked.ToList();
        marks.AddRange(marks.Where(RangedForms.ContainsKey).Select(a => RangedForms[a]).Where(r => !marks.Contains(r)).ToList());
        return marks;
    }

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

/// <summary>
/// Where the strip of legion spells placed on a fighter stands on its ground icon: each spell a
/// square, the first at the icon's top right, the others leftward. Grown, the squares are larger
/// and the strip reaches past the icon's top and right by half of what it grew, a quarter of its
/// size when twice as large, so it still stands mostly on its fighter.
/// </summary>
public readonly struct SpellPlace
{
    private SpellPlace(float side, float right, float bottom)
    {
        Side = side;
        Right = right;
        Bottom = bottom;
    }

    /// <summary>Each spell's side.</summary>
    public float Side { get; }
    /// <summary>The strip's right edge, from the icon's left.</summary>
    public float Right { get; }
    /// <summary>The strip's bottom edge, from the icon's foot.</summary>
    public float Bottom { get; }

    /// <summary>
    /// The strip of <paramref name="count"/> spells, each <paramref name="side"/> a side, on an
    /// icon <paramref name="width"/> by <paramref name="height"/>, its squares <paramref name="grown"/>
    /// times as large.
    /// </summary>
    public static SpellPlace Of(float width, float height, float side, int count, float grown)
    {
        var big = side * grown;
        var past = (big - side) / 2f;
        return new SpellPlace(big, width + count * past, height + past - big);
    }
}
