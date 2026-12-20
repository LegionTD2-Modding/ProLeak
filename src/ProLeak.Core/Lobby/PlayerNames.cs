using System.Linq;

namespace ProLeak.Core.Lobby;

/// <summary>
/// Player names as the game's HUD can show them. Some of its views draw a name as HTML, and its
/// text markup starts with <c>|</c>, so a name keeps every other character.
/// </summary>
public static class PlayerNames
{
    private const string Markup = "<>&\"'|";
    private const string Unnamed = "Player";

    public static string Clean(string? name)
    {
        var clean = new string((name ?? "").Where(c => Markup.IndexOf(c) < 0).ToArray()).Trim();
        return clean.Length > 0 ? clean : Unnamed;
    }
}
