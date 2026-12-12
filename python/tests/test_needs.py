from proleak import _needs

ACTIONS = {"actions.build", "actions.train", "actions.hire", "actions.upgrade", "actions.toggle_pause"}


def plugin(tmp_path, code, vendor=None):
    (tmp_path / "main.py").write_text(code, encoding="utf-8")
    if vendor is not None:
        (tmp_path / "vendor").mkdir()
        (tmp_path / "vendor" / "lib.py").write_text(vendor, encoding="utf-8")
    return {n["need"]: n["because"] for n in _needs.of_plugin(str(tmp_path))}


def test_a_use_needs_only_what_it_calls(tmp_path):
    assert plugin(tmp_path, "import proleak\nproleak.chat.say('hi')\n") == {"chat": "proleak.chat.say"}
    assert plugin(tmp_path, "from proleak import actions\nactions.hire(3, 'kraken_unit_id')\n") == {"actions.hire": "proleak.actions.hire"}
    assert plugin(tmp_path, "from proleak.actions import hire as h\nh(3, 'kraken_unit_id')\n") == {"actions.hire": "proleak.actions.hire"}
    assert plugin(tmp_path, "import proleak.actions as a\na.train(1, 'x')\n") == {"actions.train": "proleak.actions.train"}


def test_an_import_never_used_needs_nothing(tmp_path):
    assert plugin(tmp_path, "import proleak\nfrom proleak import actions, camera\n") == {}


def test_a_use_that_cannot_be_followed_needs_the_whole_import(tmp_path):
    assert set(plugin(tmp_path, "from proleak import actions\nact = actions\n")) == ACTIONS
    assert set(plugin(tmp_path, "from proleak import actions\ngetattr(actions, 'hire')(1, 'x')\n")) == ACTIONS
    needs = plugin(tmp_path, "import proleak\nrun(proleak)\n")
    assert ACTIONS <= set(needs) and {"world", "camera", "chat", "sounds", "ui"} <= set(needs)
    assert needs["world"] == "proleak"
    # The Mods menu's own uses (the local server, playback) are not the package's.
    assert "local-server" not in needs and "playback" not in needs


def test_a_game_mode_needs_the_local_server(tmp_path):
    needs = plugin(tmp_path, "from proleak import modes\n@modes.mode('x')\ndef setup(game):\n    pass\n")
    assert needs == {"local-server": "proleak.modes.mode"}
    assert "local-server" in plugin(tmp_path, "import proleak.modes as m\nrun(m)\n")


def test_star_imports_count_by_use(tmp_path):
    assert plugin(tmp_path, "from proleak.actions import *\nhire(1, 'x')\n") == {"actions.hire": "proleak.actions.hire"}
    assert plugin(tmp_path, "from proleak import *\ncamera.reset()\n") == {"camera": "proleak.camera.reset"}


def test_reads_and_helpers_need_what_their_calls_reach(tmp_path):
    assert plugin(tmp_path, "from proleak import game\ngame.units()\ngame.version()\n") == {"world": "proleak.game.units"}
    assert plugin(tmp_path, "from proleak.game import version\nfrom proleak import log\nversion()\nlog.info('x')\n") == {}


def test_event_names_written_out_are_needs(tmp_path):
    needs = plugin(tmp_path, "import proleak\nfrom proleak import on\n\n@on('unit.died')\ndef died(ev):\n    pass\n\nproleak.on('chat.received', pre=True)(died)\n")
    assert needs == {"unit.died": "on('unit.died')", "chat.received": "on('chat.received')"}


def test_vendored_code_is_not_the_plugins(tmp_path):
    assert plugin(tmp_path, "x = 1\n", vendor="import proleak\nproleak.chat.say('x')\n") == {}


def test_an_unknown_proleak_name_counts_as_the_whole_package(tmp_path):
    assert ACTIONS <= set(plugin(tmp_path, "from proleak import nothing_like_this\nnothing_like_this()\n"))
    assert ACTIONS <= set(plugin(tmp_path, "import proleak\nproleak.nothing_like_this()\n"))


def test_the_api_key_names_this_proleak(bridge):
    key = _needs.api_key()
    assert len(key) == 64 and key == _needs.api_key()
