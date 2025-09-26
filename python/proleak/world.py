"""The game world as live objects: players, teams, units and areas. Read-only. Main thread only.

Values are read once per frame and cached (and read again when a unit appears or dies within the
frame), so loops over many units cost one read. A [Unit][proleak.world.Unit] handle follows one
unit: once that unit dies or a new unit takes its id, reading it raises
[UnitGone][proleak.errors.UnitGone].
"""
import json
import math

from . import _runtime, data
from .errors import UnitGone

_cache = {"stamp": None, "world": None, "units": {}, "players": {}}

_KINDS = {"ai_fighter": "fighter", "ai_attacker": "mercenary", "ai_creature": "creature",
          "ai_worker": "worker", "ai_king": "king"}


def _clear():
    """Forget the cached frame (tests)."""
    _cache.update(stamp=None, world=None, units={}, players={})


def _world():
    """This frame's world without its units (the wave, the phase, the players and teams), or None
    outside a game."""
    _runtime.require_main("world")
    stamp = _runtime.bridge().WorldStamp()
    if _cache["stamp"] != stamp:
        raw = json.loads(str(_runtime.bridge().WorldJson()))
        _cache.update(stamp=stamp, world=raw,
                      units={u["id"]: u for u in (raw or {}).get("units", [])},
                      players={p["slot"]: p for p in (raw or {}).get("players", [])})
    return _cache["world"]


def _unit_state(unit_id):
    _world()
    return _cache["units"].get(unit_id)


def _player_state(slot):
    _world()
    return _cache["players"].get(slot)


