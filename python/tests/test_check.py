import json
import pathlib
import subprocess
import sys

from proleak import _runtime, check

_ROOT = pathlib.Path(__file__).resolve().parents[2]


def plugin(tmp_path, files):
    d = tmp_path / "plug"
    d.mkdir()
    for name, text in files.items():
        (d / name).write_text(text)
    return d


def messages(folder):
    return [p.message for p in check.check(str(folder))]


GOOD = {
    "main.py": (
        "from proleak import game, modes, on, settings\n"
        "from proleak import input as keys\n"
        "from . import server\n"
        "SIZE = settings.add('size', 1)\n"
        "@on('phase.changed', phase='build')\n"
        "@on('unit.built', mine=True)\n"
        "def build(ev):\n"
        "    modes.tell('start', {})\n"
        "@modes.told('ready')\n"
        "def ready(ev):\n"
        "    pass\n"
        "@keys.click(button=1, on='ground')\n"
        "def walk(ev):\n"
        "    pass\n"
        "@game.on_end\n"
        "def bye():\n"
        "    pass\n"
    ),
    "server.py": (
        "from proleak import modes\n"
        "@modes.heard('start')\n"
        "def start(ev):\n"
        "    ev.game.tell(1, 'ready', {})\n"
        "@modes.on('lane.cleared', lane=1)\n"
        "def held(ev):\n"
        "    pass\n"
    ),
}


def test_a_plugin_that_uses_the_api_as_documented_has_no_problem(tmp_path):
    assert messages(plugin(tmp_path, GOOD)) == []


def test_each_mistake_is_found_with_its_line(tmp_path):
    folder = plugin(tmp_path, {"main.py": (
        "from proleak import game, modes, on, settings\n"
        "import proleak\n"
        "@on('unit.built', plaer=1)\n"
        "def built(ev):\n"
        "    pass\n"
        "@proleak.on('phase.changed', phase='night')\n"
        "def night(ev):\n"
        "    pass\n"
        "@on('wave.ended', pre=True)\n"
        "def early(ev):\n"
        "    pass\n"
        "@on('no.such.event')\n"
        "def nothing(ev):\n"
        "    pass\n"
        "@modes.on('lane.cleared', lane='one')\n"
        "def held(ev):\n"
        "    pass\n"
        "@modes.told('ready')\n"
        "def ready(ev):\n"
        "    modes.tell('go', {})\n"
        "@proleak.input.click(on='sky')\n"
        "def sky(ev):\n"
        "    pass\n"
        "@game.on_start\n"
        "def started(ev):\n"
        "    pass\n"
        "@on('wave.started')\n"
        "def wave():\n"
        "    pass\n"
        "settings.add('Size', 1)\n"
        "settings.add('size', 1)\n"
        "settings.add('size', 2)\n"
        "@on('unit.died', mine=True)\n"
        "def died(ev):\n"
        "    pass\n"
    )})
    found = [(p.line, p.message) for p in check.check(str(folder))]
    assert (3, "on('unit.built'): unit.built has no field 'plaer' (its fields: player, unit, type, x, z)") in found
    assert (9, "on('wave.ended'): wave.ended is raised after the game acts only; leave out pre=True") in found
    assert (12, "on('no.such.event'): there is no event 'no.such.event'") in found
    assert (15, "modes.on('lane.cleared'): lane.cleared.lane is a whole number, never 'one'") in found
    assert (18, "modes.told('ready'): no game.tell('ready') sends it") in found
    assert (20, "'go' is sent, but no modes.heard('go') handles it") in found
    assert (21, "input.click: on is 'unit', 'ground' or None, not 'sky'") in found
    assert (25, "started: @game.on_start calls it without arguments, it needs 1") in found
    assert (28, "wave: its handler is called with the event; take it as an argument (ev)") in found
    assert (30, "settings.add('Size'): a key is lowercase letters, digits and _, starting with a letter") in found
    assert (32, "settings.add('size'): the key is declared twice (first at line 31)") in found
    assert (33, "on('unit.died'): mine: unit.died names no player (mine reads sender, player or owner)") in found


def test_a_message_named_in_code_is_trusted_to_reach_its_handler(tmp_path):
    folder = plugin(tmp_path, {
        "main.py": "from proleak import modes\ndef press(what):\n    modes.tell(what, {})\n",
        "server.py": "from proleak import modes\n@modes.heard('start')\ndef start(ev):\n    pass\n",
    })
    assert messages(folder) == []


def test_a_file_that_does_not_parse_is_one_problem(tmp_path):
    folder = plugin(tmp_path, {"main.py": "def broken(:\n"})
    assert [(p.file, p.line) for p in check.check(str(folder))] == [("main.py", 1)]


def test_the_command_line_prints_each_problem_and_fails(tmp_path):
    folder = plugin(tmp_path, {"main.py": "from proleak import on\n@on('no.event')\ndef f(ev):\n    pass\n"})
    run = subprocess.run([sys.executable, "-m", "proleak.check", str(folder)], capture_output=True, text=True,
                         cwd=_ROOT / "python")
    assert run.returncode == 1
    assert f"{folder}/main.py:2: on('no.event'): there is no event 'no.event'" in run.stdout
    good = plugin(tmp_path / "good", GOOD) if (tmp_path / "good").mkdir() is None else None
    run = subprocess.run([sys.executable, "-m", "proleak.check", str(good)], capture_output=True, text=True,
                         cwd=_ROOT / "python")
    assert run.returncode == 0 and run.stdout.strip() == "0 problems in 1 plugin"


def test_a_plugin_loads_with_what_the_check_finds_in_its_log(bridge, tmp_path):
    folder = plugin(tmp_path, {"main.py": "from proleak import on\n@on('unit.built', plaer=1)\ndef f(ev):\n    pass\n"})
    try:
        _runtime.load_plugin("p.chk", "proleak_plugins.p_chk", str(folder), "main.py", 2000)
    except ValueError:
        pass                            # the filter is refused as the plugin registers it, too
    warnings = [m for o, lvl, m in bridge.logs if o == "p.chk" and lvl == "warning"]
    assert any(m.startswith("proleak.check: main.py:2: on('unit.built'): unit.built has no field 'plaer'") for m in warnings)
    bridge.release_owner("p.chk")
    _runtime.purge_plugin("p.chk")


def test_the_packaged_catalog_is_the_repositorys():
    import importlib.util
    spec = importlib.util.spec_from_file_location("gen_python_catalog", _ROOT / "tools" / "gen_python_catalog.py")
    gen = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(gen)
    assert (_ROOT / "python" / "proleak" / "_catalog.json").read_text() == gen.render(), \
        "run tools/gen_python_catalog.py"
    assert json.loads(gen.render())["server"]["mode.message"]["fields"]["data"][1] == "json"
