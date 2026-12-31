"""Checks a plugin's source against the API, without the game: the events it handles and the
fields it filters them on, the mode messages its two scopes send each other, the click targets,
the functions the game helpers call, and its settings' keys.

Run it on plugin folders:

    python -m proleak.check path/to/my-plugin

ProLeak runs it on each plugin as the plugin loads and logs what it finds as warnings.
"""
from __future__ import annotations

import ast
import os
import re
import sys
from dataclasses import dataclass

from . import _catalog

_KEY = re.compile(r"[a-z][a-z0-9_]*\Z")
_TARGETS = (None, "unit", "ground")
# The game helpers that call a function without arguments.
_NO_ARGUMENTS = ("proleak.game.on_start", "proleak.game.on_end", "proleak.game.on_build_phase",
                 "proleak.game.on_fight_phase")
_ON = ("proleak.on", "proleak._api.on")


@dataclass(frozen=True)
class Problem:
    """One thing the check found: where, and what is wrong."""

    file: str
    """The file, relative to the plugin folder."""
    line: int
    """The line, from 1."""
    message: str
    """What is wrong."""

    def __str__(self):
        return f"{self.file}:{self.line}: {self.message}"


def _names(tree):
    """{local name: what it is from proleak}, such as {"keys": "proleak.input", "on": "proleak.on"}."""
    names = {}
    for node in ast.walk(tree):
        if isinstance(node, ast.Import):
            for alias in node.names:
                if alias.name == "proleak" or alias.name.startswith("proleak."):
                    names[alias.asname or alias.name.split(".")[0]] = alias.name if alias.asname else "proleak"
        elif isinstance(node, ast.ImportFrom) and node.level == 0 and node.module:
            if node.module == "proleak" or node.module.startswith("proleak."):
                for alias in node.names:
                    names[alias.asname or alias.name] = f"{node.module}.{alias.name}"
    return names


def _qualified(node, names):
    """What an expression such as `modes.on` or `proleak.input.click` names, or None."""
    if isinstance(node, ast.Name):
        return names.get(node.id)
    if isinstance(node, ast.Attribute):
        base = _qualified(node.value, names)
        return None if base is None else f"{base}.{node.attr}"
    return None


_NOT_LITERAL = object()


def _literal(node):
    """The value of a literal expression (`3`, `-1`, `"build"`, `None`), else _NOT_LITERAL."""
    try:
        return ast.literal_eval(node)
    except (ValueError, TypeError, SyntaxError, MemoryError, RecursionError):
        return _NOT_LITERAL


def _text(call, index=0):
    """The call's argument at `index` when it is literal text, else None."""
    if len(call.args) > index and isinstance(call.args[index], ast.Constant) and isinstance(call.args[index].value, str):
        return call.args[index].value
    return None


def _positional(fn):
    """How many positional arguments a function needs, and whether it takes any number."""
    args = fn.args
    needed = len(args.posonlyargs) + len(args.args) - len(args.defaults)
    return needed, args.vararg is not None, len(args.posonlyargs) + len(args.args)


