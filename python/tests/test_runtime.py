import concurrent.futures
import pathlib
import socket
import subprocess
import sys
import threading
import time

import pytest

from proleak import _runtime
from proleak.errors import BlockingCallOnMainThread, PluginTimeout, WrongThread


def spin():
    while True:
        pass


def spin_for(seconds):
    end = time.perf_counter() + seconds
    while time.perf_counter() < end:
        pass


def test_busy_handler_is_interrupted_within_budget(bridge):
    start = time.perf_counter()
    with pytest.raises(PluginTimeout):
        _runtime.invoke("p.a", 50, spin)
    assert time.perf_counter() - start < 0.5


def test_interpreter_is_healthy_after_a_timeout(bridge):
    with pytest.raises(PluginTimeout):
        _runtime.invoke("p.a", 30, spin)
    assert _runtime.invoke("p.a", 50, lambda: 1 + 1) == 2


def test_fast_call_returns_and_no_late_interrupt(bridge):
    for _ in range(200):
        assert _runtime.invoke("p.a", 50, lambda: "ok") == "ok"
    time.sleep(0.1)   # outside invoke: allowed, and no stray PluginTimeout lands here


def test_nested_call_keeps_the_tighter_deadline(bridge):
    def outer():
        return _runtime.invoke("p.b", 10_000, spin)

    start = time.perf_counter()
    with pytest.raises(PluginTimeout):
        _runtime.invoke("p.a", 50, outer)
    assert time.perf_counter() - start < 0.5


def test_nested_timeout_charges_an_outer_call_that_keeps_running(bridge):
    def outer():
        try:
            _runtime.invoke("p.b", 10_000, spin)
        except PluginTimeout:
            pass
        x = 0
        for _ in range(200_000):   # keeps running bytecode past the outer deadline
            x += 1
        return "survived"

    with pytest.raises(PluginTimeout):
        _runtime.invoke("p.a", 50, outer)


def test_entries_left_by_a_skipped_disarm_are_dropped(bridge):
    _runtime._deadlines.append(_runtime._NEVER)   # what a PluginTimeout inside cleanup leaves
    assert _runtime.invoke("p.a", 50, lambda: len(_runtime._deadlines)) == 1
    assert _runtime._deadlines == []
    time.sleep(0.001)   # guards are inactive again outside handlers


def test_a_call_cut_short_by_its_callers_budget_gets_a_caller_timeout(bridge):
    seen = []

    def outer():
        try:
            _runtime.invoke("core", 10_000, spin)
        except PluginTimeout as e:
            seen.append(type(e))

    with pytest.raises(PluginTimeout) as caught:
        _runtime.invoke("p.a", 50, outer)
    assert caught.type is PluginTimeout
    assert seen == [_runtime.CallerTimeout]


def test_a_caller_is_not_charged_for_a_call_that_ran_out_of_its_own_budget(bridge):
    def outer():
        try:
            _runtime.invoke("p.b", 50, spin)
        except PluginTimeout as e:
            return type(e)

    assert _runtime.invoke("core", 10_000, outer) is PluginTimeout


def test_a_slow_handler_finishes_and_its_time_is_told(bridge):
    done = []

    def slow():
        spin_for(0.12)
        done.append(True)
    _runtime.run_reported("p.b", "timer", slow)
    assert done and not bridge.errors
    (owner, what, ms), = bridge.took
    assert owner == "p.b" and what.endswith("slow") and ms >= 120


def test_a_quick_handler_and_one_inside_anothers_call_are_not_told(bridge):
    _runtime.run_handler("p.b", 2000, lambda: None)
    _runtime.invoke("p.a", 2000, lambda: _runtime.run_handler("p.b", 2000, lambda: spin_for(0.03)))
    assert bridge.took == []


def test_run_reported_leaves_a_callers_timeout_unreported(bridge):
    with pytest.raises(PluginTimeout):
        _runtime.invoke("p.a", 50, lambda: _runtime.run_reported("p.b", "timer", spin))
    assert [e for e in bridge.errors if e[0] == "p.b"] == []


def test_run_reported_reports_a_call_that_ran_out_of_its_own_budget(bridge):
    bridge.stop_ms = 50
    _runtime.invoke("core", 10_000, lambda: _runtime.run_reported("p.b", "timer", spin))
    owner, where, _, timeout = bridge.errors[-1]
    assert (owner, where, timeout) == ("p.b", "timer", True)


def test_interrupts_hold_off_in_the_runtimes_own_code(bridge):
    assert not _runtime.invoke("p.a", 50, lambda: _runtime._interruptible(sys._getframe(1)))


def test_interrupts_land_in_a_plugins_code(bridge):
    assert _runtime.invoke("p.a", 50, lambda: _runtime._interruptible(sys._getframe()))


STORM = """
import faulthandler, sys, threading, time
sys.path[:0] = [sys.argv[1]]
faulthandler.dump_traceback_later(20, exit=True)
from proleak import _runtime
from tests.fakes import FakeBridge
_runtime.install(FakeBridge(), route_stdio=False)
lock = threading.Lock()

def nested():
    with lock:
        sum(range(50))

def retry_forever():
    end = time.perf_counter() + 0.5
    while time.perf_counter() < end:
        try:
            _runtime.invoke("core", 1000, nested)
        except BaseException:
            pass

stop = time.perf_counter() + 2
while time.perf_counter() < stop:
    try:
        _runtime.invoke("p.a", 20, retry_forever)
    except BaseException:
        pass
    assert not _runtime._cv._lock.locked() and not lock.locked()
print("unwound")
"""


