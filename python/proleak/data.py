"""The game's data: units, legions, waves, mercenaries, legion spells, masterminds, king upgrades.

Values come from the game's own data tables, so they follow balance patches. Records are cached
for the session. Before the game has loaded its tables (early in the main menu) lookups return
None or empty lists.
"""
import json

from . import _runtime

_modules = {}           # module -> {entity id: raw fields}

_CLASSES = {"ai_fighter": "fighter", "ai_attacker": "mercenary", "ai_creature": "creature",
            "ai_worker": "worker", "ai_king": "king"}
_KING_UPGRADES = (("attack", "king_attack_research_id"), ("regen", "king_regen_research_id"),
                  ("spell", "king_spell_research_id"))


def _clear():
    """Forget cached records (tests)."""
    _modules.clear()


def _module(module):
    """Every record of `module`, read in one call and kept for the session."""
    if module not in _modules:
        records = json.loads(str(_runtime.bridge().DataModuleJson(module)))
        if not records:
            return {}               # not loaded yet: ask again next time
        _modules[module] = records
    return _modules[module]


def _warm():
    """Read the modules plugins use most, so their first lookup costs nothing."""
    for module in ("units", "legions", "waves", "powerups", "masterminds", "researches"):
        _module(module)


def _raw(module, entity):
    return _module(module).get(entity)


def _list(module):
    return sorted(_module(module))


def _int(value, default=0):
    try:
        return int(float(value))
    except (TypeError, ValueError):
        return default


def _strs(value):
    if value is None or value == "":
        return []
    return list(value) if isinstance(value, list) else [str(value)]


def _matches(value, wanted):
    return wanted is None or str(value).lower() == str(wanted).lower()


class UnitInfo:
    """A unit type: a fighter, a mercenary, a wave unit, a worker or a king.

    Example:
        from proleak import data

        peewee = data.unit("peewee_unit_id")
        upgrades = [u.name for u in peewee.evolves_to]
    """

    def __init__(self, unit_id, raw):
        self.id = unit_id
        self.name = raw.get("name", unit_id)
        self.legion = raw.get("legion", "")
        self.tier = _int(raw.get("infotier"))
        self.role = raw.get("inforole", "")
        self.unit_class = _CLASSES.get(raw.get("unitclass", ""), "other")
        self.gold_cost = _int(raw.get("goldcost"))
        self.mythium_cost = _int(raw.get("mythiumcost"))
        self.food_cost = _int(raw.get("foodcost"))
        self.value = _int(raw.get("totalvalue"))
        self.income = _int(raw.get("incomebonus"))
        self.attack_type = raw.get("attacktype", "")
        self.armor_type = raw.get("armortype", "")
        self.abilities = _strs(raw.get("abilities"))
        self._to = _strs(raw.get("upgradesto"))
        self._from = _strs(raw.get("upgradesfrom"))

    @property
    def evolves_to(self):
        """The units this one upgrades into (a branch has several)."""
        return [u for u in (unit(i) for i in self._to) if u is not None]

    @property
    def evolves_from(self):
        """The units that upgrade into this one."""
        return [u for u in (unit(i) for i in self._from) if u is not None]

    def __repr__(self):
        return f"UnitInfo({self.id!r}, {self.name!r})"


class LegionInfo:
    """A legion (Element, Grove, ... Mastermind)."""

    def __init__(self, legion_id, raw):
        self.id = legion_id
        self.name = raw.get("name", legion_id)
        self.playable = raw.get("playable", "") == "playable_yes"

    def fighters(self):
        """Every fighter of this legion, base units and upgrades."""
        return units(kind="fighter", legion=self.id)

    def __repr__(self):
        return f"LegionInfo({self.id!r}, {self.name!r})"


class WaveInfo:
    """One of the waves: its number, name, unit type and count."""

    def __init__(self, raw):
        self.number = _int(raw.get("levelnum"))
        self.name = raw.get("name", "")
        self.unit = unit(raw.get("unit", ""))
        self.count = _int(raw.get("amount"))
        self.recommended_value = _int(raw.get("recommendedvalue"))

    def __repr__(self):
        return f"WaveInfo({self.number}, {self.name!r})"


