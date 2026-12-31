"""The built-in Mods menu: every plugin, installed (its state, settings and logs) or offered by
the plugin registry, installing and uninstalling them, and updates for plugins and ProLeak
itself."""
import json

from . import _runtime, settings, ui
from .errors import mapped

def _plugins():
    return json.loads(str(_runtime.bridge().PluginsJson()))


def _distribution():
    return json.loads(str(_runtime.bridge().DistributionJson()))


installed = False


def install():
    """Called once by the core, as owner `core`, after plugins load."""
    global installed
    installed = True
    ui.main_menu.add("Mods", page="mods")
    ui.game_menu.add("Mods", page="mods")
    ui.page("mods", title="Mods")(_build)
    ui.page("lobby-invite", title="Invite friends")(_invite_page)
    _send_party()
    if _joined_early[0]:
        _joined_early[0] = False
        friends_joined()
    if _asked_early[0]:
        _asked_early[0] = False
        install_asked()


# A friend's lobby joined before the menu was there (an invite that started the game): it opens
# on Multiplayer once it is. A leader's install request asks once it is.
_joined_early = [False]
_asked_early = [False]


_CARD_FIELDS = ("id", "title", "subtitle", "image", "tooltip", "hue", "info", "info_popup", "setup", "card", "options")


def _send_cards():
    """The Solo & Co-op screen opened: a card per mode after the game's own, the default game first,
    then each active plugin's."""
    cards = [{k: m.get(k) for k in _CARD_FIELDS} for m in json.loads(str(_runtime.bridge().ModesJson()))]
    ui._send("core", {"op": "modes.cards", "id": "core/modes", "cards": cards})


def _play_card(mode_id, setup=None, options=None):
    """A mode's card on the Solo & Co-op screen was clicked; the ProLeak Local card's comes with its
    setup window's choice, and a mode with options with the values of its window."""
    mode = next((m for m in json.loads(str(_runtime.bridge().ModesJson())) if m["id"] == mode_id), None)
    if mode is None:
        ui.toast(f"There is no mode {mode_id} any more.", header="Game modes")
        return
    if setup is not None and mode["owner"] == "proleak":
        problem = _runtime.bridge().PlayClassic(json.dumps(setup))
        if problem is not None:
            _not_started("ProLeak Local", problem)
        return
    _play_mode(mode, options)


def _ask_install(mode_id):
    """A card's Ask to install: the lobby's members lacking the mode's plugin are asked to install it."""
    problem = _runtime.bridge().LobbyAct("ask_install", mode_id)
    if problem:
        ui.toast(ui._sentence(problem), header="Multiplayer")


def install_asked():
    """The lobby's leader asked this player to install a plugin: Install (Update an older copy, Enable
    a disabled one) or Decline, which leaves the lobby."""
    request = json.loads(str(_runtime.bridge().LobbyInstallJson()))
    if not request:
        return
    held = next((p for p in _plugins() if p.get("id") == request["plugin"]), None)
    plugin = (held or {}).get("name") or request.get("name") or request["plugin"]
    mode = next((m["title"] for m in json.loads(str(_runtime.bridge().ModesJson())) if m["id"] == request["mode"]), plugin)
    accept = "Install" if not held else "Enable" if held.get("version") == request["version"] else "Update"

    def answered(label):
        problem = _runtime.bridge().LobbyAct("answer", f"{'yes' if label == accept else 'no'} {request['plugin']}")
        if problem:
            ui.toast(ui._sentence(problem), header="Multiplayer")
        ui.refresh("mods")

    ui.popup("Multiplayer", f"Your lobby leader wants to play {mode}. You need to {accept.lower()} the mod {plugin}.",
             buttons=(accept, "Decline"), on_result=answered)


def _play_mode(mode, options=None):
    bridge = _runtime.bridge()
    if mode is None or mode["owner"] == "proleak":
        problem = bridge.PlayLocally()
    elif options is not None:
        problem = bridge.ModePlay(mode["id"], json.dumps(options))
    else:
        problem = bridge.ModePlay(mode["id"])
    if problem is not None:
        _not_started(mode["title"] if mode else "ProLeak Local", problem)


def _not_started(title, problem):
    """Why a mode did not start, in the game's popup: a notification shows on the main menu only."""
    ui.popup(title, ui._sentence(problem))


def _build(p):
    plugins = _plugins()
    status = json.loads(str(_runtime.bridge().StatusJson()))
    dist = _distribution()
    if dist is not None:
        _runtime.bridge().BrowsePlugins()
    p.title = _title(dist)
    tabs = [ui.tab("Mods", *_mods_tab(plugins, status, dist)), ui.tab("Recordings", *(_watching() if status.get("dev") else []), *_recordings())]
    tabs.append(ui.tab("Multiplayer", *_friends(dist)))
    tabs.append(ui.tab("Advanced", *_settings(status), *_record(), *_stream(), *_developer(status)))
    # The log: a tab of its own in developer mode.
    if status.get("dev"):
        tabs.append(ui.tab("Logs", *_logs()))
    tabs.append(ui._logo_tab("About", *_about(status, dist)))
    p.tabs(*tabs)


# The Mods tab's filter, as the choice names it: whether a plugin (installed: its state; else a
# registry entry) shows under it.
_FILTERS = {
    "All": lambda pl, entry: True,
    "Installed": lambda pl, entry: pl is not None,
    "Enabled": lambda pl, entry: pl is not None and pl["state"] != "Disabled",
    "Disabled": lambda pl, entry: pl is not None and pl["state"] == "Disabled",
    "With a problem": lambda pl, entry: pl is not None and pl["state"] in ("Faulted", "Refused", "Unavailable"),
    "Updates": lambda pl, entry: pl is not None and bool(entry.get("update")),
    "Not installed": lambda pl, entry: pl is None,
}

# What each paged list shows (by name): its search and its filter, and the page shown.
_view = {"mods": {"search": "", "filter": "All"}, "recordings": {"search": "", "filter": "All"}}
_pages = {"mods": 0, "recordings": 0}
# How many rows of each paged list fit their tab, as the page measured it; a guess until then.
_fits = {}
_GUESS = {"mods": 5, "recordings": 4}
# How many entries each paged list held when it was last drawn.
_totals = {}


def _mods_tab(plugins, status, dist):
    """The plugins, installed ones first, each part in alphabetical order, a page at a time, with a
    search and a filter over them."""
    # A plugin added in developer mode shows only while developer mode is on.
    shown = sorted((pl for pl in plugins if status.get("dev") or not _imported(pl["id"], dist)),
                   key=lambda pl: (str(pl.get("name") or pl["id"]).casefold(), pl["id"]))
    sources = ((dist or {}).get("plugins") or {})
    listed = [(pl, sources.get(pl["id"]) or {}) for pl in shown]
    installed = {pl["id"] for pl in plugins}
    registry = sorted((e for e in (dist or {}).get("registry") or [] if e["id"] not in installed),
                      key=lambda e: (str(e.get("name") or e["id"]).casefold(), e["id"]))
    listed += [(None, e) for e in registry]
    view = _view["mods"]
    keep = _FILTERS.get(view["filter"], _FILTERS["All"])
    words = view["search"].casefold().split()
    found = [(pl, e) for pl, e in listed if keep(pl, e) and all(w in _haystack(pl, e) for w in words)]
    size, page, pages = _paged("mods", len(found))
    rows = [_list_bar("mods", list(_FILTERS), page, pages)]
    if not plugins and not registry:
        rows.append(ui.text("No plugins yet. Put plugins in the ProLeak/plugins folder."))
    elif not found:
        rows.append(ui.text("No plugin matches."))
    else:
        part = found[page * size:(page + 1) * size]
        rows.append(ui._fit("mods", size, "mods" not in _fits,
                            *[_plugin_row(pl, dist) if pl is not None else _registry_row(e) for pl, e in part], even=True))
    # The registry says why it lists nothing yet, where its plugins would show.
    if dist is not None and view["filter"] in ("All", "Not installed"):
        if dist.get("error"):
            rows.append(ui.text(ui._sentence(dist["error"])))
        elif dist.get("checking"):
            rows.append(ui.text("Reading the plugin registry..."))
    return rows


def _haystack(pl, entry):
    """What a search looks through: the plugin's name, id, author and description."""
    source = pl if pl is not None else entry
    return " ".join(str(source.get(k) or "") for k in ("name", "id", "author", "description")).casefold()


