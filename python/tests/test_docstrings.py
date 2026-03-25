import ast
import importlib
import importlib.util
import inspect
import json
import pathlib
import re

import proleak
import proleak.modes
from proleak._events import Event

_root = pathlib.Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("apidoc", _root / "tools" / "apidoc.py")
apidoc = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(apidoc)

# The public modules, with modes, which has a page of its own.
_MODULES = [*proleak.__all__, "modes"]


def undocumented():
    missing = []
    for modname in _MODULES:
        mod = getattr(proleak, modname)
        items = vars(mod).items() if inspect.ismodule(mod) else [(modname, mod)]
        for name, obj in items:
            if name.startswith("_") or not (inspect.isfunction(obj) or inspect.isclass(obj)):
                continue
            if getattr(obj, "__module__", "").startswith("proleak") and not inspect.getdoc(obj):
                missing.append(f"{modname}.{name}")
    return missing


def test_every_public_name_has_a_docstring():
    assert undocumented() == []


_SPHINX = re.compile(r":(class|func|meth|attr|exc|mod|data):`|``|::$", re.M)
_REF = re.compile(r"\]\[(proleak(?:\.\w+)+)\]")


def all_docstrings():
    """(name, docstring) for the package, every public module and their public members."""
    yield "proleak", inspect.getdoc(proleak) or ""
    for modname in _MODULES:
        mod = getattr(proleak, modname)
        if not inspect.ismodule(mod):
            yield modname, inspect.getdoc(mod) or ""
            continue
        yield modname, inspect.getdoc(mod) or ""
        for name, obj in vars(mod).items():
            if name.startswith("_") or getattr(obj, "__module__", "") != mod.__name__:
                continue
            yield f"{modname}.{name}", inspect.getdoc(obj) or ""
            if inspect.isclass(obj):
                for member, value in vars(obj).items():
                    if not member.startswith("_"):
                        yield f"{modname}.{name}.{member}", inspect.getdoc(value) or ""


_RENDERED_PRIVATE = {"proleak._api.on", "proleak._api.off", "proleak._api.Handler", "proleak._events.Event"}     # on the API index


def resolves(dotted):
    """True when ``dotted`` names a public object the API reference renders."""
    parts = dotted.split(".")
    if any(p.startswith("_") for p in parts) and dotted not in _RENDERED_PRIVATE:
        return False
    parent = obj = importlib.import_module(parts[0])
    for i, part in enumerate(parts[1:], start=1):
        parent = obj
        if hasattr(obj, part):
            obj = getattr(obj, part)
        else:
            try:
                obj = importlib.import_module(".".join(parts[: i + 1]))
            except ImportError:
                return False
    if inspect.ismodule(obj):
        return obj.__name__ == dotted
    if inspect.ismodule(parent):
        return getattr(obj, "__module__", parent.__name__) == parent.__name__
    return True


def test_a_reference_must_name_a_rendered_public_object():
    assert resolves("proleak.world.Unit") and resolves("proleak._api.on")
    assert not resolves("proleak.ui._Page")              # private: the site has no page for it
    assert not resolves("proleak.tasks.threading")       # imported, not defined there


def test_docstrings_use_markdown_not_sphinx_markup():
    assert [name for name, doc in all_docstrings() if _SPHINX.search(doc)] == []


def test_every_cross_reference_names_something():
    # Read the sources, so the docstrings of private classes are checked too.
    root = pathlib.Path(proleak.__file__).parent
    broken = [(path.name, ref) for path in sorted(root.glob("*.py"))
              for ref in _REF.findall(path.read_text()) if not resolves(ref)]
    assert broken == []


def examples():
    """(name, object, code) for each docstring of the reference that gives an example."""
    found = [(name, None, doc) for name, doc in all_docstrings()]
    found += [(f"Event.{m}", v, inspect.getdoc(v) or "") for m, v in vars(Event).items() if not m.startswith("_")]
    found.append(("Event", Event, inspect.getdoc(Event)))
    for name, obj, doc in found:
        code = apidoc.split_example(doc)[1]
        if code:
            yield name, obj if obj is not None else _named(name), code


