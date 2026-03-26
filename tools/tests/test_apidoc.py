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


def test_a_module_page_opens_with_its_import_and_its_description(package):
    out = render(package)
    assert out.startswith("```python\nimport demo\n```\n\nDemo things.\n\nMore about the demo.\n\n## Classes\n")


def test_the_classes_come_first_each_with_its_lists_then_its_methods(package):
    out = render(package)
    order = ["## Classes\n\n| Class | Description |", "{ #box-class ", "| Property | Type | Description |",
             "| Method | Returns | Description |", "{ #box-open ", "{ #made-class ", "## Exceptions", "## Functions\n\n| Function |",
             "{ #add ", "## Values\n\n| Value |"]
    assert [out.index(o) for o in order] == sorted(out.index(o) for o in order)
    assert "documentation" not in out
    assert "Detailed description" not in out


def test_entries_follow_each_other_without_rules(package):
    out = render(package)
    functions = out[out.index("## Functions"):out.index("## Values")]
    assert "\n---\n" not in functions
    assert functions.count(".api-entry") == 4


def test_functions_are_listed_with_their_return_and_parameter_types(package):
    out = render(package)
    assert "<span class=\"pl-arg\">b: int &#124; None = None,</span>" in out and "| <code>int</code> | Adds them. |" in out
    assert "_hidden" not in out


def test_a_type_documented_elsewhere_links_to_its_page(package):
    out = render(package)
    assert '<code><a href="#far"><b>far</b></a>()</code> | <code><a href="Other#far-class">Far</a></code>' in out


def entry(out, start, end):
    return out[out.index(start):out.index(end)]


def test_each_entry_is_a_heading_with_its_name_its_kind_and_its_id(package):
    out = render(package)
    assert ('### `add` { #add .api-entry data-kind="function" }\n\n<div class="api-signature" markdown="1">\n\n```python\n'
            "def add(") in out
    assert '#### `open` { #box-open .api-entry data-kind="method" }\n\n' in out
    assert '### `Box` { #box-class .api-entry data-kind="class" }\n\n' in out
    assert '### `Broke` { #broke-class .api-entry data-kind="exception" }\n\n' in out


def test_a_function_is_its_declaration_its_text_then_its_arguments(package):
    add = entry(render(package), "{ #add ", "{ #far ")
    assert ("```python\ndef add(a: int, b: int | None = None, *, c: str = 'x') -> int\n```\n\n</div>\n\n"
            "Adds them. Then more words.\n\n| Argument | Type | Default | Description |") in add
    assert "| <code>a</code> | <code>int</code> | required | The first. |" in add
    assert "| <code>b</code> | <code>int &#124; None</code> | <code>None</code> | The second; None adds nothing. |" in add
    assert "| <code>c</code> | <code>str</code> | <code>'x'</code> | A [box][demo.Box] label. |" in add
    # No declaration repeats the heading.
    assert "Args:" not in add
    assert "<details" not in add


def test_the_whole_docstring_shows_under_the_declaration(package):
    box = entry(render(package), "{ #box-class ", "{ #made-class ")
    assert "```python\nclass Box\n```\n\n</div>\n\nA box. It holds things.\n\nBoxes open and close.\n\n" in box
    opened = box[box.index("{ #box-open "):]
    assert "def open(wide: bool = False) -> None\n```\n\n</div>\n\nOpens it.\n\n| Argument |" in opened


def test_an_example_closes_the_entry_in_an_example_box(package):
    add = entry(render(package), "{ #add ", "{ #far ")
    table = add.index("| <code>c</code> |")
    code = add.index('!!! example "Example"\n\n    ```python\n    total = add(1, 2)\n\n    labelled = add(1, c="y")\n    ```\n')
    assert table < code
    assert "Example:" not in add


def test_a_class_example_follows_its_text(package):
    box = entry(render(package), "{ #box-class ", "{ #box-open ")
    assert 'Boxes open and close.\n\n!!! example "Example"\n\n    ```python\n    Box(None).open(wide=True)\n    ```\n' in box
    assert "Example:" not in box


