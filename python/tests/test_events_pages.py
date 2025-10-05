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
    assert "## tower.built" in pages["curated.md"] and "## tower.built" not in pages["net-in.md"]
    assert all(e["name"] not in pages["curated.md"] for e in EVENTS if e["name"].startswith("net.out."))
    for page in ("curated.md", "net-in.md", "net-out.md"):
        assert f"({page})" in pages["index.md"]


def test_the_committed_pages_are_current():
    for name, text in gen.render(EVENTS).items():
        assert (_root / "docs" / "events" / name).read_text() == text, name
    assert not (_root / "docs" / "events.md").exists()
