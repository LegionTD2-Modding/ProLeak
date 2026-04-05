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
    "actions": "Player actions", "advanced": "Raw game access", "assets": "Game assets", "camera": "Camera", "chat": "Chat",
    "data": "Game data", "errors": "Errors", "game": "Game state", "input": "Mouse and keyboard",
    "log": "Logging", "modes": "Game modes", "plugins": "Plugin lifecycle", "server": "Server kinds",
    "settings": "Plugin settings", "sfx": "Sounds", "store": "Stored values", "tasks": "Background tasks", "timers": "Timers",
    "ui": "User interface", "world": "World",
}
# Each page's icon in the navigation, from the theme's Material Design icons.
ICONS = {
    "index": "material/api", "actions": "material/cursor-default-click", "advanced": "material/console",
    "assets": "material/image-multiple", "camera": "material/video", "chat": "material/chat",
    "data": "material/database", "errors": "material/alert-circle", "game": "material/gamepad-square",
    "input": "material/keyboard", "log": "material/text-box-outline", "modes": "material/gamepad-variant",
    "plugins": "material/puzzle", "server": "material/server-network", "settings": "material/tune",
    "sfx": "material/volume-high", "store": "material/database-lock", "tasks": "material/timer-sand", "timers": "material/timer-outline",
    "ui": "material/view-dashboard", "world": "material/earth",
}


def _front(name):
    return f"---\nicon: {ICONS[name]}\n---\n\n"


def pages():
    import importlib

    import proleak

    for name in BY_NAME:
        importlib.import_module(f"proleak.{name}")
    # In the order of their titles, as the navigation lists them.
    modules = sorted([n for n in proleak.__all__ if inspect.ismodule(getattr(proleak, n))] + list(BY_NAME),
                     key=lambda n: TITLES[n])
    index = ["# API reference", "",
             "Every module a plugin imports, and the event handlers of the package itself.", "",
             "| Page | Module | Description |", "|---|---|---|"]
    for name in modules:
        summary = " ".join((inspect.getdoc(getattr(proleak, name)) or "").split("\n\n")[0].split())
        summary = summary.replace("|", "\\|")
        index.append(f"| [{TITLES[name]}]({name}.md) | `proleak.{name}` | {summary} |")
    # These live in private modules: the package only re-exports on and off.
    index += ["", "## Event handlers", ""]
    for path in ("proleak._api.on", "proleak._api.off", "proleak._api.Handler", "proleak._events.Event"):
        index += [f"::: {path}", ""]
    out = {"index.md": _front("index") + "\n".join(index)}
    for name in modules:
        out[f"{name}.md"] = _front(name) + f"# {TITLES[name]}\n\n::: proleak.{name}\n"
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
