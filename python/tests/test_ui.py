import json

import pytest

from proleak import _runtime, ui
from proleak.errors import PluginTimeout


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def sent(bridge, op):
    return [m for _, m in bridge.ui if m["op"] == op]


def event(owner, **msg):
    _runtime.ui_event(owner, json.dumps(msg))


def test_menu_item_defaults_to_before_the_promo_slot_and_clicks_open_its_page(bridge):
    as_plugin("p.ui", lambda: ui.page("home", title="Home")(lambda p: p.add(ui.text("hi"))))
    item = as_plugin("p.ui", lambda: ui.main_menu.add("My mod", page="home"))
    add = sent(bridge, "menu.add")[-1]
    assert add["menu"] == "main" and add["item"]["label"] == "My mod"
    assert "after" not in add["item"] and "before" not in add["item"]
    event("p.ui", op="menu.click", id=add["item"]["id"])
    assert sent(bridge, "page.set")[-1]["title"] == "Home"
    assert sent(bridge, "page.open")[-1]["id"] == "p.ui/home"
    item.remove()
    assert sent(bridge, "menu.remove")[-1]["id"] == add["item"]["id"]


def test_a_page_shown_again_by_back_refreshes_and_redraws_what_changed(bridge):
    shown = ["first"]
    as_plugin("p.back", lambda: ui.page("home")(lambda p: p.add(ui.text(shown[0]))))
    as_plugin("p.back", lambda: ui.open("home"))
    event("p.back", op="page.closed", page="p.back/home")
    shown[0] = "second"
    as_plugin("p.back", lambda: ui.refresh("home"))
    assert "second" not in json.dumps(sent(bridge, "page.set")[-1])
    event("p.back", op="page.shown", page="p.back/home")
    assert "second" in json.dumps(sent(bridge, "page.set")[-1])
    shown[0] = "third"
    as_plugin("p.back", lambda: ui.refresh("home"))
    assert "third" in json.dumps(sent(bridge, "page.set")[-1])


def test_widgets_serialise_with_owned_ids_and_click_runs_the_callback(bridge):
    clicks = []

    def build(p):
        p.add(ui.column(ui.heading("H"), ui.button("Go", on_click=lambda: clicks.append(1), style="emphasized")))

    as_plugin("p.ui2", lambda: ui.page("pg")(build))
    as_plugin("p.ui2", lambda: ui.open("pg"))
    tree = sent(bridge, "page.set")[-1]["tree"]
    btn = tree["children"][0]["children"][1]
    assert btn["type"] == "button" and btn["props"]["style"] == "emphasized"
    assert btn["wid"].startswith("p.ui2/pg/")
    event("p.ui2", op="event", page="p.ui2/pg", wid=btn["wid"], kind="click")
    assert clicks == [1]


def test_bound_state_updates_only_the_widget(bridge):
    hints = as_plugin("p.ui3", lambda: ui.state(True))
    as_plugin("p.ui3", lambda: ui.page("s")(lambda p: p.add(ui.toggle("Hints", bind=hints))))
    as_plugin("p.ui3", lambda: ui.open("s"))
    wid = sent(bridge, "page.set")[-1]["tree"]["children"][0]["wid"]
    pages_before = len(sent(bridge, "page.set"))
    as_plugin("p.ui3", lambda: setattr(hints, "value", False))
    upd = sent(bridge, "widget.update")[-1]
    assert upd == {"op": "widget.update", "page": "p.ui3/s", "wid": wid, "props": {"value": False}}
    assert len(sent(bridge, "page.set")) == pages_before
    event("p.ui3", op="event", page="p.ui3/s", wid=wid, kind="change", value=True)
    assert hints.value is True


def test_setting_binding_reads_and_writes_the_plugin_setting(bridge):
    bridge.settings["p.ui4"] = {"difficulty": 2}
    as_plugin("p.ui4", lambda: ui.page("cfg")(lambda p: p.add(ui.slider("Difficulty", 1, 5, bind=ui.setting("difficulty")))))
    as_plugin("p.ui4", lambda: ui.open("cfg"))
    node = sent(bridge, "page.set")[-1]["tree"]["children"][0]
    assert node["props"]["value"] == 2
    event("p.ui4", op="event", page="p.ui4/cfg", wid=node["wid"], kind="change", value=4)
    assert bridge.settings["p.ui4"]["difficulty"] == 4


def test_popup_result_calls_back_with_the_label(bridge):
    got = []
    as_plugin("p.ui5", lambda: ui.popup("Sure?", "Really?", buttons=("Yes", "No"), on_result=got.append))
    pop = sent(bridge, "popup")[-1]
    event("p.ui5", op="popup.result", id=pop["id"], index=1)
    assert got == ["No"]


