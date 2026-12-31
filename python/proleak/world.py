"""The game world as live objects: players, teams, units and areas. Read-only. Main thread only.

Values are read once per frame and cached (and read again when a unit appears or dies within the
frame), so loops over many units cost one read. A [Unit][proleak.world.Unit] handle follows one
unit: once that unit dies or a new unit takes its id, reading it raises
[UnitGone][proleak.errors.UnitGone].
"""
from __future__ import annotations

import json
import math
from collections.abc import Callable

from . import _runtime, data
from .data import LegionInfo, MastermindInfo, SpellInfo, UnitInfo, WaveInfo
from .errors import UnitGone, mapped

_cache = {"stamp": None, "world": None, "header": None, "units": {}, "players": {}, "single": {}, "whole": False, "headed": False}

wave: int
"""The wave being played or built for; 0 outside a game."""
phase: str
"""`"build"` or `"fight"`; `"none"` outside a game."""
wave_info: WaveInfo | None
"""The [WaveInfo][proleak.data.WaveInfo] of `wave`, or None."""

_KINDS = {"ai_fighter": "fighter", "ai_attacker": "mercenary", "ai_creature": "wave",
          "ai_worker": "worker", "ai_king": "king"}


def _clear():
    """Forget the cached frame (tests)."""
    _cache.update(stamp=None, world=None, header=None, units={}, players={}, single={}, whole=False, headed=False)


def _sync():
    """A new frame, or a unit came or went: what was read goes."""
    _runtime.require_main("world")
    stamp = _runtime.bridge().WorldStamp()
    if _cache["stamp"] != stamp:
        _cache.update(stamp=stamp, world=None, header=None, units={}, players={}, single={}, whole=False, headed=False)


def _index_players(w):
    _cache["players"] = {p["slot"]: p for p in (w or {}).get("players", [])}


def _world():
    """This frame's whole world dict (every unit), or None outside a game. Read only when a plugin
    lists units: the rest asks for the header or one unit."""
    _sync()
    if not _cache["whole"]:
        raw = json.loads(str(_runtime.bridge().WorldJson()))
        _cache.update(world=raw, header=raw, whole=True, headed=True,
                      units={u["id"]: u for u in (raw or {}).get("units", [])})
        _index_players(raw)
    return _cache["world"]


def _header():
    """This frame's world without its units (the wave, the phase, the players and teams), or None
    outside a game."""
    _sync()
    if not _cache["headed"]:
        raw = json.loads(str(_runtime.bridge().WorldHeaderJson()))
        _cache.update(header=raw, headed=True)
        _index_players(raw)
    return _cache["header"]


def _unit_state(unit_id):
    """One unit's state now, or None: from the whole world when it was read, else read alone."""
    _sync()
    if _cache["whole"]:
        return _cache["units"].get(unit_id)
    single = _cache["single"]
    if unit_id not in single:
        single[unit_id] = json.loads(str(_runtime.bridge().WorldUnitJson(int(unit_id))))
    return single[unit_id]


def _player_state(slot):
    _header()
    return _cache["players"].get(slot)


class TabFighter:
    """One fighter of a player's build as the scoreboard (Tab) shows it.

    From [Player.tab_build][proleak.world.Player.tab_build].
    """

    def __init__(self, row):
        self.unit_type: str = row["type"]
        """Its unit type, such as `"peewee_unit_id"`."""
        self.unit_id: int = int(row["unit"])
        """The unit it was when the scoreboard took it; [unit][proleak.world.unit] gives it while
        it is still in the game."""
        self.x: float = float(row["x"])
        """Map x of its build spot."""
        self.z: float = float(row["z"])
        """Map z of its build spot."""
        self.placed_at: int = int(row["placed_at"])
        """The game time it was taken, in milliseconds."""

    def __repr__(self):
        return f"TabFighter({self.unit_type!r}, x={self.x:g}, z={self.z:g})"


