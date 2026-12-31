"""Game UI: menu entries, pages built from widgets, popups and toasts, raw HTML panels, black
boards, texts, pictures and boards on the map's ground, and the top bar's waves.

Pages are drawn by the game's own React and components. Everything a plugin creates is
removed when it unloads.
"""
from __future__ import annotations

import itertools
import json
import re
from collections.abc import Callable
from typing import TYPE_CHECKING

from . import _runtime
from .errors import mapped

if TYPE_CHECKING:
    from .world import Unit

_seq = itertools.count(1)
_pages = {}             # "owner/name" -> Page
_menus = {}             # item id -> MenuItem
_popups = {}            # popup id -> (owner, buttons, on_result)
_unit_items = {}        # unit menu entry id -> UnitMenuItem
_shown = {}             # id of an entry in the open unit menu -> (entry id, unit id)


def _send(owner, msg):
    with mapped():
        _runtime.bridge().UiSend(owner, json.dumps(msg))


class State:
    """A value widgets can bind to. Setting `.value` redraws the bound widgets."""

    def __init__(self, value):
        self._value = value
        self._watchers = []     # (page, wid)

    @property
    def value(self) -> object:
        """The value. Setting it redraws the widgets bound to it."""
        return self._value

    @value.setter
    def value(self, v):
        self._value = v
        for page, wid in list(self._watchers):
            page._update(wid, {"value": v})

    def _get(self, owner):
        return self._value

    def _set(self, owner, v):
        self._value = v


class SettingBinding:
    """Binds a widget to one of the plugin's settings (saved, validated against its declaration)."""

    def __init__(self, key):
        self.key: str = key
        """The setting's key."""
        self._watchers = []

    def _get(self, owner):
        from .settings import Settings
        return Settings(owner).get(self.key)

    def _set(self, owner, v):
        from .settings import Settings
        Settings(owner).set(self.key, v)


def state(value: object) -> State:
    """A [State][proleak.ui.State] holding `value`.

    Args:
        value: The value it starts with.

    Example:
        from proleak import ui

        speed = ui.state(2.0)

        def reset():
            # The slider follows.
            speed.value = 2.0

        @ui.page("options")
        def options(p):
            p.add(
                ui.slider("Speed", 1, 5, step=0.5, bind=speed),
                ui.button("Reset", on_click=reset),
            )
    """
    return State(value)


def setting(key: str) -> SettingBinding:
    """Bind a widget to the plugin setting `key`.

    Args:
        key: The setting's key, as [settings.add][proleak.settings.add] declared it.

    Example:
        from proleak import settings, ui

        settings.add("enabled", True, label="Show names")

        @ui.page("options")
        def options(p):
            p.add(ui.toggle("Show names", bind=ui.setting("enabled")))
    """
    return SettingBinding(key)


class Widget:
    """One piece of a page, made by the functions of this module (`text`, `button`, `row`, ...).

    Pass widgets to `p.add(...)` in a page builder, or to a layout such as `row` or `column`.
    """

    def __init__(self, type_, props=None, children=(), on_click=None, on_change=None, bind=None):
        self.type = type_
        self.props = dict(props or {})
        self.children = list(children)
        self.on_click = on_click
        self.on_change = on_change
        self.bind = bind
        self.wid = None

    def _serialise(self, page, owner):
        self.wid = f"{page.id}/{next(_seq)}"
        page._widgets[self.wid] = self
        if self.bind is not None:
            self.props["value"] = self.bind._get(owner)
            self.bind._watchers.append((page, self.wid))
            page._bound.append(self.bind)
        node = {"type": self.type, "wid": self.wid, "props": self.props}
        if self.children:
            node["children"] = [c._serialise(page, owner) for c in self.children]
        return node


def text(s: str) -> Widget:
    """A line of text.

    Args:
        s: The text.
    """
    return Widget("text", {"text": str(s)})


def heading(s: str) -> Widget:
    """A section heading.

    Args:
        s: The heading's text.
    """
    return Widget("heading", {"text": str(s)})


def button(label: str, on_click: Callable[[], None] | None = None, style: str = "standard",
           tone: str | None = None) -> Widget:
    """A button.

    Args:
        label: The button's text.
        on_click: Called without arguments when the player clicks it.
        style: `standard`, `emphasized` or `text` (the game's menu buttons), or `small` (a compact
            button for lists).
        tone: A small button's tone: `primary` (the game's gold button, for the main action),
            `quiet` (dimmed, for secondary actions) or `danger` (red, for an action that removes
            something). None: the plain small button.

    Example:
        from proleak import ui

        def save():
            ui.toast("Saved")

        @ui.page("tools")
        def tools(p):
            close = lambda: ui.close("tools")
            p.add(
                ui.button("Save", on_click=save, style="emphasized"),
                ui.button("Close", on_click=close, style="small", tone="quiet"),
            )
    """
    if style not in ("standard", "emphasized", "text", "small"):
        raise ValueError(f"style must be standard, emphasized, text or small, got {style!r}")
    if tone not in (None, "primary", "quiet", "danger") or (tone is not None and style != "small"):
        raise ValueError(f"tone must be primary, quiet or danger, on a small button, got {tone!r}")
    props = {"label": str(label), "style": style}
    if tone:
        props["tone"] = tone
    return Widget("button", props, on_click=on_click)


def toggle(label: str, bind: State | SettingBinding | None = None,
           on_change: Callable[[bool], None] | None = None) -> Widget:
    """An On/Off toggle, like the game options.

    Args:
        label: The text shown beside the control.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (True or False) when the player changes it.

    Example:
        from proleak import log, ui

        @ui.page("options")
        def options(p):
            def changed(value):
                log.info(f"sounds: {value}")

            p.add(ui.toggle("Sounds", on_change=changed))
    """
    return Widget("toggle", {"label": str(label), "value": False}, on_change=on_change, bind=bind)


def slider(label: str, min: float, max: float, step: float = 1, bind: State | SettingBinding | None = None,  # noqa: A002
           on_change: Callable[[float], None] | None = None) -> Widget:
    """A number slider from `min` to `max`.

    Args:
        label: The text shown beside the control.
        min: The lowest value.
        max: The highest value.
        step: The step between two values.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (a number) when the player changes it.

    Example:
        from proleak import ui

        @ui.page("options")
        def options(p):
            p.add(ui.slider("Size", 0.5, 3, step=0.1, bind=ui.setting("size")))
    """
    return Widget("slider", {"label": str(label), "min": min, "max": max, "step": step, "value": min},
                   on_change=on_change, bind=bind)


def choice(label: str, options: list[str], bind: State | SettingBinding | None = None,
           on_change: Callable[[str], None] | None = None) -> Widget:
    """A drop-down of `options`.

    Args:
        label: The text shown beside the control.
        options: The options, as strings.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (the chosen option) when the player changes it.

    Example:
        from proleak import ui

        @ui.page("options")
        def options(p):
            def picked(mode):
                ui.toast(f"Mode: {mode}")

            p.add(ui.choice("Mode", ["fast", "full"], on_change=picked))
    """
    opts = [str(o) for o in options]
    return Widget("choice", {"label": str(label), "options": opts, "value": opts[0] if opts else ""},
                   on_change=on_change, bind=bind)


def multi(label: str, options: list[str], bind: State | SettingBinding | None = None,
          on_change: Callable[[list[str]], None] | None = None) -> Widget:
    """A drop-down where any number of `options` can be ticked. Its value is the list of ticked
    options.

    Args:
        label: The text shown beside the control.
        options: The options, as strings.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (the list of ticked options) when the player changes
            it.

    Example:
        from proleak import ui

        @ui.page("options")
        def options(p):
            lanes = ui.setting("lanes")
            p.add(ui.multi("Lanes", ["left", "middle", "right"], bind=lanes))
    """
    return Widget("multi", {"label": str(label), "options": [str(o) for o in options], "value": []},
                   on_change=on_change, bind=bind)


def key(label: str, bind: State | SettingBinding | None = None,
        on_change: Callable[[str], None] | None = None) -> Widget:
    """A key binding: click it, then press a key. Its value is the key's Unity name (`"V"`,
    `"F12"`). Escape cancels.

    Args:
        label: The text shown beside the control.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (the key's Unity name) when the player changes it.

    Example:
        from proleak import ui

        @ui.page("options")
        def options(p):
            p.add(ui.key("Show key", bind=ui.setting("show_key")))
    """
    return Widget("key", {"label": str(label), "value": ""}, on_change=on_change, bind=bind)


def color(label: str, bind: State | SettingBinding | None = None,
          on_change: Callable[[str], None] | None = None) -> Widget:
    """A color field showing its `#rrggbb` code. Clicking the code opens a color picker.

    Args:
        label: The text shown beside the control.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (`#rrggbb`) when the player changes it.

    Example:
        from proleak import ui

        @ui.page("options")
        def options(p):
            p.add(ui.color("Tint", bind=ui.setting("tint")))
    """
    return Widget("color", {"label": str(label), "value": "#ffffff"}, on_change=on_change, bind=bind)


def input(label: str, bind: State | SettingBinding | None = None,  # noqa: A001
          on_change: Callable[[str], None] | None = None) -> Widget:
    """A one-line text field that reports on Enter or when it loses focus.

    Args:
        label: The text shown beside the control.
        bind: A [state][proleak.ui.state] or [setting][proleak.ui.setting] the control shows and
            sets. None: it holds its own value.
        on_change: Called with the new value (the text) when the player changes it.

    Example:
        from proleak import chat, ui

        @ui.page("options")
        def options(p):
            p.add(ui.input("Say", on_change=chat.say))
    """
    return Widget("input", {"label": str(label), "value": ""}, on_change=on_change, bind=bind)


def image(src: str) -> Widget:
    """An image from the game's UI files.

    Args:
        src: A path of the game's UI files, such as `hud/img/icons/Gold.png`.
    """
    return Widget("image", {"src": str(src)})


def row(*widgets: Widget, align: str = "start") -> Widget:
    """Widgets side by side.

    Args:
        widgets: The widgets, in order.
        align: `"start"` lines them up from the left, `"end"` against the right, `"split"` from the
            left with the last one against the right.

    Example:
        from proleak import ui, world

        @ui.page("stats")
        def stats(p):
            me = world.me()
            gold = me.gold if me else 0
            refresh = lambda: ui.refresh("stats")
            p.add(
                ui.row(
                    ui.text(f"{gold} gold"),
                    ui.button("Refresh", on_click=refresh, style="small"),
                    align="split",
                )
            )
    """
    if align not in ("start", "end", "split"):
        raise ValueError(f"align must be start, end or split, got {align!r}")
    return Widget("row", {"align": align} if align != "start" else None, children=widgets)


def column(*widgets: Widget) -> Widget:
    """Widgets stacked.

    Args:
        widgets: The widgets, in order.
    """
    return Widget("column", children=widgets)


def group(*widgets: Widget) -> Widget:
    """Widgets stacked in a framed box, one entry of a list.

    Args:
        widgets: The widgets, in order.

    Example:
        from proleak import ui

        @ui.page("history")
        def history(p):
            p.add(ui.group(ui.heading("Wave 5"), ui.text("Leaked 12%")),
                  ui.group(ui.heading("Wave 6"), ui.text("Held")))
    """
    return Widget("group", children=widgets)


