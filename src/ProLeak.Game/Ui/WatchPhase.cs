using aag.Natives.Api;

namespace ProLeak.Game.Ui;

/// <summary>
/// Whether a watched game shows a fight or a build phase, as every viewer's client keeps it: a
/// fight from the start of its wave (the game's day) to the next build phase. The game's HUD theme
/// turns back to night only for the player whose wave marker shows, so a spectator's stays on day
/// from the first fight on and cannot tell the phases apart.
/// </summary>
internal static class WatchPhase
{
    public static bool Fight => VisibilityApi.CachedIsBattlePhase;
}
