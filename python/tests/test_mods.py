import json
import pathlib

from proleak import _mods, _runtime


import pytest


@pytest.fixture(autouse=True)
def fresh_view(monkeypatch):
    """Each test starts on the first page of every list, unfiltered, with nothing measured."""
    monkeypatch.setattr(_mods, "_view", {"mods": {"search": "", "filter": "All"}, "recordings": {"search": "", "filter": "All"}})
    monkeypatch.setattr(_mods, "_pages", {"mods": 0, "recordings": 0})
    monkeypatch.setattr(_mods, "_fits", {})
    monkeypatch.setattr(_mods, "_totals", {})
    monkeypatch.setattr(_mods, "_log_shown", list(_mods._LEVELS))
    monkeypatch.setattr(_mods, "_log_search", [""])
    monkeypatch.setattr(_mods, "_asked_early", [False])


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
    assert "One" in texts
    assert any("not a version" in t for t in texts)


def test_a_plugin_row_ends_with_its_author_and_version(bridge):
    pg = open_mods(bridge)
    one = group_of(pg, "One")
    parts = [n for n in walk(one) if n["type"] in ("text", "byline")]
    byline = parts[-1]
    assert byline["type"] == "byline"
    assert byline["props"]["version"] == "1.0.0" and byline["props"]["author"]


def test_settings_is_the_main_button_on_the_left_and_the_others_on_the_right_in_their_colours(bridge):
    pg = open_mods(bridge)
    one = group_of(pg, "One")
    split = next(n for n in walk(one) if n["type"] == "row" and (n.get("props") or {}).get("align") == "split")
    left, right = split["children"][:-1], split["children"][-1]
    assert [(n["props"]["label"], n["props"].get("tone")) for n in left] == [("Settings", "primary")]
    assert right["type"] == "row" and right["props"]["align"] == "end"
    assert [(n["props"]["label"], n["props"].get("tone")) for n in right["children"]] == [("Disable", "warn"), ("Reload", "quiet")]
    # Reload is the game's cycle icon, without a tooltip.
    assert right["children"][1]["props"]["icon"] == "hud/img/small-icons/cycle.png"
    assert right["children"][1]["props"]["notip"] is True
    assert "icon" not in right["children"][0]["props"]


def test_a_disabled_plugin_shows_its_state_in_the_badge_alone(bridge):
    bridge.plugins[0]["state"] = "Disabled"
    bridge.plugins[0]["reason"] = "disabled"
    one = group_of(open_mods(bridge), "One")
    texts = [n["props"].get("text", "") for n in walk(one) if n["type"] == "text"]
    assert not any("isabled" in t for t in texts)
    assert badges({"tree": one})["One"] == ("Disabled", "bad")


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
    assert any("No plugins yet" in t for t in texts)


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
    tones = {n["props"]["label"]: n["props"].get("tone") for n in walk(sent(bridge, "page.set")[-1]["tree"]) if n["type"] == "button"}
    assert tones["Enable"] == "good" and "Disable" not in tones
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
    assert b["One"] == ("Loaded", "good")
    assert b["b.broken"] == ("Refused", "bad")


