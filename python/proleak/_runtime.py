"""Call boundary between the game and plugin code. Imported and installed by the core only."""
import builtins
import contextvars
import ctypes
import importlib
import json
import os
import select
import socket
import subprocess
import sys
import threading
import time
import traceback
import types
import queue as _queue
import _thread

from .errors import BlockingCallOnMainThread, PluginTimeout, WrongThread


class CallerTimeout(PluginTimeout):
    """Raised out of a call that a caller's budget cut short. Only the caller is charged."""

current_owner = contextvars.ContextVar("proleak_owner", default=None)
MAIN_IDENT = None
PLUGIN_PACKAGE = "proleak_plugins"

_bridge = None
_installed = False
_module_owner = {}      # "proleak_plugins.<module>" -> plugin id
_entries = {}           # plugin id -> entry module
_vendor = {}            # plugin id -> vendor dir on sys.path
_plugin_dirs = {}       # plugin id -> plugin folder

# Watchdog state: one deadline (perf_counter seconds) per main-thread invoke on the stack. The main
# thread takes the raw lock in a plain `with`, which runs no Python code between taking the lock and
# entering the block that releases it.
_lock = _thread.allocate_lock()
_cv = threading.Condition(_lock)
_deadlines = []
_fired = []             # per level: 0, or how the watchdog interrupted that call
_NEVER = float("inf")
_REFIRE = 0.01          # a call that swallowed the interrupt is hit again after this
_OWN = 1                # the call's own budget ran out
_CALLER = 2             # a caller's budget ran out while this call ran

# Developer mode's measure of each plugin's main-thread code: plugin id -> [calls, seconds, longest
# call in seconds], since `since` (monotonic). None while developer mode is off: nothing is measured.
_timing = None
_timing_since = 0.0


def set_timing(on):
    """The core turns the measure on with developer mode, and off with it."""
    global _timing, _timing_since
    _timing = {} if on else None
    _timing_since = time.monotonic()


def timing():
    """Each plugin's measure, with the seconds it covers: ({id: (calls, seconds, longest)}, seconds), or None."""
    if _timing is None:
        return None
    return {k: tuple(v) for k, v in _timing.items()}, time.monotonic() - _timing_since


def _timed(owner, seconds):
    entry = _timing.get(owner)
    if entry is None:
        _timing[owner] = [1, seconds, seconds]
    else:
        entry[0] += 1
        entry[1] += seconds
        if seconds > entry[2]:
            entry[2] = seconds


def bridge():
    return _bridge


def install(bridge_obj, route_stdio=True):
    """Called once by the core on the main thread after Python starts."""
    global _bridge, MAIN_IDENT, _installed
    _bridge = bridge_obj
    if _installed:
        return
    MAIN_IDENT = threading.get_ident()
    # Reloads must see edits made within the same second, which timestamp-checked .pyc
    # files can hide; plugins always compile from source.
    sys.dont_write_bytecode = True
    pkg = types.ModuleType(PLUGIN_PACKAGE)
    pkg.__path__ = []
    sys.modules.setdefault(PLUGIN_PACKAGE, pkg)
    threading.Thread(target=_watchdog, name="proleak-watchdog", daemon=True).start()
    _install_guards()
    _install_import_guard()
    if route_stdio:
        from . import log
        log.route_stdio()
    _installed = True


# call boundary

def _active_invokes():
    """Number of invoke frames below the current one (the true nesting depth)."""
    n = 0
    # invoke's caller; None when C# called invoke directly with no Python frame above it.
    frame = sys._getframe(1).f_back
    while frame is not None:
        if frame.f_code is _INVOKE_CODE:
            n += 1
        frame = frame.f_back
    return n