def test_unload_hides_a_waiting_popup_and_forgets_its_callback(bridge):
    got = []
    as_plugin("p.ui9", lambda: ui.popup("Sure?", "Really?", on_result=got.append))
    pid = sent(bridge, "popup")[-1]["id"]
    bridge.release_owner("p.ui9")
    assert sent(bridge, "popup.remove")[-1]["id"] == pid
    event("p.ui9", op="popup.result", id=pid, index=0)
    assert got == []


def test_an_answered_popup_is_not_hidden_again_on_unload(bridge):
    as_plugin("p.ui10", lambda: ui.popup("Sure?", "Really?", on_result=lambda label: None))
    pid = sent(bridge, "popup")[-1]["id"]
    event("p.ui10", op="popup.result", id=pid, index=0)
    bridge.release_owner("p.ui10")
    assert all(m["id"] != pid for m in sent(bridge, "popup.remove"))


def test_unload_closes_open_page_and_removes_menu_items(bridge):
    as_plugin("p.ui6", lambda: ui.page("x")(lambda p: p.add(ui.text("t"))))
    as_plugin("p.ui6", lambda: ui.main_menu.add("X", page="x"))
    as_plugin("p.ui6", lambda: ui.open("x"))
    bridge.release_owner("p.ui6")
    assert sent(bridge, "page.remove")[-1]["id"] == "p.ui6/x"
    assert sent(bridge, "menu.remove")[-1]["id"].startswith("p.ui6/")


def test_callback_past_its_budget_is_charged_as_a_timeout_and_ui_keeps_working(bridge):
    from proleak.errors import PluginTimeout
    calls = []

    def slow():
        raise PluginTimeout("stopped")

    def build(p):
        p.add(ui.button("Slow", on_click=slow), ui.button("Good", on_click=lambda: calls.append("good")))

    as_plugin("p.ui8", lambda: ui.page("t")(build))
    as_plugin("p.ui8", lambda: ui.open("t"))
    tree = sent(bridge, "page.set")[-1]["tree"]
    slow_wid, good_wid = tree["children"][0]["wid"], tree["children"][1]["wid"]
    event("p.ui8", op="event", page="p.ui8/t", wid=slow_wid, kind="click")
    assert bridge.errors[-1][0] == "p.ui8" and bridge.errors[-1][3] is True
    event("p.ui8", op="event", page="p.ui8/t", wid=good_wid, kind="click")
    assert calls == ["good"]


def test_callback_error_is_charged_and_ui_keeps_working(bridge):
    calls = []

    def bad():
        calls.append("bad")
        raise ValueError("ui broke")

    def build(p):
        p.add(ui.button("Bad", on_click=bad), ui.button("Good", on_click=lambda: calls.append("good")))

    as_plugin("p.ui7", lambda: ui.page("e")(build))
    as_plugin("p.ui7", lambda: ui.open("e"))
    tree = sent(bridge, "page.set")[-1]["tree"]
    bad_wid, good_wid = tree["children"][0]["wid"], tree["children"][1]["wid"]
    event("p.ui7", op="event", page="p.ui7/e", wid=bad_wid, kind="click")
    assert bridge.errors[-1][0] == "p.ui7" and "ui broke" in bridge.errors[-1][2]
    event("p.ui7", op="event", page="p.ui7/e", wid=good_wid, kind="click")
    assert calls == ["bad", "good"]


def test_events_for_unknown_widgets_are_ignored(bridge):
    event("p.nobody", op="event", page="p.nobody/zz", wid="p.nobody/zz/9", kind="click")


def test_toast(bridge):
    as_plugin("p.ui8", lambda: ui.toast("Connected", header="ProLeak", seconds=2))
    assert sent(bridge, "toast")[-1] == {"op": "toast", "header": "ProLeak", "text": "Connected", "seconds": 2}
    as_plugin("p.ui8", lambda: ui.toast("Leaked", image="icons/Leaked.png"))
    assert sent(bridge, "toast")[-1] == {"op": "toast", "header": "", "text": "Leaked", "seconds": 4, "image": "icons/Leaked.png"}


