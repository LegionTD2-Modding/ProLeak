"""Game modes: your own rules on ProLeak's local server.

A mode runs in two places. Its client-scope code is the rest of your plugin (`proleak.on`,
`ui`, ...). Its server scope is the code this module calls: the `setup` given to `mode`, the
handlers given to `on`, and the policies and timers they set. Only server-scope code of the mode
the server runs reaches the server; anything else raises `NotAllowedHere`.

Server scope must be deterministic: use `game.random` and the server clock (`game.tick`,
`game.after`, `game.every`), never `random` or `time`, so a game replays the same.
"""
import json

from . import _runtime
from ._events import Event
from .errors import ModeError, mapped

_SYSTEMS = {
    "economy": ("income", "bounty", "mythium_rate"),
    "building": ("can_build", "cost"),
    "waves": ("units", "build_seconds", "next_wave"),
    "movement": ("route",),
    "combat": ("damage", "target"),
    "mercenaries": ("stock", "delivery"),
    "spells": ("offer",),
    "notices": (),
    "bots": (),
    "gates": ("holds", "opens"),
}


def mode(name, *, title, description, image=None, map="legiontd2", players=None):  # noqa: A002
    """Registers a game mode of this plugin; decorates its `setup(game)`.

    `setup` runs on the server once, before the first client connects: it sets the lanes, switches
    systems off and replaces policies. The mode gets a card on the game's Solo & Co-op screen, after
    the game's own cards, made of `title`, `subtitle`, `image`, `tooltip`, `hue` and the info link.

    With `map` left out, the game plays `local_map` when it is set, and otherwise the map its lanes
    call for: the 2v2 map when `setup` seats two lanes a side or fewer, all of them lanes of that
    map, and the classic map otherwise. To find out, `setup` runs on the classic map first, then
    again on the 2v2 map when the lanes fit there, so it should do nothing but set the game up.

    The game loads the mode's `assets` as its server starts, its loading screen waits for them,
    and the plugin may use them while its mode plays. `play(name)` starts the mode from code.

    Args:
        name: The mode's name within the plugin: letters, digits, `_` and `-`.
        title: The card's title, the mode's name as players see it.
        subtitle: The line under the title.
        image: A PNG or JPG in the plugin's folder, at most 2 MB. None: ProLeak's helmet.
        tooltip: Shown below the subtitle while the pointer is on the card.
        hue: The colour of the glow round the card under the pointer, in degrees on the colour wheel
            (0 red, 120 green, 240 blue). None: purple, 275.
        info: The text of a link under the card, as the game's Ranked FAQ; give it with
            `info_popup`.
        info_popup: The text the link opens in a popup. A blank line starts a paragraph, and a
            paragraph whose lines all start with `- ` is a list.
        map: `"legiontd2"` (the classic map) or `"legiontd2_2v2"`. None: `local_map` when set,
            otherwise the map the lanes call for.
        players: The players a side the mode is made for. None: it does not say.
        assets: The game's sounds, models and effects only the mode uses, as
            [assets.register][proleak.assets.register] takes them.
        record: True records the mode's games when the player has Record games on, as ProLeak's
            own copy of the game is recorded. False (the default) never records them.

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
    def register(setup):
        def run(raw):
            setup(Game(raw))
        with mapped():
            _runtime.bridge().ModeRegister(str(name), str(title), str(description), str(map), int(players or 0), str(image or ""), run)
        return setup
    return register


def on(event, pre=False, priority=0):
    """Subscribes a server-scope handler, called while this plugin's mode runs.

    `ev` is a server event: its units are server units (`Unit`), its players `Player`, and
    `ev.game` is the game.

    Args:
        event: A server event's name, such as `"wave.started"`.
        pre: True runs the handler before the server acts, where it may change editable fields or
            cancel.
        priority: Higher runs first; ties go by plugin load order.

    Example:
        from proleak import modes

        @modes.on("unit.damaged", pre=True)
        def halve(ev):
            ev.damage *= 0.5

        @modes.on("wave.ended")
        def bonus(ev):
            for player in ev.game.players:
                player.gold += 10
    """
    def register(fn):
        with mapped():
            _runtime.bridge().ModeOn(str(event), bool(pre), int(priority), fn)
        return fn
    return register


def play(name):
    """Starts a local game with this plugin's mode `name`; raises `ModeError` with the reason.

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


