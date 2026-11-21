from __future__ import annotations

from collections.abc import Callable

from . import _catalog, _runtime
from ._events import Event
from .errors import mapped

Handler = Callable[[Event], None]
"""A function that handles one dispatch of an event."""


def _filtered(fn, event, fields, server=False):
    """`fn`, or a handler calling it only for dispatches whose fields hold the values in
    `fields`. A field the event lacks, or a value it never holds, raises `ValueError`."""
    if not fields:
        return fn
    reason = _catalog.refused(event, fields, server)
    if reason is not None:
        raise ValueError(reason)
    wanted = {name: value for name, value in fields.items() if name != "mine"}
    mine = fields.get("mine")
    whose = _catalog.mine_field(_catalog.event(event, server)) if mine is not None else None

    def handler(ev):
        if mine is not None:
            player = getattr(ev, whose)
            if (player is not None and player.is_me) != mine:
                return
        if all(getattr(ev, name) == value for name, value in wanted.items()):
            fn(ev)

    handler.__module__ = getattr(fn, "__module__", handler.__module__)
    return handler


def on(event: str, pre: bool = False, priority: int = 0, **fields: object) -> Callable[[Handler], Handler]:
    """Decorator: call the function for each dispatch of `event`, or only for those whose fields
    hold the values given.

    `pre=True` runs before the game acts; the handler may edit fields or `ev.cancel()`.
    Post handlers (the default) run after, see final values, and never run for a cancelled
    event. Higher `priority` runs first; ties go by plugin load order.

    Args:
        event: The event's name, such as `"wave.started"`, as the Events pages list them.
        pre: True runs the handler before the game acts, where it may edit fields or call
            `ev.cancel()`.
        priority: Higher runs first; ties go by plugin load order.
        fields: Field values a dispatch must hold, such as `phase="build"`; a field that names a
            player or a unit takes the object or its slot or id. `mine=True` keeps the dispatches
            whose `sender`, else `player`, else `owner` is [me][proleak.world.me], the player
            this client controls (`mine=False`: another player). A field the event lacks, or a
            value it never holds, raises `ValueError` here.

    Example:
        from proleak import on, ui

        @on("chat.received", pre=True, priority=10)
        def hide_spam(ev):
            if "free gold" in ev.text:
                ev.cancel()

        @on("wave.started")
        def announce(ev):
            ui.toast(f"{ev.info.name} is coming", header=f"Wave {ev.wave}")

        @on("phase.changed", phase="build")
        def build(ev):
            ui.toast("Build phase")
    """
    def deco(fn):
        _runtime.require_main("proleak.on")
        owner = _runtime.owner_of(fn)
        handler = _filtered(fn, str(event), fields)
        with mapped():
            token = _runtime.bridge().Subscribe(owner, str(event), bool(pre), int(priority), handler)
        try:
            fn._proleak_tokens = getattr(fn, "_proleak_tokens", ()) + (token,)
        except AttributeError:
            pass
        return fn

    return deco


def off(fn: Handler) -> None:
    """Remove every subscription made for `fn` with [on][proleak._api.on].

    Args:
        fn: A handler given to [on][proleak._api.on].

    Example:
        from proleak import log, off, on

        @on("unit.built")
        def first_build(ev):
            log.info(f"first fighter: {ev.info.name}")
            # Only the first one.
            off(first_build)
    """
    for token in getattr(fn, "_proleak_tokens", ()):
        _runtime.bridge().Release(token)
    try:
        fn._proleak_tokens = ()
    except AttributeError:
        pass
