from proleak import _runtime, settings, ui


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def test_one_tag_per_unit_and_plugin_calling_again_updates_it(bridge):
    first = as_plugin("p.n1", lambda: ui.nameplate(7, "a", color="#ff0000"))
    second = as_plugin("p.n1", lambda: ui.nameplate(7, "b", color="#00ff00"))
    assert first is second
    assert len(bridge.plates) == 1
    assert bridge.plate_text[1] == "b" and second.text == "b"
    assert bridge.plate_style[1] == "#00ff00"
    other = as_plugin("p.n2", lambda: ui.nameplate(7, "c"))      # another plugin gets its own
    assert other is not first


def test_a_tag_bound_to_settings_restyles_itself(bridge):
    bridge.settings["p.n3"] = {"c": "#ff0000", "s": 2}
    plate = as_plugin("p.n3", lambda: ui.nameplate(7, "a", color=ui.setting("c"), size=ui.setting("s")))
    assert bridge.plates[-1][3] == "#ff0000" and bridge.plates[-1][4] == 2
    as_plugin("p.n3", lambda: settings.set("c", "#0000ff"))
    assert bridge.plate_style == (plate._token, "#0000ff", None, None)


def test_tags_report_their_unit_and_whether_the_game_still_has_them(bridge):
    plate = as_plugin("p.n4", lambda: ui.nameplate(7, "a"))
    assert plate.unit == 7 and plate.alive
    assert as_plugin("p.n4", ui.nameplates) == [plate]
    bridge.drop_plate(plate._token)              # the unit died
    assert not plate.alive
    assert as_plugin("p.n4", ui.nameplates) == []
    again = as_plugin("p.n4", lambda: ui.nameplate(7, "b"))
    assert again is not plate                    # a new tag for the new unit


def test_nameplates_can_be_filtered_by_unit(bridge):
    a = as_plugin("p.n5", lambda: ui.nameplate(7, "a"))
    as_plugin("p.n5", lambda: ui.nameplate(9, "b"))
    assert as_plugin("p.n5", lambda: ui.nameplates(unit=7)) == [a]
    assert as_plugin("p.n5", lambda: ui.nameplates(unit=8)) == []
