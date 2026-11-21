"""The game: when one starts, and a read-only view of its players and units. Main thread only."""
from __future__ import annotations

import json
from collections.abc import Callable
from typing import Literal, TypedDict

from . import _runtime, timers, world
from ._api import on
from .errors import mapped


class UnitDict(TypedDict):
    """A unit as [unit][proleak.game.unit] and [units][proleak.game.units] give it."""

    id: int
    """Its id."""
    type: str
    """Its unit type id, such as `peewee_unit_id`."""
    owner: int
    """Its owner's slot."""
    x: float
    """Map x position."""
    z: float
    """Map z position."""
    alive: bool
    """True while it is alive."""
    placed: int
    """For a wave fighter, the id of the placed fighter it fights for; else -1."""
    wave_fighter: int
    """For a placed fighter, the id of the unit that fights for it during a wave; else -1."""


def on_start(fn: Callable[[], None]) -> Callable[[], None]:
    """Decorator: call `fn()` as each game starts. When the plugin loads while a game is on
    (turned on or reloaded in the middle of it), `fn()` also runs once at the next frame, after the
    plugin's modules and `on_load` have run. A plugin loaded in the menus waits for the next game.

    Args:
        fn: The function to call, without arguments.

    Example:
        from proleak import game, ui, world

        @game.on_start
        def name_fighters():
            me = world.me()
            for unit in me.fighters():
                ui.nameplate(unit, unit.name)
    """
    def started(ev):
        fn()

    def joined():
        if world.in_game():
            fn()

    started.__module__ = joined.__module__ = getattr(fn, "__module__", started.__module__)
    on("game.started")(started)
    timers.after(0, joined)
    return fn


def _call(event, fn, phase=None):
    """Subscribe `fn()` to `event`, for one phase only when `phase` is given."""
    def handler(ev):
        if phase is None or ev.phase == phase:
            fn()

    handler.__module__ = getattr(fn, "__module__", handler.__module__)
    on(event)(handler)
    return fn


def on_end(fn: Callable[[], None]) -> Callable[[], None]:
    """Decorator: call `fn()` as each game ends, once its result is known.

    Args:
        fn: The function to call, without arguments.

    Example:
        from proleak import game, ui

        @game.on_end
        def bye():
            ui.toast("Good game")
    """
    return _call("game.ended", fn)


def on_build_phase(fn: Callable[[], None]) -> Callable[[], None]:
    """Decorator: call `fn()` as each build phase begins. `world.wave` is the wave it builds for.

    Args:
        fn: The function to call, without arguments.

    Example:
        from proleak import game, ui, world

        @game.on_build_phase
        def remind():
            ui.toast(f"Build for wave {world.wave}")
    """
    return _call("phase.changed", fn, "build")


def on_fight_phase(fn: Callable[[], None]) -> Callable[[], None]:
    """Decorator: call `fn()` as each fight begins. `world.wave` is the wave fought.

    Args:
        fn: The function to call, without arguments.

    Example:
        from proleak import game, log, world

        @game.on_fight_phase
        def fight():
            log.info(f"wave {world.wave}: {len(world.units(kind='wave'))} units")
    """
    return _call("phase.changed", fn, "fight")


def my_slot() -> int:
    """The slot of the player this client controls (1 to 8); [world.me][proleak.world.me] gives
    the player.

    Example:
        from proleak import game, log, on

        @on("unit.built")
        def mine(ev):
            if ev.player == game.my_slot():
                log.info(f"I placed {ev.info.name}")
    """
    _runtime.require_main("game.my_slot")
    return int(_runtime.bridge().LocalPlayer())


def unit(unit_id: int) -> UnitDict | None:
    """The unit with this id, or None.

    In a wave a placed fighter sends a separate unit to fight: `wave_fighter` is that unit for a
    placed fighter and `placed` is the placed fighter for a wave fighter; both are -1 otherwise.

    Args:
        unit_id: The unit's id, as events and [units][proleak.game.units] give it.

    Example:
        from proleak import game, log

        for u in game.units():
            if u["wave_fighter"] >= 0:
                # The unit fighting for it this wave.
                fighter = game.unit(u["wave_fighter"])
                if fighter is not None:
                    x, z = fighter["x"], fighter["z"]
                    log.info(f"{u['type']} fights at {x:.0f}, {z:.0f}")
    """
    _runtime.require_main("game.unit")
    with mapped():
        return json.loads(str(_runtime.bridge().UnitJson(int(unit_id))))


def units() -> list[UnitDict]:
    """Every unit on the map.

    Example:
        from proleak import game

        me = game.my_slot()
        mine = [u for u in game.units() if u["owner"] == me and u["alive"]]
    """
    _runtime.require_main("game.units")
    with mapped():
        return json.loads(str(_runtime.bridge().UnitsJson()))


def weekly_winner() -> dict | None:
    """Last week's weekly challenge winner, as the client holds it: `displayName`, `rating`,
    `value`, `leakPercent`, `mercenariesReceived` (the unit types sent to them) and `towerBuild`
    (their towers with their offsets and stacks, `Rolls`, `Wave`, the legion spell and where it
    was cast). None until the client has it.

    Example:
        from proleak import chat, game

        @chat.command("winner")
        def winner(cmd):
            w = game.weekly_winner()
            if w is None:
                cmd.reply("none yet")
            else:
                cmd.reply(f"{w['displayName']}, wave {w['towerBuild']['Wave']}")
    """
    _runtime.require_main("game.weekly_winner")
    with mapped():
        return json.loads(str(_runtime.bridge().WeeklyWinnerJson()))


def version() -> str:
    """The running game's version (`gameversion.txt`), such as `26.10a`."""
    return str(json.loads(str(_runtime.bridge().StatusJson()))["game_running"])


def built_for() -> str:
    """The game version this ProLeak was built for.

    Example:
        from proleak import game, log

        if game.version() != game.built_for():
            built, running = game.built_for(), game.version()
            log.warning(f"ProLeak was built for {built}, the game is {running}")
    """
    return str(json.loads(str(_runtime.bridge().StatusJson()))["game_built"])


def available(name: str) -> Literal[True] | str:
    """True when an event, an action (`actions.hire`) or a ProLeak feature (`world`) runs on this game.

    Otherwise the reason, as a string: what it depends on changed in the game, or is missing.
    The player can run a changed one anyway from `Mods > About > Game version`.

    Args:
        name: An event's name (`wave.started`), an action's feature id (`actions.hire`) or a ProLeak
            feature (`world`, `ui`, `assets.models`).

    Example:
        from proleak import chat, game

        reason = game.available("actions.hire")
        if reason is not True:
            chat.say(f"hiring is off: {reason}")
    """
    reason = str(_runtime.bridge().Available(str(name)))
    return True if not reason else reason