class Area:
    """A rectangle of the map, such as a player's lane.

    Example:
        from proleak import chat, world

        @chat.command("left")
        def left(cmd):
            you = world.player()
            if you is not None:
                count = len(you.lane.units(kind="wave"))
                cmd.reply(f"{count} wave units on your lane")
    """

    def __init__(self, name, rect, owner=None):
        self.name = name
        self.owner = owner
        self._rect = rect

    def contains(self, x, z):
        """True when map point `(x, z)` is inside.

        Args:
            x: The map point's x.
            z: The map point's z.

        Example:
            from proleak import on, ui, world

            @on("ping.received")
            def pinged(ev):
                you = world.player()
                if you is not None and you.lane.contains(ev.x, ev.z):
                    ui.toast(f"{ev.player.name} pinged your lane")
        """
        if len(self._rect) != 4:
            return False
        x0, z0, x1, z1 = self._rect
        return min(x0, x1) <= x <= max(x0, x1) and min(z0, z1) <= z <= max(z0, z1)

    def units(self, **filters):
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
        self.id = unit_id
        self._generation = generation

    def _state(self):
        s = _unit_state(self.id)
        if s is None or s["generation"] != self._generation:
            raise UnitGone(f"unit {self.id} is gone")
        return s

    @property
    def valid(self):
        """False once the unit died or a new unit took its id."""
        s = _unit_state(self.id)
        return s is not None and s["generation"] == self._generation

    @property
    def type(self):
        """The unit type id, for example `peewee_unit_id`."""
        return self._state()["type"]

    @property
    def kind(self):
        """`fighter`, `wave_fighter`, `worker`, `king`, `mercenary`, `wave` or `other`."""
        s = self._state()
        kind = _KINDS.get(s["class"], "other")
        return "wave_fighter" if kind == "fighter" and s["tower"] >= 0 else kind

    @property
    def info(self):
        """The [UnitInfo][proleak.data.UnitInfo] of the unit's type."""
        return data.unit(self.type)

    def _info(self, name, default=None):
        info = self.info
        return getattr(info, name) if info is not None else default

    @property
    def name(self):
        """Display name, for example `Peewee`."""
        return self._info("name", self.type)

    @property
    def legion(self):
        """Legion name, for example `Element` (empty for units without one)."""
        legion_id = self._info("legion", "")
        found = data.legion(legion_id) if legion_id else None
        return found.name if found is not None else legion_id

    @property
    def tier(self):
        """Fighter tier."""
        return self._info("tier", 0)

    @property
    def role(self):
        """Fighter role, for example `tank` or `dps`."""
        return self._info("role", "")

    @property
    def attack_type(self):
        """Attack type, for example `Magic`."""
        return self._info("attack_type", "")

    @property
    def armor_type(self):
        """Armor type, for example `Swift`."""
        return self._info("armor_type", "")

    @property
    def evolves_to(self):
        """The unit types this unit can upgrade into."""
        return self._info("evolves_to", [])

    @property
    def owner(self):
        """The owning [Player][proleak.world.Player], or None for units no player owns (wave units, kings)."""
        return player(self._state()["owner"])

    @property
    def hp(self):
        """Health now."""
        return self._state()["hp"]

    @property
    def max_hp(self):
        """Maximum health."""
        return self._state()["max_hp"]

    @property
    def mana(self):
        """Mana now."""
        return self._state()["mana"]

    @property
    def max_mana(self):
        """Maximum mana."""
        return self._state()["max_mana"]

    @property
    def x(self):
        """Map x position."""
        return self._state()["x"]

    @property
    def z(self):
        """Map z position."""
        return self._state()["z"]

    @property
    def alive(self):
        """True while the unit is alive."""
        return self._state()["alive"]

    @property
    def hidden(self):
        """True for a placed fighter the game hides while its wave fighter fights."""
        return bool(self._state().get("hidden", False))

    @property
    def upgrades(self):
        """Upgrade ids bought for this unit."""
        return list(self._state()["upgrades"])

    @property
    def researches(self):
        """Research ids that apply to this unit."""
        return list(self._state()["researches"])

    @property
    def abilities(self):
        """Extra abilities on the unit, such as the one a legion spell grants."""
        return list(self._state()["abilities"])

    @property
    def buffs(self):
        """`{buff_type: stacks}` on the unit now."""
        return dict(self._state()["buffs"])

    @property
    def spell(self):
        """The [SpellInfo][proleak.data.SpellInfo] of the legion spell placed on this fighter, or None."""
        abilities = set(self._state()["abilities"])
        if not abilities:
            return None
        return next((s for s in data.spells() if s.ability and s.ability in abilities), None)

    @property
    def target(self):
        """The unit this one attacks, or None."""
        return unit(self._state()["target"])

    @property
    def targeted_by(self):
        """The units attacking this one."""
        return [u for u in (unit(i) for i in self._state()["targeted_by"]) if u is not None]

    @property
    def tower(self):
        """For a wave fighter, the placed fighter it fights for; else None."""
        return unit(self._state()["tower"])

    @property
    def fighter(self):
        """For a placed fighter, the unit that fights for it during a wave; else None."""
        return unit(self._state()["fighter"])

    @property
    def area(self):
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
        self.slot = slot

    def _state(self):
        s = _player_state(self.slot)
        if s is None:
            raise UnitGone(f"player {self.slot} left the game")
        return s

    @property
    def name(self):
        """Display name."""
        return self._state()["name"]

    @property
    def is_me(self):
        """True for the player this client controls."""
        return self.slot == int(_runtime.bridge().LocalPlayer())

    @property
    def team(self):
        """The player's [Team][proleak.world.Team]."""
        tid = self._state()["team"]
        return next((t for t in teams() if t.id == tid), None)

    @property
    def teammates(self):
        """The other players of the team."""
        team = self.team
        return [p for p in team.players if p.slot != self.slot] if team else []

    @property
    def attacking(self):
        """The player this one sends to."""
        return player(self._state()["attacking"])

    @property
    def defending(self):
        """The player sending to this one."""
        return player(self._state()["defending"])

    @property
    def gold(self):
        """Gold now."""
        return self._state()["gold"]

    @property
    def mythium(self):
        """Mythium now."""
        return self._state()["mythium"]

    @property
    def income(self):
        """Income."""
        return self._state()["income"]

    @property
    def workers(self):
        """Worker count (fractional while one trains)."""
        return self._state()["workers"]

    @property
    def food(self):
        """Food used."""
        return self._state()["food"]

    @property
    def food_cap(self):
        """Food available."""
        return self._state()["food_cap"]

    @property
    def value(self):
        """Fighter value."""
        return self._state()["value"]

    @property
    def connected(self):
        """True while connected."""
        return self._state()["connected"]

    @property
    def afk(self):
        """True when marked away from keyboard."""
        return self._state()["afk"]

    @property
    def legion(self):
        """The [LegionInfo][proleak.data.LegionInfo] of the chosen legion, or None."""
        legion_id = self._state()["legion"]
        return data.legion(legion_id) if legion_id else None

    @property
    def mastermind(self):
        """The [MastermindInfo][proleak.data.MastermindInfo] of the playstyle, or None."""
        mm = self._state()["mastermind"]
        return data.mastermind(mm) if mm else None

    @property
    def spell(self):
        """The [SpellInfo][proleak.data.SpellInfo] of the chosen legion spell, or None."""
        sp = self._state()["spell"]
        return data.spell(sp) if sp else None

    @property
    def rolls(self):
        """The fighters this player can build (a Mastermind roll)."""
        return [u for u in (data.unit(t) for t in self._state()["rolls"]) if u is not None]

    @property
    def king_upgrades(self):
        """`{"attack": n, "regen": n, "spell": n}` levels bought."""
        return dict(self._state()["king_upgrades"])

    @property
    def lane(self):
        """The player's lane as an [Area][proleak.world.Area]."""
        return Area(f"lane {self.slot}", self._state()["lane"], self)

    def units(self, **filters):
        """The player's units.

        Args:
            filters: Any filters of [units][proleak.world.units], as keywords.
        """
        return units(owner=self.slot, **filters)

    def fighters(self, **filters):
        """The player's placed fighters.

        Args:
            filters: Any filters of [units][proleak.world.units], as keywords.

        Example:
            from proleak import chat, world

            @chat.command("peewees")
            def peewees(cmd):
                you = world.player()
                if you is not None:
                    peewees = len(you.fighters(name="Peewee"))
                    top = len(you.fighters(tier=6))
                    cmd.reply(f"{peewees} Peewees, {top} tier 6")
        """
        return units(owner=self.slot, kind="fighter", **filters)

    def workers_units(self):
        """The player's worker units."""
        return units(owner=self.slot, kind="worker")

    def _mercs(self, key, wave):
        lists = self._state()[key]
        types = lists.get(str(wave), []) if wave is not None else [t for w in sorted(lists, key=int) for t in lists[w]]
        return [u for u in (data.unit(t) for t in types) if u is not None]

    def mercenaries_sent(self, wave=None):
        """The types of the mercenaries this player sent, in one wave or in every wave.

        Args:
            wave: The wave's number. None: every wave, in order.

        Example:
            from proleak import log, on, world

            @on("wave.ended")
            def sent(ev):
                you = world.player()
                if you is not None:
                    log.info(", ".join(m.name for m in you.mercenaries_sent(ev.wave)))
        """
        return self._mercs("mercs_sent", wave)

    def mercenaries_received(self, wave=None):
        """The types of the mercenaries sent at this player, in one wave or in every wave.

        Args:
            wave: The wave's number. None: every wave, in order.

        Example:
            from proleak import on, ui, world

            @on("wave.started")
            def incoming(ev):
                you = world.player()
                mercs = you.mercenaries_received(ev.wave) if you else []
                if mercs:
                    ui.toast(", ".join(m.name for m in mercs), header="Incoming")
        """
        return self._mercs("mercs_received", wave)

    def leaked(self, wave=None):
        """Leaked percent for a wave.

        Args:
            wave: The wave's number. None: the current wave.

        Example:
            from proleak import chat, on, world

            @on("wave.ended")
            def leak(ev):
                you = world.player()
                if you is not None and you.leaked(ev.wave) > 0:
                    chat.say(f"leaked {you.leaked(ev.wave):.0f}% of wave {ev.wave}")
        """
        w = wave if wave is not None else (_world() or {}).get("wave", 0)
        return float(self._state()["leaked"].get(str(w), 0.0))

    def selected(self):
        """The units this player has selected; empty for other players (the game keeps only yours).

        Example:
            from proleak import input, log, world

            @input.key("I", ctrl=True)
            def inspect(ev):
                you = world.player()
                for u in you.selected() if you else []:
                    log.info(f"{u.name}: {u.hp:.0f} hp, buffs {u.buffs}")
        """
        if not self.is_me:
            return []
        return [u for u in (unit(i) for i in self._state()["selected"]) if u is not None]

    def __eq__(self, other):
        if isinstance(other, int) and not isinstance(other, bool):
            return self.slot == other               # ev.player == game.local_player() compares slots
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
        self.id = team_id

    def _state(self):
        w = _world() or {}
        return next((t for t in w.get("teams", []) if t["id"] == self.id), {"players": [], "king": -1})

    @property
    def players(self):
        """The team's players."""
        return [p for p in (player(s) for s in self._state()["players"]) if p is not None]

    @property
    def king(self):
        """The team's king as a [Unit][proleak.world.Unit], or None."""
        return unit(self._state()["king"])

    def leaked(self, wave=None):
        """Sum of the players' leaked percent for a wave.

        Args:
            wave: The wave's number. None: the current wave.

        Example:
            from proleak import log, on, world

            @on("wave.ended")
            def team_leak(ev):
                you = world.player()
                if you is not None and you.team is not None:
                    log.info(f"your team leaked {you.team.leaked(ev.wave):.0f}%")
        """
        return sum(p.leaked(wave) for p in self.players)

    def __eq__(self, other):
        return isinstance(other, Team) and other.id == self.id

    def __hash__(self):
        return hash(("team", self.id))

    def __repr__(self):
        return f"Team({self.id})"


