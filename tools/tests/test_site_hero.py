import pathlib
import re

CSS = (pathlib.Path(__file__).parents[2] / "docs" / "stylesheets" / "proleak.css").read_text()


def rule(selector):
    match = re.search(re.escape(selector) + r"[^{]*\{([^}]*)\}", CSS)
    assert match, selector
    return match.group(1)


def test_a_hero_buttons_icon_rises_with_it_and_hops_once():
    # The button rises; its icon rides with it, never pushed back down to where it was.
    assert "translateY(-0.15rem)" in rule(".md-typeset .pl-hero .md-button:hover,")
    hover = rule(".md-typeset .pl-hero .md-button:hover .twemoji,")
    assert not re.search(r"translateY\(\s*0?\.\d+rem\)", hover)
    assert "animation: pl-icon-hop" in hover
    hop = re.search(r"@keyframes pl-icon-hop \{(.*?)\n\}", CSS, re.S).group(1)
    assert "translateY(-" in hop
    assert re.search(r"100% \{ transform: scale\(1\.\d+\); \}", hop)


def test_the_hop_stays_still_for_reduced_motion():
    reduced = re.search(r"@media \(prefers-reduced-motion: reduce\) \{(.*?)\n\}", CSS, re.S).group(1)
    assert ".md-typeset .pl-hero .md-button:hover .twemoji" in reduced
    assert "animation: none;" in reduced


def test_the_feature_tiles_hold_still_for_reduced_motion():
    assert "transform: scale(1.04)" in rule(".md-typeset .pl-feature:hover::before")
    blocks = re.findall(r"@media \(prefers-reduced-motion: reduce\) \{(.*?)\n\}", CSS, re.S)
    still = [b for b in blocks if ".md-typeset .pl-feature:hover::before" in b]
    assert still and "transform: none;" in still[0]


def test_each_feature_tile_names_its_screenshot():
    home = (pathlib.Path(__file__).parents[2] / "docs" / "README.md").read_text()
    for tile, shot in (("mods", "mods.webp"), ("replays", "replays.webp")):
        assert f'class="pl-feature pl-feature--{tile}"' in home
        assert f'url("../images/home/{shot}")' in rule(f".md-typeset .pl-feature--{tile}")


MKDOCS = (pathlib.Path(__file__).parents[2] / "mkdocs.yml").read_text()


def test_the_plugin_writing_pages_are_the_guides():
    nav = MKDOCS.split("\nnav:\n", 1)[1]
    assert "\n  - Guides:\n      - Your first plugin: first-plugin.md\n" in nav
    assert "Tutorial" not in nav


def test_only_the_home_page_links_to_the_reference_without_a_preview():
    preview = re.search(r"  - material\.extensions\.preview:\n((?:      .*\n)+)", MKDOCS).group(1)
    assert "      sources:\n        exclude:\n          - README.md\n" in preview
    assert "      targets:\n        include:\n          - api/*\n          - events/*\n" in preview
