using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Lobby;
using ProLeak.Core.Net;
using ProLeak.Core.Text;

namespace ProLeak.Game.Net;

/// <summary>
/// The ProLeak lobby at this player's game: the Steam lobby (<see cref="LobbySession"/>), the
/// relay that brings members into the leader's game (<see cref="LobbyRelay"/>), the members'
/// pictures, and the install the leader asked for. The Mods menu and the party bar read it as
/// JSON and act on it by name. Main thread.
/// </summary>
internal sealed class LobbyHub : IDisposable
{
    private readonly SteamLobbies _steam;
    private readonly Action<string> _tell;
    private readonly Func<bool> _inParty;
    private readonly Action _leaveParty;
    private readonly Dictionary<string, string> _avatars = new(StringComparer.Ordinal);
    private readonly HashSet<string> _avatarAsked = new(StringComparer.Ordinal);
    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

    /// <param name="installer">Installs what the leader asks for.</param>
    /// <param name="inParty">The player is in an official party with others.</param>
    /// <param name="leaveParty">Leaves the official party, as the party bar's Leave party does.</param>
    public LobbyHub(string version, Func<string> account, Func<IReadOnlyList<PluginHeld>> plugins, Func<MemberState> state, SavedLobby saved,
        IReadOnlyDictionary<string, (byte Tag, ushort Subject)> messages, Action<string> info, Action<string> tell,
        ILobbyInstaller installer, Func<bool> inParty, Action leaveParty)
    {
        _tell = tell;
        _inParty = inParty;
        _leaveParty = leaveParty;
        _steam = new SteamLobbies(version);
        Relay = new LobbyRelay(new SteamRelay(), version, account, messages, info, tell, () => Clock.ElapsedMilliseconds);
        Session = new LobbySession(_steam, version, account, plugins, state, saved, () => Clock.ElapsedMilliseconds, Environment.GetCommandLineArgs())
        {
            Installer = installer,
        };
        Session.Changed += view =>
        {
            AskAvatars(view);
            Relay.Follow(view);
            Changed?.Invoke();
        };
        Session.Joined += () =>
        {
            LeavePartyForLobby();
            Joined?.Invoke();
        };
        Session.InstallAsked += request =>
        {
            Pending = request;
            InstallAsked?.Invoke();
        };
        Session.Told += tell;
        Relay.Changed += () => Changed?.Invoke();
        _steam.PersonChanged += _ => PeopleChanged?.Invoke();
    }

    public LobbySession Session { get; }
    public LobbyRelay Relay { get; }

    /// <summary>The lobby or its game changed: the Mods menu and the party bar redraw.</summary>
    public event Action? Changed;

    /// <summary>A Steam friend's name or state changed: the open invite list shows it.</summary>
    public event Action? PeopleChanged;

    /// <summary>This player entered a lobby someone else leads.</summary>
    public event Action? Joined;

    /// <summary>The leader asked this player to install a plugin: see <see cref="Pending"/>.</summary>
    public event Action? InstallAsked;

    /// <summary>The install the leader asked for and this player has not answered yet.</summary>
    public InstallRequest? Pending { get; private set; }

    /// <summary>A mode's card for the lobby and the plugin it belongs to, by mode id; null for a mode that does not exist.</summary>
    public Func<string, (CardState Card, ModePlugin? Plugin)?> ModeCard { get; set; } = _ => null;

    public void Tick()
    {
        Session.Tick();
        Relay.Tick();
        // Members who joined before the game's views loaded get their picture once they have.
        if (_avatarsWaiting) { AskAvatars(Session.View); }
    }

    public string ViewJson() => LobbyJson.Write(Session.View, Avatar);

    /// <summary>The pending install as JSON (<c>plugin</c>, <c>name</c>, <c>version</c>, <c>mode</c>, <c>from</c>); <c>null</c> when none.</summary>
    public string PendingJson() => Pending is not { } p ? "null" : Json.Write(new Dictionary<string, object?>
    {
        ["plugin"] = p.PluginId, ["name"] = Session.PluginName(p.PluginId), ["version"] = p.Version, ["mode"] = p.ModeId,
        ["from"] = _steam.Name(p.From),
    });

    /// <summary>The player's online Steam friends to invite, ProLeak players first.</summary>
    public string PickerJson()
    {
        var inLobby = Session.View.Members.Select(m => m.Steam).ToHashSet();
        return Json.Write(_steam.OnlineFriends().OrderByDescending(f => f.ProLeak).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select<(ulong Steam, string Name, bool ProLeak), object?>(f => new Dictionary<string, object?>
            {
                ["steam"] = f.Steam.ToString(CultureInfo.InvariantCulture), ["name"] = f.Name, ["proleak"] = f.ProLeak, ["in_lobby"] = inLobby.Contains(f.Steam),
            }).ToList());
    }

