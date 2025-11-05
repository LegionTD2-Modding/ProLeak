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


def distribution(**over):
    d = {
        "checking": False, "error": None,
        "registry": [
            {"id": "kidev.names", "repo": "kidev/names", "description": "Names above units.", "latest": "1.2.0",
             "reason": None, "installed": None, "from_registry": False, "busy": False, "error": None},
            {"id": "kidev.future", "repo": "kidev/future", "description": "Needs a newer core.", "latest": "2.0.0",
             "reason": "needs ProLeak >=0.9", "installed": None, "from_registry": False, "busy": False, "error": None},
        ],
        "plugins": {"a.one": {"from_registry": True, "update": None, "busy": False, "error": None}},
        "core": {"current": "0.1.0", "latest": None, "notes": None, "state": "idle", "error": None},
    }
    d.update(over)
    return d


def group_of(pg, title):
    for g in walk(pg["tree"]):
        if g["type"] == "group" and any(n["type"] == "heading" and n["props"]["text"] == title for n in walk(g)):
            return g
    raise AssertionError(f"no entry titled {title}")


def texts_in(node):
    return [n["props"].get("text", "") for n in walk(node) if n["type"] in ("text", "heading")]


def click(pg, label):
    wid = next(n["wid"] for n in walk(pg["tree"]) if n["type"] == "button" and n["props"]["label"] == label)
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": wid, "kind": "click"}))
    return sent(bridge_of(), "page.set")[-1]


def bridge_of():
    return _runtime.bridge()


def tab_labels(pg):
    return [n["props"]["label"] for n in walk(pg["tree"]) if n["type"] == "tab"]


def test_browse_lists_registry_plugins_with_install_or_the_reason(bridge):
    bridge.distribution = distribution()
    pg = open_mods(bridge)
    assert "Browse" in tab_labels(pg)
    assert bridge.browsed >= 1
    names = group_of(pg, "kidev.names")
    assert "Names above units." in texts_in(names)
    assert [n["props"]["label"] for n in walk(names) if n["type"] == "button"] == ["Install 1.2.0"]
    future = group_of(pg, "kidev.future")
    assert any("needs ProLeak >=0.9" in t for t in texts_in(future))
    assert not [n for n in walk(future) if n["type"] == "button"]
    click(pg, "Install 1.2.0")
    assert bridge.installs == [("install", "kidev.names")]


def test_an_install_in_progress_and_an_installed_plugin_show_their_state(bridge):
    d = distribution()
    d["registry"][0].update(busy=True)
    d["registry"][1].update(installed="2.0.0", from_registry=True, reason=None)
    bridge.distribution = d
    pg = open_mods(bridge)
    assert badges(pg)["kidev.names"] == ("Installing...", "busy")
    assert badges(pg)["kidev.future"] == ("Installed 2.0.0", "good")
    assert not [n for n in walk(group_of(pg, "kidev.future")) if n["type"] == "button"]


def test_a_refused_install_says_why(bridge):
    bridge.distribution = distribution()
    bridge.install_answer = "a plugin with the id kidev.names is already installed by hand"
    pg = open_mods(bridge)
    pg = click(pg, "Install 1.2.0")
    assert any("already installed by hand" in t for t in texts_in(group_of(pg, "kidev.names")))


def test_a_failed_install_shows_the_error(bridge):
    d = distribution()
    d["registry"][0].update(error="tag v1.2.0 does not match plugin.yml 1.1.0")
    bridge.distribution = d
    pg = open_mods(bridge)
    assert any("does not match" in t for t in texts_in(group_of(pg, "kidev.names")))


def test_browse_says_when_the_registry_cannot_be_reached(bridge):
    bridge.distribution = distribution(registry=[], error="the plugin registry could not be reached (offline)")
    pg = open_mods(bridge)
    assert any("could not be reached" in t for t in texts_in(pg["tree"]))


def test_browse_without_distribution_says_so(bridge):
    pg = open_mods(bridge)
    assert any("not available" in t for t in texts_in(pg["tree"]))


def test_an_installed_registry_plugin_offers_its_update(bridge):
    d = distribution()
    d["plugins"]["a.one"].update(update="1.1.0")
    bridge.distribution = d
    pg = open_mods(bridge)
    click(pg, "Update to 1.1.0")
    assert bridge.installs == [("update", "a.one")]


def test_a_plugin_update_in_progress_and_its_failure_show(bridge):
    d = distribution()
    d["plugins"]["a.one"].update(busy=True)
    bridge.distribution = d
    assert badges(open_mods(bridge))["One 1.0.0"] == ("Updating...", "busy")
    d["plugins"]["a.one"].update(busy=False, error="faulted in on_load")
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert any("Update failed: faulted in on_load" in t for t in texts_in(group_of(pg, "One 1.0.0")))


