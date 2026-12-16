import importlib.util
import json
import pathlib
import zipfile

import pytest

_ROOT = pathlib.Path(__file__).parents[2]
_spec = importlib.util.spec_from_file_location("game_update", _ROOT / "tools" / "game-update.py")
gu = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(gu)


def prints(**members):
    return json.dumps({"game": "x", "members": {k: {"print": p, "features": f} for k, (p, f) in members.items()}})


def test_the_steam_build_comes_from_the_app_manifest():
    assert gu.steam_build('"AppState"\n{\n\t"appid"\t\t"469600"\n\t"buildid"\t\t"26243044"\n}') == "26243044"
    assert gu.steam_build("") is None


def test_a_pin_is_read_without_its_quotes_and_a_missing_one_is_named():
    assert gu.pin("game", 'dotnet_sdk: 10.0.113\ngame: "26.10a"\n') == "26.10a"
    with pytest.raises(KeyError, match="ilspycmd"):
        gu.pin("ilspycmd", "game: 26.10a\n")


def test_a_member_whose_print_changed_or_that_went_turns_its_features_off():
    before = prints(a=("1", ["actions.hire"]), b=("2", ["core"]), c=("3", ["world"]))
    after = prints(a=("1", ["actions.hire"]), b=("9", ["core"]))
    changes, off = gu.fingerprint_changes(before, after)
    assert changes == [("b", ["core"], "changed"), ("c", ["world"], "missing")]
    assert off == ["core", "world"]
    assert gu.fingerprint_changes(before, before) == ([], [])


def test_messages_added_removed_and_renumbered_are_told_apart():
    before = "# class\ttag\tsubject\na.B.Hello\t1\t1\na.B.Gone\t1\t2\na.B.Moved\t2\t3\n"
    after = "# class\ttag\tsubject\na.B.Hello\t1\t1\na.B.New\t1\t4\na.B.Moved\t2\t5\n"
    assert gu.message_changes(before, after) == (["New"], ["Gone"], [("Moved", ("2", "3"), ("2", "5"))])


def write_map(folder, units, waves):
    folder.mkdir(parents=True)
    rows = "".join(f'<unit id="{k}">' + "".join(f"<{f}>{v}</{f}>" for f, v in fields.items()) + "</unit>" for k, fields in units.items())
    (folder / "units.xml").write_text(f"<units>{rows}</units>")
    (folder / "waves.xml").write_text("<waves>" + "".join(f'<wave id="{w}"><amount>int:::12</amount></wave>' for w in waves) + "</waves>")


def test_map_data_names_each_unit_added_removed_and_each_field_that_moved(tmp_path):
    write_map(tmp_path / "old", {"a": {"hp": "int:::100", "name": "string:::Proton"}, "gone": {"hp": "int:::5"}}, ["w1"])
    write_map(tmp_path / "new", {"a": {"hp": "int:::120", "name": "string:::Proton"}, "fresh": {"hp": "int:::7"}}, ["w1"])
    diff = gu.map_diff(tmp_path / "old", tmp_path / "new")
    assert diff == {"units.xml": {"added": ["fresh"], "removed": ["gone"], "changed": {"a": [("hp", "100", "120")]}}}


def test_a_decompile_under_src_compares_with_one_without_it(tmp_path):
    (tmp_path / "old" / "src" / "N").mkdir(parents=True)
    (tmp_path / "old" / "src" / "N" / "Rule.cs").write_text("a")
    (tmp_path / "new" / "N").mkdir(parents=True)
    (tmp_path / "new" / "N" / "Rule.cs").write_text("a")
    (tmp_path / "new" / "Properties").mkdir()
    (tmp_path / "new" / "Properties" / "AssemblyInfo.cs").write_text("[assembly: X]")
    assert gu.tree_changes(tmp_path / "old", tmp_path / "new") == ([], [], [])