def test_a_landed_change_redraws_the_page(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Disable"], "kind": "click"}))
    assert badges(sent(bridge, "page.set")[-1])["One"] == ("Disabling...", "busy")
    bridge.plugins[0]["state"] = "Disabled"          # the core applied it at the frame boundary
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert badges(pg)["One"] == ("Disabled", "bad")
    assert "Enable" in [n["props"]["label"] for n in walk(pg["tree"]) if n["type"] == "button"]


def test_reload_shows_until_it_lands(bridge):
    pg = open_mods(bridge)
    buttons = {n["props"]["label"]: n["wid"] for n in walk(pg["tree"]) if n["type"] == "button"}
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": buttons["Reload"], "kind": "click"}))
    assert bridge.reloaded == "a.one"
    assert badges(sent(bridge, "page.set")[-1])["One"] == ("Reloading...", "busy")
    _runtime.mods_changed()
    assert badges(sent(bridge, "page.set")[-1])["One"] == ("Loaded", "good")


def test_about_names_the_author_under_the_license(bridge):
    pg = open_mods(bridge)
    texts = [n["props"].get("text", "") for n in walk(pg["tree"]) if n["type"] == "text"]
    assert "Free software under the GNU AGPL 3.0 by kidev" in texts


def test_about_shows_the_build_time(bridge):
    bridge.build_time = "202612151830"
    assert "ProLeak v0.1.0, build 202612151830" in texts_in(tab(open_mods(bridge), "About"))


def test_about_leaves_the_build_out_when_unknown(bridge):
    bridge.build_time = ""
    assert "ProLeak v0.1.0" in texts_in(tab(open_mods(bridge), "About"))


def test_only_a_plugin_with_settings_has_a_settings_button(bridge):
    bridge.plugins = [dict(bridge.plugins[0]), dict(bridge.plugins[0], id="c.plain", name="Plain", settings=[], values={})]
    pg = open_mods(bridge)
    groups = [g for g in walk(pg["tree"]) if g["type"] == "group"]

    def labels(group):
        return [n["props"]["label"] for n in walk(group) if n["type"] == "button"]

    by_title = {next(n["props"]["text"] for n in walk(g) if n["type"] == "heading"): labels(g) for g in groups}
    assert "Settings" in by_title["One"]
    assert "Settings" not in by_title["Plain"]


def distribution(**over):
    d = {
        "checking": False, "error": None,
        "registry": [
            {"id": "kidev.names", "repo": "kidev/names", "description": "Names above units.", "latest": "1.2.0", "author": "kidev",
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


def test_the_mods_tab_lists_the_registry_plugins_after_the_installed_ones(bridge):
    bridge.distribution = distribution()
    pg = open_mods(bridge)
    assert "Browse" not in tab_labels(pg)
    mods = next(n for n in walk(pg["tree"]) if n["type"] == "tab" and n["props"]["label"] == "Mods")
    listed = next(n for n in walk(mods) if n["type"] == "fit")
    titles = [texts_in(g)[0] for g in listed["children"] if g["type"] == "group"]
    # Installed first, then the registry's, each part in alphabetical order.
    assert titles[-2:] == ["kidev.future", "kidev.names"] and titles.index("One") < titles.index("kidev.names")
    assert bridge.browsed >= 1
    names = group_of(pg, "kidev.names")
    assert "Names above units." in texts_in(names)
    assert [n["props"]["label"] for n in walk(names) if n["type"] == "button"] == ["Install"]
    # The version closes the entry as an installed one's does: "By author (vversion)".
    byline = next(n for n in walk(names) if n["type"] == "byline")
    assert byline["props"]["version"] == "1.2.0"
    future = group_of(pg, "kidev.future")
    assert any("Needs ProLeak >=0.9" in t for t in texts_in(future))
    assert not [n for n in walk(future) if n["type"] == "button"]
    click(pg, "Install")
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
    pg = click(pg, "Install")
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


def test_without_distribution_the_mods_tab_lists_the_installed_plugins_alone(bridge):
    pg = open_mods(bridge)
    assert not [n for n in walk(pg["tree"]) if n["type"] == "button" and n["props"]["label"] in ("Uninstall",) or
                n["type"] == "button" and n["props"]["label"].startswith("Install")]
    assert group_of(pg, "One")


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
    assert badges(open_mods(bridge))["One"] == ("Updating...", "busy")
    d["plugins"]["a.one"].update(busy=False, error="faulted in on_load")
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert any("Update failed: faulted in on_load" in t for t in texts_in(group_of(pg, "One")))


def test_a_hand_copied_plugin_is_marked_once_the_registry_is_known(bridge):
    d = distribution()
    d["plugins"]["a.one"].update(from_registry=False)
    bridge.distribution = d
    pg = open_mods(bridge)
    # A tag beside its state, no line of its own.
    head = next(n for n in walk(group_of(pg, "One")) if n["type"] == "heading")
    assert (head["props"]["badge"], head["props"]["tag"]) == ("Loaded", "Not from the registry")
    assert "Not from the registry" not in texts_in(group_of(pg, "One"))[1:]
    bridge.distribution = distribution(registry=[], error="offline")
    bridge.distribution["plugins"]["a.one"]["from_registry"] = False
    _runtime.mods_changed()
    pg = sent(bridge, "page.set")[-1]
    assert "tag" not in next(n for n in walk(group_of(pg, "One")) if n["type"] == "heading")["props"]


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


def tab(pg, label):
    return next(n for n in walk(pg["tree"]) if n["type"] == "tab" and n["props"]["label"] == label)


def test_the_last_tab_is_the_logo_and_holds_the_about_text(bridge):
    pg = open_mods(bridge)
    tabs = [n for n in walk(pg["tree"]) if n["type"] == "tab"]
    assert [t["props"]["label"] for t in tabs] == ["Mods", "Recordings", "Multiplayer", "Advanced", "About"]
    assert [t["props"].get("logo", False) for t in tabs] == [False] * 4 + [True]
    about = tabs[-1]
    assert about["children"][0]["type"] == "logo"
    assert "ProLeak v0.1.0, build 202612151830" in texts_in(about)
    assert [texts_in(g)[0] for g in about["children"] if g["type"] == "group"] == ["ProLeak", "Game version", "Credits"]


def test_about_links_to_the_repository_the_website_and_ko_fi(bridge):
    pg = open_mods(bridge)
    about = tab(pg, "About")
    pg = click_in(pg, about, "GitHub")
    pg = click_in(pg, tab(pg, "About"), "Website")
    click_in(pg, tab(pg, "About"), "Support ProLeak on Ko-fi")
    assert bridge.opened == ["github", "website", "kofi"]
    kofi = [n for n in walk(tab(pg, "About")) if n["type"] == "button" and n["props"]["label"] == "Support ProLeak on Ko-fi"]
    assert kofi[0]["props"]["tone"] == "kofi"


def test_the_log_is_a_tab_after_advanced_in_developer_mode_only(bridge):
    assert "Logs" not in tab_labels(open_mods(bridge))
    bridge.dev = True
    labels = tab_labels(open_mods(bridge))
    assert labels.index("Logs") == labels.index("Advanced") + 1 == labels.index("About") - 1
    # Its title and levels on one line, then the lines, which scroll on their own.
    assert [n["type"] for n in tab(open_mods(bridge), "Logs")["children"]] == ["bar", "scroll"]


def test_the_log_colours_warnings_and_errors_and_shows_the_levels_ticked(bridge, monkeypatch):
    lines = ["12:00:00 INFO core: hello", "12:00:01 WARNING core: slow", "12:00:02 ERROR a.one: broke", "12:00:03 DEBUG core: detail"]
    monkeypatch.setattr(bridge, "LogTail", lambda source, count: json.dumps(lines), raising=False)
    bridge.dev = True
    pg = open_mods(bridge)
    logs = tab(pg, "Logs")
    shown = [(n["props"]["text"], n["props"].get("tone")) for n in walk(logs) if n["type"] == "text"]
    assert shown == [(lines[0], None), (lines[1], "warn"), (lines[2], "bad"), (lines[3], None)]
    # A line with the search on the left and the levels' dropdown, without a label, on the right.
    head = logs["children"][0]
    assert [c["type"] for c in head["children"]] == ["input", "multi"]
    pick = head["children"][1]
    assert (pick["props"]["label"], pick["props"]["options"], pick["props"]["value"]) == ("", ["Info", "Warnings", "Errors"],
                                                                                          ["Info", "Warnings", "Errors"])
    pg = changed(pg, pick, ["Errors", "Warnings"])
    assert [n["props"]["text"] for n in walk(tab(pg, "Logs")) if n["type"] == "text"] == [lines[1], lines[2]]
    pg = changed(pg, next(n for n in walk(tab(pg, "Logs")) if n["type"] == "multi"), [])
    assert [n["props"]["text"] for n in walk(tab(pg, "Logs")) if n["type"] == "text"] == ["No line of the levels shown."]
    pg = changed(pg, next(n for n in walk(tab(pg, "Logs")) if n["type"] == "multi"), ["Info", "Warnings", "Errors"])
    pg = changed(pg, next(n for n in walk(tab(pg, "Logs")) if n["type"] == "input"), "  BROKE ")
    assert [n["props"]["text"] for n in walk(tab(pg, "Logs")) if n["type"] == "text"] == [lines[2]]
    pg = changed(pg, next(n for n in walk(tab(pg, "Logs")) if n["type"] == "input"), "nowhere")
    assert [n["props"]["text"] for n in walk(tab(pg, "Logs")) if n["type"] == "text"] == ["No line matches."]


def test_the_stream_is_in_the_advanced_tab_and_turns_on_and_off(bridge):
    bridge.dev = True
    pg = open_mods(bridge)
    assert not any(t.startswith("Stream") for t in texts_in(tab(pg, "About")))
    adv = tab(pg, "Advanced")
    assert badges({"tree": adv})["Stream"] == ("Off", "neutral")
    pg = click(pg, "Turn on the stream")
    assert bridge.stream["running"]
    assert badges({"tree": tab(pg, "Advanced")})["Stream"] == ("Listening", "good")
    assert "127.0.0.1:47600, 0 clients" in texts_in(tab(pg, "Advanced"))
    click(pg, "Turn off the stream")
    assert not bridge.stream["running"]


def test_a_stream_that_cannot_start_says_why(bridge):
    bridge.dev = True
    bridge.stream_answer = "stream: port 47600 is in use (address in use)"
    bridge.stream["error"] = bridge.stream_answer
    pg = open_mods(bridge)
    pg = click(pg, "Turn on the stream")
    assert any(t.startswith("Stream: port 47600 is in use") for t in texts_in(tab(pg, "Advanced")))


def test_a_running_stream_offers_a_new_token(bridge):
    bridge.dev = True
    pg = open_mods(bridge)
    labels = [n["props"]["label"] for n in walk(tab(pg, "Advanced")) if n["type"] == "button"]
    assert "New token" not in labels                          # nothing to renew while it is off
    pg = click(pg, "Turn on the stream")
    pg = click(pg, "New token")
    assert bridge.renewed == 1
    assert any("New token: clients must use it" in t for t in texts_in(tab(pg, "Advanced")))


def test_the_stream_entry_sets_what_it_shares(bridge):
    bridge.dev = True
    pg = open_mods(bridge)
    adv = tab(pg, "Advanced")
    toggles = {n["props"]["label"]: n for n in walk(adv) if n["type"] == "toggle"}
    # The stream's settings sit in its own box, with its heading and button.
    box = group_of(pg, "Stream")
    assert [n["props"]["label"] for n in walk(box) if n["type"] == "toggle"] == ["Share events", "Share log lines", "Share the world"]
    assert [n["props"]["label"] for n in walk(box) if n["type"] == "slider"] == ["World updates a second"]
    assert [n["props"]["label"] for n in walk(box) if n["type"] == "button"] == ["Turn on the stream"]
    pg = changed(pg, toggles["Share log lines"], True)
    assert bridge.stream["log"] is True
    slider = next(n for n in walk(tab(pg, "Advanced")) if n["type"] == "slider" and n["props"]["label"] == "World updates a second")
    pg = changed(pg, slider, 20)
    assert bridge.stream["rate"] == 20
    assert bridge.stream["world"] is True and bridge.stream["events"] is True
    pg = changed(pg, next(n for n in walk(tab(pg, "Advanced")) if n["type"] == "toggle" and n["props"]["label"] == "Share the world"), False)
    assert bridge.stream["world"] is False
    # Without the world, no rate to set.
    assert not any(n["props"].get("label") == "World updates a second" for n in walk(tab(pg, "Advanced")) if n["type"] == "slider")


def click_in(pg, node, label):
    wid = next(n["wid"] for n in walk(node) if n["type"] == "button" and n["props"]["label"] == label)
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": wid, "kind": "click"}))
    return sent(bridge_of(), "page.set")[-1]


def test_the_advanced_tab_holds_special_settings_recordings_the_stream_then_developer_mode(bridge):
    pg = open_mods(bridge)
    assert "Advanced" in tab_labels(pg)
    assert "Stream" not in tab_labels(pg)
    headings = lambda pg: [g["children"][0]["props"]["text"] for g in tab(pg, "Advanced")["children"] if g["type"] == "group"]
    assert headings(pg) == ["Special settings", "Replay settings", "Recordings", "Stream", "Developer mode"]
    # Off, developer mode shows nothing of what it brings.
    dev = group_of(pg, "Developer mode")
    assert [n["props"]["label"] for n in walk(dev) if n["type"] in ("toggle", "button")] == ["Enabled"]
    assert badges({"tree": tab(pg, "Advanced")})["Stream"] == ("Off", "neutral")
    assert "Game version" in badges({"tree": tab(pg, "About")})


def test_recorded_games_have_their_own_tab_before_advanced(bridge):
    labels = tab_labels(open_mods(bridge))
    assert labels.index("Recordings") == labels.index("Mods") + 1 < labels.index("Advanced")
    # The tab is the list alone: no title, Record games in the Advanced tab.
    assert not [n for n in walk(tab(open_mods(bridge), "Recordings")) if n["type"] in ("heading", "toggle")]


def test_the_log_is_in_the_about_tab(bridge):
    labels = tab_labels(open_mods(bridge))
    assert "Logs" not in labels
    assert "Log" not in labels


def record_toggle(pg):
    return next(n for n in walk(group_of(pg, "Recordings")) if n["type"] == "toggle" and n["props"]["label"] == "Record games")


def test_record_games_turns_on_and_off(bridge):
    pg = open_mods(bridge)
    assert record_toggle(pg)["props"]["value"] is False
    pg = changed(pg, record_toggle(pg), True)
    assert bridge.record_calls == [True]
    assert record_toggle(pg)["props"]["value"] is True
    # What it does is in its "?" tooltip, and the group holds no line about it while all is well.
    assert "from the next one" in record_toggle(pg)["props"]["help"]
    assert texts_in(group_of(pg, "Recordings")) == ["Recordings"]
    assert not bridge.stream["running"]                       # the stream's button was not the one pressed
    changed(pg, record_toggle(pg), False)
    assert bridge.record_calls == [True, False]


def test_a_record_error_is_shown(bridge):
    bridge.record.update({"on": True, "error": "the disk is full"})
    pg = open_mods(bridge)
    assert "The disk is full" in texts_in(group_of(pg, "Recordings"))


def test_every_button_in_the_advanced_tab_says_what_it_does(bridge):
    bridge.dev = True
    for running, recording in ((False, False), (True, True)):
        bridge.stream.update(enabled=running, running=running)
        bridge.record["on"] = recording
        pg = open_mods(bridge)
        labels = [n["props"]["label"] for t in ("Advanced", "Recordings") for n in walk(tab(pg, t)) if n["type"] == "button"]
        assert len(labels) == len(set(labels))
        assert ("Turn off the stream" if running else "Turn on the stream") in labels
        assert record_toggle(pg)["props"]["value"] is recording


def test_turning_recording_off_mid_game_says_the_game_still_records(bridge):
    bridge.record.update({"on": False, "file": "recordings/x.ltd2demo"})
    texts = texts_in(group_of(open_mods(bridge), "Recordings"))
    assert "This game is still recorded; the change applies from the next game." in texts


def recording(file="20261014-213005-abc.ltd2demo", **kw):
    r = {"file": file, "map": "legiontd2_2v2", "queue": "Normal", "slot": 1, "local": False,
         "result": "Won", "waves": 12, "cut": False, "size": 2_400_000}
    r.update(kw)
    return r


def match_of(pg, stamp):
    return next(n for n in walk(pg["tree"]) if n["type"] == "match" and n["props"]["date"] == stamp)


def test_each_recording_is_a_match_history_row(bridge):
    bridge.recordings = [recording(), recording("20261013-100000-def.ltd2demo", queue="BeginnerBots", result=None, cut=True, waves=None),
                         recording("20261012-090000-ghi.ltd2demo", queue="Custom", local=True, result="Lost", waves=4, map="legiontd2")]
    pg = open_mods(bridge)
    won, cut, lost = (match_of(pg, s)["props"] for s in ("2026-10-14 21:30", "2026-10-13 10:00", "2026-10-12 09:00"))
    assert (won["result"], won["tone"], won["queue"], won["place"], won["wave"], won["size"]) == \
        ("Won", "good", "Ranked", "Official, 2v2 board", 12, "2.4 MB")
    assert (cut["result"], cut["tone"], cut["queue"], cut["wave"]) == ("Cut short", "busy", "Beginner bots", None)
    assert (lost["result"], lost["tone"], lost["place"], lost["wave"]) == ("Lost", "bad", "Local, classic board", 4)


def test_a_recording_of_another_game_says_whether_it_still_plays_and_one_that_cannot_has_no_watch(bridge):
    bridge.recordings = [recording(version="26.11b", replay="current"),
                         recording("20261013-100000-def.ltd2demo", version="26.11a", replay="translated"),
                         recording("20261012-090000-ghi.ltd2demo", version="26.10", replay="refused"),
                         recording("20261011-090000-jkl.ltd2demo", version="26.11", replay="checking")]
    pg = open_mods(bridge)
    rows = [match_of(pg, s) for s in ("2026-10-14 21:30", "2026-10-13 10:00", "2026-10-12 09:00", "2026-10-11 09:00")]
    assert [(r["props"].get("note"), r["props"].get("note_tone")) for r in rows] == [
        (None, None), ("Game 26.11a: still plays, converted", "busy"), ("Game 26.10: cannot be watched on this version", "bad"),
        ("Game 26.11: checking whether it still plays...", "neutral")]
    labels = [[n["props"]["label"] for n in walk(r) if n["type"] == "button"] for r in rows]
    assert labels == [["Watch", "Share", "Delete"], ["Watch", "Share", "Delete"], ["Share", "Delete"], ["Watch", "Share", "Delete"]]


def test_a_recording_shows_its_games_card(bridge):
    card = {"value": 925, "workers": 9, "income": 120, "leak_first": 3, "leak_second": 1, "wave_icon": "hud/img/icons/Kobra.png",
            "opening": [{"icon": "hud/img/icons/Holy.png", "count": 1}], "legion_icon": "hud/img/icons/Items/MastermindVariant8.png", "spell_icon": "",
            "build": [{"icon": "hud/img/icons/Holy.png", "count": 2}]}
    bridge.recordings = [recording(card=card), recording("20261013-100000-def.ltd2demo")]
    pg = open_mods(bridge)
    assert match_of(pg, "2026-10-14 21:30")["props"]["card"] == card
    assert "card" not in match_of(pg, "2026-10-13 10:00")["props"]


def test_a_game_left_before_its_end_says_so(bridge):
    bridge.recordings = [recording(result="", waves=5)]
    props = match_of(open_mods(bridge), "2026-10-14 21:30")["props"]
    assert (props["result"], props["tone"]) == ("Left", "neutral")


def test_watching_and_deleting_share_one_row_with_delete_on_the_right(bridge):
    bridge.recordings = [recording()]
    rows = [n for n in walk(match_of(open_mods(bridge), "2026-10-14 21:30")) if n["type"] == "row"]
    assert len(rows) == 1 and rows[0]["props"]["align"] == "split"
    buttons = [b for b in walk(rows[0]) if b["type"] == "button"]
    assert [b["props"]["label"] for b in buttons] == ["Watch", "Share", "Delete"]
    assert buttons[-1]["props"]["tone"] == "danger"


def matches_in(pg):
    return [m for m in walk(tab(pg, "Recordings")) if m["type"] == "match"]


def test_the_recordings_tab_lists_a_page_that_fits_with_links_to_the_others(bridge):
    bridge.recordings = [recording(f"20261014-21{i:04d}-r{i}.ltd2demo") for i in range(45)]
    pg = open_mods(bridge)
    # A guess until the page measures what fits.
    assert len(matches_in(pg)) == 4
    listed = next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "fit")
    assert listed["props"] == {"name": "recordings", "rows": 4, "guess": True, "inner": True, "even": True}
    _runtime.ui_event("core", json.dumps({"op": "fit", "page": pg["id"], "name": "recordings", "rows": 6}))
    pg = sent(bridge, "page.set")[-1]
    assert [m["props"]["date"] for m in matches_in(pg)][0] == _mods._stamp("20261014-210000-r0.ltd2demo")
    assert len(matches_in(pg)) == 6
    assert next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "fit")["props"]["guess"] is False
    assert pager_of(pg, "Recordings")["props"] == {"page": 0, "pages": 8}
    pg = go_to(pg, "Recordings", 8)
    assert len(matches_in(pg)) == 3
    assert bridge.recordings_asked[-1] == (6, 42)
    assert pager_of(pg, "Recordings")["props"] == {"page": 7, "pages": 8}
    # Only one page is ever asked for: the frame never reads every recording.
    assert all(most <= 20 for most, _ in bridge.recordings_asked)


def pager_of(pg, label):
    return next(n for n in walk(tab(pg, label)) if n["type"] == "pager")


def go_to(pg, label, number):
    """Clicks page `number` (from 1) of the tab's list."""
    return changed(pg, pager_of(pg, label), number - 1)


def test_a_page_link_past_the_end_shows_the_last_page_and_a_bad_one_nothing(bridge):
    bridge.recordings = [recording(f"20261014-21{i:04d}-r{i}.ltd2demo") for i in range(40)]
    pg = open_mods(bridge)
    pg = go_to(pg, "Recordings", 99)
    assert pager_of(pg, "Recordings")["props"] == {"page": 9, "pages": 10}
    pg = changed(pg, pager_of(pg, "Recordings"), "2")
    assert pager_of(pg, "Recordings")["props"]["page"] == 9


def test_many_recordings_keep_the_mods_page_within_one_message(bridge):
    bridge.recordings = [recording(f"20261014-21{i:04d}-r{i}.ltd2demo") for i in range(300)]
    pg = open_mods(bridge)
    # A page of recordings keeps the page well under what one message may carry
    # (UiProtocol.MaxOutgoingBytes, 1 MiB).
    assert len(json.dumps(pg)) < 65536


def test_the_recordings_tab_is_one_line_of_search_pages_filter_and_import_over_the_list(bridge):
    bridge.recordings = [recording(), recording("20261013-100000-def.ltd2demo")]
    body = tab(open_mods(bridge), "Recordings")["children"]
    assert [n["type"] for n in body] == ["bar", "fit"]
    bar = body[0]
    assert [c["type"] for c in bar["children"]] == ["input", "pager", "choice", "button"]
    search, _, show, imp = bar["children"]
    assert (search["props"]["label"], search["props"]["placeholder"]) == ("", "Search")
    assert (show["props"]["label"], show["props"]["options"]) == ("", ["All", "Won", "Lost", "Official", "Local", "Cut short"])
    assert imp["props"]["label"] == "Import"
    assert [m["type"] for m in body[-1]["children"][0]["children"]] == ["match", "match"]


def test_the_recordings_search_and_filter_look_through_every_recording(bridge):
    bridge.recordings = ([recording(f"20261014-21{i:04d}-r{i}.ltd2demo") for i in range(30)] +
                         [recording("20261013-100000-lost.ltd2demo", result="Lost", queue="Classic"),
                          recording("20261012-100000-cut.ltd2demo", cut=True, result=None)])
    pg = open_mods(bridge)
    bar = next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "bar")
    pg = changed(pg, bar["children"][0], "classic")
    assert [m["props"]["date"] for m in matches_in(pg)] == [_mods._stamp("20261013-100000-lost.ltd2demo")]
    bar = next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "bar")
    pg = changed(pg, bar["children"][0], "")
    pg = changed(pg, next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "choice"), "Cut short")
    assert [m["props"]["result"] for m in matches_in(pg)] == ["Cut short"]
    pg = changed(pg, next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "choice"), "Lost")
    assert [m["props"]["result"] for m in matches_in(pg)] == ["Lost"]
    bar = next(n for n in walk(tab(pg, "Recordings")) if n["type"] == "bar")
    pg = changed(pg, bar["children"][0], "nothing like it")
    assert matches_in(pg) == [] and "No recording matches." in texts_in(tab(pg, "Recordings"))
    # A searched page asks for its own recordings by name, never more than a page.
    assert all(len(files) <= 20 for files in bridge.named_asked)


