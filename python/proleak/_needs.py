"""What a plugin needs from ProLeak on this game version, worked out from its imports.

Each bridge method needs one ProLeak feature (the bridge's GatedFeatures table). Reading the
proleak package's own source gives the features every proleak function reaches; reading a
plugin's source gives what it uses and the event names it writes out. A use counts for what it
reaches (`proleak.chat.say(...)` needs `chat`); a use ProLeak cannot follow (the module passed
around or given to getattr) counts at the grain of its import.
"""
import ast
import hashlib
import json
import os

from . import _runtime

_PACKAGE = os.path.dirname(os.path.abspath(__file__))
_ANY_ACTION = "actions.*"
_api_cache = None


def _bridge_calls(fn):
    """The bridge methods a function calls, the proleak functions it calls, with their literal first argument."""
    bridge, calls = set(), []
    for node in ast.walk(fn):
        if not isinstance(node, ast.Call):
            continue
        f = node.func
        literal = node.args[0].value if node.args and isinstance(node.args[0], ast.Constant) and isinstance(node.args[0].value, str) else None
        if isinstance(f, ast.Attribute) and isinstance(f.value, ast.Call) and isinstance(f.value.func, ast.Attribute) \
                and f.value.func.attr == "bridge":
            bridge.add(f.attr)
        elif isinstance(f, ast.Name):
            calls.append((None, f.id, literal))
        elif isinstance(f, ast.Attribute) and isinstance(f.value, ast.Name):
            calls.append((f.value.id, f.attr, literal))
    return bridge, calls


def _modules():
    """Every proleak module's functions (class methods count for their class), parsed."""
    modules = {}
    for file in sorted(os.listdir(_PACKAGE)):
        if not file.endswith(".py"):
            continue
        with open(os.path.join(_PACKAGE, file), encoding="utf-8") as f:
            tree = ast.parse(f.read())
        funcs = {}
        for node in tree.body:
            if isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef)):
                funcs[node.name] = _bridge_calls(node)
            elif isinstance(node, ast.ClassDef):
                funcs[node.name] = _bridge_calls(node)
        modules[file[:-3]] = (funcs, tree)
    return modules


def _api():
    """{"module": features, "module.function": features} for the whole proleak package."""
    global _api_cache
    if _api_cache is not None:
        return _api_cache
    gated = json.loads(str(_runtime.bridge().GatedFeaturesJson()))
    modules = _modules()
    memo = {}

    def features(mod, name, stack=()):
        key = (mod, name)
        if key in memo:
            return memo[key]
        if key in stack or mod not in modules or name not in modules[mod][0]:
            return set()
        bridge, calls = modules[mod][0][name]
        found = {gated[b] for b in bridge if b in gated}
        for owner, callee, literal in calls:
            target = mod if owner is None else owner.lstrip("_") if owner.lstrip("_") in modules else owner
            reached = features(target, callee, stack + (key,))
            if _ANY_ACTION in reached and literal is not None:
                reached = (reached - {_ANY_ACTION}) | {"actions." + literal}
            found |= reached
        memo[key] = found
        return found

    api = {}
    for mod, (funcs, _) in modules.items():
        whole = set()
        for name in funcs:
            api[f"{mod}.{name}"] = features(mod, name)
            whole |= api[f"{mod}.{name}"]
        api[mod] = whole
    # A module reached as a whole stands for every action its action functions name.
    named = {f for v in api.values() for f in v if f.startswith("actions.") and f != _ANY_ACTION}
    for key in api:
        if _ANY_ACTION in api[key]:
            api[key] = (api[key] - {_ANY_ACTION}) | named
    # The package is what its __init__ imports: the private modules (the Mods menu, the runtime)
    # are ProLeak's own, and a module imported by name only (modes) is reached only that way.
    imported = {alias.name for node in modules.get("__init__", ({}, ast.Module(body=[], type_ignores=[])))[1].body
                if isinstance(node, ast.ImportFrom) and node.level == 1 and node.module is None for alias in node.names}
    api[""] = set().union(*(v for k, v in api.items() if k in imported))
    # What the package's __init__ re-exports from its private modules (on, off).
    for node in modules.get("__init__", ({}, ast.Module(body=[], type_ignores=[])))[1].body:
        if isinstance(node, ast.ImportFrom) and node.level == 1 and node.module:
            for alias in node.names:
                api.setdefault(f"__init__.{alias.asname or alias.name}", api.get(f"{node.module}.{alias.name}", set()))
    _api_cache = api
    return api


_WHOLE = "?"


