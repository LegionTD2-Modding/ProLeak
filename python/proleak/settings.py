"""Plugin settings: declared with [add][proleak.settings.add] (or in plugin.yml), saved between
sessions and editable from the plugin's Settings form in the Mods menu.

`settings.<key>` reads the calling plugin's value; `settings.set(key, value)`
validates and saves it.
"""
from __future__ import annotations

import json
from collections.abc import Callable

from . import _runtime
from .errors import mapped
from .ui import SettingBinding

_listeners = {}         # plugin id -> [fn, ...]


class Settings:
    """Settings of one plugin (`ctx.settings` in `on_load`).

    Example:
        def on_load(ctx):
            size = ctx.settings.get("size", 1)
            ctx.settings.set("size", min(size, 5))
    """

    def __init__(self, owner):
        object.__setattr__(self, "_owner", owner)

    def _values(self):
        return json.loads(str(_runtime.bridge().SettingsJson(self._owner)))

    def __getattr__(self, key):
        if key.startswith("_"):
            raise AttributeError(key)
        values = self._values()
        if key in values:
            return values[key]
        raise AttributeError(f"{self._owner} has no setting {key!r}")

    def __setattr__(self, key, value):
        self.set(key, value)

    def get(self, key: str, default: object = None) -> object:
        """Value of `key`, or `default` when there is no such setting.

        Args:
            key: The setting's key, as [add][proleak.settings.add] declared it.
            default: Returned when the plugin has no setting `key`.
        """
        return self._values().get(key, default)

    def set(self, key: str, value: object) -> None:
        """Validate against the setting's declaration and save. Raises `ValueError` when out of range.

        Args:
            key: The setting's key, as [add][proleak.settings.add] declared it.
            value: The new value; it must fit the setting's type and bounds.
        """
        _runtime.require_main("settings.set")
        with mapped():
            _runtime.bridge().SetSettingJson(self._owner, str(key), json.dumps(value))
        _changed(self._owner, str(key))

    def as_dict(self) -> dict[str, object]:
        """All settings as a dict."""
        return self._values()


_TYPES = ("int", "float", "bool", "string", "choice", "color", "multi", "key")


class Setting(SettingBinding):
    """One setting the plugin declared with [add][proleak.settings.add].

    `value` reads the saved value and, when assigned, validates and saves a new one. Pass the
    setting itself where the UI takes a value, such as a widget's `bind=`, and the UI follows
    every change.

    Example:
        from proleak import on, settings, ui

        tint = settings.add("tint", "#9146ff", type="color", label="Tint")

        @on("unit.built")
        def tag(ev):
            if ev.player.is_local:
                # Follows the setting.
                ui.nameplate(ev.unit, ev.info.name, color=tint)
    """

    def __init__(self, owner, key):
        super().__init__(key)
        self._owner = owner

    @property
    def value(self) -> object:
        """The saved value; assigning one validates and saves it."""
        return Settings(self._owner).get(self.key)

    @value.setter
    def value(self, v):
        Settings(self._owner).set(self.key, v)

    def on_change(self, fn: Callable[[object], None]) -> Callable[[object], None]:
        """Decorator: call `fn(value)` after this setting changes, from code or the Mods menu.

        Args:
            fn: Called as `fn(value)` with the new value.

        Example:
            from proleak import log, settings

            volume = settings.add("volume", 0.5, min=0.0, max=1.0)

            @volume.on_change
            def changed(value):
                log.info(f"volume is now {value}")
        """
        _runtime.require_main("Setting.on_change")
        _follow(self._owner, self.key, fn)
        return fn

    def __repr__(self):
        return f"Setting({self.key!r}, {self.value!r})"


def _kind(default, type, choices): # noqa: A002
    if type is not None:
        if type not in _TYPES:
            raise ValueError(f"type must be one of {', '.join(_TYPES)}, got {type!r}")
        return type
    if choices is not None:
        return "multi" if isinstance(default, (list, tuple)) else "choice"
    if isinstance(default, bool):
        return "bool"
    if isinstance(default, int):
        return "int"
    if isinstance(default, float):
        return "float"
    if isinstance(default, str):
        return "string"
    raise ValueError(f"cannot store a {default.__class__.__name__}: use a bool, int, float or str default "
                     "(a list for a multi-select)")