def test_import_asks_the_core_for_a_recording_and_says_why_it_cannot(bridge):
    bridge.recordings = []
    pg = open_mods(bridge)
    click_in(pg, tab(pg, "Recordings"), "Import")
    assert bridge.imports == 1
    bridge.import_answer = "a recording is already being imported"
    click_in(pg, tab(pg, "Recordings"), "Import")
    assert sent(bridge, "toast")[-1]["text"] == "A recording is already being imported"


def test_recordings_play_with_recording_off(bridge):
    bridge.record["on"] = False
    bridge.recordings = [recording()]
    pg = open_mods(bridge)
    click_in(pg, match_of(pg, "2026-10-14 21:30"), "Watch")
    assert bridge.watched == [("20261014-213005-abc.ltd2demo", False)]


def test_deleting_a_recording_asks_first(bridge):
    bridge.recordings = [recording()]
    pg = open_mods(bridge)
    click_in(pg, match_of(pg, "2026-10-14 21:30"), "Delete")
    assert bridge.deleted == []
    pop = sent(bridge, "popup")[-1]
    assert pop["buttons"] == ["Delete", "Cancel"]
    assert "2026-10-14 21:30" in pop["text"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 1}))
    assert bridge.deleted == []
    click_in(open_mods(bridge), match_of(open_mods(bridge), "2026-10-14 21:30"), "Delete")
    pop = sent(bridge, "popup")[-1]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.deleted == ["20261014-213005-abc.ltd2demo"]


def test_a_recording_that_cannot_be_deleted_says_why(bridge):
    bridge.recordings = [recording()]
    bridge.delete_answer = "it is playing"
    pg = open_mods(bridge)
    click_in(pg, match_of(pg, "2026-10-14 21:30"), "Delete")
    pop = sent(bridge, "popup")[-1]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert any("It is playing" in json.dumps(t) for t in sent(bridge, "toast"))


def test_watch_plays_a_recording_as_a_spectator(bridge):
    bridge.recordings = [recording()]
    pg = open_mods(bridge)
    click_in(pg, match_of(pg, "2026-10-14 21:30"), "Watch")
    assert bridge.watched == [("20261014-213005-abc.ltd2demo", False)]


def test_no_recordings_says_how_to_make_some(bridge):
    assert any("Turn on Record games in the Advanced tab" in t for t in texts_in(tab(open_mods(bridge), "Recordings")))


def test_a_recording_playing_has_its_controls_in_developer_mode_only(bridge):
    bridge.watch_status = {"file": "x.ltd2demo", "map": "legiontd2", "queue": "Normal", "rate": 1.0,
                           "paused": False, "waiting": None, "seconds": 65, "length": 1800, "finished": False}
    assert "Watching" not in texts_in(tab(open_mods(bridge), "Recordings"))
    bridge.dev = True
    pg = open_mods(bridge)
    group = group_of(pg, "Watching")
    assert any("1:05 of 30:00" in t for t in texts_in(group))
    labels = [n["props"]["label"] for n in walk(group) if n["type"] == "button"]
    assert labels == ["Pause", "0.5x", "1x", "2x", "4x", "8x", "Leave"]
    click_in(pg, group, "4x")
    assert bridge.watch_controls == [("rate", 4.0)]
    pg = open_mods(bridge)
    click_in(pg, group_of(pg, "Watching"), "Pause")
    assert bridge.watch_controls[-1] == ("pause", 0.0)


def test_a_paused_recording_offers_resume(bridge):
    bridge.watch_status = {"file": "x.ltd2demo", "map": "legiontd2", "queue": "Normal", "rate": 2.0,
                           "paused": True, "waiting": None, "seconds": 0, "length": 60, "finished": False}
    bridge.dev = True
    group = group_of(open_mods(bridge), "Watching")
    assert "Resume" in [n["props"]["label"] for n in walk(group) if n["type"] == "button"]


def main_items(bridge):
    return [m["item"] for m in sent(bridge, "menu.add") if m["menu"] == "main"]


def _open_modes(bridge):
    """The game's Solo & Co-op screen opens and asks for the modes' cards."""
    _runtime.invoke("core", 2000, _mods.install)
    _runtime.ui_event("core", json.dumps({"op": "modes.want", "id": "core/modes"}))
    return sent(bridge, "modes.cards")[-1]


REVERSE = {"id": "kidev.rev:rev", "owner": "kidev.rev", "name": "rev", "title": "Weekly Revenge", "map": "legiontd2", "players": 0,
           "subtitle": "Attack the weekly build.", "image": "../../proleak/modes/kidev.rev/card.png", "tooltip": "Two lanes.",
           "hue": 120.0, "info": "Rules", "info_popup": "Attack it.\n\n- One\n- Two"}


def test_the_main_menu_has_no_modes_entry_and_the_cards_show_outside_developer_mode(bridge):
    bridge.modes_json.append(REVERSE)
    bridge.dev = False
    _runtime.invoke("core", 2000, _mods.install)
    assert [i["label"] for i in main_items(bridge)] == ["Mods"]
    _runtime.ui_event("core", json.dumps({"op": "modes.want", "id": "core/modes"}))
    assert [c["id"] for c in sent(bridge, "modes.cards")[-1]["cards"]] == ["proleak:classic", "kidev.rev:rev"]


def test_the_screen_has_a_card_per_mode_the_default_game_first(bridge):
    bridge.modes_json[0].update(subtitle="Play on a local ProLeak server any mode you want.", image="../../proleak/mode-card.gif")
    bridge.modes_json.append(REVERSE)
    shown = _open_modes(bridge)
    assert shown["id"] == "core/modes"
    assert [(c["id"], c["title"], c["image"]) for c in shown["cards"]] == [
        ("proleak:classic", "ProLeak Local", "../../proleak/mode-card.gif"), ("kidev.rev:rev", "Weekly Revenge", "../../proleak/modes/kidev.rev/card.png")]
    card = shown["cards"][1]
    assert (card["subtitle"], card["tooltip"], card["hue"], card["info"], card["info_popup"]) == (
        "Attack the weekly build.", "Two lanes.", 120.0, "Rules", "Attack it.\n\n- One\n- Two")
    # Only what the card shows goes to the page.
    assert set(card) == {"id", "title", "subtitle", "image", "tooltip", "hue", "info", "info_popup", "setup", "card", "options"}


def test_a_card_carries_its_modes_options_for_the_options_window(bridge):
    rows = [{"key": "lanes", "kind": "int", "label": "Lanes", "value": 1}]
    bridge.modes_json.append(dict(REVERSE, options=rows))
    cards = _open_modes(bridge)["cards"]
    assert cards[1]["options"] == rows
    assert cards[0]["options"] is None


def test_the_cards_follow_the_lobby_as_it_changes(bridge):
    bridge.modes_json.append(dict(REVERSE, card={"enabled": False, "reason": "Weekly Revenge is for 1 player. The lobby has 2.",
                                                 "ask_install": [], "leader_updates": False}))
    shown = _open_modes(bridge)
    assert shown["cards"][1]["card"]["reason"] == "Weekly Revenge is for 1 player. The lobby has 2."
    bridge.modes_json[1]["card"] = {"enabled": True, "reason": "", "ask_install": [], "leader_updates": False}
    _runtime.lobby_changed()
    assert sent(bridge, "modes.cards")[-1]["cards"][1]["card"]["enabled"] is True


def test_a_card_asks_the_members_lacking_its_plugin_to_install_it(bridge):
    _runtime.invoke("core", 2000, _mods.install)
    _runtime.ui_event("core", json.dumps({"op": "modes.ask_install", "id": "core/modes", "mode": "kidev.rev:rev"}))
    assert bridge.friends_actions == ["ask_install kidev.rev:rev"]


def _asked(bridge, installed=False, version="1.0.0"):
    bridge.install = {"plugin": "kidev.rev", "name": "kidev.rev", "version": "1.1.0", "mode": "kidev.rev:rev", "from": "Lea"}
    bridge.modes_json.append(REVERSE)
    if installed:
        bridge.plugins.append({"id": "kidev.rev", "name": "Weekly Revenge", "version": version, "author": "kidev", "description": "d",
                               "state": "Loaded", "reason": "", "settings": [], "values": {}})
    _runtime.invoke("core", 2000, _mods.install)
    _runtime.install_asked()
    return sent(bridge, "popup")[-1]


def test_the_leaders_install_request_asks_this_player_and_install_answers_yes(bridge):
    pop = _asked(bridge)
    assert pop["text"] == "Your lobby leader wants to play Weekly Revenge. You need to install the mod kidev.rev."
    assert pop["buttons"] == ["Install", "Decline"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.friends_actions == ["answer yes kidev.rev"]


def test_declining_the_install_answers_no(bridge):
    pop = _asked(bridge)
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 1}))
    assert bridge.friends_actions == ["answer no kidev.rev"]