def test_the_build_compared_with_is_the_report_just_before_that_kept_its_game_files(tmp_path):
    for name in ("10.09", "26.10-26.10", "26.10a-26.10a", "26.11-build26220140", "26.11a-build26243044", "26.12-build27000000"):
        (tmp_path / name / "game").mkdir(parents=True)
    (tmp_path / "26.11a-build26240000").mkdir()
    (tmp_path / "maps").mkdir()
    out = str(tmp_path)
    assert gu.previous_run(out, str(tmp_path / "26.11a-build26243044")) == str(tmp_path / "26.11-build26220140")
    assert gu.previous_run(out, str(tmp_path / "26.11-build26220140")) == str(tmp_path / "26.10a-26.10a")
    assert gu.previous_run(out, str(tmp_path / "26.10a-26.10a")) == str(tmp_path / "26.10-26.10")
    assert gu.previous_run(out, str(tmp_path / "26.10-26.10")) == str(tmp_path / "10.09")
    assert gu.previous_run(out, str(tmp_path / "10.09")) is None


def fake_game(folder, text="v1"):
    managed = folder / "Legion TD 2_Data" / "Managed"
    managed.mkdir(parents=True)
    for asm in gu.CLIENT_ASSEMBLIES:
        (managed / (asm + ".dll")).write_text(asm + text)
    maps = folder / "Legion TD 2_Data" / "StreamingAssets" / "Maps"
    maps.mkdir(parents=True)
    with zipfile.ZipFile(maps / "legiontd2.zip", "w") as z:
        z.writestr("server_triggers.dll", "rules" + text)
        z.writestr("units.xml", "<units/>")
    return folder


def test_a_builds_game_files_are_kept_and_a_folder_holding_them_compares(tmp_path):
    game = fake_game(tmp_path / "game")
    kept = tmp_path / "run" / "game"
    gu.keep_game_files(str(game), str(kept))
    assert sorted(p.name for p in kept.iterdir()) == ["Assembly-CSharp.dll", "GameData.dll", "Natives.dll", "server_triggers.dll"]
    assert (kept / "server_triggers.dll").read_text() == "rulesv1"
    # A report folder, the kept folder itself or a game folder: each gives files to compare with.
    assert gu.game_files_of(str(tmp_path / "run")) == str(kept)
    assert gu.game_files_of(str(kept)) == str(kept)
    assert gu.game_files_of(str(game)) == str(game)
    (tmp_path / "empty").mkdir()
    assert gu.game_files_of(str(tmp_path / "empty")) is None


def test_decompiled_files_added_removed_and_changed_name_their_classes(tmp_path):
    for side, files in (("old", {"N/MvpScore.cs": "a", "N/Rng.cs": "b", "N/Gone.cs": "c", "x.csproj": "1"}),
                        ("new", {"N/MvpScore.cs": "a2", "N/Rng.cs": "b", "N/Fresh.cs": "d", "x.csproj": "2"})):
        for path, text in files.items():
            (tmp_path / side / path).parent.mkdir(parents=True, exist_ok=True)
            (tmp_path / side / path).write_text(text)
    added, removed, changed = gu.tree_changes(tmp_path / "old", tmp_path / "new")
    assert (added, removed, changed) == (["N/Fresh.cs"], ["N/Gone.cs"], ["N/MvpScore.cs"])
    assert gu.class_names(added + removed + changed) == ["Fresh", "Gone", "MvpScore"]


REPORT = """# Game rules: a.dll to b.dll

## Changed rules ProLeak ports

### server_triggers.Gameplay.Waves.SpawnWave

Ported by: LocalMatch.Spawn

## Changed rules with no port

### server_triggers.Gameplay.Misc.Fireworks+Inner

## Tuning values

| Field | Before | After | |
|---|---|---|---|
| SandboxSupplyCap | 100 | 120 |  |
| PillageBossesEnabled | false | true | dormant knob woke up |

## Added rules

- server_triggers.Gameplay.NewThing
"""


def test_a_rule_report_gives_its_changed_rules_tuning_and_lists():
    out = gu.rule_report(REPORT)
    assert out["ported"] == ["server_triggers.Gameplay.Waves.SpawnWave"]
    assert out["unported"] == ["server_triggers.Gameplay.Misc.Fireworks+Inner"]
    assert out["tuning"] == [("SandboxSupplyCap", "100", "120", False), ("PillageBossesEnabled", "false", "true", True)]
    assert out["lists"] == {"Added rules": ["server_triggers.Gameplay.NewThing"]}
    assert gu.rule_names(out["ported"] + out["unported"]) == ["Fireworks", "SpawnWave"]


