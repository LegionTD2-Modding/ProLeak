import pathlib
import re

_ROOT = pathlib.Path(__file__).parents[2]
_FENCE = re.compile(r"^( *)(```|~~~)")


def broken_fences(text):
    """Lines of an indented code fence (in a tab, an admonition or a list) less indented than the
    fence, which end the block early: what follows renders as text."""
    found = []
    fence = None
    for number, line in enumerate(text.splitlines(), 1):
        match = _FENCE.match(line)
        if fence is None:
            if match:
                fence = (len(match.group(1)), match.group(2))
            continue
        if match and match.group(2) == fence[1] and len(match.group(1)) <= fence[0] and not line.strip()[3:]:
            fence = None
        elif line.strip() and len(line) - len(line.lstrip(" ")) < fence[0]:
            found.append(number)
    return found


def test_a_line_less_indented_than_its_fence_is_found():
    text = "=== \"Tab\"\n\n    ```js\n    a();\n  b();\n    ```\n"
    assert broken_fences(text) == [5]
    assert broken_fences(text.replace("  b();", "    b();")) == []


def test_every_code_block_in_the_docs_keeps_its_fence_indentation():
    broken = {str(p.relative_to(_ROOT)): broken_fences(p.read_text(encoding="utf-8"))
              for p in sorted((_ROOT / "docs").rglob("*.md")) if "specs" not in p.parts}
    assert {p: lines for p, lines in broken.items() if lines} == {}
