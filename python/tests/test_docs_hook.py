import importlib.util
import json
import pathlib
import re

import pytest

_path = pathlib.Path(__file__).resolve().parents[2] / "tools" / "mkdocs_hooks.py"
_spec = importlib.util.spec_from_file_location("mkdocs_hooks", _path)
hooks = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(hooks)

REPO = "LegionTD2-Modding/ProLeak"


def test_a_link_out_of_docs_points_at_github_at_the_ref():
    md = "See [the list](../src/ProLeak.Core/Net/cosmetics.yml)."
    assert hooks.rewrite(md, "permissions.md", REPO, "v0.2.0") == (
        "See [the list](https://github.com/LegionTD2-Modding/ProLeak/blob/v0.2.0/src/ProLeak.Core/Net/cosmetics.yml).")


def test_a_page_in_a_subfolder_resolves_from_its_folder_and_keeps_the_anchor():
    md = "[tool](../../tools/gen_api_pages.py#L3)"
    assert hooks.rewrite(md, "api/index.md", REPO, "main") == (
        "[tool](https://github.com/LegionTD2-Modding/ProLeak/blob/main/tools/gen_api_pages.py#L3)")


def test_an_image_out_of_docs_is_shown_from_the_raw_file_at_the_ref():
    md = "![ProLeak](../ui/proleak-logo.svg) and [the logo](../ui/proleak-logo.svg)"
    assert hooks.rewrite(md, "README.md", REPO, "v0.2.0") == (
        "![ProLeak](https://raw.githubusercontent.com/LegionTD2-Modding/ProLeak/v0.2.0/ui/proleak-logo.svg)"
        " and [the logo](https://github.com/LegionTD2-Modding/ProLeak/blob/v0.2.0/ui/proleak-logo.svg)")


def test_links_inside_docs_and_absolute_links_are_left_alone():
    md = "[a](world.md#units) [b](../world.md) [c](https://example.com/x) [d](#top)"
    assert hooks.rewrite(md, "api/world.md", REPO, "main") == md


def test_a_link_out_of_docs_to_a_missing_file_warns(caplog):
    hooks.rewrite("[gone](../tools/no_such_tool.py)", "permissions.md", REPO, "main")
    assert any("no_such_tool.py" in r.getMessage() and r.levelname == "WARNING" for r in caplog.records)


def test_a_link_out_of_docs_to_a_real_file_does_not_warn(caplog):
    hooks.rewrite("[list](../src/ProLeak.Core/Net/cosmetics.yml)", "permissions.md", REPO, "main")
    assert not [r for r in caplog.records if r.levelname == "WARNING"]


TABLES = {
    "game": "26.10a",
    "mastermind_pick_weights": [{"unit": "warg_unit_id", "name": "Warg", "weight": 0.25}],
    "mastermind_role_weights": [{"unit": "proton_unit_id", "name": "Proton", "weight": 1}],
    "mastermind_skip_rules": [
        {"units": [{"unit": "a", "name": "Seedling"}, {"unit": "b", "name": "Eggsack"}], "percent": 75, "map": "legiontd2",
         "elo_below": None, "playstyle": None},
        {"units": [{"unit": "c", "name": "Crab Warlock"}], "percent": 88, "map": None, "elo_below": 2000, "playstyle": "Fiesta"},
    ],
    "powerful_mercenaries": [{"unit": "a", "name": "Brute"}, {"unit": "b", "name": "Imp"}, {"unit": "c", "name": "Ogre"}],
}


def test_game_table_placeholders_are_filled_from_the_data_file(tmp_path):
    data = tmp_path / "game-tables.json"
    data.write_text(json.dumps(TABLES))
    md = ("Read from <!-- game-table game -->.\n\n<!-- game-table mastermind_pick_weights -->\n\n"
          "<!-- game-table mastermind_skip_rules -->\n\nPowerful: <!-- game-table powerful_mercenaries -->.")
    out = hooks.game_tables(md, "game-logic.md", data)
    assert out.startswith("Read from 26.10a.\n\n| Fighter | Weight |\n|---|---|\n| Warg | 0.25 |\n")
    assert "| Seedling and Eggsack | 75% | on the classic map |" in out
    assert "| Crab Warlock | 88% | under 2000 Elo, for Fiesta |" in out
    assert out.endswith("Powerful: Brute, Imp and Ogre.")