PAGE = """# Game logic

## Power score

<!-- game-sources client: MvpScore -->
Text.

## Leak gold

<!-- game-sources rules: EnemyLeaks, Equalizer; client: UnitProperties -->
More.

## No sources

Plain.
"""


def test_a_section_whose_sources_changed_is_named_and_the_others_are_not():
    assert gu.doc_sections(PAGE) == [("Power score", [], ["MvpScore"]), ("Leak gold", ["EnemyLeaks", "Equalizer"], ["UnitProperties"]),
                                     ("No sources", [], [])]
    assert gu.sections_to_recheck({"game-logic.md": PAGE}, ["Equalizer"], ["MvpScore"]) == [
        ("game-logic.md", "Power score", ["MvpScore"]), ("game-logic.md", "Leak gold", ["Equalizer"])]
    assert gu.sections_to_recheck({"game-logic.md": PAGE}, ["SpawnWave"], ["Rng"]) == []


def test_a_sources_marker_of_another_kind_stops_the_run():
    with pytest.raises(ValueError, match="neither rules nor client"):
        gu.doc_sections("## A\n\n<!-- game-sources maps: units.xml -->\n")


def test_every_game_logic_section_names_its_game_sources():
    sections = gu.doc_sections((_ROOT / "docs" / "game-logic.md").read_text())
    assert sections
    assert [h for h, rules, client in sections if not rules and not client] == []


DOTNET = """  Failed ProLeak.Server.Tests.FighterOrdersTests.TheServerRunsEveryOrderAFighterCarries [12 ms]
  Error Message:
   Assert.Equal() Failure: Collections differ
           Expected: []
           Actual:   ["Hatch hatch_ability_id"]
  Stack Trace:
     at ProLeak.Server.Tests.FighterOrdersTests.TheServerRunsEveryOrderAFighterCarries()
Failed!  - Failed:     1, Passed:  1245, Skipped:     0, Total:  1246
"""


def test_failed_tests_are_read_with_their_messages_from_each_runner():
    (name, message), = gu.dotnet_failures(DOTNET)
    assert name == "ProLeak.Server.Tests.FighterOrdersTests.TheServerRunsEveryOrderAFighterCarries"
    assert any('Actual:   ["Hatch hatch_ability_id"]' in line for line in message)
    assert not any("Stack Trace" in line or "at ProLeak" in line for line in message)
    assert gu.dotnet_failures("Passed!  - Failed:     0, Passed:    49") == []
    assert gu.pytest_failures("FAILED tests/test_a.py::test_b - assert 1\n1 failed") == [("tests/test_a.py::test_b", [])]
    assert gu.node_failures("ok 1 - fine\nnot ok 2 - the bar shows\n") == [("the bar shows", [])]


def test_the_to_do_list_puts_what_breaks_first_and_says_when_nothing_turns_off():
    found = {"version": "26.11", "failed_steps": {"make-refs": (1, "logs/make-refs.log")},
             "fingerprints": ([("m", ["actions.hire"], "changed")], ["actions.hire"]),
             "messages": (["New"], [], []), "rules": gu.rule_report(REPORT),
             "test_failures": {"ProLeakServer": [("FighterOrdersTests.X", [])]},
             "map_data": {"legiontd2": {"units.xml": {"added": ["new_unit_id"], "removed": [], "changed": {}}}},
             "recheck": [("game-logic.md", "Leak gold", ["Equalizer"])], "site": 1, "worktree": ["refs/messages.tsv"]}
    items = gu.todo(found)
    assert items[0].startswith("The make-refs step failed (exit 1): read logs/make-refs.log")
    assert "turns off actions.hire on game 26.11" in items[1]
    assert any(i.startswith("Network messages changed (1 added") for i in items)
    assert "Port the change of rule server_triggers.Gameplay.Waves.SpawnWave" in " ".join(items)
    assert any("Fireworks+Inner: port it, or record it as not ported" in i for i in items)
    assert any("PillageBossesEnabled moved from false to true" in i for i in items)
    assert not any("SandboxSupplyCap" in i for i in items)
    assert any(i == "New rule server_triggers.Gameplay.NewThing: port it, or record it as not ported." for i in items)
    assert any("FighterOrdersTests.X (ProLeakServer)" in i for i in items)
    assert any(i.startswith("New units: new_unit_id.") for i in items)
    assert any("docs/game-logic.md, section Leak gold" in i for i in items)
    assert items[-1] == "Review and commit the regenerated files: refs/messages.tsv."
    quiet = gu.todo({"version": "26.11", "fingerprints": ([], [])})
    assert quiet == ["Every game member ProLeak uses is unchanged: the released ProLeak keeps every feature on in game 26.11. "
                     "Release it again only for the regenerated files."]