class StandIn:
    """A placed fighter of the other team standing on this client, from
    [stand_in][proleak.world.stand_in]."""

    def __init__(self, token, unit_id):
        self._token = token
        self.unit_id: int = unit_id
        """The placed fighter's id; [unit][proleak.world.unit] gives it while it stands."""

    def remove(self) -> None:
        """Takes it away. It goes anyway as the next fight begins or the plugin unloads. Another
        plugin's stand-in of the same placed fighter keeps it on the board."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)

    def __repr__(self):
        return f"StandIn({self.unit_id})"


class Area:
    """A rectangle of the map, such as a player's lane.

    Example:
        from proleak import chat, world

        @chat.command("left")
        def left(cmd):
            me = world.me()
            if me is not None:
                count = len(me.lane.units(kind="wave"))
                cmd.reply(f"{count} wave units on your lane")
    """

    def __init__(self, name, rect, owner=None):
        self.name: str = name
        """Its name, such as `lane 1`."""
        self.owner: Player | None = owner
        """The player it belongs to, or None."""
        self._rect = rect

    def contains(self, x: float, z: float) -> bool:
        """True when map point `(x, z)` is inside.

        Args:
            x: The map point's x.
            z: The map point's z.

        Example:
            from proleak import on, ui, world

            @on("ping.received")
            def pinged(ev):
                me = world.me()
                if me is not None and me.lane.contains(ev.x, ev.z):
                    ui.toast(f"{ev.sender.name} pinged your lane")
        """
        if len(self._rect) != 4:
            return False
        x0, z0, x1, z1 = self._rect
        return min(x0, x1) <= x <= max(x0, x1) and min(z0, z1) <= z <= max(z0, z1)

    @property
    def centre(self) -> tuple[float, float] | None:
        """The map point `(x, z)` at its middle, or None for an area of no size."""
        if len(self._rect) != 4:
            return None
        x0, z0, x1, z1 = self._rect
        return ((x0 + x1) / 2, (z0 + z1) / 2)

    def units(self, **filters) -> list[Unit]:
        """The units standing in this area.

        Args:
            filters: Any filters of [units][proleak.world.units], as keywords.
        """
        return [u for u in units(**filters) if self.contains(u.x, u.z)]

    def __repr__(self):
        return f"Area({self.name!r})"


class Unit:
    """One unit on the map. Members read this frame's values.

    Example:
        from proleak import log, on

        @on("unit.built")
        def built(ev):
            u = ev.unit
            life = f"{u.hp:.0f}/{u.max_hp:.0f}"
            where = f"{u.x:.0f}, {u.z:.0f}"
            log.info(f"{u.name} ({u.legion}, tier {u.tier}): {life} at {where}")
    """

    def __init__(self, unit_id, generation):
        self.id: int = unit_id
        """Its id; a new unit may take it once this one is gone."""
        self._generation = generation

    def _state(self):
        s = _unit_state(self.id)
        if s is None or s["generation"] != self._generation:
            raise UnitGone(f"unit {self.id} is gone")
        return s

    @property
    def valid(self) -> bool:
        """False once the unit died or a new unit took its id."""
        s = _unit_state(self.id)
        return s is not None and s["generation"] == self._generation

    @property
    def type(self) -> str:
        """The unit type id, for example `peewee_unit_id`."""
        return self._state()["type"]

    @property
    def kind(self) -> str:
        """`fighter`, `wave_fighter`, `worker`, `king`, `mercenary`, `wave` or `other`."""
        s = self._state()
        kind = _KINDS.get(s["class"], "other")
        return "wave_fighter" if kind == "fighter" and s["fights"] else kind

    @property
    def info(self) -> UnitInfo | None:
        """The [UnitInfo][proleak.data.UnitInfo] of the unit's type."""
        return data.unit(self.type)

    def _info(self, name, default=None):
        info = self.info
        return getattr(info, name) if info is not None else default

    @property
    def name(self) -> str:
        """Display name, for example `Peewee`."""
        return self._info("name", self.type)

    @property
    def legion(self) -> str:
        """Legion name, for example `Element` (empty for units without one)."""
        legion_id = self._info("legion", "")
        found = data.legion(legion_id) if legion_id else None
        return found.name if found is not None else legion_id

    @property
    def tier(self) -> int:
        """Fighter tier, 1 to 6, or 0 for a unit with none."""
        return self._info("tier", 0)

    @property
    def role(self) -> str:
        """The game's `inforole` field of its type, empty when the game sets none."""
        return self._info("role", "")

    @property
    def attack_type(self) -> str:
        """Attack type, such as `atk_magic`."""
        return self._info("attack_type", "")

    @property
    def armor_type(self) -> str:
        """Armor type, such as `arm_heavy`."""
        return self._info("armor_type", "")

    @property
    def evolves_to(self) -> list[UnitInfo]:
        """The unit types this unit can upgrade into."""
        return self._info("evolves_to", [])

    @property
    def owner(self) -> Player | None:
        """The owning [Player][proleak.world.Player], or None for units no player owns (wave units, kings)."""
        return player(self._state()["owner"])

    @property
    def is_mine(self) -> bool:
        """True for a unit of the player this client controls."""
        return self._state()["owner"] == int(_runtime.bridge().LocalPlayer())

    @property
    def is_ally(self) -> bool:
        """True when the unit's owner is on your team, you included. No player owns the waves'
        units or the kings, so they read False."""
        owner = self.owner
        return owner is not None and owner.is_ally

    @property
    def is_enemy(self) -> bool:
        """True when the unit's owner is on another team. No player owns the waves' units or the
        kings, so they read False."""
        owner = self.owner
        return owner is not None and owner.is_enemy

    def can_reach(self, x: float, z: float) -> bool:
        """Whether the unit can walk to map point `(x, z)` around the map's walls. False for a point
        inside a wall or closed off by walls, where a [ground_line][proleak.ui.ground_line] with
        `avoid_walls=True` hides. The first call of a game reads the map's walls, which takes some
        milliseconds.

        Args:
            x: The map point's x.
            z: The map point's z.

        Example:
            from proleak import input, ui, world

            @input.click(button=1, on="ground")
            def walk(ev):
                for unit in world.selected():
                    if not unit.can_reach(ev.world_x, ev.world_z):
                        ui.toast(f"{unit.name} cannot go there")
        """
        _runtime.require_main("Unit.can_reach")
        with mapped():
            return bool(_runtime.bridge().UnitReaches(self.id, float(x), float(z)))

    @property
    def hp(self) -> float:
        """Health now."""
        return self._state()["hp"]

    @property
    def max_hp(self) -> float:
        """Maximum health."""
        return self._state()["max_hp"]

    @property
    def mana(self) -> float:
        """Mana now."""
        return self._state()["mana"]

    @property
    def max_mana(self) -> float:
        """Maximum mana."""
        return self._state()["max_mana"]

    @property
    def x(self) -> float:
        """Map x position."""
        return self._state()["x"]

    @property
    def z(self) -> float:
        """Map z position."""
        return self._state()["z"]

    @property
    def alive(self) -> bool:
        """True while the unit is alive."""
        return self._state()["alive"]

    @property
    def hidden(self) -> bool:
        """True for a placed fighter the game hides while its wave fighter fights."""
        return bool(self._state().get("hidden", False))

    @property
    def upgrades(self) -> list[str]:
        """Upgrade ids bought for this unit."""
        return list(self._state()["upgrades"])

    @property
    def researches(self) -> list[str]:
        """Research ids that apply to this unit."""
        return list(self._state()["researches"])

    @property
    def abilities(self) -> list[str]:
        """Extra abilities on the unit, such as the one a legion spell grants."""
        return list(self._state()["abilities"])

    @property
    def buffs(self) -> dict[str, int]:
        """`{buff_type: stacks}` on the unit now."""
        return dict(self._state()["buffs"])

    @property
    def spell(self) -> SpellInfo | None:
        """The [SpellInfo][proleak.data.SpellInfo] of the legion spell placed on this fighter, or None."""
        placed = self._state().get("spell", "")
        return data.spell(placed) if placed else None

    @property
    def target(self) -> Unit | None:
        """The unit this one attacks, or None."""
        return unit(self._state()["target"])

    @property
    def targeted_by(self) -> list[Unit]:
        """The units attacking this one."""
        return [u for u in (unit(i) for i in self._state()["targeted_by"]) if u is not None]

    @property
    def placed(self) -> Unit | None:
        """For a wave fighter, the placed fighter it fights for, else None. None as well while the
        game has not shown this client that placed fighter (an enemy's in the fog of war)."""
        return unit(self._state()["placed"])

    @property
    def wave_fighter(self) -> Unit | None:
        """For a placed fighter, the unit that fights for it during a wave, else None."""
        return unit(self._state()["wave_fighter"])

    @property
    def area(self) -> Area | None:
        """The lane the unit stands in, or None."""
        s = self._state()
        return next((p.lane for p in players() if p.lane.contains(s["x"], s["z"])), None)

    def __eq__(self, other):
        if isinstance(other, int) and not isinstance(other, bool):
            return self.id == other                 # unit == 6 compares the id
        return isinstance(other, Unit) and (other.id, other._generation) == (self.id, self._generation)

    def __hash__(self):
        return hash(self.id)

    def __int__(self):
        return self.id

    __index__ = __int__

    def __repr__(self):
        return f"Unit({self.id})"


