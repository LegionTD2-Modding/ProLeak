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


def test_a_module_page_opens_with_its_import_its_text_and_its_lists(package):
    out = render(package)
    assert out.startswith("```python\nimport demo\n```\n\nDemo things.\n\nMore about the demo.\n\n| Class | Description |\n")
    order = ["| Class | Description |", "| Exception | Description |", "| Function | Returns | Description |",
             "| Attribute | Type | Description |", "## Classes", "## Exceptions", "## Functions", "## Attributes"]
    assert [out.index(t) for t in order] == sorted(out.index(t) for t in order)


def test_the_classes_come_first_each_with_its_lists_then_its_methods(package):
    out = render(package)
    order = ["## Classes", "{ #box-class ", "| Property | Type | Description |", "| Method | Returns | Description |",
             "{ #box-open ", "{ #made-class ", "## Exceptions", "{ #broke-class ", "## Functions", "{ #add "]
    assert [out.index(o) for o in order] == sorted(out.index(o) for o in order)
    assert "## Values" not in out


def test_every_entry_is_a_block_of_its_kind_and_a_class_holds_its_methods(package):
    out = render(package)
    box = out[out.index('<div class="api-block api-class" markdown="1">\n\n### `Box`'):out.index("{ #made-class ")]
    assert '<div class="api-block api-method" markdown="1">\n\n#### `open(wide)` { #box-open ' in box
    assert box.endswith('    ```\n\n</div>\n\n<div class="api-block api-class" markdown="1">\n\n### `Made` ')
    assert '<div class="api-block api-function" markdown="1">\n\n### `add(a, b, *, c) -> int`' in out
    assert '<div class="api-block api-exception" markdown="1">\n\n### `Broke`' in out
    assert '<div class="api-block api-method" markdown="1">\n\n#### `Made(name)`' in out
    assert "\n---\n" not in out


def test_functions_are_listed_by_their_arguments_names_with_their_return_type(package):
    out = render(package)
    assert '| <code><a href="#add"><b>add</b></a>(a, b, *, c)</code> | <code>int</code> | Adds them. |' in out
    assert '| <code><a href="#gather"><b>gather</b></a>(*parts, **named)</code> | <code>None</code> | Gathers them. |' in out
    assert "_hidden" not in out


def test_a_type_documented_elsewhere_links_to_its_page(package):
    out = render(package)
    assert '<code><a href="#far"><b>far</b></a>()</code> | <code><a href="Other#far-class">Far</a></code>' in out


def entry(out, start, end):
    return out[out.index(start):out.index(end)]


def test_each_entry_is_a_heading_with_its_call_its_kind_its_id_and_its_name_for_the_contents(package):
    out = render(package)
    assert '### `add(a, b, *, c) -> int` { #add .api-entry data-kind="function" data-toc-label="add" }\n\nAdds them.' in out
    assert '#### `open(wide)` { #box-open .api-entry data-kind="method" data-toc-label="open" }\n\n' in out
    assert '### `Box` { #box-class .api-entry data-kind="class" data-toc-label="Box" }\n\n' in out
    assert '### `Broke` { #broke-class .api-entry data-kind="exception" data-toc-label="Broke" }\n\n' in out
    # No declaration repeats the heading.
    assert "```python\ndef " not in out and "```python\nclass " not in out


def test_a_function_is_its_heading_its_text_then_its_arguments_with_their_types(package):
    add = entry(render(package), "{ #add ", "{ #far ")
    assert add.startswith('{ #add .api-entry data-kind="function" data-toc-label="add" }\n\n'
                          "Adds them. Then more words.\n\n| Argument | Type | Default | Description |")
    assert "| <code>a</code> | <code>int</code> | required | The first. |" in add
    assert "| <code>b</code> | <code>int &#124; None</code> | <code>None</code> | The second; None adds nothing. |" in add
    assert "| <code>c</code> | <code>str</code> | <code>'x'</code> | A [box][demo.Box] label. |" in add
    assert "Args:" not in add


def test_the_whole_docstring_shows_under_the_heading(package):
    box = entry(render(package), "{ #box-class ", "{ #made-class ")
    assert '{ #box-class .api-entry data-kind="class" data-toc-label="Box" }\n\nA box. It holds things.\n\nBoxes open and close.\n\n' in box


