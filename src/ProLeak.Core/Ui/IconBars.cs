namespace ProLeak.Core.Ui;

/// <summary>
/// The mana bar along the foot of each fighter's icon laid on its lane while Tab shows every lane,
/// in place of the game's bars over the units: the fighter's while it fights, its tower's
/// otherwise. A unit without mana has none, and so does one whose mana starts each wave the
/// same (<see cref="Progresses"/>).
/// </summary>
public static class IconBars
{
    /// <summary>How full a bar is (0 to 1) for <paramref name="value"/> of <paramref name="most"/>; null without a most (no mana).</summary>
    public static double? Share(double value, double most) =>
        most > 0.0 && !double.IsNaN(value) ? System.Math.Max(0.0, System.Math.Min(1.0, value / most)) : null;

    /// <summary>The unit the bars follow: the tower's fighter while one is out (<paramref name="fighterOut"/>), else the tower.</summary>
    public static short Follows(short tower, short fighter, bool fighterOut) => fighterOut && fighter >= 0 ? fighter : tower;

    /// <summary>
    /// Whether a unit's mana tells how it has grown, so its bar shows: its fighter starts each wave
    /// with its tower's mana (a Mana Transfer ability: Angler, Bounty Hunter, Kingpin, Infiltrator,
    /// Orchid), or the map gives it no mana and what it has is its own progress. Any other unit
    /// starts each wave full, or at the share its Generator, Acrobatics or Aegis gives it.
    /// </summary>
    /// <param name="mapMana">The unit type's mana in the map (mp).</param>
    /// <param name="orders">The order strings of the unit type's abilities.</param>
    public static bool Progresses(double mapMana, System.Collections.Generic.IEnumerable<string> orders) =>
        mapMana <= 0.0 || System.Linq.Enumerable.Any(orders, o => o is "ManaTransferOnUpgrade" or "ManaTransferOnBecomesFighter");

    /// <summary>The mana bar's share of the icon's height.</summary>
    public const float ManaTall = 0.12f;
}