class Player:
    """A player in the game. Members read this frame's values."""

    def __init__(self, slot):
        self.slot: int = slot
        """Its slot, 1 to 8."""

    def _state(self):
        s = _player_state(self.slot)
        if s is None:
            raise UnitGone(f"player {self.slot} left the game")
        return s

    @property
    def name(self) -> str:
        """Display name."""
        return self._state()["name"]

    @property
    def is_me(self) -> bool:
        """True for the player this client controls ([me][proleak.world.me])."""
        return self.slot == int(_runtime.bridge().LocalPlayer())

    @property
    def team(self) -> Team | None:
        """The player's [Team][proleak.world.Team]."""
        tid = self._state()["team"]
        return next((t for t in teams() if t.id == tid), None)

    @property
    def is_ally(self) -> bool:
        """True for a player of your team, you included."""
        mine = me()
        return mine is not None and mine._state()["team"] == self._state()["team"]

    @property
    def is_enemy(self) -> bool:
        """True for a player of another team than yours."""
        mine = me()
        return mine is not None and mine._state()["team"] != self._state()["team"]

    @property
    def teammates(self) -> list[Player]:
        """The other players of the team."""
        team = self.team
        return [p for p in team.players if p.slot != self.slot] if team else []

    @property
    def attacking(self) -> Player | None:
        """The player this one sends to."""
        return player(self._state()["attacking"])

    @property
    def defending(self) -> Player | None:
        """The player sending to this one."""
        return player(self._state()["defending"])

    @property
    def gold(self) -> int:
        """Gold now."""
        return self._state()["gold"]

    @property
    def mythium(self) -> int:
        """Mythium now."""
        return self._state()["mythium"]

    @property
    def income(self) -> int:
        """Income."""
        return self._state()["income"]

    @property
    def workers(self) -> float:
        """Worker count (fractional while one trains)."""
        return self._state()["workers"]

    @property
    def food(self) -> int:
        """Food used."""
        return self._state()["food"]

    @property
    def food_cap(self) -> int:
        """Food available."""
        return self._state()["food_cap"]

    @property
    def value(self) -> int:
        """Fighter value."""
        return self._state()["value"]

    @property
    def connected(self) -> bool:
        """True while connected."""
        return self._state()["connected"]

    @property
    def afk(self) -> bool:
        """True when marked away from keyboard."""
        return self._state()["afk"]

    @property
    def legion(self) -> LegionInfo | None:
        """The [LegionInfo][proleak.data.LegionInfo] of the chosen legion, or None."""
        legion_id = self._state()["legion"]
        return data.legion(legion_id) if legion_id else None

    @property
    def mastermind(self) -> MastermindInfo | None:
        """The [MastermindInfo][proleak.data.MastermindInfo] of the playstyle, or None."""
        mm = self._state()["mastermind"]
        return data.mastermind(mm) if mm else None

    @property
    def spell(self) -> SpellInfo | None:
        """The [SpellInfo][proleak.data.SpellInfo] of the chosen legion spell, or None."""
        sp = self._state()["spell"]
        return data.spell(sp) if sp else None

    @property
    def spell_choices(self) -> list[SpellInfo]:
        """The [SpellInfo][proleak.data.SpellInfo] of each legion spell the game last offered the player."""
        return [s for s in (data.spell(i) for i in self._state()["spell_choices"]) if s is not None]

    @property
    def rolls(self) -> list[UnitInfo]:
        """The fighters this player can build (a Mastermind roll)."""
        return [u for u in (data.unit(t) for t in self._state()["rolls"]) if u is not None]

    @property
    def king_upgrades(self) -> dict[str, int]:
        """`{"attack": n, "regen": n, "spell": n}` levels bought."""
        return dict(self._state()["king_upgrades"])

    @property
    def lane(self) -> Area:
        """The player's lane as an [Area][proleak.world.Area]."""
        return Area(f"lane {self.slot}", self._state()["lane"], self)

    def units(self, **filters) -> list[Unit]:
        """The player's units.

        Args:
            filters: Any filters of [units][proleak.world.units], as keywords.
        """
        return units(owner=self.slot, **filters)

    def fighters(self, **filters) -> list[Unit]:
        """The player's placed fighters.

        Args:
            filters: Any filters of [units][proleak.world.units], as keywords.

        Example:
            from proleak import chat, world

            @chat.command("peewees")
            def peewees(cmd):
                me = world.me()
                if me is not None:
                    peewees = len(me.fighters(name="Peewee"))
                    top = len(me.fighters(tier=6))
                    cmd.reply(f"{peewees} Peewees, {top} tier 6")
        """
        return units(owner=self.slot, kind="fighter", **filters)

    def workers_units(self) -> list[Unit]:
        """The player's worker units."""
        return units(owner=self.slot, kind="worker")

    def _mercs(self, key, wave):
        lists = self._state()[key]
        types = lists.get(str(wave), []) if wave is not None else [t for w in sorted(lists, key=int) for t in lists[w]]
        return [u for u in (data.unit(t) for t in types) if u is not None]

    def mercenaries_sent(self, wave: int | None = None) -> list[UnitInfo]:
        """The types of the mercenaries this player sent, in one wave or in every wave.

        Args:
            wave: The wave's number. None: every wave, in order.

        Example:
            from proleak import log, on, world

            @on("wave.ended")
            def sent(ev):
                me = world.me()
                if me is not None:
                    log.info(", ".join(m.name for m in me.mercenaries_sent(ev.wave)))
        """
        return self._mercs("mercs_sent", wave)

    def mercenaries_received(self, wave: int | None = None) -> list[UnitInfo]:
        """The types of the mercenaries sent at this player, in one wave or in every wave.

        Args:
            wave: The wave's number. None: every wave, in order.

        Example:
            from proleak import on, ui, world

            @on("wave.started")
            def incoming(ev):
                me = world.me()
                mercs = me.mercenaries_received(ev.wave) if me else []
                if mercs:
                    ui.toast(", ".join(m.name for m in mercs), header="Incoming")
        """
        return self._mercs("mercs_received", wave)

    def leaked(self, wave: int | None = None) -> float:
        """Leaked percent for a wave.

        Args:
            wave: The wave's number. None: the current wave.

        Example:
            from proleak import chat, on, world

            @on("wave.ended")
            def leak(ev):
                me = world.me()
                if me is not None and me.leaked(ev.wave) > 0:
                    chat.say(f"leaked {me.leaked(ev.wave):.0f}% of wave {ev.wave}")
        """
        w = wave if wave is not None else (_header() or {}).get("wave", 0)
        return float(self._state()["leaked"].get(str(w), 0.0))

    def tab_build(self) -> list[TabFighter]:
        """The player's fighters as the scoreboard (Tab) shows them, on their build spots. For a
        player of the other team: the fighters their last fight started with, those that fell in
        it included, from the first seconds of that fight on (the game clears them as a fight
        starts and fills them as the towers turn into fighters). For your own team: the build as
        it stands. Empty before the game has started.

        Example:
            from proleak import log, on, world

            @on("phase.changed")
            def their_build(ev):
                if ev.phase == "build":
                    for p in world.enemies():
                        types = [f.unit_type for f in p.tab_build()]
                        log.info(f"{p.name}: {types}")
        """
        _runtime.require_main("world.Player.tab_build")
        with mapped():
            rows = json.loads(str(_runtime.bridge().TabBuildJson(self.slot)))
        return [TabFighter(r) for r in rows]

    def selected(self) -> list[Unit]:
        """The units this player has selected, empty for other players (the game keeps only yours).

        Example:
            from proleak import input, log, world

            @input.key("I", ctrl=True)
            def inspect(ev):
                for u in world.selected():
                    log.info(f"{u.name}: {u.hp:.0f} hp, buffs {u.buffs}")
        """
        if not self.is_me:
            return []
        return [u for u in (unit(i) for i in self._state()["selected"]) if u is not None]

    def __eq__(self, other):
        if isinstance(other, int) and not isinstance(other, bool):
            return self.slot == other               # ev.player == game.my_slot() compares slots
        return isinstance(other, Player) and other.slot == self.slot

    def __hash__(self):
        return hash(self.slot)

    def __int__(self):
        return self.slot

    __index__ = __int__

    def __repr__(self):
        return f"Player({self.slot})"


