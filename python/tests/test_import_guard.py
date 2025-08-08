import importlib
import sys
import types

import pytest

from proleak import _runtime


@pytest.fixture
def fake_clr(monkeypatch):
    # Stand-ins for pythonnet's modules so the guard has something to refuse.
    monkeypatch.setitem(sys.modules, "clr", types.ModuleType("clr"))
    monkeypatch.setitem(sys.modules, "System", types.ModuleType("System"))


def _plugin_globals():
    return {"__name__": "proleak_plugins.p_a.main", "__package__": "proleak_plugins.p_a"}


def test_plugin_cannot_import_clr(fake_clr):
    with pytest.raises(ImportError, match="proleak.advanced"):
        exec("import clr", _plugin_globals())
    with pytest.raises(ImportError):
        exec("from System import IO", _plugin_globals())
    with pytest.raises(ImportError):
        exec("import importlib; importlib.import_module('clr')", _plugin_globals())


def test_plugin_can_import_ordinary_modules(fake_clr):
    g = _plugin_globals()
    exec("import json, collections.abc", g)
    assert g["json"].dumps([1]) == "[1]"


def test_core_code_can_still_import_clr(fake_clr):
    assert importlib.import_module("clr") is sys.modules["clr"]
    exec("import clr", {"__name__": "proleak.advanced"})