def test_an_example_is_read_over_its_blank_lines():
    text, code = apidoc.split_example("Does it.\n\nExample:\n    a = 1\n\n    b = 2\n\nAfter.")
    assert text == "Does it.\n\n\nAfter."
    assert code == "a = 1\n\nb = 2"
    assert apidoc.split_example("No example here.") == ("No example here.", "")


def test_a_second_args_section_fails_the_page(package, tmp_path):
    root = tmp_path / "twice"
    root.mkdir()
    (root / "__init__.py").write_text('''"""Twice."""


def go(speed: int) -> None:
    """Goes.

    Args:
        speed: How fast.

    Args:
        speed: How fast.
    """
''')
    twice = griffe.load("twice", search_paths=[str(tmp_path)], resolve_aliases=False)
    with pytest.raises(ValueError) as failed:
        apidoc.render("::: twice\n", twice, lambda m: "Twice")
    assert "twice.go: Args: is given twice" in str(failed.value)
    assert apidoc.undescribed(griffe.load("demo", search_paths=[str(tmp_path)], resolve_aliases=False)["add"]) == []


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


def test_a_member_with_one_line_shows_its_declaration_and_that_line(package):
    far = entry(render(package), "{ #far ", "{ #pick ")
    assert far == ('{ #far .api-entry data-kind="function" }\n\n<div class="api-signature" markdown="1">\n\n'
                   "```python\ndef far() -> Far\n```\n\n</div>\n\nOne from the other module.\n\n### `pick` ")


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
    assert '| <a id="limit"></a><code><b>LIMIT</b></code> <sub>read-only</sub> | <code>int</code> | The most there can be. |' in out
    assert '| <a id="maker"></a><code><b>Maker</b></code> | <code>type</code> | A function that fills a box. |' in out
    # The row is the whole entry.
    assert "Maker = Callable" not in out


def test_a_class_lists_its_properties_and_methods(package):
    out = render(package)
    box = entry(out, "### `Box` { #box-class ", "{ #made-class ")
    assert box.startswith('### `Box` { #box-class .api-entry data-kind="class" }\n\n<div class="api-signature" markdown="1">\n\n'
                          "```python\nclass Box\n```")
    assert '| <a id="box-size"></a><code><b>size</b></code> <sub>read-only</sub> | <code>int</code> | How big it is. |' in box
    assert '| <a id="box-lid"></a><code><b>lid</b></code> | <code>bool</code> | Whether it has a lid. |' in box
    assert '| <a id="box-full"></a><code><b>full</b></code> <sub>read-only</sub> | <code>bool</code> | True when full. |' in box
    assert "size: int" not in box
    # Its constructor is undocumented: a plugin never makes one.
    assert "<b>Box</b>(" not in box


def test_a_documented_constructor_is_listed(package):
    out = render(package)
    assert "| <code><b>Made</b>(name: str)</code> | | A new one called `name`. |" in out
    assert ('#### `Made` { #made-__init__ .api-entry data-kind="constructor" }\n\n<div class="api-signature" markdown="1">\n\n'
            "```python\nMade(name: str)\n```\n\n</div>\n\nA new one called `name`.\n") in out


def test_a_typed_dict_lists_its_keys(package):
    out = render(package)
    shape = out[out.index("{ #shape-class "):]
    assert "A plain `dict` with these keys." in shape
    assert '| <a id="shape-sides"></a><code><b>sides</b></code> | <code>int</code> | How many sides. |' in shape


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
    assert out.startswith('### `add` { #add .api-entry data-kind="function" }\n')


def test_a_long_call_in_a_list_breaks_between_its_arguments(package):
    out = render(package)
    assert ('| <code class="pl-call"><span class="pl-arg"><a href="#add"><b>add</b></a>(a: int,</span> '
            '<span class="pl-arg">b: int &#124; None = None,</span> <span class="pl-arg">*,</span> '
            "<span class=\"pl-arg\">c: str = 'x')</span></code> | <code>int</code> | Adds them. |") in out
    assert '| <code><a href="#pick"><b>pick</b></a>(slot: int = ...)</code> |' in out