def me():
    """The [Player][proleak.world.Player] this client controls, or None outside a game."""
    return player(int(_runtime.bridge().LocalPlayer())) if _world() else None


def players():
    """Every playing player.

    Example:
        from proleak import chat, world

        @chat.command("eco")
        def eco(cmd):
            for p in world.players():
                workers = f"{p.workers:.1f} workers"
                cmd.reply(f"{p.name}: {p.gold} gold, {p.income} income, {workers}")
    """
    w = _world()
    return [Player(p["slot"]) for p in w["players"]] if w else []


def player(slot):
    """The [Player][proleak.world.Player] in `slot`, or None.

    Called with no slot, it gives the player this client controls (None outside a game).

    Args:
        slot: The player's slot, 1 to 8. Left out: the player this client controls.

    Example:
        from proleak import log, on, world

        @on("wave.ended")
        def report(ev):
            # The player this client controls.
            you = world.player()
            if you is not None:
                fighters, king = len(you.fighters()), you.team.king.hp
                log.info(f"wave {ev.wave}: {fighters} fighters, king at {king:.0f}")
            # None while nobody plays slot 2.
            second = world.player(2)
            if second is not None:
                log.info(f"{second.name}: value {second.value}")
    """
    if slot is None or (isinstance(slot, int) and slot < 0):
        return None
    return Player(int(slot)) if _player_state(int(slot)) is not None else None


