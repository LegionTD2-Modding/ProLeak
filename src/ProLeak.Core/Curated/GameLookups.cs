using System;

namespace ProLeak.Core.Curated;

/// <summary>
/// What curated events need from the running game but cannot read from a message. The game layer
/// sets these at startup; the defaults answer as if no game were running.
/// </summary>
public static class GameLookups
{
    /// <summary>The slot of the player this client controls, or -1.</summary>
    public static Func<int> LocalPlayer { get; set; } = () => -1;

    /// <summary>The level a research reaches if bought now (its current level plus one).</summary>
    public static Func<string, int> NextLevel { get; set; } = _ => 0;

    /// <summary>The legion spell this player has chosen, or "".</summary>
    public static Func<string> ChosenSpell { get; set; } = () => "";

    /// <summary>The legion spell whose fighter ability is <c>ability</c>, or null.</summary>
    public static Func<string, string?> SpellOfAbility { get; set; } = _ => null;

    /// <summary>
    /// The unit type or research a description key belongs to, as ("units" or "researches", id), or
    /// null. Signals name what they are about by its description key only.
    /// </summary>
    public static Func<string, (string Module, string Id)?> ByDescription { get; set; } = _ => null;

    /// <summary>
    /// The icon and description key the HUD shows for a unit type ("units") or a research
    /// ("researches"), or null when the game has none.
    /// </summary>
    public static Func<string, string, (string Icon, string Description)?> HudItem { get; set; } = (_, _) => null;

    /// <summary>The game's name of a Mastermind playstyle by its number (2 is Greed), or "" for none.</summary>
    public static Func<int, string> Playstyle { get; set; } = _ => "";

    /// <summary>The game's number of a Mastermind playstyle by its name (Greed is 2), or -1 for none.</summary>
    public static Func<string, int> PlaystyleNumber { get; set; } = _ => -1;
}