class SpellInfo:
    """Whether it is put on one fighter."""

    def __init__(self, spell_id, raw):
        self.id = spell_id
        self.name = raw.get("name", spell_id)
        self.description = raw.get("description", "")
        self.category = raw.get("powerupcategory", "")
        self.ability = raw.get("powerupfighterability", "") or ""
        self.targets_fighter = bool(self.ability)

    def __repr__(self):
        return f"SpellInfo({self.id!r}, {self.name!r})"


class MastermindInfo:
    """A Mastermind playstyle (Lock-In, Greed, Redraw, ...)."""

    def __init__(self, mastermind_id, raw):
        self.id = mastermind_id
        self.name = raw.get("name", mastermind_id)
        self.description = raw.get("description", "")

    def __repr__(self):
        return f"MastermindInfo({self.id!r}, {self.name!r})"


class KingUpgradeInfo:
    """One of the three king upgrades: `attack`, `regen` or `spell`."""

    def __init__(self, short_id, research_id, raw):
        self.id = short_id
        self.research = research_id
        self.name = raw.get("name", short_id)

    def __repr__(self):
        return f"KingUpgradeInfo({self.id!r})"


def _find(module, key, make):
    """By id, or by name (case-insensitive)."""
    raw = _raw(module, key)
    if raw is not None:
        return make(key, raw)
    for entity in _list(module):
        raw = _raw(module, entity)
        if raw is not None and str(raw.get("name", "")).lower() == str(key).lower():
            return make(entity, raw)
    return None


def unit(unit_type):
    """The [UnitInfo][proleak.data.UnitInfo] of `unit_type`, or None.

    Args:
        unit_type: The unit type id, such as `peewee_unit_id`.

    Example:
        from proleak import data, log, on

        @on("unit.built")
        def cost(ev):
            # ev.info gives the same.
            info = data.unit(ev.type)
            log.info(f"{info.name}: {info.gold_cost} gold, tier {info.tier}")
    """
    raw = _raw("units", unit_type) if unit_type else None
    return UnitInfo(unit_type, raw) if raw is not None else None


def units(kind=None, name=None, legion=None, tier=None, role=None, attack_type=None, armor_type=None, where=None):
    """Every unit type that matches each filter given; a filter left None matches every unit type.

    Args:
        kind: Its `unit_class`: `"fighter"`, `"mercenary"`, `"wave"`, `"worker"`, `"king"` or `"other"`.
        name: A unit's name or id, ignoring case.
        legion: A legion's id or name, ignoring case.
        tier: The tier, 1 to 6.
        role: The game's `inforole`, ignoring case.
        attack_type: The attack type, such as `atk_pierce`, ignoring case.
        armor_type: The armor type, such as `arm_fortified`, ignoring case.
        where: Called with each unit type the other filters kept; keeps those it returns True for.

    Example:
        from proleak import data

        tanks = data.units(kind="fighter", armor_type="arm_fortified", tier=1)
        cheap = data.units(kind="fighter", where=lambda u: 0 < u.gold_cost <= 50)
    """
    legion_id = None
    if legion is not None:
        found = _find("legions", legion, LegionInfo)
        legion_id = found.id if found is not None else legion
    out = []
    for entity in _list("units"):
        info = unit(entity)
        if info is None:
            continue
        if kind is not None and info.unit_class != kind:
            continue
        if name is not None and not (_matches(info.name, name) or _matches(info.id, name)):
            continue
        if legion_id is not None and not _matches(info.legion, legion_id):
            continue
        if tier is not None and info.tier != tier:
            continue
        if not (_matches(info.role, role) and _matches(info.attack_type, attack_type) and _matches(info.armor_type, armor_type)):
            continue
        if where is not None and not where(info):
            continue
        out.append(info)
    return out


