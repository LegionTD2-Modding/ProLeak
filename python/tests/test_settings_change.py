import json

from proleak import _runtime, settings, ui


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def test_a_plugin_hears_its_own_setting_change(bridge):
    seen = []
    as_plugin("p.s1", lambda: settings.on_change(lambda key, value: seen.append((key, value))))
    as_plugin("p.s1", lambda: settings.set("size", 2))
    assert seen == [("size", 2)]


def test_a_change_from_the_mods_menu_reaches_the_plugin(bridge):
    seen = []
    as_plugin("a.one", lambda: settings.on_change(lambda key, value: seen.append((key, value))))
    _runtime.ui_event("core", json.dumps({"op": "menu.click", "id": "x"}))   # nothing for an unknown item
    from proleak import _mods
    _mods._PluginSetting("a.one", "n", 3)._set("core", 7)
    assert seen == [("n", 7)]


def test_listeners_go_away_on_unload_and_others_are_not_told(bridge):
    seen = []
    as_plugin("p.s2", lambda: settings.on_change(lambda key, value: seen.append(key)))
    as_plugin("p.s3", lambda: settings.set("x", 1))
    assert seen == []
    bridge.release_owner("p.s2")
    as_plugin("p.s2", lambda: settings.set("x", 1))
    assert seen == []


def test_nameplate_spacing_and_restyle(bridge):
    plate = as_plugin("p.s4", lambda: ui.nameplate(7, "t", spacing=-30))
    assert bridge.plates[-1][6] == -30
    as_plugin("p.s4", lambda: plate.set_style(color="#ff0000", size=2))
    assert bridge.plate_style[1:] == ("#ff0000", 2.0, None)
