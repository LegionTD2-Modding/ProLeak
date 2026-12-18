using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// How every attack type fares against a wave's armor, and every armor type against its attack, the
/// best for the player first. Types that fare the same keep the order of <see cref="Attacks"/> and
/// <see cref="Armors"/>.
/// </summary>
public static class TypeChart
{
    public static readonly IReadOnlyList<string> Attacks = new[] { "Impact", "Pierce", "Pure", "Magic" };

    public static readonly IReadOnlyList<string> Armors = new[] { "Swift", "Natural", "Immaterial", "Fortified", "Arcane" };

    /// <summary>Each attack type with its percent against the armor, by the game's multiplier of each.</summary>
    public static IReadOnlyList<(string Type, int Percent)> Against(Func<string, float> multiplier) =>
        Ordered(Attacks, type => TypeEdges.Attack(multiplier(type)).Percent);

    /// <summary>Each armor type with its percent against the attack, by the game's multiplier of each.</summary>
    public static IReadOnlyList<(string Type, int Percent)> Under(Func<string, float> multiplier) =>
        Ordered(Armors, type => TypeEdges.Defense(multiplier(type)).Percent);

    private static IReadOnlyList<(string, int)> Ordered(IReadOnlyList<string> types, Func<string, int> percent) =>
        types.Select(t => (Type: t, Percent: percent(t))).OrderByDescending(t => t.Percent).ToList();
}
