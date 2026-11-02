import asyncio
import importlib
import json
import sys

import pytest
from websockets.asyncio.server import serve

from proleak import stream
from proleak.stream import StreamUnavailable

TOKEN = "0123456789abcdef0123456789abcdef"


HELLO = {"type": "hello", "protocol": 2, "proleak": "0.1.0", "shares": {"events": True, "log": True, "world": 10},
         "events": ["unit.built", "wave.started"]}
UNIT = {"id": 812, "gen": 3, "type": "mudman_unit_id", "kind": "fighter", "owner": 1, "x": 10, "z": 82, "hp": 600}
SENT = [
    {"type": "event", "name": "unit.built", "fields": {"unit": 6}},
    {"type": "event", "name": "wave.started", "fields": {"wave": 7}},
    {"type": "log", "source": "core", "message": "hi"},
    {"type": "world", "frame": 1, "game": {"wave": 7, "phase": "fight"}, "map": {"regions": {"Lane1": [8, 77.5, 17, 91.5]}},
     "players": [{"slot": 1, "name": "Kidev", "gold": 400}], "teams": [{"id": 1, "players": [1], "king": 21}], "units": [UNIT]},
    {"type": "world.update", "frame": 2, "players": {"1": {"gold": 430}}, "units": {"812": {"x": 11}}},
    {"type": "shares", "shares": {"events": True, "log": False, "world": 5}},
    {"type": "world.update", "frame": 3, "units": {"812": {"gen": 4, "type": "peewee_unit_id", "x": 1, "z": 2}}},
    {"type": "event", "name": "wave.started", "fields": {"wave": 8}},
]


class Stub:
    """Answers like ProLeak: refuses a wrong token, says hello, then sends what it shares. It
    records anything a client sends (a client never should)."""

    def __init__(self, messages=()):
        self.messages = list(messages)
        self.received = []
        self.origins = []

    async def handler(self, ws):
        self.origins.append(ws.request.headers.get("Origin"))
        if f"token={TOKEN}" not in ws.request.path:
            await ws.close(1008)
            return
        await ws.send(json.dumps(HELLO))
        for m in self.messages:
            await ws.send(json.dumps(m))
        async for raw in ws:
            self.received.append(raw)

    def process_request(self, connection, request):
        if f"token={TOKEN}" not in request.path:
            return connection.respond(403, "Forbidden\n")
        return None


def run(coro):
    return asyncio.run(coro)


def write_game(tmp_path, port):
    data = tmp_path / "ProLeak" / "data"
    data.mkdir(parents=True)
    (data / "stream.json").write_text(json.dumps({"port": port, "token": TOKEN}))
    return tmp_path


def collect(stub, count, setup=lambda client: None, game=None):
    """The first `count` messages a client keeps, and the client."""
    async def main():
        async with serve(stub.handler, "127.0.0.1", 0, process_request=stub.process_request) as server:
            port = server.sockets[0].getsockname()[1]
            target = stream.connect(write_game(game, port)) if game else stream.connect(port=port, token=TOKEN)
            async with target as client:
                setup(client)
                got = []
                async for message in client:
                    got.append(message)
                    if len(got) == count:
                        break
                return got, client
    return run(main())


def test_reads_the_stream_file_and_receives_what_is_shared_without_asking(tmp_path):
    stub = Stub(SENT)
    got, client = collect(stub, len(SENT), game=tmp_path)
    assert got == SENT
    assert client.events == ["unit.built", "wave.started"]
    assert stub.received == []                        # the stream takes no requests
    assert stub.origins == [None]                     # a script sends no Origin, so no origin list is needed


def test_shares_come_from_hello_and_follow_shares_messages():
    stub = Stub(SENT)
    got, client = collect(stub, 6)
    assert got[-1]["type"] == "shares"
    assert client.shares == {"events": True, "log": False, "world": 5}


def test_keep_filters_events_by_pattern_and_drops_log_and_world():
    stub = Stub(SENT)
    got, _ = collect(stub, 3, setup=lambda c: c.keep(events=["wave.*"], log=False, world=False))
    assert [m.get("name", m["type"]) for m in got] == ["wave.started", "shares", "wave.started"]


def test_the_world_is_kept_up_to_date_even_when_its_messages_are_not_kept():
    stub = Stub(SENT)
    got, client = collect(stub, 5, setup=lambda c: c.keep(world=False))
    assert got[-1] == {"type": "event", "name": "wave.started", "fields": {"wave": 8}}
    world = client.world
    assert world.game == {"wave": 7, "phase": "fight"}
    assert world.map["regions"]["Lane1"] == [8, 77.5, 17, 91.5]
    assert world.players[1]["gold"] == 430
    assert world.teams == [{"id": 1, "players": [1], "king": 21}]
    assert world.frame == 3


def test_world_replaces_unit_on_new_gen():
    world = stream.World(SENT[3])
    world.apply({"type": "world.update", "units": {"812": {"x": 11}}})
    assert world.units[812]["type"] == "mudman_unit_id" and world.units[812]["x"] == 11
    world.apply({"type": "world.update", "units": {"812": {"gen": 4, "type": "peewee_unit_id", "x": 1, "z": 2}}})
    assert world.units[812] == {"gen": 4, "type": "peewee_unit_id", "x": 1, "z": 2}
    world.apply({"type": "world.update", "gone": [812]})
    assert 812 not in world.units


