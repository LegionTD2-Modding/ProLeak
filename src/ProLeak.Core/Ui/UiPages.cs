using System;
using System.Collections.Generic;

namespace ProLeak.Core.Ui;

/// <summary>
/// The game's pages ProLeak serves its own copy of, beside the original in the game's UI folder:
/// the HUD (with ProLeak's scripts) and the sends shown over each lane's cave (counted).
/// </summary>
public static class UiPages
{
    /// <summary>Each game page, and the name of ProLeak's copy beside it.</summary>
    public static readonly IReadOnlyList<(string Page, string Copy)> All = new[]
    {
        ("gateway.html", "proleak_gateway.html"),
        ("mercenaryicons.html", "proleak_mercenaryicons.html"),
    };

    private const string CavePage = "mercenaryicons.html";

    /// <summary>
    /// The page a view loads in place of <paramref name="page"/> (a path or URL), or null to keep
    /// it; the cave's sends keep the game's page unless <paramref name="countCaveSends"/>.
    /// </summary>
    public static string? Redirect(string? page, bool countCaveSends = true)
    {
        if (page == null) { return null; }
        foreach (var (name, copy) in All)
        {
            if (name == CavePage && !countCaveSends) { continue; }
            if (page.EndsWith("/" + name, StringComparison.Ordinal)) { return page.Substring(0, page.Length - name.Length) + copy; }
        }
        return null;
    }
}
