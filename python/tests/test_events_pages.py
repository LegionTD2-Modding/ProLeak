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


EXAMPLES = gen.read_examples((_root / "catalog" / "event-examples.md").read_text())


def test_every_event_ends_with_its_example_folded():
    pages = gen.render(EVENTS, EXAMPLES)
    for e in EVENTS:
        page = next(p for p, _, _, keep in gen._GROUPS if keep(e))
        text = pages[page]
        entry = text[text.index(f"## {e['name']}\n"):]
        entry = entry[:entry.find("\n## ", 1) + 1 or len(entry)]
        assert entry.rstrip().endswith('    ```'), e["name"]
        assert '??? example "Example"\n\n    ```python\n' in entry, e["name"]
    built = pages["curated.md"]
    assert '    @on("chat.send", pre=True, channel="game")\n' in built


def test_every_game_event_has_an_example_and_every_example_a_game_event():
    curated = {e["name"] for e in EVENTS if e["origin"] == "curated"}
    assert set(EXAMPLES) == curated


def test_a_network_message_example_logs_its_first_fields_as_many_as_fit():
    e = {"name": "net.in.AckAckServerTimeMessage", "fields": [{"name": n} for n in ("currentTime", "rtt", "isReconnect", "x")]}
    assert gen.net_example(e).splitlines()[3:] == [
        '@on("net.in.AckAckServerTimeMessage")', "def ack_ack_server_time(ev):",
        '    log.info(f"{ev.currentTime=} {ev.rtt=} {ev.isReconnect=}")']
    wide = {"name": "net.out.LongMessage", "fields": [{"name": "a" * 30}, {"name": "b" * 30}]}
    assert gen.net_example(wide).splitlines()[-1] == f'    log.info(f"{{ev.{"a" * 30}=}}")'
    assert gen.net_example({"name": "net.out.PingMessage", "fields": []}).splitlines()[-1] == "    log.info(ev.name)"
    assert gen._snake("UIStateMessage") == "ui_state" and gen._snake("PassMessage") == "pass_message"