def list_modes():
    """Every mode: the default game first, then each plugin's, as dicts (id, owner, name, title, map,
    players, and `playing`: True for the mode the local server plays now).

    Example:
        from proleak import chat, modes

        @chat.command("modes")
        def show(cmd):
            cmd.reply(", ".join(m["title"] for m in modes.list_modes()))
    """
    return json.loads(str(_runtime.bridge().ModesJson()))


def game():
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


class _Bot:
    def __init__(self, kind, king_heal):
        self.kind = kind
        self.king_heal = king_heal


class bots:  # noqa: N801
    """The bots a mode seats on its lanes."""

    @staticmethod
    def basic(king_heal=0.0):
        """ProLeak's basic bot: it picks a legion, builds for the next wave, buys workers, sends with
        Auto Income (Auto Power once a teammate sends) and heals its king with King Regen after a
        wave took more than `king_heal` of its life.

        Args:
            king_heal: The share of its king's life, 0 to 1, a wave may take before the bot buys
                King Regen; 0 heals after any loss.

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
        return _Bot("basic", float(king_heal))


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
    def kind(self):
        """"human", "bot", "idle" or "closed"."""
        with mapped():
            return str(self._raw.Kind).lower()

    def human(self):
        with mapped():
            self._raw.Human()

    def bot(self, ai):
        if not isinstance(ai, _Bot):
            raise TypeError("lane.bot takes a bot such as modes.bots.basic()")
        with mapped():
            self._raw.Bot(ai.king_heal)

    def idle(self):
        """The lane plays: its waves come, nobody builds. Its player never readies, so wave 1 waits for its timer."""
        with mapped():
            self._raw.Idle()

    def closed(self):
        with mapped():
            self._raw.Closed()


class _Lanes:
    def __init__(self, raw):
        self._raw = raw

    def __getitem__(self, slot):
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

    slot = property(lambda self: self._get("Slot"))
    gold = property(lambda self: self._get("Gold"), lambda self, v: self._set("Gold", v))
    mythium = property(lambda self: self._get("Mythium"), lambda self, v: self._set("Mythium", v))
    income = property(lambda self: self._get("Income"), lambda self, v: self._set("Income", v))
    workers = property(lambda self: self._get("Workers"), lambda self, v: self._set("Workers", v))
    value = property(lambda self: self._get("Value"))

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

    id = property(lambda self: int(self._get("Id")))  # noqa: A003
    type = property(lambda self: str(self._get("Type")))  # noqa: A003
    owner = property(lambda self: int(self._get("Owner")))
    lane = property(lambda self: int(self._get("Lane")))
    x = property(lambda self: float(self._get("X")))
    z = property(lambda self: float(self._get("Z")))
    alive = property(lambda self: bool(self._get("Alive")))

    @property
    def life(self):
        return float(self._get("Life"))

    @life.setter
    def life(self, value):
        with mapped():
            self._raw.Life = float(value)

    @property
    def controlled(self):
        """True: the mode drives it, it follows only the mode's orders. False again: it takes its
        own targets, and a wave unit walks its route again from where it stands."""
        return bool(self._get("Controlled"))

    @controlled.setter
    def controlled(self, value):
        with mapped():
            self._raw.Controlled = bool(value)

    def order_move(self, x, z):
        with mapped():
            self._raw.OrderMove(float(x), float(z))

    def order_attack(self, target):
        """Attack `target`, even one this unit ignores (the order lifts the ignore).

        Args:
            target: A server [Unit][proleak.modes.Unit] of the game.

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def focus(ev):
                targets = ev.game.units(type="peewee_unit_id")
                if targets:
                    ev.unit.order_attack(targets[0])
        """
        with mapped():
            self._raw.OrderAttack(target._raw)

    def ignore(self, target):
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

    def unignore(self, target):
        """Let the unit take `target` as a target again.

        Args:
            target: A server [Unit][proleak.modes.Unit] of the game.
        """
        with mapped():
            self._raw.Unignore(target._raw)

    def kill(self):
        """It dies at once; nobody earns its bounty.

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
    unit = game.unit
    player = game._player
    if name in ("income", "mythium_rate", "delivery"):
        return lambda slot, default: fn(player(slot), default)
    if name == "bounty":
        return lambda dead, killer, default: fn(unit(dead), unit(killer), default)
    if name == "can_build":
        return lambda slot, type_, x, z: fn(player(slot), type_, x, z)
    if name in ("cost", "stock"):
        return lambda slot, type_, default: fn(player(slot), type_, default)
    if name in ("units", "build_seconds", "next_wave"):
        return fn
    if name == "route":
        return lambda u: fn(unit(u))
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
    raise AttributeError(name)


