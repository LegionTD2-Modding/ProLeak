using System.Collections.Generic;

namespace ProLeak.Core.Requests;

/// <summary>
/// The game state the request checks read, as the client holds it when a request is edited. Each
/// member reads the state when called. A member throws when the state it reads is not there (a
/// unit that is gone), and the check then refuses the edit.
/// </summary>
public interface IRequestFacts
{
    /// <summary>The slot of the player this client controls.</summary>
    int LocalPlayer { get; }

    /// <summary>Why request edits are off (no game, a game version whose members changed), or null.</summary>
    string? Off { get; }

    bool UnitExists(int unit);
    int OwnerOf(int unit);
    string TypeOf(int unit);
    IReadOnlyList<string> UnitsSold(int unit);
    IReadOnlyList<string> UnitsTrained(int unit);

    /// <summary>The researches the HUD offers this player now (its king's upgrades among them).</summary>
    IReadOnlyList<string> ResearchesOffered();

    /// <summary>The ids of the units this player owns.</summary>
    IReadOnlyList<int> OwnUnits();

    /// <summary>The game's own check of a unit purchase: an ActionRequirement name, "Ready" when allowed.</summary>
    string CanAffordUnit(int builder, string type);

    /// <summary>The game's own check of a research purchase: an ActionRequirement name, "Ready" when allowed.</summary>
    string CanAffordResearch(string research, int level);

    int ResearchLevel(string research);
    bool CanSell(int unit);
    bool CanDowngrade(int unit);
    bool CanTakeSpell(int unit);
    IReadOnlyList<string> AbilitiesOf(int unit);

    /// <summary>The legion spells offered to this player now.</summary>
    IReadOnlyList<string> SpellChoices();

    IReadOnlyList<string> SubSpells(string spell);

    /// <summary>The Mastermind playstyles offered to this player now, by id.</summary>
    IReadOnlyList<string> MastermindChoices();

    /// <summary>How many fighters a Lock-in pick names now: the count the server's prompt asks for, else the window's.</summary>
    int LockInPicks();

    /// <summary>The fighters the Lock-in window lists.</summary>
    IReadOnlyList<string> LockInFighters();

    /// <summary>The playstyles this player's saved settings leave out of a Megamind pick, by the game's numbers.</summary>
    IReadOnlyList<int> MegamindExclusions();

    /// <summary>The status the HUD gives each playstyle of the open playstyle window, by id (see <see cref="MastermindStatus"/>).</summary>
    IReadOnlyDictionary<string, int> PlaystyleStatuses();

    /// <summary>
    /// The key and arguments of the signal the HUD sends when this player right-clicks the button
    /// of a unit type ("units") or a research ("researches"), or null when the HUD shows no such button.
    /// </summary>
    (string Key, IReadOnlyList<string> Args)? HudSignal(string module, string id);

    /// <summary>Whether a map point is inside the map, by the game's own bounds test.</summary>
    bool OnMap(float x, float z);

    /// <summary>The emote slots this player can send: the shown wheel emotes they own, and their game coach's.</summary>
    IReadOnlyList<int> EmotesOffered();

    string EmoteAnimation(int index);

    /// <summary>The chat text as the game's banned-word filter leaves it.</summary>
    string ChatFiltered(string text);
}
