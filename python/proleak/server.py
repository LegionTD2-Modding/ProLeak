"""What kind of server the game is connected to, and what that allows.

`server.kind` is one of `menu`, `official_ranked`, `official_casual`, `local`,
`unknown`. Capabilities: `observe` (always); `actions`, `cosmetics.modify` and
`raw.access` (local only).
"""
from . import _runtime
from .errors import mapped

MENU = "menu"
OFFICIAL_RANKED = "official_ranked"
OFFICIAL_CASUAL = "official_casual"
LOCAL = "local"
UNKNOWN = "unknown"


def allows(capability):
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


def require(capability):
    """Raise `NotAllowedHere` unless `capability` is allowed on the current server.

    Args:
        capability: `observe`, `actions`, `cosmetics.modify` or `raw.access`.

    Example:
        from proleak import camera, server

        def tour():
            # NotAllowedHere off a local server.
            server.require("actions")
            camera.set(x=40, z=60, pitch=45)
    """
    with mapped():
        _runtime.bridge().Demand(str(capability))


def __getattr__(name):
    if name == "kind":
        return str(_runtime.bridge().ServerKind())
    raise AttributeError(name)
