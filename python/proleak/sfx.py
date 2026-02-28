"""Play sounds on this client only.

UI sounds have names (see [names][proleak.sfx.names]): `"goodjob"`, `"round-start"`,
`"reached-king"`, `"click"`. Other game sounds are paths in the game's sound bank, such as
`"Sounds/Music/Menu"`.
"""
from __future__ import annotations

import difflib
import json

from . import _runtime
from .errors import mapped
from .world import Unit


def names() -> list[str]:
    """The UI sound names of the player's sound set, sorted; empty until the game has loaded them.

    Example:
        from proleak import chat, sfx

        @chat.command("sounds")
        def sounds(cmd):
            cmd.reply(", ".join(sfx.names()))
    """
    _runtime.require_main("sfx.names")
    with mapped():
        return sorted(json.loads(_runtime.bridge().SoundNames()))


def _checked(name, call):
    name = str(name)
    known = names()
    if known and name not in known:
        close = difflib.get_close_matches(name, known, n=3)
        hint = f"; did you mean {', '.join(close)}?" if close else "; sfx.names() lists them"
        raise ValueError(f"{call}: no UI sound named {name!r}{hint}")
    return name


def play_ui(name: str) -> None:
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
    name = _checked(name, "sfx.play_ui")
    with mapped():
        _runtime.bridge().Sound("ui", name, 0.0, 0.0)


def announce(name: str) -> None:
    """A UI sound by its name, on the announcer's channel.

    Args:
        name: The UI sound's name, one of [names][proleak.sfx.names], such as `"goodjob"`.

    Example:
        from proleak import on, sfx

        @on("phase.changed")
        def fight(ev):
            if ev.phase == "fight":
                sfx.announce("round-start")
    """
    _runtime.require_main("sfx.announce")
    name = _checked(name, "sfx.announce")
    with mapped():
        _runtime.bridge().Sound("announce", name, 0.0, 0.0)


def play_global(path: str) -> None:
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


def play_at(path: str, x: float, z: float) -> None:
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


def play_from(path: str, unit: Unit | int) -> None:
    """A sound coming from `unit`, following it.

    Args:
        path: A path in the game's sound bank, such as `"Sounds/Effects/GoldCoins"`.
        unit: The unit, as a [Unit][proleak.world.Unit] or its id.

    Example:
        from proleak import on, sfx

        @on("unit.upgraded")
        def upgraded(ev):
            if ev.player.is_local:
                sfx.play_from("Sounds/Effects/GoldCoins", ev.unit)
    """
    _runtime.require_main("sfx.play_from")
    with mapped():
        _runtime.bridge().SoundUnit("from", str(path), int(getattr(unit, "id", unit)))


def what(unit: Unit | int) -> None:
    """The line `unit` says when the player selects it.

    Args:
        unit: The unit, as a [Unit][proleak.world.Unit] or its id.

    Example:
        from proleak import input, sfx

        @input.hover
        def greet(ev):
            if ev.unit is not None:
                sfx.what(ev.unit)
    """
    _runtime.require_main("sfx.what")
    with mapped():
        _runtime.bridge().SoundUnit("what", "", int(getattr(unit, "id", unit)))
