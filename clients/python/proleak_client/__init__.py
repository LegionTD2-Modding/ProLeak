"""Receive Legion TD 2 events from ProLeak's leak stream.

    import asyncio
    import proleak_client

    async def main():
        async with proleak_client.connect() as client:
            await client.subscribe(["wave.*", "unit.built"])
            async for message in client:
                print(message)

    asyncio.run(main())

Turn the stream on in the game first: Mods > Advanced > Turn on the stream.
"""
import json
import os
import pathlib

from websockets.asyncio.client import connect as _ws_connect
from websockets.exceptions import ConnectionClosed, ConnectionClosedOK, InvalidStatus

__all__ = ["StreamClient", "StreamUnavailable", "connect", "find"]

_STEAM_GAME = ("steamapps", "common", "Legion TD 2")
_DEFAULT_GAMES = (
    pathlib.Path.home() / ".local" / "share" / "Steam" / pathlib.Path(*_STEAM_GAME),
    pathlib.Path("C:/Program Files (x86)/Steam") / pathlib.Path(*_STEAM_GAME),
)


class StreamUnavailable(Exception):
    """The stream is off, refused the connection, or nothing listens on its port."""


def find(game_dir=None):
    """`(port, token)` from `<game>/ProLeak/data/stream.json`. The game folder is `game_dir`, else
    the `PROLEAK_GAME` environment variable, else Steam's default library folder."""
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


class StreamClient:
    """One connection to the stream. Iterate it for messages (dicts); `hello` is the greeting and
    `events` the event names that can be subscribed to."""

    def __init__(self, ws, hello):
        self._ws = ws
        self.hello = hello
        self.events = list(hello.get("events", []))

    async def subscribe(self, events=(), log=False):
        """Receive the events matching `events` (names; `*` stands for whole name parts, as in
        `"wave.*"`) and, with `log=True`, ProLeak's log lines. Replaces the previous subscription."""
        await self._ws.send(json.dumps({"type": "subscribe", "events": list(events), "log": bool(log)}))

    def __aiter__(self):
        return self

    async def __anext__(self):
        """The next message. The iteration ends when the stream closes cleanly (the game quit or
        the stream was turned off); a connection lost any other way raises StreamUnavailable."""
        try:
            return json.loads(await self._ws.recv())
        except ConnectionClosedOK:
            raise StopAsyncIteration from None
        except ConnectionClosed as e:
            raise StreamUnavailable(f"the connection to the stream was lost ({e})") from None

    async def close(self):
        await self._ws.close()


class connect:  # noqa: N801  (used as `async with connect() as client`)
    """Connect to the stream of the game in `game_dir` (see [find]), or to `port` with `token`."""

    def __init__(self, game_dir=None, *, port=None, token=None):
        self._game_dir = game_dir
        self._port = port
        self._token = token
        self._client = None

    async def __aenter__(self):
        port, token = (self._port, self._token) if self._port is not None else find(self._game_dir)
        try:
            # ProLeak bounds what it sends per client; a long log line may exceed websockets' 1 MiB default.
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
        self._client = StreamClient(ws, hello)
        return self._client

    async def __aexit__(self, *exc):
        if self._client is not None:
            await self._client.close()
