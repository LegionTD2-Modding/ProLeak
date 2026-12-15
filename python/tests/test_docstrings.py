import ast
import importlib
import importlib.util
import inspect
import json
import pathlib
import re

import proleak
import proleak.modes
import proleak.stream
from proleak._events import Event

_root = pathlib.Path(__file__).resolve().parents[2]
_spec = importlib.util.spec_from_file_location("apidoc", _root / "tools" / "apidoc.py")
apidoc = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(apidoc)

# The public modules, with modes and stream, which have pages of their own.
_MODULES = [*proleak.__all__, "modes", "stream"]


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
            yield name, obj, code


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


def _ours(module):
    """Whether a module name is the API's: proleak or a module of it, never another package."""
    return module == "proleak" or module.startswith("proleak.")


def _uses(code):
    """What an example calls: each API path it names, and each event it subscribes to as
    ``(subscriber, event)``."""
    tree = ast.parse(code)
    bound = {}
    for node in ast.walk(tree):
        if isinstance(node, ast.ImportFrom) and _ours(node.module or ""):
            for alias in node.names:
                bound[alias.asname or alias.name] = f"{node.module}.{alias.name}"
        elif isinstance(node, ast.Import):
            for alias in node.names:
                if _ours(alias.name):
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


def _shown_in_a_row(name):
    """Whether a docstring is shown in a table row only: a class's property or key. A module's
    attribute has an entry of its own. Read from the class, so no module attribute is computed."""
    parent, _, member = name.rpartition(".")
    if not parent or parent == "Event":
        return parent == "Event" and not callable(vars(Event).get(member))
    owner = _named(parent)
    return inspect.isclass(owner) and not callable(vars(owner).get(member))


def test_examples_are_given_where_the_reference_shows_them():
    # A class property's docstring is shown in its row, where an example has no place.
    assert [name for name, _, _ in examples() if _shown_in_a_row(name)] == []
    assert len(list(examples())) > 100


def test_the_row_only_check_tells_a_property_from_an_attribute_and_a_method():
    assert _shown_in_a_row("world.Unit.hp")
    assert not _shown_in_a_row("world.Player.fighters") and not _shown_in_a_row("world.player")
    assert not _shown_in_a_row("tasks.loop")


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
    assert _uses("import websockets\nwebsockets.connect()\n") == (set(), [])



_gen_spec = importlib.util.spec_from_file_location("gen_events_doc", _root / "tools" / "gen_events_doc.py")
gen_events = importlib.util.module_from_spec(_gen_spec)
_gen_spec.loader.exec_module(gen_events)


def event_examples():
    """(event, code) for each event's example on the Events pages."""
    hand = gen_events.read_examples((_root / "catalog" / "event-examples.md").read_text())
    for e in json.loads((_root / "catalog" / "events.json").read_text()):
        yield e["name"], hand.get(e["name"]) if e["origin"] == "curated" else gen_events.net_example(e)


def _filters(code):
    """Each `on(...)` call of an example: its event and the field values it filters on."""
    found = []
    for node in ast.walk(ast.parse(code)):
        if isinstance(node, ast.Call) and getattr(node.func, "id", None) == "on" and node.args:
            fields = {k.arg: ast.literal_eval(k.value) for k in node.keywords if k.arg not in ("pre", "priority")}
            found.append((node.args[0].value, fields))
    return found


def test_every_event_example_compiles_and_subscribes_to_its_event_as_on_takes_it():
    from proleak import _catalog
    examples = list(event_examples())
    assert len(examples) > 400
    wrong = []
    for event, code in examples:
        if not code:
            wrong.append(f"{event}: no example")
            continue
        compile(code, event, "exec")
        paths, subscribed = _uses(code)
        wrong += [f"{event}: {p}" for p in sorted(paths) if not _exists(p)]
        if [name for _, name in subscribed] != [event]:
            wrong.append(f"{event}: subscribes to {subscribed}")
        wrong += [f"{event}: {reason}" for name, fields in _filters(code)
                  if (reason := _catalog.refused(name, fields))]
        wrong += [f"{event}: {line!r}" for line in code.splitlines() if len(line) > gen_events.EXAMPLE_WIDTH]
    assert wrong == []


