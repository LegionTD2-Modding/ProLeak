"""Game modes: your own rules on ProLeak's local server.

A mode runs in two places. Its client-scope code is the rest of your plugin (`proleak.on`,
`ui`, ...). Its server scope is the code this module calls: the `setup` given to `mode`, the
handlers given to `on`, and the policies and timers they set. Only server-scope code of the mode
the server runs reaches the server. Anything else raises `NotAllowedHere`.

Server scope must be deterministic: use `game.random` and the server clock (`game.tick`,
`game.after`, `game.every`), never `random` or `time`, so a game replays the same.
"""
from __future__ import annotations

import json
import random as _random
from collections.abc import Callable

from . import _api, _runtime
from ._api import Handler
from ._events import Event
from .errors import ModeError, mapped

KING_SPELLS = ("lightning_hammer_activator_ability_id", "giant_slayer_ability_id", "judgment_ability_id",
               "chain_frost_ability_id", "immolation_ability_id")
"""The king spells a mode can give: Lightning Hammer and Giant Slayer (the game's kings' own),
Judgment, Chain Frost and Immolation."""

NO_DELIVERY = 0
"""The `delivery` policy's answer for a mercenary that goes to no lane: the hire pays its income,
and the mercenary leaves the holding area when it would be sent."""

_SYSTEMS = {
    "economy": ("income", "bounty", "mythium_rate", "workers"),
    "building": ("can_build", "cost", "sell_value"),
    "waves": ("units", "build_seconds", "next_wave"),
    "movement": ("route", "warps"),
    "combat": ("damage", "target"),
    "mercenaries": ("stock", "delivery"),
    "spells": ("offer",),
    "notices": ("leaks", "clears", "versus"),
    "bots": ("target_value", "king_upgrade", "sends", "plan"),
    "gates": ("holds", "opens", "damage_share"),
}


class Option:
    """A mode option declared with [option][proleak.modes.option]."""

    def __init__(self, spec):
        self._spec = spec

    def spec(self) -> dict:
        """The option as ProLeak stores it: key, type, default, label, subtitle, help, min, max,
        choices, choice_labels, unit, step, group, active_if and max_if."""
        return dict(self._spec)

    def __repr__(self):
        return f"Option({self._spec['key']!r}, {self._spec['default']!r})"


_OPTION_TYPES = ("bool", "int", "float", "choice")


def option(key: str, default: bool | int | float | str, *, type: str | None = None, label: str | None = None, # noqa: A002
           subtitle: str | None = None, help: str | None = None, min: float | None = None, max: float | None = None, # noqa: A002
           choices: list[str] | dict[str, str] | None = None, active_if: dict[str, object] | None = None, unit: str | None = None,
           step: float | None = None, group: str | None = None, max_if: dict[str, dict[object, float]] | None = None) -> Option:
    """Declares an option of a mode, for [mode][proleak.modes.mode]'s `options`.

    The player sets the mode's options in its settings window before the game. ProLeak saves the
    values for the next game and passes them to `seat` as `lobby.options` and to `setup` as
    `game.options`, by key. The type follows `default` (`bool`, `int` or `float`), and a text
    default with `choices` is a `"choice"`. The checks are those of
    [settings.add][proleak.settings.add].

    Args:
        key: The option's key: lowercase letters, digits and `_`, starting with a letter.
        default: The value until the player changes it.
        type: `"bool"`, `"int"`, `"float"` or `"choice"`. None: from `default` and `choices`.
        label: The name the window shows. None: the key, capitalized and with spaces.
        subtitle: A short line under the label.
        help: Longer text in the "?" box beside the label.
        min: The lowest number allowed. None: no bound.
        max: The highest number allowed. None: no bound.
        choices: The values a `"choice"` option offers, in the order the window shows them. A
            dictionary gives the text shown for each value. With a list, the window shows each
            value capitalized.
        active_if: Values of other options of the mode, by key, that must all hold for the row to
            be shown. A hidden row keeps its value.
        unit: What a number counts, shown after it, such as `"s"` or `"%"`.
        step: How much the row's minus and plus buttons change a number, 1 by default.
        group: A heading for this row and the rows after it, until another option names one.
        max_if: Highest numbers that depend on another option: its key, then the number for each of
            its values, such as `{"map": {"2v2": 2, "4v4": 4}}`. The value is lowered when the
            other option changes.

    Example:
        from proleak import modes

        @modes.mode(
            "swarm", title="Swarm", subtitle="Waves on a clock.",
            options=[
                modes.option(
                    "game", "versus", choices=["survival", "versus"]
                ),
                modes.option(
                    "wave_seconds", 30, min=5, max=300, step=5,
                    unit="s", label="Wave every",
                ),
            ],
        )
        def setup(game):
            seconds = game.options["wave_seconds"]
    """
    from .settings import _kind
    kind = _kind(default, type, choices)
    if kind not in _OPTION_TYPES:
        raise ValueError(f"{key}: an option is a bool, int, float or choice, got {kind}")
    if kind == "choice" and not choices:
        raise ValueError(f"{key}: a choice option needs choices")
    return Option({"key": str(key), "type": kind, "default": default, "choices": [str(c) for c in choices or ()],
                   "label": str(label or ""), "subtitle": str(subtitle or ""), "help": str(help or ""),
                   "choice_labels": {str(c): str(text) for c, text in choices.items()} if isinstance(choices, dict) else {},
                   "min": min, "max": max, "active_if": dict(active_if or {}), "unit": str(unit or ""),
                   "step": 1 if step is None else step, "group": str(group or ""),
                   "max_if": {str(k): {_text_of(v): most for v, most in by.items()} for k, by in (max_if or {}).items()}})


def _text_of(value):
    return str(value).lower() if isinstance(value, bool) else str(value)


def mode(name: str, *, title: str, subtitle: str, image: str | None = None, tooltip: str | None = None,
         hue: float | None = None, info: str | None = None, info_popup: str | None = None,
         map: str | Callable[[dict], str] | None = None, players: int | None = None, assets: list[str] | None = None,
         record: bool = False, seat: Callable[[Lobby], dict[int, LobbyPlayer | Bot] | Refusal] | None = None,
         options: list[Option] | None = None) -> Callable[[Setup], Setup]: # noqa: A002
    """Registers a game mode of this plugin, as the decorator of its `setup(game)`.

    `setup` runs on the server once, before the first client connects: it sets the lanes, switches
    systems off and replaces policies. The mode gets a card on the game's Solo & Co-op screen, after
    the game's own cards, made of `title`, `subtitle`, `image`, `tooltip`, `hue` and the info link.

    With `map` left out, the game plays `local_map` when it is set, and otherwise the map its lanes
    call for: the 2v2 map when `setup` seats two lanes a side or fewer, all of them lanes of that
    map, and the classic map otherwise. To find out, `setup` runs on the classic map first, then
    again on the 2v2 map when the lanes fit there, so it should do nothing but set the game up.

    With `seat`, the mode decides who plays which lane: ProLeak calls `seat(lobby)` with the
    [Lobby][proleak.modes.Lobby] (or the player alone), and sets the lanes it returns before
    `setup` runs. `setup` then reads the lanes but cannot change them. `seat` also runs each time
    the lobby changes, and the card shows the reason of a [refuse][proleak.modes.refuse].

    Without `seat`, `setup` sets the lanes itself. ProLeak runs it once on a game that never
    starts, to read how many players the mode seats (see [Lane.open][proleak.modes.Lane.open]). It
    keeps the result until the plugin reloads, so `setup` must set the same lanes on every run.
    Lobby players keep the team of their slot and take that team's free seats.

    The game loads the mode's `assets` as its server starts, its loading screen waits for them,
    and the plugin may use them while its mode plays. `play(name)` starts the mode from code.

    Args:
        name: The mode's name within the plugin: letters, digits, `_` and `-`.
        title: The card's title, the mode's name as players see it.
        subtitle: The line under the title.
        image: A PNG or JPG in the plugin's folder, at most 2 MB. None: the `card` its plugin.yml
            gives, else ProLeak's helmet.
        tooltip: Shown below the subtitle while the pointer is on the card.
        hue: The colour of the glow round the card under the pointer, in degrees on the colour wheel
            (0 red, 120 green, 240 blue). None: purple, 275.
        info: The text of a link under the card, as the game's Ranked FAQ. Give it with
            `info_popup`.
        info_popup: The text the link opens in a popup. A blank line starts a paragraph, and a
            paragraph whose lines all start with `- ` is a list.
        map: `"legiontd2"` (the classic map) or `"legiontd2_2v2"`, or a function that accepts the
            options' values (a dict) and returns one of them. None: `local_map` when set,
            otherwise the map the lanes call for.
        players: The players a side the mode is made for. None: it does not say.
        assets: The game's sounds, models and effects only the mode uses, as
            [assets.register][proleak.assets.register] takes them.
        record: True records the mode's games when the player has Record games on, as ProLeak's
            own copy of the game is recorded. False (the default) never records them.
        seat: Places the lobby's players and bots on lanes: it accepts a
            [Lobby][proleak.modes.Lobby] and returns a dict of lane (1 to 8) to
            [LobbyPlayer][proleak.modes.LobbyPlayer] or [Bot][proleak.modes.Bot], or a
            [refuse][proleak.modes.refuse]. Lanes left out are closed. Each player must have
            exactly one lane. [seat_default][proleak.modes.seat_default] is the usual start.
        options: The mode's [options][proleak.modes.option]. With options, the card opens a
            settings window before the game, and `seat` and `setup` read the values chosen as
            `lobby.options` and `game.options`.

    Example:
        from proleak import modes

        @modes.mode(
            "half", title="Half damage", subtitle="Every hit does half its damage."
        )
        def setup(game):
            game.lanes[1].human()
            game.lanes[2].bot(modes.bots.basic())
            game.lanes[5].idle()
            game.lanes[6].idle()
            game.mercenaries.enabled = False
    """
    if seat is not None and not callable(seat):
        raise TypeError("seat is a function that accepts the lobby")
    declared = [o.spec() for o in options or ()]
    keys = [o["key"] for o in declared]
    for o in declared:
        if keys.count(o["key"]) > 1:
            raise ValueError(f"option {o['key']} is declared twice")
        for other in o["active_if"]:
            if other == o["key"] or other not in keys:
                raise ValueError(f"option {o['key']}: active_if names {other}, which is no other option of the mode")
    pick_map = None
    if callable(map):
        chooser = map

        def pick_map(raw):
            return str(chooser(json.loads(str(raw))))
        map = None # noqa: A001

    def register(setup):
        def run(raw):
            setup(Game(raw))
        with mapped():
            _runtime.bridge().ModeRegister(str(name), str(title), str(subtitle), str(map or ""), int(players or 0), str(image or ""),
                                           str(tooltip or ""), float("nan") if hue is None else float(hue), str(info or ""),
                                           str(info_popup or ""), run, json.dumps([str(a) for a in assets or []]), bool(record),
                                           None if seat is None else _seat_runner(seat), json.dumps(declared), pick_map)
        return setup
    return register


def on(event: str, pre: bool = False, priority: int = 0, **fields: object) -> Callable[[ServerHandler], ServerHandler]:
    """Subscribes a server-scope handler, called while this plugin's mode runs, for each dispatch
    of `event` or only for those whose fields hold the values given.

    `ev` is a server event: its units are server units (`Unit`), its players `Player`, and
    `ev.game` is the game.

    Args:
        event: A server event's name, such as `"wave.started"`.
        pre: True runs the handler before the server acts, where it may change editable fields or
            cancel.
        priority: Higher runs first, and ties go by plugin load order.
        fields: Field values a dispatch must hold, such as `lane=1`. A field the event lacks, or a
            value it never holds, raises `ValueError` here.

    Example:
        from proleak import modes

        @modes.on("unit.damaged", pre=True)
        def halve(ev):
            ev.damage *= 0.5

        @modes.on("wave.ended")
        def bonus(ev):
            for player in ev.game.players:
                player.gold += 10

        @modes.on("lane.cleared", lane=1)
        def held(ev):
            ev.game.player(1).gold += 20
    """
    def register(fn):
        handler = _api._filtered(fn, str(event), fields, server=True)
        with mapped():
            _runtime.bridge().ModeOn(str(event), bool(pre), int(priority), handler)
        return fn
    return register


