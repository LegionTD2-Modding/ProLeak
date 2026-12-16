#!/usr/bin/env python3
"""Writes docs/api/*.md from proleak.__all__ and the event catalog, and removes the pages of
modules that are gone."""
import inspect
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "python"))
sys.path.insert(0, str(ROOT / "tools"))
OUT = ROOT / "docs" / "api"
# Modules imported by name only: the package does not import them itself.
BY_NAME = ("check", "modes", "stream")
# The page that lists the game events rather than a module's members.
EVENTS = "events"
# Each page's title, as the navigation in mkdocs.yml also names it.
TITLES = {
    "actions": "Player actions", "advanced": "Raw game access", "assets": "Game assets", "camera": "Camera", "chat": "Chat",
    "check": "Checking plugins",
    "data": "Game data", "errors": "Errors", EVENTS: "Game events", "game": "Game state",
    "input": "Mouse and keyboard",
    "log": "Logging", "modes": "Game modes", "plugins": "Plugin lifecycle", "server": "Server kinds",
    "settings": "Plugin settings", "sfx": "Sounds", "store": "Stored values", "stream": "Leak stream",
    "tasks": "Background tasks", "timers": "Timers",
    "ui": "User interface", "world": "World",
}
# Each page's icon in the navigation, from the theme's Material Design icons.
ICONS = {
    "index": "material/api", "actions": "material/cursor-default-click", "advanced": "material/console",
    "assets": "material/image-multiple", "camera": "material/video", "chat": "material/chat",
    "check": "material/clipboard-check",
    "data": "material/database", "errors": "material/alert-circle", EVENTS: "material/lightning-bolt",
    "game": "material/gamepad-square",
    "input": "material/keyboard", "log": "material/text-box-outline", "modes": "material/gamepad-variant",
    "plugins": "material/puzzle", "server": "material/server-network", "settings": "material/tune",
    "sfx": "material/volume-high", "store": "material/database-lock", "stream": "material/access-point",
    "tasks": "material/timer-sand", "timers": "material/timer-outline",
    "ui": "material/view-dashboard", "world": "material/earth",
}


def _front(name):
    return f"---\nicon: {ICONS[name]}\n---\n\n"


def pages():
    import importlib

    import gen_events_doc
    import proleak

    for name in BY_NAME:
        importlib.import_module(f"proleak.{name}")
    modules = [n for n in proleak.__all__ if inspect.ismodule(getattr(proleak, n))] + list(BY_NAME)
    index = ["# API reference", "",
             "Every module imported by a plugin or stream program, the game events, and the event handlers of "
             "the package itself.", "",
             "| Page | Module | Description |", "|---|---|---|"]
    # In the order of their titles, as the navigation lists them.
    for name in sorted(modules + [EVENTS], key=lambda n: TITLES[n].lower()):
        if name == EVENTS:
            index.append(f"| [{TITLES[name]}]({name}.md) | `proleak.on` | {gen_events_doc.SUMMARY} |")
            continue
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
    out[f"{EVENTS}.md"] = _front(EVENTS) + f"# {TITLES[EVENTS]}\n\n" + gen_events_doc.page_body()
    return out


if __name__ == "__main__":
    expected = pages()
    OUT.mkdir(parents=True, exist_ok=True)
    for path in OUT.glob("*.md"):
        if path.name not in expected:
            path.unlink()
    for name, text in expected.items():
        (OUT / name).write_text(text)
