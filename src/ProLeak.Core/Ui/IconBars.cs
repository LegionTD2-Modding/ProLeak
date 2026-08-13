namespace ProLeak.Core.Ui;

/// <summary>
/// Which unit's bars a fighter's icon laid on its lane stands for while Tab shows every lane: the
/// fighter's while it fights, its tower's otherwise. The icon carries no bar.
/// </summary>
public static class IconBars
{
    /// <summary>The unit the bars follow: the tower's fighter while one is out (<paramref name="fighterOut"/>), else the tower.</summary>
    public static short Follows(short tower, short fighter, bool fighterOut) => fighterOut && fighter >= 0 ? fighter : tower;
}
