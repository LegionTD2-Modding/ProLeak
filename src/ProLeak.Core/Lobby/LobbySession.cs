using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProLeak.Core.Net;

namespace ProLeak.Core.Lobby;

/// <summary>
/// This player's ProLeak lobby: a Steam lobby whose data holds every rule. The leader (the lobby's
/// owner) writes who may invite, who was invited or removed, and the game start. Each member
/// writes their own version, account, team, plugins and state. A member counts (is shown and can
/// be seated) only with the lobby format, invited, not removed, and among the first
/// <see cref="LobbyKeys.MostPlayers"/>. The leader's ProLeak sends the others away. Main thread:
/// Steam's callbacks mark the lobby changed, and <see cref="Tick"/> (each frame) writes this
/// player's data, enforces the rules and raises <see cref="Changed"/> once per new view.
/// </summary>
public sealed class LobbySession : IDisposable
{
    private const string Yes = "1";
    private const string Leader = "leader";
    private const string All = "all";

    /// <summary>An install request waits this long for the registry to say whether it approves the plugin.</summary>
    public const long RegistryMs = 30_000;

    /// <summary>A lobby whose owner Steam does not name for this long is lost.</summary>
    public const long OwnerMs = 60_000;

    /// <summary>A member other than the leader changes their own slot at most once in this many milliseconds.</summary>
    public const long SlotCooldownMs = 1_000;

    private readonly ILobbyTransport _steam;
    private readonly string _version;
    private readonly Func<string> _account;
    private readonly Func<IReadOnlyList<PluginHeld>> _plugins;
    private readonly Func<MemberState> _state;
    private readonly SavedLobby? _saved;
    private readonly Func<long> _clock;
    private readonly Dictionary<string, string> _written = new();
    private readonly Dictionary<ulong, long> _seen = new();
    // Who was told to leave and why, until they are gone or invited again.
    private readonly HashSet<(ulong Member, string Why)> _sent = new();
    // The members counted in the last view: a new owner is followed only from among them.
    private readonly HashSet<ulong> _trusted = new();
    // The members whose decline was told, until they are gone.
    private readonly HashSet<ulong> _declined = new();
    private ulong _lobby;
    private ulong _pending;
    // The player asked to enter the pending lobby, so they hear why when they cannot.
    private bool _pendingAsked;
    // Since when Steam has not named the lobby's owner.
    private long? _ownerless;
    private bool _creating;
    private bool _dirty = true;
    private bool _owning;
    private ulong _knownOwner;
    private bool _knownRunning;
    private int _slot;
    // When this player last changed their own slot.
    private long? _movedAt;
    private readonly List<LobbyChat> _chat = new();
    private long _chatSeq;
    private InstallRequest? _installing;
    // A request whose plugin the registry has not answered for yet, and when it came.
    private (InstallRequest Request, long Since)? _asked;
    private LobbyView _view = LobbyView.None;
    private string _viewKey = LobbyView.None.Key();
    private bool _disposed;

    /// <param name="account">The player's PlayFab id, once the game has signed in.</param>
    /// <param name="plugins">The plugins the player holds, installed and enabled.</param>
    /// <param name="state">What the player is doing outside the lobby.</param>
    /// <param name="saved">The lobby kept across starts: joined again at start.</param>
    /// <param name="clockMs">Milliseconds, for the grace given to a joiner.</param>
    /// <param name="args">The game's command line: an invite accepted while it was closed joins its lobby.</param>
    public LobbySession(ILobbyTransport steam, string version, Func<string> account, Func<IReadOnlyList<PluginHeld>> plugins, Func<MemberState> state,
        SavedLobby? saved, Func<long> clockMs, IReadOnlyList<string> args)
    {
        _steam = steam;
        _version = version;
        _account = account;
        _plugins = plugins;
        _state = state;
        _saved = saved;
        _clock = clockMs;
        _steam.Created += OnCreated;
        _steam.Entered += OnEntered;
        _steam.Updated += OnUpdated;
        _steam.Line += OnLine;
        _steam.JoinRequested += OnJoinRequested;
        _steam.PersonChanged += OnPersonChanged;
        if (LobbyLaunch.InvitedLobby(args) is { } invited) { JoinLobby(invited, asked: true); }
        else if (_saved?.Read() is { } kept) { JoinLobby(kept, asked: false); }
    }

