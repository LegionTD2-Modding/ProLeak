"""Receive Legion TD 2 events and the game world from ProLeak's leak stream, in a program outside the game.

A plugin gets the same events through [on][proleak._api.on]. Turn the stream on in the game
first: Mods > Advanced > Turn on the stream. What the stream sends (events, log lines, the world)
is set there too; a client's `shares` says what it shares. The messages
are described in [Stream events](../stream-events.md).
"""
import json
import os
import pathlib

try:
    from websockets.asyncio.client import connect as _ws_connect
    from websockets.exceptions import ConnectionClosed, ConnectionClosedOK, InvalidStatus
except ImportError:
    # The game's Python has no websockets: this is what a plugin that imports the module reads.
    raise ImportError("proleak.stream is for programs outside the game that read the leak stream, and needs the "
                      "websockets package (pip install proleak brings it); a plugin gets the same events through "
                      "proleak.on") from None

__all__ = ["PROTOCOL", "StreamClient", "StreamUnavailable", "World", "connect", "find"]

PROTOCOL = 2
"""The version of the stream's messages this module reads."""

_STEAM_GAME = ("steamapps", "common", "Legion TD 2")
_DEFAULT_GAMES = (
    pathlib.Path.home() / ".local" / "share" / "Steam" / pathlib.Path(*_STEAM_GAME),
    pathlib.Path("C:/Program Files (x86)/Steam") / pathlib.Path(*_STEAM_GAME),
)
_WORLD = ("world", "world.update", "world.end")


class StreamUnavailable(Exception):
    """The stream is off, refused the connection, or nothing listens on its port."""


def find(game_dir=None):
    """`(port, token)` from `<game>/ProLeak/data/stream.json`, which ProLeak writes while the stream
    is on. Raises [StreamUnavailable][proleak.stream.StreamUnavailable] when no folder holds it.

    Args:
        game_dir: The game folder. None: the `PROLEAK_GAME` environment variable, else Steam's
            default library folder.
    """
    candidates = [pathlib.Path(game_dir)] if game_dir else (
        [pathlib.Path(os.environ["PROLEAK_GAME"])] if os.environ.get("PROLEAK_GAME") else list(_DEFAULT_GAMES))
    for game in candidates:
        path = game / "ProLeak" / "data" / "stream.json"
        try:
            info = json.loads(path.read_text(encoding="utf-8"))
        except (OSError, ValueError):
            continue
        return int(info["port"]), str(info["token"])
    raise StreamUnavailable("the leak stream is off: turn it on in the game, Mods > Advanced > Turn on the stream "
                            f"(looked in {', '.join(str(c) for c in candidates)})")


class World:
    """The game the stream shows: `game` (wave, phase), `map` (its regions), `players` by slot,
    `teams`, `units` by id, and the `frame` of the last world message."""

    def __init__(self, message):
        self.frame = message.get("frame", 0)
        self.game = dict(message.get("game", {}))
        self.map = dict(message.get("map", {}))
        self.players = {int(p["slot"]): dict(p) for p in message.get("players", [])}
        self.teams = [dict(t) for t in message.get("teams", [])]
        self.units = {int(u["id"]): dict(u) for u in message.get("units", [])}

    def apply(self, update):
        """Applies a `world.update` message: changed fields merge, a unit whose `gen` differs (an id
        the game gave to a new unit) or that is new replaces the one of its id, `gone` units go.

        Args:
            update: The `world.update` message, as the stream sent it.
        """
        self.frame = update.get("frame", self.frame)
        self.game.update(update.get("game", {}))
        if "map" in update:
            self.map = dict(update["map"])
        for slot, fields in update.get("players", {}).items():
            self.players.setdefault(int(slot), {}).update(fields)
        if "teams" in update:
            self.teams = [dict(t) for t in update["teams"]]
        for uid, fields in update.get("units", {}).items():
            uid = int(uid)
            unit = self.units.get(uid)
            if unit is None or ("gen" in fields and fields["gen"] != unit.get("gen")):
                self.units[uid] = dict(fields)
            else:
                unit.update(fields)
        for uid in update.get("gone", []):
            self.units.pop(int(uid), None)


def _matches(pattern, name):
    """`*` in a pattern stands for one or more whole parts of an event name."""
    def match(p, i, n, j):
        if i == len(p):
            return j == len(n)
        if p[i] == "*":
            return any(match(p, i + 1, n, k) for k in range(j + 1, len(n) + 1))
        return j < len(n) and p[i] == n[j] and match(p, i + 1, n, j + 1)
    return match(pattern.split("."), 0, name.split("."), 0)