class Team:
    """A team: its players and its king."""

    def __init__(self, team_id):
        self.id: int = team_id
        """Its id."""

    def _state(self):
        w = _header() or {}
        return next((t for t in w.get("teams", []) if t["id"] == self.id), {"players": [], "king": -1})

    @property
    def players(self) -> list[Player]:
        """The team's players."""
        return [p for p in (player(s) for s in self._state()["players"]) if p is not None]

    @property
    def king(self) -> Unit | None:
        """The team's king as a [Unit][proleak.world.Unit], or None."""
        return unit(self._state()["king"])

    def leaked(self, wave: int | None = None) -> float:
        """Sum of the players' leaked percent for a wave.

        Args:
            wave: The wave's number. None: the current wave.

        Example:
            from proleak import log, on, world

            @on("wave.ended")
            def team_leak(ev):
                me = world.me()
                if me is not None and me.team is not None:
                    log.info(f"your team leaked {me.team.leaked(ev.wave):.0f}%")
        """
        return sum(p.leaked(wave) for p in self.players)

    def __eq__(self, other):
        return isinstance(other, Team) and other.id == self.id

    def __hash__(self):
        return hash(("team", self.id))

    def __repr__(self):
        return f"Team({self.id})"


def players() -> list[Player]:
    """Every playing player.

    Example:
        from proleak import chat, world

        @chat.command("eco")
        def eco(cmd):
            for p in world.players():
                workers = f"{p.workers:.1f} workers"
                cmd.reply(f"{p.name}: {p.gold} gold, {p.income} income, {workers}")
    """
    w = _header()
    return [Player(p["slot"]) for p in w["players"]] if w else []