def test_a_plugin_that_swallows_its_interrupts_never_leaves_a_lock_held():
    # The watchdog hits a call that swallowed its interrupt again every few ms, into whatever the
    # main thread runs, nested handlers' locks included. A lock left held would freeze the game.
    root = pathlib.Path(__file__).resolve().parents[1]
    run = subprocess.run([sys.executable, "-I", "-c", STORM, str(root)], capture_output=True, text=True, timeout=60)
    assert run.returncode == 0 and run.stdout.strip() == "unwound", run.stderr[-2000:]


def test_owner_is_set_during_invoke(bridge):
    seen = _runtime.invoke("p.a", 50, lambda: _runtime.current_owner.get())
    assert seen == "p.a"
    assert _runtime.current_owner.get() is None


@pytest.mark.parametrize("call", [
    lambda: time.sleep(0.01),
    lambda: threading.Event().wait(0.01),
    lambda: threading.Thread(target=lambda: None).join(),
    lambda: socket.socket().connect(("127.0.0.1", 9)),
    lambda: concurrent.futures.Future().result(),
])
def test_blocking_calls_refused_inside_main_thread_handlers(bridge, call):
    with pytest.raises(BlockingCallOnMainThread):
        _runtime.invoke("p.a", 1000, call)


def test_blocking_calls_allowed_on_other_threads_and_outside_handlers(bridge):
    errors = []

    def worker():
        try:
            time.sleep(0.01)
            threading.Event().wait(0.01)
        except BaseException as e:   # noqa: BLE001
            errors.append(e)

    t = threading.Thread(target=worker)
    t.start()
    t.join()
    assert errors == []
    time.sleep(0.001)
    _runtime.invoke("p.a", 50, lambda: time.sleep(0))   # zero sleep is a yield, allowed


def test_starting_a_thread_in_a_handler_is_allowed(bridge):
    done = []
    t = _runtime.invoke("p.a", 1000, lambda: threading.Thread(target=lambda: done.append(1)) )
    _runtime.invoke("p.a", 1000, t.start)
    t.join()
    assert done == [1]


def test_starting_a_thread_in_a_handler_is_allowed_where_the_library_is_zipped():
    # The game's Python has its library in a zip: code there names its file without a folder.
    script = """
import pathlib, sys, sysconfig, types
path = pathlib.Path(sysconfig.get_path("stdlib")) / "threading.py"
threading = types.ModuleType("threading")
threading.__file__ = str(path)
sys.modules["threading"] = threading
exec(compile(path.read_text(), "threading.py", "exec"), threading.__dict__)
from proleak import _runtime
from proleak.errors import BlockingCallOnMainThread
from tests.fakes import FakeBridge
_runtime.install(FakeBridge(), route_stdio=False)
done = []
thread = threading.Thread(target=done.append, args=(1,))
_runtime.invoke("p.a", 1000, thread.start)
thread.join()
assert done == [1]
try:
    _runtime.invoke("p.a", 1000, threading.Event().wait, 0.01)
except BlockingCallOnMainThread:
    print("passed")
"""
    root = pathlib.Path(__file__).resolve().parent.parent
    ran = subprocess.run([sys.executable, "-c", script], cwd=root, capture_output=True, text=True, timeout=30)
    assert ran.stdout.strip() == "passed", ran.stderr


def test_a_thread_starting_in_a_handler_may_wait_for_its_locks(bridge):
    thread = threading.Thread(target=lambda: None)
    lock = thread._started._cond._lock
    lock.acquire()
    threading.Timer(0.05, lock.release).start()
    _runtime.invoke("p.a", 1000, thread.start)
    thread.join()


def test_require_main_refuses_on_a_worker_thread(bridge):
    errors = []
    t = threading.Thread(target=lambda: errors.append(_try(lambda: _runtime.require_main("chat.say"))))
    t.start()
    t.join()
    assert isinstance(errors[0], WrongThread)
    _runtime.require_main("chat.say")   # pass on the main thread


def _try(fn):
    try:
        fn()
    except BaseException as e:   # noqa: BLE001
        return e
    return None


def test_report_sends_traceback_and_timeout_flag(bridge):
    try:
        raise ValueError("bad")
    except ValueError as e:
        _runtime.report("p.a", "timer", e)
    owner, where, tb, timeout = bridge.errors[-1]
    assert (owner, where, timeout) == ("p.a", "timer", False)
    assert "ValueError: bad" in tb


def test_handler_that_swallows_the_timeout_is_still_charged(bridge):
    def swallow():
        end = time.perf_counter() + 0.3
        while time.perf_counter() < end:
            try:
                while True:
                    pass
            except BaseException: # noqa: BLE001  (a plugin's catch-all retry loop)
                pass
        return "escaped"

    with pytest.raises(PluginTimeout):
        _runtime.invoke("p.a", 50, swallow)
    assert _runtime.invoke("p.a", 50, lambda: "ok") == "ok"


@pytest.mark.parametrize("make", [
    lambda: threading.Lock(),
    lambda: threading.RLock(),
])
def test_contended_lock_is_refused_in_main_handlers(bridge, make):
    lock = make()
    held = threading.Event()
    done = threading.Event()

    def holder():
        with lock:
            held.set()
            done.wait(2)

    t = threading.Thread(target=holder)
    t.start()
    held.wait(2)
    try:
        with pytest.raises(BlockingCallOnMainThread):
            _runtime.invoke("p.a", 1000, lambda: lock.acquire())
    finally:
        done.set()
        t.join()


def test_uncontended_lock_passes_in_main_handlers(bridge):
    lock = threading.Lock()

    def use():
        with lock:
            return 1

    assert _runtime.invoke("p.a", 1000, use) == 1


def test_barrier_wait_is_refused_in_main_handlers(bridge):
    barrier = threading.Barrier(2)
    with pytest.raises(BlockingCallOnMainThread):
        _runtime.invoke("p.a", 1000, barrier.wait)