def _matches(*rows):
    """The game's match history list (the Mods page's recordings)."""
    return Widget("matches", children=rows)


def _line(s, tone=None):
    """A line of text of the Mods page, in a tone (`warn` orange, `bad` red) or white."""
    props = {"text": str(s)}
    if tone:
        props["tone"] = tone
    return Widget("text", props)


def _fit(name, rows, guess, *widgets, inner=False, even=False):
    """A page of a Mods page list: `widgets` are its `rows` rows (or with `inner`, its one widget's
    children are). Once drawn, the page says how many rows fit its tab without scrolling (op `fit`);
    `guess` while no count was told yet. With `even`, every row is as tall as the tallest seen."""
    props = {"name": str(name), "rows": int(rows), "guess": bool(guess), "inner": bool(inner)}
    if even:
        props["even"] = True
    return Widget("fit", props, children=widgets)


def _help(widget, text):
    """`widget` (a labelled control) with `text` in the "?" tooltip beside its label."""
    widget.props["help"] = str(text)
    return widget


def _subheading(s):
    """A heading inside a section's box, over a part of that section."""
    return Widget("heading", {"text": str(s), "sub": True})


def _hint(text):
    """The game's "?" icon alone (beside a button), `text` its tooltip."""
    return Widget("hint", {"text": str(text)})


def _scroll(*widgets):
    """The part of a Mods page tab that scrolls on its own, filling the rest of the tab (the log)."""
    return Widget("scroll", children=widgets)


def _bar(*widgets):
    """One line of the Mods page over a list: its search, page links, filter and buttons, side by side."""
    return Widget("bar", children=widgets)


def _teams(*teams):
    """The lobby's teams side by side, each column as wide as the others."""
    return Widget("teams", children=teams)


def _team(title, side, *slots):
    """One team of the lobby: its title on a banner in the team's color (`side` is `west` or
    `east`), how many of its slots are taken out of how many, then its slots."""
    if side not in ("west", "east"):
        raise ValueError(f"a team's side is west or east, got {side!r}")
    count = sum(1 for w in slots if w.type == "slot" and w.props["state"] in ("player", "bot"))
    seats = sum(1 for w in slots if w.type == "slot")
    return Widget("team", {"title": str(title), "side": side, "count": count, "seats": seats}, children=slots)


_DROPS = ("player", "bot")


def _small_buttons(buttons):
    """Small buttons from `(label, on_click, tone)`, the tone optional."""
    return [button(b[0], on_click=b[1], style="small", tone=b[2] if len(b) > 2 else None) for b in buttons]


def _slot(number, occupant=None, state="empty", buttons=(), on_join=None, on_drop=None, accepts=_DROPS):
    """One slot of a lobby team, the same height whatever it holds: its occupant (a `_member`,
    `state` `player` or `bot`), or a tile in place of the avatar (`empty` or `locked`) with small
    buttons as `(label, on_click, tone)`. With `on_join`, the empty tile reads Join and calls it
    when clicked. With `on_drop`, the slot takes a card of a kind in `accepts` dragged onto it,
    and `on_drop` is called with the card."""
    if state not in ("empty", "locked", "player", "bot") or (occupant is None) != (state in ("empty", "locked")):
        raise ValueError(f"a slot is empty or locked without an occupant, or a player's or a bot's with one, got {state!r}")
    props = {"number": int(number), "state": state, "join": on_join is not None and state == "empty"}
    if on_drop is not None:
        props.update(drop=True, accepts=[str(a) for a in accepts])
    kids = [occupant] if occupant is not None else _small_buttons(buttons)
    return Widget("slot", props, children=kids, on_click=on_join, on_change=on_drop)


def _pool(title, note, *members, buttons=(), on_drop=None):
    """The lobby's players with no team, in rows of four under the teams: its title, a note, the
    players, and small buttons as `(label, on_click, tone)` in its head. With `on_drop`, a player's
    card dragged onto it calls `on_drop` with the card."""
    props = {"title": str(title), "note": str(note), "empty": not members}
    if on_drop is not None:
        props.update(drop=True, accepts=["player"])
    return Widget("pool", props, children=[*_small_buttons(buttons), *members], on_change=on_drop)


def _member(name, icon, state, tone="neutral", tags=(), buttons=(), drag=None, kind="player"):
    """A lobby player on one line: their avatar, their name with its tags (`Leader`, `You`), their
    state in a tone (as an entry's badge), and a column of small buttons as `(label, on_click,
    tone)`, as wide with no buttons. With `drag`, the card can be dragged onto a slot that accepts
    its `kind` (`player` or `bot`), which receives `drag`."""
    if tone not in _TONES:
        raise ValueError(f"tone must be one of {', '.join(_TONES)}, got {tone!r}")
    props = {"name": str(name), "icon": str(icon), "state": str(state), "tone": tone, "tags": [str(t) for t in tags]}
    if drag is not None:
        props.update(drag=str(drag), kind=kind)
    return Widget("member", props, children=_small_buttons(buttons))


def _chat(lines, on_say, placeholder, most):
    """The lobby chat: its last lines (`name`, `text` and `me` each), oldest first, then a field
    that calls `on_say` with what the player typed on Enter and empties itself. The field takes at
    most `most` characters."""
    shown = [{"name": str(c.get("name", "")), "text": str(c.get("text", "")), "me": bool(c.get("me"))} for c in lines]
    return Widget("chat", {"lines": shown, "placeholder": str(placeholder), "most": int(most)}, on_change=on_say)


def _search(bind, on_change):
    """The search box of a Mods page list: no label, the game's "Search" written in it while empty."""
    return Widget("input", {"label": "", "value": "", "placeholder": "Search"}, on_change=on_change, bind=bind)


def _pager(page, pages, on_go):
    """The page links of a Mods page list, `page` (from 0) of `pages` lit; `on_go` is called with
    the page clicked. Always as wide, whatever the page and however many there are."""
    return Widget("pager", {"page": int(page), "pages": int(pages)}, on_change=on_go)


def _match(game, *widgets):
    """One game of a match history list: `game` holds what the row shows, `widgets` sit under it."""
    return Widget("match", dict(game), children=widgets)


def table(headers: list[str], rows: list[list[str]]) -> Widget:
    """A table of strings.

    Args:
        headers: The column headings.
        rows: The rows, each a list of cells, as strings.

    Example:
        from proleak import data, ui

        @ui.page("waves")
        def waves(p):
            rows = [[w.number, w.name, w.count] for w in data.waves()]
            p.add(ui.table(["Wave", "Name", "Units"], rows))
    """
    return Widget("table", {"headers": [str(h) for h in headers], "rows": [[str(c) for c in r] for r in rows]})


_TONES = ("neutral", "good", "bad", "busy")


def entry(title: str, *lines: str, buttons: list[tuple] = (), badge: str | None = None, tone: str = "neutral",
          author: str | None = None, version: str | None = None, icon: str | None = None, corner: str | None = None) -> Widget:
    """One entry of a list: a framed box with a heading, lines of text and small buttons.

    `author` and `version` close the entry as "By author (vversion)".

    Args:
        title: The entry's heading.
        lines: Lines of text under the heading, empty lines left out.
        buttons: Small buttons, as `(label, on_click)` or `(label, on_click, tone)` with `tone`
            `primary`, `quiet` or `danger`, as for [button][proleak.ui.button].
        badge: A short status shown small beside the title. None: no badge.
        tone: The badge's colour: `neutral`, `good` (green), `bad` (red) or `busy` (amber).
        author: Closes the entry as "By author". None leaves it out.
        version: Added as "(vversion)" after the author.
        icon: An image on the entry's left, framed. `""` keeps the empty frame (so entries with
            and without an image line up), and None leaves the entry without one.
        corner: A short label in the entry's top right corner. None: no label.

    Example:
        from proleak import ui

        @ui.page("saves")
        def saves(p):
            for name in ("first", "second"):
                load = lambda n=name: ui.toast(f"Loading {n}")
                p.add(
                    ui.entry(
                        name.title(),
                        "Saved after wave 10",
                        badge="ok",
                        tone="good",
                        buttons=[("Load", load, "primary")],
                    )
                )
    """
    if tone not in _TONES:
        raise ValueError(f"tone must be one of {', '.join(_TONES)}, got {tone!r}")
    head = heading(title)
    if badge:
        head.props.update(badge=str(badge), tone=tone)
    parts = [head] + [text(line) for line in lines if line]
    if author:
        byline = {"author": str(author)}
        if version:
            byline["version"] = str(version)
        parts.append(Widget("byline", byline))
    if buttons:
        parts.append(row(*[button(b[0], on_click=b[1], style="small", tone=b[2] if len(b) > 2 else None)
                           for b in buttons]))
    box = group(*parts)
    if icon is not None:
        box.props["icon"] = str(icon)
    if corner:
        box.props["corner"] = str(corner)
    return box


_SETTING_KINDS = {"Int": "int", "Float": "float", "Bool": "bool", "String": "string", "Choice": "choice",
                  "Color": "color", "Multi": "multi", "Key": "key"}


def _settings_widgets(specs, binding_for):
    """A form for settings `specs` (as plugin.yml declares them), each bound with `binding_for(key)`."""
    widgets = []
    for s in specs:
        bind = binding_for(s["key"])
        kind = _SETTING_KINDS.get(s["type"], "string")
        if kind == "bool":
            widgets.append(toggle(s["label"], bind=bind))
        elif kind in ("int", "float"):
            low = s.get("min") if s.get("min") is not None else 0
            high = s.get("max") if s.get("max") is not None else 100
            widgets.append(slider(s["label"], low, high, step=1 if kind == "int" else 0.1, bind=bind))
        elif kind == "choice":
            widgets.append(choice(s["label"], s["values"], bind=bind))
        elif kind == "multi":
            widgets.append(multi(s["label"], s["values"], bind=bind))
        elif kind == "key":
            widgets.append(key(s["label"], bind=bind))
        elif kind == "color":
            widgets.append(color(s["label"], bind=bind))
        else:
            widgets.append(input(s["label"], bind=bind))
        for extra in ("subtitle", "help"):
            if s.get(extra):
                widgets[-1].props[extra] = str(s[extra])
        if s.get("default") is not None:
            widgets[-1].props["default"] = s["default"]
    return widgets


def settings_form() -> list[Widget]:
    """Widgets for every setting the calling plugin declares (`settings.add` or plugin.yml), the
    same form the Mods menu shows. Changes are validated and saved like `settings.set`.

    Example:
        from proleak import ui

        @ui.page("settings", title="My plugin")
        def settings_page(p):
            p.add(ui.heading("Settings"), *ui.settings_form())
    """
    owner = _runtime.owner_of()
    for pl in json.loads(str(_runtime.bridge().PluginsJson())):
        if pl.get("id") == owner:
            return _settings_widgets(pl.get("settings", []), setting)
    return []


