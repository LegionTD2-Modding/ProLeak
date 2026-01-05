import json
import os

from proleak import _needs

ACTIONS = {"actions.build", "actions.train", "actions.hire", "actions.research"}


def plugin(tmp_path, code, vendor=None):
    (tmp_path / "main.py").write_text(code, encoding="utf-8")
    if vendor is not None:
        (tmp_path / "vendor").mkdir()
        (tmp_path / "vendor" / "lib.py").write_text(vendor, encoding="utf-8")
    return {n["need"]: n["because"] for n in _needs.of_plugin(str(tmp_path))}


def test_a_specific_import_needs_only_its_function(tmp_path):
    assert plugin(tmp_path, "from proleak.actions import hire\n") == {"actions.hire": "proleak.actions.hire"}


def test_a_module_import_needs_the_whole_module(tmp_path):
    assert set(plugin(tmp_path, "from proleak import actions\n")) == ACTIONS
    assert set(plugin(tmp_path, "import proleak.actions as a\n")) == ACTIONS
    assert set(plugin(tmp_path, "from proleak.actions import *\n")) == ACTIONS
    assert plugin(tmp_path, "from proleak import actions\n")["actions.hire"] == "proleak.actions"


def test_the_package_needs_everything(tmp_path):
    needs = plugin(tmp_path, "import proleak\n")
    assert ACTIONS <= set(needs)
    assert {"world", "camera", "chat", "sounds", "ui"} <= set(needs)
    assert needs["world"] == "proleak"
    # The Mods menu's own uses (the local server, playback) are not the package's.
    assert "local-server" not in needs and "playback" not in needs


def test_reads_and_helpers_need_what_their_calls_reach(tmp_path):
    assert set(plugin(tmp_path, "from proleak.game import units, local_player\n")) == {"world"}
    assert plugin(tmp_path, "from proleak.game import version, available\nfrom proleak import log, timers\n") == {}


def test_event_names_written_out_are_needs(tmp_path):
    needs = plugin(tmp_path, "from proleak import on\n\n@on('unit.died')\ndef died(ev):\n    pass\n\nproleak_on = on('chat.received', pre=True)\n")
    assert needs == {"unit.died": "on('unit.died')", "chat.received": "on('chat.received')"}


def test_vendored_code_is_not_the_plugins(tmp_path):
    assert plugin(tmp_path, "x = 1\n", vendor="import proleak\n") == {}


def test_an_unknown_proleak_name_counts_as_the_whole_package(tmp_path):
    assert ACTIONS <= set(plugin(tmp_path, "from proleak import nothing_like_this\n"))