def test_a_map_that_comes_later_replaces_the_empty_one():
    world = stream.World(dict(SENT[3], map={"regions": {}}))
    world.apply({"type": "world.update", "map": {"regions": {"Lane1": [8, 77.5, 17, 91.5]}}})
    assert world.map["regions"]["Lane1"] == [8, 77.5, 17, 91.5]


def test_world_end_clears_the_world():
    stub = Stub([SENT[3], {"type": "world.end", "time": "t"}, SENT[0]])
    got, client = collect(stub, 3)
    assert got[1]["type"] == "world.end"
    assert client.world is None


def test_an_update_before_any_whole_world_is_ignored():
    stub = Stub([SENT[4], SENT[0]])
    _, client = collect(stub, 2)
    assert client.world is None


def test_patterns_stand_for_whole_name_parts():
    from proleak.stream import _matches
    assert _matches("wave.*", "wave.started")
    assert _matches("*", "unit.built")
    assert _matches("unit.*.x", "unit.a.b.x")
    assert not _matches("wave.*", "wave")
    assert not _matches("wav*", "wave.started")


def test_another_protocol_is_refused():
    async def handler(ws):
        await ws.send(json.dumps({"type": "hello", "protocol": 1, "events": []}))
        await ws.wait_closed()

    async def main():
        async with serve(handler, "127.0.0.1", 0) as server:
            port = server.sockets[0].getsockname()[1]
            async with stream.connect(port=port, token=TOKEN):
                pass

    with pytest.raises(StreamUnavailable, match="protocol 1"):
        run(main())


def test_a_port_and_token_can_be_given_directly():
    stub = Stub()

    async def main():
        async with serve(stub.handler, "127.0.0.1", 0, process_request=stub.process_request) as server:
            port = server.sockets[0].getsockname()[1]
            async with stream.connect(port=port, token=TOKEN) as client:
                return client.hello["proleak"]

    assert run(main()) == "0.1.0"


def test_a_wrong_token_is_refused():
    stub = Stub()

    async def main():
        async with serve(stub.handler, "127.0.0.1", 0, process_request=stub.process_request) as server:
            port = server.sockets[0].getsockname()[1]
            async with stream.connect(port=port, token="f" * 32):
                pass

    with pytest.raises(StreamUnavailable, match="refused"):
        run(main())


def test_a_stream_that_is_off_says_how_to_turn_it_on(tmp_path):
    with pytest.raises(StreamUnavailable, match="Mods"):
        run(stream.connect(tmp_path).__aenter__())


def test_nothing_listening_is_unavailable(tmp_path):
    async def main():
        async with stream.connect(port=1, token=TOKEN):
            pass

    with pytest.raises(StreamUnavailable, match="nothing"):
        run(main())


def test_the_game_folder_comes_from_the_environment(tmp_path, monkeypatch):
    write_game(tmp_path, 47600)
    monkeypatch.setenv("PROLEAK_GAME", str(tmp_path))
    assert stream.find() == (47600, TOKEN)


def serve_with(handler):
    return serve(handler, "127.0.0.1", 0)


def test_a_server_that_hangs_up_before_its_greeting_is_unavailable():
    async def handler(ws):
        await ws.close(1011)

    async def main():
        async with serve_with(handler) as server:
            port = server.sockets[0].getsockname()[1]
            async with stream.connect(port=port, token=TOKEN):
                pass

    with pytest.raises(StreamUnavailable, match="greeting"):
        run(main())


def test_a_lost_connection_is_an_error_and_a_clean_close_ends_the_iteration():
    async def handler(ws):
        await ws.send(json.dumps({"type": "hello", "protocol": 2, "events": []}))
        await ws.close(1011 if "lose" in ws.request.path else 1000)

    async def main(path_hint):
        async with serve_with(handler) as server:
            port = server.sockets[0].getsockname()[1]
            async with stream.connect(port=port, token=TOKEN + path_hint) as client:
                return [m async for m in client]

    assert run(main("")) == []
    with pytest.raises(StreamUnavailable, match="lost"):
        run(main("&lose"))


def test_large_messages_arrive():
    big = "x" * (3 * 1024 * 1024)

    async def handler(ws):
        await ws.send(json.dumps({"type": "hello", "protocol": 2, "events": []}))
        await ws.send(json.dumps({"type": "log", "message": big}))

    async def main():
        async with serve_with(handler) as server:
            port = server.sockets[0].getsockname()[1]
            async with stream.connect(port=port, token=TOKEN) as client:
                async for m in client:
                    return m

    assert run(main())["message"] == big


def test_without_websockets_the_import_says_the_module_is_for_programs_outside_the_game(monkeypatch):
    # The game's Python has no websockets: a plugin importing the module learns what it is for.
    for name in [n for n in sys.modules if n == "websockets" or n.startswith("websockets.")]:
        monkeypatch.delitem(sys.modules, name)
    monkeypatch.setitem(sys.modules, "websockets", None)
    monkeypatch.delitem(sys.modules, "proleak.stream")
    with pytest.raises(ImportError, match="programs outside the game.*proleak.on"):
        importlib.import_module("proleak.stream")


def test_with_websockets_the_module_imports():
    assert importlib.import_module("proleak.stream").connect is stream.connect