def test_a_request_before_the_menu_is_there_asks_once_it_is(bridge, monkeypatch):
    monkeypatch.setattr(_mods, "installed", False)
    bridge.install = {"plugin": "kidev.rev", "name": "kidev.rev", "version": "1.1.0", "mode": "kidev.rev:rev", "from": "Lea"}
    _runtime.install_asked()
    assert sent(bridge, "popup") == []
    _runtime.invoke("core", 2000, _mods.install)
    assert sent(bridge, "popup")[-1]["buttons"] == ["Install", "Decline"]


def test_the_install_popup_passes_names_as_they_are(bridge):
    # The page draws a popup's text as text.
    bridge.install = {"plugin": "kidev.rev", "name": "<b>Rev</b>", "version": "1.1.0", "mode": "kidev.rev:none", "from": "Lea"}
    _runtime.invoke("core", 2000, _mods.install)
    _runtime.install_asked()
    assert sent(bridge, "popup")[-1]["text"] == (
        "Your lobby leader wants to play <b>Rev</b>. You need to install the mod <b>Rev</b>.")


def test_an_older_copy_is_offered_an_update(bridge):
    pop = _asked(bridge, installed=True)
    assert pop["text"] == "Your lobby leader wants to play Weekly Revenge. You need to update the mod Weekly Revenge."
    assert pop["buttons"] == ["Update", "Decline"]


def test_a_disabled_copy_of_that_version_is_offered_to_be_enabled(bridge):
    pop = _asked(bridge, installed=True, version="1.1.0")
    assert pop["text"] == "Your lobby leader wants to play Weekly Revenge. You need to enable the mod Weekly Revenge."
    assert pop["buttons"] == ["Enable", "Decline"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.friends_actions == ["answer yes kidev.rev"]


def test_a_friends_steam_change_redraws_only_the_open_invite_list(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    _runtime.invoke("core", 2000, _mods.install)
    before = len(bridge.ui)
    _runtime.people_changed()
    assert len(bridge.ui) == before
    _runtime.ui_event("core", json.dumps({"op": "lobby.party.act", "id": "core/party", "action": "invite"}))
    before = len(bridge.ui)
    _runtime.people_changed()
    assert [m["id"] for _, m in bridge.ui[before:]] == ["core/lobby-invite"]


SETUP = {
    "teams": 2,
    "cheats": True,
    "experimental": ["shared_luck"],
    "special_mode": None,
    "arcade_modes": ["fog"],
    "gold_rush": False,
    "income_and_chill": False,
}


def test_the_legion_td_2_card_opens_on_the_last_choice_and_plays_the_new_one(bridge):
    bridge.modes_json[0]["setup"] = dict(SETUP, special_modes=["giga_mercs"], arcade_mode_names=["fog"])
    bridge.modes_json.append(REVERSE)
    shown = _open_modes(bridge)
    assert shown["cards"][0]["setup"]["teams"] == 2 and shown["cards"][1]["setup"] is None
    choice = dict(SETUP, teams=4)
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "proleak:classic", "setup": choice}))
    assert bridge.classic_plays == [choice]
    bridge.classic_answer = "special_mode: expected one of giga_mercs, or null"
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "proleak:classic", "setup": choice}))
    assert [m["text"] for m in sent(bridge, "popup")] == ["Special_mode: expected one of giga_mercs, or null"]
    # A plugin's card plays its mode, whatever setup a message carries.
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "kidev.rev:rev", "setup": choice}))
    assert bridge.mode_plays == ["kidev.rev:rev"] and len(bridge.classic_plays) == 2


def test_only_the_core_asks_for_the_cards(bridge):
    bridge.dev = True
    _runtime.invoke("core", 2000, _mods.install)
    _runtime.ui_event("p.other", json.dumps({"op": "modes.want", "id": "p.other/modes"}))
    assert sent(bridge, "modes.cards") == []


def test_a_card_plays_its_mode_and_the_default_game_plays_as_before(bridge):
    bridge.modes_json.append(REVERSE)
    _open_modes(bridge)
    before = getattr(bridge, "local_plays", 0)
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "proleak:classic"}))
    assert bridge.local_plays == before + 1
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "kidev.rev:rev"}))
    assert bridge.mode_plays == ["kidev.rev:rev"]
    # The game's loading screen follows at once; a toast would flash and vanish.
    assert not any(m["op"] == "toast" for _, m in bridge.ui)


def test_a_mode_that_cannot_start_says_why(bridge):
    bridge.modes_json.append(REVERSE)
    bridge.mode_answer = "the mode kidev.rev:rev could not be set up: no lanes"
    _open_modes(bridge)
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "kidev.rev:rev"}))
    # A popup, which waits for the player: a toast shows only once the menu is back.
    assert ["could not be set up" in m["text"] for m in sent(bridge, "popup")] == [True]
    assert sent(bridge, "toast") == []


def test_only_the_core_plays_a_card(bridge):
    bridge.modes_json.append(REVERSE)
    _open_modes(bridge)
    _runtime.ui_event("p.other", json.dumps({"op": "modes.play", "id": "p.other/modes", "mode": "kidev.rev:rev"}))
    assert bridge.mode_plays == []


def test_the_same_game_shows_one_line(bridge):
    pg = open_mods(bridge)
    adv = tab(pg, "About")
    assert badges({"tree": adv})["Game version"] == ("As built", "good")
    assert "Running game 26.9, the one ProLeak was built for." in texts_in(adv)


def test_a_changed_game_lists_what_is_off_and_runs_it_anyway(bridge):
    bridge.drift = {"built": "26.10a", "running": "26.10b", "same": False, "files_differ": True, "features": [
        {"id": "world", "state": "Changed", "reason": "`Assets.Services.Game::Units` changed (its code or signature changed)"},
        {"id": "recorder", "state": "Missing", "reason": "`GameServerWelcomeMessage::hexGameId` is missing (no longer exists)"},
        {"id": "camera", "state": "Forced", "reason": "`CameraApi::MoveCamera` changed"},
    ], "unknown": []}
    pg = open_mods(bridge)
    adv = tab(pg, "About")
    assert badges({"tree": adv})["Game version"] == ("Changed", "busy")
    lines = texts_in(adv)
    assert "Built for game 26.10a, running 26.10b." in lines
    assert any(t.startswith("world: changed. `Assets.Services.Game::Units` changed") for t in lines)
    assert any(t.startswith("recorder: missing on this game version.") for t in lines)
    assert any(t.startswith("camera: running anyway.") for t in lines)
    labels = [n["props"].get("label") for n in walk(adv) if n.get("type") == "button"]
    assert "Run world anyway" in labels
    assert "Run recorder anyway" not in labels
    click(pg, "Run world anyway")
    assert bridge.forced == ["world"]


def test_messages_proleak_does_not_know_are_listed(bridge):
    bridge.drift = {"built": "26.10a", "running": "26.10b", "same": False, "files_differ": True, "features": [], "unknown": [
        {"name": "NewThingMessage", "tag": 2, "subject": 371, "count": 14, "detail": "ProLeak does not know it"},
        {"name": "SetWaveNumberMessage", "tag": 0, "subject": 0, "count": 1, "detail": "the game left 4 bytes of it unread"},
    ]}
    lines = texts_in(tab(open_mods(bridge), "About"))
    assert "The server sent NewThingMessage (2, 371) 14 times. ProLeak does not know this message." in lines
    assert "SetWaveNumberMessage: the game left 4 bytes of it unread; recordings that hold it do not play back." in lines


def test_a_playback_the_game_could_not_read_says_where_it_stopped(bridge):
    bridge.watch_status = {"file": "x.ltd2demo", "map": "legiontd2", "queue": "Normal", "rate": 1.0,
                           "paused": True, "waiting": None, "seconds": 125, "length": 600, "finished": False,
                           "stopped": "the game could not read SetWaveTimeMessage at 2:05"}
    bridge.dev = True
    pg = open_mods(bridge)
    adv = tab(pg, "Recordings")
    assert "Playback stopped: the game could not read SetWaveTimeMessage at 2:05." in texts_in(adv)
    assert badges({"tree": adv})["Watching"] == ("Paused", "neutral")


def _recording(bridge):
    bridge.recordings = [{"file": "20261015-120000-a.ltd2demo", "map": "legiontd2", "queue": "Normal", "result": "Won", "waves": 12,
                          "size": 3000000, "cut": False}]


def test_a_recording_of_this_game_plays_at_once(bridge):
    _recording(bridge)
    bridge.watch_check = {"kind": "Same", "lines": []}
    click(open_mods(bridge), "Watch")
    assert bridge.watched == [("20261015-120000-a.ltd2demo", False)]
    assert not sent(bridge, "popup")