def test_panel_and_script_messages_and_js_events(bridge, tmp_path):
    got = []
    as_plugin("p.pan", lambda: ui.on_js("clicked", got.append))
    panel = as_plugin("p.pan", lambda: ui.panel("hud", "<b data-proleak-evt='clicked'>x</b>", anchor="top-left"))
    msg = sent(bridge, "panel.set")[-1]
    assert msg["id"] == "p.pan/panel/hud" and msg["anchor"] == "top-left"
    event("p.pan", op="js", id=msg["id"], evt="clicked", data="v")
    assert got == ["v"]
    as_plugin("p.pan", lambda: panel.send("update", 5))
    assert sent(bridge, "panel.send")[-1] == {"op": "panel.send", "id": "p.pan/panel/hud", "evt": "update", "data": 5}
    bridge.release_owner("p.pan")
    assert sent(bridge, "panel.remove")[-1]["id"] == "p.pan/panel/hud"


def test_script_is_read_from_the_plugin_folder_only(bridge, tmp_path):
    plugin_dir = tmp_path / "plug"
    plugin_dir.mkdir()
    (plugin_dir / "hud.js").write_text("api.send('ready', 1);")
    _runtime._plugin_dirs["p.js"] = str(plugin_dir)
    as_plugin("p.js", lambda: ui.script("hud.js"))
    assert sent(bridge, "script.load")[-1]["src"] == "api.send('ready', 1);"
    script = as_plugin("p.js", lambda: ui.script("hud.js"))
    as_plugin("p.js", lambda: script.send("life", 0.5))
    assert sent(bridge, "panel.send")[-1] == {"op": "panel.send", "id": script.id, "evt": "life", "data": 0.5}
    with pytest.raises(ValueError):
        as_plugin("p.js", lambda: ui.script("../outside.js"))


def test_a_changed_value_is_shown_again_on_the_page(bridge):
    hits = []

    def build(p):
        p.add(ui.slider("Hits", 0, 10, bind=ui.state(3)), ui.choice("Mode", ["a", "b"], on_change=hits.append))

    as_plugin("p.ui11", lambda: ui.page("v")(build))
    as_plugin("p.ui11", lambda: ui.open("v"))
    tree = sent(bridge, "page.set")[-1]["tree"]
    slider, choice = tree["children"][0]["wid"], tree["children"][1]["wid"]
    event("p.ui11", op="event", page="p.ui11/v", wid=slider, kind="change", value=4)
    event("p.ui11", op="event", page="p.ui11/v", wid=choice, kind="change", value="b")
    updates = [(m["wid"], m["props"]["value"]) for m in sent(bridge, "widget.update")]
    assert (slider, 4) in updates and (choice, "b") in updates
    assert hits == ["b"]


def test_color_widget_carries_its_value_and_palette(bridge):
    picked = []
    as_plugin("p.ui12", lambda: ui.page("c")(lambda p: p.add(ui.color("Tag", bind=ui.state("#ff0000"), on_change=picked.append))))
    as_plugin("p.ui12", lambda: ui.open("c"))
    node = sent(bridge, "page.set")[-1]["tree"]["children"][0]
    assert node["type"] == "color" and node["props"]["value"] == "#ff0000"
    assert "palette" not in node["props"]
    event("p.ui12", op="event", page="p.ui12/c", wid=node["wid"], kind="change", value="#00ff00")
    assert picked == ["#00ff00"]


def test_close_refuses_from_a_worker_thread(bridge):
    import threading
    from proleak.errors import WrongThread
    as_plugin("p.ui13", lambda: ui.page("w")(lambda p: None))
    errors = []

    def worker():
        try:
            ui.close("w")
        except WrongThread as e:
            errors.append(e)

    t = threading.Thread(target=worker)
    t.start()
    t.join()
    assert len(errors) == 1


def test_a_refused_setting_is_not_charged_as_a_plugin_error(bridge, monkeypatch):
    def refuse(owner, key, value):
        raise ValueError("above max 3")

    monkeypatch.setattr(bridge, "SetSettingJson", refuse)
    as_plugin("p.ui14", lambda: ui.page("s")(lambda p: p.add(ui.slider("N", 0, 3, bind=ui.setting("n")))))
    as_plugin("p.ui14", lambda: ui.open("s"))
    wid = sent(bridge, "page.set")[-1]["tree"]["children"][0]["wid"]
    event("p.ui14", op="event", page="p.ui14/s", wid=wid, kind="change", value=9)
    assert bridge.errors == []
    assert any(t == "Above max 3" for t in [m.get("text", "") for m in sent(bridge, "toast")])


def _owned(bridge, owner, kind):
    return sum(1 for o, k, _ in bridge.owned.values() if o == owner and k == kind)


def test_registering_a_page_again_replaces_its_builder(bridge):
    as_plugin("p.ui15", lambda: ui.page("x")(lambda p: p.add(ui.text("one"))))
    as_plugin("p.ui15", lambda: ui.page("x")(lambda p: p.add(ui.text("two"))))
    assert _owned(bridge, "p.ui15", "ui_page") == 1
    as_plugin("p.ui15", lambda: ui.open("x"))
    assert sent(bridge, "page.set")[-1]["tree"]["children"][0]["props"]["text"] == "two"


