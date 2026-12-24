import pathlib
import re

import pytest

CSS = (pathlib.Path(__file__).parents[2] / "docs" / "stylesheets" / "proleak.css").read_text()


def rule(selector):
    match = re.search(re.escape(selector) + r"[^{]*\{([^}]*)\}", CSS)
    assert match, selector
    return match.group(1)


def block(selectors):
    """The top-level rule whose selector list is exactly `selectors`."""
    match = re.search(r"(?<!,\n)^" + re.escape(selectors) + r" \{([^}]*)\}", CSS, re.M)
    assert match, selectors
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


DOCS = pathlib.Path(__file__).parents[2] / "docs"


TILES = (("mods", "plugins.md", "mods"), ("modes", "modes.md", "modes"),
         ("replays", "replay-your-games.md", "replays"),
         ("multiplayer", "local-games.md#playing-with-friends", "multiplayer"),
         ("ui", "top-bar.md", "ui1"), ("local", "local-games.md", "local"),
         ("stream", "stream-events.md", "stream"))


def test_the_seven_feature_tiles_come_in_order_each_with_its_screenshot():
    home = (DOCS / "README.md").read_text()
    starts = [home.index(f'class="pl-feature pl-feature--{tile}"') for tile, _, _ in TILES]
    assert starts == sorted(starts)
    for (tile, page, picture), start in zip(TILES, starts):
        assert f"]({page}){{ .pl-card-link }}" in home[start:].split("\n</div>", 1)[0]
        shot = f"{picture}.webp"
        assert f'url("../images/home/{shot}")' in rule(f".md-typeset .pl-feature--{tile}")
        assert (DOCS / "images" / "home" / shot).is_file()


def test_the_mods_modes_and_multiplayer_tiles_link_their_videos():
    home = (DOCS / "README.md").read_text()
    videos = [re.findall(r": ([^:\]]+)\]\(https://youtu\.be/([\w-]+)\)", home.split(f'pl-feature--{tile}"', 1)[1].split("\n</div>", 1)[0])
              for tile in ("mods", "modes", "multiplayer")]
    assert videos == [[("Mods tour", "aeXEHI3K0GA"), ("Shaders", "F-_txzsC1W0")],
                      [("Onslaught", "I8FUjgZh20g"), ("Weekly Revenge", "6wPAabQt_ek")],
                      [("Multiplayer", "yC05GON3kmU")]]


def test_each_tile_takes_a_whole_row_and_wide_screens_swap_its_sides():
    assert "grid-template-columns: 1fr;" in rule(".md-typeset .pl-features")
    wide = re.search(r"@media screen and \(min-width: 60em\) \{(.*?)\n\}", CSS, re.S).group(1)
    text = re.search(r"\.md-typeset \.pl-feature > :not\(\.pl-feature-shot\) \{([^}]*)\}", wide).group(1)
    picture = re.search(r"\.md-typeset \.pl-feature-shot \{([^}]*)\}", wide).group(1)
    # The text column ends before the picture starts, so it stays on the solid side of the fade.
    column = float(re.search(r"max-width: (\d+)%", text).group(1))
    edge = float(re.search(r"left: (\d+)%", picture).group(1))
    assert column < edge
    assert "linear-gradient(90deg, #16191d 0%, #16191d 36%" in wide
    assert ".md-typeset .pl-feature:nth-child(even) {\n    align-items: flex-end;" in wide
    assert "linear-gradient(270deg, #16191d 0%, #16191d 36%" in wide


def test_narrow_screens_put_the_text_above_the_picture():
    assert "padding: 1.2rem 1.5rem calc(var(--pl-shot-height) + 1rem);" in block(".md-typeset .pl-feature")
    assert "container-type: inline-size;" in rule(".md-typeset .pl-features")
    below = block(".md-typeset .pl-feature::before,\n.md-typeset .pl-feature-shot")
    assert "top: auto;" in below and "height: var(--pl-shot-height);" in below


@pytest.mark.parametrize("name, second", (("replays", "replays-4v4"), ("ui", "ui2")))
def test_a_tile_cross_fades_to_its_second_screenshot_under_the_dark_fade(name, second):
    home = (DOCS / "README.md").read_text()
    tile = home.split(f'class="pl-feature pl-feature--{name}"', 1)[1].split("\n## ", 1)[0]
    assert '<div class="pl-feature-shot" aria-hidden="true"></div>' in tile
    assert f'--pl-shot-next: url("../images/home/{second}.webp")' in rule(f".md-typeset .pl-feature--{name}")
    assert (DOCS / "images" / "home" / f"{second}.webp").is_file()
    shot = block(".md-typeset .pl-feature-shot")
    assert "var(--pl-shot-next)" in shot and "z-index: -1;" in shot
    assert "animation: pl-shot-fade" in shot
    fade = re.search(r"@keyframes pl-shot-fade \{(.*?)\n\}", CSS, re.S).group(1)
    assert "opacity: 0;" in fade and "opacity: 1;" in fade
    # The dark fade (::after) comes after the shot in the tile, so it paints over it.
    assert CSS.index(".md-typeset .pl-feature::before,") < CSS.index(".md-typeset .pl-feature-shot {")


def test_the_cross_fade_holds_still_for_reduced_motion():
    assert "scale(1.04)" in rule(".md-typeset .pl-feature:hover::before,")
    assert ".md-typeset .pl-feature:hover .pl-feature-shot" in CSS
    blocks = re.findall(r"@media \(prefers-reduced-motion: reduce\) \{(.*?)\n\}", CSS, re.S)
    still = [b for b in blocks if ".md-typeset .pl-feature-shot" in b]
    assert still
    assert re.search(r"\.md-typeset \.pl-feature-shot \{\s*animation: none;", still[0])
    assert ".md-typeset .pl-feature:hover .pl-feature-shot {" in still[0]


MKDOCS = (pathlib.Path(__file__).parents[2] / "mkdocs.yml").read_text()


def test_the_plugin_writing_pages_are_the_guides():
    nav = MKDOCS.split("\nnav:\n", 1)[1]
    assert "\n  - Guides:\n      - Your first plugin: first-plugin.md\n" in nav
    assert "Tutorial" not in nav


def test_only_the_home_page_links_to_the_reference_without_a_preview():
    preview = re.search(r"  - material\.extensions\.preview:\n((?:      .*\n)+)", MKDOCS).group(1)
    assert "      sources:\n        exclude:\n          - README.md\n" in preview
    assert "      targets:\n        include:\n          - api/*\n" in preview