def play(name: str) -> None:
    """Starts a local game with this plugin's mode `name`, or raises `ModeError` with the reason.

    Args:
        name: The mode's name, as [mode][proleak.modes.mode] registered it.

    Example:
        from proleak import errors, modes, ui

        def start():
            try:
                modes.play("half")
            except errors.ModeError as e:
                ui.toast(str(e), header="Cannot start")

        ui.main_menu.add("Half damage", on_click=start)
    """
    with mapped():
        problem = _runtime.bridge().ModePlay(str(name))
    if problem:
        raise ModeError(str(problem))


def list_modes() -> list[dict]:
    """Every mode: the default game first, then each plugin's, as dicts (id, owner, name, title, map,
    players, and `playing`: True for the mode the local server plays now).

    Example:
        from proleak import chat, modes

        @chat.command("modes")
        def show(cmd):
            cmd.reply(", ".join(m["title"] for m in modes.list_modes()))
    """
    return json.loads(str(_runtime.bridge().ModesJson()))


def tell(name: str, data: object = None) -> None:
    """From the mode's client-scope code (the rest of its plugin), sends its server-scope code a
    message: the mode's handlers of `mode.message` (and [heard][proleak.modes.heard]) get
    `ev.message`, `ev.data` (the data, decoded) and `ev.sender` (the player who sent it), on the
    next server tick. Only the running mode's own plugin can tell. At a friend's computer the
    message goes to the host's server over Steam, as the friend's.

    Args:
        name: The message's name, 1 to 64 characters.
        data: Anything `json.dumps` writes, at most 16 KB of it.

    Example:
        from proleak import chat, modes

        @chat.command("boost")
        def boost(cmd):
            modes.tell("boost", {"gold": 50})

        @modes.heard("boost")
        def boosted(ev):
            ev.sender.gold += ev.data["gold"]
    """
    _runtime.require_main("modes.tell")
    with mapped():
        _runtime.bridge().ModeTell(_runtime.owner_of(), str(name), json.dumps(data))


def told(name: str) -> Callable[[Handler], Handler]:
    """Decorator (client scope): call the function with each `mode.told` event whose message is
    `name`, which the running mode's server-scope code sent this player with
    [Game.tell][proleak.modes.Game.tell]. `ev.data` is the data, decoded.

    Args:
        name: The message's name.

    Example:
        from proleak import modes, ui

        @modes.told("score")
        def score(ev):
            ui.toast(f"{ev.data['points']} points", header="Score")
    """
    return _api.on("mode.told", message=str(name))


def heard(name: str) -> Callable[[ServerHandler], ServerHandler]:
    """Decorator (server scope): call the function with each `mode.message` event whose message is
    `name`, which the mode's client-scope code sent with [tell][proleak.modes.tell]. `ev.data` is
    the data, decoded, and `ev.sender` the player who sent it.

    Args:
        name: The message's name.

    Example:
        from proleak import modes

        @modes.heard("gold")
        def gold(ev):
            ev.sender.gold += ev.data["amount"]
    """
    return on("mode.message", message=str(name))


def playing(name: str) -> bool:
    """True while the local server plays this plugin's mode `name`.

    Args:
        name: The mode's name, as [mode][proleak.modes.mode] registered it.

    Example:
        from proleak import modes, on, ui

        @on("game.started")
        def started(ev):
            ui.right_click_pings(not modes.playing("half"))
    """
    owner = _runtime.owner_of()
    return any(m["name"] == name and m["owner"] == owner and m["playing"] for m in list_modes())


def game() -> Game:
    """The running mode's game (server scope only).

    Example:
        from proleak import modes

        def pay():
            for player in modes.game().players:
                player.gold += 1

        @modes.on("game.started")
        def start(ev):
            ev.game.every(1000, pay)
    """
    with mapped():
        return Game(_runtime.bridge().ModeGame())


class Bot:
    """A bot to seat on a lane with [Lane.bot][proleak.modes.Lane.bot], made by [bots][proleak.modes.bots]."""

    def __init__(self, kind, king_heal):
        self.kind = kind
        self.king_heal = king_heal


class bots: # noqa: N801
    """The bots a mode seats on its lanes."""

    @staticmethod
    def basic(king_heal: float = 0.0) -> Bot:
        """ProLeak's basic bot: it picks a legion, builds for the next wave, buys workers, sends with
        Auto Income (Auto Power once a teammate sends) and heals its king with King Regen after a
        wave took more than `king_heal` of its life.

        Args:
            king_heal: The share of its king's life, 0 to 1, a wave may take before the bot buys
                King Regen. 0 heals after any loss.

        Example:
            from proleak import modes

            @modes.mode("versus", title="Versus", subtitle="Two bots that heal late.")
            def setup(game):
                game.lanes[1].human()
                for slot in (5, 6):
                    game.lanes[slot].bot(modes.bots.basic(king_heal=0.2))
        """
        if not 0.0 <= float(king_heal) <= 1.0:
            raise ValueError(f"king_heal is a share of the king's life, 0 to 1, got {king_heal!r}")
        return Bot("basic", float(king_heal))

    @staticmethod
    def flexible(king_heal: float = 0.0) -> Bot:
        """A bot that plays as [basic][proleak.modes.bots.basic] does until the mode instructs
        it. It places and upgrades through the checks a player's own commands pass (locks, line
        cooldowns, the `cost` and `can_build` policies, build areas), follows the `bots` policies
        and [BotControl][proleak.modes.BotControl] areas, and in continuous play plans every
        second with the gold it has.

        Args:
            king_heal: As for [basic][proleak.modes.bots.basic].

        Example:
            from proleak import modes

            @modes.mode("flex", title="Flex", subtitle="Bots that follow the mode.")
            def setup(game):
                game.lanes[1].human()
                game.lanes[5].bot(modes.bots.flexible())
        """
        bots.basic(king_heal)
        return Bot("flexible", float(king_heal))


class BotControl:
    """A flexible bot's instructions (`game.bot(slot)`), beside the `bots` policies.

    Example:
        from proleak import modes

        @modes.mode("split", title="Split", subtitle="Half lane, half corridor.")
        def setup(game):
            game.lanes[1].human()
            game.lanes[2].bot(modes.bots.flexible())

        @modes.on("game.started")
        def areas(ev):
            ev.game.bot(2).areas = [(0, 0.5), (1, 0.5)]
    """

    def __init__(self, game, slot):
        self._game = game
        self._slot = slot

    @property
    def areas(self) -> list[tuple[int, float]]:
        """The build areas it fills, as `(index, share)`: the index into its lane's
        [build_areas][proleak.modes.Lane.build_areas] and the share of its value placed there.
        Each placement goes to the area furthest below its share. An empty list restores its own
        squares."""
        with mapped():
            raw = self._game._raw.BotAreasOf(self._slot)
        return [(int(a), float(s)) for a, s in raw]

    @areas.setter
    def areas(self, value):
        pairs = [(int(a), float(s)) for a, s in value]
        with mapped():
            self._game._raw.BotAreas(self._slot, [a for a, _ in pairs], [s for _, s in pairs])


class LobbyPlayer:
    """A player of the lobby, as a seat function sees them.

    Attributes:
        name: Their Steam name.
        leader: True for the lobby's leader.
        me: True for the player at this computer, whose game hosts the server.
    """

    def __init__(self, key: str, name: str, leader: bool, me: bool):
        self._key = key
        self.name = name
        self.leader = leader
        self.me = me

    def __repr__(self):
        return f"LobbyPlayer({self.name!r})"


class LobbyTeam:
    """One team of the lobby: West (lanes 1 to 4) or East (lanes 5 to 8).

    Attributes:
        places: Its 4 slots in the lobby's order, each a [LobbyPlayer][proleak.modes.LobbyPlayer], a
            [Bot][proleak.modes.Bot] the leader put there, or None when empty or locked.
        players: The players in its slots, in order.
        bots: The bots in its slots, in order.
        count: Its players and bots.
    """

    def __init__(self, places):
        self.places = tuple(places)
        self.players = tuple(p for p in self.places if isinstance(p, LobbyPlayer))
        self.bots = tuple(p for p in self.places if isinstance(p, Bot))
        self.count = len(self.players) + len(self.bots)


class Lobby:
    """The lobby a [seat][proleak.modes.mode] function places on lanes.

    Attributes:
        west: The West team, a [LobbyTeam][proleak.modes.LobbyTeam].
        east: The East team, a [LobbyTeam][proleak.modes.LobbyTeam].
        others: The players with no team, in the order they joined.
        players: Every player: the West team's, the East team's, then the others.
        bots: Every bot: the West team's, then the East team's.
        total: The players and bots.
        solo: True when the player plays alone, without a lobby.
        options: The values of the mode's [options][proleak.modes.option] for this start, by key.
        random: A `random.Random` for choices such as who joins which team. Card checks use a
            fixed seed, so a refusal must not depend on it.

    Example:
        from proleak import modes

        def seat(lobby):
            if lobby.bots:
                return modes.refuse("Duel is for players only. Remove the bots.")
            return modes.seat_default(lobby)
    """

    def __init__(self, west, east, others, solo, rng, options=None):
        self.options = dict(options or {})
        self.west = west
        self.east = east
        self.others = tuple(others)
        self.players = west.players + east.players + self.others
        self.bots = west.bots + east.bots
        self.total = len(self.players) + len(self.bots)
        self.solo = solo
        self.random = rng

    @staticmethod
    def _read(raw):
        def one(p):
            if p is None:
                return None
            if p.get("bot"):
                return bots.basic()
            return LobbyPlayer(str(p["key"]), str(p["name"]), bool(p.get("leader")), bool(p.get("me")))
        return Lobby(LobbyTeam(one(p) for p in raw["west"]), LobbyTeam(one(p) for p in raw["east"]), [one(p) for p in raw["others"]],
                     bool(raw.get("solo")), _random.Random(int(raw.get("seed", 0))), raw.get("options"))


class Refusal:
    """A lobby the mode does not play, made by [refuse][proleak.modes.refuse].

    Attributes:
        reason: Why, as the mode's card shows it.
    """

    def __init__(self, reason: str):
        self.reason = reason


def refuse(reason: str) -> Refusal:
    """What a seat function returns for a lobby the mode does not play. The card is disabled and
    shows `reason` in its tooltip.

    Args:
        reason: One or two sentences that say what to change.

    Example:
        from proleak import modes

        def seat(lobby):
            if len(lobby.players) != 1:
                return modes.refuse("Weekly Revenge is for one player.")
            return {1: lobby.players[0]}
    """
    if not str(reason).strip():
        raise ValueError("a refusal says why")
    return Refusal(str(reason))


_LANES_A_SIDE = 4


