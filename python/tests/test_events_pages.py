import importlib.util
import json
import pathlib
import re

_root = pathlib.Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("gen_events_doc", _root / "tools" / "gen_events_doc.py")
gen = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(gen)
EVENTS = json.loads((_root / "catalog" / "events.json").read_text())
EXAMPLES = gen.read_examples((_root / "catalog" / "event-examples.md").read_text())


def _entry(page, name):
    """An event's entry on the page, from its block's opening to its close."""
    start = page.rindex('<div class="api-block', 0, page.index(f"### `{name}` "))
    return page[start:page.index("</div>", start) + len("</div>")]


def test_the_page_lists_the_game_events_and_no_network_message():
    page = gen.render(EVENTS, EXAMPLES)
    shown = [e["name"] for e in EVENTS if e["origin"] == "curated"]
    assert re.findall(r"^### `([^`]+)` ", page, re.M) == shown
    assert "net.in." not in page and "net.out." not in page
    assert "| <code><a href=\"#unit-built\"><b>unit.built</b></a></code> |" in page


def test_each_entry_is_an_api_block_titled_by_the_event_with_its_tags():
    page = gen.render(EVENTS, EXAMPLES)
    heading = _entry(page, "chat.received").split("\n")[2]
    assert heading.startswith("### `chat.received` ")
    assert re.findall(r'class="api-tag"[^>]*>([^<]+)<', heading) == ["Pre", "Post", "Cancellable"]
    assert heading.endswith('{ #chat-received .api-entry data-toc-label="chat.received" }')
    assert "data-kind" not in heading


def test_the_tags_follow_the_phases_and_the_capabilities():
    plain = {"post_only": False, "cancellable": False, "cancel_capability": "observe", "edit_capability": "observe",
             "cosmetic": False, "fields": []}
    assert gen.tags(plain) == ["Pre", "Post"]
    assert gen.tags(dict(plain, post_only=True)) == ["Post"]
    assert gen.tags(dict(plain, cancellable=True)) == ["Pre", "Post", "Cancellable"]
    assert gen.tags(dict(plain, cancellable=True, cancel_capability="actions")) == ["Pre", "Post", "Cancellable*"]
    edited = dict(plain, fields=[{"editable": True}], edit_capability="actions", cosmetic=True)
    assert gen.tags(edited) == ["Pre", "Post", "Cosmetic"]


def test_each_tag_says_what_it_means_on_hover_and_the_page_has_no_tag_table():
    page = gen.render(EVENTS, EXAMPLES)
    for tag, meaning in gen.TAGS.items():
        assert f'<span class="api-tag" title="{meaning}">{tag}</span>' == gen._tag(tag)
        assert "`" not in meaning and '"' not in meaning
    assert "| Tag |" not in page


def test_cancelling_a_player_request_needs_no_capability():
    using = next(e for e in EVENTS if e["name"] == "ability.using")
    assert "Cancellable" in gen.tags(using)
    assert all(e["cancel_capability"] == "observe" for e in gen.game_events(EVENTS))


def test_a_read_only_field_carries_the_api_reference_lock():
    page = gen.render(EVENTS, EXAMPLES)
    chat = _entry(page, "chat.send")
    assert "| <code><b>text</b></code> | `str` |" in chat
    assert '| <code><b>channel</b></code> :material-lock-outline:{ .pl-read-only title="Read only" } |' in chat
    base = {"edit_capability": "observe", "cosmetic": False}
    field = {"editable": True, "cosmetic": False}
    assert gen.lock(base, field) == ""
    assert "local games only" in gen.lock(dict(base, edit_capability="actions"), field)
    assert "local games only" in gen.lock(base, dict(field, cosmetic=True))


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


def test_every_event_ends_with_its_example_folded():
    page = gen.render(EVENTS, EXAMPLES)
    for e in gen.game_events(EVENTS):
        entry = _entry(page, e["name"])
        assert entry.endswith('    ```\n\n</div>'), e["name"]
        assert '??? example "Example"\n\n    ```python\n' in entry, e["name"]
    assert '    @on("chat.send", pre=True, channel="game")\n' in page


def test_every_game_event_has_an_example_and_every_example_a_game_event():
    assert set(EXAMPLES) == {e["name"] for e in gen.game_events(EVENTS)}
