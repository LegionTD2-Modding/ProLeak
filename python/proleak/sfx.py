"""Play sounds on this client only."""
from . import _runtime
from .errors import mapped


def play_ui(name):
    """A UI sound by its name.

    Args:
        name: The UI sound's name, one of [names][proleak.sfx.names], such as `"goodjob"`.

    Example:
        from proleak import on, sfx

        @on("wave.ended")
        def done(ev):
            sfx.play_ui("goodjob")
    """
    _runtime.require_main("sfx.play_ui")
    with mapped():
        _runtime.bridge().Sound("ui", str(name), 0.0, 0.0)


def play_global(path):
    """A sound file path from the game's sound bank, heard everywhere.

    Args:
        path: A path in the game's sound bank, such as `"Sounds/Effects/GoldCoins"`.

    Example:
        from proleak import on, sfx

        @on("mercenary.sent")
        def coins(ev):
            if ev.player.is_local:
                sfx.play_global("Sounds/Effects/GoldCoins")
    """
    _runtime.require_main("sfx.play_global")
    with mapped():
        _runtime.bridge().Sound("global", str(path), 0.0, 0.0)


def play_at(path, x, z):
    """A sound at map point `(x, z)`.

    Args:
        path: A path in the game's sound bank, such as `"Sounds/Effects/GoldCoins"`.
        x: The map point's x.
        z: The map point's z.

    Example:
        from proleak import on, sfx

        @on("ping.received")
        def ping(ev):
            sfx.play_at("Sounds/Effects/GoldCoins", ev.x, ev.z)
    """
    _runtime.require_main("sfx.play_at")
    with mapped():
        _runtime.bridge().Sound("at", str(path), float(x), float(z))
