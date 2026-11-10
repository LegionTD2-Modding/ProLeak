import sys

import pytest

from proleak import _runtime
from proleak.errors import PluginTimeout


def write_plugin(tmp_path, body, vendor=None):
    d = tmp_path / "plug"
    d.mkdir()
    (d / "main.py").write_text(body)
    if vendor:
        (d / "vendor").mkdir()
        (d / "vendor" / "vendored_helper.py").write_text(vendor)
    return str(d)


def test_load_runs_on_load_with_context_and_maps_owner(bridge, tmp_path):
    d = write_plugin(tmp_path, "from . import helper\n"
                               "def on_load(ctx):\n"
                               "    ctx.log.info(f'{ctx.id} {helper.X}')\n")
    (tmp_path / "plug" / "helper.py").write_text("X = 42\n")
    _runtime.load_plugin("p.load", "proleak_plugins.p_load", d, "main.py", 2000)
    assert ("p.load", "info", "p.load 42") in bridge.logs
    assert _runtime._owner_for_module("proleak_plugins.p_load.main") == "p.load"
    _runtime.unload_plugin("p.load", 2000, "disabled")
    _runtime.purge_plugin("p.load")


def test_an_on_load_outside_the_entry_is_named_as_never_running(bridge, tmp_path):
    d = write_plugin(tmp_path, "from . import client\n")
    (tmp_path / "plug" / "client.py").write_text("def on_load(ctx):\n    pass\n")
    _runtime.load_plugin("p.stray", "proleak_plugins.p_stray", d, "main.py", 2000)
    assert any(o == "p.stray" and lvl == "warning" and m.startswith("client.on_load never runs") for o, lvl, m in bridge.logs)
    _runtime.unload_plugin("p.stray", 2000, "disabled")
    _runtime.purge_plugin("p.stray")


def test_an_entry_that_hands_on_load_on_draws_no_warning(bridge, tmp_path):
    d = write_plugin(tmp_path, "from . import client\ndef on_load(ctx):\n    client.on_load(ctx)\n")
    (tmp_path / "plug" / "client.py").write_text("def on_load(ctx):\n    pass\n")
    _runtime.load_plugin("p.handed", "proleak_plugins.p_handed", d, "main.py", 2000)
    assert not any(o == "p.handed" and lvl == "warning" for o, lvl, m in bridge.logs)
    _runtime.unload_plugin("p.handed", 2000, "disabled")
    _runtime.purge_plugin("p.handed")


def test_purge_removes_modules_and_vendor(bridge, tmp_path):
    d = write_plugin(tmp_path, "import vendored_helper\n", vendor="Y = 1\n")
    _runtime.load_plugin("p.ven", "proleak_plugins.p_ven", d, "main.py", 2000)
    assert "vendored_helper" in sys.modules
    _runtime.unload_plugin("p.ven", 2000, "disabled")
    _runtime.purge_plugin("p.ven")
    assert not any(k.startswith("proleak_plugins.p_ven") for k in sys.modules)
    assert "vendored_helper" not in sys.modules
    assert not any(p.endswith("vendor") and "plug" in p for p in sys.path)
    assert "p.ven" in _runtime._unloaded


def test_on_unload_runs(bridge, tmp_path):
    d = write_plugin(tmp_path, "from proleak import log\n"
                               "def on_unload(reason):\n"
                               "    log.info('bye ' + reason)\n")
    _runtime.load_plugin("p.bye", "proleak_plugins.p_bye", d, "main.py", 2000)
    _runtime.unload_plugin("p.bye", 2000, "reload")
    _runtime.purge_plugin("p.bye")
    assert ("p.bye", "info", "bye reload") in bridge.logs


def test_slow_module_body_is_interrupted(bridge, tmp_path):
    d = write_plugin(tmp_path, "while True:\n    pass\n")
    with pytest.raises(PluginTimeout):
        _runtime.load_plugin("p.slow", "proleak_plugins.p_slow", d, "main.py", 50)
    _runtime.purge_plugin("p.slow")
    assert "proleak_plugins.p_slow" not in sys.modules


def test_double_load_is_refused(bridge, tmp_path):
    d = write_plugin(tmp_path, "")
    _runtime.load_plugin("p.dbl", "proleak_plugins.p_dbl", d, "main.py", 2000)
    with pytest.raises(RuntimeError):
        _runtime.load_plugin("p.dbl", "proleak_plugins.p_dbl", d, "main.py", 2000)
    _runtime.unload_plugin("p.dbl", 2000, "disabled")
    _runtime.purge_plugin("p.dbl")


def test_reload_sees_an_edit_made_within_the_same_second(bridge, tmp_path):
    d = write_plugin(tmp_path, "from proleak import log\ndef on_load(ctx):\n    log.info('v1')\n")
    _runtime.load_plugin("p.same", "proleak_plugins.p_same", d, "main.py", 2000)
    _runtime.unload_plugin("p.same", 2000, "disabled")
    _runtime.purge_plugin("p.same")
    (tmp_path / "plug" / "main.py").write_text("from proleak import log\ndef on_load(ctx):\n    log.info('v2')\n")
    _runtime.load_plugin("p.same", "proleak_plugins.p_same", d, "main.py", 2000)
    _runtime.unload_plugin("p.same", 2000, "disabled")
    _runtime.purge_plugin("p.same")
    assert ("p.same", "info", "v2") in bridge.logs
