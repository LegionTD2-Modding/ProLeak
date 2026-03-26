import importlib.util
import json
import pathlib

_root = pathlib.Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("gen_events_doc", _root / "tools" / "gen_events_doc.py")
gen = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(gen)
EVENTS = json.loads((_root / "catalog" / "events.json").read_text())


def test_the_events_split_into_an_overview_and_three_pages():
    pages = gen.render(EVENTS)
    assert sorted(pages) == ["curated.md", "index.md", "net-in.md", "net-out.md"]
    assert "## unit.built" in pages["curated.md"] and "## unit.built" not in pages["net-in.md"]
    assert all(e["name"] not in pages["curated.md"] for e in EVENTS if e["name"].startswith("net.out."))
    for page in ("curated.md", "net-in.md", "net-out.md"):
        assert f"({page})" in pages["index.md"]


def test_the_committed_pages_are_current():
    for name, text in gen.render(EVENTS).items():
        assert (_root / "docs" / "events" / name).read_text() == text, name
    assert not (_root / "docs" / "events.md").exists()


def test_game_names_in_the_catalogs_prose_are_code():
    assert gen.code_names("String[] field of AuthenticateSessionTicketMessage.") == (
        "`String[]` field of `AuthenticateSessionTicketMessage`.")
    assert gen.code_names("for example search_for_treasure") == "for example `search_for_treasure`"
    assert gen.code_names("Handed as a `world.Unit`, the unit") == "Handed as a `world.Unit`, the unit"


def test_a_field_shows_the_type_a_handler_gets():
    assert gen.type_of({"type": "integer"}) == "`int`"
    assert gen.type_of({"type": "object"}) == "`dict`"
    assert gen.type_of({"type": "integer", "refers": "player"}) == "[`Player`][proleak.world.Player]"
    assert gen.type_of({"type": "list", "refers": "unit"}) == "`list` of [`Unit`][proleak.world.Unit]"
    assert gen.type_of({"type": "string", "refers": "unit_type"}) == "`str`"