def tab(label: str, *widgets: Widget, unavailable: str = "") -> Widget:
    """One tab of a page's `tabs` (the builder's `p.tabs(...)`).

    Args:
        label: The tab's title.
        widgets: The tab's content.
        unavailable: When set, the tab shows greyed out with this text as its tooltip, and cannot
            be opened.

    Example:
        from proleak import ui

        @ui.page("stats")
        def stats(p):
            p.tabs(ui.tab("Waves", ui.text("Nothing leaked yet")),
                   ui.tab("Settings", *ui.settings_form()))
    """
    props = {"label": str(label)}
    if unavailable:
        props["unavailable"] = str(unavailable)
    return Widget("tab", props, children=widgets)


def _logo():
    """ProLeak's whole logo, emblem and name, its parts lit in turn as on the tab."""
    return Widget("logo", {})


def _kofi(on_click):
    """The About tab's Ko-fi button, in Ko-fi's colours."""
    return Widget("button", {"label": "Support ProLeak on Ko-fi", "style": "small", "tone": "kofi"}, on_click=on_click)


def _small(label, on_click, tone=None, icon=None, tip=True):
    """A small button of the Mods page, with the tones the public one does not offer (`warn`
    amber, `good` green); with `icon`, the image in place of its label, the label its tooltip
    unless `tip` is False."""
    props = {"label": str(label), "style": "small"}
    if tone:
        props["tone"] = tone
    if icon:
        props["icon"] = str(icon)
        if not tip:
            props["notip"] = True
    return Widget("button", props, on_click=on_click)


def _logo_tab(label, *widgets):
    """The Mods page's last tab: ProLeak's logo at the right end of the bar, `label` its tooltip."""
    return Widget("tab", {"label": str(label), "logo": True}, children=widgets)


class Page:
    """What a page builder receives. Add widgets with `p.add(...)` or `p.tabs(...)`."""

    def __init__(self, owner, name, title, builder):
        self.owner: str = owner
        """The id of the plugin that owns it."""
        self.id: str = f"{owner}/{name}"
        """`"<plugin id>/<name>"`."""
        self.title: str = title or name
        """The title shown above it."""
        self.builder: Builder = builder
        """The function that builds it."""
        self.is_open: bool = False
        """True while the page is shown."""
        self._items = []
        self._widgets = {}
        self._bound = []

    def add(self, *widgets: Widget) -> None:
        """Append widgets to the page.

        Args:
            widgets: The widgets, in order.
        """
        self._items.extend(widgets)

    def tabs(self, *tabs: Widget) -> None:
        """A tab bar of [tab][proleak.ui.tab] widgets.

        Args:
            tabs: The [tab][proleak.ui.tab] widgets, in order.
        """
        self._items.append(Widget("tabs", children=tabs))

    def redraw(self) -> None:
        """Run the builder again and send the page."""
        for b in self._bound:
            b._watchers[:] = [w for w in b._watchers if w[0] is not self]
        self._items, self._widgets, self._bound = [], {}, []
        _runtime.invoke(self.owner, _runtime.bridge().HandlerStopMs(self.owner), self.builder, self)
        root = Widget("column", children=self._items)
        tree = root._serialise(self, self.owner)
        _send(self.owner, {"op": "page.set", "id": self.id, "title": self.title, "tree": tree})

    def _update(self, wid, props):
        if self.is_open and wid in self._widgets:
            self._widgets[wid].props.update(props)
            _send(self.owner, {"op": "widget.update", "page": self.id, "wid": wid, "props": props})

    def _remove(self):
        _pages.pop(self.id, None)
        _send(self.owner, {"op": "page.remove", "id": self.id})


Builder = Callable[[Page], None]
"""A page builder: it gets the [Page][proleak.ui.Page] and adds its widgets."""


def page(name: str, title: str | None = None) -> Callable[[Builder], Builder]:
    """Decorator: `fn(p)` builds the page `name`. Open it with [open][proleak.ui.open] or a menu item.

    Args:
        name: The page's name within the plugin. Registering it again replaces its builder.
        title: The title the page shows. None: `name`.

    Example:
        from proleak import ui, world

        @ui.page("overview", title="Overview")
        def overview(p):
            me = world.me()
            p.add(ui.heading("Your lane"),
                  ui.text(f"{me.value} value" if me else "Not in a game"),
                  ui.button("Refresh", on_click=lambda: ui.refresh("overview")))

        ui.main_menu.add("Overview", page="overview")
    """
    def register(fn):
        _runtime.require_main("ui.page")
        owner = _runtime.owner_of(fn)
        existing = _pages.get(f"{owner}/{name}")
        if existing is not None:
            # The same name again replaces the builder; the page and its ownership stay.
            existing.builder = fn
            existing.title = title or name
            if existing.is_open:
                existing.redraw()
            return fn
        pg = Page(owner, name, title, fn)
        _pages[pg.id] = pg
        _runtime.own(owner, "ui_page", pg._remove)
        return fn
    return register


def _find_page(owner, name):
    pg = _pages.get(f"{owner}/{name}")
    if pg is None:
        raise KeyError(f"{owner} has no page {name!r}")
    return pg


def open(name: str) -> None: # noqa: A001
    """Show the page `name` of the calling plugin.

    Args:
        name: The page's name, as [page][proleak.ui.page] registered it.

    Example:
        from proleak import input, ui

        @input.key("F6")
        def show(ev):
            ui.open("overview")
    """
    _runtime.require_main("ui.open")
    pg = _find_page(_runtime.owner_of(), name)
    pg.redraw()
    pg.is_open = True
    _send(pg.owner, {"op": "page.open", "id": pg.id})


def refresh(name: str) -> None:
    """Run the builder of the calling plugin's page `name` again if it is open.

    Args:
        name: The page's name, as [page][proleak.ui.page] registered it.

    Example:
        from proleak import on, ui

        @on("wave.ended")
        def update(ev):
            # Does nothing while it is closed.
            ui.refresh("overview")
    """
    _runtime.require_main("ui.refresh")
    pg = _find_page(_runtime.owner_of(), name)
    if pg.is_open:
        pg.redraw()


def close(name: str) -> None:
    """Close the page `name` if it is open (back to the launcher).

    Args:
        name: The page's name, as [page][proleak.ui.page] registered it.
    """
    _runtime.require_main("ui.close")
    pg = _find_page(_runtime.owner_of(), name)
    pg._remove()
    _pages[pg.id] = pg


class MenuItem:
    """An entry in the main or in-game menu."""

    def __init__(self, owner, menu, item_id, page_name, on_click):
        self.owner: str = owner
        """The id of the plugin that added it."""
        self.menu: str = menu
        """`"main"` or `"game"`."""
        self.id: str = item_id
        """Its id."""
        self.page: str | None = page_name
        """The page it opens, or None."""
        self.on_click: Callable[[], None] | None = on_click
        """The function it calls, or None."""
        self._token = None

    def remove(self) -> None:
        """Remove the entry."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)

    def _release(self):
        _menus.pop(self.id, None)
        _send(self.owner, {"op": "menu.remove", "menu": self.menu, "id": self.id})


class Menu:
    """The main menu or the in-game menu ([main_menu][proleak.ui.main_menu], [game_menu][proleak.ui.game_menu])."""

    def __init__(self, key):
        self.key = key

    def add(self, label: str, page: str | None = None, on_click: Callable[[], None] | None = None, after: str | None = None,
            before: str | None = None, huge: bool = False, badge: str | None = None) -> MenuItem:
        """Add an entry. By default it goes at the end, above the entries the game keeps last (the
        main menu's promotional tile, a match's exit buttons).

        Args:
            label: The entry's text.
            page: A page of the plugin to open when clicked. Give it or `on_click`.
            on_click: Called without arguments when clicked.
            after: Places the entry after the game's entry of that name (at the end when there is
                none).
            before: Places the entry before the game's entry of that name.
            huge: True draws it as the game's large entries.
            badge: A short text shown small beside the label.

        Example:
            from proleak import ui

            ui.main_menu.add("Overview", page="overview", badge="new")
            ui.game_menu.add("Say hi", on_click=lambda: ui.toast("hi"))
        """
        _runtime.require_main("ui.menu.add")
        if page is None and on_click is None:
            raise ValueError("give page= or on_click=")
        owner = _runtime.owner_of(on_click) if on_click else _runtime.owner_of()
        item = MenuItem(owner, self.key, f"{owner}/menu/{next(_seq)}", page, on_click)
        spec = {"id": item.id, "label": str(label), "huge": bool(huge)}
        if after:
            spec["after"] = str(after)
        if before:
            spec["before"] = str(before)
        if badge:
            spec["badge"] = str(badge)
        _send(owner, {"op": "menu.add", "menu": self.key, "item": spec})
        _menus[item.id] = item
        item._token = _runtime.own(owner, "ui_menu", item._release)
        return item


main_menu: Menu = Menu("main")
"""The game's main menu."""
game_menu: Menu = Menu("game")
"""The menu Escape opens in a game."""