def invoke(owner, budget_ms, fn, *args):
    """Run fn(*args) as owner. On the main thread, a watchdog interrupts it past budget_ms."""
    token = current_owner.set(owner)
    scope = None
    try:
        if threading.get_ident() != MAIN_IDENT:
            return fn(*args)
        # A function the core runs for a plugin calls C# as that plugin.
        scope = _bridge.EnterPlugin(owner)
        depth = _active_invokes()
        start = time.perf_counter()
        measured = _timing is not None and depth == 0
        deadline = start + budget_ms / 1000.0
        with _lock:
            # The stack is rebuilt from the real nesting depth on every entry, so an entry left
            # behind by a skipped disarm never stays.
            del _deadlines[depth:]
            del _fired[depth:]
            if _deadlines:
                deadline = min(deadline, _deadlines[-1])
            _deadlines.append(deadline)
            _fired.append(0)
            _cv.notify()
        fired = 0
        try:
            return fn(*args)
        finally:
            # Disarm under the lock: after this, the watchdog cannot fire for this call.
            with _lock:
                if len(_fired) > depth:
                    fired = _fired[depth]
                del _deadlines[depth:]
                del _fired[depth:]
                _cv.notify()
            # Timed-out and failed calls are measured too: they cost the frame as much.
            if measured and _timing is not None:
                _timed(owner, time.perf_counter() - start)
            # Raised even when the call caught the interrupt and carried on.
            if fired == _OWN:
                raise PluginTimeout()
            if fired == _CALLER:
                raise CallerTimeout()
    finally:
        if scope is not None:
            scope.Dispose()
        current_owner.reset(token)


_INVOKE_CODE = invoke.__code__
_SLOW_FROM_MS = 10      # the lowest slow call limit the settings accept: a faster call is never slow


def run_handler(owner, stop_ms, fn, *args):
    """A handler, UI callback or timer: invoke, with a slow call told to the core. A call inside
    another plugin's is part of that one's time."""
    outermost = not _deadlines and threading.get_ident() == MAIN_IDENT
    start = time.perf_counter()
    result = invoke(owner, stop_ms, fn, *args)
    ms = (time.perf_counter() - start) * 1000.0
    if outermost and ms >= _SLOW_FROM_MS:
        _bridge.CallTook(owner, _name_of(fn), ms)
    return result


def _name_of(fn):
    """A function as its plugin's author knows it: `client.started`."""
    fn = getattr(fn, "func", fn)
    module = (getattr(fn, "__module__", None) or "").removeprefix(PLUGIN_PACKAGE + ".").partition(".")[2]
    name = getattr(fn, "__qualname__", None) or type(fn).__name__
    return f"{module}.{name}" if module else name


def handle_event(owner, budget_ms, fn, ctx):
    from ._events import Event
    return run_handler(owner, budget_ms, fn, Event(ctx))


def call_mode(owner, budget_ms, fn, *args):
    """A game mode's own code (setup, a policy, a timer), as its plugin, under its budget."""
    return invoke(owner, budget_ms, fn, *args)


def handle_server_event(owner, budget_ms, fn, ctx):
    from .modes import _server_event
    return invoke(owner, budget_ms, fn, _server_event(ctx))


def release(owner, budget_ms, fn):
    return invoke(owner, budget_ms, fn)


def _watchdog():
    with _cv:
        while True:
            first = min(_deadlines, default=_NEVER)
            if first == _NEVER:
                _cv.wait()
                continue
            now = time.perf_counter()
            if first > now:
                _cv.wait(first - now)
                continue
            # The outermost call past its deadline ran out of its own budget, and every call it
            # made is cut short with it. Keep interrupting until they unwind.
            over = next(i for i, d in enumerate(_deadlines) if d <= now)
            again = now + _REFIRE
            for i in range(over, min(len(_deadlines), len(_fired))):
                _deadlines[i] = again
                if not _fired[i]:
                    _fired[i] = _OWN if i == over else _CALLER
            if _interruptible(sys._current_frames().get(MAIN_IDENT)):
                ctypes.pythonapi.PyThreadState_SetAsyncExc(ctypes.c_ulong(MAIN_IDENT), ctypes.py_object(PluginTimeout))


def _interruptible(frame):
    """Whether an interrupt may land where the main thread runs now."""
    return frame is not None and frame.f_code.co_filename not in _SHIELDED


# Files an interrupt never lands in: the runtime's own and threading's, which take and release
# locks in Python code. An interrupt between taking a lock and the block that releases it would
# leave the lock held. These are the names code objects carry, which differ from __file__ for code
# compiled elsewhere.
_SHIELDED = frozenset((_interruptible.__code__.co_filename, threading.Condition.__enter__.__code__.co_filename))


def require_main(api):
    if threading.get_ident() != MAIN_IDENT:
        raise WrongThread(f"{api} must be called from the game's main thread")


def own(owner, kind, release_fn):
    return _bridge.Own(owner, kind, release_fn)


