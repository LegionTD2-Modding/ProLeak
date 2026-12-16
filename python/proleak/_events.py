"""The `ev` object handlers receive."""
from __future__ import annotations

import json

from typing import TYPE_CHECKING

from .errors import FieldTypeError, mapped

if TYPE_CHECKING:
    from .data import UnitInfo, WaveInfo

_COMPLEX = frozenset({"Object", "List"})
_INT64 = (-(2 ** 63), 2 ** 63 - 1)


def _scalar(value):
    """The value an event field holds for a world or data object: a player's slot, else its id."""
    from . import world
    if isinstance(value, world.Player):
        return value.slot
    if not isinstance(value, (bool, int, float, str, list, tuple)) and value is not None and hasattr(value, "id"):
        return value.id
    return value


def _wrap(refers, value):
    """A curated field's value as the object it names (see FieldSpec.Refers)."""
    if not refers or value is None:
        return value
    if refers == "json":
        return json.loads(value) if value else None
    if refers == "model":
        from . import assets
        return assets._model(str(value))
    if isinstance(value, list):
        return [_wrap(refers, v) for v in value]
    from . import data, world
    if refers == "player":
        return world.player(value) if isinstance(value, int) and value >= 0 else None
    if refers == "unit":
        if not isinstance(value, int) or value < 0:
            return None
        # A unit that already left the world (it just died) is still a handle with its id.
        return world.unit(value) or world.Unit(value, None)
    if refers == "team":
        return world.Team(value) if isinstance(value, int) and value >= 0 else None
    if refers == "spell":
        return data.spell(value) if value else None
    if refers == "mastermind":
        return data.mastermind(value) if value else None
    return value


def _plain(v):
    if v is None or isinstance(v, (bool, int, float, str)):
        return v
    return str(v)


class Event:
    """One dispatch of an event, given to each handler.

    Read and write the event's fields as attributes (`ev.unit`, `ev.gold = 0`); the events pages
    list each event's fields. The object is valid only while the handler runs.

    Example:
        from proleak import on

        @on("chat.send", pre=True)
        def shout(ev):
            if ev.text.startswith("!!"):
                # An editable field.
                ev.text = ev.text[2:].upper()
    """

    __slots__ = ("_ctx",)

    def __init__(self, ctx):
        object.__setattr__(self, "_ctx", ctx)

    @property
    def name(self) -> str:
        """Event name, for example `chat.send`."""
        return str(self._ctx.Spec.Name)

    @property
    def pre(self) -> bool:
        """True in a pre handler, False in a post handler."""
        return str(self._ctx.Phase) == "Pre"

    @property
    def cancelled(self) -> bool:
        """True once a pre handler cancelled the event."""
        return bool(self._ctx.Cancelled)

    @property
    def result(self) -> bool | int | float | str | None:
        """Return value of the original call (post handlers only, when there is one)."""
        return _plain(self._ctx.Result)

    @property
    def frame(self) -> int:
        """Unity frame number of the dispatch."""
        return int(self._ctx.Frame)

    @property
    def net_ticks(self) -> int:
        """Game network time of the dispatch in 100 ns ticks (0 for events that carry none)."""
        return int(self._ctx.NetTicks)

    def cancel(self) -> None:
        """Stop the remaining pre handlers and the original call.

        Example:
            from proleak import on

            @on("mercenary.buying", pre=True)
            def no_snails(ev):
                if ev.info.name == "Snail":
                    # The hire is never sent.
                    ev.cancel()
        """
        with mapped():
            self._ctx.Cancel()

    def fields(self) -> dict[str, object]:
        """All field values as a dict (converts every field; prefer attribute reads).

        Example:
            from proleak import log, on

            @on("unit.died")
            def died(ev):
                # Every field, by name.
                log.debug(ev.fields())
        """
        return {str(f.Name): getattr(self, str(f.Name)) for f in self._ctx.Spec.Fields}

    @property
    def info(self) -> UnitInfo | WaveInfo | None:
        """The game data record of the event's unit type or wave field, or None."""
        from . import data
        for f in self._ctx.Spec.Fields:
            refers = str(getattr(f, "Refers", "") or "")
            if refers == "unit_type":
                return data.unit(getattr(self, str(f.Name)))
            if refers == "wave":
                return data.wave(getattr(self, str(f.Name)))
        return None

    def __getattr__(self, field):
        if field.startswith("_"):
            raise AttributeError(field)
        with mapped():
            spec = self._ctx.Spec.Field(field)
            if spec is None:
                raise AttributeError(f"{self.name} has no field {field!r}")
            if str(spec.Type) in _COMPLEX:
                value = json.loads(str(self._ctx.GetJson(field)))
            else:
                value = _plain(self._ctx.Get(field))
        return _wrap(str(getattr(spec, "Refers", "") or ""), value)

    def __setattr__(self, field, value):
        value = _scalar(value)
        with mapped():
            if isinstance(value, (list, tuple)):
                items = [_scalar(v) for v in value]
                if all(isinstance(v, str) for v in items) and items:
                    self._ctx.SetStrings(field, items)
                    return
                for v in items:
                    if isinstance(v, bool) or not isinstance(v, int):
                        raise FieldTypeError(f"{field}: a list holds ids or strings, not a {type(v).__name__}")
                    if not _INT64[0] <= v <= _INT64[1]:
                        raise FieldTypeError(f"{field}: {v} does not fit in 64 bits")
                self._ctx.SetLongs(field, items)
            elif isinstance(value, bool):
                self._ctx.SetBool(field, value)
            elif isinstance(value, int):
                if not _INT64[0] <= value <= _INT64[1]:
                    raise FieldTypeError(f"{field}: {value} does not fit in 64 bits")
                self._ctx.SetLong(field, value)
            elif isinstance(value, float):
                self._ctx.SetDouble(field, value)
            elif isinstance(value, str):
                self._ctx.SetString(field, value)
            elif value is None:
                self._ctx.SetNull(field)
            else:
                raise FieldTypeError(f"{field}: cannot assign a {type(value).__name__}")

    def __repr__(self):
        return f"<Event {self.name} {'pre' if self.pre else 'post'}>"