class UnitMenuItem:
    """An entry in the menu a right-click on a unit opens."""

    def __init__(self, owner, item_id, label, on_click, when, alt):
        self.owner: str = owner
        """The id of the plugin that added it."""
        self.id: str = item_id
        """Its id."""
        self.label: str = label
        """Its text."""
        self.on_click: Callable[[Unit], None] = on_click
        """Called with the unit the menu was opened on."""
        self.when: Callable[[Unit], bool] | None = when
        """Decides whether it shows for a unit; None: always."""
        self._alt = bool(alt)
        self._token = None

    @property
    def alt(self) -> bool:
        """True: the entry shows only on Alt + right-click."""
        return self._alt

    @alt.setter
    def alt(self, value):
        self._alt = bool(value)
        if self.id in _unit_items:
            _menu_wanted()

    def remove(self) -> None:
        """Remove the entry."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


class UnitMenu:
    """The menu a right-click on a unit opens ([unit_menu][proleak.ui.unit_menu])."""

    def add(self, label: str, on_click: Callable[[Unit], None], when: Callable[[Unit], bool] | None = None,
            alt: bool | SettingBinding = False) -> UnitMenuItem:
        """Add an entry to the menu a right-click on a unit opens, and return it as a
        [UnitMenuItem][proleak.ui.UnitMenuItem].

        An entry whose `when` raises is left out. Set `item.alt` to change `alt` later. A
        right-click on a unit opens the menu, in place of the game's ping wheel, when at least one
        entry shows for that click.

        Args:
            label: The entry's text.
            on_click: Called with the [Unit][proleak.world.Unit] the menu was opened on.
            when: Called with the unit. The entry shows when it returns True. None: always.
            alt: True shows the entry only on Alt + right-click. Or a boolean
                [setting][proleak.settings.add], which the entry follows.

        Example:
            from proleak import camera, settings, ui

            ui.unit_menu.add("First person", lambda unit: camera.pov(unit))

            def mine(unit):
                return unit.is_mine

            follow = ui.unit_menu.add(
                "Follow", lambda unit: camera.third_person(unit), when=mine
            )
            # Alt + right-click only.
            follow.alt = True

            on_alt = settings.add("on_alt", False, label="Menu on Alt + right-click")
            ui.unit_menu.add("Watch", camera.focus_unit, alt=on_alt)
        """
        _runtime.require_main("ui.unit_menu.add")
        owner = _runtime.owner_of(on_click)
        follows = isinstance(alt, SettingBinding)
        item = UnitMenuItem(owner, f"{owner}/unitmenu/{next(_seq)}", str(label), on_click, when,
                            alt._get(owner) if follows else alt)

        def release():
            if _unit_items.pop(item.id, None) is not None:
                _menu_wanted()

        item._token = _runtime.own(owner, "ui_unit_menu", release)
        _unit_items[item.id] = item
        if follows:
            from .settings import _follow
            _follow(owner, alt.key, lambda value: setattr(item, "alt", value))
        _menu_wanted()
        return item


unit_menu: UnitMenu = UnitMenu()
"""The menu a right-click on a unit opens."""


def _menu_wanted():
    _runtime.bridge().SetUnitMenuWanted(bool(_unit_items), any(not i.alt for i in _unit_items.values()))


def _unit_menu_open(unit_id, x, y, alt):
    """A right-click (Alt + right-click when `alt`) on `unit_id` at `(x, y)` (fractions of the
    screen from its bottom left)."""
    from . import world
    _shown.clear()
    unit = world.unit(unit_id)
    if unit is None:
        return
    items = []
    for item in list(_unit_items.values()):
        if item.alt and not alt:
            continue
        if item.when is not None and not _runtime.run_reported(item.owner, "unit menu filter", item.when, unit):
            continue
        shown_id = f"core/unitmenu/{next(_seq)}"
        _shown[shown_id] = (item.id, unit_id)
        items.append({"id": shown_id, "label": item.label})
    if items:
        _send("core", {"op": "unitmenu.open", "id": f"core/unitmenu/{next(_seq)}", "header": unit.name,
                       "x": float(x), "y": float(y), "items": items})


def _unit_menu_pick(shown_id):
    from . import world
    shown = _shown.pop(shown_id, None)
    item = _unit_items.get(shown[0]) if shown else None
    unit = world.unit(shown[1]) if shown else None
    if item is not None and unit is not None:
        _runtime.run_reported(item.owner, "unit menu", item.on_click, unit)


def popup(title: str, text: str, buttons: tuple[str, ...] = ("OK",), on_result: Callable[[str], None] | None = None) -> None:
    """A modal popup.

    Args:
        title: The popup's title.
        text: Its text, with its line breaks. Stretches marked with
            [chat.colored][proleak.chat.colored] show in their colour. HTML tags show as text.
        buttons: The buttons' labels, in order.
        on_result: Called with the clicked button's label. None: nothing is called.

    Example:
        from proleak import ui

        def answered(label):
            if label == "Yes":
                ui.toast("Cleared")

        ui.popup(
            "Reset?", "Clear all names?", buttons=("Yes", "No"), on_result=answered
        )
    """
    _runtime.require_main("ui.popup")
    owner = _runtime.owner_of(on_result) if on_result else _runtime.owner_of()
    pid = f"{owner}/popup/{next(_seq)}"
    labels = [str(b) for b in buttons]

    def release():
        if _popups.pop(pid, None) is not None:
            _send(owner, {"op": "popup.remove", "id": pid})

    token = _runtime.own(owner, "ui_popup", release)
    _popups[pid] = (owner, labels, on_result, token)
    _send(owner, {"op": "popup", "id": pid, "title": str(title), "text": str(text), "buttons": labels})


def toast(text: str, header: str = "", seconds: float = 4, image: str | None = None) -> None:
    """A short notification in the corner of the screen.

    Args:
        text: The notification's text. Stretches marked with
            [chat.colored][proleak.chat.colored] show in their colour.
        header: A title above the text, none when empty.
        seconds: How long it shows.
        image: In a game, one of the game's HUD images beside the text, as a path under
            `hud/img/`, such as `"icons/Leaked.png"`. Outside a game the notification shows none.

    Example:
        from proleak import on, ui

        @on("wave.started")
        def announce(ev):
            ui.toast(ev.info.name, header=f"Wave {ev.wave}", seconds=6)
    """
    owner = _runtime.owner_of()
    msg = {"op": "toast", "header": str(header), "text": str(text), "seconds": seconds}
    if image is not None:
        msg["image"] = str(image)
    _send(owner, msg)


def _sentence(text):
    """ProLeak's own messages, as the player reads them: starting with a capital letter."""
    text = str(text)
    return text[:1].upper() + text[1:]


def _bind(owner, binding, value):
    """Store a value a player entered; a refused value is shown to the player, not charged to the plugin."""
    try:
        binding._set(owner, value)
    except ValueError as e:
        _send(owner, {"op": "toast", "header": "Not saved", "text": _sentence(e), "seconds": 4})


def _dispatch(owner, msg):
    """Called by the runtime for every message the page sends for `owner`."""
    op = msg.get("op")
    if op == "menu.click":
        item = _menus.get(msg.get("id"))
        if item is None or item.owner != owner:
            return
        if item.on_click:
            _runtime.run_reported(owner, "menu click", item.on_click)
        elif item.page:
            _runtime.run_reported(owner, "menu click", _open_for, owner, item.page)
    elif op == "event":
        pg = _pages.get(msg.get("page"))
        w = pg._widgets.get(msg.get("wid")) if pg else None
        if w is None:
            return
        if msg.get("kind") == "click" and w.on_click:
            _runtime.run_reported(owner, "ui click", w.on_click)
        elif msg.get("kind") == "change":
            value = msg.get("value")
            held = value
            if w.bind is not None:
                _runtime.run_reported(owner, "ui binding", _bind, owner, w.bind, value)
                held = w.bind._get(owner)
            # The page shows what Python holds (a refused setting keeps its old value).
            pg._update(msg.get("wid"), {"value": held})
            if w.on_change:
                _runtime.run_reported(owner, "ui change", w.on_change, value)
    elif op == "modes.play" and owner == "core":
        from . import _mods
        setup = msg.get("setup")
        options = msg.get("options")
        _runtime.run_reported(owner, "mode card", _mods._play_card, str(msg.get("mode", "")), setup if isinstance(setup, dict) else None,
                              options if isinstance(options, dict) else None)
    elif op == "lobby.party.act" and owner == "core":
        from . import _mods
        _runtime.run_reported(owner, "party bar", _mods._party_act, str(msg.get("action", "")), str(msg.get("steam") or ""))
    elif op == "modes.ask_install" and owner == "core":
        from . import _mods
        _runtime.run_reported(owner, "mode card", _mods._ask_install, str(msg.get("mode", "")))
    elif op == "modes.want" and owner == "core":
        from . import _mods
        _runtime.run_reported(owner, "mode cards", _mods._send_cards)
    elif op in ("history.watch", "history.share") and owner == "core":
        # A Watch or Share button on a match history row: the recordings folder's file, by its bare name.
        file = msg.get("file")
        if isinstance(file, str) and file and "/" not in file and "\\" not in file:
            from . import _mods
            if op == "history.watch":
                _runtime.run_reported(owner, "match history", _mods._watch, file)
            else:
                _runtime.run_reported(owner, "match history", _mods._share, file)
    elif op == "hud.click":
        fn = _hud_clicks.get(msg.get("id"), {}).get(msg.get("key"))
        if fn is not None and str(msg.get("id")).startswith(owner + "/"):
            _runtime.run_reported(owner, "hud click", fn)
    elif op == "popup.result":
        entry = _popups.pop(msg.get("id"), None)
        if entry is None or entry[0] != owner:
            return
        _runtime.bridge().Release(entry[3])
        if entry[2]:
            labels = entry[1]
            index = msg.get("index")
            if isinstance(index, int) and 0 <= index < len(labels):
                _runtime.run_reported(owner, "popup", entry[2], labels[index])
    elif op == "js":
        fn = _js_handlers.get((owner, msg.get("evt")))
        if fn:
            _runtime.run_reported(owner, "ui js", fn, msg.get("data"))
    elif op == "unitmenu.pick":
        if owner == "core":
            _unit_menu_pick(msg.get("id"))
    elif op == "page.closed":
        pg = _pages.get(msg.get("page"))
        if pg:
            pg.is_open = False
    elif op == "fit" and owner == "core":
        # How many rows of a Mods page list fit its tab.
        rows = msg.get("rows")
        if isinstance(rows, int) and not isinstance(rows, bool) and rows > 0:
            from . import _mods
            _runtime.run_reported(owner, "list fit", _mods._fitted, str(msg.get("name", "")), rows)
    elif op == "page.shown":
        # Back from a page opened on it showed it again: what changed meanwhile shows.
        pg = _pages.get(msg.get("page"))
        if pg:
            pg.is_open = True
            pg.redraw()


def _open_for(owner, name, tab=None):
    """Opens a page of `owner`'s, on its tab labelled `tab` when it has one."""
    pg = _find_page(owner, name)
    pg.redraw()
    pg.is_open = True
    msg = {"op": "page.open", "id": pg.id}
    if tab is not None:
        msg["tab"] = tab
    _send(owner, msg)


_js_handlers = {}       # (owner, evt) -> fn
_panels = {}            # panel id -> Panel


class Panel:
    """A raw HTML panel owned by a plugin."""

    def __init__(self, owner, pid):
        self.owner: str = owner
        """The id of the plugin that owns it."""
        self.id: str = pid
        """Its id."""
        self._token = None

    def send(self, evt: str, data: object = None) -> None:
        """Deliver `evt` to this plugin's scripts (`api.on(evt, fn)`) and to the panel element as a `proleak` DOM event.

        Args:
            evt: The event's name.
            data: Data that converts to JSON, handed to the handlers.
        """
        _send(self.owner, {"op": "panel.send", "id": self.id, "evt": str(evt), "data": data})

    def remove(self) -> None:
        """Remove the panel now."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


def panel(name: str, html: str, css: str = "", anchor: str = "top-right") -> Panel:
    """Raw HTML in a corner of the screen. Elements with `data-proleak-evt` call [on_js][proleak.ui.on_js] handlers.

    Args:
        name: The panel's name within the plugin. The same name again updates that panel.
        html: The panel's HTML.
        css: CSS for the panel's HTML.
        anchor: Where it sits: `top-left`, `top-right`, `bottom-left`, `bottom-right` or `center`.

    Example:
        from proleak import ui

        html = '<b>Score</b> <button data-proleak-evt="reset">Reset</button>'
        hud = ui.panel(
            "score", html, css="button { color: gold; }", anchor="top-left"
        )

        @ui.on_js("reset")
        def reset(data):
            hud.send("score", 0)
    """
    _runtime.require_main("ui.panel")
    owner = _runtime.owner_of()
    pid = f"{owner}/panel/{name}"
    pnl = _panels.get(pid)
    _send(owner, {"op": "panel.set", "id": pid, "html": str(html), "css": str(css), "anchor": anchor})
    if pnl is None or pnl._token is None:
        # The same name again updates the panel in place and returns the same object.
        pnl = Panel(owner, pid)
        _panels[pid] = pnl

        def release():
            _panels.pop(pid, None)
            _send(owner, {"op": "panel.remove", "id": pid})

        pnl._token = _runtime.own(owner, "ui_panel", release)
    return pnl


def on_js(evt: str, fn: Callable[[object], None] | None = None) -> Callable:
    """Handle `evt` sent by this plugin's panels and scripts (decorator or call).

    Args:
        evt: The event's name, as the panel's `data-proleak-evt` or a script sends it.
        fn: Called with the event's data. None: `on_js` returns a decorator.

    Example:
        from proleak import log, ui

        @ui.on_js("picked")
        def picked(data):
            log.info(f"the panel sent {data}")
    """
    def register(f):
        owner = _runtime.owner_of(f)
        _js_handlers[(owner, str(evt))] = f
        _runtime.own(owner, "ui_js_handler", lambda: _js_handlers.pop((owner, str(evt)), None))
        return f
    return register(fn) if fn is not None else register


class ScriptHandle:
    """A JavaScript file loaded into the game page."""

    def __init__(self, owner, sid):
        self.owner: str = owner
        """The id of the plugin that loaded it."""
        self.id: str = sid
        """Its id."""
        self._token = None

    def send(self, evt: str, data: object = None) -> None:
        """Deliver `evt` to this script's handler (`api.on(evt, fn)`).

        Args:
            evt: The event's name.
            data: Data that converts to JSON, handed to the handler.
        """
        _send(self.owner, {"op": "panel.send", "id": self.id, "evt": str(evt), "data": data})

    def remove(self) -> None:
        """Unload the script (its onUnload callbacks run)."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


