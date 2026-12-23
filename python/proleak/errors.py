"""Exceptions raised by the ProLeak API."""
from __future__ import annotations

import contextlib
from collections.abc import Iterator


class ProLeakError(Exception):
    """Base class of ProLeak API errors."""


class ReadOnlyField(ProLeakError, AttributeError):
    """The field cannot be written (not editable, or a post handler)."""


class NotCancellable(ProLeakError):
    """The event cannot be cancelled (not cancellable, or a post handler)."""


class FieldTypeError(ProLeakError, TypeError):
    """The value has the wrong type or range for the field."""


class EditRefused(ProLeakError):
    """The edit asks for a request this player's client could not send now. The request stays as clicked.

    Example:
        from proleak import errors, log, on

        @on("spell.choosing", pre=True)
        def prefer_titan(ev):
            try:
                ev.spell = "titan_powerup_id"
            except errors.EditRefused as e:
                log.info(e)
    """


class EventExpired(ProLeakError):
    """The event was used after its dispatch ended. Keep values, not events.

    Example:
        from proleak import on

        dead = []

        @on("unit.died")
        def died(ev):
            # Keep the value: ev itself expires with the handler.
            dead.append(ev.unit)
    """


class NotAllowedHere(ProLeakError, PermissionError):
    """The current server kind does not allow this capability.

    Example:
        from proleak import chat, errors

        try:
            chat.send("gl hf")
        except errors.NotAllowedHere:
            chat.say("sending needs a local game")
    """


class UnknownEvent(ProLeakError, LookupError):
    """The name is unknown to the event catalog."""


class EventUnavailable(ProLeakError):
    """The event exists but its game hook did not resolve on this game version."""


class FeatureUnavailable(ProLeakError):
    """A ProLeak feature is off on this game version: what it uses changed in the game.

    The player can run it anyway from `Mods > About > Game version`.
    """


class ActionUnavailable(FeatureUnavailable):
    """The player action's game calls changed on this game version."""


class AdvancedUnavailable(FeatureUnavailable):
    """The game type an advanced call names changed on this game version."""


class PostOnlyEvent(ProLeakError, ValueError):
    """The event is raised after the game acts only. It has no `pre=True` phase."""


class WrongThread(ProLeakError, RuntimeError):
    """This API must be called from the game's main thread."""


class BlockingCallOnMainThread(ProLeakError, RuntimeError):
    """A blocking call was made from a main-thread handler. Use proleak.tasks."""


class PluginTimeout(BaseException):
    """Raised into a handler that hangs: one that ran past its stop limit (2 seconds, or 5 for a mode's server code).

    Derives from BaseException so `except Exception` cannot swallow it.
    """


class ModeError(ProLeakError):
    """A game mode cannot start. The message says why."""


class UnitGone(ProLeakError):
    """The unit died, or its id now belongs to another unit. Ask `world.unit(id)` again.

    Example:
        from proleak import errors

        def health(unit):
            try:
                return unit.hp
            except errors.UnitGone:
                return 0.0
    """


class PluginUnloaded(BaseException):
    """Raised into a plugin's worker threads when the plugin unloads.

    Example:
        from proleak import errors, tasks

        def count_lines(path):
            with open(path) as big:
                try:
                    total = sum(1 for _ in big)
                except errors.PluginUnloaded:
                    # The file closes on the way out.
                    return
            tasks.call_soon_main(print, f"{total} lines")

        tasks.run_in_thread(count_lines, "history.log")
    """


_DOTNET = {
    "ReadOnlyFieldException": ReadOnlyField,
    "NotCancellableException": NotCancellable,
    "FieldTypeException": FieldTypeError,
    "EditRefusedException": EditRefused,
    "UnknownFieldException": AttributeError,
    "EventExpiredException": EventExpired,
    "NotAllowedHereException": NotAllowedHere,
    "UnknownEventException": UnknownEvent,
    "EventUnavailableException": EventUnavailable,
    "FeatureUnavailableException": FeatureUnavailable,
    "ActionUnavailableException": ActionUnavailable,
    "AdvancedUnavailableException": AdvancedUnavailable,
    "PostOnlyEventException": PostOnlyEvent,
    "WrongThreadException": WrongThread,
    "ArgumentException": ValueError,
    "ArgumentOutOfRangeException": ValueError,
    "InvalidOperationException": RuntimeError,
    "AdvancedRefusedException": NotAllowedHere,
}


@contextlib.contextmanager
def mapped() -> Iterator[None]:
    """A `with` block in which an exception from the game's .NET side becomes the matching ProLeak one.

    Wrap direct calls into game classes from [type][proleak.advanced.type] in it.

    Example:
        from proleak import advanced, errors, log

        SfxApi = advanced.type("Assets.Api.SfxApi")
        try:
            with errors.mapped():
                SfxApi.PlayUISound("goodjob")
        except errors.ProLeakError as e:
            log.warning(e)
    """
    try:
        yield
    except ProLeakError:
        raise
    except Exception as e: # noqa: BLE001
        target = _DOTNET.get(type(e).__name__)
        if target is None:
            raise
        message = getattr(e, "Message", None) or str(e)
        raise target(str(message)) from None
