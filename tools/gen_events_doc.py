"""Renders the Game events page of the API reference from catalog/events.json.

Each game event is an entry in the API reference's format: a block with the event's name as its
heading and its tags beside it (each says what it means on hover), its text, a table of its fields
(a lock marks each one a handler only reads) and its example (from catalog/event-examples.md),
folded. tools/gen_api_pages.py writes the page.
"""
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent

SUMMARY = "Each game event a plugin can handle with `on`: its phases, its fields and an example."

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


def folded(code):
    """An example folded under its event, as the API reference folds one under its entry."""
    lines = ["```python"] + code.split("\n") + ["```"]
    return ['??? example "Example"', ""] + ["    " + line if line else "" for line in lines] + [""]


# Each tag an event can carry, in the order they show, with what it says on hover. A tag ending
# in "*" needs a capability the plain tag does not.
TAGS = {
    "Pre": "A handler subscribed with pre=True runs before the game acts.",
    "Post": "A handler subscribed without pre=True runs after the game acts and sees the final values.",
    "Cancellable": "A pre handler can cancel it, in every game.",
    "Cancellable*": "Cancelling needs the actions capability: local games only.",
    "Cosmetic": "Editing or cancelling it needs local games: it changes cosmetics.",
}


def tags(e):
    """The tags of an event, in the order of TAGS."""
    found = ["Post"] if e.get("post_only") else ["Pre", "Post"]
    if e["cancellable"]:
        found.append("Cancellable" if e["cancel_capability"] == "observe" else "Cancellable*")
    if e["cosmetic"]:
        found.append("Cosmetic")
    return found


def anchor(e):
    """The id of an event's entry: its name with dots as dashes."""
    return e["name"].replace(".", "-")


def _tag(name):
    return f'<span class="api-tag" title="{TAGS[name]}">{name}</span>'


# A sentence ends at a stop before the next sentence or the end, as the API reference reads one.
_SENTENCE = re.compile(r"^(.+?[.!?])(?=\s+[A-Z`\"(\[]|\s*$)", re.S)


def summary(e):
    """The first sentence of an event's text: what the list of events shows."""
    found = _SENTENCE.match(e["doc"].strip())
    return code_names(found.group(1) if found else e["doc"].strip())


# A lock after a field a handler only reads, as the API reference marks a read-only value, and
# after one only local games let it edit.
_LOCK = ' :material-lock-outline:{ .pl-read-only title="Read only" }'
_LOCAL_LOCK = ' :material-lock-outline:{ .pl-read-only title="Editable in local games only" }'


def lock(e, f):
    """The lock after a field: none when a pre handler can edit it in every game."""
    if not f["editable"]:
        return _LOCK
    return _LOCAL_LOCK if e["edit_capability"] != "observe" or e["cosmetic"] or f["cosmetic"] else ""


def _cell(text):
    return text.replace("|", "\\|").replace("\n", " ")


def entry(e, examples=None):
    """One event's entry: its heading and tags, its text, its fields, then its example."""
    marks = " ".join(_tag(t) for t in tags(e))
    out = ['<div class="api-block api-event" markdown="1">', "",
           f'### `{e["name"]}` {marks} {{ #{anchor(e)} .api-entry data-toc-label="{e["name"]}" }}', "",
           code_names(e["doc"]), ""]
    if e["fields"]:
        out += ["| Field | Type | Description |", "|---|---|---|"]
        for f in e["fields"]:
            notes = code_names(f["doc"])
            if f["cosmetic"]:
                notes += " Cosmetic."
            if f["enum"]:
                notes += " One of: " + ", ".join(f"`{v}`" for v in f["enum"]) + "."
            if f.get("refers") and f["refers"] not in _HANDED:
                notes += " " + _REFERS[f["refers"]]
            out.append(f"| <code><b>{f['name']}</b></code>{lock(e, f)} | {type_of(f)} | {_cell(notes)} |")
        out.append("")
    code = (examples or {}).get(e["name"])
    if code:
        out += folded(code)
    return out + ["</div>", ""]


def game_events(events):
    """The catalog's game events: the ones it keeps across game updates."""
    return [e for e in events if e["origin"] == "curated"]


def render(events, examples=None):
    """The page's body below its title: what it lists, the list of events, then each event's
    entry."""
    shown = game_events(events)
    out = [SUMMARY.replace("`on`", "[`on`][proleak.on]") + " Game events keep their names and fields "
           "across game updates.", "",
           "| Event | Description |", "|---|---|"]
    out += [f'| <code><a href="#{anchor(e)}"><b>{e["name"]}</b></a></code> | {_cell(summary(e))} |' for e in shown]
    out += ["", "## Events", ""]
    for e in shown:
        out += entry(e, examples)
    return "\n".join(out).rstrip("\n") + "\n"


def page_body():
    """The page's body from the catalog and its examples."""
    events = json.loads((ROOT / "catalog" / "events.json").read_text())
    return render(events, read_examples((ROOT / "catalog" / "event-examples.md").read_text()))
