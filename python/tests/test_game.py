from proleak import _runtime, game, ui


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def test_unit_reads_and_nameplate_is_owned(bridge):
    bridge.units = {7: {"id": 7, "type": "gargoyle_unit_id", "owner": 1, "x": 1.0, "z": 2.0, "alive": True}}
    assert as_plugin("p.g", lambda: game.unit(7))["type"] == "gargoyle_unit_id"
    assert as_plugin("p.g", lambda: game.unit(9)) is None
    plate = as_plugin("p.g", lambda: ui.nameplate(7, "kidev", color="#33ff33"))
    assert bridge.plates[-1][:3] == ("p.g", 7, "kidev")
    plate.remove()
    assert bridge.plates_removed


def test_a_nameplate_can_add_its_text_to_the_unit_name(bridge):
    as_plugin("p.g2", lambda: ui.nameplate(7, "plain"))
    assert bridge.plates[-1][5] is False
    as_plugin("p.g2", lambda: ui.nameplate(8, "kidev", name_suffix=True))
    assert bridge.plates[-1][5] is True


def test_a_nameplate_spacing_defaults_above_the_health_bar(bridge):
    as_plugin("p.g3", lambda: ui.nameplate(7, "up"))
    assert bridge.plates[-1][6] == 16.0


def test_the_game_version_and_what_runs_on_it(bridge):
    assert game.version() == "26.9"
    assert game.built_for() == "26.9"
    assert game.available("unit.died") is True
    bridge.unavailable["unit.died"] = "`UnitApi::KillUnit` changed (its code or signature changed)"
    assert game.available("unit.died") == "`UnitApi::KillUnit` changed (its code or signature changed)"


def _start_handlers(bridge, owner):
    return [s[4] for s in bridge.subscriptions.values() if s[0] == owner and s[1] == "game.started"]


def test_on_start_runs_as_each_game_starts(bridge):
    from proleak import timers
    from tests.fakes import FakeCtx
    from proleak._events import Event
    bridge.world = None
    runs = []
    as_plugin("p.s", lambda: game.on_start(lambda: runs.append("start")))
    timers._run_due()
    assert runs == []
    for handler in _start_handlers(bridge, "p.s"):
        handler(Event(FakeCtx(name="game.started", values={"tick": 0}, phase="Post")))
    assert runs == ["start"]
    bridge.release_owner("p.s")


def test_on_start_catches_up_with_a_game_already_on_at_the_next_frame(bridge):
    import json
    from proleak import timers
    from tests import worlddata
    bridge.world = json.dumps(worlddata.frame())
    runs = []
    as_plugin("p.s", lambda: game.on_start(lambda: runs.append("start")))
    assert runs == []
    timers._run_due()
    timers._run_due()
    assert runs == ["start"]
    bridge.release_owner("p.s")


def _fire(bridge, owner, event, values):
    from tests.fakes import FakeCtx
    from proleak._events import Event
    for sub in [v for v in bridge.subscriptions.values() if v[0] == owner and v[1] == event]:
        sub[4](Event(FakeCtx(name=event, values=values, phase="Post", types={"wave": "Integer"})))


def test_phase_helpers_run_only_for_their_phase(bridge):
    runs = []
    as_plugin("p.ph", lambda: game.on_build_phase(lambda: runs.append("build")))
    as_plugin("p.ph", lambda: game.on_fight_phase(lambda: runs.append("fight")))
    _fire(bridge, "p.ph", "phase.changed", {"phase": "fight", "wave": 1})
    _fire(bridge, "p.ph", "phase.changed", {"phase": "build", "wave": 2})
    assert runs == ["fight", "build"]
    bridge.release_owner("p.ph")


def test_on_end_runs_as_the_game_ends(bridge):
    runs = []
    as_plugin("p.end", lambda: game.on_end(lambda: runs.append("end")))
    _fire(bridge, "p.end", "game.started", {"tick": 0})
    assert runs == []
    _fire(bridge, "p.end", "game.ended", {"result": "won", "wave": 3})
    assert runs == ["end"]
    bridge.release_owner("p.end")
