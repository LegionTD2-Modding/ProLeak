import pytest

from proleak import _runtime, camera, input as pl_input, world


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def test_key_registers_a_watch_and_filters_modifiers(bridge):
    got = []
    as_plugin("p.k", lambda: pl_input.key("F", lambda ev: got.append(ev.key), ctrl=True))
    assert ("p.k", "F") in bridge.keys
    sub = [s for s in bridge.subscriptions.values() if s[0] == "p.k" and s[1] == "input.key"][0]
    from tests.fakes import FakeCtx
    from proleak._events import Event
    sub[4](Event(FakeCtx(name="input.key", values={"key": "F", "ctrl": False, "shift": False, "alt": False})))
    sub[4](Event(FakeCtx(name="input.key", values={"key": "F", "ctrl": True, "shift": False, "alt": False})))
    assert got == ["F"]
    bridge.release_owner("p.k")
    assert ("p.k", "F") not in bridge.keys


def test_the_camera_moves_from_code_on_every_server(bridge):
    for kind in ("official_ranked", "official_casual", "local"):
        bridge.kind = kind
        as_plugin("p.c", lambda: camera.set(yaw=90))
        assert bridge.camera_set[-1]["yaw"] == 90
        as_plugin("p.c", lambda: camera.focus_unit(3))
        as_plugin("p.c", camera.reset)
        as_plugin("p.c", camera.invert)
        assert bridge.inverted is True
    assert bridge.camera_moves == 6
    assert as_plugin("p.c", camera.get)["fov"] == 60


def test_pov_works_on_every_server_and_needs_a_unit(bridge):
    for kind in ("official_ranked", "official_casual"):
        bridge.kind = kind
        as_plugin("p.v", lambda: camera.pov(7)).end()
    bridge.kind = "local"
    with pytest.raises(ValueError):
        as_plugin("p.v", lambda: camera.pov(3))
    view = as_plugin("p.v", lambda: camera.pov(7, offset=(0.1, -0.2, 0.3), pitch=12, show_unit=True))
    assert bridge.pov_view == {"right": 0.1, "up": -0.2, "forward": 0.3, "pitch": 12.0, "show_unit": True}
    assert view.alive and view.anchor == "head" and view.type == "peewee_unit_id"


def test_pov_offset_changes_while_it_lasts(bridge):
    bridge.kind = "local"
    view = as_plugin("p.v", lambda: camera.pov(7))
    assert view.offset == (0.0, 0.0, 0.0)
    as_plugin("p.v", lambda: setattr(view, "offset", (0, 0.5, 0)))
    as_plugin("p.v", lambda: setattr(view, "pitch", -10))
    assert bridge.pov_view == {"right": 0.0, "up": 0.5, "forward": 0.0, "pitch": -10.0, "show_unit": False}
    assert view.offset == (0.0, 0.5, 0.0)
    with pytest.raises(ValueError):
        as_plugin("p.v", lambda: setattr(view, "offset", (1, 2)))


def test_pov_ends_by_hand_or_with_the_plugin(bridge):
    bridge.kind = "local"
    view = as_plugin("p.v", lambda: camera.pov(7))
    as_plugin("p.v", view.end)
    assert not view.alive
    as_plugin("p.v", view.end)                           # ending twice is fine
    with pytest.raises(ValueError):
        as_plugin("p.v", lambda: setattr(view, "offset", (0, 1, 0)))
    view = as_plugin("p.v", lambda: camera.pov(7))
    bridge.release_owner("p.v")
    assert not view.alive


def test_pov_is_held_by_one_plugin_at_a_time(bridge):
    bridge.kind = "local"
    as_plugin("p.v", lambda: camera.pov(7))
    with pytest.raises(ValueError, match="p.v"):
        as_plugin("p.w", lambda: camera.pov(7))
    bridge.release_owner("p.v")


def test_third_person_orbits_the_unit(bridge):
    bridge.kind = "local"
    view = as_plugin("p.v", lambda: camera.third_person(7, distance=8, pitch=30))
    assert bridge.pov_view == {"mode": "third", "distance": 8.0, "pitch": 30.0, "show_unit": True, "orbit": True,
                               "mouse_look": False, "game_keys": True}
    assert view.mode == "third" and view.yaw is None
    bridge.pov_orbit = {"yaw": 90.0, "distance": 4.0}          # the player turned it with the mouse
    assert (view.yaw, view.distance) == (90.0, 4.0)
    as_plugin("p.v", lambda: setattr(view, "pitch", 10))
    assert bridge.pov_view == {"mode": "third", "distance": 4.0, "yaw": 90.0, "pitch": 10.0, "show_unit": True,
                               "orbit": True, "mouse_look": False, "game_keys": True}


def test_mouse_look_is_asked_for_and_kept_when_the_view_changes(bridge):
    bridge.kind = "local"
    view = as_plugin("p.v", lambda: camera.third_person(7, mouse_look=True))
    assert bridge.pov_view["mouse_look"] is True and view.mouse_look
    as_plugin("p.v", lambda: setattr(view, "distance", 9))
    assert bridge.pov_view["mouse_look"] is True
    as_plugin("p.v", lambda: setattr(view, "mouse_look", False))
    assert bridge.pov_view["mouse_look"] is False
    first = as_plugin("p.v", lambda: camera.pov(7))
    with pytest.raises(ValueError, match="third person"):
        as_plugin("p.v", lambda: first.mouse_look)
    bridge.release_owner("p.v")