def test_a_panel_registered_again_is_the_same_panel(bridge):
    first = as_plugin("p.ui16", lambda: ui.panel("hud", "<b>1</b>"))
    second = as_plugin("p.ui16", lambda: ui.panel("hud", "<b>2</b>"))
    assert first is second
    assert _owned(bridge, "p.ui16", "ui_panel") == 1
    assert sent(bridge, "panel.set")[-1]["html"] == "<b>2</b>"


def test_an_entry_is_a_framed_row_with_title_lines_and_small_buttons(bridge):
    clicked = []
    node = ui.entry("Smoke check 0.1.0", "by kidev: Loaded", "Logs a line per feature.",
                    buttons=[("Reload", lambda: clicked.append(1))])
    assert node.type == "group"
    assert [c.type for c in node.children] == ["heading", "text", "text", "row"]
    button = node.children[3].children[0]
    assert button.props == {"label": "Reload", "style": "small"}
    button.on_click()
    assert clicked == [1]


def test_a_split_row_puts_its_last_widget_against_the_right(bridge):
    assert ui.row(ui.text("a"), align="split").props == {"align": "split"}
    assert ui.row(ui.text("a")).props == {}
    with pytest.raises(ValueError, match="start, end or split"):
        ui.row(ui.text("a"), align="middle")


def test_settings_form_builds_the_plugins_own_settings(bridge):
    bridge.plugins[0]["id"] = "p.f1"
    bridge.settings["p.f1"] = {"n": 3, "c": "#33ff33"}
    widgets = as_plugin("p.f1", ui.settings_form)
    assert [w.type for w in widgets] == ["slider", "color"]
    assert widgets[0].props["label"] == "N"


def test_a_units_panel_is_kept_and_shown_in_the_games_own_later(bridge):
    panel = as_plugin("p.up", lambda: ui.unit_panel(31))
    assert panel.unit_id == 31
    as_plugin("p.up", panel.show)
    assert bridge.panels_shown[-1] == 731
    as_plugin("p.up", ui.hide_unit_panel)
    assert bridge.panels_hidden == 1
    # A unit the game does not hold has no panel to keep.
    assert as_plugin("p.up", lambda: ui.unit_panel(99)) is None


def test_a_units_panel_follows_its_unit_only_when_asked(bridge):
    bridge.panels_follow.clear()
    as_plugin("p.up", lambda: ui.unit_panel(31))
    as_plugin("p.up", lambda: ui.unit_panel(32, follow=True))
    assert bridge.panels_follow == [False, True]


def test_a_plugin_holds_right_click_pings_off_once_until_it_lets_them_go(bridge):
    as_plugin("p.rc", lambda: ui.right_click_pings(False))
    as_plugin("p.rc", lambda: ui.right_click_pings(False))
    assert len(bridge.ping_holds) == 1
    as_plugin("p.rc", lambda: ui.right_click_pings(True))
    assert bridge.ping_holds == []


def test_ground_marks_go_to_the_game_with_their_data_and_the_same_name_replaces_one(bridge):
    text = as_plugin("p.gr", lambda: ui.ground_text("sign", 3, -4, "<b>hi</b>", width=6, depth=2, color="#ffd700", size=1.5))
    mark = bridge.ground[text._token]
    assert (mark["kind"], mark["x"], mark["z"], mark["width"], mark["depth"]) == ("text", 3.0, -4.0, 6.0, 2.0)
    assert mark["data"] == {"text": "<b>hi</b>", "color": "#ffd700", "size": 1.5}
    again = as_plugin("p.gr", lambda: ui.ground_text("sign", 0, 0, "bye"))
    assert not text.alive and again.alive
    assert [m["data"]["text"] for m in bridge.ground.values()] == ["bye"]
    as_plugin("p.gr", lambda: again.move(5, 6))
    assert (bridge.ground[again._token]["x"], bridge.ground[again._token]["z"]) == (5.0, 6.0)
    pic = as_plugin("p.gr", lambda: ui.ground_image("pic", 1, 1, file="pics/a.png", width=2, depth=2))
    assert bridge.ground[pic._token]["data"] == {"file": "pics/a.png"}
    with pytest.raises(ValueError):
        as_plugin("p.gr", lambda: ui.ground_image("pic", 1, 1))
    board = as_plugin("p.gr", lambda: ui.ground_board("b", 0, 0, ["A", "B"], [[1, {"text": 2, "color": "#00ff00"}], [None]], row_depth=0.5))
    assert bridge.ground[board._token]["depth"] == 1.5
    assert bridge.ground[board._token]["data"]["rows"] == [["1", {"text": "2", "color": "#00ff00"}], [""]]
    assert {m.name for m in as_plugin("p.gr", ui.ground_marks)} == {"sign", "pic", "b"}
    bridge.release_owner("p.gr")
    assert bridge.ground == {}


