import socket
import threading
import time

import pytest

from proleak import _runtime, chat, on, off, plugins, server, settings, tasks, timers
from proleak._events import Event
from proleak.errors import BlockingCallOnMainThread, NotAllowedHere, PostOnlyEvent, WrongThread
from tests.fakes import FakeCtx


def as_plugin(owner, fn):
    """Run fn the way load_plugin runs a module body: on the main thread, owned by `owner`."""
    return _runtime.invoke(owner, 2000, fn)


def test_on_subscribes_with_owner_phase_and_priority(bridge):
    def handler(ev):
        pass

    as_plugin("p.a", lambda: on("chat.send", pre=True, priority=5)(handler))
    owner, event, pre, priority, fn = next(iter(bridge.subscriptions.values()))
    assert (owner, event, pre, priority, fn) == ("p.a", "chat.send", True, 5, handler)
    off(handler)
    assert bridge.subscriptions == {}


def test_pre_on_an_after_only_event_is_refused(bridge):
    def handler(ev):
        pass

    with pytest.raises(PostOnlyEvent, match="wave.ended"):
        as_plugin("p.a", lambda: on("wave.ended", pre=True)(handler))
    as_plugin("p.a", lambda: on("wave.ended")(handler))
    assert [e for _, e, *_ in bridge.subscriptions.values()] == ["wave.ended"]


def test_on_refuses_from_a_worker_thread(bridge):
    errors = []

    def worker():
        try:
            on("chat.send")(lambda ev: None)
        except WrongThread as e:
            errors.append(e)

    t = threading.Thread(target=worker)
    t.start()
    t.join()
    assert len(errors) == 1


def _send(text):
    ctx = FakeCtx(values={"text": text})
    chat._on_send(Event(ctx))
    return ctx


def test_chat_command_swallows_the_message_and_gets_args(bridge):
    got = []
    as_plugin("p.a", lambda: chat.command("hello", lambda cmd: got.append((cmd.name, cmd.args, cmd.raw, cmd.owner))))
    ctx = _send("!hello big world")
    assert ctx.Cancelled
    assert got == [("hello", ["big", "world"], "big world", "p.a")]


def test_unknown_command_and_plain_chat_pass_through(bridge):
    assert not _send("!nobody").Cancelled
    assert not _send("gg wp").Cancelled


def test_conflicting_commands_warn_and_are_reachable_by_namespace(bridge):
    got = []
    as_plugin("p.a", lambda: chat.command("dup", lambda cmd: got.append("a")))
    as_plugin("p.b", lambda: chat.command("dup", lambda cmd: got.append("b")))
    assert any("conflicts" in m for _, level, m in bridge.logs if level == "warning")
    _send("!dup")
    _send("!p.b:dup")
    assert got == ["a", "b"]


def test_command_errors_are_charged_to_the_command_owner(bridge):
    def boom(cmd):
        raise RuntimeError("cmd failed")

    as_plugin("p.c", lambda: chat.command("boom", boom))
    _send("!boom")
    owner, where, tb, timeout = bridge.errors[-1]
    assert owner == "p.c" and "cmd failed" in tb and not timeout


def test_unload_removes_commands(bridge):
    as_plugin("p.d", lambda: chat.command("gone", lambda cmd: None))
    bridge.release_owner("p.d")
    assert not _send("!gone").Cancelled


def test_say_and_gated_send(bridge):
    as_plugin("p.a", lambda: chat.say("local only"))
    assert bridge.said == [("p.a", "local only")]
    bridge.kind = "official_ranked"
    with pytest.raises(NotAllowedHere):
        as_plugin("p.a", lambda: chat.send("hi"))
    bridge.kind = "local"
    as_plugin("p.a", lambda: chat.send("hi"))
    assert bridge.sent == [("p.a", "hi")]


def test_timers_run_on_tick_and_stop_on_unload(bridge):
    hits = []
    as_plugin("p.t", lambda: timers.every(0.01, lambda: hits.append("every")))
    as_plugin("p.t", lambda: timers.after(0.01, lambda: hits.append("after")))
    as_plugin("p.t", lambda: timers.on_frame(lambda: hits.append("frame")))
    assert bridge.needs_tick
    time.sleep(0.02)
    _runtime.tick(1)
    assert sorted(hits) == ["after", "every", "frame"]
    bridge.release_owner("p.t")
    hits.clear()
    time.sleep(0.02)
    _runtime.tick(2)
    assert hits == []
    assert not bridge.needs_tick


