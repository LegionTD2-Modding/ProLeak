"""Unified logging. `from proleak import log` then `log.info("...")`.

Lines go to the BepInEx console, `ProLeak/logs/<plugin>.log`, the Mods menu log tab and
the event stream. `print` and the `logging` module end up in the same place.
"""
from __future__ import annotations

import io
import logging
import sys
import threading

from . import _runtime

_LEVELS = {logging.DEBUG: "debug", logging.INFO: "info", logging.WARNING: "warning", logging.ERROR: "error",
           logging.CRITICAL: "error"}


def _emit(level, message, owner=None):
    if owner is None:
        try:
            owner = _runtime.owner_of()
        except RuntimeError:
            owner = "python"
    _runtime.bridge().Log(owner, level, str(message))


def debug(message: object) -> None:
    """Log at debug level as the calling plugin.

    Args:
        message: What to log; a value other than a string is logged as `str(message)`.
    """
    _emit("debug", message)


def info(message: object) -> None:
    """Log at info level as the calling plugin.

    Args:
        message: What to log; a value other than a string is logged as `str(message)`.
    """
    _emit("info", message)


def warning(message: object) -> None:
    """Log at warning level as the calling plugin.

    Args:
        message: What to log; a value other than a string is logged as `str(message)`.
    """
    _emit("warning", message)


def error(message: object) -> None:
    """Log at error level as the calling plugin.

    Args:
        message: What to log; a value other than a string is logged as `str(message)`.
    """
    _emit("error", message)


class Logger:
    """A logger bound to one plugin id (`ctx.log` in `on_load`).

    Example:
        def on_load(ctx):
            ctx.log.info(f"loaded from {ctx.dir}")
    """

    def __init__(self, owner):
        self._owner = owner

    def debug(self, message: object) -> None:
        """Log at debug level as this logger's plugin.

        Args:
            message: What to log; a value other than a string is logged as `str(message)`.
        """
        _emit("debug", message, self._owner)

    def info(self, message: object) -> None:
        """Log at info level as this logger's plugin.

        Args:
            message: What to log; a value other than a string is logged as `str(message)`.
        """
        _emit("info", message, self._owner)

    def warning(self, message: object) -> None:
        """Log at warning level as this logger's plugin.

        Args:
            message: What to log; a value other than a string is logged as `str(message)`.
        """
        _emit("warning", message, self._owner)

    def error(self, message: object) -> None:
        """Log at error level as this logger's plugin.

        Args:
            message: What to log; a value other than a string is logged as `str(message)`.
        """
        _emit("error", message, self._owner)


class _Stream(io.TextIOBase):
    """Replacement for stdout/stderr: complete lines are logged under the current owner."""

    def __init__(self, level):
        super().__init__()
        self._level = level
        self._pending = threading.local()

    def writable(self):
        return True

    def write(self, s):
        text = getattr(self._pending, "text", "") + s
        *lines, rest = text.split("\n")
        self._pending.text = rest
        owner = _runtime.current_owner.get() or "python"
        for line in lines:
            if line:
                _emit(self._level, line, owner)
        return len(s)

    def flush(self):
        pass


class _Handler(logging.Handler):
    def emit(self, record):
        owner = _runtime._owner_for_module(record.name) or _runtime.current_owner.get() or "python"
        _emit(_LEVELS.get(record.levelno, "info"), self.format(record), owner)


def route_stdio() -> None:
    """Send print() and the logging module to ProLeak's log."""
    sys.stdout = _Stream("info")
    sys.stderr = _Stream("error")
    root = logging.getLogger()
    root.addHandler(_Handler())
    root.setLevel(logging.INFO)