def test_a_ground_line_runs_from_a_unit_or_a_point_to_another_or_to_the_target(bridge):
    class Walker:
        id = 7
    line = as_plugin("p.gl", lambda: ui.ground_line("aim", Walker(), "target", color="#ff4040", width=0.1))
    mark = bridge.ground[line._token]
    assert (mark["kind"], mark["width"], mark["depth"]) == ("line", 0.1, 0.1)
    assert mark["data"] == {"from": {"unit": 7}, "to": {"target": True}, "color": "#ff4040"}
    path = as_plugin("p.gl", lambda: ui.ground_line("aim", (1, 2), 9))
    assert not line.alive and bridge.ground[path._token]["data"]["from"] == {"x": 1.0, "z": 2.0}
    assert bridge.ground[path._token]["data"]["to"] == {"unit": 9}
    aim = as_plugin("p.gl", lambda: ui.ground_line("way", 7, "mouse", opacity=0.3, avoid_walls=True))
    assert bridge.ground[aim._token]["data"] == {"from": {"unit": 7}, "to": {"mouse": True}, "color": "#ffcc00", "walls": True}
    with pytest.raises(ValueError):
        as_plugin("p.gl", lambda: path.move(0, 0))
    for start, end in (("target", 1), ("mouse", 1), (1, "there"), (True, 1), (1, (1, 2, 3))):
        with pytest.raises(ValueError):
            as_plugin("p.gl", lambda s=start, e=end: ui.ground_line("bad", s, e))
    bridge.release_owner("p.gl")
    assert bridge.ground == {}


def test_a_board_is_placed_by_fractions_and_anchor_and_goes_with_the_plugin(bridge):
    brd = as_plugin("p.brd", lambda: ui.board("tally", ["Wave", {"title": "Leaked", "align": "right"}], [[1, "0%"]],
                                              x=0.5, y=0, anchor="top", pane=2))
    msg = sent(bridge, "board.set")[-1]
    assert msg["id"] == "p.brd/board/tally" and (msg["x"], msg["y"], msg["anchor"], msg["pane"]) == (0.5, 0.0, "top", 2)
    assert msg["columns"] == ["Wave", {"title": "Leaked", "width": None, "align": "right"}] and msg["rows"] == [["1", "0%"]]
    as_plugin("p.brd", lambda: brd.set(rows=[[2, "5%"]]))
    assert sent(bridge, "board.set")[-1]["rows"] == [["2", "5%"]]
    as_plugin("p.brd", lambda: brd.move(y=1, anchor="bottom"))
    msg = sent(bridge, "board.set")[-1]
    assert (msg["x"], msg["y"], msg["anchor"], msg["pane"]) == (0.5, 1.0, "bottom", 2)
    for bad in ({"x": 2}, {"anchor": "middle"}, {"pane": -1}, {"pane": True}):
        with pytest.raises(ValueError):
            as_plugin("p.brd", lambda b=bad: ui.board("x", ["A"], [], **b))
    bridge.release_owner("p.brd")
    assert sent(bridge, "board.remove")[-1]["id"] == "p.brd/board/tally"


def test_the_waves_bar_takes_each_plugins_wish_and_gives_it_back_on_unload(bridge):
    as_plugin("p.wv", lambda: ui.waves_bar(expanded=True, labels={3: "+120", 4: "a long label here"}, color="#33ff33"))
    msg = sent(bridge, "waves.set")[-1]
    assert msg == {"op": "waves.set", "id": "p.wv/waves", "expanded": True, "labels": {"3": "+120", "4": "a long label"}, "color": "#33ff33"}
    with pytest.raises(ValueError):
        as_plugin("p.wv", lambda: ui.waves_bar(labels={"3": "x"}))
    bridge.release_owner("p.wv")
    assert sent(bridge, "waves.set")[-1] == {"op": "waves.set", "id": "p.wv/waves", "expanded": False, "labels": {}}