def test_timer_cancel(bridge):
    hits = []
    t = as_plugin("p.t2", lambda: timers.every(0.0, lambda: hits.append(1)))
    t.cancel()
    _runtime.tick(1)
    assert hits == []


def test_run_in_thread_waits_out_a_worker_holding_its_lock(bridge):
    def handler():
        fut = tasks.run_in_thread(lambda: 7)
        with pytest.raises(BlockingCallOnMainThread):
            time.sleep(0.01)
        return fut

    as_plugin("p.busy", lambda: tasks.run_in_thread(int)).result(2)
    lock = tasks._pools["p.busy"]._idle_semaphore._cond._lock   # a worker takes it as it finishes
    lock.acquire()
    threading.Timer(0.05, lock.release).start()
    assert as_plugin("p.busy", lambda: _runtime.invoke("p.busy", 1000, handler)).result(2) == 7


def test_spawn_starts_its_loop_in_a_handler_where_socket_pairs_connect(bridge, monkeypatch):
    # Windows has no socketpair of its own: Python connects two sockets.
    monkeypatch.setattr(socket, "socketpair", socket._fallback_socketpair)
    monkeypatch.setattr(tasks, "_loop", None)

    async def answer():
        return 7

    fut = as_plugin("p.loop", lambda: _runtime.invoke("p.loop", 1000, lambda: tasks.spawn(answer())))
    assert fut.result(2) == 7
    tasks._loop.call_soon_threadsafe(tasks._loop.stop)


def test_run_in_thread_attributes_owner_and_stops_on_unload(bridge):
    fut = as_plugin("p.w", lambda: tasks.run_in_thread(lambda: _runtime.current_owner.get()))
    assert fut.result(timeout=2) == "p.w"
    started = threading.Event()

    def forever():
        started.set()
        while True:
            pass

    fut = as_plugin("p.w", lambda: tasks.run_in_thread(forever))
    started.wait(2)
    bridge.release_owner("p.w")
    with pytest.raises(BaseException):
        fut.result(timeout=2)


def test_call_soon_main_runs_on_the_next_tick_from_any_thread(bridge):
    hits = []
    def from_worker():
        _runtime.current_owner.set("p.m")   # a plugin's own thread would resolve its owner by module
        tasks.call_soon_main(lambda: hits.append(threading.get_ident()))

    threading.Thread(target=from_worker).start()
    time.sleep(0.05)
    assert bridge.needs_tick
    _runtime.tick(1)
    assert hits == [threading.get_ident()]


def test_queued_main_work_of_an_unloaded_plugin_is_dropped(bridge):
    hits = []
    as_plugin("p.x", lambda: tasks.call_soon_main(lambda: hits.append(1)))
    _runtime._unloaded.add("p.x")
    _runtime.tick(1)
    assert hits == []
    _runtime._unloaded.discard("p.x")


def test_spawn_runs_coroutines_and_attributes_owner(bridge):
    async def who():
        return _runtime.current_owner.get()

    fut = as_plugin("p.s", lambda: tasks.spawn(who()))
    assert fut.result(timeout=2) == "p.s"


def test_server_kind_is_live(bridge):
    assert server.kind == "menu"
    bridge.kind = "local"
    assert server.kind == server.LOCAL
    assert server.allows("actions")
    bridge.kind = "official_ranked"
    with pytest.raises(NotAllowedHere):
        server.require("actions")
    server.require("observe")


def test_settings_read_and_write(bridge):
    bridge.settings["p.s"] = {"refresh": 60}
    assert as_plugin("p.s", lambda: settings.refresh) == 60
    as_plugin("p.s", lambda: settings.set("refresh", 120))
    assert bridge.settings["p.s"]["refresh"] == 120
    assert as_plugin("p.s", lambda: settings.get("missing", 3)) == 3


def test_reload_requests_self(bridge):
    as_plugin("p.r", plugins.reload)
    assert bridge.reloads == [("p.r", "p.r")]


def test_command_with_send_true_reaches_the_server_and_still_runs(bridge):
    got = []
    as_plugin("p.a", lambda: chat.command("shout", lambda cmd: got.append(cmd.args), send=True))
    ctx = _send("!shout hi all")
    assert not ctx.Cancelled
    assert got == [["hi", "all"]]


def test_say_and_reply_color_the_line(bridge):
    as_plugin("p.a", lambda: chat.say("started", color="#33ff33"))
    as_plugin("p.a", lambda: chat.say("plain"))
    assert bridge.said[-2:] == [("p.a", "|c(33ff33):started|r"), ("p.a", "plain")]
    as_plugin("p.a", lambda: chat.command("col", lambda cmd: cmd.reply("ok", color="ffcc00")))
    _send("!col")
    assert bridge.said[-1] == ("p.a", "|c(ffcc00):ok|r")


