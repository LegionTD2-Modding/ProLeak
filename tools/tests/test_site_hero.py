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