def test_a_king_bar_is_set_per_side_and_taken_away_on_unload(bridge):
    as_plugin("p.kb", lambda: ui.king_bar("west", 1.4))
    assert sent(bridge, "hud.king_bar")[-1] == {"op": "hud.king_bar", "id": "p.kb/kingbar/west", "side": "west", "value": 1.0, "image": None, "tooltip": None}
    as_plugin("p.kb", lambda: ui.king_bar("west", 0.5, tooltip="430 / 900"))
    assert sent(bridge, "hud.king_bar")[-1]["tooltip"] == "430 / 900"
    with pytest.raises(ValueError, match="west or east"):
        as_plugin("p.kb", lambda: ui.king_bar("north", 0.5))
    bridge.release_owner("p.kb")
    assert sent(bridge, "hud.king_bar")[-1] == {"op": "hud.king_bar", "id": "p.kb/kingbar/west", "side": "west", "value": None}


def test_an_end_line_is_set_and_taken_away_on_unload(bridge):
    as_plugin("p.el", lambda: ui.end_line("12:34 held"))
    assert sent(bridge, "hud.end_line")[-1] == {"op": "hud.end_line", "id": "p.el/endline", "text": "12:34 held"}
    as_plugin("p.el", lambda: ui.end_line(""))
    assert sent(bridge, "hud.end_line")[-1]["text"] is None
    bridge.release_owner("p.el")
    assert sent(bridge, "hud.end_line")[-1] == {"op": "hud.end_line", "id": "p.el/endline", "text": None}


def test_an_end_banner_is_set_and_taken_away_on_unload(bridge):
    as_plugin("p.eb", lambda: ui.end_banner("12:34", file="time.png", color="#ff0000"))
    assert sent(bridge, "hud.end_banner")[-1] == {"op": "hud.end_banner", "id": "p.eb/endbanner", "text": "12:34",
                                                  "image": "proleak/modes/p.eb/time.png", "color": "#ff0000"}
    as_plugin("p.eb", lambda: ui.end_banner("12:34"))
    assert sent(bridge, "hud.end_banner")[-1]["image"] is None
    with pytest.raises(ValueError, match="#rrggbb"):
        as_plugin("p.eb", lambda: ui.end_banner("12:34", color="red"))
    bridge.release_owner("p.eb")
    assert sent(bridge, "hud.end_banner")[-1] == {"op": "hud.end_banner", "id": "p.eb/endbanner", "text": None}


def test_an_announcement_shows_the_plugins_own_top_picture(bridge):
    as_plugin("p.at", lambda: ui.announce("NEW RECORD: 34", top="win-top.png"))
    assert sent(bridge, "hud.announce")[-1]["top"] == "proleak/modes/p.at/win-top.png"
    as_plugin("p.at", lambda: ui.announce("WAVE 4"))
    assert "top" not in sent(bridge, "hud.announce")[-1]


def test_an_image_popup_is_sent(bridge):
    as_plugin("p.ip", lambda: ui.image_popup("won.png", title="Revenge", header="Beaten", text="34 to 27"))
    assert sent(bridge, "hud.image_popup") == [{"op": "hud.image_popup", "id": "p.ip/popup", "image": "proleak/modes/p.ip/won.png",
                                                "title": "Revenge", "header": "Beaten", "text": "34 to 27"}]


def test_an_image_popup_waits_for_a_ui_that_can_load_it(bridge):
    bridge.HudPicture = lambda what, file: None
    as_plugin("p.ip", lambda: ui.image_popup("won.png"))
    assert sent(bridge, "hud.image_popup") == []


def test_an_announcement_is_sent_and_taken_away_on_unload(bridge):
    as_plugin("p.an", lambda: ui.announce("WAVE 3 INCOMING"))
    assert sent(bridge, "hud.announce")[-1] == {"op": "hud.announce", "id": "p.an/announce", "text": "WAVE 3 INCOMING", "look": "battle", "seconds": 3.0}
    as_plugin("p.an", lambda: ui.announce("GET READY", look="defend", seconds=5))
    assert (sent(bridge, "hud.announce")[-1]["look"], sent(bridge, "hud.announce")[-1]["seconds"]) == ("defend", 5.0)
    with pytest.raises(ValueError, match="no look"):
        as_plugin("p.an", lambda: ui.announce("X", look="attack"))
    with pytest.raises(ValueError, match="0.5 to 30"):
        as_plugin("p.an", lambda: ui.announce("X", seconds=0))
    bridge.release_owner("p.an")
    assert sent(bridge, "hud.announce")[-1] == {"op": "hud.announce", "id": "p.an/announce", "text": None}


