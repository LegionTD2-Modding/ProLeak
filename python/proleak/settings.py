"""Plugin settings: declared with [add][proleak.settings.add] (or in plugin.yml), saved between
sessions and editable from the plugin's Settings form in the Mods menu.

`settings.<key>` reads the calling plugin's value; `settings.set(key, value)`
validates and saves it.
"""
import json

from . import _runtime
from .errors import mapped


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

    def get(self, key, default=None):
        """Value of `key`, or `default` when there is no such setting.

        Args:
            key: The setting's key, as [add][proleak.settings.add] declared it.
            default: Returned when the plugin has no setting `key`.
        """
        return self._values().get(key, default)

    def set(self, key, value):
        """Validate against the setting's declaration and save. Raises `ValueError` when out of range.

        Args:
            key: The setting's key, as [add][proleak.settings.add] declared it.
            value: The new value; it must fit the setting's type and bounds.
        """
        _runtime.require_main("settings.set")
        with mapped():
            _runtime.bridge().SetSettingJson(self._owner, str(key), json.dumps(value))

    def as_dict(self):
        """All settings as a dict."""
        return self._values()


def get(key, default=None):
    """Value of `key` for the calling plugin.

    Args:
        key: The setting's key, as [add][proleak.settings.add] declared it.
        default: Returned when the plugin has no setting `key`.
    """
    return Settings(_runtime.owner_of()).get(key, default)


def set(key, value):  # noqa: A001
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


def as_dict():
    """All settings of the calling plugin."""
    return Settings(_runtime.owner_of()).as_dict()


def __getattr__(name):
    if name.startswith("_"):
        raise AttributeError(name)
    return getattr(Settings(_runtime.owner_of()), name)
