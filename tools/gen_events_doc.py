#!/usr/bin/env python3
"""Writes docs/events/*.md from catalog/events.json and removes pages it no longer writes."""
import json
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent


def event(e):
    flags = ["cancellable" if e["cancellable"] else "not cancellable"]
    if e["edit_capability"] != "observe":
        flags.append(f"edits need `{e['edit_capability']}`")
    if e["cosmetic"]:
        flags.append("cosmetic (local servers only)")
    line = "; ".join(flags) + "."
    out = [f"### {e['name']}", "", e["doc"], "", line[0].upper() + line[1:], ""]
    if e["fields"]:
        out += ["| Field | Type | Editable | Notes |", "|---|---|---|---|"]
        for f in e["fields"]:
            notes = f["doc"]
            if f["cosmetic"]:
                notes += " Cosmetic."
            if f["enum"]:
                notes += " One of: " + ", ".join(f["enum"]) + "."
            out.append(f"| `{f['name']}` | {f['type']} | {'yes' if f['editable'] else 'no'} | {notes} |")
        out.append("")
    return out


def render(events):
    out = ["# Events", "",
           "Generated from [catalog/events.json](../catalog/events.json) by "
           "[tools/gen_events_doc.py](../tools/gen_events_doc.py). Curated events keep their names "
           "across game updates; `net.*` events follow the game's message classes.", ""]
    groups = (
        ("Curated events", [e for e in events if e["origin"] == "curated"]),
        ("Incoming network events", [e for e in events if e["name"].startswith("net.in.")]),
        ("Outgoing network events", [e for e in events if e["name"].startswith("net.out.")]),
    )
    for title, group in groups:
        out += [f"## {title}", ""]
        for e in group:
            out += event(e)
    return "\n".join(out).rstrip("\n") + "\n"


if __name__ == "__main__":
    events = json.loads((ROOT / "catalog" / "events.json").read_text())
    text = render(events)
    target = ROOT / "docs" / "events.md"
    if len(sys.argv) > 1 and sys.argv[1] == "--check":
        sys.exit(0 if target.exists() and target.read_text() == text else 1)
    target.write_text(text)