def test_a_top_button_click_calls_its_plugin_only(bridge):
    pressed = []
    as_plugin("p.tb", lambda: ui.top_buttons([("Start", lambda: pressed.append("start")), ("Reset", lambda: pressed.append("reset"))]))
    assert sent(bridge, "hud.buttons")[-1]["buttons"] == [{"key": "0", "label": "Start"}, {"key": "1", "label": "Reset"}]
    ui._dispatch("p.tb", {"op": "hud.click", "id": "p.tb/buttons", "key": "1"})
    ui._dispatch("p.other", {"op": "hud.click", "id": "p.tb/buttons", "key": "0"})
    assert pressed == ["reset"]
    bridge.release_owner("p.tb")
    assert sent(bridge, "hud.buttons")[-1] == {"op": "hud.buttons", "id": "p.tb/buttons", "buttons": []}
    ui._dispatch("p.tb", {"op": "hud.click", "id": "p.tb/buttons", "key": "1"})
    assert pressed == ["reset"]


def test_objectives_hold_lines_and_buttons_that_call_their_plugin_only(bridge):
    pressed = []
    as_plugin("p.ob", lambda: ui.objectives(["Your best: 3", ("Reset wave", lambda: pressed.append("reset"))]))
    assert sent(bridge, "hud.objectives")[-1] == {"op": "hud.objectives", "id": "p.ob/objectives", "items": [
        {"key": "0", "text": "Your best: 3"}, {"key": "1", "text": "Reset wave", "button": True}]}
    ui._dispatch("p.ob", {"op": "hud.click", "id": "p.ob/objectives", "key": "1"})
    ui._dispatch("p.ob", {"op": "hud.click", "id": "p.ob/objectives", "key": "0"})
    ui._dispatch("p.other", {"op": "hud.click", "id": "p.ob/objectives", "key": "1"})
    assert pressed == ["reset"]
    with pytest.raises(ValueError, match="string or a"):
        as_plugin("p.ob", lambda: ui.objectives([("Reset wave", "not callable")]))
    bridge.release_owner("p.ob")
    assert sent(bridge, "hud.objectives")[-1] == {"op": "hud.objectives", "id": "p.ob/objectives", "items": []}
    ui._dispatch("p.ob", {"op": "hud.click", "id": "p.ob/objectives", "key": "1"})
    assert pressed == ["reset"]


def test_hiding_hud_parts_names_known_parts_only(bridge):
    as_plugin("p.hh", lambda: ui.hide_hud("ready_button", "fighter_buttons"))
    assert sent(bridge, "hud.hide")[-1] == {"op": "hud.hide", "id": "p.hh/hide", "parts": ["ready_button", "fighter_buttons"]}
    with pytest.raises(ValueError, match="no HUD part"):
        as_plugin("p.hh", lambda: ui.hide_hud("minimap"))
    as_plugin("p.hh", ui.hide_hud)
    assert sent(bridge, "hud.hide")[-1]["parts"] == []


def test_a_screen_button_calls_its_plugin_until_taken_away(bridge):
    pressed = []
    as_plugin("p.sb", lambda: ui.screen_button("weekly_challenge", "Go", lambda: pressed.append(1)))
    assert sent(bridge, "hud.screen")[-1] == {"op": "hud.screen", "id": "p.sb/screen/weekly_challenge", "screen": "weekly_challenge", "label": "Go"}
    ui._dispatch("p.sb", {"op": "hud.click", "id": "p.sb/screen/weekly_challenge", "key": "screen"})
    as_plugin("p.sb", lambda: ui.screen_button("weekly_challenge", None))
    ui._dispatch("p.sb", {"op": "hud.click", "id": "p.sb/screen/weekly_challenge", "key": "screen"})
    assert pressed == [1]
    with pytest.raises(ValueError, match="no screen"):
        as_plugin("p.sb", lambda: ui.screen_button("shop", "Go"))


def test_the_ready_button_calls_its_plugin_until_taken_away(bridge):
    pressed = []
    as_plugin("p.rb", lambda: ui.ready_button(lambda: pressed.append(1), text="Start the wave"))
    assert sent(bridge, "hud.ready")[-1] == {"op": "hud.ready", "id": "p.rb/ready", "text": "Start the wave"}
    ui._dispatch("p.rb", {"op": "hud.click", "id": "p.rb/ready", "key": "ready"})
    ui._dispatch("p.other", {"op": "hud.click", "id": "p.rb/ready", "key": "ready"})
    assert pressed == [1]
    as_plugin("p.rb", lambda: ui.ready_button(None))
    assert sent(bridge, "hud.ready")[-1] == {"op": "hud.ready", "id": "p.rb/ready", "text": None}
    ui._dispatch("p.rb", {"op": "hud.click", "id": "p.rb/ready", "key": "ready"})
    assert pressed == [1]
    as_plugin("p.rb", lambda: ui.ready_button(lambda: pressed.append(2)))
    assert sent(bridge, "hud.ready")[-1]["text"] == ""
    bridge.release_owner("p.rb")
    assert sent(bridge, "hud.ready")[-1] == {"op": "hud.ready", "id": "p.rb/ready", "text": None}


