"""Act as the player. Needs the `actions` capability (local servers).

Each action returns True when the game's client accepts the order and sends it to the server,
and False when one of the client's own checks refuses it (not enough gold, a blocked square).
"""
from __future__ import annotations

import json

from . import _runtime
from .errors import mapped


def _do(name, **args):
    _runtime.require_main("actions." + name)
    with mapped():
        return bool(_runtime.bridge().Action(_runtime.owner_of(), name, json.dumps(args)))


def build(builder_unit: int, unit_type: str, x: float, z: float) -> bool:
    """Place `unit_type` at map point `(x, z)` with your builder unit.

    Args:
        builder_unit: Your builder's unit id.
        unit_type: The fighter's unit type id, such as `peewee_unit_id`.
        x: The map point's x, on your grid.
        z: The map point's z, on your grid.

    Example:
        from proleak import actions, chat, world

        # In the chat: !peewee x z
        @chat.command("peewee")
        def peewee(cmd):
            selected = world.selected()
            x, z = float(cmd.args[0]), float(cmd.args[1])
            built = selected and actions.build(selected[0], "peewee_unit_id", x, z)
            if not built:
                cmd.reply("not placed")
    """
    return _do("build", builder=int(builder_unit), type=str(unit_type), x=float(x), z=float(z))


def train(unit: int, unit_type: str) -> bool:
    """Train `unit_type` (a worker) at `unit`, as the player does from that unit's panel.

    Args:
        unit: The id of your unit that trains workers, as its panel offers them.
        unit_type: The worker's unit type id, such as `worker_unit_id`.

    Example:
        from proleak import actions, input, world

        @input.key("W", ctrl=True)
        def train_worker(ev):
            for unit in world.selected():
                if actions.train(unit, "worker_unit_id"):
                    break
    """
    return _do("train", unit=int(unit), type=str(unit_type))


def hire(unit: int, unit_type: str) -> bool:
    """Hire mercenary `unit_type` from `unit` (your king or barracks).

    Args:
        unit: The id of your king or barracks.
        unit_type: The mercenary's unit type id, such as `snail_unit_id`.

    Example:
        from proleak import actions, chat, world

        @chat.command("snail")
        def snail(cmd):
            me = world.me()
            king = me.team.king if me else None
            if king is None or not actions.hire(king, "snail_unit_id"):
                cmd.reply("no snail hired")
    """
    return _do("hire", unit=int(unit), type=str(unit_type))


def upgrade(upgrade_id: str, level: int) -> bool:
    """Buy a king upgrade or Upgrade Supply, to `level` (the game's data calls these researches).

    Args:
        upgrade_id: The upgrade's id, such as `king_attack_research_id` or
            `upgrade_supply_research_id`.
        level: The level the upgrade reaches.

    Example:
        from proleak import actions, chat, world

        @chat.command("regen")
        def regen(cmd):
            me = world.me()
            if me is not None:
                level = me.king_upgrades["regen"] + 1
                actions.upgrade("king_regen_research_id", level)
    """
    return _do("upgrade", type=str(upgrade_id), level=int(level))


def toggle_pause() -> bool:
    """Pause the game, or resume it, as the player's pause key does.

    Example:
        from proleak import actions, input

        @input.key("P", ctrl=True)
        def pause(ev):
            actions.toggle_pause()
    """
    return _do("toggle_pause")