def seat_default(lobby: Lobby) -> dict[int, LobbyPlayer | Bot] | Refusal:
    """What the lobby asks for: each team's players and bots on its lanes in slot order (West from
    lane 1, East from lane 5). Each player with no team joins the smaller team, in a random order,
    with a coin flip when the teams are even. A player alone takes lane 1. It refuses more players
    and bots than lanes, and teams of different sizes.

    Args:
        lobby: The lobby given to the seat function.

    Example:
        from proleak import modes

        def seat(lobby):
            seated = modes.seat_default(lobby)
            if isinstance(seated, modes.Refusal) or len(seated) <= 4:
                return seated
            return modes.refuse("Duo is for up to 2 players a team.")
    """
    if lobby.total > 2 * _LANES_A_SIDE:
        return refuse("There are more players and bots than lanes.")
    west = [p for p in lobby.west.places if p is not None]
    east = [p for p in lobby.east.places if p is not None]
    others = list(lobby.others)
    lobby.random.shuffle(others)
    for p in others:
        to_west = len(west) < len(east) or (len(west) == len(east) and lobby.random.random() < 0.5)
        if len(west if to_west else east) >= _LANES_A_SIDE:
            to_west = not to_west
        (west if to_west else east).append(p)
    if lobby.total == 1:
        return {1: (west + east)[0]}
    if len(west) != len(east):
        return refuse(f"West has {len(west)} and East {len(east)}. Teams need the same number of players and bots.")
    seated = {1 + i: p for i, p in enumerate(west)}
    seated.update({_LANES_A_SIDE + 1 + i: p for i, p in enumerate(east)})
    return seated


def _seat_runner(seat):
    """The seat function as the server calls it: the lobby as JSON in, the lanes or a refusal as JSON out."""
    def run(raw):
        result = seat(Lobby._read(json.loads(str(raw))))
        if isinstance(result, Refusal):
            return json.dumps({"refuse": result.reason})
        if not isinstance(result, dict):
            raise TypeError(f"a seat function returns a dict of lanes or modes.refuse(...), got {type(result).__name__}")
        lanes = {}
        for lane, who in result.items():
            if isinstance(lane, bool) or not isinstance(lane, int):
                raise TypeError(f"a lane is a number 1 to 8, got {lane!r}")
            if isinstance(who, LobbyPlayer):
                lanes[str(lane)] = {"key": who._key}
            elif isinstance(who, Bot):
                lanes[str(lane)] = {"bot": who.king_heal, "flexible": who.kind == "flexible"}
            else:
                raise TypeError(f"lane {lane} holds a player or a bot, got {who!r}")
        return json.dumps({"lanes": lanes})
    return run


class Lane:
    """One lane, set during setup: who holds it.

    Example:
        from proleak import modes

        @modes.mode("solo", title="Solo", subtitle="One lane against one bot.")
        def setup(game):
            game.lanes[1].human()
            game.lanes[5].bot(modes.bots.basic())
            game.lanes[6].idle()
    """

    def __init__(self, raw):
        self._raw = raw

    @property
    def kind(self) -> str:
        """Who holds it: `"human"`, `"bot"`, `"idle"`, `"closed"` or `"open"`."""
        with mapped():
            return str(self._raw.Kind).lower()

    def human(self) -> None:
        """The player takes it."""
        with mapped():
            self._raw.Human()

    def open(self, ai: Bot | None = None) -> None:
        """A seat a player of the lobby may take. When nobody takes it, the bot plays it.

        The lanes set with `human()` and `open()` decide how many players the mode takes: at least
        one per `human()` lane, at most one per `human()` or `open()` lane. Players keep the team
        they picked in the lobby, and the others take free seats at random. A player alone in a mode
        without `human()` lanes takes the first `open()` one.

        Args:
            ai: The bot for the lane when no player takes it. None: `bots.basic()`.

        Example:
            from proleak import modes

            @modes.mode("crew", title="Crew", subtitle="Four friends, four bots.")
            def setup(game):
                game.lanes[1].human()
                for slot in (2, 3, 4):
                    game.lanes[slot].open()
                for slot in (5, 6, 7, 8):
                    game.lanes[slot].bot(modes.bots.basic())
        """
        if ai is None:
            ai = bots.basic()
        if not isinstance(ai, Bot):
            raise TypeError("lane.open takes a bot such as modes.bots.basic()")
        with mapped():
            self._raw.Open(ai.king_heal, ai.kind == "flexible")

    def bot(self, ai: Bot) -> None:
        """A bot takes it, such as `bots.basic()`.

        Args:
            ai: The bot, such as `bots.basic()`.
        """
        if not isinstance(ai, Bot):
            raise TypeError("lane.bot takes a bot such as modes.bots.basic()")
        with mapped():
            self._raw.Bot(ai.king_heal, ai.kind == "flexible")

    def idle(self, held_by: int | None = None) -> None:
        """The lane plays: its waves come, nobody builds. Its player never readies, so wave 1 waits for
        its timer (continuous play does not wait for idle lanes). In a mode with a `seat` function,
        `setup` can make a lane the function left empty idle.

        Args:
            held_by: The slot of a player or bot on the same side who defends the lane beside their
                own. The game then shows no player on it, wave 1 does not wait for it, and its gold
                and leaks count for the holder. Open the lane to them with
                [build_areas][proleak.modes.Lane.build_areas] and `shared_with`.

        Example:
            from proleak import modes

            @modes.mode("both", title="Both lanes", subtitle="Hold two lanes alone.")
            def setup(game):
                game.lanes[1].human()
                game.lanes[2].idle(held_by=1)
                lane = modes.Area(game.region("Lane2"), shared_with=(1,))
                game.lanes[2].build_areas([lane])
        """
        if held_by is not None and (isinstance(held_by, bool) or not isinstance(held_by, int)):
            raise TypeError("held_by is a slot, 1 to 8")
        with mapped():
            self._raw.Idle(0 if held_by is None else held_by)

    def closed(self) -> None:
        """The lane is shut: its waves never come."""
        with mapped():
            self._raw.Closed()

    def build_area(self, area: Region | tuple[float, float, float, float] | None,
                   pull: tuple[float, float] | None = None, leash: float | None = None) -> None:
        """The lane's player builds in `area` instead of their lane, and so does its bot. Call it in
        `setup` or while the game runs. Pass None to give the player their lane back.

        The player's lane is closed to building and the area's squares become buildable on their
        screen, with the game's build grid drawn over them. Squares on a wall stay closed. When a
        fighter built in the area acquires a target, every fighter built in the same area (the
        partner's too, when both lanes share it) heads for `pull`, and so do their pets. Bots fill
        the area from its top or bottom edge, whichever lies nearer `pull`.

        While the game runs, the squares of the previous area close and the new ones open. Towers
        already built stay where they are and keep the pull point and leash of the area they were
        built in. Calling it again with the same squares changes only `pull` and `leash`.

        Args:
            area: A [Region][proleak.modes.Region] such as `game.region("LCatch")`, or its corners
                `(left, bottom, right, top)`, on the lane's squares: left and right a whole number
                of map units from the lane's left edge, bottom and top a whole number from its
                bottom edge (on both maps, whole x and z at .5). None: the lane.
            pull: The map point `(x, z)` the area's fighters head for when pulled. None: the middle
                of the area's top edge, where the waves come from.
            leash: How far outside the area, in map units, its fighters and their pets target units.
                None: they chase their lane's wave anywhere, as fighters in a lane do.

        Example:
            from proleak import modes

            @modes.mode("last-stand", title="Last stand", subtitle="Build at the king.",
                        map="legiontd2_2v2")
            def setup(game):
                game.gates.enabled = False
                for slot in (1, 2):
                    game.lanes[slot].build_area(game.region("LCatch"), leash=4)
                    game.lanes[slot].leaks_at("LKing")
        """
        self.build_areas(None if area is None else [Area(area, pull, leash)])

    def build_areas(self, areas: list[Area] | None) -> None:
        """The lane's player builds in each of `areas` instead of their lane, as
        [build_area][proleak.modes.Lane.build_area] does for one. Each [Area][proleak.modes.Area]
        keeps its own pull point and leash, and an area shared with other lanes is open to their
        players too, at all times. Bots fill the first area. Pass None to give the player their lane
        back. To keep the lane, list its own region as one of the areas.

        Args:
            areas: At least one [Area][proleak.modes.Area], or None.

        Example:
            from proleak import modes

            @modes.mode("hold", title="Hold", subtitle="Lane and corridor.",
                        map="legiontd2_2v2")
            def setup(game):
                lane = modes.Area(game.region("Lane1"))
                corridor = modes.Area((18, 51.5, 27, 62.5), shared_with=(2,))
                game.lanes[1].build_areas([lane, corridor])
        """
        if areas is None:
            with mapped():
                self._raw.BuildInLane()
            return
        areas = list(areas)
        if not areas:
            raise ValueError("build_areas needs at least one area, or None for the lane")
        if not all(isinstance(a, Area) for a in areas):
            raise TypeError("build_areas takes modes.Area values")
        with mapped():
            for i, a in enumerate(areas):
                place = self._raw.BuildIn if i == 0 else self._raw.AlsoBuildIn
                place(*a.raw())

    def leaks_at(self, region: str | None) -> None:
        """The lane's wave counts as leaked once a unit enters `region` instead of the end of the
        lane's walk the map sets (the corridor top on the 2v2 map). The region must lie on the
        wave's walk, such as `"LKing"`. Call it in `setup` or while the game runs. Pass None to
        restore the map's region.

        A leaked unit pays the usual leak shares when it dies, and `wave.leaked` comes with the
        first unit to enter the region.

        Args:
            region: The name of a region the lane's waves walk through, or None.
        """
        with mapped():
            self._raw.LeaksAt(None if region is None else str(region))


class Lanes:
    """The lanes of a game, by slot: `game.lanes[1]` is the [Lane][proleak.modes.Lane] of slot 1."""

    def __init__(self, raw):
        self._raw = raw

    def __getitem__(self, slot: int) -> Lane:
        with mapped():
            return Lane(self._raw.Lane(int(slot)))


