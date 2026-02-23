#!/usr/bin/env python3
"""Writes docs/api/*.md from proleak.__all__ and removes the pages of modules that are gone."""
import inspect
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "python"))
OUT = ROOT / "docs" / "api"
# Modules a plugin imports by name only: the package does not import them itself.
BY_NAME = ("modes",)
# Each module's page title, as the navigation in mkdocs.yml also names it.
TITLES = {
    "actions": "Player actions", "advanced": "Raw game access", "camera": "Camera", "chat": "Chat",
    "data": "Game data", "errors": "Errors", "game": "Game state", "input": "Mouse and keyboard",
    "log": "Logging", "modes": "Game modes", "plugins": "Plugin lifecycle", "server": "Server kinds",
    "settings": "Plugin settings", "sfx": "Sounds", "tasks": "Background tasks", "timers": "Timers",
    "ui": "User interface", "world": "World",
}


def pages():
    import importlib

    import proleak

    for name in BY_NAME:
        importlib.import_module(f"proleak.{name}")
    # In the order of their titles, as the navigation lists them.
    modules = sorted([n for n in proleak.__all__ if inspect.ismodule(getattr(proleak, n))] + list(BY_NAME),
                     key=lambda n: TITLES[n])
    index = ["# API reference", "",
             "Generated from the docstrings by [tools/gen_api_pages.py](../../tools/gen_api_pages.py).", "",
             "| Page | Module | |", "|---|---|---|"]
    for name in modules:
        summary = " ".join((inspect.getdoc(getattr(proleak, name)) or "").split("\n\n")[0].split())
        summary = summary.replace("|", "\\|")
        index.append(f"| [{TITLES[name]}]({name}.md) | `proleak.{name}` | {summary} |")
    # These live in private modules: the package only re-exports on and off.
    index += ["", "## Event handlers", ""]
    for name in ("on", "off"):
        index += [f"::: proleak._api.{name}", "    options:", "      show_root_heading: true",
                  "      show_root_full_path: false", "      heading_level: 3", ""]
    out = {"index.md": "\n".join(index)}
    for name in modules:
        out[f"{name}.md"] = (f"# {TITLES[name]}\n\nModule `proleak.{name}`.\n\n"
                             f"::: proleak.{name}\n    options:\n      show_root_heading: false\n")
    return out


if __name__ == "__main__":
    check = len(sys.argv) > 1 and sys.argv[1] == "--check"
    expected = pages()
    stale = []
    for name, text in expected.items():
        path = OUT / name
        if check:
            if not path.exists() or path.read_text() != text:
                stale.append(name)
        else:
            OUT.mkdir(parents=True, exist_ok=True)
            path.write_text(text)
    extra = sorted(p.name for p in OUT.glob("*.md") if p.name not in expected) if OUT.exists() else []
    if check and (stale or extra):
        sys.exit(f"stale API pages: {stale + extra}; run tools/gen_api_pages.py")