def _named(dotted):
    parts = dotted.split(".")
    obj = proleak
    for part in parts:
        obj = vars(obj)[part] if part in vars(obj) else getattr(obj, part)
    return obj


def _exists(path):
    """True when ``path`` (``proleak.ui.main_menu.add``) names a member of the API. A module's
    member is looked up in its namespace, so a module that reads the game for it is never run."""
    parts = path.split(".")
    obj = proleak
    for i, part in enumerate(parts[1:], start=2):
        if inspect.ismodule(obj):
            if part in vars(obj) or part in getattr(obj, "__annotations__", {}):
                obj = vars(obj).get(part, None)
                if obj is None:
                    return i == len(parts)          # an annotated module value, such as world.wave
                continue
            try:
                obj = importlib.import_module(".".join(parts[:i]))
            except ImportError:
                return False
        elif not hasattr(obj, part):
            return False
        else:
            obj = getattr(obj, part)
    return True


def _server_events():
    guide = (_root / "docs" / "modes.md").read_text()
    table = guide[guide.index("## Server events"):guide.index("## The game")]
    return set(re.findall(r"^\| `([a-z_.]+)` \|", table, re.M))


def _uses(code):
    """What an example calls: each API path it names, and each event it subscribes to as
    ``(subscriber, event)``."""
    tree = ast.parse(code)
    bound = {}
    for node in ast.walk(tree):
        if isinstance(node, ast.ImportFrom) and (node.module or "").startswith("proleak"):
            for alias in node.names:
                bound[alias.asname or alias.name] = f"{node.module}.{alias.name}"
        elif isinstance(node, ast.Import):
            for alias in node.names:
                if alias.name.startswith("proleak"):
                    bound[alias.asname or alias.name.split(".")[0]] = alias.name if alias.asname else "proleak"

    def path(node):
        if isinstance(node, ast.Name):
            return bound.get(node.id)
        if isinstance(node, ast.Attribute):
            head = path(node.value)
            return f"{head}.{node.attr}" if head else None
        return None

    paths, events = set(bound.values()), []
    for node in ast.walk(tree):
        found = path(node) if isinstance(node, (ast.Name, ast.Attribute)) else None
        if found:
            paths.add(found)
        if isinstance(node, ast.Call) and path(node.func) in ("proleak.on", "proleak.modes.on") and node.args:
            first = node.args[0]
            events.append((path(node.func), first.value if isinstance(first, ast.Constant) else None))
    return paths, events


def test_examples_are_given_where_the_reference_shows_them():
    # A class property's docstring is shown in its row, where an example has no place.
    assert [name for name, obj, _ in examples()
            if not (inspect.ismodule(obj) or inspect.isclass(obj) or callable(obj))] == []
    assert len(list(examples())) > 100


def test_every_example_compiles_and_names_only_what_the_api_has():
    events = {e["name"] for e in json.loads((_root / "catalog" / "events.json").read_text())}
    server = _server_events()
    assert {"unit.died", "wave.started"} <= server
    wrong = []
    for name, _, code in examples():
        compile(code, name, "exec")
        paths, subscribed = _uses(code)
        wrong += [f"{name}: {p}" for p in sorted(paths) if not _exists(p)]
        for subscriber, event in subscribed:
            if event not in (server if subscriber == "proleak.modes.on" else events):
                wrong.append(f"{name}: no event {event!r} for {subscriber}")
    assert wrong == []


def test_the_example_check_finds_a_wrong_name_and_a_wrong_event():
    paths, events = _uses("from proleak import on, world\n\n@on('wave.begun')\ndef f(ev):\n    world.playerz()\n")
    assert "proleak.world.playerz" in paths and not _exists("proleak.world.playerz")
    assert _exists("proleak.world.player") and _exists("proleak.world.wave") and _exists("proleak.ui.main_menu.add")
    assert events == [("proleak.on", "wave.begun")]
