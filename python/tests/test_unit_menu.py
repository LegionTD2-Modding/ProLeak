import json

import pytest

from proleak import _runtime, ui

from tests import worlddata


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


@pytest.fixture
def world(bridge):
    bridge.world = json.dumps(worlddata.frame())
    yield bridge
    for owner in ("p.a", "p.b"):                       # what unloading the plugins does
        bridge.release_owner(owner)


def opened(bridge):
    return [m for owner, m in bridge.ui if m.get("op") == "unitmenu.open"]


def test_entries_tell_the_core_a_menu_is_wanted_until_they_go(world):
    item = as_plugin("p.a", lambda: ui.unit_menu.add("Look", lambda unit: None))
    assert world.unit_menu_wanted
    as_plugin("p.a", item.remove)
    assert not world.unit_menu_wanted
    as_plugin("p.a", lambda: ui.unit_menu.add("Look", lambda unit: None))
    world.release_owner("p.a")
    assert not world.unit_menu_wanted


def test_a_right_click_shows_the_entries_that_apply_and_a_pick_runs_one(world):
    picked = []
    as_plugin("p.a", lambda: ui.unit_menu.add("First person", picked.append))
    as_plugin("p.b", lambda: ui.unit_menu.add("Only kings", picked.append, when=lambda unit: unit.type.endswith("king_unit_id")))
    _runtime.unit_menu_open(7, 0.25, 0.75)
    menu = opened(world)[-1]
    assert [i["label"] for i in menu["items"]] == ["First person"]
    assert (menu["x"], menu["y"]) == (0.25, 0.75)
    assert menu["header"]
    ui._dispatch("core", {"op": "unitmenu.pick", "id": menu["items"][0]["id"]})
    assert [u.id for u in picked] == [7]


def test_no_entry_that_applies_shows_no_menu(world):
    as_plugin("p.b", lambda: ui.unit_menu.add("Only kings", lambda unit: None, when=lambda unit: False))
    _runtime.unit_menu_open(7, 0.5, 0.5)
    assert opened(world) == []


def test_a_failing_filter_hides_only_its_own_entry(world):
    as_plugin("p.a", lambda: ui.unit_menu.add("Works", lambda unit: None))
    as_plugin("p.b", lambda: ui.unit_menu.add("Broken", lambda unit: None, when=lambda unit: 1 / 0))
    _runtime.unit_menu_open(7, 0.5, 0.5)
    assert [i["label"] for i in opened(world)[-1]["items"]] == ["Works"]


def test_a_pick_from_an_old_menu_or_a_removed_entry_does_nothing(world):
    picked = []
    item = as_plugin("p.a", lambda: ui.unit_menu.add("Look", picked.append))
    _runtime.unit_menu_open(7, 0.5, 0.5)
    first = opened(world)[-1]["items"][0]["id"]
    _runtime.unit_menu_open(6, 0.5, 0.5)
    ui._dispatch("core", {"op": "unitmenu.pick", "id": first})
    as_plugin("p.a", item.remove)
    ui._dispatch("core", {"op": "unitmenu.pick", "id": opened(world)[-1]["items"][0]["id"]})
    assert picked == []


def test_a_unit_gone_before_the_click_shows_no_menu(world):
    as_plugin("p.a", lambda: ui.unit_menu.add("Look", lambda unit: None))
    _runtime.unit_menu_open(999, 0.5, 0.5)
    assert opened(world) == []
