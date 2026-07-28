import importlib.util
import json
import pathlib

spec = importlib.util.spec_from_file_location("debug_report", pathlib.Path(__file__).parents[1] / "debug-report.py")
debug_report = importlib.util.module_from_spec(spec)
spec.loader.exec_module(debug_report)


def game(file, slot, rows, matches=False, first="crab_unit_id owner 11 at tick 100 (1,2) is missing"):
    return {"file": file, "slot": slot, "matches": matches,
            "areas": [{"area": "spawns", "divergences": 3, "first": first, "breakdown": rows}],
            "unsupported": {"PingMessage": 2}}


def test_the_recorders_lane_is_summed_apart_from_the_others(tmp_path):
    report = {"proleak_version": "0.9.1", "reports": [
        game("a.jsonl", 3, ["bazooka_unit_id owner 3: reference 4, ProLeak 1, divergences 3",
                            "bazooka_unit_id owner 5: reference 9, ProLeak 0, divergences 9"]),
        game("b.jsonl", 1, ["bazooka_unit_id owner 1: reference 2, ProLeak 1, divergences 1"]),
        {"file": "c.jsonl", "slot": 1, "skipped": "recorded on game 26.09; this game is 26.10a"},
    ]}
    path = tmp_path / "r.json"
    path.write_text(json.dumps(report))
    lines = debug_report.summarize(debug_report.load([str(path)]))
    assert lines[0] == "3 game(s), 2 compared, 0 matching"
    assert "spawns: 2 game(s) diverge" in lines
    assert "  bazooka_unit_id: 4" in lines
    assert "  PingMessage: 4" in lines
    assert "skipped c.jsonl: recorded on game 26.09; this game is 26.10a" in lines