    public LobbyView View => _view;

    /// <summary>The lobby looks different: raised from <see cref="Tick"/>, at most once a frame.</summary>
    public event Action<LobbyView>? Changed;

    /// <summary>This player entered a lobby someone else leads.</summary>
    public event Action? Joined;

    /// <summary>The leader asks this player to install a plugin.</summary>
    public event Action<InstallRequest>? InstallAsked;

    /// <summary>A line to show the player.</summary>
    public event Action<string>? Told;

    /// <summary>A plugin's name for the player, by id; the id when unknown.</summary>
    public Func<string, string> PluginName { get; set; } = id => id;

    /// <summary>Installs what the leader asks for. Requests for a plugin the registry does not approve are dropped.</summary>
    public ILobbyInstaller Installer { get; set; } = new NoInstaller();

    // A start is its token and the Steam ids it has seats for, in one value so that they come together.
    private const char SeatsFrom = ':';

    private bool InLobby => _lobby != 0;
    private ulong Owner => _steam.Owner(_lobby);
    private bool IsLeader => InLobby && Owner == _steam.Me;
    private string Data(string key) => _steam.LobbyData(_lobby, key);
    private string Data(ulong member, string key) => _steam.MemberData(_lobby, member, key);
    private List<ulong> Ids(string key) => MemberData.ReadIds(Data(key)).ToList();
    private InvitePolicy Policy => Data(LobbyKeys.Invite) == All ? InvitePolicy.All : InvitePolicy.Leader;
    private bool Running => Data(LobbyKeys.Start).Length > 0;

    /// <summary>Opens a lobby this player leads. Null, or why not.</summary>
    public string? Open()
    {
        if (InLobby) { return IsLeader ? null : "leave your lobby first"; }
        if (_creating) { return null; }
        _creating = true;
        _steam.Create(LobbyKeys.SteamMemberLimit);
        return null;
    }

    /// <summary>Leaves the lobby and forgets it: the next start does not join it again.</summary>
    public void Leave()
    {
        LeaveSteam();
        _saved?.Write(null);
        Refresh();
    }

    /// <summary>
    /// Sits this player in a free slot, 1 to 8, or with no team (0), between games. A member other
    /// than the leader waits <see cref="SlotCooldownMs"/> between their own changes. Null, or why not.
    /// </summary>
    public string? SetSlot(int slot)
    {
        if (!InLobby) { return "open a lobby first"; }
        if (slot != 0 && MemberData.TeamOf(slot) == Team.None) { return SlotsAre; }
        if (Running) { return SlotsBetweenGames; }
        if (slot != 0 && slot != _slot && Taken(slot, _steam.Me)) { return SlotTaken; }
        if (!IsLeader && _movedAt is { } at && _clock() - at < SlotCooldownMs) { return "wait a second between moves"; }
        if (!IsLeader) { _movedAt = _clock(); }
        _slot = slot;
        _dirty = true;
        return null;
    }

    /// <summary>The leader puts a bot in a free slot, or takes it away, between games. Null, or why not.</summary>
    public string? SetBot(int slot, bool on) => SetSlotData(LobbyKeys.Bots, slot, on, "only the leader adds bots");

    /// <summary>The leader locks a free slot, so that nobody takes it, or unlocks it, between games. Null, or why not.</summary>
    public string? SetLock(int slot, bool on) => SetSlotData(LobbyKeys.Locked, slot, on, "only the leader locks slots");

    private string? SetSlotData(string key, int slot, bool on, string leaderOnly)
    {
        if (!InLobby) { return "open a lobby first"; }
        if (!IsLeader) { return leaderOnly; }
        if (MemberData.TeamOf(slot) == Team.None) { return SlotsAre; }
        if (Running) { return SlotsBetweenGames; }
        var slots = MemberData.ReadSlots(Data(key)).ToList();
        if (on == slots.Contains(slot)) { return null; }
        if (on && Taken(slot, 0)) { return SlotTaken; }
        if (on) { slots.Add(slot); }
        else { slots.Remove(slot); }
        _steam.SetLobbyData(_lobby, key, MemberData.WriteSlots(slots));
        return null;
    }