    /// <summary>Acts on the lobby by name. Null, or why not.</summary>
    public string? Act(string action, string arg)
    {
        switch (action)
        {
            case "open":
                if (Session.View.Role == LobbyRole.None) { LeavePartyForLobby(); }
                return Session.Open();
            case "leave":
                Session.Leave();
                return null;
            case "slot": return arg == "0" ? Session.SetSlot(0) : Slot(arg) is { } slot ? Session.SetSlot(slot) : SlotsAre;
            case "bot": return Slot(arg) is { } bot ? Session.SetBot(bot, true) : SlotsAre;
            case "unbot": return Slot(arg) is { } gone ? Session.SetBot(gone, false) : SlotsAre;
            case "lock": return Slot(arg) is { } locked ? Session.SetLock(locked, true) : SlotsAre;
            case "unlock": return Slot(arg) is { } open ? Session.SetLock(open, false) : SlotsAre;
            case "place": return Place(arg);
            case "chat": return Session.Say(arg);
            case "invite": return Id(arg) is { } friend ? Session.Invite(friend) : "no such player";
            case "policy":
                return arg switch
                {
                    "leader" => Session.SetPolicy(InvitePolicy.Leader),
                    "all" => Session.SetPolicy(InvitePolicy.All),
                    _ => "who invites is leader or all",
                };
            case "pause":
                return arg switch
                {
                    "leader" => Session.SetPause(everyone: false),
                    "all" => Session.SetPause(everyone: true),
                    _ => "who pauses is leader or all",
                };
            case "leader": return Id(arg) is { } next ? Session.MakeLeader(next) : "no such player";
            case "kick": return Id(arg) is { } member ? Session.Kick(member) : "no such player";
            case "ask_install": return AskInstall(arg);
            case "answer": return Answer(arg);
            case "rejoin": return Relay.Rejoin(Session.View);
            default: return "no such action " + action;
        }
    }

    private const string SlotsAre = "slots are 1 to 8";

    private static int? Slot(string arg) => MemberData.ReadSlot(arg) is var slot and > 0 ? slot : null;

    // A card dropped on a slot: "CARD SLOT", SLOT 0 for no team.
    private string? Place(string arg)
    {
        var parts = arg.Split(' ');
        if (parts.Length != 2) { return "place CARD SLOT"; }
        return parts[1] == "0" ? Session.Place(parts[0], 0) : Slot(parts[1]) is { } slot ? Session.Place(parts[0], slot) : "slots are 0 to 8";
    }

    // The leader asks the members lacking a mode's plugin to install the approved version.
    private string? AskInstall(string modeId)
    {
        if (ModeCard(modeId) is not { } card) { return "there is no mode " + modeId; }
        if (card.Plugin is not { ApprovedVersion: { } version } plugin || card.Card.AskInstall.Count == 0) { return "nobody can be asked to install it"; }
        return Session.AskInstall(plugin.Id, version, modeId, card.Card.AskInstall);
    }

    // The answer names the plugin it was shown for, so a request that replaced it is never answered by it.
    private string? Answer(string answer)
    {
        if (Pending is not { } request) { return "nobody asked you to install anything"; }
        if (request.Answers(answer) is not { } install) { return "the leader asked for another plugin since"; }
        Pending = null;
        // Refused, the member stays, and the leader's card still names them.
        return Session.Answer(request, install);
    }

    // The ProLeak lobby and the official party exclude each other: opening or joining one leaves the party.
    private void LeavePartyForLobby()
    {
        if (!_inParty()) { return; }
        _leaveParty();
        _tell("You left your party to join the ProLeak lobby.");
    }

    // A member's picture is the game's own, read once per account from the game's player cache. The
    // cache's refresh reads the game's current view, which is unset until its views load.
    private void AskAvatars(LobbyView view)
    {
        _avatarsWaiting = Assets.Api.HudApi.CurrentView == null;
        if (_avatarsWaiting) { return; }
        foreach (var account in view.Members.Select(m => m.PlayFabId).Where(a => a.Length == LobbyLaunch.AccountLength && _avatarAsked.Add(a)))
        {
            try
            {
                Assets.Api.PlayFabApi.StringCache.RefreshAndRun(account, "Avatar", avatar =>
                {
                    _avatars[account] = avatar ?? "";
                    Changed?.Invoke();
                });
            }
            catch (Exception e) when (e is InvalidOperationException || e is NullReferenceException)
            {
                // The game's cache is not ready: ask again with the next change.
                _avatarAsked.Remove(account);
            }
        }
    }

    private bool _avatarsWaiting;

    private string Avatar(ulong steam) =>
        Session.View.Members.FirstOrDefault(m => m.Steam == steam) is { } m && _avatars.TryGetValue(m.PlayFabId, out var avatar) ? avatar : "";

    private static ulong? Id(string text) => ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id != 0 ? id : null;

    public void Dispose()
    {
        Relay.Dispose();
        Session.Dispose();
        _steam.Dispose();
    }
}
