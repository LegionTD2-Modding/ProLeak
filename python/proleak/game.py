"""Read-only view of the game: players and units. Main thread only."""
import json

from . import _runtime
from .errors import mapped


def local_player():
    """The player slot you control (1 to 8).

    Example:
        from proleak import game, log, on

        @on("unit.built")
        def mine(ev):
            if ev.player == game.local_player():
                log.info(f"you placed {ev.info.name}")
    """
    _runtime.require_main("game.local_player")
    return int(_runtime.bridge().LocalPlayer())


def unit(unit_id):
    """The unit with this id, or None.

    In a wave a placed fighter sends a separate unit to fight: `wave_fighter` is that unit for a
    placed fighter and `placed` is the placed fighter for a wave fighter; both are -1 otherwise.

    Args:
        unit_id: The unit's id, as events and [units][proleak.game.units] give it.

    Example:
        from proleak import game, log

        for u in game.units():
            if u["wave_fighter"] >= 0:
                # The unit fighting for it this wave.
                fighter = game.unit(u["wave_fighter"])
                if fighter is not None:
                    x, z = fighter["x"], fighter["z"]
                    log.info(f"{u['type']} fights at {x:.0f}, {z:.0f}")
    """
    _runtime.require_main("game.unit")
    with mapped():
        return json.loads(str(_runtime.bridge().UnitJson(int(unit_id))))


def units():
    """Every unit on the map.

    Example:
        from proleak import game

        me = game.local_player()
        mine = [u for u in game.units() if u["owner"] == me and u["alive"]]
    """
    _runtime.require_main("game.units")
    with mapped():
        return json.loads(str(_runtime.bridge().UnitsJson()))