    /// <summary>The leader moves another member to a free slot, or to no team (0), between games. Null, or why not.</summary>
    public string? Move(ulong member, int slot)
    {
        if (!InLobby) { return "open a lobby first"; }
        if (!IsLeader) { return "only the leader moves players"; }
        if (slot != 0 && MemberData.TeamOf(slot) == Team.None) { return "slots are 0 to 8"; }
        if (Running) { return SlotsBetweenGames; }
        if (member == _steam.Me || Build().Members.All(m => m.Steam != member)) { return "no such player"; }
        if (slot != 0 && Taken(slot, member)) { return SlotTaken; }
        Send(LobbyLine.Move, new[] { member }, slot.ToString(CultureInfo.InvariantCulture));
        return null;
    }

    /// <summary>The leader moves a bot to a free slot, between games. Null, or why not.</summary>
    public string? MoveBot(int from, int to)
    {
        if (!InLobby) { return "open a lobby first"; }
        if (!IsLeader) { return "only the leader moves bots"; }
        if (MemberData.TeamOf(from) == Team.None || MemberData.TeamOf(to) == Team.None) { return SlotsAre; }
        if (Running) { return SlotsBetweenGames; }
        var bots = Bots.ToList();
        if (!bots.Contains(from)) { return "there is no bot there"; }
        if (from == to) { return null; }
        if (Taken(to, 0)) { return SlotTaken; }
        bots.Remove(from);
        bots.Add(to);
        _steam.SetLobbyData(_lobby, LobbyKeys.Bots, MemberData.WriteSlots(bots));
        return null;
    }

    /// <summary>
    /// A card dropped on a slot (0 for no team): <paramref name="card"/> is a Steam id, or
    /// <c>botN</c> for the bot in slot N. This player's own card moves them, as <see cref="SetSlot"/>
    /// does. Another member's card or a bot is the leader's move. Null, or why not.
    /// </summary>
    public string? Place(string card, int slot)
    {
        if (card.StartsWith("bot", StringComparison.Ordinal))
        {
            if (MemberData.ReadSlot(card.Substring(3)) is not (> 0 and var from)) { return SlotsAre; }
            return slot == 0 ? "bots stay in a team" : MoveBot(from, slot);
        }
        if (!ulong.TryParse(card, NumberStyles.None, CultureInfo.InvariantCulture, out var who) || who == 0) { return "no such player"; }
        return who == _steam.Me ? SetSlot(slot) : Move(who, slot);
    }

    /// <summary>Says a line in the lobby chat, cleaned as <see cref="LobbyChat.Clean"/> does. Null, or why not.</summary>
    public string? Say(string text)
    {
        if (!InLobby) { return "open a lobby first"; }
        var clean = LobbyChat.Clean(text);
        if (clean.Length == 0) { return "say something"; }
        Send(LobbyLine.Chat, Array.Empty<ulong>(), LobbyLine.Escape(clean));
        return null;
    }

    private const string SlotsBetweenGames = "slots change between games";
    private const string SlotsAre = "slots are 1 to 8";
    private const string SlotTaken = "that slot is taken";

    private IReadOnlyList<int> Bots => MemberData.ReadSlots(Data(LobbyKeys.Bots));
    private IReadOnlyList<int> Locked => MemberData.ReadSlots(Data(LobbyKeys.Locked));

    // A bot, a lock or a member other than `except` holds the slot, as the lobby shows it now.
    private bool Taken(int slot, ulong except) =>
        Bots.Contains(slot) || Locked.Contains(slot) || Build().Members.Any(m => m.Steam != except && m.Slot == slot);

    /// <summary>Invites a Steam friend: the leader writes them down; a member allowed to invite tells the leader.</summary>
    public string? Invite(ulong friend)
    {
        if (!InLobby) { return "open a lobby first"; }
        var removed = Ids(LobbyKeys.Removed);
        if (IsLeader)
        {
            if (removed.Remove(friend)) { _steam.SetLobbyData(_lobby, LobbyKeys.Removed, MemberData.WriteIds(removed)); }
            AddInvited(friend, mine: true);
        }
        else
        {
            if (Policy == InvitePolicy.Leader) { return "only the leader can invite"; }
            if (removed.Contains(friend)) { return "Kicked by the leader"; }
            if (Ids(LobbyKeys.Invited).Count >= LobbyKeys.MostInvited) { return "the lobby has too many open invites, so only the leader can invite"; }
            Send(LobbyLine.Invited, new[] { Owner }, friend.ToString(CultureInfo.InvariantCulture));
        }
        _steam.Invite(_lobby, friend);
        return null;
    }