def add(key: str, default: bool | int | float | str | list[str], *, type: str | None = None,  # noqa: A002
        label: str | None = None, subtitle: str | None = None, help: str | None = None,
        min: float | None = None, max: float | None = None, choices: list[str] | None = None) -> Setting:
    """Declare a setting of the calling plugin and return it as a [Setting][proleak.settings.Setting].

    The type follows `default` (`bool`, `int`, `float` or text) unless `type` says one of:

    - `"color"`: a color as `"#rrggbb"`.
    - `"choice"`: one of `choices`.
    - `"multi"`: a list of any of `choices` (a list default with `choices` implies it). The value
      lists the chosen items in the order of `choices`; a choice cannot contain a comma.
    - `"key"`: a key name as Unity spells it (`"V"`, `"F12"`, `"PageUp"`), set in the form by
      pressing the key.

    The value saved in an earlier session is kept when it is still valid. Declaring a setting gives
    the plugin a Settings form in the Mods menu. Declare settings when the plugin loads (module
    body or `on_load`).

    Args:
        key: The setting's key: lowercase letters, digits and `_`, starting with a letter.
        default: The value until the player changes it; its type sets the setting's type unless
            `type` names one.
        type: `"color"`, `"choice"`, `"multi"` or `"key"`. None: the type of `default`.
        label: The name the settings form shows. None: the key.
        subtitle: A short line the form shows under the label.
        help: Longer text the form shows in a "?" box beside the label.
        min: The lowest number allowed. None: no bound.
        max: The highest number allowed. None: no bound.
        choices: The values a `"choice"` or `"multi"` setting offers, in the order the form lists
            them.

    Example:
        from proleak import settings

        refresh = settings.add(
            "refresh_seconds", 60, min=10, max=600,
            label="Refresh every", subtitle="In seconds",
        )
        style = settings.add("style", "small", choices=["small", "large"])
        lanes = settings.add(
            "lanes", ["left"], choices=["left", "middle", "right"], label="Lanes"
        )
        tint = settings.add("tint", "#9146ff", type="color", label="Tint")
        show = settings.add("show_key", "F6", type="key", label="Show key")
    """
    _runtime.require_main("settings.add")
    owner = _runtime.owner_of()
    kind = _kind(default, type, choices)
    if kind in ("choice", "multi") and not choices:
        raise ValueError(f"{key}: a {kind} setting needs choices")
    if isinstance(default, tuple):
        default = list(default)
    nan = float("nan")
    with mapped():
        _runtime.bridge().DefineSetting(owner, str(key), kind, str(label or ""), str(subtitle or ""), str(help or ""),
                                        json.dumps(default),
                                        float(min) if min is not None else nan,
                                        float(max) if max is not None else nan,
                                        "\n".join(str(c) for c in choices or ()))
    return Setting(owner, str(key))


def get(key: str, default: object = None) -> object:
    """Value of `key` for the calling plugin.

    Args:
        key: The setting's key, as [add][proleak.settings.add] declared it.
        default: Returned when the plugin has no setting `key`.
    """
    return Settings(_runtime.owner_of()).get(key, default)


def set(key: str, value: object) -> None: # noqa: A001
    """Set `key` for the calling plugin.

    Args:
        key: The setting's key, as [add][proleak.settings.add] declared it.
        value: The new value; it must fit the setting's type and bounds.

    Example:
        from proleak import chat, settings

        # In the chat: !size 3
        @chat.command("size")
        def size(cmd):
            try:
                settings.set("size", int(cmd.args[0]))
            except ValueError as e:
                cmd.reply(str(e))
    """
    Settings(_runtime.owner_of()).set(key, value)


def as_dict() -> dict[str, object]:
    """All settings of the calling plugin."""
    return Settings(_runtime.owner_of()).as_dict()


def __getattr__(name):
    if name.startswith("_"):
        raise AttributeError(name)
    return getattr(Settings(_runtime.owner_of()), name)


def on_change(fn: Callable[[str, object], None]) -> Callable[[str, object], None]:
    """Decorator: call `fn(key, value)` after one of the calling plugin's settings changes, from
    code or from the Mods menu.

    Args:
        fn: Called as `fn(key, value)` with the setting's key and its new value.

    Example:
        from proleak import log, settings

        @settings.on_change
        def changed(key, value):
            log.info(f"{key} = {value!r}")
    """
    _runtime.require_main("settings.on_change")
    _listen(_runtime.owner_of(fn), fn)
    return fn


def _follow(owner, key, fn):
    """Call `fn(value)` after setting `key` of `owner` changes."""
    def listener(changed_key, value):
        if changed_key == key:
            fn(value)

    _listen(owner, listener)


def _listen(owner, fn):
    _listeners.setdefault(owner, []).append(fn)
    _runtime.own(owner, "settings_listener", lambda: _drop(owner, fn))


def _drop(owner, fn):
    fns = _listeners.get(owner, [])
    if fn in fns:
        fns.remove(fn)
    if not fns:
        _listeners.pop(owner, None)


def _changed(owner, key):
    """Tell `owner`'s listeners, and its labels that follow `key`, that `key` now holds its saved value."""
    from . import ui
    value = Settings(owner).get(key)
    ui._setting_changed(owner, key, value)
    for fn in list(_listeners.get(owner, [])):
        _runtime.run_reported(owner, "settings change", fn, key, value)