def report(owner, where, exc):
    tb = "".join(traceback.format_exception(type(exc), exc, exc.__traceback__))
    _bridge.ReportError(owner, where, tb, isinstance(exc, PluginTimeout))


def run_reported(owner, where, fn, *args):
    """Run a Python-scheduled callback; failures go to the owner's fault count."""
    try:
        return run_handler(owner, _bridge.HandlerStopMs(owner), fn, *args)
    except CallerTimeout:
        raise
    except (Exception, PluginTimeout) as e: # noqa: BLE001
        report(owner, where, e)
        return None


_unloaded = set()       # plugin ids whose queued callbacks must not run


def tick(frame):
    """Called by the core once per frame while work is pending."""
    from . import tasks, timers
    tasks._drain_main()
    timers._run_due()
    _bridge.SetNeedsTick(tasks._has_main_work() or timers._has_work())


class PluginContext:
    """What `on_load(ctx)` receives."""

    def __init__(self, plugin_id, directory):
        from .log import Logger
        from .settings import Settings
        self.id = plugin_id
        self.dir = directory
        self.log = Logger(plugin_id)
        self.settings = Settings(plugin_id)

    @property
    def data_dir(self):
        """A folder this plugin may write to (`ProLeak/data/<id>`)."""
        return str(_bridge.DataDir(self.id))


def load_plugin(plugin_id, module_name, directory, entry, budget_ms):
    if module_name in sys.modules:
        raise RuntimeError(f"{module_name} is already loaded")
    _unloaded.discard(plugin_id)
    pkg = types.ModuleType(module_name)
    pkg.__path__ = [directory]
    pkg.__package__ = module_name
    sys.modules[module_name] = pkg
    _module_owner[module_name] = plugin_id
    _plugin_dirs[plugin_id] = directory
    vendor = os.path.join(directory, "vendor")
    if os.path.isdir(vendor):
        sys.path.insert(0, vendor)
        _vendor[plugin_id] = vendor

    def run():
        _check_plugin(plugin_id, directory)
        mod = importlib.import_module(module_name + "." + entry[:-3])
        _entries[plugin_id] = mod
        hook = getattr(mod, "on_load", None)
        _warn_stray_on_load(plugin_id, module_name, mod, hook)
        if callable(hook):
            hook(PluginContext(plugin_id, directory))

    invoke(plugin_id, budget_ms, run)


def _check_plugin(plugin_id, directory):
    """What proleak.check finds in the plugin's source, as warnings in its log."""
    from . import check
    try:
        problems = check.check(directory)
    except Exception as e:  # noqa: BLE001
        _bridge.Log(plugin_id, "warning", f"proleak.check could not read the plugin: {e}")
        return
    for problem in problems:
        _bridge.Log(plugin_id, "warning", f"proleak.check: {problem}")


def _warn_stray_on_load(plugin_id, module_name, entry_module, hook):
    """Only the entry module's `on_load` runs: with none there, one in another module of the plugin
    would never run, its keys and timers silently missing."""
    if callable(hook):
        return
    for name, module in list(sys.modules.items()):
        if module is entry_module or not name.startswith(module_name + "."):
            continue
        stray = getattr(module, "on_load", None)
        if callable(stray):
            short = name[len(module_name) + 1:]
            _bridge.Log(plugin_id, "warning", f"{short}.on_load never runs: ProLeak calls only the entry module's on_load, "
                                              "so call it from there")


def timed_out(plugin_id, budget_ms, where):
    """A handler of the plugin ran past its budget: its entry module's `on_timeout` learns where."""
    hook = getattr(_entries.get(plugin_id), "on_timeout", None)
    if callable(hook):
        invoke(plugin_id, budget_ms, hook, str(where))


def unload_plugin(plugin_id, budget_ms, reason):
    """The entry module's `on_unload(reason)` learns why the plugin unloads."""
    mod = _entries.pop(plugin_id, None)
    hook = getattr(mod, "on_unload", None) if mod is not None else None
    if callable(hook):
        invoke(plugin_id, budget_ms, hook, str(reason))