class Player:
    """A player by slot. Setting a resource shows it at once.

    Example:
        from proleak import modes

        @modes.on("wave.ended")
        def bonus(ev):
            for player in ev.game.players:
                player.gold += 10
                player.mythium += 5
    """

    def __init__(self, raw):
        self._raw = raw

    def _get(self, name):
        with mapped():
            return int(getattr(self._raw, name))

    def _set(self, name, value):
        with mapped():
            setattr(self._raw, name, int(value))

    slot: int = property(lambda self: self._get("Slot"))
    """Its slot, 1 to 8."""
    gold: int = property(lambda self: self._get("Gold"), lambda self, v: self._set("Gold", v))
    """Gold in hand."""
    mythium: int = property(lambda self: self._get("Mythium"), lambda self, v: self._set("Mythium", v))
    """Mythium in hand."""
    income: int = property(lambda self: self._get("Income"), lambda self, v: self._set("Income", v))
    """Gold it earns each wave."""
    workers: int = property(lambda self: self._get("Workers"), lambda self, v: self._set("Workers", v))
    """Workers it has."""
    supply_cap: int = property(lambda self: self._get("SupplyCap"), lambda self, v: self._set("SupplyCap", v))
    """The supply its fighters may use."""
    value: int = property(lambda self: self._get("Value"))
    """The value of its fighters."""

    @property
    def locks(self) -> dict[str, str]:
        """Every control closed to the player and the reason their HUD shows, whatever closed it:
        the mode, a switched-off system, a spell such as Embargo, the weekly challenge."""
        with mapped():
            return {str(kv.Key): str(kv.Value) for kv in self._raw.Locks}

    def pick_legion(self, builder: str) -> None:
        """Pick the player's legion as if they had typed `-builder`: the line shows in their team's
        chat and the game's legion window closes. A legion already picked stays.

        Args:
            builder: The legion's builder unit type, such as `"element_builder_unit_id"`. One the
                game does not offer raises `ValueError`.

        Example:
            from proleak import modes

            @modes.on("game.started")
            def no_choice(ev):
                for player in ev.game.players:
                    player.pick_legion("element_builder_unit_id")
        """
        with mapped():
            self._raw.PickLegion(str(builder))

    def hire(self, unit_type: str) -> None:
        """Hire a mercenary for the player at their barracks, free and without income, as the
        weekly challenge hires the mercenaries its build received. It goes with the next wave as
        their own send: down their own lane when they play alone.

        Args:
            unit_type: The mercenary's unit type, such as `"brute_unit_id"`. One the map does not
                have raises `ValueError`.

        Example:
            from proleak import modes

            @modes.on("wave.ended")
            def gift(ev):
                ev.game.player(1).hire("brute_unit_id")
        """
        with mapped():
            self._raw.Hire(str(unit_type))

    def lock(self, control: str, reason: str = "") -> None:
        """Closes a control to the player: the server refuses it and their HUD greys it out.

        Args:
            control: `"mercenaries"`, `"king_upgrades"`, `"town"` (workers and every research),
                `"rerolls"`, `"selling"` (selling and undoing an upgrade) or `"building"` (placing
                and upgrading fighters). Another name raises `ValueError`.
            reason: The text the HUD shows on the greyed-out control, empty for the mode's default.
                The build bar shows the game's own text.

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def no_refunds(ev):
                for player in ev.game.players:
                    player.lock("selling", "No refunds during a wave")

            @modes.on("wave.ended")
            def refunds(ev):
                for player in ev.game.players:
                    player.unlock("selling")
        """
        with mapped():
            self._raw.Lock(str(control), str(reason))

    def cooldown(self, unit_type: str, ms: int, upgrade: bool = True, line: bool = True) -> None:
        """Starts a cooldown on the line of `unit_type`: its base type and every type it upgrades
        into. While the cooldown runs, the server refuses placing any type of the line, and
        upgrading into one unless `upgrade` is False. With `line=False` it covers `unit_type` alone,
        so a fighter and its upgrade cool down separately. The player's bottom bar shows the seconds
        left on the buttons it covers. A new cooldown replaces the old one of the same line or type.

        Args:
            unit_type: Any fighter type of the line, such as `"bone_crusher_unit_id"`. Another
                type raises `ValueError`.
            ms: How long it lasts, in milliseconds of game time, at least 1.
            upgrade: False lets upgrades through while it runs.
            line: False covers only `unit_type`: placing it, and upgrading into it.

        Example:
            from proleak import modes

            @modes.on("fighter.placed")
            def cool_down(ev):
                tier = ev.unit.tier
                ev.game.player(ev.player).cooldown(ev.type, 10000 * tier,
                                                   upgrade=False)
        """
        if isinstance(ms, bool) or not isinstance(ms, int):
            raise TypeError("a cooldown lasts a whole number of milliseconds")
        with mapped():
            self._raw.Cooldown(str(unit_type), ms, bool(upgrade), bool(line))

    def clear_cooldown(self, unit_type: str, line: bool = True) -> None:
        """Ends every cooldown on the line of `unit_type` and on its types, if any runs.

        Args:
            unit_type: Any fighter type of the line.
            line: False ends only the cooldown started on `unit_type` with `line=False`.
        """
        with mapped():
            self._raw.ClearCooldown(str(unit_type), bool(line))

    @property
    def cooldowns(self) -> dict[str, int]:
        """Each cooling line, by its base type, and each type cooling on its own, with the
        milliseconds left."""
        with mapped():
            return {str(kv.Key): int(kv.Value) for kv in self._raw.Cooldowns}

    def unlock(self, control: str) -> None:
        """Lifts the mode's lock on a control. A control something else closed (a system switched
        off, a spell, the weekly challenge) stays closed.

        Args:
            control: One of the names [lock][proleak.modes.Player.lock] takes.
        """
        with mapped():
            self._raw.Unlock(str(control))

    def __eq__(self, other):
        if isinstance(other, int) and not isinstance(other, bool):
            return self.slot == other               # ev.player == 1 compares the slot
        return isinstance(other, Player) and other.slot == self.slot

    def __hash__(self):
        return hash(self.slot)

    def __index__(self):
        return self.slot

    def __repr__(self):
        return f"<Player {self.slot}>"


