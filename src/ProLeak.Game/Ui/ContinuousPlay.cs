using System.Linq;
using aag.GameData.Actions;
using aag.Natives;
using aag.Natives.Api;
using Assets.Api;
using ProLeak.Core.Ui;

namespace ProLeak.Game.Ui;

/// <summary>
/// Continuous play in a local game: waves come on a timer and players build during the fight. The
/// game hides its building grid when a fight starts. While the server reports continuous play
/// (core/continuous), the grid is shown again, and a fighter the player selects on the field has its
/// upgrades and its sale on the bottom bar, as a placed one has in a build phase.
/// </summary>
internal static class ContinuousPlay
{
    private static bool _on;
    private static bool _hooked;
    private static bool _due;
    private static readonly FighterBar Bar = new();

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
        Bar.Forget();
    }

    /// <summary>
    /// Main thread, each frame: gives the bottom bar to the selected fighter or back to the builder,
    /// and shows the grid after the game changed its phase.
    /// </summary>
    public static void Tick()
    {
        if (_on)
        {
            var selected = HudApi.GetSavedHudSourceUnit(HudSection.Target);
            if (Bar.Next(selected, Sells(selected), HudApi.GetHudSourceUnit(HudSection.Dashboard), HudApi.GetHudShortcutUnit(HudShortcut.Home)) is { } unit)
            {
                HudApi.SetSavedHudSource(HudSection.Dashboard, unit);
            }
        }
        if (!_due) { return; }
        _due = false;
        EnvironmentApi.EnableGridOverlay(enabled: true);
    }

    // One of the player's units on the field that they can sell.
    private static bool Sells(short unit)
    {
        if (unit == FighterBar.None || !ValidationApi.UnitExists(unit)) { return false; }
        var properties = Snapshot.UnitProperties[unit];
        return properties.Active && properties.Owner == ClientApi.GetLocalPlayer()
            && properties.Kit.Abilities.Any(a => a.OrderString == OrderStrings.Sell);
    }
}