    public string? SetPolicy(InvitePolicy policy)
    {
        if (!IsLeader) { return "only the leader can change who invites"; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Invite, policy == InvitePolicy.All ? All : Leader);
        return null;
    }

    public string? SetPause(bool everyone)
    {
        if (!IsLeader) { return "only the leader can change who pauses"; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Pause, everyone ? "" : Leader);
        return null;
    }

    public string? MakeLeader(ulong member)
    {
        if (!IsLeader) { return "only the leader can hand over the lead"; }
        if (Running) { return "the leader cannot change during a game"; }
        if (Build().Members.FirstOrDefault(m => m.Steam == member) is not { SameVersion: true } || member == _steam.Me) { return "that player cannot lead"; }
        return _steam.SetOwner(_lobby, member) ? null : "Steam did not hand over the lobby";
    }

    /// <summary>The leader sends a member out of the lobby, who cannot come back until invited again.</summary>
    public string? Kick(ulong member)
    {
        if (!IsLeader) { return "only the leader can kick a player"; }
        if (Running) { return "players cannot be kicked during a game"; }
        if (member == _steam.Me) { return "the leader cannot kick themselves"; }
        var removed = Ids(LobbyKeys.Removed);
        if (!removed.Contains(member)) { removed.Add(member); }
        _steam.SetLobbyData(_lobby, LobbyKeys.Removed, MemberData.WriteIds(removed));
        var invited = Ids(LobbyKeys.Invited);
        if (invited.Remove(member)) { _steam.SetLobbyData(_lobby, LobbyKeys.Invited, MemberData.WriteIds(invited)); }
        SendLeave(member, LeaveRemoved);
        return null;
    }

    /// <summary>Asks <paramref name="members"/> to install a plugin's version for a mode.</summary>
    public string? AskInstall(string pluginId, string version, string modeId, IReadOnlyList<ulong> members)
    {
        if (!IsLeader) { return "only the leader can ask"; }
        if (members.Count == 0) { return "nobody to ask"; }
        Send(LobbyLine.Install, members, pluginId, version, modeId);
        return null;
    }

    /// <summary>This player's answer: install (shown as installing until the plugin is there), or leave the lobby.</summary>
    public string? Answer(InstallRequest request, bool install)
    {
        if (!InLobby) { return "you are not in a lobby"; }
        if (install)
        {
            if (Installer.Install(request.PluginId) is { } refused) { return refused; }
            _installing = request;
            _dirty = true;
            return null;
        }
        Send(LobbyLine.Declined, Array.Empty<ulong>(), request.PluginId);
        Leave();
        Told?.Invoke("You left the lobby.");
        return null;
    }

    /// <summary>The leader's game starts with a seat for each of <paramref name="seated"/>: their ProLeak see the new start and come. Null, or why not.</summary>
    public string? Start(string mode, bool record, IReadOnlyList<ulong> seated)
    {
        if (!IsLeader) { return "Only the leader starts a game."; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Mode, mode);
        _steam.SetLobbyData(_lobby, LobbyKeys.Record, record ? Yes : "0");
        _steam.SetLobbyData(_lobby, LobbyKeys.Start, Guid.NewGuid().ToString("N") + SeatsFrom + MemberData.WriteIds(seated));
        return null;
    }

    /// <summary>The leader's game ended; the lobby stays for the next one.</summary>
    public void Ended()
    {
        if (!IsLeader) { return; }
        _steam.SetLobbyData(_lobby, LobbyKeys.Start, "");
        _steam.SetLobbyData(_lobby, LobbyKeys.Mode, "");
    }

