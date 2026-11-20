#!/usr/bin/env python3
"""Writes python/proleak/_catalog.json, the events' names and fields the proleak package checks
plugins against, from catalog/events.json and catalog/server-events.json."""
import json
import pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
TARGET = ROOT / "python" / "proleak" / "_catalog.json"


def compact(events):
    """{name: {"post_only": bool, "fields": {field: [type, refers, enum]}}} for a catalog's events."""
    return {e["name"]: {"post_only": e["post_only"],
                        "fields": {f["name"]: [f["type"], f["refers"], f["enum"]] for f in e["fields"]}}
            for e in events}


def render():
    client = json.loads((ROOT / "catalog" / "events.json").read_text())
    server = json.loads((ROOT / "catalog" / "server-events.json").read_text())
    return json.dumps({"client": compact(client), "server": compact(server)}, separators=(",", ":")) + "\n"


if __name__ == "__main__":
    TARGET.write_text(render())
    print(f"gen_python_catalog: {TARGET.relative_to(ROOT)}")
