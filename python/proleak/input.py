"""Mouse and keyboard hooks. Handlers observe the input, and the game still handles it unless a
`pre` click handler cancels it."""
from __future__ import annotations

import math
from collections.abc import Callable

from . import _api, _runtime, settings
from ._api import Handler
from .errors import mapped
from .ui import SettingBinding


_TARGETS = {
    None: lambda ev: True,
    "unit": lambda ev: ev.unit is not None,
    "ground": lambda ev: ev.unit is None and not math.isnan(ev.world_x),
}


def click(fn: Handler | None = None, button: int = 0, on: str | None = None, pre: bool = False) -> Callable:
    """Call `fn(ev)` on clicks of `button`. `ev` has screen and world positions and `ev.unit`, a
    [Unit][proleak.world.Unit] (None when no unit is under the cursor). `ev.shift`, `ev.ctrl` and
    `ev.alt` are the modifiers held.

    Args:
        fn: Called with the click's event. None: `click` returns a decorator.
        button: The mouse button: 0 left, 1 right.
        on: `"unit"`: only clicks on a unit. `"ground"`: only clicks on the map with no unit
            under the cursor (`ev.world_x` and `ev.world_z` the point). None: every click,
            off the map included.
        pre: True runs the handler before the game handles the click. `ev.cancel()` there keeps
            the click from the game: it selects, deselects and places nothing. The player can
            still draw a selection box from that point.

    The handler runs when the button is pressed, which may also start a selection box. Use
    [release][proleak.input.release] to act only on a click that did not drag.

    The game reports these clicks, so none come while a
    [mouse-look view][proleak.camera.third_person] has the cursor. Watch `"Mouse0"` and
    `"Mouse1"` with [key][proleak.input.key] instead.

    Example:
        from proleak import input, log

        @input.click(button=1)
        def right_click(ev):
            if ev.unit is not None:
                log.info(f"{ev.unit.name} at {ev.world_x:.0f}, {ev.world_z:.0f}")

        @input.click(button=1, on="ground")
        def walk(ev):
            log.info(f"ground at {ev.world_x:.0f}, {ev.world_z:.0f}")
    """
    if on not in _TARGETS:
        raise ValueError(f"input.click: on is 'unit', 'ground' or None, not {on!r}")
    wanted = _TARGETS[on]

    def register(f):
        def handler(ev):
            if wanted(ev):
                f(ev)
        handler.__module__ = getattr(f, "__module__", handler.__module__)
        _api.on("input.click", pre=pre, button=int(button))(handler)
        return f
    return register(fn) if fn is not None else register


def release(fn: Handler | None = None, button: int = 0, on: str | None = None) -> Callable:
    """Call `fn(ev)` when `button` is released over the map after a click that did not drag. A drag
    draws the game's selection box and calls nothing. It also follows a click that a `pre`
    [click][proleak.input.click] handler cancelled.

    Args:
        fn: Called with the event. `ev.unit`, `ev.world_x` and `ev.world_z` are what is under the
            cursor. None: `release` returns a decorator.
        button: The mouse button: 0 left, 1 right.
        on: `"unit"`, `"ground"` or None, as for [click][proleak.input.click].

    Example:
        from proleak import input, log, world

        @input.click(button=0, on="ground", pre=True)
        def keep_selection(ev):
            if world.selected():
                ev.cancel()

        @input.release(button=0, on="ground")
        def send(ev):
            log.info(f"to {ev.world_x:.0f}, {ev.world_z:.0f}")
    """
    if on not in _TARGETS:
        raise ValueError(f"input.release: on is 'unit', 'ground' or None, not {on!r}")
    wanted = _TARGETS[on]

    def register(f):
        def handler(ev):
            if wanted(ev):
                f(ev)
        handler.__module__ = getattr(f, "__module__", handler.__module__)
        _api.on("input.release", button=int(button))(handler)
        return f
    return register(fn) if fn is not None else register


def hover(fn: Handler) -> Handler:
    """Call `fn(ev)` when the cursor moves onto a unit (`ev.unit`).

    Args:
        fn: Called with the event. `ev.unit` is the unit under the cursor.

    Example:
        from proleak import input, ui

        @input.hover
        def health(ev):
            if ev.unit is not None:
                ui.nameplate(ev.unit, f"{ev.unit.hp:.0f} hp")
    """
    _api.on("input.hover")(fn)
    return fn


def key(name: str | SettingBinding, fn: Handler | None = None, shift: bool = False, ctrl: bool = False,
        alt: bool = False) -> Callable:
    """Call `fn(ev)` when key `name` is pressed with exactly these modifiers.

    Args:
        name: A Unity KeyCode name, such as `"F"`, `"F5"` or `"Alpha1"`. Mouse buttons are
            `"Mouse0"` (left), `"Mouse1"` (right) and `"Mouse2"` (middle). Or a `"key"`
            [setting][proleak.settings.add]: the key it holds, and the new one each time the player
            changes it.
        fn: Called with the key's event. None: `key` returns a decorator.
        shift: Whether Shift must be held.
        ctrl: Whether Ctrl must be held.
        alt: Whether Alt must be held.

    Example:
        from proleak import input, settings, ui

        @input.key("F5", shift=True)
        def overview(ev):
            ui.open("overview")

        board_key = settings.add("board_key", "F6", type="key", label="Board key")

        @input.key(board_key)
        def board(ev):
            ui.open("board")
    """
    def register(f):
        _runtime.require_main("input.key")
        owner = _runtime.owner_of(f)
        watched = {"key": None, "token": None}

        def watch(new):
            if str(new) == watched["key"]:
                return
            with mapped():
                token = _runtime.bridge().KeyWatch(owner, str(new))
            if watched["token"] is not None:
                _runtime.bridge().Release(watched["token"])
            watched.update(key=str(new), token=token)

        if isinstance(name, SettingBinding):
            watch(name._get(owner))
            settings._follow(owner, name.key, watch)
        else:
            watch(name)

        def handler(ev):
            if ev.key == watched["key"] and bool(ev.shift) == shift and bool(ev.ctrl) == ctrl and bool(ev.alt) == alt:
                f(ev)
        handler.__module__ = getattr(f, "__module__", handler.__module__)
        _api.on("input.key")(handler)
        return f
    return register(fn) if fn is not None else register


def held(name: str) -> bool:
    """Whether key `name` is held down now. Reading it needs no capability.

    Args:
        name: A Unity KeyCode name, as [key][proleak.input.key] takes it.

    Example:
        from proleak import input, timers, ui

        def sprint():
            if input.held("LeftShift"):
                ui.toast("Running")

        timers.every(1, sprint)
    """
    _runtime.require_main("input.held")
    with mapped():
        return bool(_runtime.bridge().KeyHeld(str(name)))