def test_the_event_example_check_finds_a_filter_on_cannot_take():
    from proleak import _catalog
    [(name, fields)] = _filters('from proleak import on\n\n@on("ping.received", pre=True, kinds="help")\ndef f(ev):\n    pass\n')
    assert (name, fields) == ("ping.received", {"kinds": "help"})
    assert _catalog.refused(name, fields) is not None
    assert _catalog.refused("ping.received", {"kind": 3}) is not None
    assert _catalog.refused("ping.received", {"kind": "question"}) is None


_FENCE = re.compile(r"^( *)```python[^\n]*\n(.*?)^\1```", re.M | re.S)


def guide_code():
    """(page:line, code) for each Python block of the guides; the generated pages hold none."""
    for page in sorted((_root / "docs").glob("*.md")):
        text = page.read_text()
        for found in _FENCE.finditer(text):
            line = text.count("\n", 0, found.start()) + 1
            code = "\n".join(l[len(found.group(1)):] for l in found.group(2).splitlines())
            yield f"{page.name}:{line}", code


def test_every_guide_block_compiles_and_names_only_what_the_api_has():
    events = {e["name"] for e in json.loads((_root / "catalog" / "events.json").read_text())}
    server = _server_events()
    blocks = list(guide_code())
    assert len(blocks) >= 40
    wrong = []
    for where, code in blocks:
        try:
            compile(code, where, "exec")
        except SyntaxError as e:
            wrong.append(f"{where}: {e.msg}")
            continue
        paths, subscribed = _uses(code)
        wrong += [f"{where}: {p}" for p in sorted(paths) if not _exists(p)]
        for subscriber, event in subscribed:
            if event is not None and event not in (server if subscriber == "proleak.modes.on" else events):
                wrong.append(f"{where}: no event {event!r} for {subscriber}")
    assert wrong == []


def test_the_guide_check_reads_blocks_inside_tabs_and_admonitions():
    blocks = dict(guide_code())
    whole = next(code for where, code in blocks.items() if where.startswith("first-plugin.md")
                 and "@chat.command" in code and "show_toast" in code)
    assert whole.startswith("from proleak import chat, on, settings, ui, world\n")
    assert any(where.startswith("stream-events.md") and "stream.connect" in code for where, code in blocks.items())


# The widest code line that fits the site's code blocks without scrolling, on a 1280-pixel
# window with both side menus: a guide's block, and an API example (inside its entry's box).
_GUIDE_WIDTH = 76
_EXAMPLE_WIDTH = 76
# A comment padded out to a column: it goes above its line, or two spaces after the code.
_PADDED_COMMENT = re.compile(r"\S {3,}(#|//) ")
_ANY_FENCE = re.compile(r"^( *)```(\w*)[^\n]*\n(.*?)^\1```", re.M | re.S)


def _too_wide(where, code, width):
    found = []
    for n, line in enumerate(code.splitlines(), 1):
        if len(line) > width:
            found.append(f"{where}+{n}: {len(line)} characters")
        if _PADDED_COMMENT.search(line):
            found.append(f"{where}+{n}: a comment padded out to a column")
    return found


def guide_blocks():
    """(page:line, code) for every code block of the guides but the diagrams and file trees."""
    for page in sorted((_root / "docs").glob("*.md")):
        text = page.read_text()
        for found in _ANY_FENCE.finditer(text):
            if found.group(2) in ("mermaid", "tree"):
                continue
            line = text.count("\n", 0, found.start()) + 1
            yield f"{page.name}:{line}", "\n".join(l[len(found.group(1)):] for l in found.group(3).splitlines())


def test_guide_code_fits_its_block_with_comments_next_to_their_code():
    blocks = list(guide_blocks())
    assert len(blocks) > 60
    assert [p for where, code in blocks for p in _too_wide(where, code, _GUIDE_WIDTH)] == []


def test_api_examples_fit_their_block_with_comments_next_to_their_code():
    assert [p for name, _, code in examples() for p in _too_wide(name, code, _EXAMPLE_WIDTH)] == []


def test_the_width_check_finds_a_long_line_and_a_padded_comment():
    assert _too_wide("x", "a = 1  # fine\n" + "b" * 81, 80) == ["x+2: 81 characters"]
    assert _too_wide("x", "a = 1       # padded", 80) == ["x+1: a comment padded out to a column"]
    assert _too_wide("x", "a" * 80, 80) == []