def test_an_unknown_game_table_stops_the_build(tmp_path):
    data = tmp_path / "game-tables.json"
    data.write_text(json.dumps(TABLES))
    with pytest.raises(ValueError, match="no_such_table"):
        hooks.game_tables("<!-- game-table no_such_table -->", "game-logic.md", data)


def test_the_committed_data_file_holds_every_table_the_docs_name():
    docs = _path.parent.parent / "docs"
    for page in docs.rglob("*.md"):
        text = page.read_text()
        if re.search(r"<!-- game-table ", text):
            hooks.game_tables(text, str(page.relative_to(docs)))


def test_an_api_module_is_documented_on_its_page_and_private_ones_on_the_index():
    assert hooks.module_doc("proleak.world") == "api/world.md"
    assert hooks.module_doc("proleak._api") == "api/index.md"
    assert hooks.module_doc("proleak._events") == "api/index.md"
    assert hooks.module_doc("proleak") == "api/index.md"


def test_a_link_in_rendered_html_is_relative_to_the_page_url():
    assert hooks._relative_url("api/world/", "api/game/") == "../world/"
    assert hooks._relative_url("api/", "api/game/") == "../"
    assert hooks._relative_url("api/world/", "world/") == "../api/world/"
    assert hooks._relative_url("api/world.html", "api/game.html") == "world.html"


def test_the_header_emblem_is_the_animated_logo_cut_to_its_square():
    logo = (pathlib.Path(__file__).resolve().parents[2] / "ui" / "proleak-logo.svg").read_text()
    emblem = hooks.animated_emblem(logo)
    assert '<svg xmlns="http://www.w3.org/2000/svg" viewBox="-8.5 4 124 124" width="124" height="124"' in emblem
    assert "@keyframes part" in emblem and emblem.count("viewBox") == 1


def test_a_logo_without_a_size_stops_the_build():
    with pytest.raises(ValueError):
        hooks.animated_emblem('<svg xmlns="http://www.w3.org/2000/svg"></svg>')


def test_a_long_call_in_a_first_column_breaks_between_its_arguments():
    html = "<tr>\n<td><code>input.key(name, shift=False, ctrl=False, alt=False)</code></td>"
    assert hooks.first_column_calls(html) == (
        '<tr>\n<td><code class="pl-call"><span class="pl-arg">input.key(name,</span> <span class="pl-arg">shift=False,</span>'
        ' <span class="pl-arg">ctrl=False,</span> <span class="pl-arg">alt=False)</span></code></td>')


def test_a_short_call_and_other_cells_are_left_whole():
    short = "<tr>\n<td><code>tasks.spawn(coro)</code></td><td><code>a(b, c, d, e, f, g, h, i, j, k)</code></td>"
    assert hooks.first_column_calls(short) == short


def test_a_tree_block_becomes_rows_with_their_depth_and_notes():
    out = hooks.trees("```tree\nplugins/\n  my.toast/  the plugin\n    main.py  its `code`\nREADME.md\n```\n", "p.md")
    assert out.startswith('<div class="pl-tree">') and out.endswith("</div>\n")
    assert re.findall(r"--depth: (\d)", out) == ["0", "1", "2", "0"]
    assert '<code>my.toast/</code></span><span class="pl-tree-note">the plugin</span>' in out
    assert '<span class="pl-tree-note">its <code>code</code></span>' in out
    assert out.count('d="M10 4H4') == 2


def test_a_tree_line_out_of_step_stops_the_build():
    with pytest.raises(ValueError, match="odd number"):
        hooks.trees("```tree\na/\n   b\n```\n", "p.md")
    with pytest.raises(ValueError, match="two levels deeper"):
        hooks.trees("```tree\na/\n    b\n```\n", "p.md")