def test_a_recording_of_another_version_asks_first(bridge):
    _recording(bridge)
    lines = ["The game version (26.10a) this was played on is not the version running (26.10b).",
             "This recording can be replayed, but it cannot be assumed to be 100% matching the original game it recorded."]
    bridge.watch_check = {"kind": "Translated", "lines": lines}
    click(open_mods(bridge), "Watch")
    assert bridge.watched == []
    pop = sent(bridge, "popup")[-1]
    assert pop["text"] == "\n".join(lines)
    assert pop["buttons"] == ["Watch anyway", "Cancel"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.watched == [("20261015-120000-a.ltd2demo", True)]


def test_a_recording_that_cannot_play_says_why(bridge):
    _recording(bridge)
    bridge.watch_check = {"kind": "Refused", "lines": ["The game version (26.10a) this was played on is not the version running (26.10b).",
                                                       "This recording cannot be replayed because `Wave` no longer exists in this game."]}
    click(open_mods(bridge), "Watch")
    pop = sent(bridge, "popup")[-1]
    assert pop["buttons"] == ["Close"]
    assert "no longer exists" in pop["text"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.watched == []


def test_a_long_recording_is_read_first_then_plays(bridge):
    # A long game takes longer to read than a click may: ProLeak reads it aside and goes on once read.
    _recording(bridge)
    bridge.watch_checks = [{"kind": "Reading", "lines": []}, {"kind": "Same", "lines": []}]
    click(open_mods(bridge), "Watch")
    assert bridge.watched == []
    assert any("Reading the recording" in json.dumps(t) for t in sent(bridge, "toast"))
    _runtime.mods_changed()                 # the core: the read is done
    assert bridge.watched == [("20261015-120000-a.ltd2demo", False)]
    _runtime.mods_changed()                 # once only
    assert len(bridge.watched) == 1


def test_a_match_history_row_watches_its_recording(bridge):
    _runtime.ui_event("core", json.dumps({"op": "history.watch", "id": "core/history", "file": "20261020-143230-abc.ltd2demo"}))
    assert bridge.watched == [("20261020-143230-abc.ltd2demo", False)]


def test_a_match_history_row_never_watches_outside_the_recordings_folder(bridge):
    for bad in ("../x.ltd2demo", "a\\b.ltd2demo", "", 5):
        _runtime.ui_event("core", json.dumps({"op": "history.watch", "id": "core/history", "file": bad}))
    assert bridge.watched == []


def test_a_match_history_row_shares_its_recording(bridge):
    _runtime.ui_event("core", json.dumps({"op": "history.share", "id": "core/history", "file": "20261020-143230-abc.ltd2demo"}))
    assert bridge.shared == ["20261020-143230-abc.ltd2demo"]


def test_a_match_history_row_never_shares_outside_the_recordings_folder(bridge):
    for bad in ("../x.ltd2demo", "a\\b.ltd2demo", "", 5):
        _runtime.ui_event("core", json.dumps({"op": "history.share", "id": "core/history", "file": bad}))
    assert bridge.shared == []


def test_a_failed_check_for_proleak_updates_shows(bridge):
    bridge.distribution = distribution(core={"current": "0.1.0", "latest": None, "notes": None, "state": "idle", "error": None,
                                              "check_error": "ProLeak's latest release could not be looked up (offline)"})
    pg = open_mods(bridge)
    assert any(t == "ProLeak could not check for updates: ProLeak's latest release could not be looked up (offline)."
               for t in texts_in(pg["tree"]))
    bridge.distribution = distribution()
    _runtime.mods_changed()
    assert not any("could not check" in t for t in texts_in(sent(bridge, "page.set")[-1]["tree"]))


def test_a_failed_check_for_a_plugins_update_shows_on_its_row(bridge):
    d = distribution()
    d["plugins"]["a.one"].update(check_error="release lookup failed (offline)")
    bridge.distribution = d
    pg = open_mods(bridge)
    assert "Could not check for updates: release lookup failed (offline)." in texts_in(group_of(pg, "One"))


def change(pg, node, value):
    _runtime.ui_event("core", json.dumps({"op": "event", "page": pg["id"], "wid": node["wid"], "kind": "change", "value": value}))


def choices_of(pg):
    return {n["props"]["label"]: n for n in walk(group_of(pg, "Recordings")) if n["type"] == "multi"}


def test_a_shared_copy_keeps_the_names_and_the_account_ids_of_the_players_ticked(bridge):
    choices = choices_of(open_mods(bridge))
    assert list(choices) == ["Shared copies keep the names of", "Shared copies keep the account ids of"]
    assert all(c["props"]["options"] == ["You", "Your teammates", "Your opponents"] and c["props"]["help"] for c in choices.values())
    assert [c["props"]["value"] for c in choices.values()] == [["You"], []]


def test_a_share_choice_changed_is_saved_with_the_other(bridge):
    pg = open_mods(bridge)
    change(pg, choices_of(pg)["Shared copies keep the account ids of"], ["Your opponents"])
    assert bridge.record["share_keep"] == ["my_name", "enemy_ids"]
    pg = sent(bridge, "page.set")[-1]
    change(pg, choices_of(pg)["Shared copies keep the names of"], ["Your teammates", "Your opponents"])
    assert bridge.record["share_keep"] == ["ally_names", "enemy_names", "enemy_ids"]
    pg = sent(bridge, "page.set")[-1]
    assert [c["props"]["value"] for c in choices_of(pg).values()] == [["Your teammates", "Your opponents"], ["Your opponents"]]


def test_move_old_recordings_has_a_question_mark_saying_what_it_does(bridge):
    row = next(n for n in walk(group_of(open_mods(bridge), "Recordings"))
               if n["type"] == "row" and any(c["props"].get("label") == "Move old recordings" for c in n["children"]))
    assert [c["type"] for c in row["children"]] == ["button", "hint"]
    assert "recordings/.old" in row["children"][1]["props"]["text"]


def test_each_recording_has_a_share_button(bridge):
    bridge.recordings = [recording()]
    pg = open_mods(bridge)
    click_in(pg, match_of(pg, "2026-10-14 21:30"), "Share")
    assert bridge.shared == ["20261014-213005-abc.ltd2demo"]


def test_a_recording_that_cannot_be_shared_says_why(bridge):
    bridge.recordings = [recording()]
    bridge.share_answer = "this game is still being recorded to it"
    pg = open_mods(bridge)
    click_in(pg, match_of(pg, "2026-10-14 21:30"), "Share")
    toast = sent(bridge, "toast")[-1]
    assert (toast["header"], toast["text"]) == ("Recordings", "This game is still being recorded to it")


def test_a_recording_without_its_end_screen_shows_the_creature_of_its_last_wave(bridge):
    bridge.recordings = [recording(waves=7, card=None, wave_icon="hud/img/icons/Wave7.png")]
    game = match_of(open_mods(bridge), "2026-10-14 21:30")["props"]
    assert game["wave_icon"] == "hud/img/icons/Wave7.png"


def test_a_plugin_shows_its_icon_on_the_left_or_the_helmet(bridge):
    bridge.plugins[0]["icon"] = "proleak/icons/a.one/icon.png?v=1"
    assert group_of(open_mods(bridge), "One")["props"]["icon"] == "proleak/icons/a.one/icon.png?v=1"
    bridge.plugins[0]["icon"] = None
    assert group_of(open_mods(bridge), "One")["props"]["icon"] == "proleak/bot-base.svg"


def test_a_registry_plugin_shows_its_name_author_and_icon_once_looked_up(bridge):
    d = distribution()
    d["registry"][0].update(name="Names", author="kidev", icon="proleak/icons/kidev.names/icon.png?v=2")
    bridge.distribution = d
    pg = open_mods(bridge)
    names = group_of(pg, "Names")
    assert names["props"]["icon"] == "proleak/icons/kidev.names/icon.png?v=2"
    assert [n["props"]["author"] for n in walk(names) if n["type"] == "byline"] == ["kidev"]
    # Before its lookup an entry shows its id, and the helmet.
    assert group_of(pg, "kidev.future")["props"]["icon"] == "proleak/bot-base.svg"


def test_the_helmet_is_a_file_the_game_ui_has():
    ui_host = (pathlib.Path(__file__).resolve().parents[2] / "src/ProLeak.Game/Ui/UiHost.cs").read_text()
    assert '"bot-base.svg"' in ui_host and 'Folder = "proleak"' in ui_host


def test_an_installed_plugin_is_uninstalled_once_confirmed(bridge):
    bridge.distribution = distribution()
    pg = open_mods(bridge)
    # Uninstall is red, the last button on the right.
    end = [n for n in walk(group_of(pg, "One")) if n["type"] == "row" and (n.get("props") or {}).get("align") == "end"][0]
    assert (end["children"][-1]["props"]["label"], end["children"][-1]["props"]["tone"]) == ("Uninstall", "danger")
    click(pg, "Uninstall")
    popup = sent(bridge, "popup")[-1]
    assert "Uninstall One?" in str(popup)
    assert bridge.installs == []
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": popup["id"], "index": 0}))
    assert bridge.installs == [("uninstall", "a.one")]
    assert badges(sent(bridge, "page.set")[-1])["One"] == ("Uninstalling...", "busy")


def test_an_installed_plugin_without_an_icon_shows_its_latest_versions(bridge):
    d = distribution()
    d["registry"].append({"id": "a.one", "repo": "a/one", "description": "", "latest": "0.1.0", "reason": None,
                          "installed": "0.1.0", "from_registry": True, "busy": False, "error": None,
                          "icon": "proleak/icons/a.one/a.one-v0.2.0.png"})
    bridge.distribution = d
    bridge.plugins[0]["icon"] = None
    assert group_of(open_mods(bridge), "One")["props"]["icon"] == "proleak/icons/a.one/a.one-v0.2.0.png"


def advanced_entry(pg, title):
    return group_of(pg, title)


# The settings of the top bar's waves, by their key of proleak.yml.
WAVE_BAR = {"wave_signals": "Team signals on the top bar's waves", "wave_timer_types": "Wave types beside the timer",
            "wave_type_chart": "Damage chart in the wave tooltips",
            "wave_hover_fighter": "Recommended fighter for the wave under the mouse"}


def toggle_in(pg, label):
    return next(n for n in walk(tab(pg, "Advanced")) if n["type"] == "toggle" and n["props"]["label"] == label)


def test_developer_mode_is_turned_on_and_off_in_the_advanced_tab(bridge):
    bridge.distribution = distribution()
    pg = open_mods(bridge)
    assert toggle_in(pg, "Enabled")["props"]["value"] is False
    change(pg, toggle_in(pg, "Enabled"), True)
    assert bridge.dev_sets == [True]
    pg = sent(bridge, "page.set")[-1]
    dev = group_of(pg, "Developer mode")
    assert [n["props"]["label"] for n in walk(dev) if n["type"] == "toggle"] == ["Enabled", "Record debug games"]
    assert "Stream" not in badges({"tree": dev})
    click(pg, "Add a plugin")
    assert bridge.dev_imports == 1


def test_the_settings_are_one_line_each_and_on_until_turned_off(bridge):
    pg = open_mods(bridge)
    special, replays = group_of(pg, "Special settings"), group_of(pg, "Replay settings")
    assert [(n["props"]["label"], n["props"]["value"]) for n in walk(special) if n["type"] in ("toggle", "choice")] == [
        ("Optimize split screens", True), ("Group the sends over each cave", True), ("ProLeak's debug controls", True),
        ("Free purchases in the Sandbox", True), ("Detailed tooltips by default", False), *[(label, True) for label in WAVE_BAR.values()]]
    controls = [n for g in (special, replays) for n in walk(g) if n["type"] in ("toggle", "choice")]
    assert [(n["props"]["label"], n["props"]["value"]) for n in controls[5 + len(WAVE_BAR):]] == [("View at the start", "Overview"),
        ("Hide the interface at the start", True), ("Show the timeline at the start", True),
        ("View when a build phase starts", "Keep the current view"), ("View when a fight starts", "Keep the current view"),
        ("2v2 overview", "One camera, as the game"), ("Every lane's fighters in build phases", True), ("Fighter icons in build phases", "Over the units"),
        ("Catching up after a jump", "Smooth")]
    # What each does is in its "?" tooltip: no text outside the lines.
    assert all(n["props"].get("help") for n in controls)
    assert not [n for g in (special, replays) for n in walk(g) if n["type"] in ("text", "button")]
    change(pg, toggle_in(pg, "Group the sends over each cave"), False)
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "Optimize split screens"), False)
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "ProLeak's debug controls"), False)
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "Free purchases in the Sandbox"), False)
    assert toggle_in(open_mods(bridge), "Free purchases in the Sandbox")["props"]["value"] is False
    assert bridge.refund_sets == [False]
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "Detailed tooltips by default"), True)
    assert toggle_in(open_mods(bridge), "Detailed tooltips by default")["props"]["value"] is True
    assert bridge.tooltip_sets == [True]
    assert bridge.controls_sets == [False]
    assert bridge.cave_sets == [False]
    assert bridge.savings_sets == [False]


@pytest.mark.parametrize("key", WAVE_BAR)
def test_each_setting_of_the_top_bars_waves_turns_off_and_on_alone(bridge, key):
    change(open_mods(bridge), toggle_in(open_mods(bridge), WAVE_BAR[key]), False)
    assert bridge.wave_bar_sets == [(key, False)]
    pg = open_mods(bridge)
    assert {label: toggle_in(pg, label)["props"]["value"] for label in WAVE_BAR.values()} == {
        label: k != key for k, label in WAVE_BAR.items()}
    change(pg, toggle_in(pg, WAVE_BAR[key]), True)
    assert bridge.wave_bar_sets[-1] == (key, True)


def test_the_game_menu_background_is_a_percent_slider_that_saves_whole_numbers(bridge):
    bridge.game_menu_opacity = 60
    pg = open_mods(bridge)
    sliders = [n for n in walk(group_of(pg, "Special settings")) if n["type"] == "slider"]
    assert [(n["props"]["label"], n["props"]["min"], n["props"]["max"], n["props"]["step"], n["props"]["value"])
            for n in sliders][0] == ("Game menu background", 0, 100, 5, 60)
    assert sliders[0]["props"].get("help")
    change(pg, sliders[0], 35.0)
    assert bridge.menu_opacity_sets == [35]


def test_the_plugins_time_limit_follows_the_game_menu_background_and_saves_whole_milliseconds(bridge):
    bridge.handler_limit = 80
    pg = open_mods(bridge)
    sliders = [n for n in walk(group_of(pg, "Special settings")) if n["type"] == "slider"]
    assert [n["props"]["label"] for n in sliders] == ["Game menu background", "Slow plugin limit"]
    limit = sliders[1]
    assert (limit["props"]["min"], limit["props"]["max"], limit["props"]["value"]) == (10, 500, 80)
    assert limit["props"].get("help")
    change(pg, limit, 120.0)
    assert bridge.handler_limit_sets == [120]


def test_keys_can_act_as_shift_ctrl_and_alt_and_a_modifier_key_is_refused(bridge):
    pg = open_mods(bridge)
    keys = [n for n in walk(group_of(pg, "Special settings")) if n["type"] == "key"]
    assert [(n["props"]["label"], n["props"]["value"], n["props"]["default"]) for n in keys] == [
        ("Key acting as Shift", "", ""), ("Key acting as Ctrl", "", ""), ("Key acting as Alt", "Mouse4", "")]
    assert all(n["props"].get("help") for n in keys)
    change(pg, keys[0], "Mouse3")
    pg = open_mods(bridge)
    alt = [n for n in walk(group_of(pg, "Special settings")) if n["type"] == "key"][2]
    change(pg, alt, "")
    pg = open_mods(bridge)
    ctrl = [n for n in walk(group_of(pg, "Special settings")) if n["type"] == "key"][1]
    change(pg, ctrl, "RightAlt")
    assert bridge.modifier_sets == [("shift", "Mouse3"), ("alt", None), ("ctrl", "RightAlt")]
    assert bridge.modifier_keys == {"shift": "Mouse3"}
    assert sent(bridge, "toast")[-1]["text"] == "A modifier key cannot act as another"


def test_the_replay_catch_up_is_a_choice_from_normal_speed_to_the_fastest(bridge):
    pg = open_mods(bridge)
    pick = [n for n in walk(group_of(pg, "Replay settings")) if n["type"] == "choice"][-1]
    assert (pick["props"]["label"], pick["props"]["options"], pick["props"]["value"]) == (
        "Catching up after a jump", ["Normal speed", "Smooth", "Balanced", "Fast", "Fastest"], "Smooth")
    change(pg, pick, "Fastest")
    assert bridge.catch_up_sets == ["fastest"]
    pg = open_mods(bridge)
    assert [n for n in walk(group_of(pg, "Replay settings")) if n["type"] == "choice"][-1]["props"]["value"] == "Fastest"


