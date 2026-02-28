"""Chat commands and messages."""
from __future__ import annotations

import re
from collections.abc import Callable

from . import _runtime
from .errors import mapped

_NAME = re.compile(r"^[a-z0-9_-]{1,32}$")
_COLOR = re.compile(r"^#?([0-9A-Fa-f]{6})$")
_commands = {}          # name -> [(owner, fn, send), ...] in registration order
_hook_token = None


class Command:
    """A chat command as typed by the player: `!name arg1 arg2`.

    Example:
        from proleak import chat

        # In the chat: !echo a b c
        @chat.command("echo")
        def echo(cmd):
            cmd.reply(f"{cmd.name}: {len(cmd.args)} words, {cmd.raw!r}")
    """

    __slots__ = ("name", "args", "raw", "owner")

    name: str
    """The command's name, without the prefix."""
    args: list[str]
    """The words after the name."""
    raw: str
    """Everything after the name, as typed."""
    owner: str
    """The id of the plugin that registered it."""

    def __init__(self, name, args, raw, owner):
        self.name = name
        self.args = args
        self.raw = raw
        self.owner = owner

    def reply(self, text: str, color: str | None = None) -> None:
        """Answer in the player's own chat (nobody else sees it).

        Args:
            text: The line to show.
            color: The line's colour as `"#rrggbb"`. None: the chat's normal colour.

        Example:
            from proleak import chat

            @chat.command("ping")
            def ping(cmd):
                cmd.reply("pong", color="#33ff33")
        """
        _runtime.require_main("chat.reply")
        with mapped():
            _runtime.bridge().ChatSay(self.owner, _colored(text, color))


def _colored(text, color):
    """Wrap text in the game's chat colour markup: `|c(rrggbb):text|r`."""
    if color is None:
        return str(text)
    m = _COLOR.match(str(color))
    if not m:
        raise ValueError(f"color must be '#rrggbb', got {color!r}")
    return f"|c({m.group(1).lower()}):{text}|r"


def command(name: str, fn: Callable[[Command], None] | None = None, send: bool = False) -> Callable:
    """Register `<prefix>name` (prefix `!` by default).

    By default the message stays on this client: teammates never see it. `send=True`
    lets it go to the server as typed and still runs the handler.

    Use as `@chat.command("hello")` or `chat.command("hello", fn)`. The handler gets a
    [Command][proleak.chat.Command]. When two plugins register the same name, the first keeps `!name` and
    both stay reachable as `!<plugin id>:name`.

    Args:
        name: The command's name without its prefix: a to z, 0 to 9, `_` and `-`, at most 32
            characters.
        fn: Called with a [Command][proleak.chat.Command] each time the player types it. None:
            `command` returns a decorator.
        send: True sends the message on to the server as typed; False keeps it on this client.

    Example:
        from proleak import chat, world

        @chat.command("value")
        def value(cmd):
            you = world.player()
            if you is None:
                cmd.reply("not in a game")
                return
            cmd.reply(f"value {you.value}, {len(you.fighters())} fighters")

        # Teammates see "!gl" too.
        @chat.command("gl", send=True)
        def good_luck(cmd):
            cmd.reply("sent")
    """
    def register(f):
        _runtime.require_main("chat.command")
        if not _NAME.match(name):
            raise ValueError(f"command names use a-z, 0-9, _ and -, up to 32 characters: {name!r}")
        owner = _runtime.owner_of(f)
        _ensure_hook()
        entries = _commands.setdefault(name, [])
        if entries and entries[0][0] != owner:
            prefix = str(_runtime.bridge().ChatPrefix())
            _runtime.bridge().Log("core", "warning",
                                  f"chat command {prefix}{name} from {owner} conflicts with {entries[0][0]}; "
                                  f"use {prefix}{owner}:{name}")
        entry = (owner, f, bool(send))
        entries.append(entry)
        _runtime.own(owner, "chat_command", lambda: _remove(name, entry))
        return f

    return register(fn) if fn is not None else register


def _remove(name, entry):
    entries = _commands.get(name, [])
    if entry in entries:
        entries.remove(entry)
    if not entries:
        _commands.pop(name, None)


def _ensure_hook():
    global _hook_token
    if _hook_token is None:
        with mapped():
            _hook_token = _runtime.bridge().Subscribe("core", "chat.send", True, 1_000_000, _on_send)


def _on_send(ev):
    text = ev.text or ""
    prefix = str(_runtime.bridge().ChatPrefix())
    if not text.startswith(prefix):
        return
    head, _, rest = text[len(prefix):].partition(" ")
    owner_part, sep, name = head.rpartition(":")
    entries = _commands.get(name, [])
    if sep:
        entries = [e for e in entries if e[0] == owner_part]
    if not entries:
        return
    owner, fn, send = entries[0]
    if not send:
        ev.cancel()
    _runtime.run_reported(owner, f"chat command {name}", fn, Command(name, rest.split(), rest, owner))


def say(text: str, color: str | None = None) -> None:
    """Show a line in your own chat only.

    Args:
        text: The line to show.
        color: The line's colour as `"#rrggbb"`. None: the chat's normal colour.

    Example:
        from proleak import chat, on

        @on("player.leaked")
        def leaked(ev):
            if ev.player.is_local and ev.percent > 0:
                line = f"You leaked {ev.percent:.0f}% of wave {ev.wave}"
                chat.say(line, color="#ff5555")
    """
    _runtime.require_main("chat.say")
    owner = _runtime.owner_of()
    line = _colored(text, color)
    with mapped():
        _runtime.bridge().ChatSay(owner, line)


def send(text: str) -> None:
    """Send a chat message as the player. Needs the `actions` capability.

    Args:
        text: The message, as the player would type it.

    Example:
        from proleak import chat, on

        @on("game.ended")
        def good_game(ev):
            chat.send("gg")
    """
    _runtime.require_main("chat.send")
    owner = _runtime.owner_of()
    with mapped():
        _runtime.bridge().ChatSend(owner, str(text))
