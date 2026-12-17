import importlib.util
import json
import logging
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
    "leak_shares": [{"wave": w, "leaker": 0.75, "leaker_1v1": 0.9, "catch": 0.1, "hourglass": 0.2 * w}
                    for w in range(1, 22)],
    "boss_fixed_bounties": [{"wave": 10, "bounty": 25}, {"wave": 20, "bounty": 50}],
    "hourglass_weights": [{"players": 4, "attacker": 2.68, "others": 0.44}, {"players": 2, "attacker": 1.34, "others": 0.66}],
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


def test_the_leak_tables_and_chart_come_from_the_map_data(tmp_path):
    data = tmp_path / "game-tables.json"
    data.write_text(json.dumps(TABLES))
    md = ("<!-- game-table leak_shares -->\n\nBosses: <!-- game-table boss_fixed_bounties -->.\n\n"
          "<!-- game-table leak_hourglass_chart -->\n\n<!-- game-table hourglass_weights -->")
    out = hooks.game_tables(md, "game-logic.md", data)
    assert "| 1 | 0.75 | 0.90 | 0.10 | 0.20 |\n| 5 | 0.75 | 0.90 | 0.10 | 1.00 |" in out
    assert "| 21 | 0.75 | 0.90 | 0.10 | 4.20 |\n\nBosses: 25 and 50." in out
    assert '    x-axis "Wave" [1, 5, 10, 11, 15, 21]\n    y-axis "Share of the bounty" 0 --> 4.5\n' in out
    assert "    bar [0.20, 1.00, 2.00, 2.20, 3.00, 4.20]" in out
    assert "| 4 against 4 | 2.68 | 0.44 |\n| 2 against 2 | 1.34 | 0.66 |\n| Any other | 1 | 1 |" in out


def test_a_table_in_a_list_item_keeps_the_placeholders_indent(tmp_path):
    data = tmp_path / "game-tables.json"
    data.write_text(json.dumps(TABLES))
    out = hooks.game_tables("1. The weights:\n\n    <!-- game-table hourglass_weights -->\n", "game-logic.md", data)
    assert out == ("1. The weights:\n\n    | Teams | Leaker's attacker | Others |\n    |---|---|---|\n"
                   "    | 4 against 4 | 2.68 | 0.44 |\n    | 2 against 2 | 1.34 | 0.66 |\n    | Any other | 1 | 1 |\n")


def test_a_leak_table_without_a_shown_wave_stops_the_build(tmp_path):
    data = tmp_path / "game-tables.json"
    data.write_text(json.dumps(dict(TABLES, leak_shares=TABLES["leak_shares"][:10])))
    with pytest.raises(ValueError, match="leak_shares"):
        hooks.game_tables("<!-- game-table leak_shares -->", "game-logic.md", data)


def test_a_sections_game_sources_never_show_on_the_page():
    md = "## Leak gold\n\n<!-- game-sources rules: EnemyLeaks; client: MvpScore -->\nWhen a lane leaks."
    assert hooks.game_sources(md) == "## Leak gold\n\nWhen a lane leaks."
    assert hooks.game_sources("No marker here.") == "No marker here."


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


def table(cell):
    return f"<table><tr><td>{cell}</td></tr></table>"


def test_short_code_in_a_table_stays_whole():
    assert hooks.table_code(table("<code>-income N</code>")) == table('<code class="pl-nowrap">-income N</code>')
    assert hooks.table_code(table("<code>on_change(value)</code>")) == table('<code class="pl-nowrap">on_change(value)</code>')


def test_a_long_call_in_a_table_breaks_between_its_arguments():
    out = hooks.table_code(table("<code>input.key(name, shift=False, ctrl=False, alt=False)</code>"))
    assert out == table('<code class="pl-call"><span class="pl-arg">input.key(name,</span> <span class="pl-arg">shift=False,</span>'
                        ' <span class="pl-arg">ctrl=False,</span> <span class="pl-arg">alt=False)</span></code>')


def test_long_text_in_a_table_breaks_between_words_only():
    message = "a ProLeak update was interrupted, so the previous version was restored"
    assert hooks.table_code(table(f"<code>{message}</code>")) == table(f'<code class="pl-words">{message}</code>')


def test_a_very_long_word_may_break_anywhere():
    word = "Assets.Api.HudApi::TryHireUnit(System.Int16,System.String):System.Boolean"
    assert hooks.table_code(table(f"<code>{word}</code>")) == table(f'<code class="pl-anywhere">{word}</code>')


def test_code_outside_tables_and_code_already_laid_out_are_left():
    page = '<p><code>a very long sentence of code outside any table at all</code></p>' + table('<code class="pl-call">x</code>')
    assert hooks.table_code(page) == page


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


def test_the_preview_server_keeps_quiet_about_chromes_probe_only(caplog):
    log = logging.getLogger("mkdocs.livereload")
    log.warning('"GET /.well-known/appspecific/com.chrome.devtools.json HTTP/1.1" code 404')
    log.warning('"GET /missing.html HTTP/1.1" code 404')
    messages = [r.getMessage() for r in caplog.records]
    assert not any("devtools" in m for m in messages)
    assert any("missing.html" in m for m in messages)