def purge_plugin(plugin_id):
    from . import store
    _unloaded.add(plugin_id)
    store._close(plugin_id)
    _entries.pop(plugin_id, None)
    _plugin_dirs.pop(plugin_id, None)
    for name in [m for m, o in _module_owner.items() if o == plugin_id]:
        for key in [k for k in sys.modules if k == name or k.startswith(name + ".")]:
            del sys.modules[key]
        del _module_owner[name]
    vendor = _vendor.pop(plugin_id, None)
    if vendor:
        while vendor in sys.path:
            sys.path.remove(vendor)
        prefix = os.path.normcase(os.path.abspath(vendor)) + os.sep
        for key, mod in list(sys.modules.items()):
            path = getattr(mod, "__file__", None)
            if path and os.path.normcase(os.path.abspath(path)).startswith(prefix):
                del sys.modules[key]
    importlib.invalidate_caches()


def ui_event(owner, message):
    """C# calls this for each validated message from the game page."""
    from . import ui
    try:
        msg = json.loads(message)
    except ValueError:
        return
    if owner in _unloaded:
        return
    ui._dispatch(owner, msg)


def unit_menu_open(unit, x, y, alt):
    """C# calls this when a right-click on a unit opens the unit menu."""
    from . import ui
    ui._unit_menu_open(int(unit), float(x), float(y), bool(alt))


def install_mods_menu():
    """Called once by the core after plugins load: the built-in Mods menu."""
    from . import _mods
    invoke("core", 2000, _mods.install)


def warm_data():
    """Called by the core once the game's data tables have loaded: read them before any plugin asks."""
    from . import data
    invoke("core", 10000, data._warm)


def mods_changed():
    """Called by the core at the frame boundary after a plugin's state changed."""
    from . import _mods
    if _mods.installed:
        invoke("core", 2000, _mods.changed)


def friends_joined():
    """Called by the core once this player joined a friend's lobby."""
    from . import _mods
    if _mods.installed:
        invoke("core", 2000, _mods.friends_joined)
    else:
        _mods._joined_early[0] = True


def lobby_changed():
    """Called by the core when the ProLeak lobby changed: the mode cards and the party bar follow it."""
    from . import _mods
    if _mods.installed:
        invoke("core", 2000, _mods.lobby_changed)


def people_changed():
    """Called by the core when a Steam friend's name or state changed: the open invite list follows it."""
    from . import _mods
    if _mods.installed:
        invoke("core", 2000, _mods.people_changed)


def install_asked():
    """Called by the core when the lobby's leader asked this player to install a plugin."""
    from . import _mods
    if _mods.installed:
        invoke("core", 2000, _mods.install_asked)
    else:
        _mods._asked_early[0] = True


# ownership by module

def _owner_for_module(name):
    if not name or not name.startswith(PLUGIN_PACKAGE + "."):
        return None
    pkg = ".".join(name.split(".")[:2])
    return _module_owner.get(pkg)


def owner_of(fn=None):
    """The plugin that owns fn (by its module), else the current call's owner, else the caller's module."""
    if fn is not None:
        owner = _owner_for_module(getattr(fn, "__module__", None))
        if owner:
            return owner
    owner = current_owner.get()
    if owner:
        return owner
    frame = sys._getframe(1)
    while frame is not None:
        owner = _owner_for_module(frame.f_globals.get("__name__"))
        if owner:
            return owner
        frame = frame.f_back
    raise RuntimeError("the ProLeak API can only be used from a plugin")


# blocking-call guards

_thread_state = threading.local()


class short_waits:
    """Lets ProLeak's own code make the short internal waits of handing work to a thread. A
    plugin's code never runs inside it."""

    def __enter__(self):
        _thread_state.short_waits = getattr(_thread_state, "short_waits", 0) + 1

    def __exit__(self, *exc):
        _thread_state.short_waits -= 1


def _in_main_handler():
    return bool(_deadlines) and threading.get_ident() == MAIN_IDENT and not getattr(_thread_state, "short_waits", 0)


_THREAD_START = threading.Thread.start.__code__


def _inside_thread_start():
    """True when threading's own Thread.start is waiting for its new thread (a short internal wait)."""
    frame = sys._getframe(2)
    while frame is not None and frame.f_code.co_filename in _SHIELDED:
        if frame.f_code is _THREAD_START:
            return True
        frame = frame.f_back
    return False


def _guard(owner_obj, name, blocks=lambda *a, **k: True):
    original = getattr(owner_obj, name)

    def guarded(*args, **kwargs):
        if _in_main_handler() and blocks(*args, **kwargs) and not _inside_thread_start():
            raise BlockingCallOnMainThread(
                f"{getattr(owner_obj, '__name__', owner_obj)}.{name} blocks the game; use proleak.tasks.run_in_thread")
        return original(*args, **kwargs)

    guarded.__wrapped__ = original
    setattr(owner_obj, name, guarded)


