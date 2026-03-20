import pathlib
import sys

import pytest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent.parent))
import apidoc  # noqa: E402

griffe = pytest.importorskip("griffe")

DEMO = '''"""Demo things.

More about the demo.
"""
from __future__ import annotations

from collections.abc import Callable
from typing import TypedDict

from .other import Far

LIMIT: int = 3
"""The most there can be."""

Maker = Callable[[Box], None]
"""A function that fills a box."""


def add(a: int, b: int | None = None, *, c: str = "x") -> int:
    """Adds them. Then more words.

    Args:
        a: The first.
        b: The second; None adds
            nothing.
        c: A [box][demo.Box] label.

    Example:
        total = add(1, 2)

        labelled = add(1, c="y")
    """


def far() -> Far:
    """One from the other module."""


def _hidden():
    pass


def pick(slot: int = _SENTINEL) -> int:
    """By slot; without one, the first.

    Args:
        slot: The slot.
    """


def gather(*parts: str, **named: int) -> None:
    """Gathers them.

    Args:
        *parts: Each part.
        **named: Each named one.
    """


class Box:
    """A box. It holds things.

    Boxes open and close.

    Example:
        Box(None).open(wide=True)
    """

    size: int = property(lambda self: 1)
    """How big it is."""
    lid: bool = property(lambda self: True, lambda self, v: None)
    """Whether it has a lid."""

    def __init__(self, raw):
        self._raw = raw

    @property
    def full(self) -> bool:
        """True when full."""

    def open(self, wide: bool = False) -> None:
        """Opens it.

        Args:
            wide: All the way.
        """


class Made:
    """Made by hand."""

    def __init__(self, name: str):
        """A new one called `name`.

        Args:
            name: Its name.
        """


class Shape(TypedDict):
    """A shape as a dict."""

    sides: int
    """How many sides."""


class Broke(Exception):
    """It broke."""
'''


@pytest.fixture()
def package(tmp_path):
    root = tmp_path / "demo"
    root.mkdir()
    (root / "__init__.py").write_text(DEMO)
    (root / "other.py").write_text('class Far:\n    """Far away."""\n')
    return griffe.load("demo", search_paths=[str(tmp_path)], resolve_aliases=False)


def pages(module):
    return {"demo": "Demo", "demo.other": "Other"}.get(module)


def render(package):
    return apidoc.render("::: demo\n", package, pages)


def test_a_module_page_opens_with_its_import_and_summary(package):
    out = render(package)
    assert out.startswith("```python\nimport demo\n```\n\nDemo things.\n")
    assert "## Detailed description\n\nMore about the demo." in out


def test_functions_are_listed_with_their_return_and_parameter_types(package):
    out = render(package)
    assert ('| <code>int</code> | <code><a href="#add"><b>add</b></a>(a: int, b: int &#124; None = None, *, c: str = \'x\')</code>'
            ' | Adds them. |') in out
    assert "_hidden" not in out


def test_a_type_documented_elsewhere_links_to_its_page(package):
    out = render(package)
    assert '<code><a href="Other#far-class">Far</a></code> | <code><a href="#far"><b>far</b></a>()</code>' in out


def test_each_member_is_documented_under_its_own_id(package):
    out = render(package)
    assert '<a id="add"></a>\n\n### `add`\n\n<details class="api-signature" markdown="1">' in out
    assert '<a id="box-open"></a>\n\n#### `open`\n\n<details class="api-signature" markdown="1">' in out
    assert "</details>\n\nAdds them. Then more words.\n" in out


def test_a_function_folds_open_to_its_typed_signature_and_each_argument(package):
    out = render(package)
    entry = out[out.index('<a id="add"></a>'):out.index('<a id="far"></a>')]
    assert "<summary><code><b>add</b>(a, b, *, c) -&gt; int</code></summary>" in entry
    assert "```python\ndef add(a: int, b: int | None = None, *, c: str = 'x') -> int\n```" in entry
    assert "| Argument | Type | Default | Description |" in entry
    assert "| <code>a</code> | <code>int</code> | required | The first. |" in entry
    assert "| <code>b</code> | <code>int &#124; None</code> | <code>None</code> | The second; None adds nothing. |" in entry
    assert "| <code>c</code> | <code>str</code> | <code>'x'</code> | A [box][demo.Box] label. |" in entry
    # No declaration repeats the heading.
    assert "Args:" not in entry


def test_a_long_signature_puts_each_argument_on_its_own_line(package):
    func = package["add"]
    assert apidoc.code_signature(func, "add", False) == "def add(a: int, b: int | None = None, *, c: str = 'x') -> int"
    apidoc._SIGNATURE_WIDTH, width = 20, apidoc._SIGNATURE_WIDTH
    try:
        assert apidoc.code_signature(func, "add", False) == (
            "def add(\n    a: int,\n    b: int | None = None,\n    *,\n    c: str = 'x',\n) -> int")
    finally:
        apidoc._SIGNATURE_WIDTH = width


def test_variadic_arguments_are_described_by_their_names(package):
    out = render(package)
    assert "| <code>*parts</code> | <code>str</code> | any number | Each part. |" in out
    assert "| <code>**named</code> | <code>int</code> | any keywords | Each named one. |" in out


def test_a_member_without_arguments_shows_its_signature_alone(package):
    out = render(package)
    far = out[out.index('<a id="far"></a>'):]
    assert far.startswith('<a id="far"></a>\n\n### `far`\n\n<div class="api-signature" markdown="1">\n\n'
                          "```python\ndef far() -> Far\n```\n\n</div>\n\nOne from the other module.")