def test_the_report_opens_with_the_to_do_list_and_names_the_map_data_that_plays_at_once():
    found = {"version": "26.11", "label": "build1", "built_before": "26.10a", "failed_steps": {}, "test_failures": {},
             "fingerprints": ([], []), "maps_before": "26.10a",
             "map_data": {"legiontd2": {"units.xml": {"added": [], "removed": [], "changed": {"a": [("hp", "100", "120")]}}}}}
    text = gu.report(found, ["refs", "maps"])
    assert text.startswith("# Game update: 26.11 (build1)\n")
    assert text.index("## To do") < text.index("## Map data")
    assert "    - `a`: hp `100` to `120`" in text
    assert "these changes play without a ProLeak change" in text


def test_an_unknown_step_a_bad_extra_suite_and_no_game_are_refused(capsys):
    with pytest.raises(SystemExit):
        gu.main(["--game", "g", "--steps", "refs,deploy"])
    assert "unknown steps ['deploy']" in capsys.readouterr().err
    with pytest.raises(SystemExit):
        gu.main(["--game", "g", "--extra-tests", "no name"])
    assert "--extra-tests takes NAME=COMMAND" in capsys.readouterr().err
    with pytest.raises(SystemExit):
        gu.main(["--steps", "refs"])
    assert "--game" in capsys.readouterr().err


def test_without_a_rules_command_the_report_says_so_and_runs_nothing(tmp_path):
    run = gu.Run(str(tmp_path))
    gu.rules(run, "", str(tmp_path))
    assert run.findings["rules_note"] == "No map rules report: no command for it was given (--rules-command)."
    assert not (tmp_path / "logs" / "rule-report.log").exists()


def test_a_rules_command_runs_with_the_map_and_the_rules_folder(tmp_path):
    report = tmp_path / "r.md"
    report.write_text(REPORT)
    script = tmp_path / "rules.sh"
    script.write_text(f'#!/bin/sh\necho "$1 $2" > {tmp_path}/args\necho "rule-report: {report}"\n')
    script.chmod(0o755)
    run = gu.Run(str(tmp_path / "out"))
    gu.rules(run, str(script), str(tmp_path / "kept"))
    assert (tmp_path / "args").read_text() == f"legiontd2 {tmp_path}/kept\n"
    assert run.findings["rules"]["ported"] == ["server_triggers.Gameplay.Waves.SpawnWave"]


def test_the_maps_step_extracts_into_the_maps_and_rules_folders(tmp_path, monkeypatch):
    run = gu.Run(str(tmp_path / "out"))
    calls = []
    monkeypatch.setattr(run, "sh", lambda name, args, **kw: calls.append(args) or (1, ""))
    gu.maps(run, "/game", str(tmp_path / "maps"), str(tmp_path / "rules"), "26.11")
    assert calls == [["tools/extract-map.sh", "/game", str(tmp_path / "maps"), str(tmp_path / "rules")]]


CHECK = """
public static class PurchaseChecks
{
    // game-sources client: HudApi, PlayerApi
    // events: mercenary.buying, worker.buying
    private sealed class UnitPurchase : RequestCheck
    {
    }

    // game-sources client: HudPowerups
    // game-sources hud: chat-views.js
    // events: spell.choosing
    private sealed class SpellChoice : RequestCheck { }
}
"""

MAPPINGS = """
        new CuratedMapping("mercenary.buying", "HireMessage", M(("type", "unitType")),
        new CuratedMapping("mercenary.buying", "QueueActionMessage", M(("type", "id")),
        new CuratedMapping("worker.buying", "TrainMessage", M(),
        new CuratedMapping("spell.choosing", "ChoosePowerupMessage", M(),
        new CuratedMapping("unit.died", "UnitDiedMessage", M(),
"""


