#!/usr/bin/env python3
"""Writes docs/events/*.md from catalog/events.json and removes pages it no longer writes."""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent

# What a handler gets for a field that names something (FieldSpec.Refers).
_REFERS = {
    "player": "Handed as a `world.Player`.",
    "unit": "Handed as a `world.Unit`.",
    "team": "Handed as a `world.Team`.",
    "spell": "Handed as a `data.SpellInfo`.",
    "mastermind": "Handed as a `data.MastermindInfo`.",
    "unit_type": "`ev.info` gives its `data.UnitInfo`.",
    "wave": "`ev.info` gives its `data.WaveInfo`.",
}


# What a handler gets for each field type of the catalog, as Python names it.
_TYPES = {"integer": "int", "string": "str", "list": "list", "bool": "bool", "enum": "str", "float": "float",
          "object": "dict"}
# A field that names something arrives as that object (a list of them for a list field).
_HANDED = {"player": "[`Player`][proleak.world.Player]", "unit": "[`Unit`][proleak.world.Unit]",
           "team": "[`Team`][proleak.world.Team]", "spell": "[`SpellInfo`][proleak.data.SpellInfo]",
           "mastermind": "[`MastermindInfo`][proleak.data.MastermindInfo]"}
# A game name in the catalog's prose: a message class, a .NET type before "field of", a snake_case id.
_GAME_NAME = re.compile(r"\b(?:[A-Z]\w*Messages?\b|[A-Z][\w.]*(?:\[\])?(?= field of )|[a-z]+(?:_[a-z0-9]+)+\b)")


def code_names(text):
    """The catalog's prose with each game name in backticks; what is already code stays as it is."""
    parts = text.split("`")
    for i in range(0, len(parts), 2):
        parts[i] = _GAME_NAME.sub(lambda m: f"`{m.group(0)}`", parts[i])
    return "`".join(parts)


def type_of(field):
    """The type a handler gets for a field, as code."""
    handed = _HANDED.get(field.get("refers") or "")
    if handed:
        return f"`list` of {handed}" if field["type"] == "list" else handed
    return f"`{_TYPES[field['type']]}`"


def event(e):
    if e.get("post_only"):
        flags = ["raised after the game acts only (no `pre=True`)"]
    else:
        flags = ["before and after the game acts (`pre=True` for before)"]
    if e["cancellable"]:
        flags.append("cancellable" if e["cancel_capability"] == "observe" else f"cancelling needs `{e['cancel_capability']}`")
    else:
        flags.append("not cancellable")
    if e["edit_capability"] != "observe" and any(f["editable"] for f in e["fields"]):
        flags.append(f"edits need `{e['edit_capability']}`")
    if e["cosmetic"]:
        flags.append("cosmetic (local servers only)")
    line = "; ".join(flags) + "."
    out = [f"## {e['name']}", "", code_names(e["doc"]), "", line[0].upper() + line[1:], ""]
    if e["fields"]:
        out += ["| Field | Type | Editable | Notes |", "|---|---|---|---|"]
        for f in e["fields"]:
            notes = code_names(f["doc"])
            if f["cosmetic"]:
                notes += " Cosmetic."
            if f["enum"]:
                notes += " One of: " + ", ".join(f"`{v}`" for v in f["enum"]) + "."
            if f.get("refers") and f["refers"] not in _HANDED:
                notes += " " + _REFERS[f["refers"]]
            out.append(f"| `{f['name']}` | {type_of(f)} | {'yes' if f['editable'] else 'no'} | {notes} |")
        out.append("")
    return out



# Each page's icon in the navigation, from the theme's Material Design icons.
_ICONS = {"index.md": "material/lightning-bolt-outline", "curated.md": "material/lightning-bolt",
          "net-in.md": "material/download-network", "net-out.md": "material/upload-network"}


def _front(name):
    return f"---\nicon: {_ICONS[name]}\n---\n\n"


_GROUPS = (
    ("curated.md", "Game events", "Game events keep their names and fields across game updates.",
     lambda e: e["origin"] == "curated"),
    ("net-in.md", "Incoming network messages",
     "One event per message the server sends; names follow the game's message classes.",
     lambda e: e["name"].startswith("net.in.")),
    ("net-out.md", "Outgoing network messages",
     "One event per message the client sends; names follow the game's message classes.",
     lambda e: e["name"].startswith("net.out.")),
)


def render(events):
    pages = {}
    index = ["# Events", "",
             "Each event lists its phases (before and after the game acts, or after only), whether "
             "it can be cancelled and what that needs, and its fields.", ""]
    for name, title, about, keep in _GROUPS:
        group = [e for e in events if keep(e)]
        index.append(f"- [{title}]({name}): {len(group)} events. {about}")
        out = [f"# {title}", "", about, ""]
        for e in group:
            out += event(e)
        pages[name] = _front(name) + "\n".join(out).rstrip("\n") + "\n"
    pages["index.md"] = _front("index.md") + "\n".join(index) + "\n"
    return pages


if __name__ == "__main__":
    events = json.loads((ROOT / "catalog" / "events.json").read_text())
    pages = render(events)
    target = ROOT / "docs" / "events"
    if len(sys.argv) > 1 and sys.argv[1] == "--check":
        stale = [n for n, t in pages.items() if not (target / n).exists() or (target / n).read_text() != t]
        extra = sorted(p.name for p in target.glob("*.md") if p.name not in pages) if target.exists() else []
        sys.exit(1 if stale or extra or (ROOT / "docs" / "events.md").exists() else 0)
    target.mkdir(exist_ok=True)
    for name, text in pages.items():
        (target / name).write_text(text)
    (ROOT / "docs" / "events.md").unlink(missing_ok=True)