def legion(legion_id):
    """A [LegionInfo][proleak.data.LegionInfo] by id or name, or None.

    Args:
        legion_id: The legion's id (`element_legion_id`) or its name, which ignores case.

    Example:
        from proleak import data

        element = data.legion("Element")
        tier_one = [u.name for u in element.fighters() if u.tier == 1]
    """
    return _find("legions", legion_id, LegionInfo)


def legions():
    """Every legion."""
    return [LegionInfo(i, _raw("legions", i)) for i in _list("legions") if _raw("legions", i) is not None]


def waves():
    """Every wave, by number (the tables' template row, level 0, is left out).

    Example:
        from proleak import data, log, world

        for w in data.waves()[world.wave:world.wave + 3]:
            log.info(f"{w.number}: {w.name}, {w.count} x {w.unit.name}")
    """
    found = [WaveInfo(_raw("waves", i)) for i in _list("waves") if _raw("waves", i) is not None]
    return sorted((w for w in found if w.number >= 1), key=lambda w: w.number)


def wave(number):
    """The [WaveInfo][proleak.data.WaveInfo] of wave `number`, or None.

    Args:
        number: The wave's number, from 1.

    Example:
        from proleak import data, on, ui

        @on("wave.ended")
        def next_up(ev):
            upcoming = data.wave(ev.wave + 1)
            if upcoming is not None:
                value = upcoming.recommended_value
                ui.toast(f"Next: {upcoming.name}, value {value}")
    """
    return next((w for w in waves() if w.number == int(number)), None)


def mercenaries():
    """Every mercenary a player can send, cheapest first.

    Example:
        from proleak import chat, data, world

        @chat.command("mercs")
        def mercs(cmd):
            you = world.player()
            if you is not None:
                mercs = data.mercenaries()
                cheap = [m.name for m in mercs if m.mythium_cost <= you.mythium]
                cmd.reply(", ".join(cheap))
    """
    return sorted((u for u in units(kind="mercenary") if u.mythium_cost > 0), key=lambda u: (u.mythium_cost, u.name))


def spell(spell_id):
    """A [SpellInfo][proleak.data.SpellInfo] by id or name, or None.

    Args:
        spell_id: The legion spell's id or its name, which ignores case.

    Example:
        from proleak import chat, data

        # In the chat: !spell <name>
        @chat.command("spell")
        def spell(cmd):
            info = data.spell(cmd.raw)
            cmd.reply(info.description if info else "no such spell")
    """
    return _find("powerups", spell_id, SpellInfo)


def spells():
    """Every legion spell.

    Example:
        from proleak import data

        on_a_fighter = [s.name for s in data.spells() if s.targets_fighter]
    """
    return [SpellInfo(i, _raw("powerups", i)) for i in _list("powerups") if _raw("powerups", i) is not None]


def mastermind(mastermind_id):
    """A [MastermindInfo][proleak.data.MastermindInfo] by id or name, or None.

    Args:
        mastermind_id: The mastermind's id or its name, which ignores case.

    Example:
        from proleak import chat, data

        # In the chat: !mm <name>
        @chat.command("mm")
        def mastermind(cmd):
            info = data.mastermind(cmd.raw)
            cmd.reply(info.description if info else "no such playstyle")
    """
    return _find("masterminds", mastermind_id, MastermindInfo)


def masterminds():
    """Every Mastermind playstyle."""
    return [MastermindInfo(i, _raw("masterminds", i)) for i in _list("masterminds") if _raw("masterminds", i) is not None]


def king_upgrades():
    """The three king upgrades.

    Example:
        from proleak import data

        research = {k.id: k.research for k in data.king_upgrades()}
        # {"attack": "king_attack_research_id", "regen": ..., "spell": ...}
    """
    out = []
    for short_id, research in _KING_UPGRADES:
        raw = _raw("researches", research)
        out.append(KingUpgradeInfo(short_id, research, raw or {}))
    return out
