import os
import sqlite3

import pytest

from proleak import _runtime, store


@pytest.fixture
def data(bridge, tmp_path, monkeypatch):
    def data_dir(owner):
        path = tmp_path / owner
        path.mkdir(exist_ok=True)
        return str(path)
    monkeypatch.setattr(bridge, "DataDir", data_dir)
    yield tmp_path
    for owner in ("p.a", "p.b"):
        store._close(owner)


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def test_a_value_is_kept_and_read_back(data):
    views = as_plugin("p.a", lambda: store.table("views"))
    views.set("crab_unit_id", (1.5, 2.0, -3.25))
    views.set("nested", {"lanes": ["left", "right"], "on": True, "n": None})
    assert views.get("crab_unit_id") == [1.5, 2.0, -3.25]
    assert views.get("nested") == {"lanes": ["left", "right"], "on": True, "n": None}
    assert views.get("missing", "fallback") == "fallback"
    assert ("crab_unit_id" in views, "missing" in views, len(views)) == (True, False, 2)
    assert views.keys() == ["crab_unit_id", "nested"] == list(views)


def test_values_last_across_sessions(data):
    as_plugin("p.a", lambda: store.table("views")).set("k", 7)
    store._close("p.a")                       # the plugin unloads, or the game closes
    assert as_plugin("p.a", lambda: store.table("views")).get("k") == 7
    assert os.path.isfile(data / "p.a" / "store.sqlite")


def test_each_plugin_and_each_table_is_its_own(data):
    as_plugin("p.a", lambda: store.table("views")).set("k", 1)
    as_plugin("p.a", lambda: store.table("other")).set("k", 2)
    as_plugin("p.b", lambda: store.table("views")).set("k", 3)
    assert as_plugin("p.a", lambda: store.table("views")).get("k") == 1
    assert as_plugin("p.a", lambda: store.table("other")).get("k") == 2
    assert as_plugin("p.b", lambda: store.table("views")).get("k") == 3


def test_delete_and_clear_forget(data):
    t = as_plugin("p.a", lambda: store.table("t"))
    t.set("a", 1)
    t.set("b", 2)
    assert t.delete("a") is True
    assert t.delete("a") is False
    assert t.items() == [("b", 2)]
    t.clear()
    assert len(t) == 0


def test_what_is_not_json_or_too_large_is_refused(data):
    t = as_plugin("p.a", lambda: store.table("t"))
    with pytest.raises(ValueError):
        t.set("k", object())
    with pytest.raises(ValueError):
        t.set("k", float("nan"))
    with pytest.raises(ValueError):
        t.set("k", "x" * (store.MOST_VALUE + 1))
    with pytest.raises(TypeError):
        t.set(3, "keys are strings")
    with pytest.raises(ValueError):
        t.set("k" * (store.MOST_KEY + 1), 1)
    assert len(t) == 0


@pytest.mark.parametrize("name", ["", "Views", "a b", "a" * 65, "../x"])
def test_a_table_name_is_plain(data, name):
    with pytest.raises(ValueError):
        as_plugin("p.a", lambda: store.table(name))


def test_a_damaged_file_is_set_aside_and_the_store_starts_empty(data):
    folder = data / "p.a"
    folder.mkdir()
    (folder / "store.sqlite").write_bytes(b"not a database" * 100)
    t = as_plugin("p.a", lambda: store.table("t"))
    assert t.get("k") is None
    t.set("k", 1)
    assert (folder / "store.sqlite.damaged").read_bytes().startswith(b"not a database")
    assert sqlite3.connect(folder / "store.sqlite").execute("SELECT COUNT(*) FROM entries").fetchone()[0] == 1


def test_only_a_plugin_has_a_store(data):
    with pytest.raises(RuntimeError):
        store.table("t")
