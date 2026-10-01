using System;
using System.Collections.Generic;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Ui;

/// <summary>
/// A mouse button a key binding takes, by its Unity name: Mouse0 left, Mouse1 right, Mouse2
/// middle, Mouse3 to Mouse6 the side buttons. The game's page reports a press as the browser
/// numbers it, and the game's browser reports a side button as a left one, so the page only asks
/// (<c>key.mouse</c>) and the game names the button it holds, as its own hotkey options do. With
/// none held it takes the page's numbers.
/// </summary>
public static class KeyBindingMouse
{
    /// <summary>The buttons the game checks, the side buttons first: their press reaches the page as a left one.</summary>
    public static readonly IReadOnlyList<string> HeldOrder = new[] { "Mouse3", "Mouse4", "Mouse5", "Mouse6", "Mouse2", "Mouse1", "Mouse0" };

    /// <summary>
    /// The page's numbers as a Unity name, or null: <paramref name="which"/> 1 left, 2 middle, 3
    /// right; else <paramref name="button"/> 0 left, 1 middle, 2 right, 3 and 4 the side buttons.
    /// </summary>
    public static string? FromPage(int? which, int? button)
    {
        if (button == 3) { return "Mouse3"; }
        if (button == 4) { return "Mouse4"; }
        switch (which)
        {
            case 1: return "Mouse0";
            case 2: return "Mouse2";
            case 3: return "Mouse1";
        }
        switch (button)
        {
            case 0: return "Mouse0";
            case 1: return "Mouse2";
            case 2: return "Mouse1";
            default: return null;
        }
    }

    /// <summary>
    /// The binding's change event for a <c>key.mouse</c> message: the first button the game holds,
    /// else the page's; null when the message names no binding or no button.
    /// </summary>
    public static string? Event(string json, Func<string, bool> held)
    {
        if (JsonTree.Parse(json) is not IReadOnlyDictionary<string, object?> press) { return null; }
        var page = JsonTree.Str(press, "page");
        var wid = JsonTree.Str(press, "wid");
        if (page == null || wid == null) { return null; }
        var name = HeldOrder.FirstOrDefault(held) ?? FromPage(Number(press, "which"), Number(press, "button"));
        if (name == null) { return null; }
        return Json.Write(new Dictionary<string, object?> { ["op"] = "event", ["page"] = page, ["wid"] = wid, ["kind"] = "change", ["value"] = name });
    }

    private static int? Number(IReadOnlyDictionary<string, object?> press, string key) =>
        int.TryParse(JsonTree.Str(press, key), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null;
}
