"""The game's data: units, legions, waves, mercenaries, legion spells, masterminds, king upgrades, emotes.

The [game ids](../game-ids.md) page lists every id these functions take. Values come from the
game's own data tables, so they follow balance patches. Records are cached
for the session. Before the game has loaded its tables (early in the main menu) lookups return
None or empty lists.
"""
from __future__ import annotations

import json
from collections.abc import Callable

from . import _runtime

_modules = {}           # module -> {entity id: raw fields}

_CLASSES = {"ai_fighter": "fighter", "ai_attacker": "mercenary", "ai_creature": "wave",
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
    for module in ("units", "legions", "waves", "powerups", "masterminds", "researches", "abilities", "buffs"):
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


def _float(value, default=0.0):
    try:
        return float(value)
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
        self.id: str = unit_id
        """Its id, such as `peewee_unit_id`."""
        self.name: str = raw.get("name", unit_id)
        """Its name in the game, such as `Peewee`."""
        self.icon: str = raw.get("iconpath", "") or ""
        """Its icon under the HUD's images, such as `Icons/Peewee.png`; empty for none."""
        self.legion: str = raw.get("legion", "")
        """Its legion's id; empty for a unit of no legion."""
        self.tier: int = _int(raw.get("infotier"))
        """Its tier, 1 to 6; 0 for a unit with none."""
        self.role: str = raw.get("inforole", "")
        """The game's `inforole` field; empty when the game sets none."""
        self.unit_class: str = _CLASSES.get(raw.get("unitclass", ""), "other")
        """`"fighter"`, `"mercenary"`, `"wave"`, `"worker"`, `"king"` or `"other"`."""
        self.gold_cost: int = _int(raw.get("goldcost"))
        """Gold to build or upgrade into it."""
        self.mythium_cost: int = _int(raw.get("mythiumcost"))
        """Mythium to send it (a mercenary)."""
        self.food_cost: int = _int(raw.get("foodcost"))
        """Food it takes."""
        self.value: int = _int(raw.get("totalvalue"))
        """Its value with the upgrades that lead to it."""
        self.income: int = _int(raw.get("incomebonus"))
        """Income it gives when sent (a mercenary)."""
        self.attack_type: str = raw.get("attacktype", "")
        """Its attack type, such as `atk_pierce`."""
        self.armor_type: str = raw.get("armortype", "")
        """Its armor type, such as `arm_fortified`."""
        self.skin_type: str = raw.get("skintype", "")
        """What the game says its body is made of, such as `skin_flesh` or `skin_metal`; empty for none."""
        self.move_type: str = raw.get("movetype", "")
        """How it moves: `move_foot`, `move_hover` (floats just over the ground, though its flags still
        make it a ground unit), `move_fly` or `move_none`; empty for none."""
        self.selection_scale: str = raw.get("selectionscale", "")
        """The size of its selection circle: `size_tiny`, `size_small`, `size_medium`, `size_large` or
        `size_building`; empty for none."""
        self.abilities: list[str] = _strs(raw.get("abilities"))
        """The ids of its abilities."""
        self._to = _strs(raw.get("upgradesto"))
        self._from = _strs(raw.get("upgradesfrom"))

    @property
    def evolves_to(self) -> list[UnitInfo]:
        """The units this one upgrades into (a branch has several)."""
        return [u for u in (unit(i) for i in self._to) if u is not None]

    @property
    def evolves_from(self) -> list[UnitInfo]:
        """The units that upgrade into this one."""
        return [u for u in (unit(i) for i in self._from) if u is not None]

    def __repr__(self):
        return f"UnitInfo({self.id!r}, {self.name!r})"


class LegionInfo:
    """A legion (Element, Grove, ... Mastermind)."""

    def __init__(self, legion_id, raw):
        self.id: str = legion_id
        """Its id, such as `element_legion_id`."""
        self.name: str = raw.get("name", legion_id)
        """Its name in the game."""
        self.playable: bool = raw.get("playable", "") == "playable_yes"
        """Whether a player can pick it."""

    def fighters(self) -> list[UnitInfo]:
        """Every fighter of this legion, base units and upgrades."""
        return units(kind="fighter", legion=self.id)

    def __repr__(self):
        return f"LegionInfo({self.id!r}, {self.name!r})"


class WaveInfo:
    """One of the waves: its number, name, unit type and count."""

    def __init__(self, raw):
        self.number: int = _int(raw.get("levelnum"))
        """Its number, from 1."""
        self.name: str = raw.get("name", "")
        """Its name in the game, such as `Crabs`."""
        self.unit: UnitInfo | None = unit(raw.get("unit", ""))
        """The unit type it sends."""
        self.count: int = _int(raw.get("amount"))
        """How many units it sends a lane."""
        self.recommended_value: int = _int(raw.get("recommendedvalue"))
        """The value the game recommends a player hold for it."""
        self.bounty: int = _int(raw.get("totalreward"))
        """The gold its units are worth to a lane that kills them all."""
        self.leak_opponent_share: float = _float(raw.get("goldbountyleakhgpercent"))
        """The share of a leaked unit's bounty that goes to the other team, 0 to 1."""
        self.leak_leaker_share: float = _float(raw.get("goldbountyleakleakerpercent"))
        """The share of a leaked unit's bounty that the leaking player keeps, 0 to 1."""

    def __repr__(self):
        return f"WaveInfo({self.number}, {self.name!r})"


class SpellInfo:
    """A legion spell, offered at wave 11."""

    def __init__(self, spell_id, raw):
        self.id: str = spell_id
        """Its id."""
        self.name: str = raw.get("name", spell_id)
        """Its name in the game."""
        self.description: str = raw.get("description", "")
        """Its text in the game."""
        self.category: str = raw.get("powerupcategory", "")
        """Its category in the game's spell picker."""
        self.ability: str = raw.get("powerupfighterability", "") or ""
        """The ability it puts on a fighter; empty for a spell put on none."""
        self.targets_fighter: bool = bool(self.ability)
        """Whether it is put on one fighter."""
        self.income: int = _int(raw.get("powerupincome"))
        """The income it adds when chosen, negative when it takes some."""
        self.offer_recommended_value: int = _int(raw.get("available_eps"))
        """The recommended value the game adds to wave 11 when this spell is on offer. The highest
        of the offered spells applies."""
        self.recommended_value_12: int = _int(raw.get("powerup_rec_value_12"))
        """The recommended value it adds to wave 12 for the player its owner attacks."""
        self.recommended_value_13: int = _int(raw.get("powerup_rec_value_13"))
        """The same for wave 13."""
        self.recommended_value_from_12: int = _int(raw.get("powerup_rec_value_12_and_up"))
        """The same for every wave from 12 on."""

    def __repr__(self):
        return f"SpellInfo({self.id!r}, {self.name!r})"


class AbilityInfo:
    """An ability of the game: a fighter's, a king's, a spell's."""

    def __init__(self, ability_id, raw):
        self.id: str = ability_id
        """Its id."""
        self.name: str = raw.get("name", ability_id)
        """Its name in the game."""
        self.icon: str = raw.get("iconpath", "") or ""
        """Its icon under the HUD's images, such as `Icons/Judgment.png`; empty for none."""
        self.cooldown: float = _float(raw.get("spellcooldown"))
        """Seconds before it can be cast again; 0 for none."""
        self.mana_cost: float = _float(raw.get("manacost"))
        """The mana a cast takes; 0 for none."""
        self.tooltip: str = raw.get("tooltip", "") or ""
        """What it does, as its tooltip says."""
        self.area: float = _float(raw.get("aoe")) / 100
        """The radius it reaches, in map units: around its point or target, or for a bouncing
        spell the reach of each bounce; 0 for none."""
        self.cast_range: float = _float(raw.get("castrange")) / 100
        """How far from its caster it can be cast, in map units; 0 for none."""

    def __repr__(self):
        return f"AbilityInfo({self.id!r}, {self.name!r})"


class BuffInfo:
    """A buff of the game, as a unit carries it."""

    def __init__(self, buff_id, raw):
        self.id: str = buff_id
        """Its id."""
        self.name: str = raw.get("name", buff_id)
        """Its name in the game."""
        self.icon: str = raw.get("iconpath", "") or ""
        """Its icon under the HUD's images, such as `Icons/ChainFrost.png`; empty for none."""
        self.tooltip: str = raw.get("tooltip", "") or ""
        """What it does, as its tooltip says."""
        self.negative: bool = raw.get("bufftype", "") == "buff_negative"
        """Whether it harms the unit that carries it."""

    def __repr__(self):
        return f"BuffInfo({self.id!r}, {self.name!r})"


class MastermindInfo:
    """A Mastermind playstyle (Lock-In, Greed, Redraw, ...)."""

    def __init__(self, mastermind_id, raw):
        self.id: str = mastermind_id
        """Its id."""
        self.name: str = raw.get("name", mastermind_id)
        """Its name in the game."""
        self.description: str = raw.get("description", "")
        """Its text in the game."""
        self.number: int = _int(raw.get("number"), -1)
        """The number the game's code and messages give it (2 for Greed), or -1."""

    def __repr__(self):
        return f"MastermindInfo({self.id!r}, {self.name!r})"


class EmoteInfo:
    """An emote of the emote wheel."""

    def __init__(self, slot, raw):
        self.slot: int = slot
        """Its slot, the number the emote events carry."""
        self.name: str = raw.get("name", "")
        """Its name: the file name of its picture without the extension, such as `clap`."""
        self.image: str = raw.get("image", "")
        """Its picture, under the HUD's images."""
        self.item: str = raw.get("item", "")
        """The item that unlocks it (a game coach), or "" when every player has it."""

    def __repr__(self):
        return f"EmoteInfo({self.slot}, {self.name!r})"


class KingUpgradeInfo:
    """One of the three king upgrades: `attack`, `regen` or `spell`."""

    def __init__(self, short_id, research_id, raw):
        self.id: str = short_id
        """`"attack"`, `"regen"` or `"spell"`."""
        self.research: str = research_id
        """The game's research id for it."""
        self.name: str = raw.get("name", short_id)
        """Its name in the game."""
        self.mythium_cost: int = _int(raw.get("mythiumcost"))
        """What a level costs."""
        self.income: int = _int(raw.get("incomebonus"))
        """The income a level adds for the player who buys it."""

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


def unit(unit_type: str) -> UnitInfo | None:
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


def units(kind: str | None = None, name: str | None = None, legion: str | None = None, tier: int | None = None,
          role: str | None = None, attack_type: str | None = None, armor_type: str | None = None,
          where: Callable[[UnitInfo], bool] | None = None) -> list[UnitInfo]:
    """Every unit type that matches each filter given. A filter left None matches every unit type.

    Args:
        kind: Its `unit_class`: `"fighter"`, `"mercenary"`, `"wave"`, `"worker"`, `"king"` or `"other"`.
        name: A unit's name or id, ignoring case.
        legion: A legion's id or name, ignoring case.
        tier: The tier, 1 to 6.
        role: The game's `inforole`, ignoring case.
        attack_type: The attack type, such as `atk_pierce`, ignoring case.
        armor_type: The armor type, such as `arm_fortified`, ignoring case.
        where: Called with each unit type the other filters kept. Only the types it returns True for stay.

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


def legion(legion_id: str) -> LegionInfo | None:
    """A [LegionInfo][proleak.data.LegionInfo] by id or name, or None.

    Args:
        legion_id: The legion's id (`element_legion_id`) or its name, which ignores case.

    Example:
        from proleak import data

        element = data.legion("Element")
        tier_one = [u.name for u in element.fighters() if u.tier == 1]
    """
    return _find("legions", legion_id, LegionInfo)


def legions() -> list[LegionInfo]:
    """Every legion.

    Example:
        from proleak import data

        playable = [legion.name for legion in data.legions() if legion.playable]
    """
    return [LegionInfo(i, _raw("legions", i)) for i in _list("legions") if _raw("legions", i) is not None]


def waves() -> list[WaveInfo]:
    """Every wave, by number (the tables' template row, level 0, is left out).

    Example:
        from proleak import data, log, world

        for w in data.waves()[world.wave:world.wave + 3]:
            log.info(f"{w.number}: {w.name}, {w.count} x {w.unit.name}")
    """
    found = [WaveInfo(_raw("waves", i)) for i in _list("waves") if _raw("waves", i) is not None]
    return sorted((w for w in found if w.number >= 1), key=lambda w: w.number)


def wave(number: int) -> WaveInfo | None:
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


def mercenaries() -> list[UnitInfo]:
    """Every mercenary a player can send, cheapest first.

    Example:
        from proleak import chat, data, world

        @chat.command("mercs")
        def mercs(cmd):
            me = world.me()
            if me is not None:
                mercs = data.mercenaries()
                cheap = [m.name for m in mercs if m.mythium_cost <= me.mythium]
                cmd.reply(", ".join(cheap))
    """
    return sorted((u for u in units(kind="mercenary") if u.mythium_cost > 0), key=lambda u: (u.mythium_cost, u.name))


def spell(spell_id: str) -> SpellInfo | None:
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


def spells() -> list[SpellInfo]:
    """Every legion spell.

    Example:
        from proleak import data

        on_a_fighter = [s.name for s in data.spells() if s.targets_fighter]
    """
    return [SpellInfo(i, _raw("powerups", i)) for i in _list("powerups") if _raw("powerups", i) is not None]


def ability(ability_id: str) -> AbilityInfo | None:
    """An [AbilityInfo][proleak.data.AbilityInfo] by id or name, or None.

    Args:
        ability_id: The ability's id, such as `judgment_ability_id`, or its name, which ignores
            case.

    Example:
        from proleak import data

        judgment = data.ability("judgment_ability_id")
        # A page script shows the icon from the HUD's images.
        icon = "hud/img/" + judgment.icon
    """
    return _find("abilities", ability_id, AbilityInfo)


def buff(buff_id: str) -> BuffInfo | None:
    """A [BuffInfo][proleak.data.BuffInfo] by id or name, or None.

    Args:
        buff_id: The buff's id, such as `chain_frost_buff_id`, or its name, which ignores case.

    Example:
        from proleak import data, world

        def buff_names(unit):
            return [data.buff(b).name for b in unit.buffs if data.buff(b)]
    """
    return _find("buffs", buff_id, BuffInfo)


def mastermind(mastermind_id: str | int) -> MastermindInfo | None:
    """A [MastermindInfo][proleak.data.MastermindInfo] by id, name or number, or None.

    Args:
        mastermind_id: The playstyle's id (`greed_mastermind_id`), its name, which ignores case,
            or its number in the game's code (`number` of a
            [MastermindInfo][proleak.data.MastermindInfo]).

    Example:
        from proleak import chat, data

        # In the chat: !mm <name>
        @chat.command("mm")
        def mastermind(cmd):
            info = data.mastermind(cmd.raw)
            cmd.reply(info.description if info else "no such playstyle")
    """
    if isinstance(mastermind_id, int) and not isinstance(mastermind_id, bool):
        return next((m for m in masterminds() if m.number == mastermind_id), None)
    return _find("masterminds", mastermind_id, MastermindInfo)


def masterminds() -> list[MastermindInfo]:
    """Every Mastermind playstyle."""
    return [MastermindInfo(i, _raw("masterminds", i)) for i in _list("masterminds") if _raw("masterminds", i) is not None]


def king_upgrades() -> list[KingUpgradeInfo]:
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


def emotes() -> list[EmoteInfo]:
    """Every emote of the emote wheel, by slot. The list is empty until the game builds the wheel."""
    records = _module("emotes")
    return sorted((EmoteInfo(_int(k, -1), v) for k, v in records.items()), key=lambda e: e.slot)


def emote(emote: str | int) -> EmoteInfo | None:
    """An [EmoteInfo][proleak.data.EmoteInfo] by slot or name, or None.

    Args:
        emote: The emote's slot, as the emote events carry it, or its name, which ignores case.

    Example:
        from proleak import data, on
        from proleak.errors import EditRefused

        # Whatever emote the player sends, "clap" goes out.
        @on("emote.sending", pre=True)
        def always_clap(ev):
            clap = data.emote("clap")
            if clap:
                try:
                    ev.emote = clap.slot
                except EditRefused:
                    pass  # off the wheel, so the clicked emote goes out
    """
    if isinstance(emote, int) and not isinstance(emote, bool):
        return next((e for e in emotes() if e.slot == emote), None)
    return next((e for e in emotes() if e.name.lower() == str(emote).lower()), None)
