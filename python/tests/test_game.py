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
