import concurrent.futures
import socket
import threading
import time

import pytest

from proleak import _runtime
from proleak.errors import BlockingCallOnMainThread, PluginTimeout, WrongThread


def spin():
    while True:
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
            except BaseException:  # noqa: BLE001  (a plugin's catch-all retry loop)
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
