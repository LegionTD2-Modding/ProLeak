import pathlib
import sys

import pytest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent.parent))
import wiki  # noqa: E402

NAMES = {"README.md": "Home", "install.md": "Installing", "api/index.md": "API", "api/game.md": "API-game"}


def test_every_navigation_page_gets_one_wiki_page_and_readme_is_home():
    names = wiki.pages()
    assert names["README.md"] == "Home"
    assert names["game-logic.md"] == "Game-logic"
    assert names["events/net-in.md"] == "Events-Incoming-network"
    assert len(set(names.values())) == len(names)


def test_page_names_drop_the_top_sections_and_keep_sub_sections():
    assert wiki.page_name(("Reference", "API"), "game", "api/game.md") == "API-game"
    assert wiki.page_name(("Reference", "API"), "", "api/index.md") == "API"
    assert wiki.page_name(("Writing plugins",), "Purchases, signals and pings", "player-actions.md") == "Purchases-signals-and-pings"


def test_links_between_pages_become_wiki_links_with_their_anchor():
    out = wiki.rewrite_links("[a](../install.md#steam) [b](game.md)", "api/index.md", NAMES, "o/r", "main")
    assert out == "[a](Installing#steam) [b](API-game)"
    out = wiki.rewrite_links("[a](install.md#steam)", "README.md", NAMES, "o/r", "main")
    assert out == "[a](Installing#steam)"


def test_links_leaving_docs_go_to_github_at_the_ref():
    out = wiki.rewrite_links("[t](../tools/wiki.py)", "README.md", NAMES, "o/r", "v1")
    assert out == "[t](https://github.com/o/r/blob/v1/tools/wiki.py)"


def test_a_link_to_a_page_outside_the_navigation_fails_the_build():
    with pytest.raises(SystemExit):
        wiki.rewrite_links("[x](specs/plan.md)", "README.md", NAMES, "o/r", "main")


def test_code_blocks_are_left_alone():
    text = "```\n[a](install.md)\n```\n"
    assert wiki.rewrite_links(text, "README.md", NAMES, "o/r", "main") == text


def test_cross_references_link_to_the_api_page_heading():
    assert wiki.autorefs("as [unit][proleak.game.unit] dicts", NAMES) == "as [unit](API-game#unit) dicts"
    assert wiki.autorefs("[on][proleak._api.on]", NAMES) == "[on](API#on)"
    with pytest.raises(SystemExit):
        wiki.autorefs("[x][proleak.nothing.x]", NAMES)


def test_api_blocks_render_signatures_without_annotations(tmp_path):
    griffe = pytest.importorskip("griffe")
    pkg = tmp_path / "demo"
    pkg.mkdir()
    (pkg / "__init__.py").write_text(
        '"""Demo."""\n\n\ndef add(a: int, b: int = 2, *, c=None) -> int:\n    """Adds."""\n\n\n'
        'def _hidden():\n    pass\n\n\nclass Box:\n    """A box."""\n\n    def __init__(self, size):\n        pass\n\n'
        '    def open(self, wide=False):\n        """Opens it."""\n')
    package = griffe.load("demo", search_paths=[str(tmp_path)], resolve_aliases=False)
    out = wiki.render_directives("::: demo\n    options:\n      show_root_heading: false\n", package)
    assert "## add\n\n```python\nadd(a, b=2, *, c=None)\n```\n\nAdds." in out
    assert "_hidden" not in out
    assert "## Box\n\n```python\nBox(size)\n```\n\nA box." in out
    assert "### open\n\n```python\nopen(wide=False)\n```" in out
    assert out.index("## add") < out.index("## Box")
