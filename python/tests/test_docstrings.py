import inspect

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