def me() -> Player | None:
    """The [Player][proleak.world.Player] this client controls: me. None outside a game, and
    while watching as no player (a spectator).

    Example:
        from proleak import log, on, world

        @on("wave.ended")
        def report(ev):
            me = world.me()
            if me is not None:
                fighters, king = len(me.fighters()), me.team.king.hp
                log.info(f"wave {ev.wave}: {fighters} fighters, king at {king:.0f}")
    """
    return player(int(_runtime.bridge().LocalPlayer())) if _header() else None


def player(slot: int | None) -> Player | None:
    """The [Player][proleak.world.Player] in `slot`, or None while nobody plays there. A slot
    of None (a unit no player owns) is no player.

    Args:
        slot: The player's slot, 1 to 8.

    Example:
        from proleak import log, on, world

        @on("wave.ended")
        def second(ev):
            second = world.player(2)
            if second is not None:
                log.info(f"{second.name}: value {second.value}")
    """
    if slot is None or (isinstance(slot, int) and slot < 0):
        return None
    return Player(int(slot)) if _player_state(int(slot)) is not None else None


def in_game() -> bool:
    """True while a game is on: one the player plays, watches or replays.

    Example:
        from proleak import chat, world

        @chat.command("where")
        def where(cmd):
            cmd.reply(f"wave {world.wave}" if world.in_game() else "in the menus")
    """
    return _header() is not None


