using System;

namespace ProLeak.Core.Ui;

/// <summary>
/// Where a HUD picture lies under the game's UI folder. The game names most from its HUD's picture
/// folder ("icons/Proton.png", as a unit's icon path), and some from the UI folder itself
/// ("hud/img/icons/Proton.png", as a unit's HUD icon).
/// </summary>
public static class HudPictures
{
    private const string Folder = "hud/img/";

    /// <summary>The picture's path under the UI folder.</summary>
    public static string Path(string picture) => picture.StartsWith(Folder, StringComparison.Ordinal) ? picture : Folder + picture;
}
