using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The game's views (HudApi.LoadView) and whether a game goes on behind them. The views that
/// mean its game is over or not begun are listed; any other (the game itself, the options, the
/// codex, the store, a profile) opens over the game, which goes on.
/// </summary>
public static class GameViews
{
    /// <summary>The view of the game itself.</summary>
    public const string Game = "game";

    private static readonly HashSet<string> OutOfGame = new(System.StringComparer.Ordinal)
    {
        "launcher", "postgame", "loading", "gateway", "pregame", "loggingin", "modevoting", "custom", "campaign", "tutorial",
    };

    // The views a game starts with, before its game view loads.
    private static readonly HashSet<string> Starting = new(System.StringComparer.Ordinal)
    {
        "loading", "pregame", "modevoting", "selectguaranteedroll", "mastermindvariants", "extragoldvariants",
    };

    /// <summary>Whether a game goes on with the game's view <paramref name="view"/>: until the game is left.</summary>
    public static bool GameGoesOn(string? view) => !string.IsNullOrEmpty(view) && !OutOfGame.Contains(view!);

    /// <summary>Whether <paramref name="view"/> is one a game starts with, before its game view loads.</summary>
    public static bool GameStarts(string? view) => view != null && Starting.Contains(view);

    /// <summary>Whether <paramref name="view"/> means the game is over or not begun (neither going on nor starting).</summary>
    public static bool GameOver(string? view) => !string.IsNullOrEmpty(view) && !GameGoesOn(view) && !GameStarts(view);

    /// <summary>The loading screen: a new game begins.</summary>
    public const string Loading = "loading";

    /// <summary>
    /// Whether a game goes on, followed view by view. A game begun keeps going through the views it
    /// opens again over itself: the legion pick (Shift+B in the Sandbox shows the pregame view) and
    /// the Mastermind pickers. The loading screen and the views outside a game end it.
    /// </summary>
    public sealed class Span
    {
        private bool _begun;

        /// <summary>Whether the game goes on behind <paramref name="view"/>, the game's view this frame.</summary>
        public bool Frame(string? view)
        {
            if (string.IsNullOrEmpty(view)) { return GameGoesOn(view); }
            if (view == Game) { _begun = true; }
            else if (view == Loading || GameOver(view)) { _begun = false; }
            return GameGoesOn(view) || (_begun && GameStarts(view));
        }
    }
}
