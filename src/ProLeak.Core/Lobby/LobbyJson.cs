using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Text;

namespace ProLeak.Core.Lobby;

/// <summary>The lobby as the Mods menu and the party bar draw it.</summary>
public static class LobbyJson
{
    /// <param name="avatar">A member's picture URL by Steam id; empty when there is none.</param>
    public static string Write(LobbyView view, Func<ulong, string> avatar) => Json.Write(new Dictionary<string, object?>
    {
        ["available"] = true,
        ["lobby"] = Id(view.Lobby),
        ["role"] = view.Role.ToString().ToLowerInvariant(),
        ["policy"] = view.Policy.ToString().ToLowerInvariant(),
        ["everyone_pauses"] = view.EveryonePauses,
        ["mode"] = view.Mode,
        ["running"] = view.GameRunning,
        ["rejoin"] = view.CanRejoin,
        ["update_to"] = view.UpdateTo,
        ["bots"] = view.Bots.ToList(),
        ["locked"] = view.Locked.ToList(),
        ["chat"] = view.Chat.Select<LobbyChat, object?>(c => new Dictionary<string, object?>
        {
            ["steam"] = Id(c.Steam), ["name"] = c.Name, ["text"] = c.Text, ["me"] = c.Steam == view.Me,
        }).ToList(),
        ["members"] = view.Members.Select<LobbyMember, object?>(m => new Dictionary<string, object?>
        {
            ["steam"] = Id(m.Steam), ["playfab"] = m.PlayFabId, ["name"] = m.Name, ["slot"] = m.Slot, ["team"] = m.Team.ToString().ToLowerInvariant(),
            ["state"] = MemberData.WriteState(m.State), ["leader"] = m.Leader, ["same_version"] = m.SameVersion, ["version"] = m.Version,
            ["avatar"] = avatar(m.Steam), ["me"] = m.Steam == view.Me,
        }).ToList(),
    });

    // Steam ids pass the 53 bits a JavaScript number holds exactly: they travel as strings.
    private static string Id(ulong id) => id.ToString(CultureInfo.InvariantCulture);
}
