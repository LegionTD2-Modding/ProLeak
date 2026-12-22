"""Background work that never blocks the game."""
from __future__ import annotations

import asyncio
import collections
import concurrent.futures
import ctypes
import threading
from collections.abc import Callable, Coroutine

from . import _runtime
from .errors import PluginUnloaded

loop: asyncio.AbstractEventLoop
"""ProLeak's shared asyncio event loop: the loop [spawn][proleak.tasks.spawn] runs coroutines on.

It runs on a thread of its own for the whole session, so a coroutine's waits never hold the game
back. Read it where an asyncio API asks for the loop, or for its clock (`loop.time()`). Prefer
[spawn][proleak.tasks.spawn] to start work on it: what a plugin starts through `loop` directly is
not cancelled when the plugin unloads. Like [run_in_thread][proleak.tasks.run_in_thread] work,
coroutines here must not touch game objects; hand results back with
[call_soon_main][proleak.tasks.call_soon_main].

Example:
    import asyncio

    from proleak import chat, tasks


    async def countdown(seconds):
        started = tasks.loop.time()
        await asyncio.sleep(seconds)
        waited = tasks.loop.time() - started
        tasks.call_soon_main(chat.say, f"{waited:.1f} s are up")


    @chat.command("timer")
    def timer(cmd):
        tasks.spawn(countdown(float(cmd.args[0]) if cmd.args else 10))
"""

_lock = threading.Lock()
_pools = {}             # owner -> ThreadPoolExecutor
_running = {}           # owner -> set of worker thread idents
_main = collections.deque()
_loop = None
_loop_lock = threading.Lock()


def run_in_thread(fn: Callable, *args, **kwargs) -> concurrent.futures.Future:
    """Run `fn(*args, **kwargs)` on a worker thread and return a `concurrent.futures.Future`.

    Pending work is cancelled when the plugin unloads, and running work receives
    `PluginUnloaded`. Game objects are not safe here. Hand results back with
    [call_soon_main][proleak.tasks.call_soon_main].

    Args:
        fn: The function to run on the worker thread.
        args: Passed to `fn` as its positional arguments.
        kwargs: Passed to `fn` as its keyword arguments.

    Example:
        import urllib.request

        from proleak import chat, tasks

        def fetch(url):
            with urllib.request.urlopen(url, timeout=10) as reply:
                text = reply.read().decode()
            # Game calls on the main thread only.
            tasks.call_soon_main(chat.say, text)

        @chat.command("motd")
        def motd(cmd):
            tasks.run_in_thread(fetch, "https://example.com/motd.txt")
    """
    owner = _runtime.owner_of(fn)
    with _runtime.short_waits(), _lock:
        pool = _pools.get(owner)
        created = pool is None
        if created:
            pool = concurrent.futures.ThreadPoolExecutor(max_workers=4, thread_name_prefix=f"proleak-{owner}")
            _pools[owner] = pool
            _running[owner] = set()
    if created:
        _runtime.own(owner, "thread_pool", lambda: _shutdown(owner))

    def work():
        ident = threading.get_ident()
        with _lock:
            _running.setdefault(owner, set()).add(ident)
        token = _runtime.current_owner.set(owner)
        try:
            return fn(*args, **kwargs)
        finally:
            _runtime.current_owner.reset(token)
            with _lock:
                _running.get(owner, set()).discard(ident)

    with _runtime.short_waits():
        return pool.submit(work)


def _shutdown(owner):
    with _runtime.short_waits():
        with _lock:
            pool = _pools.pop(owner, None)
            idents = _running.pop(owner, set())
        if pool is not None:
            pool.shutdown(wait=False, cancel_futures=True)
    for ident in idents:
        ctypes.pythonapi.PyThreadState_SetAsyncExc(ctypes.c_ulong(ident), ctypes.py_object(PluginUnloaded))


def call_soon_main(fn: Callable, *args) -> None:
    """Queue `fn(*args)` for the game's main thread at the next frame. Safe from any thread.

    Args:
        fn: The function to run on the main thread.
        args: Passed to `fn` as its positional arguments.

    Example:
        from proleak import tasks, ui

        def crunch(numbers):
            total = sum(n * n for n in numbers)
            tasks.call_soon_main(ui.toast, f"done: {total}")

        tasks.run_in_thread(crunch, range(10_000_000))
    """
    owner = _runtime.owner_of(fn)
    _main.append((owner, fn, args))
    _runtime.bridge().SetNeedsTick(True)


def _has_main_work():
    return bool(_main)


def _drain_main():
    for _ in range(len(_main)):
        owner, fn, args = _main.popleft()
        if owner in _runtime._unloaded:
            continue
        _runtime.run_reported(owner, "call_soon_main", fn, *args)


def _get_loop():
    global _loop
    with _runtime.short_waits(), _loop_lock:
        if _loop is None:
            _loop = asyncio.new_event_loop()
            threading.Thread(target=_loop.run_forever, name="proleak-asyncio", daemon=True).start()
    return _loop


async def _owned(owner, coro):
    token = _runtime.current_owner.set(owner)
    try:
        return await coro
    finally:
        _runtime.current_owner.reset(token)


def spawn(coro: Coroutine) -> concurrent.futures.Future:
    """Run a coroutine on ProLeak's shared asyncio loop and return a `concurrent.futures.Future`.

    The task is cancelled when the plugin unloads.

    Args:
        coro: The coroutine to run, such as `fetch()` for an `async def fetch()`.

    Example:
        import asyncio

        from proleak import tasks, ui

        async def countdown(seconds):
            for left in range(seconds, 0, -1):
                tasks.call_soon_main(ui.toast, str(left), "", 1)
                await asyncio.sleep(1)

        tasks.spawn(countdown(5))
    """
    frame = getattr(coro, "cr_frame", None)
    owner = (_runtime._owner_for_module(frame.f_globals.get("__name__")) if frame else None) or _runtime.owner_of()
    with _runtime.short_waits():
        fut = asyncio.run_coroutine_threadsafe(_owned(owner, coro), _get_loop())
    token = _runtime.own(owner, "async_task", fut.cancel)

    def done(_f):
        try:
            _runtime.bridge().Release(token)
        except Exception: # noqa: BLE001
            pass

    with _runtime.short_waits():
        fut.add_done_callback(done)
    return fut


def __getattr__(name):
    if name == "loop":
        return _get_loop()
    raise AttributeError(name)