def test_the_replay_settings_set_autotab_its_icons_and_what_a_replay_starts_with(bridge):
    def choice(pg, label):
        return next(n for n in walk(group_of(pg, "Replay settings")) if n["type"] == "choice" and n["props"]["label"] == label)

    pg = open_mods(bridge)
    assert choice(pg, "Fighter icons in build phases")["props"]["options"] == ["Over the units", "Alone, units hidden", "On the ground, under the units"]
    assert choice(pg, "View at the start")["props"]["options"] == ["Overview", "Overview from above", "Standard"]
    change(pg, choice(pg, "Fighter icons in build phases"), "Alone, units hidden")
    pg = open_mods(bridge)
    change(pg, choice(pg, "View at the start"), "Overview from above")
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "Every lane's fighters in build phases"), False)
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "Hide the interface at the start"), False)
    pg = open_mods(bridge)
    change(pg, toggle_in(pg, "Show the timeline at the start"), False)
    assert bridge.replay_sets == [("replay_autotab_icons", "alone"), ("replay_start_view", "top_down"), ("replay_autotab", "false"),
                                  ("replay_start_hide_interface", "false"), ("replay_start_timeline", "false")]
    pg = open_mods(bridge)
    assert choice(pg, "Fighter icons in build phases")["props"]["value"] == "Alone, units hidden"
    assert choice(pg, "View at the start")["props"]["value"] == "Overview from above"
    assert toggle_in(pg, "Show the timeline at the start")["props"]["value"] is False
    assert choice(pg, "View when a build phase starts")["props"]["options"] == ["Keep the current view", "Overview", "Overview from above"]
    change(pg, choice(pg, "View when a build phase starts"), "Overview from above")
    pg = open_mods(bridge)
    change(pg, choice(pg, "View when a fight starts"), "Overview")
    assert bridge.replay_sets[-2:] == [("replay_build_view", "top_down"), ("replay_fight_view", "overview")]
    pg = open_mods(bridge)
    assert choice(pg, "2v2 overview")["props"]["options"] == ["One camera, as the game", "Two cameras, as 4v4"]
    assert choice(pg, "2v2 overview")["props"]["value"] == "One camera, as the game"
    change(pg, choice(pg, "2v2 overview"), "Two cameras, as 4v4")
    assert bridge.replay_sets[-1] == ("replay_2v2_overview", "two_cameras")


def test_debug_games_show_what_they_take_and_offer_the_report_the_zip_and_clearing(bridge):
    bridge.dev = True
    pg = open_mods(bridge)
    dev = group_of(pg, "Developer mode")
    assert toggle_in(pg, "Record debug games")["props"]["value"] is True
    # What they take is in the switch's "?" tooltip.
    assert "3 games (2 on the official servers), 5.0 MB." in toggle_in(pg, "Record debug games")["props"]["help"]
    labels = [n["props"]["label"] for n in walk(dev) if n["type"] == "button"]
    assert labels[:3] == ["Share report", "Share debug games", "Clear"]
    click(pg, "Share debug games")
    assert bridge.debug_shared == 1
    # Clearing asks first; Cancel keeps them.
    click(open_mods(bridge), "Clear")
    pop = sent(bridge, "popup")[-1]
    assert pop["buttons"] == ["Remove", "Cancel"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 1}))
    assert getattr(bridge, "debug_cleared", 0) == 0
    click(open_mods(bridge), "Clear")
    pop = sent(bridge, "popup")[-1]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.debug_cleared == 1


def test_debug_games_say_they_are_being_counted_until_the_count_is_in(bridge):
    bridge.dev = True
    bridge.debug.update(games=None, official=None, bytes=None)
    assert toggle_in(open_mods(bridge), "Record debug games")["props"]["help"].endswith("Counting the debug games...")
    bridge.debug.update(games=1, official=0, bytes=512)
    assert "1 game (0 on the official servers), 512 B." in toggle_in(open_mods(bridge), "Record debug games")["props"]["help"]


def test_the_report_says_it_is_being_made_and_hides_the_buttons_meanwhile(bridge):
    bridge.dev = True
    pg = open_mods(bridge)
    pg = click(pg, "Share report")
    assert bridge.debug_reported == 1
    dev = group_of(pg, "Developer mode")
    assert any(t.startswith("Making the report: replaying game 1 of 2") for t in texts_in(dev))
    assert not {"Share report", "Share debug games", "Clear"} & {n["props"]["label"] for n in walk(dev) if n["type"] == "button"}
    bridge.debug.update(work=None)
    labels = {n["props"]["label"] for n in walk(group_of(open_mods(bridge), "Developer mode")) if n["type"] == "button"}
    assert {"Share report", "Share debug games", "Clear"} <= labels


def test_clearing_says_it_is_under_way_then_names_what_failed(bridge):
    bridge.dev = True
    click(open_mods(bridge), "Clear")
    pop = sent(bridge, "popup")[-1]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    dev = group_of(open_mods(bridge), "Developer mode")
    assert "Removing the debug games..." in texts_in(dev)
    assert not {"Share report", "Share debug games", "Clear"} & {n["props"]["label"] for n in walk(dev) if n["type"] == "button"}
    bridge.debug.update(work=None, problem="they could not all be removed: in use")
    dev = group_of(open_mods(bridge), "Developer mode")
    assert "The debug games could not be cleared: they could not all be removed: in use." in texts_in(dev)


def test_debug_games_turned_off_show_only_their_switch(bridge):
    bridge.dev = True
    bridge.debug["on"] = False
    pg = open_mods(bridge)
    dev = group_of(pg, "Developer mode")
    assert not {"Share report", "Share debug games", "Clear"} & {n["props"]["label"] for n in walk(dev) if n["type"] == "button"}
    change(pg, toggle_in(pg, "Record debug games"), True)
    assert bridge.debug["on"] is True


def test_a_developer_plugin_is_marked_and_deleted_with_a_warning(bridge):
    _mods._removing.clear()
    bridge.dev = True
    d = distribution()
    d["plugins"]["a.one"].update(dev=True, from_registry=False)
    bridge.distribution = d
    pg = open_mods(bridge)
    one = group_of(pg, "One")
    assert one["props"]["corner"] == "Local"
    assert "corner" not in group_of(pg, "kidev.names")["props"]
    labels = [n["props"]["label"] for n in walk(one) if n["type"] == "button"]
    assert "Delete" in labels and "Uninstall" not in labels
    click(pg, "Delete")
    popup = str(sent(bridge, "popup")[-1])
    assert "ProLeak/plugins/a.one" in popup and "Disable" in popup
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": sent(bridge, "popup")[-1]["id"], "index": 0}))
    assert bridge.installs == [("uninstall", "a.one")]


def test_without_developer_mode_a_developer_plugin_is_hidden(bridge):
    d = distribution()
    d["plugins"]["a.one"].update(dev=True, from_registry=False)
    bridge.distribution = d
    pg = open_mods(bridge)
    try:
        group_of(pg, "One")
        raise AssertionError("the developer plugin shows")
    except AssertionError as e:
        assert "no entry titled One" in str(e)



LEA = "76561198000000001"
ANN = "76561198000000002"
BOB = "76561198000000003"


def member(steam, name, slot=0, state="menu", leader=False, me=False, same_version=True, version="0.1.0", avatar="icons/Ann.png"):
    team = "none" if not slot else "west" if slot <= 4 else "east"
    return {"steam": steam, "playfab": name.upper() + "PF", "name": name, "slot": slot, "team": team, "state": state, "leader": leader,
            "same_version": same_version, "version": version, "avatar": avatar, "me": me}


def lobby(role, *members, policy="leader", rejoin=False, update_to=None, bots=(), locked=(), chat=(), running=False):
    return {"available": True, "lobby": "1", "role": role, "policy": policy, "mode": "", "running": running, "rejoin": rejoin,
            "update_to": update_to, "members": list(members), "bots": list(bots), "locked": list(locked), "chat": list(chat)}


def multiplayer(bridge):
    return tab(open_mods(bridge), "Multiplayer")


def labels_in(node):
    return [n["props"]["label"] for n in walk(node) if n["type"] == "button"]


def member_of(node, name):
    return next(n for n in walk(node) if n["type"] == "member" and n["props"]["name"] == name)


def names_in(node):
    return [n["props"]["name"] for n in walk(node) if n["type"] == "member"]


def slots_of(node):
    return [n for n in walk(node) if n["type"] == "slot"]


def slot_of(node, number):
    return next(n for n in slots_of(node) if n["props"]["number"] == number)


def pool_of(node):
    return next(n for n in walk(node) if n["type"] == "pool")


def tone_of(node, label):
    return next(n for n in walk(node) if n["type"] == "button" and n["props"]["label"] == label)["props"].get("tone")


def fire(pg, node, kind, value=None):
    msg = {"op": "event", "page": pg["id"], "wid": node["wid"], "kind": kind}
    if value is not None:
        msg["value"] = value
    _runtime.ui_event("core", json.dumps(msg))
    return sent(bridge_of(), "page.set")[-1]


def chat_of(node):
    return next(n for n in walk(node) if n["type"] == "chat")


def entry_of(node, title):
    return next(g for g in walk(node) if g["type"] == "group" and any(n["type"] == "heading" and n["props"]["text"] == title for n in walk(g)))


def test_the_multiplayer_tab_shows_for_everyone_and_opens_a_lobby(bridge):
    bridge.friends = lobby("none")
    pg = open_mods(bridge)
    assert "unavailable" not in tab(pg, "Multiplayer")["props"]
    click(pg, "Open a lobby")
    assert bridge.friends_actions == ["open"]


def test_without_steam_the_friends_tab_says_so(bridge):
    assert "Playing with friends needs Steam." in texts_in(multiplayer(bridge))


def test_eight_slots_show_even_when_empty(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", slot=1, leader=True, me=True), member(ANN, "Ann", slot=6, state="game"),
                           member(BOB, "Bob", state="installing", avatar=""), bots=[3], locked=[8])
    mp = multiplayer(bridge)
    teams = [t for t in walk(mp) if t["type"] == "team"]
    assert [(t["props"]["title"], t["props"]["side"], t["props"]["count"], t["props"]["seats"]) for t in teams] == [
        ("West team", "west", 2, 4), ("East team", "east", 1, 4)]
    assert [[s["props"]["number"] for s in slots_of(t)] for t in teams] == [[1, 2, 3, 4], [5, 6, 7, 8]]
    assert [s["props"]["state"] for s in slots_of(mp)] == ["player", "empty", "bot", "empty", "empty", "player", "empty", "locked"]
    assert names_in(slot_of(mp, 3)) == ["ProLeak BOT"]
    assert member_of(slot_of(mp, 3), "ProLeak BOT")["props"]["icon"] == "proleak/bot-base.svg"
    assert names_in(pool_of(mp)) == ["Bob"]
    lea, ann, bob = (member_of(mp, n)["props"] for n in ("Lea", "Ann", "Bob"))
    assert [(m["state"], m["tone"]) for m in (lea, ann, bob)] == [("In menu", "neutral"), ("In a game", "busy"), ("Installing", "busy")]
    assert (lea["tags"], ann["tags"]) == (["Leader", "You"], [])
    assert (lea["icon"], bob["icon"]) == ("hud/img/icons/Ann.png", "hud/img/icons/DefaultAvatar.png")


def test_join_takes_an_empty_slot_and_move_here_goes_back_to_no_team(bridge):
    bridge.friends = lobby("member", member(LEA, "Lea", slot=1, leader=True), member(ANN, "Ann", me=True), locked=[2])
    pg = open_mods(bridge)
    mp = tab(pg, "Multiplayer")
    assert [s["props"]["join"] for s in slots_of(mp) if s["props"]["state"] != "player"] == [False] + [True] * 6
    assert [labels_in(s) for s in slots_of(mp)] == [[]] * 8
    assert labels_in(pool_of(mp)) == []
    fire(pg, slot_of(mp, 6), "click")
    assert bridge.friends_actions == ["slot 6"]
    bridge.friends = lobby("member", member(LEA, "Lea", slot=1, leader=True), member(ANN, "Ann", slot=6, me=True))
    pg = open_mods(bridge)
    mp = tab(pg, "Multiplayer")
    assert pool_of(mp)["props"]["empty"] is True
    click_in(pg, pool_of(mp), "Move here")
    assert bridge.friends_actions[-1] == "slot 0"


