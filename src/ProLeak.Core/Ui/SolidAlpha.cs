using System;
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

    /// <summary>
    /// The way the copies are made, kept with each cached copy: raised when <see cref="Apply"/>
    /// changes, so the copies made before are made again.
    /// </summary>
    public const int Format = 2;

    /// <summary>
    /// Stretches the opacity of <paramref name="rgba"/> (4 bytes a pixel), in place, so its most
    /// opaque pixel becomes fully opaque and each other keeps its share of that.
    /// </summary>
    public static void Apply(byte[] rgba)
    {
        var most = 0;
        for (var i = 3; i < rgba.Length; i += 4) { most = Math.Max(most, rgba[i]); }
        if (most == 0 || most == 255) { return; }
        for (var i = 3; i < rgba.Length; i += 4)
        {
            rgba[i] = Convert.ToByte((rgba[i] * 255 + most / 2) / most);
        }
    }
}