def allies() -> list[Player]:
    """The players of your team, you included. The list is empty outside a game.

    Example:
        from proleak import chat, world

        @chat.command("team")
        def team(cmd):
            cmd.reply(", ".join(f"{p.name} {p.value}" for p in world.allies()))
    """
    return [p for p in players() if p.is_ally]


def enemies() -> list[Player]:
    """The players of the other teams. The list is empty outside a game.

    Example:
        from proleak import chat, world

        @chat.command("them")
        def them(cmd):
            gold = [f"{p.name}: {p.gold}" for p in world.enemies()]
            cmd.reply(", ".join(gold))
    """
    return [p for p in players() if p.is_enemy]


def selected() -> list[Unit]:
    """The units you have selected. The list is empty outside a game.

    Example:
        from proleak import input, ui, world

        @input.key("H")
        def health(ev):
            for u in world.selected():
                ui.nameplate(u, f"{u.hp:.0f} / {u.max_hp:.0f}")
    """
    mine = me()
    return mine.selected() if mine is not None else []


def teams() -> list[Team]:
    """Every team.

    Example:
        from proleak import chat, world

        @chat.command("kings")
        def kings(cmd):
            for team in world.teams():
                if team.king is not None:
                    cmd.reply(f"team {team.id}: king at {team.king.hp:.0f}")
    """
    w = _header()
    return [Team(t["id"]) for t in w["teams"]] if w else []