class Unit:
    """A server unit by id.

    Example:
        from proleak import modes

        @modes.on("unit.spawned")
        def weaker(ev):
            if ev.type == "crab_unit_id":
                ev.unit.life = ev.unit.life / 2
    """

    def __init__(self, raw):
        self._raw = raw

    def _get(self, name):
        with mapped():
            return getattr(self._raw, name)

    id: int = property(lambda self: int(self._get("Id")))  # noqa: A003
    """Its id."""
    type: str = property(lambda self: str(self._get("Type")))  # noqa: A003
    """Its unit type id, such as `crab_unit_id`."""
    owner: int = property(lambda self: int(self._get("Owner")))
    """Its owner's slot."""
    lane: int = property(lambda self: int(self._get("Lane")))
    """The slot of the lane it is in; 0 for none."""
    x: float = property(lambda self: float(self._get("X")))
    """Map x position."""
    z: float = property(lambda self: float(self._get("Z")))
    """Map z position."""
    alive: bool = property(lambda self: bool(self._get("Alive")))
    """True while it is alive; False once it died or the game removed it (a fighter after its wave,
    a summon gone). Its other fields need it alive."""

    @property
    def life(self) -> float:
        """Its life now. Setting it shows the change at once."""
        return float(self._get("Life"))

    @life.setter
    def life(self, value):
        with mapped():
            self._raw.Life = float(value)

    max_life: float = property(lambda self: float(self._get("MaxLife")))
    """Its most life now."""
    @property
    def max_mana(self) -> float:
        """Its most mana now, 0 for a unit without mana. Setting it (0 or more) shows at once, and its
        mana stays within it. A king's attacks then fill its mana up to it.
        """
        return float(self._get("MaxMana"))

    @max_mana.setter
    def max_mana(self, value):
        with mapped():
            self._raw.MaxMana = float(value)

    def animate(self, animation: str) -> None:
        """Plays one of the game's unit animations on it, as a cast or a swing plays it:
        `"Spell"`, `"Attack"`, `"Idle"`, `"Forward"`, `"Breathe"`, `"Burrow"` or `"Unburrow"`.
        Another name raises `ValueError`.

        Args:
            animation: The animation's name.
        """
        with mapped():
            self._raw.Animate(str(animation))

    def enemies_in_range(self) -> list[Unit]:
        """The enemies it can hit from where it stands (its attack range), nearest first.

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def nearest(ev):
                king = ev.game.king("west")
                near = king.enemies_in_range()
                if near:
                    king.order_attack(near[0])
        """
        with mapped():
            return [Unit(u) for u in self._raw.EnemiesInRange()]

    def is_enemy_of(self, other: Unit) -> bool:
        """Whether `other` fights on the other side.

        Args:
            other: Another unit.
        """
        with mapped():
            return bool(self._raw.IsEnemyOf(other._raw))

    def teleport(self, x: float, z: float) -> None:
        """Puts it at map point `(x, z)` at once, and it goes on from there (a unit that cannot walk,
        such as a king, stands there). A point off the map (not a number, infinite) raises
        `ValueError`.

        Args:
            x: The point's map x.
            z: The point's map z.
        """
        with mapped():
            self._raw.Teleport(float(x), float(z))

    def add_buff(self, buff: str, seconds: float) -> None:
        """Gives it one stack of a buff of the map for `seconds`, as an ability does: its stats and
        statuses follow (`"stunned_buff_id"` stuns it). A buff the map does not have, or seconds
        not above 0, raise `ValueError`.

        Args:
            buff: The buff's id.
            seconds: How long it lasts.

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def dazed(ev):
                ev.unit.add_buff("stunned_buff_id", 1)
        """
        with mapped():
            self._raw.AddBuff(str(buff), float(seconds))

    @property
    def ai_choice(self) -> dict | None:
        """What its own AI would do now, even while [controlled][proleak.modes.Unit.controlled]:
        `{"target": unit, "x": ..., "z": ...}` with the enemy it would attack and where it stands,
        or `{"target": None, "x": ..., "z": ...}` with the point its route leads to. None for a dead
        unit, or one with neither."""
        with mapped():
            choice = self._raw.AiChoice
            if choice is None:
                return None
            target = choice.Item1
            return {"target": None if target is None else Unit(target), "x": float(choice.Item2), "z": float(choice.Item3)}

    @property
    def controlled(self) -> bool:
        """True: the mode drives it, it follows only the mode's orders. False again: it takes its
        own targets, and a wave unit walks its route again from where it stands."""
        return bool(self._get("Controlled"))

    @controlled.setter
    def controlled(self, value):
        with mapped():
            self._raw.Controlled = bool(value)

    @property
    def mana(self) -> float:
        """Its mana. Setting it shows at once."""
        with mapped():
            return float(self._raw.Mana)

    @mana.setter
    def mana(self, value):
        with mapped():
            self._raw.Mana = float(value)

    def learn(self, spell: str) -> None:
        """A king learns a king spell: one of [KING_SPELLS][proleak.modes.KING_SPELLS].

        Args:
            spell: The spell's ability id, such as `"judgment_ability_id"`.
        """
        with mapped():
            self._raw.Learn(str(spell))

    def cast(self, spell: str, target: Unit | None = None, x: float | None = None, z: float | None = None,
             area: float | None = None) -> str | None:
        """A king casts a spell it has, when its mana and the spell's cooldown allow, as the auto
        king would: Lightning Hammer and Chain Frost on an enemy `target`, Judgment at the point
        `(x, z)`, Immolation (on, or off again) on itself. Giant Slayer strikes an enemy `target`
        in attack range, only while the king is [controlled][proleak.modes.Unit.controlled]: its
        hits then carry none, and the cast is ready again after one of the king's attack
        intervals (the time between two of an auto king's strikes). A spell cast on an enemy and
        given a point `(x, z)` with no `target` misses: its mana and cooldown are spent, the king
        turns and casts, and nothing is hit. Returns None when it casts, or why not.

        Args:
            spell: One of [KING_SPELLS][proleak.modes.KING_SPELLS].
            target: The enemy unit, for a spell cast on a unit.
            x: The point's x, for a spell cast at a point (or one that misses there).
            z: The point's z.
            area: The spell's reach in map units, in place of the map's: Judgment's and
                Immolation's radius, the bounces of Chain Frost and of the hammer's bolts. Above
                0, and a bad one raises `ValueError`. None: the map's.

        Example:
            from proleak import modes

            @modes.on("unit.damaged", pre=True)
            def strike_back(ev):
                king = ev.game.king("west")
                if ev.unit == king:
                    king.cast("chain_frost_ability_id", target=ev.source, area=4)
        """
        with mapped():
            reason = self._raw.Cast(str(spell), None if target is None else target._raw,
                                    None if x is None else float(x), None if z is None else float(z),
                                    None if area is None else float(area))
        return None if reason is None else str(reason)

    @property
    def spawn_index(self) -> int | None:
        """A wave unit's place in its wave on its lane, from 0: the order of the `units` field of
        `wave.spawned`. None for any other unit."""
        with mapped():
            value = self._raw.SpawnIndex
        return None if value is None else int(value)

    @property
    def regen(self) -> tuple[float, float] | None:
        """A king's healing a second from its King Regen upgrades: the share of its whole life,
        then the share of its missing life. None for other units. Use it to heal other units at
        the king's rate."""
        with mapped():
            value = self._raw.Regen
        return None if value is None else (float(value[0]), float(value[1]))

    @property
    def home(self) -> tuple[float, float] | None:
        """A placed fighter's spot: its tower's (x, z). None for other units."""
        with mapped():
            spot = self._raw.Home
        return None if spot is None else (float(spot[0]), float(spot[1]))

    @property
    def value(self) -> int | None:
        """The gold spent on a placed fighter, its upgrades included. None for other units."""
        with mapped():
            value = self._raw.Value
        return None if value is None else int(value)

    @property
    def lowest_life_share(self) -> float:
        """The lowest share of its `max_life` the unit has ever had, from 0 to 1. Healing does not
        raise it, and an upgraded fighter keeps the one it had."""
        with mapped():
            return float(self._raw.LowestLifeShare)

    @property
    def tower(self) -> int | None:
        """A placed fighter's tower id, the same for every fighter that tower makes. None for
        other units."""
        with mapped():
            value = self._raw.Tower
        return None if value is None else int(value)

    @property
    def zoned(self) -> bool:
        """Whether [zones][proleak.modes.Combat.zones] bind it (True by default). Assign False to
        let it fight wherever it stands, as an allied mercenary does."""
        with mapped():
            return bool(self._raw.Zoned)

    @zoned.setter
    def zoned(self, value: bool):
        if not isinstance(value, bool):
            raise TypeError(f"zoned is True or False, not {value!r}")
        with mapped():
            self._raw.Zoned = value

    @property
    def line(self) -> str:
        """The base type of its line: the type it upgraded from, followed back to the first."""
        with mapped():
            return str(self._raw.Line)

    @property
    def tier(self) -> int:
        """Its line's tier on the build bar, 1 to 6, or 0 for a unit outside the legions'
        fighters. An upgrade keeps its base type's tier."""
        with mapped():
            return int(self._raw.Tier)

    @property
    def is_fighter(self) -> bool:
        """True for a fighter of a player's lane: one a builder placed (in a fight, the unit
        fighting for it)."""
        with mapped():
            return bool(self._raw.IsFighter)

    @property
    def search_range(self) -> float:
        """How far the unit searches for targets, in map units. Setting it overrides the unit's own
        range until it is set again. Set it to None to restore the unit's own range.

        The game also changes it: a leak shortens the search range of the leaking wave's units so
        they head for the king, and an opening gate (or the corridor, when the gates are disabled)
        restores it.
        """
        with mapped():
            return float(self._raw.SearchRange)

    @search_range.setter
    def search_range(self, value):
        with mapped():
            self._raw.SearchRange = None if value is None else float(value)

    @property
    def fights(self) -> bool:
        """Whether it takes targets of its own. A unit that does not still walks its route and
        follows `order_move` and `order_attack`."""
        with mapped():
            return bool(self._raw.Fights)

    @fights.setter
    def fights(self, value):
        with mapped():
            self._raw.Fights = bool(value)

    def order_move(self, x: float, z: float, release: bool = False, avoid_walls: bool = False) -> None:
        """Walk to map point `(x, z)`.

        Args:
            x: The map point's x.
            z: The map point's z.
            release: True takes the unit for this order only: its AI takes it back once the order
                is done, after `unit.order_done`.
            avoid_walls: False walks in a straight line, through any wall in the way. True takes the
                shortest way around the map's walls. For a point inside a wall or closed off by
                walls, the unit stops at the nearest spot it can reach.

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def march(ev):
                if ev.type == "crab_unit_id":
                    # Follows the mode's orders only.
                    ev.unit.controlled = True
                    ev.unit.order_move(40, 20)
        """
        with mapped():
            self._raw.OrderMove(float(x), float(z), bool(release), bool(avoid_walls))

    def order_route(self, x: float, z: float, release: bool = False) -> None:
        """Walk to map point `(x, z)` the way the waves of its lane go: along the lane, out at its
        end and through the walk's openings, never through a wall as [order_move][proleak.modes.Unit.order_move]
        can. A fighter takes its own lane's walk. For a point above the unit, it walks the same
        way back up toward the lane's spawn.

        Args:
            x: The map point's x.
            z: The map point's z.
            release: As for [order_move][proleak.modes.Unit.order_move].

        Example:
            from proleak import modes

            @modes.on("lane.cleared")
            def to_the_gate(ev):
                gate = ev.game.gate("west")
                for unit in ev.game.units(owner=ev.lane):
                    if unit.is_fighter:
                        unit.order_route(gate.x, gate.z)
        """
        with mapped():
            self._raw.OrderRoute(float(x), float(z), bool(release))

    def sprint(self, on: bool = True) -> None:
        """Give the unit the game's sprint (its buff and its speed, as the waves get it once both
        sides are done), or take it away.

        Args:
            on: True sprints, False walks again.

        Example:
            from proleak import modes

            @modes.on("lane.cleared")
            def hurry(ev):
                for unit in ev.game.units(owner=ev.lane):
                    if unit.is_fighter:
                        unit.sprint()
        """
        with mapped():
            self._raw.Sprint(bool(on))

    def spell_ready_in(self, spell: str) -> int:
        """How long a king's spell waits before it can be cast again, in game milliseconds, or 0 when
        it is ready.

        Args:
            spell: One of [KING_SPELLS][proleak.modes.KING_SPELLS].

        Example:
            from proleak import modes

            @modes.on("mode.message")
            def cast(ev):
                king = ev.game.king("west")
                if king.cast("judgment_ability_id", x=40, z=60) is None:
                    wait = king.spell_ready_in("judgment_ability_id")
                    ev.game.tell(ev.sender.slot, "cooldown", {"ms": wait})
        """
        with mapped():
            return int(self._raw.SpellReadyIn(str(spell)))

    def steer(self, x: float, z: float, velocity_x: float = 0.0, velocity_z: float = 0.0) -> str | None:
        """For a [controlled][proleak.modes.Unit.controlled] unit its player walks on their own
        computer: it stands at once at map point `(x, z)` and goes on at the velocity given (map
        units a second, capped at its [speed][proleak.modes.Unit.speed]) until the next step. The
        server refuses a step the unit could not have walked at its speed since the last one
        (with some slack for frames and ticks), one into a wall, and any step of a unit the mode
        does not control, and shows the unit back where the server has it. Returns None, or why
        it refused.

        Args:
            x: Where the player's computer has it, map x.
            z: Map z.
            velocity_x: How fast it goes on along x.
            velocity_z: How fast it goes on along z.

        Example:
            from proleak import modes

            @modes.heard("at")
            def walked(ev):
                at = ev.data
                unit = ev.game.unit(at["unit"])
                if unit is not None:
                    unit.steer(at["x"], at["z"], at["vx"], at["vz"])
        """
        with mapped():
            reason = self._raw.Steer(float(x), float(z), float(velocity_x), float(velocity_z))
        return None if reason is None else str(reason)

    def face(self, x: float, z: float) -> None:
        """Turns it to face map point `(x, z)`, as it turns to a target. The turn shows at once.
        A point off the map (not a number, infinite) raises `ValueError`.

        Args:
            x: The point's map x.
            z: The point's map z.

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def look_up_the_lane(ev):
                king = ev.game.king("west")
                gate = ev.game.gate("west")
                king.face(gate.x, gate.z)
        """
        with mapped():
            self._raw.Face(float(x), float(z))

    speed: float = property(lambda self: float(self._get("Speed")))
    """Its move speed now, in map units a second."""

    def order_attack(self, target: Unit, release: bool = False, avoid_walls: bool = False) -> None:
        """Attack `target`, even one this unit ignores (the order lifts the ignore).

        Args:
            target: A server [Unit][proleak.modes.Unit] of the game.
            release: As for [order_move][proleak.modes.Unit.order_move].
            avoid_walls: True walks around the map's walls to reach the target, as for
                [order_move][proleak.modes.Unit.order_move].

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def focus(ev):
                targets = ev.game.units(type="peewee_unit_id")
                if targets:
                    ev.unit.order_attack(targets[0])
        """
        with mapped():
            self._raw.OrderAttack(target._raw, bool(release), bool(avoid_walls))

    def ignore(self, target: Unit) -> None:
        """Never take `target` as a target, and drop it at once if attacking it.

        The unit picks another target or walks on. A later unit given `target`'s id is not
        ignored.

        Args:
            target: A server [Unit][proleak.modes.Unit] of the game.

        Example:
            from proleak import modes

            @modes.on("unit.attacking", pre=True)
            def spare_workers(ev):
                if ev.target.type == "worker_unit_id":
                    ev.unit.ignore(ev.target)
        """
        with mapped():
            self._raw.Ignore(target._raw)

    def unignore(self, target: Unit) -> None:
        """Let the unit take `target` as a target again.

        Args:
            target: A server [Unit][proleak.modes.Unit] of the game.
        """
        with mapped():
            self._raw.Unignore(target._raw)

    def kill(self) -> None:
        """It dies at once, and nobody earns its bounty.

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def no_snails(ev):
                if ev.type == "snail_unit_id":
                    ev.unit.kill()
        """
        with mapped():
            self._raw.Kill()

    def __eq__(self, other):
        return isinstance(other, Unit) and other.id == self.id

    def __hash__(self):
        return hash(self.id)

    def __repr__(self):
        return f"<Unit {self.id} {self.type}>"


# How each policy's arguments and answer cross between the server's ids and the mode's objects.
def _adapt(game, name, fn):
    unit = game._handle
    player = game.player
    if name in ("income", "mythium_rate", "workers", "delivery"):
        return lambda slot, default: fn(player(slot), default)
    if name == "bounty":
        return lambda dead, killer, default: fn(unit(dead), unit(killer), default)
    if name == "can_build":
        return lambda slot, type_, x, z: fn(player(slot), type_, x, z)
    if name in ("cost", "stock"):
        return lambda slot, type_, default: fn(player(slot), type_, default)
    if name == "sell_value":
        return lambda slot, u, default: fn(player(slot), unit(u), default)
    if name in ("units", "build_seconds", "next_wave", "damage_share", "versus"):
        return fn
    if name == "route":
        return lambda u: fn(unit(u))
    if name in ("warps", "leaks", "clears"):
        return lambda lane: fn(lane)
    if name == "damage":
        return lambda attacker, target, base: fn(unit(attacker), unit(target), base)
    if name == "target":
        def target(u, candidates):
            chosen = fn(unit(u), [unit(c) for c in candidates])
            return None if chosen is None else chosen.id
        return target
    if name == "offer":
        return lambda slot, spells: fn(player(slot), list(spells))
    if name == "holds":
        return lambda u: fn(unit(u))
    if name == "opens":
        return lambda west, units: fn("west" if west else "east", [unit(u) for u in units])
    if name == "cheats_allowed":
        return lambda slot: fn(player(slot))
    if name == "target_value":
        return lambda slot, wave, default: fn(player(slot), wave, default)
    if name in ("king_upgrade", "sends"):
        return lambda slot, offers: fn(player(slot), list(offers))
    if name == "plan":
        def plan(slot, text):
            edited = fn(player(slot), json.loads(text))
            return None if edited is None else json.dumps(edited)
        return plan
    raise AttributeError(name)


class System:
    """One system of the server, such as `game.economy`.

    `enabled` switches the whole system on or off. Each policy the system has is an attribute:
    assign a function to replace the game's rule, or None to bring it back. The [Game][proleak.modes.Game]
    properties list each system's policies, and the [Policies](../modes.md#policies) section of the
    Game modes guide gives each policy's arguments and answer.

    Example:
        from proleak import modes

        @modes.mode("rich", title="Rich", subtitle="Double income, no banners.")
        def setup(game):
            game.lanes[1].human()
            game.economy.income = lambda player, income: income * 2
            game.notices.enabled = False
    """

    __slots__ = ("_game", "_name")

    def __init__(self, game, name):
        object.__setattr__(self, "_game", game)
        object.__setattr__(self, "_name", name)

    @property
    def enabled(self) -> bool:
        """Whether the system runs. Assign False to switch it off."""
        with mapped():
            return bool(_runtime.bridge().ModeSystem(self._name))

    def __setattr__(self, attr, value):
        if attr == "enabled":
            with mapped():
                _runtime.bridge().ModeSetSystem(self._name, bool(value))
            return
        if attr not in _SYSTEMS[self._name]:
            raise AttributeError(f"the {self._name} system has no policy {attr!r}; its policies are {', '.join(_SYSTEMS[self._name]) or 'none'}")
        with mapped():
            _runtime.bridge().ModeSetPolicy(attr, None if value is None else _adapt(self._game, attr, value))