    /// <summary>Each frame: this player's data written, the leader's rules applied, the view raised when it changed.</summary>
    public void Tick()
    {
        if (_disposed) { return; }
        if (InLobby)
        {
            var owner = Owner;
            if (owner == 0)
            {
                TickOwnerless();
                return;
            }
            _ownerless = null;
            WriteMine();
            var previous = _knownOwner;
            if (owner != _knownOwner)
            {
                // The first owner Steam names leads the lobby this player entered.
                if (previous == 0) { _trusted.Add(owner); }
                if (!_trusted.Contains(owner))
                {
                    // Steam handed the lobby to a client that never counted: its data and lines are not the lobby's.
                    Leave();
                    Told?.Invoke("The lobby's new leader is not one of its players, so you left it.");
                    return;
                }
                if (_knownRunning && !_steam.Members(_lobby).Contains(_knownOwner)) { Told?.Invoke("The leader's game ended."); }
                _knownOwner = owner;
                _dirty = true;
            }
            if (!IsLeader && Ids(LobbyKeys.Removed).Contains(_steam.Me))
            {
                Leave();
                Told?.Invoke(RemovedText);
                return;
            }
            TickInstall();
            if (IsLeader)
            {
                TakeOver(previous);
                Enforce();
            }
            else { _owning = false; }
        }
        if (_dirty) { Refresh(); }
    }

    // Steam does not know the lobby's owner: the lobby stays as it was last seen until it does. After
    // a while it is lost, and the next start tries to join it again.
    private void TickOwnerless()
    {
        _ownerless ??= _clock();
        if (_clock() - _ownerless.Value < OwnerMs) { return; }
        LeaveSteam();
        Refresh();
        Told?.Invoke("The connection to the Steam lobby was lost.");
    }

    private void TickInstall()
    {
        if (_asked is { } asked)
        {
            if (Installer.Approved(asked.Request.PluginId) is { } approved)
            {
                _asked = null;
                if (approved) { InstallAsked?.Invoke(asked.Request); }
            }
            else if (_clock() - asked.Since >= RegistryMs)
            {
                _asked = null;
                Told?.Invoke("Your lobby leader asked you to install a plugin, but the plugin registry could not be reached.");
            }
            else { Installer.LookUp(asked.Request.PluginId); }
        }
        if (_installing is { } installing && Installer.State(installing.PluginId) is { Busy: false } ended)
        {
            _installing = null;
            _dirty = true;
            if (ended.Error != null) { Told?.Invoke($"{PluginName(installing.PluginId)} could not be installed: {ended.Error}."); }
            else { Installer.Finish(installing.PluginId); }
        }
    }

