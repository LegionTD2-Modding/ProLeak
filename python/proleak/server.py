"""What kind of server the game is connected to, and what that allows.

`server.kind` is one of `menu`, `official_ranked`, `official_casual`, `local`,
`unknown`. Capabilities: `observe` (always), then `actions`, `cosmetics.modify` and
`raw.access` (local only).
"""
from __future__ import annotations

from . import _runtime
from .errors import mapped

kind: str
"""The kind of server the game is connected to: one of the values below."""

MENU: str = "menu"
"""In the menus, connected to no game."""
OFFICIAL_RANKED: str = "official_ranked"
"""A ranked game on the official servers."""
OFFICIAL_CASUAL: str = "official_casual"
"""Any other game on the official servers."""
LOCAL: str = "local"
"""A game on ProLeak's local server."""
UNKNOWN: str = "unknown"
"""A game ProLeak cannot place."""


def allows(capability: str) -> bool:
    """True when `capability` is allowed on the current server.

    Args:
        capability: `observe`, `actions`, `cosmetics.modify` or `raw.access`.

    Example:
        from proleak import chat, server

        @chat.command("gg")
        def good_game(cmd):
            if server.allows("actions"):
                chat.send("gg wp")
            else:
                cmd.reply("sending needs a local game")
    """
    return bool(_runtime.bridge().Allows(str(capability)))


def require(capability: str) -> None:
    """Raise `NotAllowedHere` unless `capability` is allowed on the current server.

    Args:
        capability: `observe`, `actions`, `cosmetics.modify` or `raw.access`.

    Example:
        from proleak import actions, server

        def max_supply():
            # NotAllowedHere off a local server.
            server.require("actions")
            actions.upgrade("upgrade_supply_research_id", 1)
    """
    with mapped():
        _runtime.bridge().Demand(str(capability))


def __getattr__(name):
    if name == "kind":
        return str(_runtime.bridge().ServerKind())
    raise AttributeError(name)