def test_the_favicon_is_the_helmet_in_orange_outlined_dark_without_its_shadow():
    helmet = (pathlib.Path(__file__).resolve().parents[2] / "ui" / "bot-base.svg").read_text()
    icon = hooks.favicon(helmet)
    assert 'viewBox="-1 8 112 112"' in icon
    assert icon.count('fill="#f39321"') == 3 and "#5d6772" not in icon
    assert 'stroke="#2b3037"' in icon and 'opacity=".45"' not in icon


def test_a_helmet_without_its_parts_stops_the_build():
    with pytest.raises(ValueError):
        hooks.favicon('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1 1" width="1" height="1"></svg>')


def test_a_permanent_link_and_a_link_on_the_same_page_show_no_preview():
    html = ('<a class="headerlink" data-preview="" href="#game-data" title="Permanent link">&para;</a>'
            '<a data-preview="" href="#units">units</a>')
    assert "data-preview" not in hooks.own_previews(html)


def test_a_link_to_another_page_keeps_its_preview():
    html = '<a data-preview="" href="../data/#unitinfo-class">UnitInfo</a>'
    assert hooks.own_previews(html) == html


def test_every_diagram_measures_its_labels_in_the_font_they_are_drawn_in():
    plain = hooks.mermaid_font("```mermaid\nflowchart TD\n  A --> B\n```\n")
    init = json.loads(re.search(r"%%\{init: (.*)\}%%", plain).group(1))
    assert init["fontFamily"] == init["themeVariables"]["fontFamily"] == hooks.MERMAID_FONT
    kept = hooks.mermaid_font('  ```mermaid\n  %%{init: {"flowchart": {"padding": 24}}}%%\n  flowchart TD\n  ```\n')
    init = json.loads(re.search(r"%%\{init: (.*)\}%%", kept).group(1))
    assert init["flowchart"] == {"padding": 24} and init["fontFamily"] == hooks.MERMAID_FONT
    assert kept.startswith("  ```mermaid\n  %%{init: ") and kept.count("%%{init") == 1


def test_the_diagram_font_is_the_one_the_stylesheet_draws_them_in():
    css = (pathlib.Path(__file__).resolve().parents[2] / "docs" / "stylesheets" / "proleak.css").read_text()
    assert f"--md-mermaid-font-family: {hooks.MERMAID_FONT};" in css


def test_the_plugin_list_marker_becomes_the_box_the_page_script_fills():
    md = "Intro.\n\n<!-- plugin-list -->\n\nAfter."
    out = hooks.plugin_list(md, "LegionTD2-Modding/.github", "LegionTD2-Modding/ProLeakApprovedPlugins", "../images/emblem.svg")
    assert ('<div class="pl-plugins" data-authority="'
            'https://raw.githubusercontent.com/LegionTD2-Modding/.github/main/authority/authority.json"'
            ' data-helmet="../images/emblem.svg">') in out
    assert '<a href="https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins/blob/main/approved.json">' in out
    assert out.startswith("Intro.\n\n") and out.endswith("\n\nAfter.")
    assert hooks.plugin_list("No list here.", "a/b", "c/d", "x.svg") == "No list here."


def test_a_plugin_without_an_icon_shows_the_helmet_the_mods_menu_shows():
    assert hooks.IMAGES[hooks.HELMET] == "ui/bot-base.svg"


def test_the_plugin_list_follows_the_authority_file_proleak_follows():
    registry = (pathlib.Path(__file__).resolve().parents[2] / "src/ProLeak.Core/Distribution/Registry.cs").read_text()
    assert f'public const string Path = "{hooks.AUTHORITY_PATH}";' in registry
    assert '$"https://raw.githubusercontent.com/{repo}/main/{path}"' in registry


def test_the_game_ids_marker_becomes_a_table_with_a_kind_on_each_row(tmp_path):
    data = tmp_path / "ids.json"
    data.write_text(json.dumps({"game": "26.12a", "ids": [
        {"kind": "fighter", "id": "proton_unit_id", "name": "Proton", "detail": "Element, tier 1"},
        {"kind": "legion spell", "id": "a_powerup_id", "name": "Nature's <Touch>", "detail": ""},
    ]}))
    out = hooks.game_ids("Intro, game <!-- game-ids version -->.\n\n<!-- game-ids -->\n\nAfter.", data)
    assert out.startswith("Intro, game 26.12a.\n\n") and out.endswith("\n\nAfter.")
    assert '<div class="pl-ids">' in out
    assert ('<tr data-kind="fighter"><td>fighter</td><td><code>proton_unit_id</code></td><td>Proton</td>'
            '<td>Element, tier 1</td></tr>') in out
    assert '<tr data-kind="legion spell"><td>legion spell</td><td><code>a_powerup_id</code></td><td>Nature&#x27;s &lt;Touch&gt;</td><td></td></tr>' in out
    assert hooks.game_ids("No ids here.", data) == "No ids here."


def test_the_committed_ids_file_lists_every_kind_the_ids_page_names():
    docs = pathlib.Path(hooks.__file__).resolve().parents[1] / "docs"
    out = hooks.game_ids((docs / "game-ids.md").read_text())
    kinds = set(re.findall(r'<tr data-kind="([^"]+)">', out))
    assert {"fighter", "mercenary", "legion", "legion spell", "playstyle", "wave", "emote", "buff", "ability"} <= kinds
    assert "<!-- game-ids" not in out
