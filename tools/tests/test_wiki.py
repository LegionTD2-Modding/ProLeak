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
    assert names["events/net-in.md"] == "Events-Incoming-network-messages"
    assert names["api/actions.md"] == "API-Player-actions"
    assert names["replay-your-games.md"] == "Replay-your-games"
    assert len(set(names.values())) == len(names)


def test_page_names_drop_the_top_sections_and_keep_sub_sections():
    assert wiki.page_name(("Reference", "API"), "Game state", "api/game.md") == "API-Game-state"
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


def test_api_modules_are_found_on_their_pages():
    names = {"api/index.md": "API", "api/game.md": "API-game"}
    assert wiki.module_page(names, "proleak.game") == "API-game"
    assert wiki.module_page(names, "proleak._api") == "API"
    assert wiki.module_page(names, "proleak._events") == "API"
    assert wiki.module_page(names, "proleak.nothing") is None


def test_cross_references_link_to_the_documentation(tmp_path):
    griffe = pytest.importorskip("griffe")
    (tmp_path / "proleak").mkdir()
    (tmp_path / "proleak" / "__init__.py").write_text("")
    (tmp_path / "proleak" / "game.py").write_text('def unit():\n    """A unit."""\n')
    package = griffe.load("proleak", search_paths=[str(tmp_path)], resolve_aliases=False)
    names = {"api/index.md": "API", "api/game.md": "API-game"}
    assert wiki.autorefs("as [unit][proleak.game.unit] dicts", names, package) == "as [unit](API-game#unit) dicts"
    with pytest.raises(SystemExit):
        wiki.autorefs("[x][proleak.nothing.x]", names, package)


def test_admonitions_become_github_alerts():
    text = '!!! note\n    The game calls it a research.\n\n    Second paragraph.\n\nAfter.\n'
    assert wiki.admonitions(text) == "> [!NOTE]\n> The game calls it a research.\n>\n> Second paragraph.\n\nAfter.\n"
    text = '!!! warning "Ranked games"\n    Actions raise `NotAllowedHere`.\n'
    assert wiki.admonitions(text) == "> [!WARNING]\n> **Ranked games**\n>\n> Actions raise `NotAllowedHere`.\n"
    assert wiki.admonitions("!!! danger\n    Never.\n").startswith("> [!CAUTION]\n")
    assert wiki.admonitions("!!! example\n    One.\n").startswith("> [!NOTE]\n")


def test_collapsible_admonitions_become_details():
    text = '??? example "Every key"\n    | a | b |\n    |---|---|\n\nAfter.\n'
    assert wiki.admonitions(text) == "<details>\n<summary>Every key</summary>\n\n| a | b |\n|---|---|\n\n</details>\n\nAfter.\n"
    assert wiki.admonitions('???+ note "Open"\n    Body.\n').startswith("<details open>\n<summary>Open</summary>\n")


def test_admonitions_inside_code_blocks_are_left_alone():
    text = "```\n!!! note\n    not one\n```\n"
    assert wiki.admonitions(text) == text


def test_headings_get_github_anchors():
    assert wiki.anchor("Players and teams") == "players-and-teams"
    assert wiki.anchor("plugin.yml") == "pluginyml"
    assert wiki.anchor("`on_load` and `on_unload`") == "on_load-and-on_unload"
    assert wiki.anchor("Purchases, signals & pings") == "purchases-signals--pings"


def test_a_page_with_several_sections_starts_with_its_contents():
    text = "# Title\n\nIntro.\n\n## One\n\nx\n\n### Deeper\n\n## Two\n\n```\n## not a heading\n```\n\n## Two\n"
    out = wiki.contents(text)
    assert out.startswith("# Title\n\nIntro.\n\n**Contents**\n\n- [One](#one)\n- [Two](#two)\n- [Two](#two-1)\n\n## One\n")
    assert wiki.contents("# T\n\n## Only\n\n## Two\n") == "# T\n\n## Only\n\n## Two\n"


def test_a_page_with_its_own_contents_list_keeps_it():
    text = "# T\n\n**Contents**\n\n- [A](#a)\n\n## A\n\n## B\n\n## C\n"
    assert wiki.contents(text) == text