def test_request_checks_read_markers_and_the_mappings_messages():
    checks = gu.request_checks({"Requests/PurchaseChecks.cs": CHECK, "Curated/PlayerActionSpecs.cs": MAPPINGS})
    assert checks == [
        ("mercenary.buying", ["HudApi", "PlayerApi"], ["HireMessage", "QueueActionMessage"]),
        ("spell.choosing", ["HudPowerups"], ["ChoosePowerupMessage"]),
        ("worker.buying", ["HudApi", "PlayerApi"], ["TrainMessage"]),
    ]


def test_a_check_without_a_marker_or_events_line_is_refused():
    with pytest.raises(ValueError, match="Bare has no game-sources marker"):
        gu.request_checks({"Requests/X.cs": "    private sealed class Bare : RequestCheck\n    {\n    }\n"})
    with pytest.raises(ValueError, match="no events line"):
        gu.request_checks({"Requests/X.cs": "    // game-sources client: HudApi\n    private sealed class C : RequestCheck { }\n"})
    with pytest.raises(ValueError, match="neither client nor hud"):
        gu.request_checks({"Requests/X.cs": "    // game-sources rules: Foo\n    // events: a.b\n    private sealed class C : RequestCheck { }\n"})


def test_checks_to_recheck_follow_changed_classes_and_messages():
    checks = [("mercenary.buying", ["HudApi", "PlayerApi"], ["HireMessage", "QueueActionMessage"]),
              ("spell.choosing", ["HudPowerups"], ["ChoosePowerupMessage"])]
    assert gu.checks_to_recheck(checks, ["PlayerApi", "Other"], ["ChoosePowerupMessage"]) == [
        ("mercenary.buying", ["PlayerApi"], []),
        ("spell.choosing", [], ["ChoosePowerupMessage"]),
    ]
    assert gu.checks_to_recheck(checks, [], []) == []


def test_message_print_changes_name_changed_and_removed_messages():
    before = json.dumps({"messages": {"a.HireMessage": {"name": "HireMessage", "print": "1"},
                                      "a.TrainMessage": {"name": "TrainMessage", "print": "2"},
                                      "a.GoneMessage": {"name": "GoneMessage", "print": "3"}}})
    after = json.dumps({"messages": {"a.HireMessage": {"name": "HireMessage", "print": "9"},
                                     "a.TrainMessage": {"name": "TrainMessage", "print": "2"}}})
    assert gu.message_print_changes(before, after) == ["GoneMessage", "HireMessage"]


def test_the_chat_box_cap_is_compared_with_the_check():
    js = 'maxLength: "280" /* should correspond with what is allowed by server */'
    source = "    private const int ChatLength = 300;\n"
    assert gu.hud_value_changes({"chat-views.js": js}, {"MessageChecks.cs": source}) == [("chat-views.js", "MessageChecks.cs", "300", "280")]
    assert gu.hud_value_changes({"chat-views.js": js.replace("280", "300")}, {"MessageChecks.cs": source}) == []
    assert gu.hud_value_changes({"chat-views.js": "nothing"}, {"MessageChecks.cs": source}) == [("chat-views.js", "MessageChecks.cs", "300", None)]


def test_request_check_items_reach_the_todo_list():
    items = gu.todo({"request_recheck": [("mercenary.buying", ["PlayerApi"], []), ("spell.choosing", [], ["ChoosePowerupMessage"])],
                     "hud_values": [("chat-views.js", "MessageChecks.cs", "300", "280")]})
    assert "Recheck the request check of mercenary.buying: its game sources changed (PlayerApi)." in items
    assert "Recheck the request check of spell.choosing: its message ChoosePowerupMessage changed." in items
    assert "The game's chat-views.js now reads 280 where MessageChecks.cs keeps 300: update the check." in items


def test_the_real_request_checks_parse_and_the_chat_cap_matches():
    checks = gu.request_checks(gu.request_sources())
    events = [event for event, _, _ in checks]
    assert "mercenary.buying" in events and "chat.send" in events
    assert all(classes and messages for _, classes, messages in checks)