def region(name: str) -> Area | None:
    """One of the map's named regions, as the game keeps them: `"Lane1"` to `"Lane8"`, the wave
    spawns `"Spawn1"` to `"Spawn8"`, and others the map names. None when the map has no region
    of that name, or before the game has started.

    Args:
        name: The region's name, letters and digits. Another name raises `ValueError`.

    Example:
        from proleak import assets, log, on, world

        @on("game.started")
        def open_spawn(ev):
            spawn = world.region("Spawn1")
            if spawn is not None:
                for doodad in assets.doodads(near=spawn.centre, radius=10):
                    log.info(doodad.path)
    """
    _runtime.require_main("world.region")
    with mapped():
        rect = json.loads(str(_runtime.bridge().RegionJson(str(name))))
    return None if rect is None else Area(name, rect)


def unit(unit_id: int) -> Unit | None:
    """The [Unit][proleak.world.Unit] with this id now, or None.

    Args:
        unit_id: The unit's id.

    Example:
        from proleak import chat, world

        # In the chat: !unit 41
        @chat.command("unit")
        def show(cmd):
            u = world.unit(int(cmd.args[0]))
            cmd.reply(f"{u.name}: {u.hp:.0f} hp" if u else "no such unit")
    """
    if unit_id is None or int(unit_id) < 0:
        return None
    s = _unit_state(int(unit_id))
    return Unit(s["id"], s["generation"]) if s is not None else None


def _match(value, wanted):
    return str(value).lower() == str(wanted).lower()


def units(kind: str | None = None, type: str | None = None, name: str | None = None, legion: str | None = None,  # noqa: A002
          tier: int | None = None, role: str | None = None, spell: str | None = None, buff: str | None = None,
          attack_type: str | None = None, armor_type: str | None = None, owner: Player | int | None = None,
          mine: bool | None = None, wave: bool | None = None, near: tuple[float, float, float] | None = None,
          where: Callable[[Unit], bool] | None = None) -> list[Unit]:
    """Every unit matching each filter given. A filter left None matches every unit.

    Args:
        kind: The unit's [kind][proleak.world.Unit.kind]: `fighter`, `wave_fighter`, `worker`,
            `king`, `mercenary`, `wave` or `other`.
        type: The unit type id, such as `peewee_unit_id`, ignoring case.
        name: The unit's display name or its type id, ignoring case.
        legion: Its legion's id or name, ignoring case.
        tier: Its tier, 1 to 6.
        role: The game's `inforole`, ignoring case.
        spell: The legion spell on it, by id or name.
        buff: A buff id it carries now.
        attack_type: Its attack type, such as `atk_pierce`, ignoring case.
        armor_type: Its armor type, such as `arm_fortified`, ignoring case.
        owner: The owner, as a [Player][proleak.world.Player] or a slot.
        mine: True keeps the units of [me][proleak.world.me], the player this client controls,
            False the others.
        wave: True keeps the wave's creatures only, as `kind="wave"` does.
        near: `(x, z, radius)`: keeps the units within `radius` of map point `(x, z)`.
        where: Called with each unit the other filters kept. Only the units it returns True for stay.

    Example:
        from proleak import chat, world

        @chat.command("hurt")
        def hurt(cmd):
            def hurt(u):
                return u.hp < u.max_hp / 2

            weak = world.units(kind="wave_fighter", mine=True, where=hurt)
            cmd.reply(", ".join(u.name for u in weak) or "nobody below half")
    """
    w = _world()
    if not w:
        return []
    owner_slot = owner.slot if isinstance(owner, Player) else owner
    my_slot = int(_runtime.bridge().LocalPlayer()) if mine is not None else None
    legion_ids = None
    if legion is not None:
        found = data.legion(legion)
        legion_ids = {str(legion).lower(), found.id.lower(), found.name.lower()} if found else {str(legion).lower()}
    spell_info = data.spell(spell) if spell is not None else None
    out = []
    for s in w["units"]:
        u = Unit(s["id"], s["generation"])
        if owner_slot is not None and s["owner"] != owner_slot:
            continue
        if mine is not None and (s["owner"] == my_slot) != mine:
            continue
        if kind is not None and u.kind != kind:
            continue
        if wave and s["class"] != "ai_creature":
            continue
        if type is not None and not _match(s["type"], type):
            continue
        if buff is not None and buff not in s["buffs"]:
            continue
        if near is not None and math.hypot(s["x"] - near[0], s["z"] - near[1]) > near[2]:
            continue
        if name is not None and not (_match(u.name, name) or _match(s["type"], name)):
            continue
        if legion_ids is not None and str(u._info("legion", "")).lower() not in legion_ids:
            continue
        if tier is not None and u.tier != tier:
            continue
        if role is not None and not _match(u.role, role):
            continue
        if attack_type is not None and not _match(u.attack_type, attack_type):
            continue
        if armor_type is not None and not _match(u.armor_type, armor_type):
            continue
        if spell is not None and (spell_info is None or s.get("spell") != spell_info.id):
            continue
        if where is not None and not where(u):
            continue
        out.append(u)
    return out


