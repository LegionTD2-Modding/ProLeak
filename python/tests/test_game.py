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
    as_plugin("p.g2", lambda: ui.nameplate(7, "kidev", name_suffix=True))
    assert bridge.plates[-1][5] is True


def test_a_nameplate_offset_moves_it_from_the_default_height(bridge):
    as_plugin("p.g3", lambda: ui.nameplate(7, "up"))
    assert bridge.plates[-1][6] == 0.0
    as_plugin("p.g3", lambda: ui.nameplate(7, "down", offset=-1.5))
    assert bridge.plates[-1][6] == -1.5
