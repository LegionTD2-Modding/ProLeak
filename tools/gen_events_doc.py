#!/usr/bin/env python3
"""Writes docs/events/*.md from catalog/events.json and removes pages it no longer writes.

Each event ends with its example, folded: a game event's from catalog/event-examples.md, a network
message's written from its fields.
"""
import json
import keyword
import pathlib
import re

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
           "mastermind": "[`MastermindInfo`][proleak.data.MastermindInfo]", "json": "decoded JSON",
           "model": "[`Doodad`][proleak.assets.Doodad]"}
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


# An example in catalog/event-examples.md: the event's heading, then its Python block.
_EXAMPLE = re.compile(r"^## (\S+)\n\n```python\n(.*?)^```$", re.M | re.S)
# The widest line of an example, as the API reference's examples keep it.
EXAMPLE_WIDTH = 76


def read_examples(text):
    """{event name: code} from the examples file's text."""
    return {m.group(1): m.group(2).rstrip("\n") for m in _EXAMPLE.finditer(text)}


def _snake(name):
    """A message class's name as a handler's name: AckServerTimeMessage gives ack_server_time."""
    base = name[:-len("Message")] if name.endswith("Message") and name != "Message" else name
    snake = re.sub(r"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", "_", base).lower()
    return snake + "_message" if keyword.iskeyword(snake) else snake


def net_example(e):
    """A network message's example: a handler logging its first fields, as many as fit."""
    head = ["from proleak import log, on", "", "", f'@on("{e["name"]}")',
            f"def {_snake(e['name'].split('.', 2)[2])}(ev):"]
    names = [f["name"] for f in e["fields"]]
    for count in range(min(3, len(names)), 0, -1):
        line = '    log.info(f"' + " ".join(f"{{ev.{n}=}}" for n in names[:count]) + '")'
        if len(line) <= EXAMPLE_WIDTH:
            return "\n".join(head + [line])
    return "\n".join(head + ["    log.info(ev.fields())" if names else "    log.info(ev.name)"])


def folded(code):
    """An example folded under its event, as the API reference folds one under its entry."""
    lines = ["```python"] + code.split("\n") + ["```"]
    return ['??? example "Example"', ""] + ["    " + line if line else "" for line in lines] + [""]


def event(e, examples=None):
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
    code = (examples or {}).get(e["name"]) if e["origin"] == "curated" else net_example(e)
    if code:
        out += folded(code)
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


def render(events, examples=None):
    pages = {}
    index = ["# Events", "",
             "Each event lists its phases (before and after the game acts, or after only), whether "
             "it can be cancelled and what that needs, its fields and an example.", ""]
    for name, title, about, keep in _GROUPS:
        group = [e for e in events if keep(e)]
        index.append(f"- [{title}]({name}): {len(group)} events. {about}")
        out = [f"# {title}", "", about, ""]
        for e in group:
            out += event(e, examples)
        pages[name] = _front(name) + "\n".join(out).rstrip("\n") + "\n"
    pages["index.md"] = _front("index.md") + "\n".join(index) + "\n"
    return pages


if __name__ == "__main__":
    events = json.loads((ROOT / "catalog" / "events.json").read_text())
    pages = render(events, read_examples((ROOT / "catalog" / "event-examples.md").read_text()))
    target = ROOT / "docs" / "events"
    target.mkdir(exist_ok=True)
    for path in target.glob("*.md"):
        if path.name not in pages:
            path.unlink()
    for name, text in pages.items():
        (target / name).write_text(text)
