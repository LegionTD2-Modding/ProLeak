using System;
using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// What a spectator hears when the game ends in the overview, which shows both sides' banners: the
/// victory music and announcer, whichever side the recorded player was on. Out of the overview the
/// game plays the recorded player's result (its HudSounds), as its other end effects (which king
/// falls) do.
/// </summary>
public static class EndSounds
{
    // The game's defeat sounds (a HUD sound's name, or a music path) and its victory ones.
    private static readonly Dictionary<string, string> Victory = new(StringComparer.Ordinal)
    {
        ["defeat"] = "victory", ["defeat-pirate"] = "victory-pirate", ["Sounds/Music/Defeat"] = "Sounds/Music/Victory",
    };

    /// <summary>The sound played in place of <paramref name="sound"/>.</summary>
    public static string Heard(string sound, bool spectator) => spectator && Victory.TryGetValue(sound, out var won) ? won : sound;
}