def _ids(units):
    return json.dumps([int(getattr(u, "id", u)) for u in units])


def select(*units: Unit | int, add: bool = False) -> list[Unit]:
    """Select units for the player, as clicking them does: their selection rings, the unit panel
    and the game's own selection keys follow. Returns those now selected.

    The selection is replaced unless `add` is True. A unit the game would not let the player select
    (a hidden or dead one, or one it marks unselectable) is left out, and with none left the
    selection stays as it is. Fighters, workers, kings, mercenaries and the wave's creatures can all
    be selected, the other players' too. Selecting changes only what this computer shows, so it
    works on every server. The game tells its server which unit the panel shows, as for a click.

    Args:
        *units: The units, as [Unit][proleak.world.Unit] objects or ids.
        add: Adds to the selection in place of replacing it.

    Example:
        from proleak import input, world

        @input.key("F2")
        def my_fighters(ev):
            world.select(*world.units(kind="fighter", mine=True))
    """
    _runtime.require_main("world.select")
    with mapped():
        picked = json.loads(str(_runtime.bridge().SelectJson(_ids(units), bool(add))))
    return [u for u in (unit(i) for i in picked) if u is not None]


def stand_in(fighter: TabFighter | int) -> StandIn | None:
    """Stands on this client the placed fighter that a fighter of the other team fought for in the
    last fight, until the next fight begins. The fog keeps the other team's placed fighters from
    the client through the build phase. The stand-in is the placed fighter as the server sent its
    fighter when that fight began (its type, values and abilities), on its build spot. The game
    holds it as one of its units: hovering it, selecting it, its unit panel and its tooltips act as
    for a unit of the other team seen in a fight. Only this computer sees it, and the client sends
    the server nothing that names it (selecting it, ordering an attack on it). A stand-in takes no
    orders.

    Args:
        fighter: A [TabFighter][proleak.world.TabFighter] of a player of the other team, or the id
            of the fighter.

    Returns:
        The [StandIn][proleak.world.StandIn], or None in a fight, in a replay, for a fighter that
        did not fight for the other team in the last fight, or when the client shows the placed
        fighter itself.

    Example:
        from proleak import game, world

        @game.on_build_phase
        def last_build():
            for p in world.enemies():
                for f in p.tab_build():
                    world.stand_in(f)
    """
    _runtime.require_main("world.stand_in")
    fighter_id = fighter.unit_id if isinstance(fighter, TabFighter) else int(fighter)
    with mapped():
        token, placed = (int(v) for v in _runtime.bridge().StandIn(_runtime.owner_of(), fighter_id))
    return None if token == 0 else StandIn(token, placed)


def deselect(*units: Unit | int) -> None:
    """Take units out of the player's selection, or with none given clear the selection.

    Args:
        *units: The units, as [Unit][proleak.world.Unit] objects or ids.

    Example:
        from proleak import input, world

        @input.key("F3")
        def drop_workers(ev):
            world.deselect(*world.units(kind="worker"))
    """
    _runtime.require_main("world.deselect")
    with mapped():
        _runtime.bridge().Deselect(_ids(units) if units else None)


def __getattr__(name):
    if name == "wave":
        return (_header() or {}).get("wave", 0)
    if name == "phase":
        return (_header() or {}).get("phase", "none")
    if name == "wave_info":
        w = (_header() or {}).get("wave", 0)
        return data.wave(w) if w else None
    raise AttributeError(name)
