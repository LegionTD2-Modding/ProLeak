"""Values a plugin keeps between sessions that are not settings: what it learned or the player
chose while playing, such as a camera position per unit type.

A plugin opens named tables with [table][proleak.store.table]. Each holds keys (strings) and
JSON values (numbers, strings, booleans, None, lists and dicts of them). A tuple comes back as a
list. ProLeak keeps the tables in one SQLite file per plugin, `ProLeak/data/<id>/store.sqlite`,
and writes each change as it is made, so nothing is lost when the game closes.

Settings are for what the player sets in the Mods menu, and the store is for everything else.
"""
from __future__ import annotations

import json
import os
import re
import sqlite3
import threading
from collections.abc import Iterator

from . import _runtime

#: Longest key, in characters.
MOST_KEY = 256
#: Largest value, in bytes of JSON.
MOST_VALUE = 1024 * 1024

_NAME = re.compile(r"^[a-z0-9_]{1,64}$")
_FILE = "store.sqlite"
_lock = threading.RLock()
_open = {}              # plugin id -> sqlite3.Connection


def _connection(owner):
    with _lock:
        db = _open.get(owner)
        if db is not None:
            return db
        path = os.path.join(str(_runtime.bridge().DataDir(owner)), _FILE)
        try:
            db = _connect(path)
        except sqlite3.DatabaseError:
            # A damaged file is kept aside, and the plugin starts again from an empty store.
            os.replace(path, path + ".damaged")
            db = _connect(path)
        _open[owner] = db
        return db


def _connect(path):
    db = sqlite3.connect(path, isolation_level=None, check_same_thread=False)
    try:
        db.execute("CREATE TABLE IF NOT EXISTS entries (tbl TEXT NOT NULL, key TEXT NOT NULL, value TEXT NOT NULL, "
                   "PRIMARY KEY (tbl, key))")
    except sqlite3.DatabaseError:
        db.close()
        raise
    return db


def _close(owner):
    """The plugin was unloaded: its file is let go."""
    with _lock:
        db = _open.pop(owner, None)
        if db is not None:
            db.close()


class Table:
    """One table of a plugin's store, from [table][proleak.store.table].

    Example:
        from proleak import store

        seen = store.table("seen")
        seen.set("wave_10", {"leaked": 3, "lanes": ["left"]})
        if "wave_10" in seen:
            leaked = seen.get("wave_10")["leaked"]
    """

    def __init__(self, owner, name):
        self._owner = owner
        self.name = name

    def _run(self, sql, args=()):
        with _lock:
            return _connection(self._owner).execute(sql, args).fetchall()

    def get(self, key: str, default: object = None) -> object:
        """The value saved under `key`, or `default` when there is none.

        Args:
            key: The key the value was saved under.
            default: Returned when nothing is saved under `key`.
        """
        rows = self._run("SELECT value FROM entries WHERE tbl = ? AND key = ?", (self.name, _key(key)))
        return json.loads(rows[0][0]) if rows else default

    def set(self, key: str, value: object) -> None:
        """Save `value` under `key`, in place of what was there. Raises `ValueError` when the value
        is not JSON or is larger than `MOST_VALUE`.

        Args:
            key: A string of at most `MOST_KEY` characters.
            value: A number, string, boolean, None, or a list or dict of them.
        """
        try:
            text = json.dumps(value, allow_nan=False, separators=(",", ":"))
        except (TypeError, ValueError) as e:
            raise ValueError(f"store values are JSON: {e}") from None
        if len(text.encode("utf-8")) > MOST_VALUE:
            raise ValueError(f"store values are at most {MOST_VALUE} bytes of JSON")
        self._run("INSERT OR REPLACE INTO entries (tbl, key, value) VALUES (?, ?, ?)", (self.name, _key(key), text))

    def delete(self, key: str) -> bool:
        """Forget `key`. True when something was saved under it.

        Args:
            key: The key to forget.
        """
        with _lock:
            cursor = _connection(self._owner).execute("DELETE FROM entries WHERE tbl = ? AND key = ?", (self.name, _key(key)))
            return cursor.rowcount > 0

    def keys(self) -> list[str]:
        """Every key of the table, sorted."""
        return [r[0] for r in self._run("SELECT key FROM entries WHERE tbl = ? ORDER BY key", (self.name,))]

    def items(self) -> list[tuple[str, object]]:
        """Every key and its value, sorted by key."""
        return [(k, json.loads(v)) for k, v in self._run("SELECT key, value FROM entries WHERE tbl = ? ORDER BY key", (self.name,))]

    def clear(self) -> None:
        """Forget every key of the table."""
        self._run("DELETE FROM entries WHERE tbl = ?", (self.name,))

    def __contains__(self, key: object) -> bool:
        return isinstance(key, str) and bool(self._run("SELECT 1 FROM entries WHERE tbl = ? AND key = ?", (self.name, _key(key))))

    def __len__(self) -> int:
        return self._run("SELECT COUNT(*) FROM entries WHERE tbl = ?", (self.name,))[0][0]

    def __iter__(self) -> Iterator[str]:
        return iter(self.keys())


def table(name: str) -> Table:
    """The calling plugin's table `name`, made empty the first time it is used.

    Args:
        name: Lowercase letters, digits and `_`, at most 64 characters. Each plugin has its own
            tables: two plugins using the same name do not share one.

    Example:
        from proleak import store

        views = store.table("views")

        def remember(unit, view):
            # Kept until the player resets it, across games and sessions.
            views.set(unit.type, list(view.offset))

        def offset_for(unit):
            return tuple(views.get(unit.type, (0.0, 0.0, 0.0)))
    """
    if not isinstance(name, str) or not _NAME.match(name):
        raise ValueError("a store table's name is 1 to 64 lowercase letters, digits or _")
    return Table(_runtime.owner_of(), name)


def _key(key):
    if not isinstance(key, str):
        raise TypeError("store keys are strings")
    if len(key) > MOST_KEY:
        raise ValueError(f"store keys are at most {MOST_KEY} characters")
    return key