def test_a_long_contents_list_folds_away():
    text = "# T\n\n" + "".join(f"## H{i}\n\n" for i in range(20))
    out = wiki.contents(text)
    assert "<details>\n<summary>Contents (20 sections)</summary>\n\n- [H0](#h0)" in out


def test_each_page_ends_with_links_to_its_neighbours():
    order = [("README.md", "Home", "Home"), ("install.md", "Installing", "Installing"), ("rules.md", "Rules", "Rules")]
    assert wiki.neighbours(order, "install.md") == "\n---\n\n[Previous: Home](Home) | [Next: Rules](Rules)\n"
    assert wiki.neighbours(order, "README.md") == "\n---\n\n[Next: Installing](Installing)\n"
    assert wiki.neighbours(order, "rules.md") == "\n---\n\n[Previous: Installing](Installing)\n"


def test_the_footer_links_the_pages_readers_look_for():
    names = {"README.md": "Home", "install.md": "Installing", "first-plugin.md": "Your-first-plugin",
             "troubleshooting.md": "Troubleshooting"}
    out = wiki.footer(names, "o/r")
    assert out.startswith("[Home](Home) | [Install](Installing) | [Your first plugin](Your-first-plugin) | ")
    assert "[Issues and Requests](https://github.com/o/r/issues)" in out and "[Documentation website](https://" in out


def test_code_with_spaces_stays_on_one_line_and_reads_the_same():
    text = "Open `Mods > Advanced > Game version`, set `dev: true`, call `game.wave`.\n| `a \\| b` | x |\n"
    assert wiki.whole_code(text) == ("Open <code>Mods&nbsp;&gt;&nbsp;Advanced&nbsp;&gt;&nbsp;Game&nbsp;version</code>, set "
                                     "<code>dev:&nbsp;true</code>, call `game.wave`.\n| <code>a&nbsp;&#124;&nbsp;b</code> | x |\n")


def test_code_spans_keep_their_markdown_characters_and_fences_stay():
    assert wiki.whole_code("`x * y_z [a]`") == "<code>x&nbsp;&#42;&nbsp;y&#95;z&nbsp;&#91;a&#93;</code>"
    fenced = "```python\na = `b c`\n```\n"
    assert wiki.whole_code(fenced) == fenced
    assert wiki.whole_code("``a ` b``") == "``a ` b``"
    # Spans pair left to right: the text between two spans stays text.
    assert wiki.whole_code("`a` in `b c`") == "`a` in <code>b&nbsp;c</code>"


def test_what_only_the_site_reads_is_left_out():
    page = "---\nhide:\n  - toc\n---\n\n# Title\n\n[Go](install.md){ .md-button } and ![i](a.png){ width=\"3\" }\n"
    assert wiki.site_only(page) == "# Title\n\n[Go](install.md) and ![i](a.png)\n"


def test_attribute_lists_in_code_blocks_stay():
    page = "```python\nf(x){ .kept }\n```\n"
    assert wiki.site_only(page) == page


def test_a_page_without_front_matter_keeps_its_rules():
    page = "# Title\n\n---\n\nText\n\n---\n"
    assert wiki.site_only(page) == page


def test_an_image_the_site_serves_is_shown_from_the_site():
    images = {"images/logo.svg": "ui/proleak-logo.svg"}
    out = wiki.mkdocs_hooks.rewrite("![L](../ui/proleak-logo.svg)", "README.md", "o/r", "v1", images)
    assert out == "![L](images/logo.svg)"
    out = wiki.mkdocs_hooks.rewrite("![L](../../ui/proleak-logo.svg)", "api/index.md", "o/r", "v1", images)
    assert out == "![L](../images/logo.svg)"
    # Without the site's images (the wiki), it comes from GitHub.
    out = wiki.mkdocs_hooks.rewrite("![L](../ui/proleak-logo.svg)", "README.md", "o/r", "v1")
    assert out == "![L](https://raw.githubusercontent.com/o/r/v1/ui/proleak-logo.svg)"
