import importlib
import inspect
import re

import proleak


def undocumented():
    missing = []
    for modname in proleak.__all__:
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
    for modname in proleak.__all__:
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


def resolves(dotted):
    parts = dotted.split(".")
    obj = importlib.import_module(parts[0])
    for i, part in enumerate(parts[1:], start=1):
        if hasattr(obj, part):
            obj = getattr(obj, part)
        else:
            try:
                obj = importlib.import_module(".".join(parts[: i + 1]))
            except ImportError:
                return False
    return True


def test_docstrings_use_markdown_not_sphinx_markup():
    assert [name for name, doc in all_docstrings() if _SPHINX.search(doc)] == []


def test_every_cross_reference_names_something():
    broken = [(name, ref) for name, doc in all_docstrings() for ref in _REF.findall(doc) if not resolves(ref)]
    assert broken == []