    /// <summary>The game closes: Steam lets go of the lobby, which the next start joins again.</summary>
    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        _steam.Created -= OnCreated;
        _steam.Entered -= OnEntered;
        _steam.Updated -= OnUpdated;
        _steam.Line -= OnLine;
        _steam.JoinRequested -= OnJoinRequested;
        _steam.PersonChanged -= OnPersonChanged;
        if (InLobby) { _steam.Leave(_lobby); }
        _lobby = 0;
    }

    private void OnJoinRequested(ulong lobby) => JoinLobby(lobby, asked: true);

    // Only a member's name is in the view.
    private void OnPersonChanged(ulong user)
    {
        if (_view.Members.Any(m => m.Steam == user)) { _dirty = true; }
    }

    private void JoinLobby(ulong lobby, bool asked)
    {
        if (lobby == 0 || lobby == _lobby || lobby == _pending) { return; }
        if (InLobby) { LeaveSteam(); }
        _pending = lobby;
        _pendingAsked = asked;
        _steam.Join(lobby);
    }

    private void LeaveSteam()
    {
        if (InLobby) { _steam.Leave(_lobby); }
        _lobby = 0;
        _pending = 0;
        _creating = false;
        _owning = false;
        _knownOwner = 0;
        _knownRunning = false;
        _ownerless = null;
        _slot = 0;
        _movedAt = null;
        _chat.Clear();
        _installing = null;
        _asked = null;
        _written.Clear();
        _trusted.Clear();
        _declined.Clear();
        _seen.Clear();
        _sent.Clear();
        _dirty = true;
    }

    private void OnCreated(ulong lobby, string? error)
    {
        if (!_creating) { return; }
        _creating = false;
        if (lobby == 0)
        {
            Told?.Invoke("The lobby could not open: " + (error ?? "Steam refused") + ".");
            return;
        }
        _lobby = lobby;
        _knownOwner = _steam.Me;
        _trusted.Add(_steam.Me);
        foreach (var (key, value) in new[]
        {
            (LobbyKeys.Protocol, LobbyKeys.ProtocolValue), (LobbyKeys.Version, _version), (LobbyKeys.Invite, Leader),
            (LobbyKeys.Invited, MemberData.WriteIds(new[] { _steam.Me })),
            (LobbyKeys.Removed, ""), (LobbyKeys.Bots, ""), (LobbyKeys.Locked, ""), (LobbyKeys.Start, ""), (LobbyKeys.Mode, ""), (LobbyKeys.Record, "0"),
        })
        {
            _steam.SetLobbyData(_lobby, key, value);
        }
        _owning = true;
        _saved?.Write(lobby);
        WriteMine();
        _dirty = true;
    }

    private void OnEntered(ulong lobby, LobbyEntry entry)
    {
        if (lobby != _pending) { return; }
        _pending = 0;
        if (entry != LobbyEntry.In)
        {
            // Steam may know the saved lobby again at the next start.
            if (entry != LobbyEntry.Failed || _saved?.Read() != lobby) { _saved?.Write(null); }
            _dirty = true;
            if (_pendingAsked)
            {
                Told?.Invoke(entry switch
                {
                    LobbyEntry.Gone => "That lobby is closed.",
                    LobbyEntry.Full => FullText,
                    LobbyEntry.Refused => "Steam did not let you into the lobby.",
                    _ => "Steam could not join the lobby. Try again.",
                });
            }
            return;
        }
        if (_steam.LobbyData(lobby, LobbyKeys.Protocol) != LobbyKeys.ProtocolValue)
        {
            // Another game's lobby, or an older ProLeak's.
            _steam.Leave(lobby);
            _saved?.Write(null);
            _dirty = true;
            if (_pendingAsked) { Told?.Invoke("That lobby is not a ProLeak lobby, or its ProLeak version does not work with yours."); }
            return;
        }
        _lobby = lobby;
        _knownOwner = Owner;
        if (_knownOwner != 0) { _trusted.Add(_knownOwner); }
        _saved?.Write(lobby);
        WriteMine();
        _dirty = true;
        if (Owner != _steam.Me) { Joined?.Invoke(); }
    }

    private void OnUpdated(ulong lobby)
    {
        if (lobby == _lobby && InLobby) { _dirty = true; }
    }

    private const string RemovedText = "You were kicked from the lobby.";
    private const string FullText = "The lobby is full.";
    private const string LeaveRemoved = "removed";
    private const string LeaveFull = "full";
    private const string LeaveProtocol = "protocol";

    private void OnLine(ulong lobby, ulong from, string text)
    {
        if (lobby != _lobby || !InLobby || LobbyLine.Parse(text) is not { } line) { return; }
        var me = _steam.Me;
        var fromLeader = from == Owner && _trusted.Contains(from);
        switch (line.Op)
        {
            case LobbyLine.Leave when fromLeader && from != me && line.For(me):
                Leave();
                Told?.Invoke(line.Args[0] switch
                {
                    LeaveFull => FullText,
                    LeaveProtocol => "You left the lobby.",
                    _ => RemovedText,
                });
                break;
            case LobbyLine.Install when fromLeader && from != me && line.For(me):
                _asked = (new InstallRequest(line.Args[0], line.Args[1], line.Args[2], from), _clock());
                break;
            case LobbyLine.Invited when IsLeader && line.For(me) && Policy == InvitePolicy.All && Build().Members.Any(m => m.Steam == from):
                if (ulong.TryParse(line.Args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var friend) && friend != 0
                    && !Ids(LobbyKeys.Removed).Contains(friend))
                {
                    AddInvited(friend, mine: false);
                }
                break;
            case LobbyLine.Move when fromLeader && from != me && line.For(me) && !Running:
                if (line.Args[0] == "0" || MemberData.ReadSlot(line.Args[0]) > 0)
                {
                    _slot = line.Args[0] == "0" ? 0 : MemberData.ReadSlot(line.Args[0]);
                    _dirty = true;
                }
                break;
            case LobbyLine.Chat when _trusted.Contains(from):
                if (LobbyLine.Unescape(line.Args[0]) is { } said && LobbyChat.Clean(said) is { Length: > 0 } clean)
                {
                    _chat.Add(new LobbyChat(++_chatSeq, from, PlayerNames.Clean(_steam.Name(from)), clean));
                    if (_chat.Count > LobbyChat.MostLines) { _chat.RemoveAt(0); }
                    _dirty = true;
                }
                break;
            case LobbyLine.Declined when from != me && _trusted.Contains(from) && _declined.Add(from):
                Told?.Invoke($"{PlayerNames.Clean(_steam.Name(from))} declined to install {PluginName(line.Args[0])} and left the lobby.");
                break;
        }
    }

    // A full list takes no more of the members' invites; the leader's own takes the place of the
    // oldest one whose friend is not in the lobby.
    private void AddInvited(ulong friend, bool mine)
    {
        _sent.RemoveWhere(s => s.Member == friend);
        var invited = Ids(LobbyKeys.Invited);
        if (invited.Contains(friend)) { return; }
        if (invited.Count >= LobbyKeys.MostInvited)
        {
            if (!mine) { return; }
            var members = _steam.Members(_lobby);
            invited.Remove(invited.First(i => !members.Contains(i)));
        }
        invited.Add(friend);
        _steam.SetLobbyData(_lobby, LobbyKeys.Invited, MemberData.WriteIds(invited));
    }

    private void Send(string op, IReadOnlyList<ulong> to, params string[] args) => _steam.SendLine(_lobby, new LobbyLine(op, to, args).Format());

    private void SendLeave(ulong member, string why)
    {
        if (_sent.Add((member, why))) { Send(LobbyLine.Leave, new[] { member }, why); }
    }

    // This player's member data, each value written only when it changed.
    private void WriteMine()
    {
        var plugins = _plugins();
        var account = _account();
        var values = new List<(string, string)>
        {
            (LobbyKeys.Protocol, LobbyKeys.ProtocolValue), (LobbyKeys.Version, _version), (LobbyKeys.Slot, MemberData.WriteSlot(_slot)),
            (LobbyKeys.Plugins, MemberData.WritePlugins(plugins)),
            (LobbyKeys.State, MemberData.WriteState(_installing != null ? MemberState.Installing : _state())),
        };
        if (account.Length == LobbyLaunch.AccountLength) { values.Add((LobbyKeys.PlayFab, account)); }
        foreach (var (key, value) in values)
        {
            if (_written.TryGetValue(key, out var old) && old == value) { continue; }
            _steam.SetMemberData(_lobby, key, value);
            _written[key] = value;
            _dirty = true;
        }
    }

    // A member who became the owner writes the lobby as theirs, keeping its lists; a game whose
    // leader left is over.
    private void TakeOver(ulong previous)
    {
        if (_owning) { return; }
        _owning = true;
        _steam.SetLobbyData(_lobby, LobbyKeys.Protocol, LobbyKeys.ProtocolValue);
        _steam.SetLobbyData(_lobby, LobbyKeys.Version, _version);
        _steam.SetLobbyData(_lobby, LobbyKeys.Invite, Policy == InvitePolicy.All ? All : Leader);
        _steam.SetLobbyData(_lobby, LobbyKeys.Pause, Data(LobbyKeys.Pause));
        _steam.SetLobbyData(_lobby, LobbyKeys.Invited, Data(LobbyKeys.Invited));
        _steam.SetLobbyData(_lobby, LobbyKeys.Removed, Data(LobbyKeys.Removed));
        _steam.SetLobbyData(_lobby, LobbyKeys.Bots, Data(LobbyKeys.Bots));
        _steam.SetLobbyData(_lobby, LobbyKeys.Locked, Data(LobbyKeys.Locked));
        AddInvited(_steam.Me, mine: true);
        if (Running && previous != _steam.Me && !_steam.Members(_lobby).Contains(previous))
        {
            _steam.SetLobbyData(_lobby, LobbyKeys.Start, "");
            _steam.SetLobbyData(_lobby, LobbyKeys.Mode, "");
        }
    }

    // The leader sends away who may not stay: no lobby format after the grace, removed, never
    // invited (after the grace, as the invite may still be on its way), or past the most players.
    private void Enforce()
    {
        var now = _clock();
        var members = _steam.Members(_lobby);
        foreach (var gone in _seen.Keys.Where(k => !members.Contains(k)).ToList()) { _seen.Remove(gone); }
        _sent.RemoveWhere(s => !members.Contains(s.Member));
        var removed = Ids(LobbyKeys.Removed);
        var invited = Ids(LobbyKeys.Invited);
        var me = _steam.Me;
        foreach (var m in members.Where(m => m != me))
        {
            if (!_seen.TryGetValue(m, out var since)) { _seen[m] = since = now; }
            var graceOver = now - since >= LobbyKeys.ProtocolGraceMs;
            if (Data(m, LobbyKeys.Protocol) != LobbyKeys.ProtocolValue)
            {
                if (graceOver) { SendLeave(m, LeaveProtocol); }
            }
            else if (removed.Contains(m)) { SendLeave(m, LeaveRemoved); }
            else if (!invited.Contains(m) && graceOver) { SendLeave(m, LeaveRemoved); }
        }
        foreach (var extra in Counted().Skip(LobbyKeys.MostPlayers)) { SendLeave(extra, LeaveFull); }
    }

    // The members who count, in join order, before the cap.
    private IEnumerable<ulong> Counted()
    {
        var owner = Owner;
        var removed = Ids(LobbyKeys.Removed);
        var invited = Ids(LobbyKeys.Invited);
        return _steam.Members(_lobby).Where(m => Data(m, LobbyKeys.Protocol) == LobbyKeys.ProtocolValue && !removed.Contains(m)
            && (m == owner || invited.Contains(m)));
    }

    private LobbyView Build()
    {
        if (!InLobby) { return LobbyView.None; }
        var owner = Owner;
        var me = _steam.Me;
        var lobbyVersion = Data(LobbyKeys.Version);
        var bots = Bots;
        var locked = Locked;
        // A slot is a bot's or locked, else the first member's to claim it in join order: every
        // client resolves a clash the same way.
        var held = new HashSet<int>(bots.Concat(locked));
        var members = Counted().Take(LobbyKeys.MostPlayers).Select(m =>
        {
            var version = Data(m, LobbyKeys.Version);
            var slot = MemberData.ReadSlot(Data(m, LobbyKeys.Slot));
            if (slot != 0 && !held.Add(slot)) { slot = 0; }
            return new LobbyMember(m, PlayerNames.Clean(_steam.Name(m)), Data(m, LobbyKeys.PlayFab), slot,
                MemberData.ReadState(Data(m, LobbyKeys.State)), MemberData.ReadPlugins(Data(m, LobbyKeys.Plugins)), m == owner, version,
                version == lobbyVersion);
        }).ToList();
        var role = owner == me ? LobbyRole.Leader : LobbyRole.Member;
        var start = Data(LobbyKeys.Start);
        var canRejoin = role == LobbyRole.Member && MemberData.ReadIds(start.Substring(start.IndexOf(SeatsFrom) + 1)).Contains(me)
            && _state() == MemberState.Menu;
        return new LobbyView(_lobby, me, role, Policy, members, Data(LobbyKeys.Mode), start, Data(LobbyKeys.Record) == Yes, canRejoin,
            lobbyVersion.Length > 0 && lobbyVersion != _version ? lobbyVersion : null, bots, locked, _chat.ToList(), Data(LobbyKeys.Pause) != Leader);
    }

    private sealed class NoInstaller : ILobbyInstaller
    {
        public bool? Approved(string plugin) => false;
        public void LookUp(string plugin) { }
        public string? Install(string plugin) => "plugins cannot be installed";
        public (bool Busy, string? Error) State(string plugin) => (false, null);
        public void Finish(string plugin) { }
    }

    // Steam holds this player's slot claim, yet the lobby gives the slot to a bot, a lock or an
    // earlier member: the claim is dropped, and the player hears who has it.
    private void LostSlot(LobbyView view)
    {
        if (_slot == 0 || view.Mine is not { } mine || mine.Slot == _slot) { return; }
        if (MemberData.ReadSlot(Data(_steam.Me, LobbyKeys.Slot)) != _slot) { return; }
        var lost = _slot;
        var holder = view.Members.FirstOrDefault(m => m.Slot == lost);
        _slot = 0;
        _dirty = true;
        Told?.Invoke(holder != null ? $"{holder.Name} took that slot first."
            : view.Locked.Contains(lost) ? "The leader locked that slot." : "The leader put a bot in that slot.");
    }

    private void Refresh()
    {
        var view = Build();
        var key = view.Key();
        _dirty = false;
        _view = view;
        if (InLobby)
        {
            LostSlot(view);
            _knownRunning = view.GameRunning;
            _trusted.Clear();
            foreach (var m in view.Members) { _trusted.Add(m.Steam); }
            _declined.IntersectWith(_trusted);
        }
        if (key == _viewKey) { return; }
        _viewKey = key;
        Changed?.Invoke(view);
    }
}