def script(path: str) -> ScriptHandle:
    """Load `path` (a .js file inside the plugin folder) into the game page.

    Args:
        path: The `.js` file's path in the plugin's folder.

    Example:
        from proleak import ui

        # A file of the plugin's folder.
        overlay = ui.script("ui/overlay.js")
    """
    import os
    _runtime.require_main("ui.script")
    owner = _runtime.owner_of()
    base = _runtime._plugin_dirs.get(owner)
    full = os.path.realpath(os.path.join(base or "", str(path)))
    if base is None or not full.startswith(os.path.realpath(base) + os.sep):
        raise ValueError(f"{path!r} is not inside the plugin folder")
    import builtins   # this module defines open() for pages
    with builtins.open(full, encoding="utf-8") as f:
        src = f.read()
    handle = ScriptHandle(owner, f"{owner}/script/{next(_seq)}")
    _send(owner, {"op": "script.load", "id": handle.id, "src": src})
    handle._token = _runtime.own(owner, "ui_script", lambda: _send(owner, {"op": "script.unload", "id": handle.id}))
    return handle


class Nameplate:
    """A label floating above a unit. Removed when the unit dies or is sold, or the plugin
    unloads. `alive` tells whether the game still shows it.

    Example:
        from proleak import on, ui

        @on("unit.built")
        def tag(ev):
            if ev.player.is_me:
                plate = ui.nameplate(ev.unit, "new", color="#33ff33")
                plate.set_style(size=1.5)

        @on("wave.started")
        def retag(ev):
            for plate in ui.nameplates():
                plate.set_text(f"wave {ev.wave}")
    """

    def __init__(self, token, owner=None, unit=None, text=""):
        self._token = token
        self.owner: str | None = owner
        """The id of the plugin that owns it."""
        self.unit: int | None = unit
        """The id of the unit it floats above; None for a label at a map point."""
        self.text: str = str(text)
        """Its text."""
        self._bound = {}        # style name -> setting key it follows

    @property
    def alive(self) -> bool:
        """False once the game or the plugin removed the label."""
        return self._token is not None and bool(_runtime.bridge().NameplateAlive(self._token))

    def set_text(self, text: str) -> None:
        """Change the label.

        Args:
            text: The new text.
        """
        with mapped():
            _runtime.bridge().NameplateText(self._token, str(text))
        self.text = str(text)

    def set_style(self, color: str | None = None, size: float | None = None, spacing: float | None = None) -> None:
        """Change the color, size or spacing of the label. `None` keeps the current one.

        Args:
            color: The colour as `"#rrggbb"`.
            size: The size against the default.
            spacing: The gap above the health bar, in the bar's own pixels.
        """
        style = {k: v for k, v in {"color": color, "size": size, "spacing": spacing}.items() if v is not None}
        with mapped():
            _runtime.bridge().NameplateStyle(self._token, json.dumps(style))

    def remove(self) -> None:
        """Remove the label now."""
        if _tags.get((self.owner, self.unit)) is self:
            del _tags[(self.owner, self.unit)]
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


_tags = {}              # (owner, unit) -> Nameplate


def _style_value(owner, value, name, bound):
    """A style argument's value; a `ui.setting(key)` gives the setting's value and is followed."""
    if isinstance(value, SettingBinding):
        bound[name] = value.key
        return value._get(owner)
    return value


def nameplate(unit_id: int, text: str, color: str | SettingBinding | None = None, size: float | SettingBinding = 1.0,
              name_suffix: bool = False, spacing: float | SettingBinding = 16) -> Nameplate:
    """A text label above `unit_id`, one per unit for each plugin.

    Calling it again for the same unit updates that label's text and style and returns it. The
    label scales with the unit's health bar as the camera zooms. With `name_suffix`, the unit
    fighting for a placed fighter in a wave counts as that fighter.

    Args:
        unit_id: The unit's id.
        text: The label's text.
        color: Its colour as `"#rrggbb"`, or a [setting][proleak.ui.setting] it follows. None:
            white.
        size: Its size against the default, or a [setting][proleak.ui.setting] it follows.
        name_suffix: True also shows the text in brackets after the unit's name when the player
            selects it.
        spacing: The gap between the top of the health bar and the bottom of the label, in the bar's
            own pixels (negative moves it down onto the bar), or a [setting][proleak.ui.setting] it
            follows.

    Example:
        from proleak import on, ui

        @on("unit.built")
        def tier(ev):
            if ev.player.is_me:
                tier = f"T{ev.info.tier}"
                ui.nameplate(ev.unit, tier, color="#ffd700", name_suffix=True)
    """
    _runtime.require_main("ui.nameplate")
    owner = _runtime.owner_of()
    unit = int(unit_id)
    bound = {}
    color = _style_value(owner, color, "color", bound)
    size = _style_value(owner, size, "size", bound)
    spacing = _style_value(owner, spacing, "spacing", bound)
    existing = _tags.get((owner, unit))
    if existing is not None and existing.alive:
        if str(text) != existing.text:
            existing.set_text(text)
        existing.set_style(color=color, size=size, spacing=spacing)
        existing._bound = bound
        return existing
    with mapped():
        token = _runtime.bridge().Nameplate(owner, unit, str(text), color or "", float(size),
                                            bool(name_suffix), float(spacing))
    plate = Nameplate(token, owner, unit, text)
    plate._bound = bound
    _tags[(owner, unit)] = plate
    return plate


def nameplates(unit: int | None = None) -> list[Nameplate]:
    """The calling plugin's labels the game still shows, or only the one on `unit`.

    Args:
        unit: A unit's id. None: every label of the plugin.

    Example:
        from proleak import on, ui

        @on("wave.ended")
        def clear(ev):
            for plate in ui.nameplates():
                plate.remove()
    """
    owner = _runtime.owner_of()
    live = []
    for key, plate in list(_tags.items()):
        if key[0] != owner or (unit is not None and key[1] != int(unit)):
            continue
        if plate.alive:
            live.append(plate)
        else:
            del _tags[key]
    return live


def _setting_changed(owner, key, value):
    """Restyle the labels that follow setting `key` of `owner`."""
    for tag_key, plate in list(_tags.items()):
        if tag_key[0] != owner:
            continue
        if not plate.alive:
            del _tags[tag_key]
            continue
        style = {name: value for name, k in plate._bound.items() if k == key}
        if style:
            _runtime.run_reported(owner, "nameplate setting", lambda p=plate, st=style: p.set_style(**st))


def world_text(x: float, z: float, text: str, color: str | None = None, size: float = 1.0) -> Nameplate:
    """A text label at map point `(x, z)`. Returns a [Nameplate][proleak.ui.Nameplate].

    Args:
        x: The map point's x.
        z: The map point's z.
        text: The label's text.
        color: Its colour as `"#rrggbb"`. None: white.
        size: Its size against the default.

    Example:
        from proleak import on, ui

        @on("ping.received")
        def label(ev):
            ui.world_text(ev.x, ev.z, ev.sender.name, color="#ffd700")
    """
    _runtime.require_main("ui.world_text")
    owner = _runtime.owner_of()
    with mapped():
        return Nameplate(_runtime.bridge().WorldText(owner, float(x), float(z), str(text), color or "", float(size)),
                         owner, None, text)


_ground = {}            # (owner, name) -> GroundMark


class GroundMark:
    """A text, picture or black board lying on the map's ground, from
    [ground_text][proleak.ui.ground_text], [ground_image][proleak.ui.ground_image] or
    [ground_board][proleak.ui.ground_board].

    It keeps its place and size on the ground as the camera moves or zooms, in every view and in
    every pane of the overview, over the units. It goes when the plugin removes it, when the player
    leaves the game, or when the plugin unloads. `alive` tells whether it still lies there.

    Example:
        from proleak import on, ui

        @on("wave.started")
        def mark(ev):
            sign = ui.ground_text("wave", 0, 0, f"Wave {ev.wave}", width=8, depth=2)
            sign.move(0, 4)
    """

    def __init__(self, token, owner, name, kind):
        self._token = token
        self.owner: str = owner
        """The id of the plugin that owns it."""
        self.name: str = name
        """Its name within the plugin."""
        self.kind: str = kind
        """`"text"`, `"image"`, `"board"` or `"line"`."""

    @property
    def alive(self) -> bool:
        """False once the game or the plugin removed the mark."""
        return self._token is not None and bool(_runtime.bridge().GroundMarkAlive(self._token))

    def move(self, x: float, z: float) -> None:
        """Move the mark's centre to another map point. A line follows its ends: lay it again with
        [ground_line][proleak.ui.ground_line] to change them.

        Args:
            x: The map point's x.
            z: The map point's z.
        """
        if self.kind == "line":
            raise ValueError("a ground line follows its ends: lay it again to change them")
        with mapped():
            _runtime.bridge().GroundMarkMove(self._token, float(x), float(z))

    def remove(self) -> None:
        """Take the mark off the ground now."""
        if _ground.get((self.owner, self.name)) is self:
            del _ground[(self.owner, self.name)]
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


def _ground_mark(where, name, kind, x, z, width, depth, opacity, data):
    _runtime.require_main(where)
    owner = _runtime.owner_of()
    key = (owner, str(name))
    old = _ground.get(key)
    with mapped():
        token = _runtime.bridge().GroundMark(owner, kind, float(x), float(z), float(width), float(depth), float(opacity),
                                             json.dumps(data))
    if old is not None:
        old.remove()
    mark = GroundMark(token, owner, str(name), kind)
    _ground[key] = mark
    return mark