def _list_bar(name, filters, page, pages, *buttons):
    """The line over a paged list: its search, its page links and its filter, then `buttons`."""
    view = _view[name]
    return ui._bar(ui._search(ui.state(view["search"]), lambda text: _search(name, text)),
                   ui._pager(page, pages, lambda to: _go(name, to)),
                   ui.choice("", filters, bind=ui.state(view["filter"]), on_change=lambda label: _filter(name, filters, label)),
                   *buttons)


def _search(name, text):
    _view[name]["search"] = str(text or "").strip()
    _pages[name] = 0
    ui.refresh("mods")


def _filter(name, filters, label):
    _view[name]["filter"] = label if label in filters else "All"
    _pages[name] = 0
    ui.refresh("mods")


def _paged(name, total):
    """A paged list's rows a page, the page shown (kept inside the list) and how many pages."""
    size = max(1, _fits.get(name) or _GUESS[name])
    pages = max(1, -(-total // size))
    _pages[name] = min(max(0, _pages.get(name, 0)), pages - 1)
    _totals[name] = total
    return size, _pages[name], pages


def _go(name, page):
    """A page link of the list `name` was clicked: that page shows (kept inside the list when shown)."""
    if isinstance(page, bool) or not isinstance(page, (int, float)):
        return
    _pages[name] = max(0, int(page))
    ui.refresh("mods")


def _fitted(name, rows):
    """The page measured how many rows of the list `name` fit its tab (as it opens, or after the
    window changed size): the list shows that many, on the page that holds the most of the entries
    shown before."""
    if name not in _GUESS or _fits.get(name) == rows:
        return
    size = _fits.get(name) or _GUESS[name]
    first = _pages.get(name, 0) * size
    _fits[name] = rows
    _pages[name] = _page_keeping(first, size, _totals.get(name, first + size), rows)
    ui.refresh("mods")


def _page_keeping(first, shown, total, size):
    """The page of `size` entries that holds the most of the `shown` entries from `first` (of
    `total`), the earliest of them on a tie."""
    last = min(first + shown, total)
    if last <= first:
        return first // size
    candidates = range(first // size, (last - 1) // size + 1)
    return max(candidates, key=lambda p: (min(last, (p + 1) * size) - max(first, p * size), -p))


# Each team: its side, title and slots.
_TEAMS = (("west", "West team", range(1, 5)), ("east", "East team", range(5, 9)))
_CHAT_MOST = 200
_BOT = ("ProLeak BOT", "proleak/bot-base.svg")
_MEMBER_STATES = {"menu": ("In menu", "neutral"), "game": ("In a game", "busy"), "installing": ("Installing", "busy"),
           "busy": ("In another game", "busy")}


def _friends(dist):
    """The ProLeak lobby: friends who play a local game together, each at their own computer, over Steam."""
    lobby = json.loads(str(_runtime.bridge().LobbyJson()))
    if not lobby.get("available"):
        return [ui.text("Playing with friends needs Steam.")]
    role = lobby.get("role", "none")
    if role == "none":
        return [ui.entry("Play with friends",
                         "Open a lobby and invite friends through Steam. Each player joins a slot on the West or East team, or waits with no team. "
                         "Then the leader plays a mode from Solo & Co-op, and everyone joins the game.",
                         "Each friend needs the same ProLeak version and the mode's plugin.",
                         buttons=[("Open a lobby", lambda: _lobby_act("open"), "primary")], badge="Closed", tone="neutral")]
    members = lobby.get("members") or []
    me = next((m for m in members if m.get("me")), {})
    leader = next((m for m in members if m.get("leader")), {})
    leading = role == "leader"
    parts = []
    if lobby.get("update_to") or not me.get("same_version", True):
        parts.append(ui.group(ui.heading("Update ProLeak to play in this lobby"), *_core_update(dist)))
    buttons = []
    if leading or lobby.get("policy") == "all":
        buttons.append(("Invite", lambda: ui.open("lobby-invite"), "primary"))
    if leading:
        everyone = lobby.get("policy") == "all"
        buttons.append(("Only I can invite", lambda: _lobby_act("policy", "leader"), "quiet") if everyone
                       else ("Everyone can invite", lambda: _lobby_act("policy", "all"), "quiet"))
        buttons.append(("Only I can pause", lambda: _lobby_act("pause", "leader"), "quiet") if lobby.get("everyone_pauses", True)
                       else ("Everyone can pause", lambda: _lobby_act("pause", "all"), "quiet"))
    if lobby.get("rejoin"):
        buttons.append(("Rejoin the game", lambda: _lobby_act("rejoin"), "primary"))
    # A leader who leaves others behind hands the lobby to one of them.
    buttons.append(("Close the lobby" if leading and len(members) == 1 else "Leave the lobby", lambda: _lobby_act("leave"), "danger"))
    about = ("Play a mode from Solo & Co-op to start a game for the whole lobby." if leading
             else "The game starts when the leader plays a mode.")
    invites = "Everyone can invite friends." if lobby.get("policy") == "all" else "Only the leader can invite friends."
    invites += " Everyone can pause the game." if lobby.get("everyone_pauses", True) else " Only the leader can pause the game."
    title = "Your lobby" if leading else f"{leader.get('name') or 'Your friend'}'s lobby"
    parts.append(ui.entry(title, about, invites, buttons=buttons, badge=f"{len(members)} of 8", tone="good"))
    mine = me.get("slot") or 0
    seated = {m["slot"]: m for m in members if m.get("slot")}
    bots = set(lobby.get("bots") or [])
    locked = set(lobby.get("locked") or [])
    version = leader.get("version")
    # Slots change between games: then a card can be dragged (the player's own, or any card for the
    # leader) onto an empty slot, or a player's onto No team.
    between = not lobby.get("running")

    def drop(number):
        return (lambda card: _lobby_act("place", f"{card} {number}")) if between else None

    def slot(number):
        if number in seated:
            return ui._slot(number, _lobby_member(seated[number], me, leading, version, between), state="player")
        if number in bots:
            remove = [("Remove bot", lambda: _lobby_act("unbot", str(number)), "danger")] if leading else []
            card = f"bot{number}" if leading and between else None
            return ui._slot(number, ui._member(*_BOT, "Bot", buttons=remove, drag=card, kind="bot"), state="bot")
        if number in locked:
            unlock = [("Unlock", lambda: _lobby_act("unlock", str(number)), "quiet")] if leading else []
            return ui._slot(number, state="locked", buttons=unlock)
        tools = [("Add bot", lambda: _lobby_act("bot", str(number)), "quiet"),
                 ("Lock", lambda: _lobby_act("lock", str(number)), "quiet")] if leading else []
        join = (lambda: _lobby_act("slot", str(number))) if between else None
        return ui._slot(number, buttons=tools, on_join=join, on_drop=drop(number))
    parts.append(ui._teams(*[ui._team(name, side, *[slot(n) for n in numbers]) for side, name, numbers in _TEAMS]))
    waiting = [_lobby_member(m, me, leading, version, between) for m in members if not m.get("slot")]
    move = [("Move here", lambda: _lobby_act("slot", "0"))] if between and mine else []
    parts.append(ui._pool("No team", "Each player here joins a team when the game starts.", *waiting, buttons=move, on_drop=drop(0)))
    parts.append(ui._chat(lobby.get("chat") or [], lambda text: _lobby_act("chat", text), "Say something to the lobby", _CHAT_MOST))
    return parts


def _lobby_member(m, me, leading, version, between):
    """A lobby player's card: their avatar, name, Leader and You tags, state, and the leader's Kick
    and Make leader for the others. Between games, the player drags their own card, and the leader
    any card."""
    if m.get("same_version", True):
        state, tone = _MEMBER_STATES.get(m.get("state"), _MEMBER_STATES["menu"])
    else:
        state, tone = f"Needs ProLeak {version}", "bad"
    steam = m.get("steam", "")
    tags = [t for t, on in (("Leader", m.get("leader")), ("You", m is me)) if on]
    buttons = [("Kick", lambda: _lobby_act("kick", steam), "danger"), ("Make leader", lambda: _lobby_act("leader", steam))] \
        if leading and m is not me else []
    card = steam if between and (leading or m is me) else None
    return ui._member(m.get("name") or steam, _avatar(m.get("avatar")), state, tone, tags=tags, buttons=buttons, drag=card)


def _avatar(avatar):
    """A player's avatar as the game's UI files name it: the game keeps avatars under hud/img, and
    names most of them from there."""
    if not avatar:
        return "hud/img/icons/DefaultAvatar.png"
    return avatar if avatar.startswith("hud/img/") else "hud/img/" + avatar


def lobby_changed():
    """The lobby changed: the mode cards, the party bar and the open invite list follow it."""
    _send_cards()
    _send_party()
    ui.refresh("lobby-invite")


def people_changed():
    """A Steam friend's name or state changed: the open invite list follows it."""
    ui.refresh("lobby-invite")


def _send_party():
    """The game's party bar: the lobby's members, the leader first, in place of the official party,
    and official play locked while another player is in the lobby."""
    lobby = json.loads(str(_runtime.bridge().LobbyJson()))
    active = bool(lobby.get("available")) and lobby.get("role", "none") != "none"
    members = sorted(lobby.get("members") or [], key=lambda m: not m.get("leader")) if active else []
    bar = [{"key": m["steam"], "steam": m["steam"], "playFabId": m.get("playfab") or "", "name": m.get("name") or m["steam"],
            "image": _avatar(m.get("avatar"))[len("hud/img/"):], "avatarStacks": 0, "guildAbbreviation": "", "tagline": "",
            "playingAs": "custom" if m.get("state") in ("game", "busy") else ""} for m in members]
    # In the leader's game: whether a friend's pause button is hidden, and whether the leader hosts friends.
    me = next((m for m in members if m.get("me")), {})
    running = active and bool(lobby.get("running"))
    leader_pauses = running and lobby.get("role") == "member" and me.get("state") == "game" and not lobby.get("everyone_pauses", True)
    hosting = running and lobby.get("role") == "leader" and len(members) > 1
    ui._send("core", {"op": "lobby.party", "id": "core/party", "active": active, "lock": active and len(members) > 1, "members": bar,
                      "leader_pauses": leader_pauses, "hosting": hosting})


def _party_act(action, steam):
    """The party bar's Kick From Party, Leave Party and invite, while it shows the lobby."""
    if action == "invite":
        lobby = json.loads(str(_runtime.bridge().LobbyJson()))
        if lobby.get("role") == "leader" or lobby.get("policy") == "all":
            ui.open("lobby-invite")
        else:
            ui.toast("Only the leader can invite friends to this lobby.", header="Multiplayer")
        return
    if action == "remove":
        _lobby_act("kick", steam)
    elif action == "leave":
        _lobby_act("leave")


def _invite_page(p):
    """The player's online Steam friends to invite to the lobby, ProLeak players first."""
    friends = json.loads(str(_runtime.bridge().FriendsPickerJson()))
    if not friends:
        p.add(ui.text("None of your Steam friends is online."))
    for f in friends:
        if f.get("in_lobby"):
            p.add(ui.entry(f["name"], badge="In the lobby", tone="good"))
        elif f.get("proleak"):
            p.add(ui.entry(f["name"], badge="ProLeak", tone="good", buttons=[("Invite", lambda s=f["steam"]: _invite(s), "primary")]))
        else:
            p.add(ui.entry(f["name"], "Steam cannot tell whether this friend has ProLeak. Only players with ProLeak can join.",
                           badge="Needs ProLeak", tone="neutral", buttons=[("Invite", lambda s=f["steam"]: _invite(s))]))


def _invite(steam):
    problem = _runtime.bridge().LobbyAct("invite", steam)
    if problem:
        ui.toast(ui._sentence(problem), header="Multiplayer")
    ui.refresh("lobby-invite")


def _lobby_act(action, arg=""):
    problem = _runtime.bridge().LobbyAct(action, arg)
    if problem:
        ui.toast(ui._sentence(problem), header="Multiplayer")
    ui.refresh("mods")


def _imported(pid, dist):
    """Whether the plugin was added in developer mode, from a folder on this computer."""
    return bool((((dist or {}).get("plugins") or {}).get(pid) or {}).get("dev"))


def _developer(status):
    """Developer mode: a switch, and while on, what it brings: Record debug games with what is done
    with them, then Plugins: adding a plugin from a folder and how long each plugin's code runs."""
    on = bool(status.get("dev"))
    head = (ui.heading("Developer mode"),
            ui._help(ui.toggle("Enabled", bind=ui.state(on), on_change=_set_dev),
                     "Plugins reload when their files change, local games show in Solo & Co-op, the Logs tab shows, and "
                     "a plugin can be added from a folder on this computer (outside the game's folder). Turned off, the "
                     "plugins added that way are disabled and hidden; their files stay."))
    if not on:
        return [ui.group(*head)]
    return [ui.group(*head, *_debug_games(),
                     ui._subheading("Plugins"),
                     ui.row(ui.button("Add a plugin", on_click=_add_plugin, style="small", tone="quiet"),
                            ui.button("Measure again", on_click=_measure_again, style="small", tone="quiet")),
                     *_plugin_times())]


def _plugin_times():
    """How long each plugin's code ran on the game's main thread (where the game waits for it) since
    developer mode came on or the measure started again, the slowest first."""
    measure = _runtime.timing()
    if measure is None:
        return []
    times, seconds = measure
    rows = [ui.text(f"{'ProLeak' if pid == 'core' else pid}: {total * 1000 / max(seconds, 1.0):.2f} ms a second, longest {longest * 1000:.1f} ms, "
                    f"{calls} call{'' if calls == 1 else 's'}")
            for pid, (calls, total, longest) in sorted(times.items(), key=lambda kv: (-kv[1][1], kv[0]))]
    return rows or [ui.text("No plugin code has run yet.")]


def _measure_again():
    _runtime.set_timing(True)
    ui.refresh("mods")


def _debug_games():
    """Record debug games: the switch, and while on, what the captures take, and sharing or clearing them."""
    status = json.loads(str(_runtime.bridge().DebugGamesJson()))
    if status is None:
        return [ui.text("Debug games are not available.")]
    on = bool(status.get("on"))
    about = "Every game is captured in full detail, apart from the recordings of Record games."
    if on:
        games, official = status.get("games"), status.get("official")
        about += (" Counting the debug games..." if games is None else
                  f" {games} game{'' if games == 1 else 's'} ({official} on the official servers), {_size(status.get('bytes') or 0)}.")
    rows = [ui._help(ui.toggle("Record debug games", bind=ui.state(on), on_change=_set_debug_games), about)]
    if not on:
        return rows
    work = status.get("work")
    if work == "report":
        rows.append(ui.text(f"Making the report: replaying game {min(status.get('done', 0) + 1, status.get('total', 0))} "
                            f"of {status.get('total', 0)} against ProLeak's server..."))
        return rows
    if work == "games":
        rows.append(ui.text("Saving the debug games..."))
        return rows
    if work == "clear":
        rows.append(ui.text("Removing the debug games..."))
        return rows
    if status.get("problem"):
        rows.append(ui.text(f"The debug games could not be cleared: {status['problem']}."))
    rows.append(ui.row(ui.button("Share report", on_click=_share_report, style="small", tone="primary"),
                       ui.button("Share debug games", on_click=_share_debug_games, style="small"),
                       ui.button("Clear", on_click=_clear_debug_games, style="small", tone="danger")))
    return rows


def _size(n):
    """Bytes as the menu writes them: 512 B, 3.4 KB, 120 MB, 1.2 GB."""
    for unit, scale in (("GB", 1 << 30), ("MB", 1 << 20), ("KB", 1 << 10)):
        if n >= scale:
            value = n / scale
            return f"{value:.1f} {unit}" if value < 100 else f"{value:.0f} {unit}"
    return f"{n} B"


def _set_debug_games(on):
    problem = _runtime.bridge().SetDebugGames(bool(on))
    if problem:
        ui.toast(ui._sentence(problem), header="Debug games")
    ui.refresh("mods")


def _share_report():
    problem = _runtime.bridge().ShareDebugReport()
    if problem:
        ui.toast(ui._sentence(problem), header="Share report")
    else:
        ui.toast("ProLeak replays each official game it captured against its own server; this can take a while.",
                 header="Share report")
    ui.refresh("mods")


def _share_debug_games():
    problem = _runtime.bridge().ShareDebugGames()
    if problem:
        ui.toast(ui._sentence(problem), header="Debug games")
    ui.refresh("mods")


def _clear_debug_games():
    ui.popup("Debug games", "Remove every debug game? The recordings of Record games stay. It cannot be undone.",
             buttons=("Remove", "Cancel"), on_result=lambda choice: _cleared() if choice == "Remove" else None)


def _cleared():
    problem = _runtime.bridge().ClearDebugGames()
    if problem:
        ui.toast(ui._sentence(problem), header="Debug games")
    ui.refresh("mods")


# The settings of the top bar's waves: each one's key of proleak.yml, its label and its help.
_WAVE_BAR = (
    ("wave_signals", "Team signals on the top bar's waves",
     "Left-click a wave on the top bar to tell your team you want to send on it, right-click to expect a send "
     "on it, middle-click to save for it. For each signal, the wave with the most votes from your team is marked: "
     "green for a send, red for a send to expect, blue for saving. Debug mode and replays keep their own clicks."),
    ("wave_timer_types", "Wave types beside the timer",
     "The coming wave's attack type shows left of the top bar's timer, and its defense type right of it."),
    ("wave_type_chart", "Damage chart in the wave tooltips",
     "A wave's tooltip on the top bar shows how each attack type fares against the wave, and how each defense "
     "type fares under its attack, in percent, the best for you first."),
    ("wave_hover_fighter", "Recommended fighter for the wave under the mouse",
     "While the mouse is on a wave of the top bar, the fighter circled in green is the one recommended for "
     "that wave."),
)


def _settings(status):
    """One line each, its meaning in its "?" tooltip. Special settings: the optimized split screens,
    the grouped cave sends, ProLeak's debug controls, the sandbox's free purchases and the top bar's waves, all on unless turned
    off, the detailed tooltips, off unless turned on, the game menu's background in a match, and how long a plugin's handler may run.
    Replay settings: what a replay starts with (its view,
    the interface hidden, the timeline), the view each build phase and each fight switches to, every
    lane shown in build phases and where its fighters' icons show, and how a jump catches up. The
    special settings end with the keys that act as Shift, Ctrl and Alt."""
    level = status.get("replay_catch_up", "fastest")
    catch_up = ui._help(ui.choice("Catching up after a jump", list(_CATCH_UP), on_change=_set_catch_up,
                                  bind=ui.state(_label(_CATCH_UP, level, "Fastest"))),
                        "A jump in a replay lands on the nearest saved point before the moment asked for, then plays "
                        "fast up to it. Smooth, Balanced and Fast slow down while the game stutters (Smooth the "
                        "soonest); Fastest never does; Normal speed plays on at the replay's own speed.")
    replay = status.get("replay") or {}
    waves = status.get("wave_bar") or {}
    return [ui.group(ui.heading("Special settings"),
                     ui._help(ui.toggle("Optimize split screens", bind=ui.state(status.get("render_savings", True)), on_change=_set_savings),
                              "The extra views of a split screen (the replay overview's, or a plugin's) draw without "
                              "shadows or smoothed edges, so the game stays smooth. Off, they look like the main view."),
                     ui._help(ui.toggle("Group the sends over each cave", bind=ui.state(status.get("count_cave_sends", True)),
                                        on_change=_set_cave_counts),
                              "The mercenaries and king upgrades sent to a lane show over its cave once for each kind, "
                              "with how many on the icon. Off, one icon for each, as the game shows them. Applies from "
                              "the next game."),
                     ui._help(ui.toggle("ProLeak's debug controls", bind=ui.state(status.get("debug_controls", True)),
                                        on_change=_set_debug_controls),
                              "In a game in debug mode (the Sandbox, or -debug in a custom game), ProLeak's tiles and "
                              "speed slider stand on the pause button, and the top bar's waves open on the mouse and "
                              "set, start or lock a wave on a click. Off, the game keeps its own debug links. Replays "
                              "and plugins' modes keep ProLeak's controls. In the Sandbox, a right click on a fighter "
                              "of the bottom bar also opens the fighters that can take its place."),
                     ui._help(ui.toggle("Free purchases in the Sandbox", bind=ui.state(status.get("sandbox_refunds", True)),
                                        on_change=_set_sandbox_refunds),
                              "After you buy something in the Sandbox, your gold and mythium return to 10000. Several "
                              "purchases in a row are refunded together after the last one. The mercenary send mode "
                              "starts at Save, and you can change it during the game."),
                     ui._help(ui.toggle("Detailed tooltips by default", bind=ui.state(status.get("detailed_tooltips", False)),
                                        on_change=_set_detailed_tooltips),
                              "Tooltips of fighters, upgrades and mercenaries show their details at once, and holding "
                              "Ctrl shows the short text. Off, holding Ctrl shows the details."),
                     *[ui._help(ui.toggle(label, bind=ui.state(waves.get(key, True)), on_change=_wave_bar_setter(key)), text)
                       for key, label, text in _WAVE_BAR],
                     ui._help(ui.slider("Game menu background", 0, 100, step=5,
                                        bind=ui.state(status.get("game_menu_opacity", 75)), on_change=_set_game_menu_opacity),
                              "How much the background of the menu Escape opens in a match, and of the menus opened "
                              "from it, hides the game, in percent. At 100 it is the game's own animated background; "
                              "lower, plain black that lets the game show through, down to only the menus' lines at 0."),
                     ui._help(ui.slider("Slow plugin limit", 10, 500, step=5, bind=ui.state(status.get("plugin_handler_ms", 50)),
                                        on_change=_set_plugin_handler_ms),
                              "How long one plugin's event handler, button or timer may run, in milliseconds, before it "
                              "counts as slow. Slow calls still finish, and the game waits for them. ProLeak turns a "
                              "plugin off when its slow calls take half of the last 10 s."),
                     *[_modifier_key(modifier, status) for modifier in _MODIFIERS]),
            ui.group(ui.heading("Replay settings"),
                     _replay_choice("View at the start", "replay_start_view", _VIEWS, replay,
                                    "The view through the first build phase, while the players connect. Overview: every "
                                    "lane at once. Overview from above: the same, looking straight down. Standard: the "
                                    "game's own view of the recorded player's lane."),
                     _replay_toggle("Hide the interface at the start", "replay_start_hide_interface", replay,
                                    "A replay starts without the chat, the game's messages and the speed slider."),
                     _replay_toggle("Show the timeline at the start", "replay_start_timeline", replay,
                                    "A replay starts with its timeline over the top bar, to jump to any moment."),
                     _replay_choice("View when a build phase starts", "replay_build_view", _PHASE_VIEWS, replay,
                                    "The view a replay switches to as each build phase after the first starts. -autoview in the "
                                    "chat stops these switches for the replay."),
                     _replay_choice("View when a fight starts", "replay_fight_view", _PHASE_VIEWS, replay,
                                    "The view a replay switches to as each fight starts."),
                     _replay_choice("2v2 overview", "replay_2v2_overview", _OVERVIEW_2V2, replay,
                                    "How the overview shows a 2v2 game. One camera: all four lanes from high above, "
                                    "each side's half cutting to its king, as the game's own stream view shows it. Two "
                                    "cameras: a view per team on its two lanes, as the 4v4 overview shows each pair, which "
                                    "the mouse wheel zooms and -cameras tunes."),
                     _replay_toggle("Every lane's fighters in build phases", "replay_autotab", replay,
                                    "In the overview, every lane shows its fighters through each build phase, as Tab "
                                    "shows one lane's."),
                     _replay_choice("Fighter icons in build phases", "replay_autotab_icons", _ICONS, replay,
                                    "Where the fighters' icons show while every lane shows its fighters: over the "
                                    "units, alone (the units hidden), or on the ground under the units."),
                     _replay_multi("Lane results on the ground", "replay_lane_marks", _LANE_MARKS, replay,
                                   "What shows over a lane as it leaks or clears in a watched game. Result: LEAK or the "
                                   "pro leak over the percent leaked, or CLEARED. Time: how long into the fight it came. "
                                   "Survivors: on a clear, the share of the lane's fighters still standing. Nothing "
                                   "ticked: no mark."),
                     catch_up)]


# Where autotab's icons show, and the view a replay starts in, as the choices name them.
_ICONS = {"Over the units": "over", "Alone, units hidden": "alone", "On the ground, under the units": "ground"}
_VIEWS = {"Overview": "overview", "Overview from above": "top_down", "Standard": "standard"}
# What a lane's mark on the ground shows, as the choice names each part.
_LANE_MARKS = {"Result": "result", "Time": "time", "Survivors": "survivors"}
# The view each build phase or fight switches to as it starts.
_PHASE_VIEWS = {"Keep the current view": "keep", "Overview": "overview", "Overview from above": "top_down"}
# How the overview shows a 2v2 game.
_OVERVIEW_2V2 = {"One camera, as the game": "one_camera", "Two cameras, as 4v4": "two_cameras"}


def _label(choices, value, default):
    return next((k for k, v in choices.items() if v == value), default)


def _replay_toggle(label, key, replay, help_text):
    return ui._help(ui.toggle(label, bind=ui.state(replay.get(key, "true") == "true"),
                              on_change=lambda on: _set_replay(key, "true" if on else "false")), help_text)


def _replay_choice(label, key, choices, replay, help_text):
    first = next(iter(choices))
    return ui._help(ui.choice(label, list(choices), bind=ui.state(_label(choices, replay.get(key), first)),
                              on_change=lambda picked: _set_replay(key, choices.get(picked, picked))), help_text)


def _replay_multi(label, key, choices, replay, help_text):
    """A replay setting that is a list of parts (proleak.yml writes "result, time", or "off")."""
    held = {part.strip() for part in str(replay.get(key, "result, time, survivors")).split(",")}
    return ui._help(ui.multi(label, list(choices), bind=ui.state([k for k, v in choices.items() if v in held]),
                             on_change=lambda picked: _set_replay(key, ", ".join(v for k, v in choices.items() if k in (picked or [])) or "off")),
                    help_text)


def _set_replay(key, value):
    problem = _runtime.bridge().SetReplayView(key, value)
    if problem:
        ui.toast(ui._sentence(problem), header="Special settings")
    ui.refresh("mods")


# How hard a replay jump plays on to its point, as the choice names it: from the watcher's own
# speed, through rates that drop sooner or later while the game's frames run long, to the fastest
# rate whatever the frames.
_CATCH_UP = {"Normal speed": "normal", "Smooth": "smooth", "Balanced": "balanced", "Fast": "fast", "Fastest": "fastest"}


def _set_catch_up(label):
    problem = _runtime.bridge().SetReplayCatchUp(_CATCH_UP.get(label, label))
    if problem:
        ui.toast(ui._sentence(problem), header="Special settings")
    ui.refresh("mods")


# The modifiers a key can act as, by the name the bridge takes, as the settings name them.
_MODIFIERS = {"shift": "Shift", "ctrl": "Ctrl", "alt": "Alt"}


def _modifier_key(modifier, status):
    """The key that acts as a modifier: click it, then press a key or a mouse button; right-click clears it."""
    name = _MODIFIERS[modifier]
    control = ui.key(f"Key acting as {name}", bind=ui.state((status.get("modifier_keys") or {}).get(modifier, "")),
                     on_change=lambda key: _set_modifier_key(modifier, key))
    control.props["default"] = ""
    return ui._help(control, f"While this key is held the game reads {name} as held, as if you held it: a mouse "
                             f"button can stand in for {name}. Right-click clears it.")


def _set_modifier_key(modifier, key):
    problem = _runtime.bridge().SetModifierKey(modifier, key or None)
    if problem:
        ui.toast(ui._sentence(problem), header="Special settings")
    ui.refresh("mods")


def _set_cave_counts(on):
    _runtime.bridge().SetCountCaveSends(bool(on))
    ui.refresh("mods")


def _set_debug_controls(on):
    _runtime.bridge().SetDebugControls(bool(on))
    ui.refresh("mods")


def _set_sandbox_refunds(on):
    _runtime.bridge().SetSandboxRefunds(bool(on))
    ui.refresh("mods")


def _set_detailed_tooltips(on):
    _runtime.bridge().SetDetailedTooltips(bool(on))
    ui.refresh("mods")


def _wave_bar_setter(key):
    def change(on):
        problem = _runtime.bridge().SetWaveBar(key, bool(on))
        if problem:
            ui.toast(ui._sentence(problem), header="Special settings")
        ui.refresh("mods")
    return change


def _set_plugin_handler_ms(value):
    _runtime.bridge().SetPluginHandlerMs(int(round(float(value))))


def _set_game_menu_opacity(value):
    _runtime.bridge().SetGameMenuOpacity(int(round(float(value))))


def _set_savings(on):
    _runtime.bridge().SetRenderSavings(bool(on))
    ui.refresh("mods")


def _set_dev(on):
    problem = _runtime.bridge().SetDevMode(bool(on))
    if problem:
        ui.toast(ui._sentence(problem), header="Developer mode")
    ui.refresh("mods")


def _add_plugin():
    problem = _runtime.bridge().ImportDevPlugin()
    if problem:
        ui.toast(ui._sentence(problem), header="Developer mode")


def _about(status, dist):
    """The About tab: the logo, the version and links, the game version and the credits."""
    links = [("GitHub", lambda: _open("github"), "quiet"), ("Website", lambda: _open("website"), "quiet")]
    update = _core_update(dist)
    build = f", build {status['build_time']}" if status.get("build_time") else ""
    about = ui.entry("ProLeak", f"ProLeak v{status['version']}{build}", "Free software under the GNU AGPL 3.0 by kidev", buttons=links)
    about.children[-1].children.append(ui._kofi(lambda: _open("kofi")))
    return [ui._logo(),
            about,
            *([ui.group(ui.heading("Update"), *update)] if update else []),
            *_game_version(),
            ui.group(ui.heading("Credits"),
                     ui.text("Legion TD 2 is made by AutoAttack Games."),
                     ui.text("ProLeak runs on BepInEx and HarmonyX, Python through Python.NET and CPython, "
                             "and YAML through YamlDotNet."))]


# The log's levels, as the filter names them, by the level each line names ("12:00:00 WARNING core: ..."),
# and the tone each shows in.
_LEVELS = {"Info": ("DEBUG", "INFO"), "Warnings": ("WARNING",), "Errors": ("ERROR",)}
_LOG_TONES = {"WARNING": "warn", "ERROR": "bad"}
_log_shown = list(_LEVELS)


def _logs():
    """The Logs tab: a line with the search on the left and the levels to show on the right, then the
    last lines of the log, scrolling on their own, warnings orange and errors red."""
    lines = [str(line) for line in json.loads(str(_runtime.bridge().LogTail("", 200)))]
    wanted = {level for name in _log_shown for level in _LEVELS.get(name, ())}
    words = _log_search[0].casefold().split()
    shown = []
    for line in lines:
        parts = line.split(" ", 2)
        level = parts[1] if len(parts) > 1 else ""
        if (level in wanted or (level not in _LOG_TONES and "INFO" in wanted)) and all(w in line.casefold() for w in words):
            shown.append(ui._line(line, _LOG_TONES.get(level)))
    if not lines:
        shown = [ui.text("Nothing logged yet.")]
    elif not shown:
        shown = [ui.text("No line matches." if words else "No line of the levels shown.")]
    pick = ui.multi("", list(_LEVELS), bind=ui.state(list(_log_shown)), on_change=_show_levels)
    return [ui._bar(ui._search(ui.state(_log_search[0]), _search_log), pick), ui._scroll(*shown)]


# What the log's search looks for.
_log_search = [""]


def _search_log(text):
    _log_search[0] = str(text or "").strip()
    ui.refresh("mods")


def _show_levels(names):
    _log_shown[:] = [n for n in _LEVELS if n in (names or [])]
    ui.refresh("mods")


def _open(link):
    problem = _runtime.bridge().OpenLink(link)
    if problem:
        ui.toast(ui._sentence(problem), header="About")


def _title(dist):
    core = (dist or {}).get("core") or {}
    if core.get("state") == "restart":
        return "Mods (restart to finish the update)"
    if core.get("latest"):
        return f"Mods (ProLeak {core['latest']} available)"
    return "Mods"


def _core_update(dist):
    core = (dist or {}).get("core") or {}
    if core.get("check_error"):
        return [ui.text(f"ProLeak could not check for updates: {core['check_error']}.")]
    if not core.get("latest"):
        return []
    state = core.get("state")
    if state == "restart":
        return [ui.text(f"ProLeak {core['latest']} is installed. Restart the game to finish the update.")]
    parts = [ui.text(f"ProLeak {core['latest']} is available.")]
    if core.get("notes"):
        parts.append(ui.text(f"Release notes: {core['notes']}"))
    if state == "updating":
        parts.append(ui.text("Updating ProLeak..."))
        return parts
    if state == "failed":
        parts.append(ui.text(f"Update failed: {core.get('error')}"))
    note = _refused.get("core")
    if note:
        parts.append(ui.text(note))
    parts.append(ui.row(ui.button("Update ProLeak", on_click=_update_core, style="small")))
    return parts


def _stream():
    """The Advanced tab's Stream, in one box: turning it on and off, its token, and what it shares."""
    status = json.loads(str(_runtime.bridge().StreamStatusJson()))
    if status is None:
        return [ui.group(ui.heading("Stream"), ui.text("The stream is not available."))]
    running = status.get("running")
    lines = ["Sends what happens in the game to programs on this computer, such as an OBS overlay or a bot."]
    if running:
        clients = status.get("clients", 0)
        lines.append(f"127.0.0.1:{status['port']}, {clients} client{'' if clients == 1 else 's'}")
    if status.get("error"):
        lines.append(ui._sentence(status["error"]))
    if _renewed:
        lines.append("New token: clients must use it from now on (ProLeak/data/stream.json).")
    buttons = [("Turn off the stream", lambda: _set_stream(False), "primary") if running
               else ("Turn on the stream", lambda: _set_stream(True), "primary")]
    if running:
        buttons.append(("New token", _renew_token, "quiet"))
    badge, tone = ("Listening", "good") if running else ("Off", "neutral")
    shares = [
        ui._help(ui.toggle("Share events", bind=ui.state(status.get("events", True)),
                           on_change=lambda on: _set_share("events", on)),
                 "The game events, as plugins receive them: builds, waves, leaks, chat."),
        ui._help(ui.toggle("Share log lines", bind=ui.state(status.get("log", False)),
                           on_change=lambda on: _set_share("log", on)),
                 "ProLeak's and the plugins' log lines, which may name folders on this computer."),
        ui._help(ui.toggle("Share the world", bind=ui.state(status.get("world", True)),
                           on_change=lambda on: _set_share("world", on)),
                 "Every player and every unit of the game shown, with positions and health: the whole state "
                 "once, then what changed. The game reads the world only while a program is connected."),
    ]
    if status.get("world", True):
        shares.append(ui._help(ui.slider("World updates a second", 1, 30, step=1, bind=ui.state(status.get("rate", 5)),
                                         on_change=lambda value: _set_share("rate", int(round(float(value))))),
                               "How often the world goes out. More is smoother for the programs, and costs the "
                               "game a little more."))
    box = ui.entry("Stream", *lines, buttons=buttons, badge=badge, tone=tone)
    box.children.extend(shares)
    return [box]


def _set_share(key, value):
    status = json.loads(str(_runtime.bridge().StreamStatusJson())) or {}
    shares = {"events": status.get("events", True), "log": status.get("log", False),
              "world": status.get("world", True), "rate": status.get("rate", 10)}
    shares[key] = value
    _runtime.bridge().SetStreamShares(bool(shares["events"]), bool(shares["log"]), bool(shares["world"]),
                                      int(shares["rate"]))
    ui.refresh("mods")


_STATES = {"Changed": "changed", "Missing": "missing on this game version", "Failed": "failed this session",
           "Forced": "running anyway"}


def _game_version():
    drift = json.loads(str(_runtime.bridge().DriftJson()))
    if drift["same"]:
        return [ui.entry("Game version", f"Running game {drift['running']}, the one ProLeak was built for.",
                         badge="As built", tone="good")]
    lines = [f"Built for game {drift['built']}, running {drift['running']}."
             if drift["built"] != drift["running"] else f"Running game {drift['running']}, but its files differ from the build."]
    if not drift["features"]:
        lines.append("Nothing ProLeak uses changed.")
    buttons = []
    for f in drift["features"]:
        lines.append(f"{f['id']}: {_STATES.get(f['state'], f['state'].lower())}. {ui._sentence(f['reason'])}")
        if f["state"] == "Changed":
            buttons.append((f"Run {f['id']} anyway", lambda i=f["id"]: _force(i), "quiet"))
    for u in drift.get("unknown", []):
        if u.get("detail", "").startswith("the game left"):
            lines.append(f"{u['name']}: {u['detail']}; recordings that hold it do not play back.")
        else:
            lines.append(f"The server sent {u['name']} ({u['tag']}, {u['subject']}) {u['count']} times. ProLeak does not know this message.")
    if buttons:
        lines.append("A part run anyway keeps running anyway at each start until the game no longer changes it; "
                     "it may misbehave. If the game then does not close cleanly, it is turned off again.")
    return [ui.entry("Game version", *lines, buttons=buttons, badge="Changed", tone="busy")]


def _force(feature):
    problem = _runtime.bridge().ForceFeature(feature)
    if problem:
        ui.toast(ui._sentence(problem), header="Game version")
    ui.refresh("mods")


# Whose names and ids a shared recording keeps, each group with its share_keep: names.
# What a shared copy keeps: the players whose names it keeps, and those whose account ids it keeps,
# each player as the choice names them, by their share_keep: name; and every name in the order the
# setting lists them.
_KEEP_NAMES = {"You": "my_name", "Your teammates": "ally_names", "Your opponents": "enemy_names"}
_KEEP_IDS = {"You": "my_id", "Your teammates": "ally_ids", "Your opponents": "enemy_ids"}
_KEEP_ORDER = ("my_name", "my_id", "ally_names", "ally_ids", "enemy_names", "enemy_ids")


def _record():
    """The Advanced tab's Recordings: Record games, what a shared copy keeps, and moving the
    recordings that no longer play aside."""
    status = json.loads(str(_runtime.bridge().RecordStatusJson()))
    if status is None:
        return [ui.group(ui.heading("Recordings"), ui.text("Recording games is not available."))]
    on = bool(status.get("on"))
    lines = []
    if status.get("file") and not on:
        lines.append("This game is still recorded; the change applies from the next game.")
    if status.get("error"):
        lines.append(ui._sentence(status["error"]))
    kept = set(status.get("share_keep") or [])
    names = ui._help(ui.multi("Shared copies keep the names of", list(_KEEP_NAMES),
                              bind=ui.state([who for who, key in _KEEP_NAMES.items() if key in kept]),
                              on_change=lambda picked: _set_keep(_KEEP_NAMES, picked)),
                     "Share (in the Recordings tab and the match history) saves a copy of a recording to send. "
                     "The copy keeps the names of the players ticked here; every other name becomes Player and "
                     "its slot, such as Player 5.")
    ids = ui._help(ui.multi("Shared copies keep the account ids of", list(_KEEP_IDS),
                            bind=ui.state([who for who, key in _KEEP_IDS.items() if key in kept]),
                            on_change=lambda picked: _set_keep(_KEEP_IDS, picked)),
                   "A shared copy keeps the account ids of the players ticked here; every other account id "
                   "becomes a stand-in. An account id finds the player's profile.")
    return [ui.group(ui.heading("Recordings"),
                     ui._help(ui.toggle("Record games", bind=ui.state(on), on_change=_set_record),
                              "Saves each game you play from the next one, to watch it again from the Recordings tab."),
                     *[ui.text(line) for line in lines],
                     names, ids,
                     ui.row(ui._small("Move old recordings", _ask_move_old, "danger"),
                            ui._hint("Moves every recording that can no longer be watched on this game version (the "
                                     "Recordings tab marks them \"cannot be watched\") into the recordings/.old folder, "
                                     "after asking. They leave the list; their files stay, and moving one back lists it "
                                     "again.")))]


def _ask_move_old():
    ui.popup("Recordings", "Move every recording that can no longer be watched on this game version into the "
             "recordings/.old folder? They leave the list; their files stay there.",
             buttons=("Move", "Cancel"), on_result=lambda label: _move_old() if label == "Move" else None)


def _move_old():
    problem = _runtime.bridge().MoveOldRecordings()
    if problem:
        ui.toast(ui._sentence(problem), header="Recordings")
    else:
        ui.toast("Checking the recordings; the old ones move once checked.", header="Recordings")


def _set_keep(keys, picked):
    """The players ticked in one of the share choices (`keys`, names or account ids) changed."""
    status = json.loads(str(_runtime.bridge().RecordStatusJson())) or {}
    kept = set(status.get("share_keep") or []) - set(keys.values())
    kept |= {keys[who] for who in picked or [] if who in keys}
    problem = _runtime.bridge().SetShareKeep(json.dumps([k for k in _KEEP_ORDER if k in kept]))
    if problem:
        ui.toast(ui._sentence(problem), header="Recordings")
    ui.refresh("mods")


def _share(file):
    problem = _runtime.bridge().ShareRecording(file)
    if problem:
        ui.toast(ui._sentence(problem), header="Recordings")


def _set_record(on):
    _runtime.bridge().SetRecord(bool(on))
    ui.refresh("mods")


_RATES = (0.5, 1.0, 2.0, 4.0, 8.0)


def _clock(seconds):
    return f"{int(seconds) // 60}:{int(seconds) % 60:02d}"


_QUEUES = {"Normal": "Ranked", "BeginnerBots": "Beginner bots", "VeryEasyBots": "Bronze bots", "EasyBots": "Silver bots",
           "MediumBots": "Gold bots", "HardBots": "Platinum bots", "InsaneBots": "Diamond bots", "Custom": "Custom",
           "Classic": "Classic", "Arcade": "Arcade", "Sandbox": "Sandbox"}


def _queue(name):
    """A queue type as words: the game's known ones by their name in the game, others split at capitals."""
    if name in _QUEUES:
        return _QUEUES[name]
    words = "".join(" " + c.lower() if c.isupper() else c for c in (name or "")).strip()
    return words[:1].upper() + words[1:] if words else "Unknown"


# The Recordings tab's filter, as the choice names it: whether a recording (as the index names
# it) shows under it.
_RECORDING_FILTERS = {
    "All": lambda r: True,
    "Won": lambda r: not r.get("cut") and r.get("result") == "Won",
    "Lost": lambda r: not r.get("cut") and r.get("result") == "Lost",
    "Official": lambda r: not r.get("local"),
    "Local": lambda r: bool(r.get("local")),
    "Cut short": lambda r: bool(r.get("cut")),
}


def _recordings():
    """The recordings, newest first, a page at a time: as many as fit the tab (at most the bridge's
    page), under a line with the search, the page links, the filter and Import. Searched or
    filtered, the list is what matches of every recording."""
    bridge = _runtime.bridge()
    size = min(max(1, _fits.get("recordings") or _GUESS["recordings"]), int(bridge.RecordingsPageSize))
    page = max(0, _pages["recordings"])
    view = _view["recordings"]
    keep = _RECORDING_FILTERS.get(view["filter"], _RECORDING_FILTERS["All"])
    words = view["search"].casefold().split()
    searched = bool(words) or view["filter"] != "All"
    if searched:
        found = [r["file"] for r in json.loads(str(bridge.RecordingIndexJson()))
                 if keep(r) and all(w in _recording_haystack(r) for w in words)]
        pages = max(1, -(-len(found) // size))
        _totals["recordings"] = len(found)
        _pages["recordings"] = page = min(page, pages - 1)
        entries = json.loads(str(bridge.RecordingsNamedJson(json.dumps(found[page * size:(page + 1) * size]))))["recordings"]
    else:
        listing = json.loads(str(bridge.RecordingsJson(size, page * size)))
        pages = max(1, -(-listing["total"] // size))
        _totals["recordings"] = listing["total"]
        if page >= pages:
            # Recordings went (deleted, moved): the last page there is.
            _pages["recordings"] = page = pages - 1
            listing = json.loads(str(bridge.RecordingsJson(size, page * size)))
        entries = listing["recordings"]
    bar = _list_bar("recordings", list(_RECORDING_FILTERS), page, pages, ui._small("Import", _import))
    if not entries:
        return [bar, ui.text("No recording matches." if searched else
                             "No recordings yet. Turn on Record games in the Advanced tab, then play a game, or import one.")]
    return [bar, ui._fit("recordings", size, "recordings" not in _fits, ui._matches(*[_recording_row(r) for r in entries]),
                         inner=True, even=True)]


def _recording_haystack(r):
    """What a search of the recordings looks through: the date, how the game ended, the queue,
    official or local, the board and the game version."""
    name = r.get("file") or ""
    ended = "Cut short" if r.get("cut") else (r.get("result") or "Left")
    board = "2v2 board" if str(r.get("map") or "").endswith("_2v2") else "classic board"
    where = "Local" if r.get("local") else "Official"
    return " ".join((_stamp(name), ended, _queue(r.get("queue")), where, board, f"Game {r.get('version') or ''}")).casefold()


def _import():
    problem = _runtime.bridge().ImportRecording()
    if problem:
        ui.toast(ui._sentence(problem), header="Recordings")


def _recording_row(r):
    """One recording as a row of the game's match history, its buttons on one line under it."""
    name = r["file"]
    if r.get("cut"):
        result, tone = "Cut short", "busy"
    elif r.get("result") == "Won":
        result, tone = "Won", "good"
    elif r.get("result") == "Lost":
        result, tone = "Lost", "bad"
    else:
        result, tone = (r.get("result") or "Left"), "neutral"
    board = "2v2 board" if r.get("map", "").endswith("_2v2") else "classic board"
    game = {"date": _stamp(name), "result": result, "tone": tone, "queue": _queue(r.get("queue")),
            "place": f"{'Local' if r.get('local') else 'Official'}, {board}", "wave": r.get("waves") or None,
            "size": f"{max(r.get('size', 0), 100_000) / 1_000_000:.1f} MB"}
    if r.get("card"):
        game["card"] = r["card"]
    if r.get("wave_icon"):
        game["wave_icon"] = r["wave_icon"]
    # A recording of another game says so, and whether it still plays here; one that does not has
    # no Watch button.
    replay = r.get("replay") or "current"
    played_on = f"Game {r.get('version') or 'unknown'}"
    if replay in _REPLAY_NOTES:
        game["note"], game["note_tone"] = f"{played_on}: {_REPLAY_NOTES[replay][0]}", _REPLAY_NOTES[replay][1]
    buttons = [] if replay == "refused" else [ui.button("Watch", on_click=lambda: _watch(name), style="small", tone="primary")]
    return ui._match(game, ui.row(*buttons, ui.button("Share", on_click=lambda: _share(name), style="small"),
                                  ui.button("Delete", on_click=lambda: _ask_delete(name), style="small", tone="danger"),
                                  align="split"))


# What a recording of another game says under its size, by what its check found, and in which tone.
_REPLAY_NOTES = {"checking": ("checking whether it still plays...", "neutral"),
                 "translated": ("still plays, converted", "busy"),
                 "refused": ("cannot be watched on this version", "bad")}


def _stamp(name):
    return f"{name[0:4]}-{name[4:6]}-{name[6:8]} {name[9:11]}:{name[11:13]}" if len(name) >= 13 else name


def _ask_delete(file):
    ui.popup("Recordings", f"Delete the recording of {_stamp(file)}? It cannot be brought back.", buttons=("Delete", "Cancel"),
             on_result=lambda label: _delete(file) if label == "Delete" else None)


def _delete(file):
    problem = _runtime.bridge().DeleteRecording(file)
    if problem:
        ui.toast(ui._sentence(problem), header="Recordings")
    ui.refresh("mods")


_waiting_watch = None    # the file asked for while its recording is read; the core says when it is


def _watch(file, waited=False):
    global _waiting_watch
    check = json.loads(str(_runtime.bridge().WatchCheck(file)))
    if check["kind"] == "Reading":
        # A long game is read away from the frame; changed() goes on once it is.
        if not waited:
            ui.toast("Reading the recording...", header="Recordings")
        _waiting_watch = file
        return
    _waiting_watch = None
    if check["kind"] == "Same":
        _start_watching(file, False)
    elif check["kind"] == "Translated":
        ui.popup("Recordings", "\n".join(check["lines"]), buttons=("Watch anyway", "Cancel"),
                 on_result=lambda label: _start_watching(file, True) if label == "Watch anyway" else None)
    else:
        ui.popup("Recordings", "\n".join(check["lines"]), buttons=("Close",))


def _start_watching(file, accept):
    problem = _runtime.bridge().Watch(file, accept)
    if problem:
        ui.toast(ui._sentence(problem), header="Recordings")
    ui.refresh("mods")


def _watching():
    """The replay playing, its controls and where it stands: in developer mode only."""
    status = json.loads(str(_runtime.bridge().WatchStatusJson()))
    if not status:
        return []
    lines = [f"{status['file']}.", f"{_clock(status['seconds'])} of {_clock(status['length'])}, at {status['rate']:g}x."]
    if status.get("waiting"):
        lines.append("Waiting for the game to load.")
    if status.get("finished"):
        lines.append("The recording has ended.")
    if status.get("stopped"):
        lines.append(f"Playback stopped: {status['stopped']}.")
    buttons = [("Resume", lambda: _control("resume", 0.0), "primary") if status.get("paused")
               else ("Pause", lambda: _control("pause", 0.0), "primary")]
    buttons += [(f"{r:g}x", lambda r=r: _control("rate", r), "quiet") for r in _RATES]
    buttons.append(("Leave", lambda: _control("leave", 0.0), "quiet"))
    return [ui.entry("Watching", *lines, buttons=buttons, badge="Paused" if status.get("paused") else "Playing",
                     tone="neutral" if status.get("paused") else "good")]


def _control(op, value):
    problem = _runtime.bridge().WatchControl(op, value)
    if problem:
        ui.toast(ui._sentence(problem), header="Watching")
    ui.refresh("mods")


_renewed = False


def _set_stream(on):
    _runtime.bridge().SetStream(on)
    ui.refresh("mods")


def _renew_token():
    global _renewed
    _renewed = _runtime.bridge().RenewStreamToken() is None
    ui.refresh("mods")


def _registry_row(e):
    pid = e["id"]
    lines = [e.get("description", "")]
    buttons = []
    badge, tone = None, "neutral"
    if e.get("busy"):
        badge, tone = "Installing...", "busy"
    elif e.get("installed") and e.get("from_registry"):
        badge, tone = f"Installed {e['installed']}", "good"
    elif e.get("installed"):
        lines.append("A plugin with this id is already installed by hand.")
    elif e.get("reason"):
        lines.append(ui._sentence(e["reason"]))
    elif e.get("latest"):
        buttons.append(("Install", lambda: _install(pid)))
    else:
        lines.append("Looking up the approved version...")
    if e.get("error"):
        lines.append(f"Install failed: {e['error']}")
    if _refused.get(pid):
        lines.append(_refused[pid])
    title = e.get("name") or pid
    return ui.entry(title, *lines, buttons=buttons, badge=badge, tone=tone, author=e.get("author"), version=e.get("latest"),
                    icon=e.get("icon") or _HELMET)


# A plugin without an icon shows ProLeak's helmet (ui/bot-base.svg, which UiHost ships).
_HELMET = "proleak/bot-base.svg"

# The game's cycle arrows (its change-pose button).
_RELOAD = "hud/img/small-icons/cycle.png"

_BADGES = {"Loaded": ("Loaded", "good"), "Disabled": ("Disabled", "bad"), "Faulted": ("Faulted", "bad"),
           "Refused": ("Refused", "bad"), "Unavailable": ("Unavailable", "bad")}


def _plugin_row(pl, dist=None):
    pid = pl["id"]
    known = dist is not None and not dist.get("error") and not dist.get("checking")
    source = ((dist or {}).get("plugins") or {}).get(pid) or {}
    badge, tone = _BADGES.get(pl["state"], (pl["state"], "neutral"))
    # A disabled plugin says so in its badge alone: the row keeps its height.
    reason = "" if pl["state"] == "Disabled" else ui._sentence(pl.get("reason", ""))
    if "name" not in pl:
        return ui.entry(pid, reason, badge=badge, tone=tone)
    enabled = pl["state"] != "Disabled"
    wanted = _pending.get(pid)
    if wanted is not None and wanted == enabled:
        _pending.pop(pid)           # the change has landed
    elif wanted is not None:
        enabled = wanted
        badge, tone = ("Enabling..." if wanted else "Disabling..."), "busy"
        reason = ""
    elif pid in _reloading:
        badge, tone, reason = "Reloading...", "busy", ""
    elif pid in _removing:
        badge, tone, reason = "Uninstalling...", "busy", ""
    elif source.get("busy"):
        badge, tone = "Updating...", "busy"
    # Settings and an update on the left; on the right, as the recordings' Delete, what changes
    # whether the plugin runs: Disable (amber) or Enable (green), Reload (the game's cycle icon,
    # without a tooltip), Uninstall or Delete (red).
    start = []
    if pl.get("settings"):
        start.append(ui._small("Settings", lambda: _open_settings(pl), "primary"))
    update = source.get("update")
    if update and not source.get("busy"):
        start.append(ui._small(f"Update to {update}", lambda: _update(pid)))
    end = [ui._small("Disable", lambda: _toggle(pid, False), "warn") if enabled else ui._small("Enable", lambda: _toggle(pid, True), "good"),
           ui._small("Reload", lambda: _reload(pid), "quiet", icon=_RELOAD, tip=False)]
    dev = bool(source.get("dev"))
    if dist is not None and pid not in _removing:
        end.append(ui._small("Delete", lambda: _ask_delete_plugin(pl), "danger") if dev
                   else ui._small("Uninstall", lambda: _ask_uninstall(pl), "danger"))
    lines = [reason, pl.get("description", "")]
    if source.get("error"):
        lines.append(f"Update failed: {source['error']}")
    if source.get("check_error"):
        lines.append(f"Could not check for updates: {source['check_error']}.")
    if _refused.get(pid):
        lines.append(_refused[pid])
    # Without an icon of its own, the one its latest approved version has, else ProLeak's helmet.
    listed = next((e for e in (dist or {}).get("registry") or [] if e["id"] == pid), {})
    # A plugin added from a folder on this computer is marked Local, top right.
    box = ui.entry(pl["name"], *lines, badge=badge, tone=tone, author=pl["author"], version=pl["version"],
                   icon=pl.get("icon") or listed.get("icon") or _HELMET, corner="Local" if dev else None)
    # A plugin copied in by hand: a tag beside its state.
    if known and pid in (dist.get("plugins") or {}) and not source.get("from_registry") and not dev:
        box.children[0].props["tag"] = "Not from the registry"
    box.children.append(ui.row(*start, ui.row(*end, align="end"), align="split"))
    return box


def changed():
    """The core changed a plugin's state, or read a recording asked for: show it, and go on watching."""
    _reloading.clear()
    _removing.intersection_update(pl["id"] for pl in _plugins())
    _refused.clear()
    ui.refresh("mods")
    if _waiting_watch is not None:
        _watch(_waiting_watch, waited=True)


def friends_joined():
    """This player joined a friend's lobby: the Mods menu opens on Multiplayer (when it shows)."""
    ui._open_for("core", "mods", tab="Multiplayer")


_pending = {}       # plugin id -> enabled state asked for and not shown by the core yet
_reloading = set()  # plugin ids asked to reload; the core reloads them at the next frame
_refused = {}       # plugin id (or "core") -> why the last install or update could not start
_removing = set()   # plugin ids asked to uninstall and still installed


def _start(key, answer):
    if answer is not None:
        _refused[key] = ui._sentence(answer)
    else:
        _refused.pop(key, None)
    ui.refresh("mods")


def _install(pid):
    _start(pid, _runtime.bridge().InstallPlugin(pid))


def _ask_uninstall(pl):
    ui.popup("Mods", f"Uninstall {pl['name']}? Its files are deleted; its settings and saved values stay.",
             buttons=("Uninstall", "Cancel"), on_result=lambda label: _uninstall(pl["id"]) if label == "Uninstall" else None)


def _ask_delete_plugin(pl):
    ui.popup("Mods", f"Delete {pl['name']}? This deletes its folder, ProLeak/plugins/{pl['id']}, from the disk; Disable "
             "keeps the files. The folder it was added from stays. Its settings and saved values stay.",
             buttons=("Delete", "Cancel"), on_result=lambda label: _uninstall(pl["id"]) if label == "Delete" else None)


def _uninstall(pid):
    answer = _runtime.bridge().UninstallPlugin(pid)
    if answer is None:
        _removing.add(pid)
    _start(pid, answer)


def _update(pid):
    _start(pid, _runtime.bridge().UpdatePlugin(pid))


def _update_core():
    _start("core", _runtime.bridge().UpdateProLeak())


def _reload(pid):
    _runtime.bridge().ReloadPlugin(pid)
    _reloading.add(pid)
    ui.refresh("mods")


def _toggle(pid, enabled):
    _runtime.bridge().SetPluginEnabled(pid, enabled)
    # The core applies it at the next frame; show the request now.
    _pending[pid] = enabled
    ui.refresh("mods")


class _PluginSetting:
    """Binds a form widget to another plugin's setting (the Mods menu edits for the user)."""

    def __init__(self, pid, key, value):
        self.pid = pid
        self.key = key
        self.value = value
        self._watchers = []

    def _get(self, owner):
        return self.value

    def _set(self, owner, v):
        with mapped():
            _runtime.bridge().SetPluginSettingJson(self.pid, self.key, json.dumps(v))
        self.value = v
        settings._changed(self.pid, self.key)


def _open_settings(pl):
    name = f"mods.settings.{pl['id']}"

    def build(p):
        p.add(*ui._settings_widgets(pl["settings"],
                                    lambda key: _PluginSetting(pl["id"], key, pl["values"].get(key))))

    ui.page(name, title=f"{pl['name']} settings")(build)
    ui.open(name)
