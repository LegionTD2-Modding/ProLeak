"""Timers driven by the game's frame loop. All callbacks run on the main thread."""
from __future__ import annotations

import heapq
import itertools
import time
from collections.abc import Callable

from . import _runtime

_heap = []              # (due, seq, Timer)
_frame = []             # Timer objects with interval None and on_frame True
_seq = itertools.count()


class Timer:
    """Handle returned by [every][proleak.timers.every], [after][proleak.timers.after] and [on_frame][proleak.timers.on_frame].

    Example:
        from proleak import on, timers, ui

        reminder = None

        @on("phase.changed")
        def remind(ev):
            global reminder
            if ev.phase == "build":
                reminder = timers.after(20, lambda: ui.toast("Place your fighters"))
            elif reminder is not None:
                reminder.cancel()
    """

    __slots__ = ("owner", "fn", "interval", "cancelled", "token", "__weakref__")

    owner: str
    """The id of the plugin that started it."""
    fn: Callable[[], None]
    """The function it calls."""
    interval: float | None
    """Seconds between calls; None for a timer that calls once or every frame."""
    cancelled: bool
    """True once it was cancelled or, for a timer that calls once, once it ran."""

    def __init__(self, owner, fn, interval):
        self.owner = owner
        self.fn = fn
        self.interval = interval
        self.cancelled = False
        self.token = None

    def cancel(self) -> None:
        """Stop the timer. Safe to call twice."""
        if not self.cancelled:
            self.cancelled = True
            if self.token is not None:
                _runtime.bridge().Release(self.token)


def _mark(t):
    t.cancelled = True
    if t in _frame:
        _frame.remove(t)


def _start(owner, fn, interval, delay, frame=False):
    _runtime.require_main("timers")
    t = Timer(owner, fn, interval)
    if frame:
        _frame.append(t)
    else:
        heapq.heappush(_heap, (time.monotonic() + delay, next(_seq), t))
    t.token = _runtime.own(owner, "timer", lambda: _mark(t))
    _runtime.bridge().SetNeedsTick(True)
    return t


def every(seconds: float, fn: Callable[[], None] | None = None) -> Timer | Callable:
    """Calls `fn` every `seconds`.

    Called with `fn`, it returns the [Timer][proleak.timers.Timer]. Used as a decorator
    (`@timers.every(5)`), it starts the timer and leaves the function as it is.

    Args:
        seconds: The time between two calls, in seconds; the first call comes `seconds` from now.
        fn: The function to call, without arguments. None: `every` returns a decorator.

    Example:
        from proleak import timers, ui, world

        @timers.every(5)
        def unspent():
            you = world.player()
            if you is not None and you.gold >= 500:
                ui.toast(f"{you.gold} gold unspent")
    """
    def register(f):
        return _start(_runtime.owner_of(f), f, float(seconds), float(seconds))

    if fn is not None:
        return register(fn)
    return lambda f: (register(f), f)[1]


def after(seconds: float, fn: Callable[[], None] | None = None) -> Timer | Callable:
    """Calls `fn` once, `seconds` from now.

    Called with `fn`, it returns the [Timer][proleak.timers.Timer]; used as a decorator, it
    starts the timer and leaves the function as it is.

    Args:
        seconds: How long from now to call it, in seconds.
        fn: The function to call, without arguments. None: `after` returns a decorator.

    Example:
        from proleak import on, sfx, timers

        @on("wave.started")
        def later(ev):
            timers.after(10, lambda: sfx.play_ui("goodjob"))
    """
    def register(f):
        return _start(_runtime.owner_of(f), f, None, float(seconds))

    if fn is not None:
        return register(fn)
    return lambda f: (register(f), f)[1]


def on_frame(fn: Callable[[], None]) -> Timer:
    """Call `fn` once per frame. Keep it short: it shares the frame with the game.

    Args:
        fn: The function to call each frame, without arguments.

    Example:
        from proleak import timers, ui, world

        def king_health():
            you = world.player()
            king = you.team.king if you and you.team else None
            if king is not None:
                ui.nameplate(king, f"{king.hp:.0f} / {king.max_hp:.0f}")

        timers.on_frame(king_health)
    """
    return _start(_runtime.owner_of(fn), fn, None, 0.0, frame=True)


def _has_work():
    return bool(_frame) or any(not t.cancelled for _, _, t in _heap)


def _run_due():
    now = time.monotonic()
    while _heap and _heap[0][0] <= now:
        due, _, t = heapq.heappop(_heap)
        if t.cancelled or t.owner in _runtime._unloaded:
            continue
        _runtime.run_reported(t.owner, "timer", t.fn)
        if t.interval is not None and not t.cancelled:
            nxt = due + t.interval
            heapq.heappush(_heap, (nxt if nxt > now else now + t.interval, next(_seq), t))
        elif t.interval is None and not t.cancelled:
            t.cancel()
    for t in list(_frame):
        if not t.cancelled and t.owner not in _runtime._unloaded:
            _runtime.run_reported(t.owner, "on_frame", t.fn)