def ground_text(name: str, x: float, z: float, text: str, *, width: float = 4.0, depth: float = 1.0,
                color: str | None = None, size: float = 1.0, opacity: float = 1.0) -> GroundMark:
    """Write `text` on the map's ground, centred on `(x, z)`. Returns a [GroundMark][proleak.ui.GroundMark].

    The text lies in a `width` by `depth` rectangle of the ground (in map units, a cell of the build
    grid being 1), its top toward the far side of the map, and keeps that size as the camera zooms.
    Calling it again with the same name replaces that mark.

    Args:
        name: The mark's name within the plugin.
        x: The centre's x on the map.
        z: The centre's z on the map.
        text: The text, at most 200 characters, shown as text (never as markup).
        width: The rectangle's width in map units, above 0 and at most 64.
        depth: The rectangle's depth in map units, above 0 and at most 64. The text's height is
            two thirds of it at size 1.
        color: The colour as `"#rrggbb"`. None: white.
        size: The text's height against the default, above 0 and at most 4.
        opacity: From 0 (unseen) to 1 (solid).

    Example:
        from proleak import on, ui

        @on("ping.received")
        def label(ev):
            mark = f"ping-{ev.sender.slot}"
            ui.ground_text(mark, ev.x, ev.z, ev.sender.name, color="#ffd700")
    """
    return _ground_mark("ui.ground_text", name, "text", x, z, width, depth, opacity,
                        {"text": str(text), "color": color, "size": float(size)})


def ground_image(name: str, x: float, z: float, image: str | None = None, *, file: str | None = None,
                 width: float = 1.0, depth: float = 1.0, opacity: float = 1.0) -> GroundMark:
    """Lay a picture on the map's ground, centred on `(x, z)`. Returns a [GroundMark][proleak.ui.GroundMark].

    The picture is one of the game's HUD images (`image`, such as a unit's icon from
    [proleak.data][proleak.data]) or a PNG or JPG of at most 2 MB in the plugin's folder
    (`file`). It fills a `width` by `depth` rectangle of the ground. Calling it again with the
    same name replaces that mark.

    Args:
        name: The mark's name within the plugin.
        x: The centre's x on the map.
        z: The centre's z on the map.
        image: A path inside the game's HUD images, such as `"icons/Crab.png"`.
        file: A path inside the plugin's folder, in place of `image`.
        width: The rectangle's width in map units, above 0 and at most 64.
        depth: The rectangle's depth in map units, above 0 and at most 64.
        opacity: From 0 (unseen) to 1 (solid).

    Example:
        from proleak import on, ui

        @on("ping.received")
        def flag(ev):
            ui.ground_image("flag", ev.x, ev.z, file="pics/flag.png", width=2)
    """
    if (image is None) == (file is None):
        raise ValueError("a ground image is either a game image or a file of the plugin")
    data = {"image": str(image)} if image is not None else {"file": str(file)}
    return _ground_mark("ui.ground_image", name, "image", x, z, width, depth, opacity, data)


def ground_board(name: str, x: float, z: float, columns: list[str], rows: list[list[object]], *, width: float = 8.0,
                 row_depth: float = 0.5, opacity: float = 1.0) -> GroundMark:
    """Lay a black board on the map's ground, centred on `(x, z)`. Returns a [GroundMark][proleak.ui.GroundMark].

    The board has a row of column titles, then `rows`. Each row takes `row_depth` map units of
    the ground. Calling it again with the same name replaces that mark.

    Args:
        name: The mark's name within the plugin.
        x: The centre's x on the map.
        z: The centre's z on the map.
        columns: The titles, 1 to 16.
        rows: At most 24 rows, each a list of cells: a value, or `{"text": ..., "color": "#rrggbb"}`.
            A cell's text is at most 40 characters.
        width: The board's width in map units, above 0 and at most 64.
        row_depth: Each row's depth in map units.
        opacity: From 0 (unseen) to 1 (solid).

    Example:
        from proleak import on, ui

        @on("wave.ended")
        def tally(ev):
            leaked = {"text": "12%", "color": "#ff3333"}
            ui.ground_board("tally", 0, 10, ["Wave", "Leaked"], [[ev.wave, leaked]])
    """
    rows = [list(r) for r in rows]
    data = {"columns": [str(c) for c in columns], "rows": [[_cell(c) for c in r] for r in rows]}
    return _ground_mark("ui.ground_board", name, "board", x, z, width, (len(rows) + 1) * float(row_depth), opacity, data)


def ground_line(name: str, start: Unit | int | tuple[float, float], end: Unit | int | tuple[float, float] | str, *,
                color: str = "#ffcc00", width: float = 0.08, opacity: float = 1.0,
                avoid_walls: bool = False) -> GroundMark:
    """Lay a line on the map's ground from `start` to `end`. Returns a [GroundMark][proleak.ui.GroundMark].

    Each end is a unit (a [Unit][proleak.world.Unit] or its id) or a map point `(x, z)`. `end`
    may also be `"target"` (the unit that `start` attacks) or `"mouse"` (the unit or the point of the
    ground under the mouse). The line follows its units as they walk, and its far end follows the
    target or the mouse. It lies under the units, as the game's name cards do. It hides while an end
    is missing (a unit dead or not shown, no target, the mouse over the HUD) and shows again once the
    end is back. Calling it again with the same name replaces that line.

    Args:
        name: The line's name within the plugin.
        start: Where it starts: a unit or a map point.
        end: Where it ends: a unit, a map point, `"target"` when `start` is a unit, or `"mouse"`.
        color: The colour as `"#rrggbb"`.
        width: How wide it is in map units, above 0 and at most 64.
        opacity: From 0 (unseen) to 1 (solid).
        avoid_walls: False: a straight line. True: the path `start` walks around the map's walls
            under an [order_move][proleak.modes.Unit.order_move] or
            [order_attack][proleak.modes.Unit.order_attack] with `avoid_walls=True`, for its size
            and whether it flies. The line hides while its end is out of the unit's reach (see
            [Unit.can_reach][proleak.world.Unit.can_reach]).

    Example:
        from proleak import timers, ui, world

        @timers.every(0.2)
        def aim():
            chosen = world.selected()
            if chosen:
                ui.ground_line("aim", chosen[0], "target", color="#ff4040")
    """
    def side(value, key, target):
        if target and value in ("target", "mouse"):
            return {value: True}
        if isinstance(value, tuple) and len(value) == 2:
            return {"x": float(value[0]), "z": float(value[1])}
        if isinstance(value, int) and not isinstance(value, bool):
            return {"unit": int(value)}
        if hasattr(value, "id") and isinstance(value.id, int):
            return {"unit": int(value.id)}
        kinds = 'a unit, a map point (x, z), "target" or "mouse"' if target else "a unit or a map point (x, z)"
        raise ValueError(f"a ground line's {key} is {kinds}")

    data = {"from": side(start, "start", False), "to": side(end, "end", True), "color": color}
    if avoid_walls:
        data["walls"] = True
    return _ground_mark("ui.ground_line", name, "line", 0.0, 0.0, width, width, opacity, data)


def _cell(value):
    if isinstance(value, dict):
        return {"text": "" if value.get("text") is None else str(value.get("text")), "color": value.get("color")}
    return "" if value is None else str(value)