def test_an_argument_without_a_description_fails_the_page(package, tmp_path):
    root = tmp_path / "bare"
    root.mkdir()
    (root / "__init__.py").write_text('''"""Bare."""


def go(speed: int, far: bool = False) -> None:
    """Goes.

    Args:
        speed: How fast.
        slow: Unknown here.
    """
''')
    bare = griffe.load("bare", search_paths=[str(tmp_path)], resolve_aliases=False)
    with pytest.raises(ValueError) as failed:
        apidoc.render("::: bare\n", bare, lambda m: "Bare")
    assert "bare.go: far is not described" in str(failed.value)
    assert "bare.go: slow is described but is no parameter" in str(failed.value)


def test_every_argument_of_the_api_is_described():
    package = griffe.load("proleak", search_paths=[str(pathlib.Path(__file__).resolve().parents[2] / "python")],
                          resolve_aliases=False)
    # The pages document the public modules, and on, off and Event of the private ones.
    documented = [m for name, m in package.members.items() if m.is_module and not name.startswith("_")]
    documented += [package["_api"]["on"], package["_api"]["off"], package["_events"]["Event"]]
    assert len(documented) > 15
    assert [p for obj in documented for p in apidoc.check(obj)] == []


def test_args_are_read_by_name_over_their_lines():
    text, args = apidoc.split_args("Does it.\n\nArgs:\n    one: First\n        line.\n    *rest: The rest.\n\nAfter.")
    assert text == "Does it.\n\n\nAfter."
    assert args == {"one": "First line.", "rest": "The rest."}
    assert apidoc.split_args("No arguments here.") == ("No arguments here.", {})


def test_a_private_default_reads_as_not_given(package):
    assert "def pick(slot: int = ...) -> int" in render(package)


def test_a_list_shows_the_first_sentence_only():
    class Doc:
        def __init__(self, value):
            self.value = value

    class Obj:
        def __init__(self, text):
            self.docstring = Doc(text)

    assert apidoc.summary(Obj("A legion (Element, Grove, ...). More.")) == "A legion (Element, Grove, ...)."
    assert apidoc.summary(Obj("Runs it; see `x.y`. Then more.")) == "Runs it; see `x.y`."
    assert apidoc.summary(Obj("One only")) == "One only"


def test_values_and_type_names_are_listed(package):
    out = render(package)
    assert '| <code>int</code> | <code><a href="#limit"><b>LIMIT</b></a></code> <sub>read-only</sub> | The most there can be. |' in out
    assert '| <code>type</code> | <code><a href="#maker"><b>Maker</b></a></code> | A function that fills a box. |' in out
    assert "```python\nMaker = Callable[[Box], None]\n```" in out


def test_a_class_lists_its_properties_and_methods(package):
    out = render(package)
    box = out[out.index('<a id="box-class"></a>'):out.index('<a id="made-class"></a>')]
    assert box.startswith('<a id="box-class"></a>\n\n## Box class\n\nA box. It holds things.\n')
    assert '| <code>int</code> | <code><a href="#box-size"><b>size</b></a></code> <sub>read-only</sub> | How big it is. |' in box
    assert '| <code>bool</code> | <code><a href="#box-lid"><b>lid</b></a></code> | Whether it has a lid. |' in box
    assert '| <code>bool</code> | <code><a href="#box-full"><b>full</b></a></code> <sub>read-only</sub> | True when full. |' in box
    assert "```python\nsize: int  # read-only\n```" in box
    assert "### Detailed description\n\nBoxes open and close." in box
    # Its constructor is undocumented: a plugin never makes one.
    assert "<b>Box</b>(" not in box


def test_a_documented_constructor_is_listed(package):
    out = render(package)
    assert "| | <code><b>Made</b>(name: str)</code> | A new one called `name`. |" in out
    assert "<summary><code><b>Made</b>(name)</code></summary>" in out
    assert "```python\nMade(name: str)\n```" in out


def test_a_typed_dict_lists_its_keys(package):
    out = render(package)
    shape = out[out.index('<a id="shape-class"></a>'):]
    assert "A plain `dict` with these keys." in shape
    assert '| <code>int</code> | <code><a href="#shape-sides"><b>sides</b></a></code> | How many sides. |' in shape


def test_exceptions_are_listed_apart(package):
    out = render(package)
    assert ('## Exceptions\n\n| Exception | Description |\n|---|---|\n'
            '| <code><a href="#broke-class"><b>Broke</b></a></code> | It broke. |') in out
    assert out.index("## Exceptions") < out.index("## Functions")


def test_cross_references_link_to_the_documentation(package):
    def link(module, anchor):
        return f"{pages(module)}#{anchor}" if anchor else pages(module)

    out = apidoc.autorefs("[a box][demo.Box] and [open][demo.Box.open] [far][demo.other.Far]", package, pages, link)
    assert out == "[a box](Demo#box-class) and [open](Demo#box-open) [far](Other#far-class)"
    with pytest.raises(ValueError):
        apidoc.autorefs("[x][demo.nothing]", package, pages, link)


def test_a_member_rendered_alone_links_its_own_page_locally(package):
    out = apidoc.render("::: demo.add\n", package, pages)
    assert out.startswith('<a id="add"></a>\n\n### `add`\n')
