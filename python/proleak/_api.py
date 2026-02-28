from __future__ import annotations

from collections.abc import Callable

from . import _runtime
from ._events import Event
from .errors import mapped

Handler = Callable[[Event], None]
"""A function that handles one dispatch of an event."""


def on(event: str, pre: bool = False, priority: int = 0) -> Callable[[Handler], Handler]:
    """Decorator: call the function for each dispatch of `event`.

    `pre=True` runs before the game acts; the handler may edit fields or `ev.cancel()`.
    Post handlers (the default) run after, see final values, and never run for a cancelled
    event. Higher `priority` runs first; ties go by plugin load order.

    Args:
        event: The event's name, such as `"wave.started"`, as the Events pages list them.
        pre: True runs the handler before the game acts, where it may edit fields or call
            `ev.cancel()`.
        priority: Higher runs first; ties go by plugin load order.

    Example:
        from proleak import on, ui

        @on("chat.received", pre=True, priority=10)
        def hide_spam(ev):
            if "free gold" in ev.text:
                ev.cancel()

        @on("wave.started")
        def announce(ev):
            ui.toast(f"{ev.info.name} is coming", header=f"Wave {ev.wave}")
    """
    def deco(fn):
        _runtime.require_main("proleak.on")
        owner = _runtime.owner_of(fn)
        with mapped():
            token = _runtime.bridge().Subscribe(owner, str(event), bool(pre), int(priority), fn)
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