class Waves(System):
    """The waves (`game.waves`): what comes, and when. Its policies are those of a
    [System][proleak.modes.System]: `units`, `build_seconds`, `next_wave`.

    Example:
        from proleak import modes

        @modes.mode("onrush", title="Onrush", subtitle="A wave every 30 seconds.")
        def setup(game):
            game.lanes[1].human()
            game.waves.interval = 30000
    """

    __slots__ = ()

    @property
    def interval(self) -> int | None:
        """Continuous play: a wave spawns every this many milliseconds, whatever is still alive, with
        no build phase between. None (the default) keeps the official cycle. Set it in `setup` to
        choose continuous play. While the game runs, only the interval can change: the next wave
        spawns that long after the last one. Wave 1 spawns when every human is ready, or when the
        first interval ends. Income is paid at each spawn, and `wave.ended` fires once the last unit
        of that wave is gone. A lane leaks once a wave's last unit has left it (see
        [Continuous play](../modes.md#continuous-play))."""
        with mapped():
            value = self._game._raw.WaveInterval
        return None if value is None else int(value)

    @property
    def manual(self) -> bool:
        """Manual waves: each build phase waits until [Game.start_wave][proleak.modes.Game.start_wave],
        the players' Ready and `-start` start nothing, and the top bar's timer stands still. A
        cleared wave comes again unless the `next_wave` policy names another. Applies from the next
        build phase."""
        with mapped():
            return bool(self._game._raw.ManualWaves)

    def dps(self, wave: int) -> float:
        """The damage one lane's units of a wave deal per second: the amount of each unit type times
        its damage per second as the game shows it. During sudden death, the result for the last wave
        includes the attack speed its units have gained. The `units` policy does not change it.

        Args:
            wave: The wave number.

        Raises:
            ValueError: The map has no such wave.

        Example:
            from proleak import modes

            @modes.on("game.started")
            def ten_seconds(ev):
                ev.game.gate("west").life = ev.game.waves.dps(1) * 10
        """
        with mapped():
            return float(self._game._raw.WaveDps(wave))

    def __setattr__(self, attr, value):
        if attr == "manual":
            with mapped():
                self._game._raw.ManualWaves = bool(value)
            return
        if attr != "interval":
            super().__setattr__(attr, value)
            return
        if value is not None and (isinstance(value, bool) or not isinstance(value, int)):
            raise TypeError(f"the wave interval is a whole number of milliseconds, not {value!r}")
        with mapped():
            self._game._raw.WaveInterval = value


class Combat(System):
    """Damage and target choice (`game.combat`). Its policies are those of a
    [System][proleak.modes.System]: `damage`, `target`.

    Example:
        from proleak import modes

        @modes.mode("held", title="Held", subtitle="Fighters hold their ground.")
        def setup(game):
            game.lanes[1].human()
            game.combat.zones = True
    """

    __slots__ = ()

    @property
    def zones(self) -> bool:
        """Area-bound fights. The map splits into zones: each lane, each 2v2 corridor from its king up to
        the corridor top, each classic middle, each build area outside those, and the open rest of
        the map. A fighter belongs to the zone of the spot it was placed on, and the waves' units
        to the zone they stand in. Units fight only units of their own zone, so a wave that has
        left a lane and a fighter placed there later ignore each other. A unit gives up a target
        that leaves its zone, unless the target is still in attack range or attacks it. Across a
        gate with a life, only ranged units fight, and only targets in their attack range. When no
        enemy is left in its zone, a fighter walks back to its spot. The map's own moves (antistuck
        and the catch area by the king) leave these fighters where they stand. Kings, gates, units
        the mode controls and units with [zoned][proleak.modes.Unit.zoned] False fight anywhere.
        Applies at once."""
        with mapped():
            return bool(self._game._raw.Zones)

    def __setattr__(self, attr, value):
        if attr != "zones":
            super().__setattr__(attr, value)
            return
        if not isinstance(value, bool):
            raise TypeError(f"zones is True or False, not {value!r}")
        with mapped():
            self._game._raw.Zones = value


class Building(System):
    """Building fighters (`game.building`). Its policies are those of a
    [System][proleak.modes.System]: `can_build`, `cost`, `sell_value`.

    Example:
        from proleak import modes

        @modes.mode("refund", title="Refund", subtitle="Fighters sell for half.")
        def setup(game):
            game.lanes[1].human()
            game.building.sell_value = lambda player, unit, default: default // 2
            game.building.sell_text = "Sells the fighter for half its value."
    """

    __slots__ = ()

    @property
    def sell_text(self) -> str | None:
        """The text of the Sell button's tooltip, above the gold the sale pays. It applies only with
        a `sell_value` policy. None (the default) keeps the game's text. Set it in `setup`."""
        with mapped():
            value = self._game._raw.SellText
        return None if value is None else str(value)

    def __setattr__(self, attr, value):
        if attr != "sell_text":
            super().__setattr__(attr, value)
            return
        if value is not None and not isinstance(value, str):
            raise TypeError(f"sell_text is a text or None, not {value!r}")
        with mapped():
            self._game._raw.SellText = value


class Commands:
    """The chat commands of the mode's server (`game.commands`): the game's `-` commands.

    The cheats (`-gold`, `-wave`, `-maphack`, ...) work only while the game's debug mode is on, and
    [cheats][proleak.modes.Commands.cheats] decides when that is. The [Chat commands](../modes.md#chat-commands)
    section of the Game modes guide lists every command.

    Example:
        from proleak import modes

        @modes.mode("practice", title="Practice", subtitle="Cheats on, -wave off.")
        def setup(game):
            game.lanes[1].human()
            game.commands.cheats = "on"
            game.commands.disable("wave")
    """

    def __init__(self, game):
        self._game = game

    @property
    def cheats(self) -> str:
        """`"off"`: never. `"debug"` (the default): once a player types `-debug`, as in an official
        custom game. `"on"`: from the start."""
        with mapped():
            return str(_runtime.bridge().ModeCheatRule())

    @cheats.setter
    def cheats(self, rule: str) -> None:
        with mapped():
            _runtime.bridge().ModeSetCheatRule(str(rule))

    def allow(self, fn: Callable[[Player], bool | None] | None) -> None:
        """Decides who may cheat and type `-debug`.

        Args:
            fn: Called with each [Player][proleak.modes.Player]. True or None allows the player,
                False refuses. None: every player may.

        Example:
            from proleak import modes

            @modes.mode("host", title="Host cheats", subtitle="Only slot 1 may cheat.")
            def setup(game):
                game.lanes[1].human()
                game.commands.cheats = "debug"
                game.commands.allow(lambda player: player.slot == 1)
        """
        with mapped():
            _runtime.bridge().ModeSetPolicy("cheats_allowed", None if fn is None else _adapt(self._game, "cheats_allowed", fn))

    @property
    def names(self) -> list[str]:
        """Every command the server answers, without its `-`."""
        return list(json.loads(str(_runtime.bridge().ModeCommandsJson())))

    def enabled(self, name: str) -> bool:
        """Whether the command `name` (without its `-`) answers.

        Args:
            name: The command's name without its `-`, such as `"gold"`.
        """
        with mapped():
            return bool(_runtime.bridge().ModeCommandOn(str(name)))

    def enable(self, name: str) -> None:
        """Switches the command `name` back on.

        Args:
            name: The command's name without its `-`, such as `"gold"`.
        """
        with mapped():
            _runtime.bridge().ModeSwitchCommand(str(name), True)

    def disable(self, name: str) -> None:
        """Switches the command `name` off: typed, it does nothing, as an unknown command.

        Args:
            name: The command's name without its `-`, such as `"gold"`.
        """
        with mapped():
            _runtime.bridge().ModeSwitchCommand(str(name), False)


class Area:
    """A build area for [Lane.build_areas][proleak.modes.Lane.build_areas].

    Args:
        rect: A [Region][proleak.modes.Region], or its corners `(left, bottom, right, top)`, on the
            lane's squares (see [Lane.build_area][proleak.modes.Lane.build_area]).
        pull: The map point `(x, z)` the area's fighters head for when pulled. None: the middle of
            the area's top edge.
        leash: How far outside the area, in map units, its fighters target units. None: anywhere.
        shared_with: Other lanes whose players may also build in the area.
    """

    def __init__(self, rect: Region | tuple[float, float, float, float], pull: tuple[float, float] | None = None,
                 leash: float | None = None, shared_with: tuple[int, ...] = ()):
        corners = (rect.left, rect.bottom, rect.right, rect.top) if isinstance(rect, Region) else tuple(rect)
        if len(corners) != 4:
            raise ValueError("a build area is a Region or (left, bottom, right, top)")
        self.rect: tuple[float, float, float, float] = tuple(float(v) for v in corners)
        """Its corners `(left, bottom, right, top)`."""
        self.pull: tuple[float, float] | None = None if pull is None else (float(pull[0]), float(pull[1]))
        """The point its fighters head for when pulled, or None."""
        self.leash: float | None = None if leash is None else float(leash)
        """How far outside it its fighters target units, or None."""
        self.shared_with: tuple[int, ...] = tuple(int(s) for s in shared_with)
        """The other lanes whose players may build in it."""

    def raw(self):
        """The arguments of the server's `BuildIn` for this area."""
        return ([*self.rect], None if self.pull is None else [*self.pull], self.leash, [*self.shared_with] if self.shared_with else None)


class Region:
    """A named rectangle of the map, from [Game.region][proleak.modes.Game.region]."""

    def __init__(self, name, rect):
        self.name: str = name
        """Its name."""
        self.left, self.bottom, self.right, self.top = rect

    @property
    def centre(self) -> tuple[float, float]:
        """The map point `(x, z)` at its middle."""
        return ((self.left + self.right) / 2, (self.bottom + self.top) / 2)

    def contains(self, x: float, z: float) -> bool:
        """True when map point `(x, z)` is inside.

        Args:
            x: The point's map x.
            z: The point's map z.
        """
        return self.left <= x <= self.right and self.bottom <= z <= self.top

    def __repr__(self):
        return f"Region({self.name!r})"


class Gate:
    """A side's corridor gate (the 2v2 map has one each side).

    Example:
        from proleak import modes

        @modes.on("wave.started")
        def sturdy_gates(ev):
            for side in ("west", "east"):
                ev.game.gate(side).life = 400
    """

    def __init__(self, raw):
        self._raw = raw

    @property
    def x(self) -> float:
        """Where it stands: the map x."""
        with mapped():
            return float(self._raw.X)

    @property
    def z(self) -> float:
        """Where it stands: the map z."""
        with mapped():
            return float(self._raw.Z)

    @property
    def is_open(self) -> bool:
        """True while units walk through it."""
        with mapped():
            return bool(self._raw.IsOpen)

    def open(self) -> None:
        """Opens it now: the units it held go on."""
        with mapped():
            self._raw.Open()

    def close(self, life: float | None = None) -> None:
        """Closes it: the next units to reach it wait. Units already below it go on to their king.

        Args:
            life: None, or a life the wave above must break, as when setting
                [life][proleak.modes.Gate.life].
        """
        with mapped():
            if life is None:
                self._raw.Close()
            else:
                self._raw.Close(float(life))

    @property
    def life(self) -> float | None:
        """None, or the life of a closed gate the waiting wave must break: it opens when the life
        is gone. Setting it also sets [max_life][proleak.modes.Gate.max_life], until the mode sets
        `max_life` itself. From then on, the life is capped at `max_life`. Raise the life of a
        damaged gate to heal it."""
        with mapped():
            life = self._raw.Life
        return None if life is None else float(life)

    @life.setter
    def life(self, value):
        with mapped():
            self._raw.Life = float(value)

    @property
    def max_life(self) -> float | None:
        """The most life the gate has, or None before it has a life. Kept while the gate is open,
        for the next life. Setting it caps the life, now and every time it is set later.

        Raises:
            RuntimeError: The gate has no life yet.
            ValueError: The value is below 1.
        """
        with mapped():
            value = self._raw.MaxLife
        return None if value is None else float(value)

    @max_life.setter
    def max_life(self, value):
        with mapped():
            self._raw.MaxLife = float(value)

    @property
    def armor(self) -> str:
        """The gate's armor type against the wave: `immaterial`, `swift`, `natural`, `arcane` or
        `fortified` (the default). Every attack type deals its normal damage to `immaterial`. Kept
        while the gate is open.

        Raises:
            ValueError: There is no such armor type.
        """
        with mapped():
            return str(self._raw.Armor)

    @armor.setter
    def armor(self, value):
        with mapped():
            self._raw.Armor = value

    @property
    def attackers(self) -> list[Unit]:
        """The units attacking the gate now."""
        with mapped():
            return [Unit(raw) for raw in self._raw.Attackers]