def test_a_colored_line_keeps_its_marked_stretches_in_their_own_colour(bridge):
    gold = chat.colored("Tommy", "#FFE991")
    assert gold == "|c(ffe991):Tommy|r"
    as_plugin("p.a", lambda: chat.say(f"Beaten by {gold}, score {chat.colored(73, '8ff110')}.", color="#60cbdd"))
    assert bridge.said[-1] == ("p.a", "|c(60cbdd):Beaten by |r|c(ffe991):Tommy|r|c(60cbdd):, score |r|c(8ff110):73|r|c(60cbdd):.|r")
    as_plugin("p.a", lambda: chat.say(gold, color="#60cbdd"))
    assert bridge.said[-1] == ("p.a", "|c(ffe991):Tommy|r")
    with pytest.raises(ValueError):
        chat.colored("x", "gold")


@pytest.mark.parametrize("color", ["red", "#12345", "zzzzzz", "#1234567"])
def test_bad_colors_are_refused(bridge, color):
    with pytest.raises(ValueError):
        as_plugin("p.a", lambda: chat.say("x", color=color))


def _handler_for(bridge, owner, event):
    return [s[4] for s in bridge.subscriptions.values() if s[0] == owner and s[1] == event][-1]


def test_field_filters_call_the_handler_only_for_matching_dispatches(bridge):
    from proleak import _runtime, on
    from proleak._events import Event
    from tests.fakes import FakeCtx
    got = []
    _runtime.invoke("p.flt", 2000, lambda: on("phase.changed", phase="build")(lambda ev: got.append(ev.wave)))
    handler = _handler_for(bridge, "p.flt", "phase.changed")
    handler(Event(FakeCtx(name="phase.changed", values={"phase": "fight", "wave": 3}, phase="Post", types={"wave": "Integer"})))
    handler(Event(FakeCtx(name="phase.changed", values={"phase": "build", "wave": 4}, phase="Post", types={"wave": "Integer"})))
    assert got == [4]
    bridge.release_owner("p.flt")


def test_a_filter_the_event_can_never_match_is_refused_as_it_registers(bridge):
    import pytest
    from proleak import _runtime, on
    for event, fields, said in (("unit.built", {"plaer": 1}, "has no field 'plaer'"),
                                ("phase.changed", {"phase": 3}, "never 3"),
                                ("unit.built", {"player": "one"}, "never 'one'")):
        with pytest.raises(ValueError, match=said):
            _runtime.invoke("p.flt", 2000, lambda: on(event, **fields)(lambda ev: None))
    assert not [s for s in bridge.subscriptions.values() if s[0] == "p.flt"]


def test_mine_keeps_what_i_sent_and_mine_false_the_others(bridge):
    import json
    from proleak import _runtime, on
    from proleak._events import Event
    from tests import worlddata
    from tests.fakes import FakeCtx
    bridge.world = json.dumps(worlddata.frame())
    bridge.local = 1
    got = []
    _runtime.invoke("p.mn", 2000, lambda: on("mercenary.sent", mine=True)(lambda ev: got.append(("mine", int(ev.target)))))
    _runtime.invoke("p.mn", 2000, lambda: on("mercenary.sent", mine=False)(lambda ev: got.append(("theirs", int(ev.target)))))
    handlers = [s[4] for s in bridge.subscriptions.values() if s[0] == "p.mn"]
    for sender, target in ((1, 5), (5, 1)):
        for h in handlers:
            h(Event(FakeCtx(name="mercenary.sent", values={"sender": sender, "target": target, "type": "snail_unit_id", "wave": 3},
                            phase="Post", refers={"sender": "player", "target": "player"},
                            types={"sender": "Integer", "target": "Integer", "wave": "Integer"})))
    assert got == [("mine", 5), ("theirs", 1)]
    bridge.release_owner("p.mn")


def test_mine_is_refused_where_no_player_is_named_and_on_the_server(bridge):
    import pytest
    from proleak import _runtime, modes, on
    with pytest.raises(ValueError, match="unit.died names no player"):
        _runtime.invoke("p.mn", 2000, lambda: on("unit.died", mine=True)(lambda ev: None))
    with pytest.raises(ValueError, match="mine is True or False"):
        _runtime.invoke("p.mn", 2000, lambda: on("unit.built", mine=1)(lambda ev: None))
    with pytest.raises(ValueError, match="a server event has no me"):
        modes.on("unit.spawned", mine=True)(lambda ev: None)
