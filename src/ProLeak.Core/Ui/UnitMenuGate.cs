namespace ProLeak.Core.Ui;

/// <summary>
/// Decides which right-clicks open the unit menu. A right-click normally opens the game's ping
/// wheel, and closing the wheel without a choice sends a ping; a click the menu takes skips both
/// the opening and the matching close, so no ping goes out. Main thread.
/// </summary>
public sealed class UnitMenuGate
{
    private bool _claimed;

    /// <summary>True while at least one plugin has a unit menu entry: Alt + right-click opens the menu.</summary>
    public bool Wanted { get; set; }

    /// <summary>True while at least one entry shows on a plain right-click.</summary>
    public bool RequireAlt { get; set; }

    /// <summary>
    /// Called as the game opens (<paramref name="enabled"/>) or closes the ping wheel with
    /// <paramref name="hovered"/> under the cursor (-1 for none). True lets the game go on;
    /// <paramref name="open"/> is the unit to show the menu for, or -1.
    /// </summary>
    public bool PingWheel(bool enabled, short hovered, bool altHeld, out short open)
    {
        open = -1;
        if (enabled)
        {
            // A close that never came (focus lost mid-click) must not swallow this wheel's close.
            _claimed = false;
            if (!Wanted || hovered < 0 || (RequireAlt && !altHeld)) { return true; }
            _claimed = true;
            open = hovered;
            return false;
        }
        if (!_claimed) { return true; }
        _claimed = false;
        return false;
    }
}
