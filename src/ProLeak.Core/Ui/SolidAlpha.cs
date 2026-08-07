using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// A faint picture of the game made solid: its opacity is stretched so its most opaque pixels
/// become fully opaque, the soft edges keep their shading, and the faint specks around the shape
/// stay too faint to see. The game draws its white crossed swords and shield at about a third of
/// full opacity (its HUD lays them over a dark plate), and its arrows with soft edges.
/// </summary>
public static class SolidAlpha
{
    /// <summary>
    /// The game's pictures ProLeak's UI shows solid, from the game's UI folder: the crossed swords
    /// (a fight), the shield (a build phase) and the arrows (the previous and next wave).
    /// </summary>
    public static readonly IReadOnlyList<string> UiPictures = new[]
    {
        "hud/img/ui/attack_wht.png", "hud/img/ui/defense_wht.png",
        "hud/img/small-icons/left-arrow.png", "hud/img/small-icons/right-arrow.png",
    };

    /// <summary>
    /// Where ProLeak's UI folder (<paramref name="folder"/>, under the game's UI folder) keeps the
    /// solid copy of <paramref name="picture"/>, a path under the game's UI folder: the address the
    /// UI shows it at.
    /// </summary>
    public static string Address(string folder, string picture) => folder + "/solid/" + HudPictures.Path(picture).Substring("hud/img/".Length);

    /// <summary>Makes every pixel of <paramref name="rgba"/> (4 bytes a pixel) fully opaque or clear, in place.</summary>
    public static void Apply(byte[] rgba)
    {
        for (var i = 3; i < rgba.Length; i += 4)
        {
            if (rgba[i] != 0) { rgba[i] = 255; }
        }
    }
}