class UnitPanel:
    """A unit's panel as the game showed it when it was kept, from [unit_panel][proleak.ui.unit_panel]."""

    def __init__(self, token, unit_id):
        self._token = token
        self.unit_id: int = unit_id
        """The unit it was kept from."""

    def show(self) -> None:
        """Shows it in the game's unit panel (top left), as the game shows a selected unit's: its
        portrait, name, life, mana, attack, defence, abilities and buffs as they were. The unit
        need not be in the game any more. Selecting a unit shows that one in its place."""
        with mapped():
            _runtime.bridge().UnitPanelShow(self._token)

    def release(self) -> None:
        """Forgets it, as unloading the plugin does too."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


def unit_panel(unit: Unit | int, *, follow: bool = False) -> UnitPanel | None:
    """Keeps the game's unit panel for `unit` as it is now, to show it again later with
    [UnitPanel.show][proleak.ui.UnitPanel.show]. None when the game does not hold the unit now.

    A panel that follows its unit is taken again as the unit dies or the game hides it for good
    (sold, removed, gone at the end of a fight), so it shows the unit as it last was in the game.
    That last take costs the game a few milliseconds in the frame the unit leaves, for each panel
    following it.

    Args:
        unit: The unit, as a [Unit][proleak.world.Unit] or its id.
        follow: True: taken again as the unit leaves the game. False: kept as it is now.

    Example:
        from proleak import on, ui, world

        kept = {}

        @on("unit.spawned")
        def keep(ev):
            kept[ev.unit.id] = ui.unit_panel(ev.unit)
    """
    _runtime.require_main("ui.unit_panel")
    unit_id = unit if isinstance(unit, int) else unit.id
    with mapped():
        token = int(_runtime.bridge().UnitPanelTake(_runtime.owner_of(), int(unit_id), bool(follow)))
    return None if token == 0 else UnitPanel(token, int(unit_id))


def right_click_pings(on: bool) -> None:
    """Whether the game's right click pings the map, as the player's option says (True), or never
    (False), for a plugin whose right click does something else. False holds until the plugin
    calls again with True or unloads, and the player's option is left as it is.

    Args:
        on: False: a right click never pings. True: the player's option again.

    Example:
        from proleak import on, ui

        @on("game.started")
        def orders(ev):
            ui.right_click_pings(False)
    """
    _runtime.require_main("ui.right_click_pings")
    owner = _runtime.owner_of()
    token = _pings.pop(owner, None)
    if token is not None:
        _runtime.bridge().Release(token)
    if not on:
        with mapped():
            _pings[owner] = int(_runtime.bridge().PingsHold(owner))


# Each plugin's hold on the game's right-click pings.
_pings: dict[str, int] = {}


def hide_unit_panel() -> None:
    """Closes the game's unit panel when it shows one from [UnitPanel.show][proleak.ui.UnitPanel.show]
    and the player has selected no unit since."""
    _runtime.require_main("ui.hide_unit_panel")
    with mapped():
        _runtime.bridge().UnitPanelHide()


def ground_marks() -> list[GroundMark]:
    """The calling plugin's marks still lying on the ground.

    Example:
        from proleak import on, ui

        @on("wave.started")
        def clear(ev):
            for mark in ui.ground_marks():
                mark.remove()
    """
    owner = _runtime.owner_of()
    live = []
    for key, mark in list(_ground.items()):
        if key[0] != owner:
            continue
        if mark.alive:
            live.append(mark)
        else:
            del _ground[key]
    return live


_Anchors = ("top-left", "top", "top-right", "left", "center", "right", "bottom-left", "bottom", "bottom-right")
_boards = {}            # board id -> Board


class Board:
    """A black board on the screen, from [board][proleak.ui.board], drawn as ProLeak draws its
    own boards when a game is watched.

    Example:
        from proleak import on, ui

        score = ui.board("score", ["Player", "Kills"], [])

        @on("wave.ended")
        def update(ev):
            score.set(rows=[["You", ev.wave]])
    """

    def __init__(self, owner, name):
        self.owner: str = owner
        """The id of the plugin that owns it."""
        self.name: str = name
        """Its name within the plugin."""
        self.id: str = f"{owner}/board/{name}"
        """Its id on the page."""
        self._token = None
        self._state = {}

    def _send(self):
        _send(self.owner, dict(self._state, op="board.set", id=self.id))

    def set(self, columns: list[object] | None = None, rows: list[list[object]] | None = None) -> None:
        """Change the columns or rows. None keeps the current ones.

        Args:
            columns: The new columns (see [board][proleak.ui.board]).
            rows: The new rows.
        """
        if columns is not None:
            self._state["columns"] = _columns(columns)
        if rows is not None:
            self._state["rows"] = [[_cell(c) for c in r] for r in rows]
        self._send()

    def move(self, x: float | None = None, y: float | None = None, anchor: str | None = None, pane: int | None = None) -> None:
        """Place the board elsewhere. None keeps the current value.

        Args:
            x: The point's x, from 0 (left) to 1 (right) of the screen or pane.
            y: The point's y, from 0 (top) to 1 (bottom) of the screen or pane.
            anchor: Which point of the board sits there (see [board][proleak.ui.board]).
            pane: The pane of the watched game's overview it is placed in.
        """
        self._state.update(_place(self._state["x"] if x is None else x, self._state["y"] if y is None else y,
                                  self._state["anchor"] if anchor is None else anchor,
                                  self._state["pane"] if pane is None else pane))
        self._send()

    def remove(self) -> None:
        """Remove the board now."""
        if self._token is not None:
            token, self._token = self._token, None
            _runtime.bridge().Release(token)


def _columns(columns):
    out = []
    for c in columns:
        if isinstance(c, dict):
            out.append({"title": str(c.get("title", "")), "width": c.get("width"), "align": c.get("align", "center")})
        else:
            out.append(str(c))
    return out


def _place(x, y, anchor, pane):
    x, y = float(x), float(y)
    if not (0 <= x <= 1 and 0 <= y <= 1):
        raise ValueError("a board's x and y are fractions from 0 to 1")
    if anchor not in _Anchors:
        raise ValueError(f"a board's anchor is one of {', '.join(_Anchors)}")
    if pane is not None and (isinstance(pane, bool) or not isinstance(pane, int) or pane < 0):
        raise ValueError("a board's pane is a pane's index, from 0")
    return {"x": x, "y": y, "anchor": anchor, "pane": pane}


def board(name: str, columns: list[object], rows: list[list[object]], *, x: float = 0.5, y: float = 0.5,
          anchor: str = "center", pane: int | None = None) -> Board:
    """A black board on the screen: a row of column titles over `rows`. Returns a [Board][proleak.ui.Board].

    `x` and `y` place the board as fractions of the screen, or of one pane of the overview while a
    game is watched. The panes count from 0: a 2v2 overview has its left half then its right half,
    and a 4v4 one its top-left, bottom-left, top-right and bottom-right quarters, a side showing
    its king taking one half in place of its two quarters. A pane that is not shown means the
    whole screen. `anchor` says which point of the board sits there. Every cell is shown as text.
    Calling it again with the same name replaces that board.

    Args:
        name: The board's name within the plugin.
        columns: The columns: a title, or `{"title": ..., "width": pixels, "align": "left" | "center" | "right"}`.
        rows: The rows, each a list of cells: a value, or `{"text": ..., "color": "#rrggbb"}`.
        x: The point's x, from 0 (left) to 1 (right).
        y: The point's y, from 0 (top) to 1 (bottom).
        anchor: `top-left`, `top`, `top-right`, `left`, `center`, `right`, `bottom-left`,
            `bottom` or `bottom-right`.
        pane: The overview's pane it is placed in. None: the whole screen.

    Example:
        from proleak import ui

        leaked = {"title": "Leaked", "align": "right"}
        rows = [[1, "0%"], [2, {"text": "12%", "color": "#ff3333"}]]
        ui.board("tally", ["Wave", leaked], rows, x=0.5, y=0, anchor="top", pane=0)
    """
    _runtime.require_main("ui.board")
    owner = _runtime.owner_of()
    bid = f"{owner}/board/{name}"
    brd = _boards.get(bid)
    if brd is None or brd._token is None:
        brd = Board(owner, str(name))
    brd._state = dict(_place(x, y, anchor, pane), columns=_columns(columns), rows=[[_cell(c) for c in r] for r in rows])
    brd._send()
    if brd._token is None:
        _boards[bid] = brd

        def release():
            _boards.pop(bid, None)
            _send(owner, {"op": "board.remove", "id": bid})

        brd._token = _runtime.own(owner, "ui_board", release)
    return brd


_waves = {}             # owner -> release token


def waves_bar(expanded: bool = False, labels: dict[int, object] | None = None, color: str | None = None) -> None:
    """Show every wave of the game on the top bar, and put a short text on some waves.

    It works in every game. The plugin's wish holds until it calls again or the game is left.
    `waves_bar()` with no argument gives the bar back to the game. Each plugin's texts take their
    own line on the wave.

    Args:
        expanded: True shows every wave of the game in place of the game's five.
        labels: A text for some waves, by wave number: at most 12 characters each, shown as text.
        color: The texts' colour as `"#rrggbb"`. None: white.

    Example:
        from proleak import on, ui

        sent = {}

        @on("wave.ended")
        def tally(ev):
            sent[ev.wave] = f"+{ev.wave * 10}"
            ui.waves_bar(expanded=True, labels=sent, color="#33ff33")
    """
    _runtime.require_main("ui.waves_bar")
    owner = _runtime.owner_of()
    shown = {}
    for wave, text in (labels or {}).items():
        if isinstance(wave, bool) or not isinstance(wave, int) or not 1 <= wave <= 99:
            raise ValueError("a wave label's key is a wave number")
        shown[str(wave)] = str(text)[:12]
    _send(owner, {"op": "waves.set", "id": f"{owner}/waves", "expanded": bool(expanded), "labels": shown, "color": color})
    if owner not in _waves:
        def release():
            _waves.pop(owner, None)
            _send(owner, {"op": "waves.set", "id": f"{owner}/waves", "expanded": False, "labels": {}})

        _waves[owner] = _runtime.own(owner, "ui_waves", release)


# The HUD additions: each plugin's release token by id, and its buttons' functions by id and key.
_hud = {}
_hud_clicks: dict[str, dict[str, Callable[[], None]]] = {}


def _hud_set(owner, msg, clear):
    """Sends a HUD addition and, the first time, arranges its removal when the plugin unloads."""
    hud_id = msg["id"]
    _send(owner, msg)
    if hud_id not in _hud:
        def release():
            _hud.pop(hud_id, None)
            _hud_clicks.pop(hud_id, None)
            _send(owner, dict(clear, id=hud_id))

        _hud[hud_id] = _runtime.own(owner, "ui_hud", release)


def king_bar(side: str, value: float | None, *, image: str | None = None, tooltip: str | None = None) -> None:
    """A thin bar under one side's king life bar at the top of the HUD, filled to `value`, emptying
    toward the middle as the kings' bars do. Each plugin has one bar a side, and a second plugin's
    goes under the first. Whatever covers the top bar (the pause menu, the legion window) covers
    it too.

    Args:
        side: `"west"` or `"east"`.
        value: From 0 (empty) to 1 (full). None takes the bar away.
        image: One of the game's HUD images for the fill, such as
            `"hud/img/hudv2/lifebar_gold.png"`. None: the gold one.
        tooltip: Text shown below the bar on hover, in the game's tooltip look, such as
            `"430 / 900"`. None: no tooltip.

    Example:
        from proleak import on, ui

        @on("wave.started")
        def full(ev):
            ui.king_bar("west", 1.0, tooltip="900 / 900")
    """
    _runtime.require_main("ui.king_bar")
    if side not in ("west", "east"):
        raise ValueError(f"ui.king_bar: a side is west or east, got {side!r}")
    owner = _runtime.owner_of()
    msg = {"op": "hud.king_bar", "id": f"{owner}/kingbar/{side}", "side": side,
           "value": None if value is None else max(0.0, min(1.0, float(value))), "image": image,
           "tooltip": None if tooltip is None else str(tooltip)}
    _hud_set(owner, msg, {"op": "hud.king_bar", "side": side, "value": None})


ANNOUNCEMENT_LOOKS = ("battle", "defend")
"""The looks of [announce][proleak.ui.announce]."""


def announce(text: str | None, *, look: str = "battle", seconds: float = 3.0, top: str | None = None) -> None:
    """Shows a text in the game's announcer, where the game shows Fight and Build. The newest
    announcement replaces the one shown. The game's own announcements are skipped while it is
    shown. Hide them for the whole game with `ui.hide_hud("announcements")`.

    Args:
        text: The text. None or empty removes the plugin's announcement.
        look: The pictures around the text: `"battle"` (the game's Fight) or `"defend"` (its Build).
        seconds: How long it is shown, from 0.5 to 30.
        top: A PNG or JPG in the plugin's folder, at most 2 MB, shown above the text in place of the
            look's own picture, at its size (640 by 70 pixels, drawn 300 pixels wide). None keeps
            the look's picture.

    Example:
        from proleak import on, ui

        @on("wave.started")
        def incoming(ev):
            ui.announce(f"Wave {ev.wave}")
    """
    _runtime.require_main("ui.announce")
    if look not in ANNOUNCEMENT_LOOKS:
        raise ValueError(f"ui.announce: no look {look!r} (the looks are {', '.join(ANNOUNCEMENT_LOOKS)})")
    if not 0.5 <= seconds <= 30:
        raise ValueError(f"ui.announce: seconds is from 0.5 to 30, got {seconds!r}")
    owner = _runtime.owner_of()
    msg = {"op": "hud.announce", "id": f"{owner}/announce", "text": str(text) if text else None, "look": look, "seconds": float(seconds)}
    if text and top is not None:
        with mapped():
            picture = _runtime.bridge().HudPicture("ui.announce", str(top))
        if picture is not None:
            msg["top"] = str(picture)
    _hud_set(owner, msg, {"op": "hud.announce", "text": None})


def image_popup(file: str, *, title: str = "", header: str = "", text: str = "") -> None:
    """Shows a picture in the middle of the screen until the player presses Ok, in the popup the game
    shows for an unlocked trophy such as the weekly challenge's. It replaces the popup shown.

    Args:
        file: A PNG or JPG in the plugin's folder, at most 2 MB. The game's own are 500 by 500
            pixels.
        title: The title above the picture, where the game writes Unlocked.
        header: A line below the picture, in gold.
        text: A smaller line below the header.

    Example:
        from proleak import modes, ui

        @modes.told("won")
        def won(ev):
            ui.image_popup("trophy.png", title="Victory", header="First win",
                           text=f"Score: {ev.data}")
    """
    _runtime.require_main("ui.image_popup")
    owner = _runtime.owner_of()
    with mapped():
        picture = _runtime.bridge().HudPicture("ui.image_popup", str(file))
    if picture is None:
        return
    _send(owner, {"op": "hud.image_popup", "id": f"{owner}/popup", "image": str(picture),
                  "title": str(title), "header": str(header), "text": str(text)})


def end_line(text: str | None) -> None:
    """A line under the title of the end screen (Victory, Defeat), in the look of the game's own
    subtitle there. Each plugin has one line, and lines from several plugins appear in plugin
    order. The line stays through the end screen until the next game loads.

    Args:
        text: The line. None or empty removes it.

    Example:
        from proleak import game, ui

        @game.on_end
        def held():
            ui.end_line("12:34 held")
    """
    _runtime.require_main("ui.end_line")
    owner = _runtime.owner_of()
    msg = {"op": "hud.end_line", "id": f"{owner}/endline", "text": str(text) if text else None}
    _hud_set(owner, msg, {"op": "hud.end_line", "text": None})


def end_banner(text: str | None, *, file: str | None = None, color: str = "#8a4fff") -> None:
    """Replaces Victory and Defeat at the end of a game with a text, and their emblem with a picture
    of the plugin. The end screen's title shows the text too. The banner stays until the next game
    loads. When several plugins set one, the first in plugin order shows.

    Args:
        text: The text, on several lines when it contains line breaks. None or empty brings the game's
            banner back.
        file: A PNG or JPG in the plugin's folder, at most 2 MB, drawn at the size of the game's
            emblem (750 by 250 pixels). None shows no emblem.
        color: The color of the glow behind the text, such as `"#ff4040"`.

    Example:
        from proleak import modes, ui

        @modes.told("held")
        def held(ev):
            ui.end_banner(ev.data, file="time.png")
    """
    _runtime.require_main("ui.end_banner")
    if not re.fullmatch(r"#[0-9a-fA-F]{6}", str(color)):
        raise ValueError(f"ui.end_banner: a color is #rrggbb, got {color!r}")
    owner = _runtime.owner_of()
    picture = None
    if text and file is not None:
        with mapped():
            picture = _runtime.bridge().HudPicture("ui.end_banner", str(file))
    msg = {"op": "hud.end_banner", "id": f"{owner}/endbanner", "text": str(text) if text else None,
           "image": None if picture is None else str(picture), "color": str(color)}
    _hud_set(owner, msg, {"op": "hud.end_banner", "text": None})


def top_buttons(buttons: list[tuple[str, Callable[[], None]]]) -> None:
    """Buttons under the top bar's pause button, in the game's small yellow-framed look (the replay's
    wave buttons). They stand in a game's HUD only. A call replaces the plugin's buttons, and an
    empty list takes them away.

    Args:
        buttons: `(label, on_click)` pairs, in order.

    Example:
        from proleak import on, ui

        @on("game.started")
        def buttons(ev):
            ui.top_buttons([("Start", lambda: ui.toast("Go"))])
    """
    _runtime.require_main("ui.top_buttons")
    owner = _runtime.owner_of()
    hud_id = f"{owner}/buttons"
    shown = [{"key": str(i), "label": str(label)} for i, (label, _) in enumerate(buttons)]
    _hud_clicks[hud_id] = {str(i): fn for i, (_, fn) in enumerate(buttons)}
    _hud_set(owner, {"op": "hud.buttons", "id": hud_id, "buttons": shown}, {"op": "hud.buttons", "buttons": []})


def objectives(items: list[str | tuple[str, Callable[[], None]]]) -> None:
    """Lines and buttons in the game's Objectives panel at the right of the HUD, the panel the
    weekly challenge fills with its scores and its Reset wave button. A string is a line in the
    panel's dark box, and a `(label, on_click)` pair is one of its yellow buttons. A call replaces
    the plugin's items, after the game's own objectives and those of plugins whose id sorts first.
    An empty list takes them away. They stand in a game's HUD only.

    Args:
        items: Strings and `(label, on_click)` pairs, in order. A string is plain text.

    Example:
        from proleak import on, ui

        @on("game.started")
        def panel(ev):
            ui.objectives(["Hold wave 5.", ("Skip", lambda: ui.toast("Skipped"))])
    """
    _runtime.require_main("ui.objectives")
    owner = _runtime.owner_of()
    hud_id = f"{owner}/objectives"
    shown, clicks = [], {}
    for i, item in enumerate(items):
        if isinstance(item, str):
            shown.append({"key": str(i), "text": item})
        elif isinstance(item, tuple) and len(item) == 2 and isinstance(item[0], str) and callable(item[1]):
            shown.append({"key": str(i), "text": item[0], "button": True})
            clicks[str(i)] = item[1]
        else:
            raise ValueError(f"ui.objectives: an item is a string or a (label, on_click) pair, got {item!r}")
    _hud_clicks[hud_id] = clicks
    _hud_set(owner, {"op": "hud.objectives", "id": hud_id, "items": shown}, {"op": "hud.objectives", "items": []})


def ready_button(on_press: Callable[[], None] | None, *, text: str = "") -> None:
    """The game's own Ready button in a game's HUD, for the plugin: it stands while the plugin holds
    it, the game's hiding it included, and a press calls `on_press` and never reaches the game.
    The plugin whose id sorts first holds it.

    Args:
        on_press: Called on each press. None takes the button away and gives it back to the game.
        text: Plain text over the button.

    Example:
        from proleak import on, ui

        @on("game.started")
        def ready(ev):
            ui.ready_button(lambda: ui.toast("Go"), text="Press Ready to start.")
    """
    _runtime.require_main("ui.ready_button")
    owner = _runtime.owner_of()
    hud_id = f"{owner}/ready"
    _hud_clicks[hud_id] = {} if on_press is None else {"ready": on_press}
    _hud_set(owner, {"op": "hud.ready", "id": hud_id, "text": None if on_press is None else str(text)},
             {"op": "hud.ready", "text": None})


HUD_PARTS = ("ready_button", "fighter_buttons", "lane_mercenaries", "announcements", "west_king", "east_king")
"""The HUD parts [hide_hud][proleak.ui.hide_hud] hides."""


def hide_hud(*parts: str) -> None:
    """Hides parts of the game's HUD while the plugin asks, however often the game draws them:
    `"ready_button"` (the Ready button), `"fighter_buttons"` (the bottom bar's fighter buttons, the
    bar itself staying), `"lane_mercenaries"` (the mercenaries a lane received, shown over its
    cave), `"announcements"` (the game's Fight and Build texts at the bottom of the screen),
    `"west_king"` and `"east_king"` (a king's portrait, health bar and tooltip in the top bar). A call
    replaces the plugin's hidden parts, and `hide_hud()` shows them all again.
    A part stays hidden while any plugin hides it.

    Args:
        parts: Names from [HUD_PARTS][proleak.ui.HUD_PARTS].

    Example:
        from proleak import on, ui

        @on("game.started")
        def no_ready(ev):
            ui.hide_hud("ready_button")
    """
    _runtime.require_main("ui.hide_hud")
    unknown = [p for p in parts if p not in HUD_PARTS]
    if unknown:
        raise ValueError(f"ui.hide_hud: no HUD part {unknown[0]!r} (the parts are {', '.join(HUD_PARTS)})")
    owner = _runtime.owner_of()
    _hud_set(owner, {"op": "hud.hide", "id": f"{owner}/hide", "parts": list(parts)}, {"op": "hud.hide", "parts": []})


SCREENS = ("weekly_challenge",)
"""The game screens [screen_button][proleak.ui.screen_button] adds to."""


def screen_button(screen: str, label: str | None, on_click: Callable[[], None] | None = None) -> None:
    """A button at the bottom of one of the game's screens, in the look of the screen's main
    button: `"weekly_challenge"` (the weekly challenge's screen, its Start Challenge look). Each
    plugin has one a screen.

    Args:
        screen: A name from [SCREENS][proleak.ui.SCREENS].
        label: The button's text. None takes the button away.
        on_click: Called on a click.

    Example:
        from proleak import ui

        def on_load(ctx):
            ui.screen_button("weekly_challenge", "Hello", lambda: ui.toast("Hi"))
    """
    _runtime.require_main("ui.screen_button")
    if screen not in SCREENS:
        raise ValueError(f"ui.screen_button: no screen {screen!r} (the screens are {', '.join(SCREENS)})")
    owner = _runtime.owner_of()
    hud_id = f"{owner}/screen/{screen}"
    _hud_clicks[hud_id] = {} if on_click is None or label is None else {"screen": on_click}
    _hud_set(owner, {"op": "hud.screen", "id": hud_id, "screen": screen, "label": None if label is None else str(label)},
             {"op": "hud.screen", "screen": screen, "label": None})


def extend_tooltip(action: int, on: bool = True) -> None:
    """Show the extended text of a HUD action's tooltip, as holding Ctrl does. `on=False` shows its
    short text again.

    The tooltip keeps it while it shows (letting go of Ctrl shows the short text again). A
    `tooltip.shown` event names the action whose tooltip shows.

    Args:
        action: The action, as `tooltip.shown` gives it.
        on: True for the extended text, False for the short one.

    Example:
        from proleak import on, ui

        @on("tooltip.shown")
        def always_extended(ev):
            if ev.long_text:
                ui.extend_tooltip(ev.action)
    """
    _runtime.require_main("ui.extend_tooltip")
    if isinstance(action, bool) or not isinstance(action, int) or action < 1:
        raise ValueError("ui.extend_tooltip: an action is a number from 1, as tooltip.shown gives it")
    owner = _runtime.owner_of()
    _send(owner, {"op": "tooltip.extend", "id": f"{owner}/tooltip", "action": action, "on": bool(on)})


MENUS = ("launcher", "play", "training", "challenge", "campaign", "learn", "codex", "options", "store", "myprofile",
         "matchhistory", "leaderboards", "guild", "news", "credits", "gamemenu")
"""The game's menus [open_menu][proleak.ui.open_menu] goes to, by the game's own view names."""
IN_GAME_MENUS = ("gamemenu", "options", "codex", "myprofile")
"""The menus a game's own Escape menu reaches, the only ones [open_menu][proleak.ui.open_menu] goes to during a game."""


def open_menu(view: str, tab: int | str | None = None, unit: str | None = None) -> None:
    """Go to a place in the game's menus at once, as the player's clicks would.

    The game opens the view, then picks the tab once it has drawn the view's tabs, and for the
    Codex shows a unit's page. During a game only the menus the Escape menu reaches open
    ([IN_GAME_MENUS][proleak.ui.IN_GAME_MENUS]).

    Args:
        view: A name from [MENUS][proleak.ui.MENUS], such as `"codex"` or `"options"`.
        tab: The tab, by its number from the left (1 is the first) or the name the game gives
            it in its menu items, ignoring case, such as `"Units"` in the Codex.
        unit: The Codex only: the unit type whose page shows, such as `"peewee_unit_id"`.

    Example:
        from proleak import input, ui, world

        @input.key("C", alt=True)
        def codex(ev):
            picked = world.selected()
            if picked:
                ui.open_menu("codex", tab="Units", unit=picked[0].type)
    """
    _runtime.require_main("ui.open_menu")
    from . import data, server
    if view not in MENUS:
        raise ValueError(f"ui.open_menu: no menu {view!r} (the menus are {', '.join(MENUS)})")
    if server.kind != "menu" and view not in IN_GAME_MENUS:
        raise ValueError(f"ui.open_menu: during a game only {', '.join(IN_GAME_MENUS)} open")
    if tab is not None and not ((isinstance(tab, int) and not isinstance(tab, bool) and tab >= 1) or (isinstance(tab, str) and tab)):
        raise ValueError("ui.open_menu: a tab is a number from 1 or a name")
    if unit is not None:
        if view != "codex":
            raise ValueError("ui.open_menu: a unit's page is in the codex")
        if data.unit(str(unit)) is None:
            raise ValueError(f"ui.open_menu: there is no unit {unit!r}")
    owner = _runtime.owner_of()
    _send(owner, {"op": "menu.go", "id": f"{owner}/menu", "view": view, "tab": tab, "unit": None if unit is None else str(unit)})
