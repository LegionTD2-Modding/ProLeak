using System.Globalization;

namespace ProLeak.Core.Recording;

/// <summary>
/// What the chat answers to a typed playback command (<see cref="PlaybackCommands"/>): what it did
/// and the command that undoes it.
/// </summary>
public static class PlaybackReplies
{
    /// <summary>
    /// The line for the control <paramref name="op"/>, now on or off (<paramref name="on"/>), at the
    /// speed <paramref name="rate"/> for a rate; null for one the screen answers itself.
    /// </summary>
    public static string? Line(string op, bool on, float rate) => op switch
    {
        "autotab" => on ? "Autotab on: in the overview every lane shows through each build phase. -autotab turns it off."
            : "Autotab off: Tab shows every lane until pressed again. -autotab turns it back on.",
        "autoview" => on ? "Autoview on: the view switches as the replay settings say at each build phase and fight. -autoview turns it off."
            : "Autoview off: the view stays as you set it. -autoview turns it back on.",
        "timeline" => on ? "Timeline shown. -timeline hides it." : "Timeline hidden. -timeline shows it.",
        "numbers" => on ? "Gold, healing and damage numbers shown. -numbers hides them." : "Gold, healing and damage numbers hidden. -numbers shows them.",
        "orthographic" => on ? "The cameras look straight down. -perspective goes back to the game's view."
            : "The cameras are back to the game's view. -orthographic looks straight down.",
        "cameras" => on ? "Camera tool shown for this game. -cameras hides it." : "Camera tool hidden. -cameras shows it again.",
        "overview" => on ? "Overview. -standard goes back to the standard view." : "Standard view. -overview goes back to the overview.",
        "pause" => on ? "Paused. -resume plays on." : "Playing. -pause stops.",
        "rate" => rate == 1f ? "Normal speed." : $"Speed {rate.ToString(CultureInfo.InvariantCulture)}x. -speed 1 plays at normal speed.",
        _ => null,
    };
}