def test_a_view_can_hold_the_games_hotkeys_and_keeps_them_held_when_it_changes(bridge):
    bridge.kind = "local"
    view = as_plugin("p.v", lambda: camera.third_person(7, game_keys=False))
    assert bridge.pov_view["game_keys"] is False and bridge.pov_view["mouse_look"] is False
    as_plugin("p.v", lambda: setattr(view, "distance", 9))
    assert bridge.pov_view["game_keys"] is False
    bridge.release_owner("p.v")


def test_held_reads_a_key_on_any_server(bridge):
    bridge.kind = "official_casual"
    bridge.held.add("W")
    assert as_plugin("p.h", lambda: pl_input.held("W")) is True
    assert as_plugin("p.h", lambda: pl_input.held("Mouse1")) is False
    bridge.held.clear()


def test_offsets_belong_to_first_person_and_distance_to_third(bridge):
    bridge.kind = "local"
    third = as_plugin("p.v", lambda: camera.third_person(7))
    with pytest.raises(ValueError, match="first person"):
        as_plugin("p.v", lambda: setattr(third, "offset", (0, 1, 0)))
    first = as_plugin("p.v", lambda: camera.pov(7))
    with pytest.raises(ValueError, match="third person"):
        as_plugin("p.v", lambda: setattr(first, "distance", 3))
    assert first.mode == "first"


def test_first_person_can_look_around_in_a_cone(bridge):
    bridge.kind = "local"
    view = as_plugin("p.v", lambda: camera.pov(7, look=(90, 60)))
    assert (bridge.pov_view["look_h"], bridge.pov_view["look_v"]) == (90.0, 60.0)
    assert view.look == (90.0, 60.0)
    as_plugin("p.v", lambda: setattr(view, "look", (120, 0)))
    assert (bridge.pov_view["look_h"], bridge.pov_view["look_v"]) == (120.0, 0.0)
    with pytest.raises(ValueError):
        as_plugin("p.v", lambda: setattr(view, "look", (1,)))
    third = as_plugin("p.v", lambda: camera.third_person(7))
    with pytest.raises(ValueError, match="first person"):
        as_plugin("p.v", lambda: setattr(third, "look", (90, 90)))


def test_the_overview_needs_no_capability_and_turns_on_and_off(bridge):
    bridge.kind = "official_casual"
    as_plugin("p.o", camera.overview)
    assert as_plugin("p.o", camera.is_overview) is True
    as_plugin("p.o", lambda: camera.overview(False))
    assert as_plugin("p.o", camera.is_overview) is False



def test_a_split_is_made_and_its_panes_pointed_from_code_on_every_server(bridge):
    bridge.kind = "official_ranked"
    lanes, king = as_plugin("p.s", lambda: camera.split(2, follow_mouse=True))
    assert bridge.follows_mouse is True
    as_plugin("p.s", lambda: king.look_at(x=22, z=48))
    assert (king.x, king.z) == (22, 48)
    as_plugin("p.s", camera.unsplit)
    bridge.kind = "local"
    lanes, king = as_plugin("p.s", lambda: camera.split(2))
    assert (lanes.index, king.index) == (0, 1)
    assert king.area == (0.5, 0.0, 0.5, 1.0)
    as_plugin("p.s", lambda: king.look_at(x=22, z=48, zoom=23))
    assert (king.x, king.z, king.zoom) == (22, 48, 23)
    as_plugin("p.s", lambda: lanes.show(8, 77, 37, 92))
    assert (lanes.x, lanes.z) == (22.5, 84.5)
    as_plugin("p.s", camera.unsplit)
    assert not king.alive
    as_plugin("p.s", camera.unsplit)


def test_a_grid_is_in_reading_order_and_at_most_four_panes(bridge):
    bridge.kind = "local"
    panes = as_plugin("p.s", lambda: camera.split(2, 2))
    assert [p.area[:2] for p in panes] == [(0.0, 0.0), (0.5, 0.0), (0.0, 0.5), (0.5, 0.5)]
    with pytest.raises(ValueError):
        as_plugin("p.s", lambda: camera.split(3, 2))
    as_plugin("p.s", camera.unsplit)


def test_the_mouse_is_read_anywhere_with_its_pane_and_map_point(bridge):
    bridge.kind = "official_ranked"
    m = as_plugin("p.m", camera.mouse)
    assert (m["pane"], m["map"]) == (1, (22.5, 48.0))
    assert (m["unit"], m["over_hud"], m["aiming"]) == (None, False, True)
    bridge.kind = "local"
    lanes, king = as_plugin("p.m", lambda: camera.split(2))
    assert (lanes.has_controls, king.has_controls) == (True, False)
    as_plugin("p.m", camera.unsplit)


