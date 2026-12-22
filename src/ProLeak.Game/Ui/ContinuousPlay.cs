using Assets.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// Continuous play in a local game: waves come on a timer and players build during the fight. The
/// game hides its building grid when a fight starts. While the server reports continuous play
/// (core/continuous), the grid is shown again.
/// </summary>
internal static class ContinuousPlay
{
    private static bool _on;
    private static bool _hooked;
    private static bool _due;

    /// <summary>The server reports continuous play. The fight may already be on (a player rejoined).</summary>
    public static void Told()
    {
        _on = true;
        _due = true;
        if (_hooked) { return; }
        _hooked = true;
        HudApi.OnPostSetHudTheme += _ => _due = _on;
    }

    /// <summary>The game was left.</summary>
    public static void Forget()
    {
        _on = false;
        _due = false;
    }

    /// <summary>Main thread, each frame: shows the grid after the game changed its phase.</summary>
    public static void Tick()
    {
        if (!_due) { return; }
        _due = false;
        EnvironmentApi.EnableGridOverlay(enabled: true);
    }
}
