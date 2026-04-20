using System.Text.RegularExpressions;

namespace ProLeak.Core.World;

/// <summary>
/// A player's name without the game's text markup: its codes (<c>|flag(fr)</c>,
/// <c>|c(ff0000):</c>, <c>|img(icons/x.png)</c>, <c>|r</c>, <c>|n</c>) and any HTML tag go, the
/// name itself stays.
/// </summary>
public static class StyledName
{
    private static readonly Regex Code = new(@"\|[a-z]+\([^)]*\):?|\|[rn]", RegexOptions.CultureInvariant);
    private static readonly Regex Tag = new("<[^>]*>", RegexOptions.CultureInvariant);

    public static string Plain(string? styled) => Tag.Replace(Code.Replace(styled ?? "", ""), "").Trim();
}
