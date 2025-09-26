using System.Text;

namespace ProLeak.Core.World;

/// <summary>How the game names things the world reader reports.</summary>
public static class GameIds
{
    /// <summary>
    /// The masterminds data entity of a chosen playstyle (the game's MastermindVariant name), or
    /// "" when none is chosen yet. The game builds it the same way: snake case plus "_mastermind_id".
    /// </summary>
    public static string Mastermind(string variant) =>
        variant.Length == 0 || variant == "None" ? "" : Snake(variant) + "_mastermind_id";

    /// <summary>A game enum name in snake case, as the game spells its ids: OnMyWay becomes on_my_way.</summary>
    public static string Snake(string name)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (i > 0 && c >= 'A' && c <= 'Z') { sb.Append('_'); }
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    /// <summary>
    /// Whether the game hiding a tower is a sale. A snapshot reset hides every unit with tick -1, and
    /// an enemy tower leaves view whenever its lane goes dark; only your team's towers stay in view.
    /// </summary>
    public static bool IsSale(long tick, bool friendly) => tick >= 0 && friendly;
}
