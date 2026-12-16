import importlib.util
import pathlib
import re

import proleak

_root = pathlib.Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("gen_api_pages", _root / "tools" / "gen_api_pages.py")
gen = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(gen)


def test_every_public_module_has_a_page():
    modules = [n for n in proleak.__all__ if n not in ("on", "off")] + list(gen.BY_NAME)
    assert sorted(gen.pages()) == sorted(["index.md", "events.md"] + [f"{n}.md" for n in modules])
    assert "modes" in gen.BY_NAME


def test_the_index_lists_each_module_and_documents_on_and_off():
    index = gen.pages()["index.md"]
    assert "| [World](world.md) | `proleak.world` |" in index
    assert "::: proleak._api.on" in index and "::: proleak._api.off" in index
    assert "| [Game events](events.md) | `proleak.on` |" in index


def test_the_game_events_page_sits_among_the_api_pages():
    page = gen.pages()["events.md"]
    assert page.startswith("---\nicon: material/lightning-bolt\n---\n\n# Game events\n")
    assert '<div class="api-block api-event" markdown="1">' in page


def test_a_module_summary_is_its_whole_first_paragraph():
    row = next(line for line in gen.pages()["index.md"].splitlines() if "(settings.md)" in line)
    assert row.endswith("editable from the plugin's Settings form in the Mods menu. |")


def test_each_page_is_titled_as_the_navigation_names_it():
    nav = (_root / "mkdocs.yml").read_text().split("nav:", 1)[1]
    for name, title in gen.TITLES.items():
        assert f"- {title}: api/{name}.md" in nav, name
        assert f"\n---\n\n# {title}\n" in gen.pages()[f"{name}.md"], name


def test_each_page_has_an_icon_in_the_navigation():
    for name, text in gen.pages().items():
        assert text.startswith(f"---\nicon: {gen.ICONS[name[:-3]]}\n---\n"), name


def test_the_pages_are_listed_in_the_order_of_their_titles():
    nav = (_root / "mkdocs.yml").read_text().split("nav:", 1)[1]
    listed = re.findall(r"^ +- ([^:\n]+): api/[a-z]+\.md$", nav, re.M)
    assert listed == sorted(gen.TITLES.values(), key=str.lower)
    index = re.findall(r"^\| \[([^\]]+)\]\([a-z]+\.md\)", gen.pages()["index.md"], re.M)
    assert index == listed
