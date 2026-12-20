using System;
using System.Collections.Generic;
using System.Linq;

namespace ProLeak.Core.Lobby;

/// <summary>Who may invite to the lobby.</summary>
public enum InvitePolicy
{
    Leader,
    All,
}

/// <summary>This player's place in a lobby.</summary>
public enum LobbyRole
{
    None,
    Leader,
    Member,
}

/// <summary>A counted member of the lobby, as every ProLeak in it shows them.</summary>
public sealed class LobbyMember
{
    public LobbyMember(ulong steam, string name, string playFabId, int slot, MemberState state, IReadOnlyList<PluginHeld> plugins, bool leader,
        string version, bool sameVersion)
    {
        Steam = steam;
        Name = name;
        PlayFabId = playFabId;
        Slot = slot;
        State = state;
        Plugins = plugins;
        Leader = leader;
        Version = version;
        SameVersion = sameVersion;
    }

    public ulong Steam { get; }
    public string Name { get; }
    public string PlayFabId { get; }
    /// <summary>The member's slot, 1 to 8, or 0 with no team.</summary>
    public int Slot { get; }

    public Team Team => MemberData.TeamOf(Slot);
    public MemberState State { get; }
    public IReadOnlyList<PluginHeld> Plugins { get; }
    public bool Leader { get; }

    /// <summary>The member's ProLeak version.</summary>
    public string Version { get; }

    /// <summary>The member plays the lobby's ProLeak version.</summary>
    public bool SameVersion { get; }
}

/// <summary>A lobby as this player sees it: one value the Mods page, the cards and the party bar all draw.</summary>
public sealed class LobbyView
{
    public LobbyView(ulong lobby, ulong me, LobbyRole role, InvitePolicy policy, IReadOnlyList<LobbyMember> members, string mode, string startToken,
        bool records, bool canRejoin, string? updateTo, IReadOnlyList<int>? bots = null, IReadOnlyList<int>? locked = null,
        IReadOnlyList<LobbyChat>? chat = null, bool everyonePauses = true)
    {
        EveryonePauses = everyonePauses;
        Bots = bots ?? Array.Empty<int>();
        Locked = locked ?? Array.Empty<int>();
        Chat = chat ?? Array.Empty<LobbyChat>();
        Lobby = lobby;
        Me = me;
        Role = role;
        Policy = policy;
        Members = members;
        Mode = mode;
        StartToken = startToken;
        Records = records;
        CanRejoin = canRejoin;
        UpdateTo = updateTo;
    }

    /// <summary>No lobby.</summary>
    public static readonly LobbyView None = new(0, 0, LobbyRole.None, InvitePolicy.Leader, Array.Empty<LobbyMember>(), "", "", false, false, null);

    public ulong Lobby { get; }
    public ulong Me { get; }
    public LobbyRole Role { get; }
    public InvitePolicy Policy { get; }

    /// <summary>Every player may pause the leader's game; when false, only the leader may.</summary>
    public bool EveryonePauses { get; }

    /// <summary>The counted members, in the order they joined.</summary>
    public IReadOnlyList<LobbyMember> Members { get; }

    /// <summary>The mode the leader's game plays (<c>plugin:name</c>) while it runs.</summary>
    public string Mode { get; }

    /// <summary>The leader's current game start; empty between games.</summary>
    public string StartToken { get; }

    public bool GameRunning => StartToken.Length > 0;
    public bool Records { get; }

    /// <summary>The leader's game runs with a seat for this member, who is in the menus.</summary>
    public bool CanRejoin { get; }

    /// <summary>The lobby's ProLeak version when this player plays another; null otherwise.</summary>
    public string? UpdateTo { get; }

    /// <summary>The slots the leader gave to bots, in order.</summary>
    public IReadOnlyList<int> Bots { get; }

    /// <summary>The slots the leader locked, in order.</summary>
    public IReadOnlyList<int> Locked { get; }

    /// <summary>The lobby chat's last lines, oldest first.</summary>
    public IReadOnlyList<LobbyChat> Chat { get; }

    /// <summary>This player's own entry, if counted.</summary>
    public LobbyMember? Mine => Members.FirstOrDefault(m => m.Steam == Me);

    /// <summary>Equal for views that draw the same.</summary>
    public string Key() => string.Join("|", new object?[] { Lobby, Me, Role, Policy, EveryonePauses, Mode, StartToken, Records, CanRejoin, UpdateTo, MemberData.WriteSlots(Bots),
            MemberData.WriteSlots(Locked), Chat.Count == 0 ? 0 : Chat[Chat.Count - 1].Seq }
        .Concat(Members.Select(m => string.Join(";", m.Steam, m.Name, m.PlayFabId, m.Slot, m.State, m.Leader, m.Version, m.SameVersion,
            MemberData.WritePlugins(m.Plugins)))));
}

/// <summary>The leader asks this player to install a plugin for a mode.</summary>
public sealed class InstallRequest
{
    public InstallRequest(string pluginId, string version, string modeId, ulong from)
    {
        PluginId = pluginId;
        Version = version;
        ModeId = modeId;
        From = from;
    }

    public string PluginId { get; }
    public string Version { get; }
    public string ModeId { get; }
    public ulong From { get; }

    /// <summary>The answer in "yes PLUGIN" or "no PLUGIN" when it names this request's plugin; null otherwise.</summary>
    public bool? Answers(string answer) =>
        answer == "yes " + PluginId ? true : answer == "no " + PluginId ? false : null;
}
