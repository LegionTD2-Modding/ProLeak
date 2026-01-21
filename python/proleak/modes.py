"""Game modes: your own rules on ProLeak's local server."""
from ._events import Event


class ServerEvent(Event):
    """A server unit by id.

    Example:
        from proleak import modes

        @modes.on("unit.spawned")
        def weaker(ev):
            if ev.type == "crab_unit_id":
                ev.unit.life = ev.unit.life / 2
    """

    __slots__ = ()


def _server_event(ctx):
    return ServerEvent(ctx)