def test_open_menu_goes_to_a_menu_tab_and_codex_unit_and_only_where_a_click_could(bridge):
    from tests.gamedata import TABLES
    bridge.tables = TABLES
    bridge.kind = "menu"
    as_plugin("p.nav", lambda: ui.open_menu("leaderboards", tab=2))
    assert sent(bridge, "menu.go")[-1] == {"op": "menu.go", "id": "p.nav/menu", "view": "leaderboards", "tab": 2, "unit": None}
    bridge.kind = "official_ranked"
    as_plugin("p.nav", lambda: ui.open_menu("codex", tab="Units", unit="peewee_unit_id"))
    assert sent(bridge, "menu.go")[-1]["unit"] == "peewee_unit_id"
    for call, match in ((lambda: ui.open_menu("store"), "during a game"), (lambda: ui.open_menu("shop"), "no menu"),
                        (lambda: ui.open_menu("options", unit="peewee_unit_id"), "in the codex"),
                        (lambda: ui.open_menu("codex", unit="nobody_unit_id"), "no unit"),
                        (lambda: ui.open_menu("codex", tab=0), "a tab"), (lambda: ui.open_menu("codex", tab=True), "a tab")):
        with pytest.raises(ValueError, match=match):
            as_plugin("p.nav", call)


def test_extend_tooltip_asks_the_page_for_the_extended_text(bridge):
    as_plugin("p.tip", lambda: ui.extend_tooltip(7))
    assert sent(bridge, "tooltip.extend")[-1] == {"op": "tooltip.extend", "id": "p.tip/tooltip", "action": 7, "on": True}
    as_plugin("p.tip", lambda: ui.extend_tooltip(7, on=False))
    assert sent(bridge, "tooltip.extend")[-1]["on"] is False
    for bad in (0, True, "7"):
        with pytest.raises(ValueError, match="an action"):
            as_plugin("p.tip", lambda bad=bad: ui.extend_tooltip(bad))


def test_a_lobby_member_takes_an_entry_tone_and_counts_in_its_team():
    lea = ui._member("Lea", "hud/img/icons/Lea.png", "In a game", "busy", tags=["Leader"], buttons=[("Kick", lambda: None, "danger")])
    team = ui._team("West team", "west", ui._slot(1, lea, state="player"), ui._slot(2, buttons=[("Lock", lambda: None)]),
                    ui._slot(3, state="locked"))
    assert (team.props["count"], team.props["seats"], lea.props["tone"], lea.children[0].props["tone"]) == (1, 3, "busy", "danger")
    with pytest.raises(ValueError, match="tone must be one of"):
        ui._member("Lea", "", "In a game", "amber")
    with pytest.raises(ValueError, match="west or east"):
        ui._team("Red team", "red")


def test_a_slot_holds_an_occupant_or_its_buttons():
    with pytest.raises(ValueError, match="a slot is empty"):
        ui._slot(1, state="player")
    with pytest.raises(ValueError, match="a slot is empty"):
        ui._slot(1, ui._member("Lea", "", "In menu"))
    with pytest.raises(ValueError, match="a slot is empty"):
        ui._slot(1, ui._member("Lea", "", "In menu"), state="locked")
    pool = ui._pool("No team", "Wait here.", buttons=[("Move here", lambda: None)])
    assert (pool.props["empty"], [c.props["label"] for c in pool.children]) == (True, ["Move here"])
    assert "drop" not in pool.props


def test_a_slot_joins_on_click_and_takes_dropped_cards():
    joined, dropped = [], []
    empty = ui._slot(2, on_join=lambda: joined.append(2), on_drop=dropped.append, accepts=("player",))
    assert (empty.props["join"], empty.props["drop"], empty.props["accepts"]) == (True, True, ["player"])
    empty.on_click()
    empty.on_change("76561198000000002")
    assert (joined, dropped) == ([2], ["76561198000000002"])
    # A locked slot never reads Join, whatever is passed.
    assert ui._slot(3, state="locked", on_join=lambda: None).props["join"] is False
    bot = ui._member("ProLeak BOT", "", "Bot", drag="bot3", kind="bot")
    assert (bot.props["drag"], bot.props["kind"]) == ("bot3", "bot")
    assert "drag" not in ui._member("Lea", "", "In menu").props