def teams():
    """Every team."""
    w = _world()
    return [Team(t["id"]) for t in w["teams"]] if w else []


def unit(unit_id):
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


def units(kind=None, type=None, name=None, legion=None, tier=None, role=None, spell=None, buff=None,  # noqa: A002
          attack_type=None, armor_type=None, owner=None, wave=None, near=None, where=None):
    """Every unit matching each filter given; a filter left None matches every unit.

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
        wave: True keeps the wave's creatures only, as `kind="wave"` does.
        near: `(x, z, radius)`: keeps the units within `radius` of map point `(x, z)`.
        where: Called with each unit the other filters kept; keeps those it returns True for.

    Example:
        from proleak import chat, world

        @chat.command("hurt")
        def hurt(cmd):
            def hurt(u):
                return u.hp < u.max_hp / 2

            you = world.player()
            weak = world.units(kind="wave_fighter", owner=you, where=hurt)
            cmd.reply(", ".join(u.name for u in weak) or "nobody below half")
    """
    w = _world()
    if not w:
        return []
    owner_slot = owner.slot if isinstance(owner, Player) else owner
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
        if spell is not None and (spell_info is None or spell_info.ability not in s["abilities"]):
            continue
        if where is not None and not where(u):
            continue
        out.append(u)
    return out


def __getattr__(name):
    if name == "wave":
        return (_world() or {}).get("wave", 0)
    if name == "phase":
        return (_world() or {}).get("phase", "none")
    if name == "wave_info":
        w = (_world() or {}).get("wave", 0)
        return data.wave(w) if w else None
    raise AttributeError(name)