def test_a_hand_copied_plugin_is_marked_once_the_registry_is_known(bridge):
    d = distribution()
    d["plugins"]["a.one"].update(from_registry=False)
    bridge.distribution = d
    pg = open_mods(bridge)
    assert "Not from the registry" in texts_in(group_of(pg, "One 1.0.0"))
    bridge.distribution = distribution(registry=[], error="offline")
    bridge.distribution["plugins"]["a.one"]["from_registry"] = False
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert "Not from the registry" not in texts_in(group_of(pg, "One 1.0.0"))


def test_a_newer_proleak_is_announced_and_installed_in_one_click(bridge):
    bridge.distribution = distribution(core={"current": "0.1.0", "latest": "0.4.0", "state": "idle", "error": None,
                                              "notes": "https://github.com/LegionTD2-Modding/ProLeak/releases/tag/v0.4.0"})
    pg = open_mods(bridge)
    assert pg["title"] == "Mods (ProLeak 0.4.0 available)"
    assert any(t.endswith("/releases/tag/v0.4.0") for t in texts_in(pg["tree"]))
    click(pg, "Update ProLeak")
    assert bridge.installs == [("core", None)]


def test_the_proleak_update_states(bridge):
    core = {"current": "0.1.0", "latest": "0.4.0", "notes": None, "state": "updating", "error": None}
    bridge.distribution = distribution(core=core)
    pg = open_mods(bridge)
    assert any("Updating ProLeak" in t for t in texts_in(pg["tree"]))
    assert "Update ProLeak" not in [n["props"]["label"] for n in walk(pg["tree"]) if n["type"] == "button"]
    core.update(state="restart")
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert any("Restart the game to finish the update" in t for t in texts_in(pg["tree"]))
    assert pg["title"] == "Mods (restart to finish the update)"
    core.update(state="failed", error="checksum mismatch for ProLeak_0.4.0.zip")
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert any("checksum mismatch" in t for t in texts_in(pg["tree"]))
    assert "Update ProLeak" in [n["props"]["label"] for n in walk(pg["tree"]) if n["type"] == "button"]


def test_without_a_newer_proleak_the_title_stays_plain(bridge):
    bridge.distribution = distribution()
    assert open_mods(bridge)["title"] == "Mods"


def test_about_shows_the_stream_and_turns_it_on(bridge):
    pg = open_mods(bridge)
    assert any(t == "Stream: off" for t in texts_in(pg["tree"]))
    pg = click(pg, "Turn the stream on")
    assert bridge.stream["running"]
    assert any(t == "Stream: listening on 127.0.0.1:47600, 0 clients" for t in texts_in(pg["tree"]))
    click(pg, "Turn the stream off")
    assert not bridge.stream["running"]


def test_a_stream_that_cannot_start_says_why(bridge):
    bridge.stream_answer = "stream: port 47600 is in use (address in use)"
    bridge.stream["error"] = bridge.stream_answer
    pg = open_mods(bridge)
    pg = click(pg, "Turn the stream on")
    assert any("is in use" in t for t in texts_in(pg["tree"]))


def test_a_running_stream_offers_a_new_token(bridge):
    pg = open_mods(bridge)
    labels = [n["props"]["label"] for n in walk(pg["tree"]) if n["type"] == "button"]
    assert "New token" not in labels                          # nothing to renew while it is off
    pg = click(pg, "Turn the stream on")
    pg = click(pg, "New token")
    assert bridge.renewed == 1
    assert any("New token: clients must use it" in t for t in texts_in(pg["tree"]))


def main_items(bridge):
    return [m["item"] for m in sent(bridge, "menu.add") if m["menu"] == "main"]


def test_play_locally_shows_only_in_dev_mode(bridge):
    _runtime.invoke("core", 2000, _mods.install)
    assert "Play locally" not in [i["label"] for i in main_items(bridge)]
    bridge.ui.clear()
    bridge.dev = True
    _runtime.invoke("core", 2000, _mods.install)
    item = next(i for i in main_items(bridge) if i["label"] == "Play locally")
    _runtime.ui_event("core", json.dumps({"op": "menu.click", "id": item["id"]}))
    assert bridge.local_plays == 1


def test_a_local_game_that_cannot_start_says_why(bridge):
    bridge.dev = True
    bridge.local_answer = "a local game is already running"
    _runtime.invoke("core", 2000, _mods.install)
    item = next(i for i in main_items(bridge) if i["label"] == "Play locally")
    _runtime.ui_event("core", json.dumps({"op": "menu.click", "id": item["id"]}))
    assert any(m["op"] == "toast" and "already running" in m["text"] for _, m in bridge.ui)


def test_about_sets_whether_the_unit_menu_needs_alt(bridge):
    pg = open_mods(bridge)
    assert any(t.startswith("Unit menu: right-click on a unit") for t in texts_in(pg["tree"]))
    pg = click(pg, "Require Alt")
    assert bridge.unit_menu_alt
    assert any(t.startswith("Unit menu: Alt + right-click on a unit") for t in texts_in(pg["tree"]))
    click(pg, "Plain right-click")
    assert not bridge.unit_menu_alt