def _bindings(tree, api):
    """{name: what it is} for every name a plugin file binds from proleak.

    What a name is: "" (the package), a module ("actions"), a function ("actions.hire",
    "__init__.on"), or "?" for a proleak name ProLeak cannot place (counted as the package).
    """
    modules = {k for k in api if "." not in k and k and not k.startswith("_")}
    exports = {k.split(".", 1)[1]: k for k in api if k.startswith("__init__.")}
    bound = {}
    for node in ast.walk(tree):
        if isinstance(node, ast.Import):
            for alias in node.names:
                parts = alias.name.split(".")
                if parts[0] != "proleak":
                    continue
                if alias.asname is None:
                    bound["proleak"] = ""
                else:
                    bound[alias.asname] = "" if len(parts) == 1 else parts[1] if parts[1] in modules else _WHOLE
        elif isinstance(node, ast.ImportFrom) and node.level == 0 and node.module:
            parts = node.module.split(".")
            if parts[0] != "proleak":
                continue
            for alias in node.names:
                name = alias.asname or alias.name
                if len(parts) == 1:
                    if alias.name == "*":
                        bound.update({m: m for m in modules})
                        bound.update({n: q for n, q in exports.items()})
                    elif alias.name in modules:
                        bound[name] = alias.name
                    else:
                        bound[name] = exports.get(alias.name, _WHOLE)
                elif len(parts) == 2 and parts[1] in modules:
                    mod = parts[1]
                    if alias.name == "*":
                        bound.update({k.split(".", 1)[1]: k for k in api if k.startswith(mod + ".") and not k.split(".", 1)[1].startswith("_")})
                    else:
                        bound[name] = f"{mod}.{alias.name}" if f"{mod}.{alias.name}" in api else mod
                else:
                    bound[name] = _WHOLE
    return bound


def _resolve(what, attr, api):
    """What `what.attr` is: a module's function, the package's module or export, or the same grain."""
    if what == "":
        if attr in api and not attr.startswith("_"):
            return attr
        return f"__init__.{attr}" if f"__init__.{attr}" in api else _WHOLE
    if "." not in what and what != _WHOLE:
        return f"{what}.{attr}" if f"{what}.{attr}" in api else what
    return what


def _uses(tree, api):
    """(features, because) for each use of a proleak name: what its attribute chain reaches.

    A name used other than through attributes (passed, stored, given to getattr) counts at the
    grain it was bound.
    """
    bound = _bindings(tree, api)
    if not bound:
        return []
    parents = {}
    for node in ast.walk(tree):
        for child in ast.iter_child_nodes(node):
            parents[child] = node
    found = []
    for node in ast.walk(tree):
        if not isinstance(node, ast.Name) or node.id not in bound or not isinstance(node.ctx, ast.Load):
            continue
        what, at = bound[node.id], node
        while isinstance(parents.get(at), ast.Attribute) and parents[at].value is at:
            at = parents[at]
            what = _resolve(what, at.attr, api)
        features = api[""] if what == _WHOLE else api.get(what, api[""])
        because = "proleak" if what in ("", _WHOLE) else "proleak." + what.replace("__init__.", "")
        found.append((features, because))
    return found


def _events(tree):
    """Event names a plugin writes out: on("unit.died"), proleak.on(...), as a call or a decorator."""
    names = []
    for node in ast.walk(tree):
        if not isinstance(node, ast.Call) or not node.args:
            continue
        f = node.func
        called = f.id if isinstance(f, ast.Name) else f.attr if isinstance(f, ast.Attribute) else None
        arg = node.args[0]
        if called == "on" and isinstance(arg, ast.Constant) and isinstance(arg.value, str):
            names.append(arg.value)
    return names


def api_key():
    """Names this ProLeak's API: its package source and the bridge's feature table. Needs worked
    out under one key stay true until it changes."""
    digest = hashlib.sha256()
    for file in sorted(os.listdir(_PACKAGE)):
        if file.endswith(".py"):
            digest.update(file.encode("utf-8"))
            with open(os.path.join(_PACKAGE, file), "rb") as f:
                digest.update(f.read())
    digest.update(str(_runtime.bridge().GatedFeaturesJson()).encode("utf-8"))
    return digest.hexdigest()


def of_plugin(directory):
    """[{need, because}] for a plugin folder: features its imports reach and events it names.

    Code under `vendor/` is the plugin's dependencies, not its own, and is left out.
    """
    api = _api()
    needs = {}
    for root, dirs, files in os.walk(directory):
        dirs[:] = sorted(d for d in dirs if d not in ("vendor", "__pycache__") and not d.startswith("."))
        for file in sorted(files):
            if not file.endswith(".py"):
                continue
            try:
                with open(os.path.join(root, file), encoding="utf-8") as f:
                    tree = ast.parse(f.read())
            except (OSError, SyntaxError, UnicodeDecodeError):
                continue
            for features, because in _uses(tree, api):
                for feature in sorted(features):
                    needs.setdefault(feature, because)
            for name in _events(tree):
                needs.setdefault(name, f"on('{name}')")
    return [{"need": k, "because": v} for k, v in sorted(needs.items())]