def test_only_the_leader_adds_removes_and_locks(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", slot=1, leader=True, me=True), bots=[3], locked=[2])
    pg = open_mods(bridge)
    mp = tab(pg, "Multiplayer")
    assert [labels_in(slot_of(mp, n)) for n in (2, 3, 4)] == [["Unlock"], ["Remove bot"], ["Add bot", "Lock"]]
    assert tone_of(slot_of(mp, 3), "Remove bot") == "danger"
    for number, label in ((4, "Add bot"), (4, "Lock"), (3, "Remove bot"), (2, "Unlock")):
        pg = click_in(pg, slot_of(tab(pg, "Multiplayer"), number), label)
    assert bridge.friends_actions == ["bot 4", "lock 4", "unbot 3", "unlock 2"]
    bridge.friends = lobby("member", member(LEA, "Lea", slot=1, leader=True), member(ANN, "Ann", me=True), bots=[3], locked=[2])
    mp = multiplayer(bridge)
    assert [labels_in(slot_of(mp, n)) for n in (2, 3, 4)] == [[], [], []]


def test_no_team_players_wait_in_the_pool_up_to_eight(bridge):
    others = [member(str(76561198000000010 + i), f"P{i}") for i in range(7)]
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True), *others)
    mp = multiplayer(bridge)
    pool = pool_of(mp)
    assert (pool["props"]["title"], pool["props"]["note"]) == ("No team", "Each player here joins a team when the game starts.")
    assert names_in(pool) == ["Lea"] + [f"P{i}" for i in range(7)]
    assert [s["props"]["state"] for s in slots_of(mp)] == ["empty"] * 8


def test_leave_and_kick_are_red(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True), member(ANN, "Ann"))
    mp = multiplayer(bridge)
    assert tone_of(mp, "Leave the lobby") == "danger"
    assert tone_of(member_of(mp, "Ann"), "Kick") == "danger"
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    assert tone_of(multiplayer(bridge), "Close the lobby") == "danger"


def test_leave_close_and_rejoin_stand_in_the_lobby_box_at_the_top(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    head = multiplayer(bridge)["children"][0]
    assert "Close the lobby" in labels_in(head)
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True), member(ANN, "Ann", me=True))
    bridge.friends["rejoin"] = True
    head = multiplayer(bridge)["children"][0]
    assert labels_in(head)[-2:] == ["Rejoin the game", "Leave the lobby"]


def test_a_player_drags_their_own_card_and_the_leader_any_card(bridge):
    bridge.friends = lobby("member", member(LEA, "Lea", slot=1, leader=True), member(ANN, "Ann", me=True), member(BOB, "Bob", slot=5),
                           bots=[3], locked=[4])
    pg = open_mods(bridge)
    mp = tab(pg, "Multiplayer")
    cards = {n["props"]["name"]: n["props"].get("drag") for n in walk(mp) if n["type"] == "member"}
    assert cards == {"Lea": None, "Ann": ANN, "Bob": None, "ProLeak BOT": None}
    assert [n for n in (2, 6, 7, 8) if slot_of(mp, n)["props"].get("drop")] == [2, 6, 7, 8]
    assert [slot_of(mp, n)["props"].get("drop", False) for n in (1, 3, 4)] == [False, False, False]
    assert (slot_of(mp, 2)["props"]["accepts"], pool_of(mp)["props"]["accepts"]) == (["player", "bot"], ["player"])
    pg = fire(pg, slot_of(mp, 7), "change", ANN)
    fire(pg, pool_of(tab(pg, "Multiplayer")), "change", ANN)
    assert bridge.friends_actions == [f"place {ANN} 7", f"place {ANN} 0"]
    bridge.friends = lobby("leader", member(LEA, "Lea", slot=1, leader=True, me=True), member(ANN, "Ann"), bots=[3])
    mp = multiplayer(bridge)
    cards = {n["props"]["name"]: (n["props"].get("drag"), n["props"].get("kind")) for n in walk(mp) if n["type"] == "member"}
    assert cards == {"Lea": (LEA, "player"), "Ann": (ANN, "player"), "ProLeak BOT": ("bot3", "bot")}


def test_during_a_game_nothing_moves(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", slot=1, leader=True, me=True), member(ANN, "Ann"), running=True)
    mp = multiplayer(bridge)
    assert [n["props"].get("drag") for n in walk(mp) if n["type"] == "member"] == [None, None]
    assert not any(s["props"].get("drop") or s["props"]["join"] for s in slots_of(mp) if s["props"]["state"] == "empty")
    assert not pool_of(mp)["props"].get("drop")
    assert "Move here" not in labels_in(mp)


def test_the_lobby_chat_shows_its_lines_and_says_what_is_typed(bridge):
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True), member(ANN, "Ann", me=True),
                           chat=[{"steam": LEA, "name": "Lea", "text": "gl hf", "me": False}, {"steam": ANN, "name": "Ann", "text": "ty", "me": True}])
    pg = open_mods(bridge)
    box = chat_of(tab(pg, "Multiplayer"))
    assert box["props"]["lines"] == [{"name": "Lea", "text": "gl hf", "me": False}, {"name": "Ann", "text": "ty", "me": True}]
    assert (box["props"]["placeholder"], box["props"]["most"]) == ("Say something to the lobby", 200)
    fire(pg, box, "change", "see you there")
    assert bridge.friends_actions == ["chat see you there"]


def test_a_member_on_another_version_shows_the_version_they_need(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True), member(ANN, "Ann", same_version=False, version="0.0.9"))
    ann = member_of(multiplayer(bridge), "Ann")["props"]
    assert (ann["state"], ann["tone"]) == ("Needs ProLeak 0.1.0", "bad")


def test_the_leader_invites_sets_who_invites_hands_over_the_lead_kicks_and_closes(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True), member(ANN, "Ann"))
    pg = open_mods(bridge)
    mp = tab(pg, "Multiplayer")
    assert labels_in(member_of(mp, "Ann")) == ["Kick", "Make leader"]
    assert labels_in(member_of(mp, "Lea")) == []
    pg = click_in(pg, member_of(mp, "Ann"), "Make leader")
    pg = click_in(pg, member_of(tab(pg, "Multiplayer"), "Ann"), "Kick")
    pg = click(pg, "Everyone can invite")
    click(pg, "Leave the lobby")
    assert bridge.friends_actions == [f"leader {ANN}", f"kick {ANN}", "policy all", "leave"]
    bridge.friends["policy"] = "all"
    click(open_mods(bridge), "Only I can invite")
    assert bridge.friends_actions[-1] == "policy leader"


def test_the_leader_sets_who_pauses_and_a_member_reads_the_rule(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True), member(ANN, "Ann"))
    pg = open_mods(bridge)
    assert "Everyone can pause the game." in str(tab(pg, "Multiplayer"))
    click(pg, "Only I can pause")
    assert bridge.friends_actions[-1] == "pause leader"
    bridge.friends["everyone_pauses"] = False
    click(open_mods(bridge), "Everyone can pause")
    assert bridge.friends_actions[-1] == "pause all"
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True), member(ANN, "Ann", me=True))
    bridge.friends["everyone_pauses"] = False
    mp = tab(open_mods(bridge), "Multiplayer")
    assert "Only the leader can pause the game." in str(mp)
    assert "Everyone can pause" not in str(mp)


def test_a_leader_alone_closes_the_lobby(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    click(open_mods(bridge), "Close the lobby")
    assert bridge.friends_actions == ["leave"]


def test_a_member_out_of_the_leaders_running_game_can_rejoin_it(bridge):
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True), member(ANN, "Ann", me=True), rejoin=True)
    click(open_mods(bridge), "Rejoin the game")
    assert bridge.friends_actions == ["rejoin"]


def test_a_member_sees_no_leader_controls_and_invites_only_when_everyone_may(bridge):
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True), member(ANN, "Ann", me=True))
    mp = multiplayer(bridge)
    assert labels_in(mp) == ["Leave the lobby"]
    bridge.friends["policy"] = "all"
    assert labels_in(multiplayer(bridge)) == ["Invite", "Leave the lobby"]


def test_invite_opens_the_picker_with_proleak_friends_first(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    bridge.picker = [{"steam": ANN, "name": "Ann", "proleak": True, "in_lobby": False},
                     {"steam": BOB, "name": "Bob", "proleak": False, "in_lobby": False},
                     {"steam": "76561198000000004", "name": "Cid", "proleak": True, "in_lobby": True}]
    click(open_mods(bridge), "Invite")
    picker = sent(bridge, "page.set")[-1]
    assert picker["id"] == "core/lobby-invite"
    assert [n["props"]["text"] for n in walk(picker["tree"]) if n["type"] == "heading"] == ["Ann", "Bob", "Cid"]
    heads = {n["props"]["text"]: n["props"] for n in walk(picker["tree"]) if n["type"] == "heading"}
    assert (heads["Ann"]["badge"], heads["Bob"]["badge"], heads["Cid"]["badge"]) == ("ProLeak", "Needs ProLeak", "In the lobby")
    assert labels_in(picker["tree"]) == ["Invite", "Invite"]
    click(picker, "Invite")
    assert bridge.friends_actions == [f"invite {ANN}"]


def test_a_player_on_another_version_is_offered_the_update(bridge):
    bridge.distribution = {"core": {"latest": "0.2.0", "state": "available"}, "plugins": {}}
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True, version="0.2.0"),
                           member(ANN, "Ann", me=True, same_version=False), update_to="0.2.0")
    mp = multiplayer(bridge)
    assert "Update ProLeak to play in this lobby" in texts_in(mp)
    assert "Update ProLeak" in labels_in(mp)


def test_a_friends_lobby_joined_before_the_menu_is_there_opens_it_on_multiplayer(bridge, monkeypatch):
    # An invite accepted while the game was closed: the lobby is joined as the game starts.
    monkeypatch.setattr(_mods, "installed", False)
    bridge.friends = lobby("member", member(LEA, "Host", leader=True), member(ANN, "Ann", me=True))
    _runtime.friends_joined()
    assert not sent(bridge, "page.open")
    _runtime.invoke("core", 2000, _mods.install)
    opened = sent(bridge, "page.open")[-1]
    assert (opened["id"], opened["tab"]) == ("core/mods", "Multiplayer")


def test_joining_a_friends_lobby_opens_the_mods_menu_on_multiplayer(bridge):
    _runtime.invoke("core", 2000, _mods.install)
    bridge.friends = lobby("member", member(LEA, "Host", leader=True), member(ANN, "Ann", me=True))
    _runtime.friends_joined()
    opened = sent(bridge, "page.open")[-1]
    assert (opened["id"], opened["tab"]) == ("core/mods", "Multiplayer")
    assert "Host" in names_in(tab(sent(bridge, "page.set")[-1], "Multiplayer"))


def mod_titles(pg):
    listed = next((n for n in walk(tab(pg, "Mods")) if n["type"] == "fit"), None)
    return [texts_in(g)[0] for g in listed["children"]] if listed else []


def plugin(pid, name, state="Loaded", description="d"):
    return {"id": pid, "name": name, "version": "1.0.0", "author": "x", "description": description, "state": state, "reason": ""}


def fit(pg, name, rows):
    _runtime.ui_event("core", json.dumps({"op": "fit", "page": pg["id"], "name": name, "rows": rows}))


def test_a_new_count_of_rows_shows_the_page_holding_most_of_the_entries_shown_before(bridge):
    bridge.plugins = [plugin(f"c.p{i:02d}", f"Plugin {i:02d}") for i in range(20)]
    bridge.distribution = distribution(plugins={})
    pg = open_mods(bridge)
    fit(pg, "mods", 10)
    pg = go_to(sent(bridge, "page.set")[-1], "Mods", 2)
    assert mod_titles(pg)[0] == "Plugin 10"
    # The window shrank: 4 rows a page. Plugins 10 to 19 were shown; pages 4 and 5 each hold four of
    # them, page 3 two: the earlier of the two best shows.
    fit(pg, "mods", 4)
    assert mod_titles(sent(bridge, "page.set")[-1]) == ["Plugin 12", "Plugin 13", "Plugin 14", "Plugin 15"]
    # It grew again: 7 rows. Plugins 12 to 15 were shown; page 2 (07 to 13) and page 3 (14 to 19)
    # hold two each: the earlier shows.
    fit(pg, "mods", 7)
    assert mod_titles(sent(bridge, "page.set")[-1])[0] == "Plugin 07"