class System:
    """One system of the server: `enabled`, and its policies as attributes."""

    __slots__ = ("_game", "_name")

    def __init__(self, game, name):
        object.__setattr__(self, "_game", game)
        object.__setattr__(self, "_name", name)

    @property
    def enabled(self):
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
    def is_open(self):
        with mapped():
            return bool(self._raw.IsOpen)

    def open(self):
        """Opens it now: the units it held go on."""
        with mapped():
            self._raw.Open()

    def close(self):
        with mapped():
            self._raw.Close()

    @property
    def life(self):
        """None, or the life of a closed gate the waiting wave must break: it opens when the life is gone."""
        with mapped():
            life = self._raw.Life
        return None if life is None else float(life)

    @life.setter
    def life(self, value):
        with mapped():
            self._raw.Life = float(value)


class Game:
    """The server-side game of the running mode."""

    def __init__(self, raw):
        self._raw = raw

    def __getattr__(self, name):
        if name in _SYSTEMS:
            return System(self, name)
        raise AttributeError(name)

    @property
    def lanes(self):
        """`game.lanes[slot]`, slots 1 to 8 (set them in setup)."""
        return _Lanes(self._raw)

    @property
    def players(self):
        with mapped():
            return [Player(p) for p in self._raw.Players]

    def _player(self, slot):
        return next((p for p in self.players if p.slot == slot), None)

    def units(self, owner=None, lane=None, type=None):  # noqa: A002
        """The units alive, those of an owner slot, a lane or a unit type when given."""
        with mapped():
            return [Unit(u) for u in self._raw.Units(owner, lane, type)]

    def gate(self, side):
        """The `"west"` or `"east"` corridor gate.

        Args:
            side: `"west"` or `"east"`.
        """
        if side not in ("west", "east"):
            raise ValueError(f"a gate's side is 'west' or 'east', got {side!r}")
        with mapped():
            return Gate(self._raw.Gate(side == "west"))

    def unit(self, id):  # noqa: A002
        with mapped():
            return Unit(self._raw.Unit(int(id)))

    @property
    def wave(self):
        with mapped():
            return int(self._raw.Wave)

    @property
    def tick(self):
        """The server clock, in milliseconds."""
        with mapped():
            return int(self._raw.Tick)

    def random(self, n):
        """A number from 0 to n - 1 from the game's own seeded stream.

        Args:
            n: How many numbers to draw from; above 0.

        Example:
            from proleak import modes

            @modes.on("unit.spawned")
            def lucky(ev):
                if ev.game.random(10) == 0:
                    ev.unit.life *= 2
        """
        with mapped():
            return int(self._raw.Random(int(n)))

    def random_float(self):
        with mapped():
            return float(self._raw.RandomFloat())

    def after(self, ms, fn):
        """Runs fn() once, ms from now on the server clock; returns the timer.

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

    def every(self, ms, fn):
        """Runs fn() every ms until cancelled or the game ends; returns the timer.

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

    def cancel(self, timer):
        with mapped():
            _runtime.bridge().ModeCancel(int(timer))

    def spawn(self, type, owner, x, z):  # noqa: A002
        """A new unit of `type` for the `owner` slot at (x, z); it stands until ordered.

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


class ServerEvent(Event):
    """A server event: its units are server units, its players `Player`, and `ev.game` the game."""

    __slots__ = ()

    @property
    def game(self):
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
            return None if value is None or int(value) < 0 else self.game.unit(int(value))
        if refers == "player":
            return None if value is None else self.game._player(int(value))
        if value is None or isinstance(value, (bool, int, float, str)):
            return value
        return str(value)


def _server_event(ctx):
    return ServerEvent(ctx)
