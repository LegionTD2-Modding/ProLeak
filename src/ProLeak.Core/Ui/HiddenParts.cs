using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Ui;

/// <summary>
/// The HUD parts the plugins hide (ui.hide_hud), followed from the messages sent to the game's
/// page. The page hides its own parts, and the game side asks here for the parts drawn outside it
/// (the sends' icons over each lane's cave). A part stays hidden while any plugin hides it.
/// </summary>
public sealed class HiddenParts
{
    /// <summary>The sends' icons the game shows over each lane's cave.</summary>
    public const string LaneMercenaries = "lane_mercenaries";

    private readonly Dictionary<string, HashSet<string>> _byId = new();

    /// <summary>A message on its way to the page: a plugin's hud.hide replaces that plugin's parts.</summary>
    public void Heard(string json)
    {
        if (UiProtocol.HudHide(json) is not { } hide) { return; }
        if (hide.Parts.Count == 0) { _byId.Remove(hide.Id); }
        else { _byId[hide.Id] = new HashSet<string>(hide.Parts); }
    }

    /// <summary>The game is left: the page forgets the hidden parts, and so does this.</summary>
    public void Clear() => _byId.Clear();

    /// <summary>Whether any plugin hides <paramref name="part"/>.</summary>
    public bool Hides(string part) => _byId.Values.Any(parts => parts.Contains(part));
}