def test_a_page_gone_with_a_larger_count_gives_way_to_the_page_holding_its_entries(bridge):
    bridge.plugins = [plugin(f"c.p{i:02d}", f"Plugin {i:02d}") for i in range(12)]
    bridge.distribution = distribution(plugins={})
    pg = open_mods(bridge)
    fit(pg, "mods", 5)
    pg = go_to(sent(bridge, "page.set")[-1], "Mods", 3)
    shown = mod_titles(pg)
    # The twelve plugins and the registry's two: the last page holds the last four.
    assert shown[:2] == ["Plugin 10", "Plugin 11"] and len(shown) == 4
    # Page 3 is gone with 10 rows a page: those four are on page 2, which shows them.
    fit(pg, "mods", 10)
    assert mod_titles(sent(bridge, "page.set")[-1])[-4:] == shown


def test_the_installed_plugins_stay_in_alphabetical_order_whatever_their_state(bridge):
    bridge.plugins = [plugin("c.zed", "Zed"), plugin("c.alpha", "alpha", state="Disabled"), plugin("c.mid", "Mid")]
    assert mod_titles(open_mods(bridge)) == ["alpha", "Mid", "Zed"]
    bridge.plugins[1]["state"] = "Loaded"
    _runtime.mods_changed()
    assert mod_titles(sent(bridge, "page.set")[-1]) == ["alpha", "Mid", "Zed"]


def test_the_mods_tab_searches_and_filters_and_goes_back_to_its_first_page(bridge):
    bridge.plugins = [plugin(f"c.p{i:02d}", f"Plugin {i:02d}", state="Disabled" if i % 3 == 0 else "Loaded",
                             description="Draws boards." if i == 7 else "d") for i in range(12)]
    bridge.distribution = distribution(plugins={})
    pg = open_mods(bridge)
    assert len(mod_titles(pg)) == 5
    # The search, the page links and the filter stand on one line over the list.
    assert [c["type"] for c in tab(pg, "Mods")["children"][0]["children"]] == ["input", "pager", "choice"]
    pg = go_to(pg, "Mods", 3)
    assert mod_titles(pg)[0] == "Plugin 10"
    search = next(n for n in walk(tab(pg, "Mods")) if n["type"] == "input")
    pg = changed(pg, search, "  BOARDS ")
    assert mod_titles(pg) == ["Plugin 07"]
    pg = changed(pg, next(n for n in walk(tab(pg, "Mods")) if n["type"] == "input"), "")
    show = next(n for n in walk(tab(pg, "Mods")) if n["type"] == "choice")
    assert show["props"]["options"] == ["All", "Installed", "Enabled", "Disabled", "With a problem", "Updates", "Not installed"]
    pg = changed(pg, show, "Disabled")
    assert mod_titles(pg) == ["Plugin 00", "Plugin 03", "Plugin 06", "Plugin 09"]
    pg = changed(pg, next(n for n in walk(tab(pg, "Mods")) if n["type"] == "choice"), "Not installed")
    assert mod_titles(pg) == ["kidev.future", "kidev.names"]
    pg = changed(pg, next(n for n in walk(tab(pg, "Mods")) if n["type"] == "choice"), "With a problem")
    assert mod_titles(pg) == [] and "No plugin matches." in texts_in(tab(pg, "Mods"))


def changed(pg, node, value):
    change(pg, node, value)
    return sent(bridge_of(), "page.set")[-1]


def test_move_old_recordings_sits_under_record_games_in_red_and_asks_first(bridge):
    pg = open_mods(bridge)
    record = group_of(pg, "Recordings")
    buttons = [(b["props"]["label"], b["props"].get("tone")) for b in walk(record) if b["type"] == "button"]
    assert buttons == [("Move old recordings", "danger")]
    click_in(pg, record, "Move old recordings")
    pop = sent(bridge, "popup")[-1]
    assert pop["buttons"] == ["Move", "Cancel"] and "recordings/.old" in pop["text"]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 1}))
    assert getattr(bridge, "moved_old", 0) == 0
    click_in(pg, record, "Move old recordings")
    pop = sent(bridge, "popup")[-1]
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": pop["id"], "index": 0}))
    assert bridge.moved_old == 1
    bridge.move_answer = "the old recordings are already being moved"
    click_in(pg, record, "Move old recordings")
    _runtime.ui_event("core", json.dumps({"op": "popup.result", "id": sent(bridge, "popup")[-1]["id"], "index": 0}))
    assert sent(bridge, "toast")[-1]["text"] == "The old recordings are already being moved"


def test_developer_mode_says_what_it_brings_in_tooltips_only(bridge):
    bridge.dev = True
    pg = open_mods(bridge)
    assert "local games show in Solo & Co-op" in toggle_in(pg, "Enabled")["props"]["help"]
    assert "captured in full detail" in toggle_in(pg, "Record debug games")["props"]["help"]
    assert texts_in(group_of(pg, "Developer mode")) == ["Developer mode", "Plugins"]


def test_the_lane_results_are_ticked_parts_and_nothing_ticked_is_off(bridge):
    pg = open_mods(bridge)
    marks = next(n for n in walk(group_of(pg, "Replay settings")) if n["type"] == "multi")
    assert (marks["props"]["label"], marks["props"]["options"], marks["props"]["value"]) == (
        "Lane results on the ground", ["Result", "Time", "Survivors"], ["Result"])
    assert marks["props"]["help"]
    pg = changed(pg, marks, ["Survivors", "Result", "Time"])
    assert bridge.replay_sets[-1] == ("replay_lane_marks", "result, time, survivors")
    marks = next(n for n in walk(group_of(pg, "Replay settings")) if n["type"] == "multi")
    assert marks["props"]["value"] == ["Result", "Time", "Survivors"]
    changed(pg, marks, [])
    assert bridge.replay_sets[-1] == ("replay_lane_marks", "off")
    pg = open_mods(bridge)
    assert next(n for n in walk(group_of(pg, "Replay settings")) if n["type"] == "multi")["props"]["value"] == []


def test_developer_mode_shows_each_plugins_time_the_slowest_first_and_measures_again(bridge):
    from proleak import _runtime
    _runtime.set_timing(False)
    bridge.dev = False
    pg = open_mods(bridge)
    assert not any(n["type"] == "heading" and n["props"].get("text") == "Plugins" for n in walk(pg["tree"]))
    _runtime.set_timing(True)
    _runtime.invoke("p.fast", 50, lambda: None)
    _runtime.invoke("p.slow", 50, lambda: sum(range(200000)))
    _runtime.invoke("p.slow", 50, lambda: None)
    bridge.dev = True
    pg = open_mods(bridge)
    # Plugins: a part of Developer mode's box, its buttons side by side, then the times alone.
    dev = group_of(pg, "Developer mode")
    sub = next(n for n in walk(dev) if n["type"] == "heading" and n["props"]["text"] == "Plugins")
    assert sub["props"].get("sub") is True
    assert ["Add a plugin", "Measure again"] in [[c["props"]["label"] for c in n["children"]] for n in walk(dev) if n["type"] == "row"]
    texts = texts_in(dev)
    after = texts[texts.index("Plugins") + 1:]
    assert after and all(" ms a second, longest " in line for line in after)
    lines = [line for line in after if line.startswith("p.")]
    assert [line.split(":")[0] for line in lines] == ["p.slow", "p.fast"]
    assert lines[0].endswith("2 calls") and lines[1].endswith("1 call")
    click(pg, "Measure again")
    # Only the click since: ProLeak's own code, listed as ProLeak.
    assert set(_runtime.timing()[0]) == {"core"}
    _runtime.set_timing(False)
    assert _runtime.timing() is None


def test_lobby_change_redraws_open_tab(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    open_mods(bridge)
    before = len(sent(bridge, "page.set"))
    bridge.friends["members"].append(member(BOB, "Bob"))
    _runtime.mods_changed()
    shown = sent(bridge, "page.set")
    assert len(shown) == before + 1
    assert "Bob" in names_in(tab(shown[-1], "Multiplayer"))


def test_the_party_bar_shows_the_lobby_leader_first_and_locks_official_play_with_another_player(bridge):
    bridge.friends = lobby("none")
    _runtime.invoke("core", 2000, _mods.install)
    assert sent(bridge, "lobby.party")[-1] == {"op": "lobby.party", "id": "core/party", "active": False, "lock": False, "members": [],
                                                 "leader_pauses": False, "hosting": False}
    bridge.friends = lobby("member", member(ANN, "Ann", me=True, avatar="hud/img/icons/Ann.png"), member(LEA, "Lea", leader=True, state="game", avatar=""))
    _runtime.lobby_changed()
    bar = sent(bridge, "lobby.party")[-1]
    assert (bar["active"], bar["lock"]) == (True, True)
    assert bar["members"] == [
        {"key": LEA, "steam": LEA, "playFabId": "LEAPF", "name": "Lea", "image": "icons/DefaultAvatar.png", "avatarStacks": 0,
         "guildAbbreviation": "", "tagline": "", "playingAs": "custom"},
        {"key": ANN, "steam": ANN, "playFabId": "ANNPF", "name": "Ann", "image": "icons/Ann.png", "avatarStacks": 0,
         "guildAbbreviation": "", "tagline": "", "playingAs": ""}]
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True))
    _runtime.lobby_changed()
    assert (sent(bridge, "lobby.party")[-1]["active"], sent(bridge, "lobby.party")[-1]["lock"]) == (True, False)


def test_in_the_leaders_game_the_party_message_hides_a_friends_pause_and_warns_the_host(bridge):
    _runtime.invoke("core", 2000, _mods.install)
    friend = lobby("member", member(ANN, "Ann", me=True, state="game"), member(LEA, "Lea", leader=True, state="game"))
    friend["running"] = True
    bridge.friends = friend
    _runtime.lobby_changed()
    assert (sent(bridge, "lobby.party")[-1]["leader_pauses"], sent(bridge, "lobby.party")[-1]["hosting"]) == (False, False)
    friend["everyone_pauses"] = False
    _runtime.lobby_changed()
    assert (sent(bridge, "lobby.party")[-1]["leader_pauses"], sent(bridge, "lobby.party")[-1]["hosting"]) == (True, False)
    host = lobby("leader", member(LEA, "Lea", leader=True, me=True, state="game"), member(ANN, "Ann", state="game"))
    host["running"] = True
    host["everyone_pauses"] = False
    bridge.friends = host
    _runtime.lobby_changed()
    assert (sent(bridge, "lobby.party")[-1]["leader_pauses"], sent(bridge, "lobby.party")[-1]["hosting"]) == (False, True)


def party_act(**msg):
    _runtime.ui_event("core", json.dumps(dict(op="lobby.party.act", id="core/party", **msg)))


def test_the_party_bar_removes_leaves_and_invites_through_the_lobby(bridge):
    bridge.friends = lobby("leader", member(LEA, "Lea", leader=True, me=True), member(ANN, "Ann"))
    _runtime.invoke("core", 2000, _mods.install)
    party_act(action="remove", steam=ANN)
    party_act(action="leave")
    party_act(action="invite")
    assert bridge.friends_actions == [f"kick {ANN}", "leave"]
    assert sent(bridge, "page.set")[-1]["id"] == "core/lobby-invite"
    _runtime.ui_event("p.other", json.dumps({"op": "lobby.party.act", "id": "p.other/party", "action": "leave"}))
    assert bridge.friends_actions == [f"kick {ANN}", "leave"]


def test_a_member_who_may_not_invite_is_told_so_from_the_party_bar(bridge):
    bridge.friends = lobby("member", member(LEA, "Lea", leader=True), member(ANN, "Ann", me=True))
    _runtime.invoke("core", 2000, _mods.install)
    before = len(sent(bridge, "page.set"))
    party_act(action="invite")
    assert len(sent(bridge, "page.set")) == before
    assert sent(bridge, "toast")[-1]["text"] == "Only the leader can invite friends to this lobby."


def test_a_mode_card_with_options_plays_the_values_its_window_sends(bridge):
    bridge.modes_json.append(REVERSE)
    _open_modes(bridge)
    values = {"game": "survival", "wave_seconds": 45}
    _runtime.ui_event("core", json.dumps({"op": "modes.play", "id": "core/modes", "mode": "kidev.rev:rev", "options": values}))
    assert bridge.mode_plays == [("kidev.rev:rev", values)]