class StreamClient:
    """One connection to the stream. Iterate it for messages (dicts). `hello` is the greeting,
    `shares` what the stream shares (kept up to date), `events` the event names it can send,
    `world` the game it shows (None when none)."""

    def __init__(self, ws, hello):
        self._ws = ws
        self.hello = hello
        self.shares = dict(hello.get("shares", {}))
        self.events = list(hello.get("events", []))
        self.world = None
        self._events = True
        self._log = True
        self._world = True

    def keep(self, events=True, log=True, world=True):
        """Keeps only these messages when iterating; the rest are dropped here, and the stream still
        sends them. `world` stays up to date either way. Replaces the previous call.

        Args:
            events: True for every event, False for none, or event names and patterns (`*` stands
                for whole name parts, as in `"wave.*"`).
            log: Whether to keep log lines.
            world: Whether to keep world messages.
        """
        self._events = events if isinstance(events, bool) else [str(e) for e in events]
        self._log = bool(log)
        self._world = bool(world)

    def _kept(self, message):
        kind = message.get("type")
        if kind == "event":
            if isinstance(self._events, bool):
                return self._events
            return any(_matches(p, message.get("name", "")) for p in self._events)
        if kind == "log":
            return self._log
        if kind in _WORLD:
            return self._world
        return True

    def _note(self, message):
        kind = message.get("type")
        if kind == "shares":
            self.shares = dict(message.get("shares", {}))
        elif kind == "world":
            self.world = World(message)
        elif kind == "world.update" and self.world is not None:
            self.world.apply(message)
        elif kind == "world.end":
            self.world = None

    def __aiter__(self):
        return self

    async def __anext__(self):
        """The next kept message. The iteration ends when the stream closes cleanly (the game quit
        or the stream was turned off); a connection lost any other way raises StreamUnavailable."""
        while True:
            try:
                message = json.loads(await self._ws.recv())
            except ConnectionClosedOK:
                raise StopAsyncIteration from None
            except ConnectionClosed as e:
                raise StreamUnavailable(f"the connection to the stream was lost ({e})") from None
            self._note(message)
            if self._kept(message):
                return message

    async def close(self):
        """Closes the connection; `async with` closes it on leaving."""
        await self._ws.close()


class connect: # noqa: N801  (used as `async with connect() as client`)
    """Connects to the stream, as `async with stream.connect() as client`, and gives the
    [StreamClient][proleak.stream.StreamClient]. Raises
    [StreamUnavailable][proleak.stream.StreamUnavailable] when the stream is off or refuses.

    Args:
        game_dir: The game folder whose `stream.json` names the port and the token (see
            [find][proleak.stream.find]).
        port: The stream's port, in place of reading `stream.json`; `token` comes with it.
        token: The stream's token, with `port`.

    Example:
        import asyncio

        from proleak import stream

        async def main():
            async with stream.connect() as client:
                client.keep(events=["wave.*", "unit.built"], world=False)
                async for message in client:
                    print(message["name"], message["fields"])

        asyncio.run(main())
    """

    def __init__(self, game_dir=None, *, port=None, token=None):
        self._game_dir = game_dir
        self._port = port
        self._token = token
        self._client = None

    async def __aenter__(self):
        port, token = (self._port, self._token) if self._port is not None else find(self._game_dir)
        try:
            # ProLeak bounds what it sends per client; a whole world or a long log line may exceed websockets' 1 MiB default.
            ws = await _ws_connect(f"ws://127.0.0.1:{port}/?token={token}", open_timeout=5, max_size=None)
        except InvalidStatus as e:
            raise StreamUnavailable(f"the stream refused the connection (HTTP {e.response.status_code}); "
                                    "the token may have been renewed in the Mods menu, so read it again") from None
        except OSError as e:
            raise StreamUnavailable(f"nothing listens on 127.0.0.1:{port} ({e})") from None
        try:
            hello = json.loads(await ws.recv())
        except ConnectionClosed as e:
            await ws.close()
            raise StreamUnavailable(f"the stream closed before its greeting ({e})") from None
        if hello.get("protocol") != PROTOCOL:
            await ws.close()
            raise StreamUnavailable(f"the stream speaks protocol {hello.get('protocol')}, this client {PROTOCOL}: "
                                    "install the proleak package of the game's ProLeak version")
        self._client = StreamClient(ws, hello)
        return self._client

    async def __aexit__(self, *exc):
        if self._client is not None:
            await self._client.close()