def _socket_blocks(sock, *args, **kwargs):
    return sock.gettimeout() != 0.0


def _waits(timeout):
    return timeout is None or timeout > 0


class _GuardedLock:
    """Lock wrapper: on a main-thread handler, a lock held elsewhere raises instead of blocking."""

    __slots__ = ("_lock",)

    def __init__(self, lock):
        self._lock = lock

    def acquire(self, blocking=True, timeout=-1):
        if self._lock.acquire(False):
            return True
        if not blocking or timeout == 0:
            return False
        if _in_main_handler() and not _inside_thread_start():
            raise BlockingCallOnMainThread("waiting for a lock blocks the game; use proleak.tasks.run_in_thread")
        return self._lock.acquire(blocking, timeout)

    __enter__ = acquire

    def __exit__(self, *exc):
        self._lock.release()

    def release(self):
        self._lock.release()

    def locked(self):
        return self._lock.locked()

    def __getattr__(self, name):
        return getattr(self._lock, name)


def _guard_lock_factory(owner_obj, name):
    make = getattr(owner_obj, name)

    def factory(*args, **kwargs):
        return _GuardedLock(make(*args, **kwargs))

    factory.__wrapped__ = make
    setattr(owner_obj, name, factory)


def _install_guards():
    _guard_lock_factory(threading, "Lock")
    _guard_lock_factory(threading, "RLock")
    _guard(time, "sleep", lambda secs=0, *a, **k: secs > 0)
    _guard(threading.Thread, "join", lambda self, timeout=None: _waits(timeout))
    _guard(threading.Event, "wait", lambda self, timeout=None: _waits(timeout))
    _guard(threading.Condition, "wait", lambda self, timeout=None: _waits(timeout))
    _guard(threading.Semaphore, "acquire",
           lambda self, blocking=True, timeout=None: blocking and _waits(timeout))
    _guard(_queue.Queue, "get", lambda self, block=True, timeout=None: block and _waits(timeout))
    _guard(_queue.Queue, "put", lambda self, item, block=True, timeout=None: block and _waits(timeout))
    for name in ("connect", "accept", "recv", "recv_into", "recvfrom", "send", "sendall", "sendto"):
        _guard(socket.socket, name, _socket_blocks)
    _guard(select, "select", lambda r, w, x, timeout=None: timeout is None or timeout > 0)
    _guard(subprocess.Popen, "wait")
    _guard(subprocess.Popen, "communicate")
    _guard(subprocess, "run")
    _guard(builtins, "input")


# import guard

_BLOCKED_ROOTS = frozenset({
    "clr", "clr_loader", "pythonnet", "Python", "System", "Microsoft", "Mono", "UnityEngine",
    "Unity", "Assets", "aag", "HarmonyLib", "BepInEx", "ProLeak", "Coherent", "DarkRift",
})


def _plugin_name(name):
    return bool(name) and name.startswith(PLUGIN_PACKAGE + ".")


def _refuse(name):
    raise ImportError(f"'{name}' is not available to plugins; use proleak.advanced for .NET access")


def _install_import_guard():
    original_import = builtins.__import__
    original_import_module = importlib.import_module

    def guarded_import(name, globals=None, locals=None, fromlist=(), level=0):
        if level == 0 and globals and _plugin_name(globals.get("__name__")):
            if name.partition(".")[0] in _BLOCKED_ROOTS:
                _refuse(name)
        return original_import(name, globals, locals, fromlist, level)

    def guarded_import_module(name, package=None):
        caller = sys._getframe(1).f_globals.get("__name__")
        if _plugin_name(caller) and not name.startswith(".") and name.partition(".")[0] in _BLOCKED_ROOTS:
            _refuse(name)
        return original_import_module(name, package)

    builtins.__import__ = guarded_import
    importlib.import_module = guarded_import_module


def plugin_needs(directory):
    """What a plugin folder needs from ProLeak, as JSON: [{need, because}] (see _needs)."""
    from . import _needs
    return json.dumps(_needs.of_plugin(str(directory)))


def plugin_api_key():
    """The key plugin needs are stored under (see _needs.api_key)."""
    from . import _needs
    return _needs.api_key()