class _Plugin:
    def __init__(self):
        self.problems = []
        # (scope, name) -> first place: "told"/"heard" handled, "tell"/"game.tell" sent.
        self.handled = {}
        self.sent = {}
        self.any_handler = set()        # "told"/"heard" when a handler takes every message
        self.any_sent = set()           # "told"/"heard" when a message's name is worked out in code
        self.settings = {}

    def add(self, file, node, message):
        self.problems.append(Problem(file, getattr(node, "lineno", 0), message))

    def event(self, file, call, name, server):
        """A subscription to `name`, with the call's keywords as its filters."""
        what = f"{'modes.on' if server else 'on'}({name!r})"
        spec = _catalog.event(name, server)
        if spec is None:
            self.add(file, call, f"{what}: there is no {'server ' if server else ''}event {name!r}")
            return
        filters = {}
        for kw in call.keywords:
            if kw.arg is None:
                continue
            value = _literal(kw.value)
            if kw.arg == "pre":
                if value is True and spec["post_only"]:
                    self.add(file, call, f"{what}: {name} is raised after the game acts only; leave out pre=True")
                continue
            if kw.arg == "priority":
                continue
            if kw.arg == "mine":
                filters["mine"] = True if value is _NOT_LITERAL else value
                continue
            if kw.arg not in spec["fields"]:
                known = ", ".join(spec["fields"]) or "none"
                self.add(file, call, f"{what}: {name} has no field {kw.arg!r} (its fields: {known})")
            elif value is not _NOT_LITERAL:
                filters[kw.arg] = value
        reason = _catalog.refused(name, filters, server) if filters else None
        if reason is not None:
            self.add(file, call, f"{what}: {reason}")
        message = next((_literal(kw.value) for kw in call.keywords if kw.arg == "message"), _NOT_LITERAL)
        scope = "heard" if server and name == "mode.message" else "told" if not server and name == "mode.told" else None
        if scope is not None:
            if isinstance(message, str):
                self.handled.setdefault((scope, message), (file, call))
            else:
                self.any_handler.add(scope)

    def call(self, file, call, what, names):
        if what in _ON and (name := _text(call)) is not None:
            self.event(file, call, name, server=False)
        elif what == "proleak.modes.on" and (name := _text(call)) is not None:
            self.event(file, call, name, server=True)
        elif what in ("proleak.modes.told", "proleak.modes.heard") and (name := _text(call)) is not None:
            self.handled.setdefault((what.rsplit(".", 1)[1], name), (file, call))
        elif what == "proleak.modes.tell":
            name = _text(call)
            if name is None:
                self.any_sent.add("heard")
            else:
                self.sent.setdefault(("heard", name), (file, call))
        elif what is None and isinstance(call.func, ast.Attribute) and call.func.attr == "tell" and len(call.args) >= 2:
            # game.tell(slot, name, data): the server tells a player's client scope.
            name = _text(call, 1)
            if name is None:
                self.any_sent.add("told")
            else:
                self.sent.setdefault(("told", name), (file, call))
        elif what in ("proleak.input.click", "proleak.input.release"):
            for kw in call.keywords:
                if kw.arg == "on" and _literal(kw.value) not in _TARGETS:
                    self.add(file, call, f"{what[len('proleak.'):]}: on is 'unit', 'ground' or None, not {_literal(kw.value)!r}")
        elif what == "proleak.settings.add" and (key := _text(call)) is not None:
            if not _KEY.match(key):
                self.add(file, call, f"settings.add({key!r}): a key is lowercase letters, digits and _, starting with a letter")
            elif key in self.settings:
                self.add(file, call, f"settings.add({key!r}): the key is declared twice (first at line {self.settings[key]})")
            else:
                self.settings[key] = call.lineno

    def decorated(self, file, fn, names):
        """A function's decorators: what the game helpers and handlers will call it with."""
        for deco in fn.decorator_list:
            target = deco.func if isinstance(deco, ast.Call) else deco
            what = _qualified(target, names)
            needed, varargs, most = _positional(fn)
            if what in _NO_ARGUMENTS and needed > 0:
                self.add(file, fn, f"{fn.name}: @{what[len('proleak.'):]} calls it without arguments, it needs {needed}")
            handler = what in _ON or what in ("proleak.modes.on", "proleak.modes.told", "proleak.modes.heard",
                                             "proleak.input.click", "proleak.input.release", "proleak.input.key", "proleak.input.hover")
            if handler and isinstance(deco, ast.Call) and most == 0 and not varargs:
                self.add(file, fn, f"{fn.name}: its handler is called with the event; take it as an argument (ev)")

    def messages(self):
        """Messages one scope handles that the other never sends, and the reverse."""
        for (scope, name), (file, node) in sorted(self.handled.items(), key=lambda i: (i[1][0], i[1][1].lineno)):
            if (scope, name) not in self.sent and scope not in self.any_sent:
                sender = "modes.tell" if scope == "heard" else "game.tell"
                self.add(file, node, f"{'modes.heard' if scope == 'heard' else 'modes.told'}({name!r}): no {sender}({name!r}) sends it")
        for (scope, name), (file, node) in sorted(self.sent.items(), key=lambda i: (i[1][0], i[1][1].lineno)):
            if (scope, name) not in self.handled and scope not in self.any_handler:
                handler = "modes.heard" if scope == "heard" else "modes.told"
                self.add(file, node, f"{name!r} is sent, but no {handler}({name!r}) handles it")


def check(directory: str) -> list[Problem]:
    """What is wrong in a plugin folder's source, each with its file and line. Code under
    `vendor/` is the plugin's dependencies and is left out. A file that does not parse is one
    problem.

    Args:
        directory: The plugin's folder.

    Example:
        from proleak import check

        for problem in check.check("plugins/my-plugin"):
            print(problem)
    """
    plugin = _Plugin()
    for root, dirs, files in os.walk(directory):
        dirs[:] = sorted(d for d in dirs if d not in ("vendor", "__pycache__", "tests") and not d.startswith("."))
        for file in sorted(files):
            if not file.endswith(".py"):
                continue
            path = os.path.join(root, file)
            rel = os.path.relpath(path, directory)
            try:
                with open(path, encoding="utf-8") as f:
                    tree = ast.parse(f.read(), filename=rel)
            except (OSError, UnicodeDecodeError) as e:
                plugin.problems.append(Problem(rel, 0, f"cannot be read: {e}"))
                continue
            except SyntaxError as e:
                plugin.problems.append(Problem(rel, e.lineno or 0, f"does not parse: {e.msg}"))
                continue
            names = _names(tree)
            if not names:
                continue
            for node in ast.walk(tree):
                if isinstance(node, ast.Call):
                    plugin.call(rel, node, _qualified(node.func, names), names)
                elif isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef)):
                    plugin.decorated(rel, node, names)
    plugin.messages()
    return sorted(set(plugin.problems), key=lambda p: (p.file, p.line, p.message))


def main(argv: list[str] | None = None) -> int:
    """Checks each plugin folder given and prints what it finds. It returns 1 when anything is wrong,
    and 2 when no folder is given.

    Args:
        argv: The plugin folders. None: the command line's arguments.
    """
    folders = sys.argv[1:] if argv is None else argv
    if not folders:
        print("usage: python -m proleak.check PLUGIN_DIR [PLUGIN_DIR ...]", file=sys.stderr)
        return 2
    found = 0
    for folder in folders:
        problems = check(folder)
        for problem in problems:
            print(f"{os.path.join(folder, problem.file)}:{problem.line}: {problem.message}")
        found += len(problems)
    print(f"{found} problem{'s' if found != 1 else ''} in {len(folders)} plugin{'s' if len(folders) != 1 else ''}")
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main())
