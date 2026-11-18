"""Mouse and keyboard hooks. Handlers observe; they cannot block the game's own input."""
from __future__ import annotations

from collections.abc import Callable

from . import _runtime, settings
from ._api import Handler, on
from .errors import mapped
from .ui import SettingBinding


def click(fn: Handler | None = None, button: int = 0) -> Callable:
    """Call `fn(ev)` on clicks of `button`. `ev` has screen and world positions and `ev.unit`, a
    [Unit][proleak.world.Unit] (None when no unit is under the cursor).

    Args:
        fn: Called with the click's event. None: `click` returns a decorator.
        button: The mouse button: 0 left, 1 right.

    The game reports these clicks, so none come while a
    [mouse-look view][proleak.camera.third_person] has the cursor; watch `"Mouse0"` and
    `"Mouse1"` with [key][proleak.input.key] instead.

    Example:
        from proleak import input, log

        @input.click(button=1)
        def right_click(ev):
            if ev.unit is not None:
                log.info(f"{ev.unit.name} at {ev.world_x:.0f}, {ev.world_z:.0f}")
    """
    def register(f):
        def handler(ev):
            if ev.button == button:
                f(ev)
        handler.__module__ = getattr(f, "__module__", handler.__module__)
        on("input.click")(handler)
        return f
    return register(fn) if fn is not None else register


def hover(fn: Handler) -> Handler:
    """Call `fn(ev)` when the cursor moves onto a unit (`ev.unit`).

    Args:
        fn: Called with the event; `ev.unit` is the unit under the cursor.

    Example:
        from proleak import input, ui

        @input.hover
        def health(ev):
            if ev.unit is not None:
                ui.nameplate(ev.unit, f"{ev.unit.hp:.0f} hp")
    """
    on("input.hover")(fn)
    return fn


def key(name: str | SettingBinding, fn: Handler | None = None, shift: bool = False, ctrl: bool = False,
        alt: bool = False) -> Callable:
    """Call `fn(ev)` when key `name` is pressed with exactly these modifiers.

    Args:
        name: A Unity KeyCode name, such as `"F"`, `"F5"` or `"Alpha1"`; mouse buttons are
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
        on("input.key")(handler)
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