def test_a_unit_tells_whether_it_can_walk_to_a_point(bridge):
    bridge.kind = "official_ranked"
    bridge.reaching = {7}
    reach = lambda unit, x: as_plugin("p.r", lambda: world.Unit(unit, 1).can_reach(x, 80))  # noqa: E731
    assert (reach(7, 12.0), reach(7, 60.0), reach(8, 12.0)) == (True, False, False)


def test_camera_invert_turns_the_games_inverted_camera_on_and_off(bridge):
    bridge.kind = "local"
    _runtime.invoke("p.test", 2000, lambda: camera.invert())
    assert bridge.inverted is True
    _runtime.invoke("p.test", 2000, lambda: camera.invert(False))
    assert bridge.inverted is False


def test_end_view_ends_the_view_the_plugin_holds_even_without_its_handle(bridge):
    bridge.kind = "local"
    assert as_plugin("p.v", camera.end_view) is False
    as_plugin("p.v", lambda: camera.pov(7))          # the handle is dropped, as a timed-out handler drops it
    assert as_plugin("p.other", camera.end_view) is False
    assert bridge.pov is not None
    assert as_plugin("p.v", camera.end_view) is True
    assert bridge.pov is None


def _key_event(key):
    from tests.fakes import FakeCtx
    from proleak._events import Event
    return Event(FakeCtx(name="input.key", values={"key": key, "ctrl": False, "shift": False, "alt": False}))


def test_a_key_setting_is_watched_and_followed_as_it_changes(bridge):
    from proleak import settings
    got = []
    key = as_plugin("p.ks", lambda: settings.add("toggle_key", "F7", type="key"))
    as_plugin("p.ks", lambda: pl_input.key(key, lambda ev: got.append(ev.key)))
    sub = [s for s in bridge.subscriptions.values() if s[0] == "p.ks" and s[1] == "input.key"][0]
    assert ("p.ks", "F7") in bridge.keys
    as_plugin("p.ks", lambda: setattr(key, "value", "F8"))
    assert ("p.ks", "F8") in bridge.keys and ("p.ks", "F7") not in bridge.keys
    sub[4](_key_event("F7"))
    sub[4](_key_event("F8"))
    assert got == ["F8"]
    as_plugin("p.ks", lambda: setattr(key, "value", "F8"))
    assert ("p.ks", "F8") in bridge.keys
    bridge.release_owner("p.ks")
    assert ("p.ks", "F8") not in bridge.keys


def test_view_is_the_unit_view_the_plugin_holds_until_it_ends(bridge):
    bridge.kind = "local"
    assert as_plugin("p.vw", camera.view) is None
    pov = as_plugin("p.vw", lambda: camera.pov(7))
    assert as_plugin("p.vw", camera.view) is pov
    assert as_plugin("p.other", camera.view) is None
    as_plugin("p.vw", pov.end)
    assert as_plugin("p.vw", camera.view) is None


def test_is_split_follows_the_plugins_own_split(bridge):
    bridge.kind = "local"
    assert as_plugin("p.sp", camera.is_split) is False
    as_plugin("p.sp", lambda: camera.split(2))
    assert as_plugin("p.sp", camera.is_split) is True
    assert as_plugin("p.other", camera.is_split) is False
    as_plugin("p.sp", camera.unsplit)
    assert as_plugin("p.sp", camera.is_split) is False


def test_a_click_can_be_only_on_a_unit_or_only_on_the_ground(bridge):
    import math
    from tests.fakes import FakeCtx
    from proleak._events import Event
    got = []
    as_plugin("p.cl", lambda: pl_input.click(lambda ev: got.append("unit"), button=1, on="unit"))
    as_plugin("p.cl", lambda: pl_input.click(lambda ev: got.append("ground"), button=1, on="ground"))
    handlers = [s[4] for s in bridge.subscriptions.values() if s[0] == "p.cl" and s[1] == "input.click"]

    def click(unit, x):
        for h in handlers:
            h(Event(FakeCtx(name="input.click", values={"button": 1, "unit": unit, "world_x": x, "world_z": 2.0},
                            phase="Post", refers={"unit": "unit"}, types={"button": "Integer", "unit": "Integer",
                                                                          "world_x": "Float", "world_z": "Float"})))

    click(-1, 5.0)
    click(-1, math.nan)
    assert got == ["ground"]
    with pytest.raises(ValueError):
        pl_input.click(lambda ev: None, on="sky")
    bridge.release_owner("p.cl")


def test_a_click_is_heard_before_the_game_or_as_the_button_comes_up(bridge):
    as_plugin("p.cl", lambda: pl_input.click(lambda ev: ev.cancel(), pre=True))
    as_plugin("p.cl", lambda: pl_input.click(lambda ev: None))
    as_plugin("p.cl", lambda: pl_input.release(lambda ev: None, on="ground"))
    assert [(s[1], s[2]) for s in bridge.subscriptions.values() if s[0] == "p.cl"] == [
        ("input.click", True), ("input.click", False), ("input.release", False)]
    with pytest.raises(ValueError):
        pl_input.release(lambda ev: None, on="sky")
    bridge.release_owner("p.cl")
