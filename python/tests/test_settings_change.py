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


def test_add_declares_a_typed_setting_and_hands_it_back(bridge):
    tint = as_plugin("p.d1", lambda: settings.add("tint", "#33ff33", type="color", label="Tint"))
    assert bridge.defined["p.d1"]["tint"] == ("color", "Tint", '"#33ff33"', None, None, [], "", "")
    assert tint.value == "#33ff33"
    as_plugin("p.d1", lambda: setattr(tint, "value", "#ff0000"))
    assert as_plugin("p.d1", lambda: settings.get("tint")) == "#ff0000"
    assert tint.value == "#ff0000"


def test_add_takes_the_type_from_the_default(bridge):
    as_plugin("p.d2", lambda: [settings.add("on", True), settings.add("n", 3, min=1, max=9), settings.add("r", 0.5),
                               settings.add("name", "kidev"), settings.add("mode", "a", choices=["a", "b"])])
    d = bridge.defined["p.d2"]
    assert [d[k][0] for k in ("on", "n", "r", "name", "mode")] == ["bool", "int", "float", "string", "choice"]
    assert d["n"][3:5] == (1, 9) and d["mode"][5] == ["a", "b"]


def test_a_setting_keeps_its_saved_value(bridge):
    bridge.settings["p.d3"] = {"size": 7}                # saved in an earlier session
    size = as_plugin("p.d3", lambda: settings.add("size", 1))
    assert size.value == 7


def test_a_handle_hears_only_its_own_changes(bridge):
    seen = []
    a = as_plugin("p.d4", lambda: settings.add("a", 1))
    as_plugin("p.d4", lambda: settings.add("b", 1))
    as_plugin("p.d4", lambda: a.on_change(seen.append))
    as_plugin("p.d4", lambda: settings.set("b", 2))
    as_plugin("p.d4", lambda: settings.set("a", 5))
    assert seen == [5]


def test_a_handle_styles_a_nameplate(bridge):
    color = as_plugin("p.d5", lambda: settings.add("tag_color", "#33ff33", type="color"))
    as_plugin("p.d5", lambda: ui.nameplate(7, "t", color=color))
    assert bridge.plates[-1][3] == "#33ff33"
    as_plugin("p.d5", lambda: setattr(color, "value", "#0000ff"))
    assert bridge.plate_style[1] == "#0000ff"


def test_add_refuses_what_it_cannot_store(bridge):
    import pytest
    with pytest.raises(ValueError):
        as_plugin("p.d6", lambda: settings.add("x", [1, 2]))
    with pytest.raises(ValueError):
        as_plugin("p.d6", lambda: settings.add("x", "a", type="choice"))
    with pytest.raises(ValueError):
        as_plugin("p.d6", lambda: settings.add("x", 1, type="vector"))


def test_a_subtitle_and_help_reach_the_form(bridge):
    as_plugin("p.h1", lambda: settings.add("names", "a, b", label="Tag names", subtitle="Comma separated",
                                           help="One name per fighter, in the order they are placed"))
    assert bridge.defined["p.h1"]["names"][6:8] == ("Comma separated", "One name per fighter, in the order they are placed")
    widgets = ui._settings_widgets([{"key": "names", "type": "String", "label": "Tag names", "subtitle": "Comma separated",
                                     "help": "One name each"},
                                    {"key": "n", "type": "Int", "label": "N", "min": 1, "max": 9}], ui.setting)
    assert (widgets[0].props.get("subtitle"), widgets[0].props.get("help")) == ("Comma separated", "One name each")
    assert "subtitle" not in widgets[1].props and "help" not in widgets[1].props


def test_a_list_default_with_choices_is_a_multi_select(bridge):
    as_plugin("p.m1", lambda: settings.add("lanes", ("left",), choices=["left", "right"]))
    assert bridge.defined["p.m1"]["lanes"][0:3] == ("multi", "", '["left"]')
    import pytest
    with pytest.raises(ValueError):
        as_plugin("p.m1", lambda: settings.add("none", [], type="multi"))


def test_the_form_shows_a_multi_select_and_a_key(bridge):
    widgets = ui._settings_widgets([{"key": "lanes", "type": "Multi", "label": "Lanes", "values": ["left", "right"]},
                                    {"key": "k", "type": "Key", "label": "View key"},
                                    {"key": "c", "type": "Choice", "label": "C", "values": ["a", "b"]}], ui.setting)
    assert [w.type for w in widgets] == ["multi", "key", "choice"]
    assert widgets[0].props["options"] == ["left", "right"]


def test_the_form_knows_each_default_for_a_right_click_reset(bridge):
    widgets = ui._settings_widgets([{"key": "n", "type": "Int", "label": "N", "min": 1, "max": 9, "default": 3},
                                    {"key": "s", "type": "String", "label": "S"}], ui.setting)
    assert widgets[0].props["default"] == 3
    assert "default" not in widgets[1].props


def test_a_refused_value_is_shown_as_a_sentence(bridge, monkeypatch):
    as_plugin("p.s1", lambda: settings.add("n", 3, min=1, max=9))

    def refuse(owner, key, value):
        raise ValueError("n: above max 9")

    monkeypatch.setattr(bridge, "SetSettingJson", refuse)
    ui._bind("p.s1", ui.setting("n"), 12)
    toast = [m for owner, m in bridge.ui if m.get("op") == "toast"][-1]
    assert toast["text"] == "N: above max 9"


def test_sentence_capitalizes_only_the_first_letter():
    assert ui._sentence("the stream is not available") == "The stream is not available"
    assert ui._sentence("") == ""
    assert ui._sentence("ProLeak 0.2.0") == "ProLeak 0.2.0"