class Game:
    """The server-side game of the running mode."""

    def __init__(self, raw):
        self._raw = raw

    @property
    def options(self) -> dict[str, object]:
        """The values of the mode's [options][proleak.modes.option] for this game, by key."""
        with mapped():
            return json.loads(str(_runtime.bridge().ModeOptionsJson()))

    @property
    def economy(self) -> System:
        """Income, kill bounty and mythium. Policies: `income`, `bounty`, `mythium_rate`,
        `workers`."""
        return System(self, "economy")

    @property
    def building(self) -> Building:
        """Building fighters, and the Sell tooltip. Policies: `can_build`, `cost`, `sell_value`."""
        return Building(self, "building")

    @property
    def waves(self) -> Waves:
        """The waves: what comes, and the build time before it. Policies: `units`, `build_seconds`,
        `next_wave`. [Waves.interval][proleak.modes.Waves.interval] switches to continuous play."""
        return Waves(self, "waves")

    @property
    def movement(self) -> System:
        """How units walk their lane. Policies: `route`, and `warps` (a cleared lane's fighters warp
        to their side's catch area: return False to leave them where they stand)."""
        return System(self, "movement")

    @property
    def combat(self) -> Combat:
        """Damage and target choice, and zones. Policies: `damage`, `target`."""
        return Combat(self, "combat")

    @property
    def mercenaries(self) -> System:
        """Hiring and sending mercenaries. Policies: `stock`, `delivery`."""
        return System(self, "mercenaries")

    @property
    def spells(self) -> System:
        """The legion spells offered at wave 11. Policies: `offer`."""
        return System(self, "spells")

    @property
    def notices(self) -> System:
        """The messages and sounds that tell players what happens. Policies: `leaks` (a lane leaked)
        and `clears` (a lane cleared its wave): return False to skip the notice and its ping.
        `versus` (the versus screen after wave 1 spawns): return False to skip the screen."""
        return System(self, "notices")

    def bot(self, slot: int) -> BotControl:
        """The instructions of the [flexible bot][proleak.modes.bots.flexible] in `slot`.

        Args:
            slot: The bot's lane.
        """
        return BotControl(self, slot)

    @property
    def bots(self) -> System:
        """The bots on the lanes. Its policies instruct the
        [flexible bots][proleak.modes.bots.flexible], each called at most once per think with the
        bot's player first: `target_value`, `king_upgrade`, `sends`, `plan`."""
        return System(self, "bots")

    @property
    def gates(self) -> System:
        """The corridor gates of the 2v2 map. Policies: `holds`, `opens`."""
        return System(self, "gates")

    @property
    def commands(self) -> Commands:
        """The chat commands: when the cheats work, who may use them, which commands answer."""
        return Commands(self)

    @property
    def lanes(self) -> Lanes:
        """The lanes by slot, 1 to 8: `game.lanes[1]`. Set who holds each one in `setup`."""
        return Lanes(self._raw)

    @property
    def special_mode(self) -> str | None:
        """The classic special mode the game plays, such as `"superhero"`, or None. Set it in `setup`.

        The names are those of [Official modes](../modes.md#official-modes).
        """
        with mapped():
            return self._raw.SpecialMode

    @special_mode.setter
    def special_mode(self, name: str | None) -> None:
        with mapped():
            self._raw.SpecialMode = name

    @property
    def arcade_modes(self) -> list[str]:
        """The arcade modes the game plays, such as `["x2", "fog"]`, in the order the game starts them.
        Set them in `setup`.
        """
        with mapped():
            return list(self._raw.ArcadeModes)

    @arcade_modes.setter
    def arcade_modes(self, names: list[str]) -> None:
        with mapped():
            self._raw.SetArcadeModes(list(names))

    @property
    def challenge(self) -> str | None:
        """A weekly challenge for the player in slot 1, as the game's JSON (its `towerBuild`, the
        `leakPercent` to beat, its player's `displayName` and `rating`, the `mercenariesReceived`),
        or None. Set it in `setup`. Text that is no challenge raises `ValueError`.
        """
        with mapped():
            return self._raw.Challenge

    @challenge.setter
    def challenge(self, build: str | None) -> None:
        with mapped():
            self._raw.Challenge = build

    @property
    def mastermind_playstyles(self) -> bool:
        """Whether a Mastermind picks a playstyle such as Greed or Fiesta, as in the game (True, the
        default). When False, picking Mastermind fills the build bar at once with six fighters of a
        Mastermind's draw and gives the income of the other legions. This applies to bots too. Set
        it in `setup`.
        """
        with mapped():
            return bool(self._raw.MastermindPlaystyles)

    @mastermind_playstyles.setter
    def mastermind_playstyles(self, on: bool) -> None:
        with mapped():
            self._raw.MastermindPlaystyles = bool(on)

    @property
    def legion_change(self) -> int | None:
        """The gold a player pays to change legion during the game, or None (the default) when they
        cannot. Set it in `setup`.

        A Change legion button replaces the Reroll button on the bottom bar and opens the legion menu
        while the game goes on. The gold is taken when the player picks another legion. Picking the
        same legion again is free and changes nothing, except for Mastermind, which draws six new
        fighters for the same price. Placed fighters stay, and the cooldowns of fighters that leave
        the build bar end. The new legion gives no income. Mastermind has no playstyles in such a
        game (see [mastermind_playstyles][proleak.modes.Game.mastermind_playstyles]).
        """
        with mapped():
            value = self._raw.LegionChangeGold
        return None if value is None else int(value)

    @legion_change.setter
    def legion_change(self, gold: int | None) -> None:
        if gold is not None and (isinstance(gold, bool) or not isinstance(gold, int)):
            raise TypeError(f"a legion change costs a whole number of gold, not {gold!r}")
        with mapped():
            self._raw.LegionChangeGold = gold

    @property
    def players(self) -> list[Player]:
        """The players in the game."""
        with mapped():
            return [Player(p) for p in self._raw.Players]

    def player(self, slot: int) -> Player | None:
        """The player in `slot`, or None when no player sits there.

        Args:
            slot: The player's slot.
        """
        return next((p for p in self.players if p.slot == slot), None)

    def units(self, owner: int | None = None, lane: int | None = None, type: str | None = None) -> list[Unit]: # noqa: A002
        """The units alive, or with `owner` (a slot), `lane` (a slot) or `type` only those that match.

        Args:
            owner: Keeps the units this slot owns. None: any owner.
            lane: Keeps the units on this slot's lane. None: any lane.
            type: Keeps the units of this unit type id, such as `peewee_unit_id`. None: any type.

        Example:
            from proleak import modes

            @modes.on("lane.leaked")
            def clear_lane(ev):
                for unit in ev.game.units(lane=ev.lane):
                    unit.kill()
        """
        with mapped():
            return [Unit(u) for u in self._raw.Units(owner, lane, type)]

    def king(self, side: str) -> Unit:
        """The `"west"` or `"east"` king, standing as a unit the mode can drive: it stands where it
        is whether `controlled` or not, and with `controlled = True` it casts only on `cast`.

        Args:
            side: `"west"` or `"east"`.
        """
        if side not in ("west", "east"):
            raise ValueError(f"a king's side is 'west' or 'east', got {side!r}")
        with mapped():
            return Unit(self._raw.King(side == "west"))

    def king_facing(self, side: str, degrees: float) -> None:
        """Makes the `"west"` or `"east"` king face `degrees` from the start: 0 looks toward the
        map's east (higher x), 90 toward higher z (up a 2v2 king's corridor), 270 as the map places
        it. Call it in `setup`. A later call raises `RuntimeError`.

        Args:
            side: `"west"` or `"east"`.
            degrees: The direction, in degrees.

        Example:
            from proleak import modes

            @modes.mode("watch", title="Watch", subtitle="Kings look up.")
            def setup(game):
                game.king_facing("west", 90)
                game.king_facing("east", 90)
        """
        if side not in ("west", "east"):
            raise ValueError(f"a king's side is 'west' or 'east', got {side!r}")
        with mapped():
            self._raw.KingFacing(side == "west", float(degrees))

    def region(self, name: str) -> Region | None:
        """A named region of the map, such as `"LKing"` (the west king's area), `"LCorridorVisibility"`
        (the west king's area and corridor on the 2v2 map) or `"Spawn1"`. None when the map has
        none of that name. It also works in `setup`.

        Args:
            name: The region's name.
        """
        with mapped():
            rect = self._raw.Region(str(name))
        return None if rect is None else Region(str(name), [float(v) for v in rect])

    def zone_of(self, x: float, z: float) -> str:
        """The [zone][proleak.modes.Combat.zones] at a map point: `"lane:1"`, `"corridor:west"`,
        `"middle:1"` (the middle shared by lanes 1 and 2), `"area:1:0"` (lane 1's first build
        area) or `"open"`.

        Args:
            x: Map x position.
            z: Map z position.
        """
        with mapped():
            return str(self._raw.ZoneOf(float(x), float(z)))

    def enemies_in(self, zone: str, side: str) -> int:
        """How many of the waves' units attacking the `"west"` or `"east"` side stand in a
        [zone][proleak.modes.Combat.zones] now.

        Args:
            zone: A zone name, as [zone_of][proleak.modes.Game.zone_of] returns it.
            side: `"west"` or `"east"`.

        Raises:
            ValueError: The map has no such zone, or the side is neither.
        """
        if side not in ("west", "east"):
            raise ValueError(f"a side is 'west' or 'east', got {side!r}")
        with mapped():
            return int(self._raw.EnemiesIn(str(zone), side == "west"))

    def gate(self, side: str) -> Gate:
        """The `"west"` or `"east"` corridor gate.

        Args:
            side: `"west"` or `"east"`.
        """
        if side not in ("west", "east"):
            raise ValueError(f"a gate's side is 'west' or 'east', got {side!r}")
        with mapped():
            return Gate(self._raw.Gate(side == "west"))

    def unit(self, id: int) -> Unit | None: # noqa: A002
        """The living unit with this id, or None once it died or the game removed it (a fighter
        after its wave, a summon gone), as for an id no unit had.

        Args:
            id: The unit's id.
        """
        try:
            found = self._handle(id)
        except ValueError:
            return None
        return found if found.alive else None

    def _handle(self, unit_id):
        """The unit with this id, dead or alive; ValueError when no unit had it."""
        with mapped():
            return Unit(self._raw.Unit(int(unit_id)))

    @property
    def wave(self) -> int:
        """The wave being played or built for."""
        with mapped():
            return int(self._raw.Wave)

    @property
    def tick(self) -> int:
        """The server clock, in milliseconds."""
        with mapped():
            return int(self._raw.Tick)

    def random(self, n: int) -> int:
        """A number from 0 to n - 1 from the game's own seeded stream.

        Args:
            n: How many numbers to draw from, above 0.

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def lucky(ev):
                if ev.game.random(10) == 0:
                    ev.unit.life *= 2
        """
        with mapped():
            return int(self._raw.Random(int(n)))

    def random_float(self) -> float:
        """A number from 0 up to 1 from the game's own seeded stream."""
        with mapped():
            return float(self._raw.RandomFloat())

    def after(self, ms: int, fn: Callable[[], None]) -> int:
        """Runs fn() once, ms from now on the server clock, and returns the timer.

        Args:
            ms: How long from now, in milliseconds of the server clock.
            fn: The function to call, without arguments.

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def reinforcements(ev):
                game = ev.game
                game.after(5000, lambda: game.spawn("peewee_unit_id", 1, 40, 60))
        """
        with mapped():
            return int(_runtime.bridge().ModeAfter(int(ms), fn, False))

    def effect(self, effect: str, x: float, z: float) -> None:
        """Plays one of the map's effects at a map point, for every player: an effect id such as
        `"teleport_effect_id"`. Text that is no effect id raises `ValueError`, and an id missing from
        the map shows nothing.

        Args:
            effect: The effect's id.
            x: The map point's x.
            z: The map point's z.

        Example:
            from proleak import modes

            @modes.on("lane.cleared")
            def flash(ev):
                king = ev.game.king("west")
                ev.game.effect("teleport_effect_id", king.x, king.z)
        """
        with mapped():
            self._raw.Effect(str(effect), float(x), float(z))

    def tell(self, slot: int, name: str, data: object = None) -> None:
        """Tells the mode's client-scope code at the player in `slot`, on this computer or at a
        friend's: their plugin gets a `mode.told` event (and [told][proleak.modes.told]) with
        `ev.message` and `ev.data` (the data, decoded). A slot without a player at a client (a bot's
        lane, a friend who left) hears nothing.

        Args:
            slot: The player's slot.
            name: The message's name, 1 to 64 characters.
            data: Anything `json.dumps` writes, at most 16 KB of it.

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def your_turn(ev):
                ev.game.tell(1, "king", {"unit": ev.game.king("west").id})

            @modes.told("king")
            def king(ev):
                print("I hold the king", ev.data["unit"])
        """
        text = json.dumps(data)
        if not 1 <= len(str(name)) <= 64:
            raise ValueError("game.tell: a message's name is 1 to 64 characters")
        if len(text) > 16384:
            raise ValueError("game.tell: a message's data is at most 16 KB")
        with mapped():
            self._raw.Tell(int(slot), str(name), text)

    def every(self, ms: int, fn: Callable[[], None]) -> int:
        """Runs fn() every ms until cancelled or the game ends, and returns the timer.

        Args:
            ms: The time between two calls, in milliseconds of the server clock.
            fn: The function to call, without arguments.

        Example:
            from proleak import modes

            def pay(game):
                for player in game.players:
                    player.gold += 1

            @modes.on("game.started")
            def start(ev):
                game = ev.game
                game.every(1000, lambda: pay(game))
        """
        with mapped():
            return int(_runtime.bridge().ModeAfter(int(ms), fn, True))

    def unit_spell(self, key: str, cast: Callable[[Player, Unit], bool | None], *, title: str, text: str, image: str, gold: int,
                   ready: Callable[[Player, Unit], bool] | None = None) -> None:
        """Sells a spell on fighters. When a player selects a living fighter of their side, the
        spell appears on the bottom bar with its price on the icon and a tooltip. A click casts
        it on that fighter. The icon is grayed out while the player cannot pay or while
        `ready` returns False, and the server rejects the cast in the same cases. Set it in `setup`
        or at any time in the game.

        Args:
            key: The spell's name in the mode. A spell set again under the same key replaces it.
            cast: Called as `cast(player, unit)` to do what the spell does. The player pays
                afterwards. Return False to cancel the cast, which then costs nothing.
            title: The tooltip's title.
            text: The tooltip's text.
            image: One of the game's HUD images, such as `"icons/Stimpack.png"`.
            gold: The price, 0 or more.
            ready: Called as `ready(player, unit)` on each server step while the fighter is
                selected. None, the spell can be cast on every fighter.

        Example:
            from proleak import modes

            def heal(player, unit):
                unit.life = unit.max_life

            def hurt(player, unit):
                return unit.life < unit.max_life

            @modes.mode("medic", title="Medic", subtitle="Buy health for fighters.")
            def setup(game):
                game.lanes[1].human()
                game.unit_spell(
                    "heal", heal, title="Full health",
                    text="Restores all health.",
                    image="icons/Stimpack.png", gold=50, ready=hurt,
                )
        """
        if isinstance(gold, bool) or not isinstance(gold, int):
            raise TypeError("a unit spell costs a whole number of gold")

        def on(fn, untold):
            def call(slot, unit):
                answer = fn(self.player(slot), self._handle(unit))
                return untold if answer is None else bool(answer)
            return call
        with mapped():
            _runtime.bridge().ModeAddUnitSpell(str(key), str(title), str(text), str(image), gold, on(cast, True),
                                               None if ready is None else on(ready, False))

    def cancel(self, timer: int) -> None:
        """Stops a timer from `after` or `every`.

        Args:
            timer: The timer [after][proleak.modes.Game.after] or [every][proleak.modes.Game.every]
                returned.

        Example:
            from proleak import modes

            def pay(game):
                for player in game.players:
                    player.gold += 1

            timer = None

            @modes.on("wave.started")
            def start(ev):
                global timer
                game = ev.game
                timer = game.every(1000, lambda: pay(game))

            @modes.on("wave.ended")
            def stop(ev):
                ev.game.cancel(timer)
        """
        with mapped():
            _runtime.bridge().ModeCancel(int(timer))

    def end(self, won: bool = True) -> None:
        """Ends the game at once: every unit stops and the end screen comes, won or lost by the
        players. Once the game is over it does nothing.

        Args:
            won: True when the players won, False when they lost.

        Example:
            from proleak import modes

            @modes.on("lane.leaked")
            def broke_through(ev):
                ev.game.end(won=True)
        """
        with mapped():
            self._raw.End(bool(won))

    @property
    def speed(self) -> float:
        """How many seconds of the game pass in a second (the game's own: 1, faster in battles).
        Set it for slow motion or fast forward, above 0 and at most 8. The mode's speed holds over
        the game's own until set back to None. A mode's wave 1 keeps its battle speed to the end
        (the game's own doubles it after 65 s). Timers and `game.tick` follow the game's time."""
        with mapped():
            return float(self._raw.Speed)

    @speed.setter
    def speed(self, value):
        with mapped():
            self._raw.Speed = None if value is None else float(value)

    def pause(self) -> None:
        """Pauses the game as its own pause does, and the player's pause key or button resumes it. A
        paused game runs no mode handler or timer.

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def look_first(ev):
                ev.game.pause()
        """
        with mapped():
            self._raw.Pause()

    def start_wave(self) -> None:
        """Ends the build phase now, as the game's `-start` does: the wave comes a second later.
        Out of a build phase it does nothing. With [manual waves][proleak.modes.Waves.manual] it
        is the only way a wave starts.

        Example:
            from proleak import modes

            @modes.on("mode.message")
            def ready(ev):
                if ev.message == "start":
                    ev.game.start_wave()
        """
        with mapped():
            self._raw.StartWave()

    def spawn(self, type: str, owner: int, x: float, z: float) -> Unit: # noqa: A002
        """A new unit of `type` for the `owner` slot at (x, z). It stands until ordered.

        Args:
            type: The unit type id, such as `peewee_unit_id`.
            owner: The slot that owns the unit.
            x: The map point's x.
            z: The map point's z.

        Example:
            from proleak import modes

            @modes.on("game.started")
            def guard(ev):
                guard = ev.game.spawn("peewee_unit_id", 1, 40, 60)
                guard.controlled = True
        """
        with mapped():
            return Unit(self._raw.Spawn(str(type), int(owner), float(x), float(z)))

    def load_build(self, build: dict | str) -> None:
        """Loads a saved build onto the player's lane: the game's `-save` text, or a weekly
        challenge winner's `towerBuild`. The player's fighters go, and the saved ones stand with
        their stacks, and the rolls, legion spell and champion follow.

        Args:
            build: The build, as a dict or its JSON text.

        Example:
            from proleak import modes

            @modes.heard("build")
            def winner(ev):
                ev.game.load_build(ev.data)
        """
        with mapped():
            self._raw.LoadBuild(build if isinstance(build, str) else json.dumps(build))

    def clear_wave(self, lane: int) -> None:
        """Removes the wave units of `lane` and their summons, paying no bounty, as the game's
        `-skip` does for every lane. It does nothing when the lane has no wave units.

        Args:
            lane: The lane's slot.

        Example:
            from proleak import modes

            @modes.on("lane.leaked")
            def forgive(ev):
                ev.game.clear_wave(ev.lane)
        """
        with mapped():
            self._raw.ClearWave(int(lane))

    def monument(self, slot: int, flag: int, unit_type: str | None, pedestal: str = "") -> None:
        """Shows a monument of `unit_type` on a lane's flag, in place of what the player's cards
        put there. Set it in `setup` or at any time in the game.

        Args:
            slot: The lane, 1 to 8.
            flag: The flag, 1 to 10, in the order the player's monument slots fill them.
            unit_type: The unit type id the monument shows, such as `proton_unit_id`. `""` shows a
                bare flag, and None gives the flag back to the player's cards.
            pedestal: `""` (plain), `"silver"`, `"gold"`, `"platinum"` or `"ruby"`.

        Example:
            from proleak import modes

            @modes.on("wave.ended")
            def trophy(ev):
                if ev.wave == 10:
                    ev.game.monument(1, 1, "proton_unit_id", "gold")
        """
        with mapped():
            self._raw.Monument(int(slot), int(flag), None if unit_type is None else str(unit_type), str(pedestal))

    def send(self, type: str, lane: int, x: float | None = None, z: float | None = None, *, fight: bool = True) -> Unit: # noqa: A002
        """A new unit of `type` that walks `lane` as its waves do, belonging to the side that
        attacks that lane.

        Args:
            type: The unit type id, such as `crab_unit_id`.
            lane: The open lane it walks, 1 to 8.
            x: Where it starts on the lane's route. None: the lane's spawn. Give `x` and `z`
                together.
            z: The start's z.
            fight: False walks it to the end of the lane without taking a target of its own (see
                [Unit.fights][proleak.modes.Unit.fights]).

        Example:
            from proleak import modes

            @modes.on("wave.started")
            def scouts(ev):
                for lane in (1, 2):
                    ev.game.send("crab_unit_id", lane, fight=False)
        """
        if (x is None) != (z is None):
            raise TypeError("send starts at the lane's spawn, or at a point given by both x and z")
        with mapped():
            return Unit(self._raw.Send(str(type), int(lane), None if x is None else float(x), None if z is None else float(z), bool(fight)))


class ServerEvent(Event):
    """A server event: its units are server units, its players `Player`, and `ev.game` the game."""

    __slots__ = ()

    @property
    def game(self) -> Game:
        """The game of the running mode."""
        return game()

    def __getattr__(self, field):
        if field.startswith("_"):
            raise AttributeError(field)
        with mapped():
            spec = self._ctx.Spec.Field(field)
            if spec is None:
                raise AttributeError(f"{self.name} has no field {field!r}")
            value = self._ctx.Get(field)
        refers = str(getattr(spec, "Refers", "") or "")
        if refers == "unit":
            return None if value is None or int(value) < 0 else self.game._handle(int(value))
        if refers == "player":
            return None if value is None else self.game.player(int(value))
        if refers == "json":
            return json.loads(str(value)) if value else None
        if value is None or isinstance(value, (bool, int, float, str)):
            return value
        return str(value)


Setup = Callable[[Game], None]
"""A mode's `setup(game)`, run once on the server before the first client connects."""
ServerHandler = Callable[[ServerEvent], None]
"""A server-scope handler: it gets one [ServerEvent][proleak.modes.ServerEvent]."""


def _server_event(ctx):
    return ServerEvent(ctx)
