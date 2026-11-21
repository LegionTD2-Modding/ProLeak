"""The events ProLeak was built with, their fields and what each field holds, read from
_catalog.json (tools/gen_python_catalog.py writes it). Checks event filters at registration and
plugin source in proleak.check."""
from __future__ import annotations

import json
import math
import os

_data = None

# What a filter value may be for each field type: the Python types that can compare equal to the
# field's value once ProLeak hands it to the handler.
_NUMBERS = (int, float)
# How a refusal names what a field holds.
_KINDS = {"integer": "a whole number", "float": "a number", "string": "text", "enum": "text", "bool": "True or False",
          "player": "a player or a slot", "unit": "a unit or an id", "team": "a team"}


def _load():
    global _data
    if _data is None:
        with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "_catalog.json"), encoding="utf-8") as f:
            _data = json.load(f)
    return _data


def event(name, server=False):
    """{"post_only": bool, "fields": {name: [type, refers, enum]}} for an event, or None."""
    return _load()["server" if server else "client"].get(name)


def names(server=False):
    """Every event's name, client or server."""
    return sorted(_load()["server" if server else "client"])


# The field `mine=True` reads: who sent it, else whose it is.
_MINE = ("sender", "player", "owner")


def mine_field(spec):
    """The field an event's `mine` filter reads, or None when it names no player."""
    return next((f for f in _MINE if f in spec["fields"] and spec["fields"][f][1] == "player"), None)


def _fits(kind, refers, enum, value):
    """Whether a filter value can ever equal the field's value as a handler gets it."""
    if refers in ("player", "unit", "team"):
        return value is None or isinstance(value, int) or hasattr(value, "__index__")
    if refers in ("json", "model"):
        return True
    if kind == "bool":
        return isinstance(value, bool)
    if kind == "integer":
        return isinstance(value, int) and not isinstance(value, bool)
    if kind == "float":
        return isinstance(value, _NUMBERS) and not isinstance(value, bool) and math.isfinite(value)
    if kind in ("string", "enum"):
        return isinstance(value, str) and (not enum or value in enum)
    return False


def refused(name, filters, server=False):
    """Why filtering event `name` on `filters` ({field: value}) can never work, or None when it
    can: an unknown event, a field it does not have, or a value no dispatch can hold."""
    spec = event(name, server)
    if spec is None:
        return f"there is no {'server ' if server else ''}event {name!r}"
    for field, value in filters.items():
        if field == "mine":
            if server:
                return "mine: a server event has no me; filter on a slot (player=1)"
            if mine_field(spec) is None:
                return f"mine: {name} names no player (mine reads sender, player or owner)"
            if not isinstance(value, bool):
                return f"mine is True or False, never {value!r}"
            continue
        if field not in spec["fields"]:
            known = ", ".join(spec["fields"]) or "none"
            return f"{name} has no field {field!r} (its fields: {known})"
        kind, refers, enum = spec["fields"][field]
        if not _fits(kind, refers, enum, value):
            wanted = f"one of {', '.join(map(repr, enum))}" if enum else _KINDS.get(refers or kind, kind)
            return f"{name}.{field} is {wanted}, never {value!r}"
    return None
