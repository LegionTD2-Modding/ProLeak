import importlib.util
import json
import pathlib

import pytest

_spec = importlib.util.spec_from_file_location("scrub_capture", pathlib.Path(__file__).parents[1] / "scrub-capture.py")
scrub_capture = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(scrub_capture)

ME = "50B21447F80356CB"
OTHER = "0123456789ABCDEF"


def line(name, msg, tick=0, side="server"):
    return json.dumps({"t": tick, "frame": 0, "tick": tick, "from": side, "tag": 2, "subject": 0, "name": name, "msg": msg})


def capture():
    return [
        json.dumps({"header": {"format": 2, "game_version": "26.10", "map": "legiontd2", "queue": "Custom", "slot": 1,
                               "slot_ids": ["_open", ME, OTHER], "proleak_version": "0.2.0", "local": False}}),
        line("GameServerWelcomeMessage", {"slotIds": ["_open", ME, OTHER], "displayNames": ["", "kidev", "Stranger"],
                                          "matchInfo": {"OriginalParties": {ME: [ME]}}}, tick=10),
        line("SyncPlayerControllerMessage", {"player": 1, "controller": ME, "name": "kidev"}, tick=20),
        line("UpdateChatTimelineMessage", {"message": "kidev: gl hf Stranger!"}, tick=30),
        line("RefreshChatRoomSubscribersMessage", {"subscribers": ["FEDCBA9876543210"], "subscribersDisplayNames": ["Someone"]}, tick=40),
        line("SendGameChatMessage", {"message": "-builder 3"}, tick=50, side="client"),
        line("ForceSyncUnitBatchMessage", {"units": [{"unitType": "crab_unit_id", "owner": 11, "x": 12.5}]}, tick=60),
        json.dumps({"footer": {"result": "Victory", "waves": 2, "dropped": 0}}),
    ]


def test_no_id_or_name_survives():
    out, report = scrub_capture.scrub_lines(capture())
    text = "\n".join(out)
    for secret in (ME, OTHER, "kidev", "Stranger"):
        assert secret not in text
    assert report.ids == 2
    assert report.names == 2


def test_the_same_id_maps_to_the_same_placeholder_throughout():
    out, _ = scrub_capture.scrub_lines(capture())
    header = json.loads(out[0])["header"]
    welcome = json.loads(out[1])["msg"]
    controller = json.loads(out[2])["msg"]
    assert header["slot_ids"] == ["_open", "P1", "P2"]
    assert welcome["slotIds"] == ["_open", "P1", "P2"]
    assert welcome["matchInfo"]["OriginalParties"] == {"P1": ["P1"]}
    assert controller["controller"] == "P1"
    assert controller["name"] == "name1"
    assert welcome["displayNames"] == ["", "name1", "name2"]
    assert json.loads(out[3])["msg"]["message"] == "name1: gl hf name2!"


def test_everything_else_is_kept():
    out, _ = scrub_capture.scrub_lines(capture())
    names = [json.loads(o).get("name") for o in out[1:-1]]
    assert "SendGameChatMessage" in names
    units = next(json.loads(o) for o in out if '"ForceSyncUnitBatchMessage"' in o)
    assert units["msg"]["units"] == [{"unitType": "crab_unit_id", "owner": 11, "x": 12.5}]
    assert json.loads(out[-1]) == {"footer": {"result": "Victory", "waves": 2, "dropped": 0}}


def test_menu_chat_rooms_are_dropped():
    out, report = scrub_capture.scrub_lines(capture())
    assert not any("RefreshChatRoom" in o for o in out)
    assert "Someone" not in "\n".join(out)
    assert report.dropped == 1


def test_a_slice_keeps_the_header_and_footer():
    out, _ = scrub_capture.scrub_lines(capture(), from_tick=20, to_tick=50)
    assert "header" in json.loads(out[0])
    assert "footer" in json.loads(out[-1])
    assert [json.loads(o)["tick"] for o in out[1:-1]] == [20, 30, 50]


def test_a_line_that_is_not_json_is_dropped():
    lines = capture()
    lines.insert(2, '{"t":1,"name":"kidev","msg":{"controller":"' + ME)
    out, report = scrub_capture.scrub_lines(lines)
    assert report.unreadable == 1
    assert ME not in "\n".join(out)


def test_extra_names_are_scrubbed_too():
    lines = capture()
    lines.insert(3, line("DisplayGameTextMessage", {"content": "Friend joined"}, tick=25))
    out, _ = scrub_capture.scrub_lines(lines, extra_names=["Friend"])
    assert "Friend" not in "\n".join(out)


def test_the_check_refuses_output_that_still_holds_a_secret():
    with pytest.raises(scrub_capture.ScrubError, match="kidev"):
        scrub_capture.check(['{"msg":{"name":"kidev"}}'], {"kidev"})
    scrub_capture.check(['{"msg":{"name":"name1"}}'], {"kidev"})


def test_a_file_round_trip(tmp_path):
    src = tmp_path / "in.jsonl"
    dst = tmp_path / "out.jsonl"
    src.write_text("\n".join(capture()) + "\n", encoding="utf-8")
    assert scrub_capture.main([str(src), str(dst), "--to-tick", "30"]) == 0
    text = dst.read_text(encoding="utf-8")
    assert ME not in text and "kidev" not in text
    assert len(text.splitlines()) == 5                    # header, ticks 10 to 30, footer


def test_a_session_ticket_is_emptied():
    lines = capture()
    lines.insert(2, line("AuthenticateSessionTicketMessage", {"playFabId": ME, "sessionTicket": "TICKET-SECRET"}, side="client"))
    out, _ = scrub_capture.scrub_lines(lines)
    assert "TICKET-SECRET" not in "\n".join(out)
    assert json.loads(out[2])["msg"] == {"playFabId": "P1", "sessionTicket": ""}
