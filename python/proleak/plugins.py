"""The calling plugin's own lifecycle."""
from __future__ import annotations

from . import _runtime
from .errors import mapped


def current() -> str:
    """Id of the calling plugin.

    Example:
        from proleak import log, plugins

        log.info(f"{plugins.current()} is loading")
    """
    return _runtime.owner_of()


def reload() -> None:
    """Reload the calling plugin at the next frame boundary. The current handler finishes first.

    Example:
        from proleak import chat, plugins

        @chat.command("reload-me")
        def again(cmd):
            plugins.reload()
    """
    owner = _runtime.owner_of()
    with mapped():
        _runtime.bridge().RequestReload(owner, owner)
