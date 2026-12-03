using System.Collections.Generic;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Distribution;

/// <summary>The menu card that says an update was applied: its title and what the update changes.</summary>
public sealed class UpdateNotice
{
    private UpdateNotice(string header, string text, string? restart)
    {
        Header = header;
        Text = text;
        Restart = restart;
    }

    public string Header { get; }
    public string Text { get; }

    /// <summary>The label of the card's button that restarts the game, or null for a card without one.</summary>
    public string? Restart { get; }

    /// <summary>The UI's toast message: a card in the menus, in the update tone, that stays until the player closes it.</summary>
    public string ToastJson()
    {
        var card = new Dictionary<string, object?>
        {
            ["op"] = "toast", ["header"] = Header, ["text"] = Text, ["seconds"] = 15, ["until_closed"] = true, ["tone"] = "update",
        };
        if (Restart != null) { card["restart"] = Restart; }
        return Json.Write(card);
    }

    /// <summary>A plugin updated to <paramref name="version"/>: its notes, as approved.</summary>
    public static UpdateNotice ForPlugin(string name, RegistryVersion version) =>
        new($"{name} updated to {version.Version}", version.Notes, null);

    /// <summary>ProLeak updated to <paramref name="version"/>: it runs after a restart, which the card's button does.</summary>
    public static UpdateNotice ForCore(SemVer version) =>
        new($"ProLeak updated to {version}", "Restart the game to use it.", "Restart the game");
}
