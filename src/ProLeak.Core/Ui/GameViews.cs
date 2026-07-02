using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The game's views (HudApi.LoadView) and whether a game goes on behind them. The views that
/// mean its game is over or not begun are listed; any other (the game itself, the options, the
/// codex, the store, a profile) opens over the game, which goes on.
/// </summary>
public static class GameViews
{
    private static readonly HashSet<string> OutOfGame = new(System.StringComparer.Ordinal)
    {
        "launcher", "postgame", "loading", "gateway", "pregame", "loggingin", "modevoting", "custom", "campaign", "tutorial",
    };

    /// <summary>Whether a game goes on with the game's view <paramref name="view"/>: until the game is left.</summary>
    public static bool GameGoesOn(string? view) => !string.IsNullOrEmpty(view) && !OutOfGame.Contains(view!);
}
