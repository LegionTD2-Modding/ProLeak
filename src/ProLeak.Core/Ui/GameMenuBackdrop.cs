using System.Collections.Generic;
using ProLeak.Core.Logging;

namespace ProLeak.Core.Ui;

/// <summary>
/// The message that sets the game menu's background in a match. The game shows its main menu's
/// wallpaper behind the menu Escape opens and the menus opened from it, which hides the match; the
/// page draws a plain black background or that wallpaper, at this opacity, while they show
/// (ui/gamemenu.js).
/// </summary>
public static class GameMenuBackdrop
{
    public const string Op = "gamemenu.backdrop";

    /// <summary>The message for an opacity in percent, 0 to 100 (outside it, the nearest end), plain or the wallpaper.</summary>
    public static string Message(int percent, bool plain)
    {
        var clamped = percent < 0 ? 0 : percent > 100 ? 100 : percent;
        return ProLeak.Core.Text.Json.Write(new Dictionary<string, object?>
        {
            ["op"] = Op, ["id"] = LogHub.CoreSource + "/gamemenu", ["opacity"] = clamped / 100.0, ["plain"] = plain,
        });
    }
}
