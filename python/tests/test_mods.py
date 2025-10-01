import json

from proleak import _mods, _runtime


def sent(bridge, op):
    return [m for _, m in bridge.ui if m["op"] == op]


def open_mods(bridge):
    _runtime.invoke("core", 2000, _mods.install)
    item = [m for m in sent(bridge, "menu.add") if m["menu"] == "main"][-1]["item"]
    assert item["label"] == "Mods" and "after" not in item
    _runtime.ui_event("core", json.dumps({"op": "menu.click", "id": item["id"]}))
    return sent(bridge, "page.set")[-1]


def walk(node):
    yield node
    for c in node.get("children", []):
        yield from walk(c)


def test_mods_lists_every_plugin_with_state_and_reason(bridge):
    pg = open_mods(bridge)
    texts = [n["props"].get("text", "") for n in walk(pg["tree"]) if n["type"] in ("text", "heading")]
    assert any("One 1.0.0" in t for t in texts)
    assert any("not a version" in t for t in texts)


def test_disable_and_reload_buttons_call_the_core(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Disable"], "kind": "click"}))
    assert bridge.toggled == ("a.one", False)
    pg = sent(bridge, "page.set")[-1]          # the page redraws with the request shown
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Reload"], "kind": "click"}))
    assert bridge.reloaded == "a.one"


def test_settings_form_writes_the_plugin_setting(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Settings"], "kind": "click"}))
    form = sent(bridge, "page.set")[-1]
    slider = next(n for n in walk(form["tree"]) if n["type"] == "slider")
    assert slider["props"]["value"] == 3 and slider["props"]["min"] == 1
    _runtime.ui_event("core", json.dumps({"op": "event", "page": form["id"], "wid": slider["wid"], "kind": "change", "value": 7}))
    assert bridge.settings["a.one"]["n"] == 7


def test_mods_menu_exists_with_zero_plugins(bridge):
    bridge.plugins = []
    pg = open_mods(bridge)
    texts = [n["props"].get("text", "") for n in walk(pg["tree"]) if n["type"] == "text"]
    assert any("No plugins installed" in t for t in texts)


def test_each_plugin_sits_in_its_own_group_with_small_buttons(bridge):
    pg = open_mods(bridge)
    groups = [n for n in walk(pg["tree"]) if n["type"] == "group"]
    assert len(groups) >= 2
    buttons = [n for g in groups for n in walk(g) if n["type"] == "button"]
    assert buttons and all(b["props"]["style"] == "small" for b in buttons)


def test_a_color_setting_gets_a_color_picker(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Settings"], "kind": "click"}))
    form = sent(bridge, "page.set")[-1]
    picker = next(n for n in walk(form["tree"]) if n["type"] == "color")
    assert picker["props"]["value"] == "#33ff33"


def test_toggling_shows_the_requested_state_and_settings_reuse_their_page(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Disable"], "kind": "click"}))
    labels = [n["props"]["label"] for n in walk(sent(bridge, "page.set")[-1]["tree"]) if n["type"] == "button"]
    assert "Enable" in labels
    counts = []
    for _ in range(3):
        pg = [m for m in sent(bridge, "page.set") if m["id"] == "core/mods"][-1]
        buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
        _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Settings"], "kind": "click"}))
        from proleak import ui as _ui
        _runtime.invoke("core", 2000, lambda: _ui.open("mods"))
        counts.append(sum(1 for o, k, _ in bridge.owned.values() if o == "core" and k == "ui_page"))
    assert counts[0] == counts[1] == counts[2]


def badges(pg):
    return {n["props"]["text"]: (n["props"].get("badge"), n["props"].get("tone"))
            for n in walk(pg["tree"]) if n["type"] == "heading"}


def test_the_state_is_a_badge_beside_the_title(bridge):
    pg = open_mods(bridge)
    b = badges(pg)
    assert b["One 1.0.0"] == ("Loaded", "good")
    assert b["b.broken"] == ("Refused", "bad")


def test_a_landed_change_redraws_the_page(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Disable"], "kind": "click"}))
    assert badges(sent(bridge, "page.set")[-1])["One 1.0.0"] == ("Disabling...", "busy")
    bridge.plugins[0]["state"] = "Disabled"          # the core applied it at the frame boundary
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert badges(pg)["One 1.0.0"] == ("Disabled", "bad")
    assert "Enable" in [n["props"]["label"] for n in walk(pg["tree"]) if n["type"] == "button"]


def test_reload_shows_until_it_lands(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Reload"], "kind": "click"}))
    assert bridge.reloaded == "a.one"
    assert badges(sent(bridge, "page.set")[-1])["One 1.0.0"] == ("Reloading...", "busy")
    _runtime.mods_changed()
    assert badges(sent(bridge, "page.set")[-1])["One 1.0.0"] == ("Loaded", "good")


def test_about_names_the_author(bridge):
    pg = open_mods(bridge)
    texts = [n["props"].get("text", "") for n in walk(pg["tree"]) if n["type"] == "text"]
    assert any(t.startswith("ProLeak ") and t.endswith(" by kidev") for t in texts)


def test_only_a_plugin_with_settings_has_a_settings_button(bridge):
    bridge.plugins = [dict(bridge.plugins[0]), dict(bridge.plugins[0], id="c.plain", name="Plain", settings=[], values={})]
    pg = open_mods(bridge)
    groups = [g for g in walk(pg["tree"]) if g["type"] == "group"]

    def labels(group):
        return [n["props"]["label"] for n in walk(group) if n["type"] == "button"]

    by_title = {next(n["props"]["text"] for n in walk(g) if n["type"] == "heading"): labels(g) for g in groups}
    assert "Settings" in by_title["One 1.0.0"]
    assert "Settings" not in by_title["Plain 1.0.0"]