def test_an_example_closes_the_entry_folded(package):
    add = entry(render(package), "{ #add ", "{ #far ")
    table = add.index("| <code>c</code> |")
    code = add.index('??? example "Example"\n\n    ```python\n    total = add(1, 2)\n\n    labelled = add(1, c="y")\n    ```\n\n</div>')
    assert table < code
    assert "Example:" not in add


def test_a_class_example_comes_last_in_its_group(package):
    box = entry(render(package), "{ #box-class ", "{ #made-class ")
    assert box.index("{ #box-open ") < box.index('??? example "Example"\n\n    ```python\n    Box(None).open(wide=True)\n    ```\n\n</div>')
    assert "Example:" not in box


def test_an_example_is_read_over_its_blank_lines():
    text, code = apidoc.split_example("Does it.\n\nExample:\n    a = 1\n\n    b = 2\n\nAfter.")
    assert text == "Does it.\n\n\nAfter."
    assert code == "a = 1\n\nb = 2"
    assert apidoc.split_example("No example here.") == ("No example here.", "")
    text, code = apidoc.split_example("Does it.\n\nExample:\n    import a\n\n\n    def f():\n        pass\n\nAfter.")
    assert (text, code) == ("Does it.\n\n\nAfter.", "import a\n\n\ndef f():\n    pass")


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


def test_variadic_arguments_are_described_by_their_names(package):
    out = render(package)
    assert "| <code>*parts</code> | <code>str</code> | any number | Each part. |" in out
    assert "| <code>**named</code> | <code>int</code> | any keywords | Each named one. |" in out


def test_a_member_with_one_line_shows_its_heading_and_that_line(package):
    far = entry(render(package), "{ #far ", "{ #pick ")
    assert far.startswith('{ #far .api-entry data-kind="function" data-toc-label="far" }\n\nOne from the other module.\n\n</div>\n')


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
    assert "| <code>slot</code> | <code>int</code> | <code>...</code> | The slot. |" in render(package)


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


LOCK = ':material-lock-outline:{ .pl-read-only title="Read only" }'


def test_attributes_constants_and_type_names_are_listed_then_documented(package):
    out = render(package)
    assert '| <code><a href="#limit"><b>LIMIT</b></a></code> ' + LOCK + ' | <code>int</code> | The most there can be. |' in out
    assert '| <code><a href="#maker"><b>Maker</b></a></code> | <code>type</code> | A function that fills a box. |' in out
    assert ('<div class="api-block api-attribute" markdown="1">\n\n### `LIMIT: int` { #limit .api-entry data-kind="constant" '
            'data-toc-label="LIMIT" }\n\nThe most there can be.\n\n</div>') in out
    assert '### `Maker = Callable[[Box], None]` { #maker .api-entry data-kind="type" data-toc-label="Maker" }' in out


def test_a_class_lists_its_properties_and_methods(package):
    out = render(package)
    box = entry(out, "### `Box` { #box-class ", "{ #made-class ")
    assert '| <a id="box-size"></a><code><b>size</b></code> ' + LOCK + ' | <code>int</code> | How big it is. |' in box
    assert '| <a id="box-lid"></a><code><b>lid</b></code> | <code>bool</code> | Whether it has a lid. |' in box
    assert '| <a id="box-full"></a><code><b>full</b></code> ' + LOCK + ' | <code>bool</code> | True when full. |' in box
    assert '| <code><a href="#box-open"><b>open</b></a>(wide)</code> | <code>None</code> | Opens it. |' in box
    # Its constructor is undocumented: a plugin never makes one.
    assert "<b>Box</b></a>(" not in box


def test_a_documented_constructor_is_listed(package):
    out = render(package)
    assert '| <code><a href="#made-__init__"><b>Made</b></a>(name)</code> |  | A new one called `name`. |' in out
    assert ('#### `Made(name)` { #made-__init__ .api-entry data-kind="constructor" data-toc-label="Made" }\n\n'
            "A new one called `name`.\n\n| Argument |") in out


def test_a_typed_dict_lists_its_keys(package):
    out = render(package)
    shape = out[out.index("{ #shape-class "):]
    assert "A plain `dict` with these keys." in shape
    assert '| <a id="shape-sides"></a><code><b>sides</b></code> | <code>int</code> | How many sides. |' in shape


def test_exceptions_are_listed_apart(package):
    out = render(package)
    assert ('| Exception | Description |\n|---|---|\n'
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
    assert out.startswith('<div class="api-block api-function" markdown="1">\n\n'
                          '### `add(a, b, *, c) -> int` { #add .api-entry data-kind="function" data-toc-label="add" }\n')
