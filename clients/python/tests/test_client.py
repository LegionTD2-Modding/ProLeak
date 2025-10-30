import asyncio
import json

import pytest
from websockets.asyncio.server import serve

import proleak_client
from proleak_client import StreamUnavailable

TOKEN = "0123456789abcdef0123456789abcdef"


class Stub:
    """Answers like ProLeak: refuses a wrong token, says hello, sends events matching the subscription."""

    def __init__(self):
        self.subscriptions = []
        self.origins = []

    async def handler(self, ws):
        self.origins.append(ws.request.headers.get("Origin"))
        if f"token={TOKEN}" not in ws.request.path:
            await ws.close(1008)
            return
        await ws.send(json.dumps({"type": "hello", "protocol": 1, "proleak": "0.1.0", "events": ["unit.built", "wave.started"]}))
        async for raw in ws:
            msg = json.loads(raw)
            self.subscriptions.append(msg)
            if "unit.*" in msg["events"]:
                await ws.send(json.dumps({"type": "event", "name": "unit.built", "fields": {"unit": 6}}))
            if msg.get("log"):
                await ws.send(json.dumps({"type": "log", "source": "core", "message": "hi"}))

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


def test_reads_the_stream_file_subscribes_and_iterates(tmp_path):
    stub = Stub()

    async def main():
        async with serve(stub.handler, "127.0.0.1", 0, process_request=stub.process_request) as server:
            port = server.sockets[0].getsockname()[1]
            async with proleak_client.connect(write_game(tmp_path, port)) as client:
                assert client.events == ["unit.built", "wave.started"]
                await client.subscribe(["unit.*"], log=True)
                got = []
                async for message in client:
                    got.append(message)
                    if len(got) == 2:
                        break
                return got

    got = run(main())
    assert got == [{"type": "event", "name": "unit.built", "fields": {"unit": 6}},
                   {"type": "log", "source": "core", "message": "hi"}]
    assert stub.subscriptions == [{"type": "subscribe", "events": ["unit.*"], "log": True}]
    assert stub.origins == [None]                     # a script sends no Origin, so no origin list is needed


def test_a_port_and_token_can_be_given_directly():
    stub = Stub()

    async def main():
        async with serve(stub.handler, "127.0.0.1", 0, process_request=stub.process_request) as server:
            port = server.sockets[0].getsockname()[1]
            async with proleak_client.connect(port=port, token=TOKEN) as client:
                return client.hello["proleak"]

    assert run(main()) == "0.1.0"


def test_a_wrong_token_is_refused():
    stub = Stub()

    async def main():
        async with serve(stub.handler, "127.0.0.1", 0, process_request=stub.process_request) as server:
            port = server.sockets[0].getsockname()[1]
            async with proleak_client.connect(port=port, token="f" * 32):
                pass

    with pytest.raises(StreamUnavailable, match="refused"):
        run(main())


def test_a_stream_that_is_off_says_how_to_turn_it_on(tmp_path):
    with pytest.raises(StreamUnavailable, match="Mods"):
        run(proleak_client.connect(tmp_path).__aenter__())


def test_nothing_listening_is_unavailable(tmp_path):
    async def main():
        async with proleak_client.connect(port=1, token=TOKEN):
            pass

    with pytest.raises(StreamUnavailable, match="nothing"):
        run(main())


def test_the_game_folder_comes_from_the_environment(tmp_path, monkeypatch):
    write_game(tmp_path, 47600)
    monkeypatch.setenv("PROLEAK_GAME", str(tmp_path))
    assert proleak_client.find() == (47600, TOKEN)


def serve_with(handler):
    return serve(handler, "127.0.0.1", 0)


def test_a_server_that_hangs_up_before_its_greeting_is_unavailable():
    async def handler(ws):
        await ws.close(1011)

    async def main():
        async with serve_with(handler) as server:
            port = server.sockets[0].getsockname()[1]
            async with proleak_client.connect(port=port, token=TOKEN):
                pass

    with pytest.raises(StreamUnavailable, match="greeting"):
        run(main())


def test_a_lost_connection_is_an_error_and_a_clean_close_ends_the_iteration():
    async def handler(ws):
        await ws.send(json.dumps({"type": "hello", "events": []}))
        await ws.recv()
        await ws.close(1011 if "lose" in ws.request.path else 1000)

    async def main(path_hint):
        async with serve_with(handler) as server:
            port = server.sockets[0].getsockname()[1]
            async with proleak_client.connect(port=port, token=TOKEN + path_hint) as client:
                await client.subscribe([])
                return [m async for m in client]

    assert run(main("")) == []
    with pytest.raises(StreamUnavailable, match="lost"):
        run(main("&lose"))


def test_large_messages_arrive():
    big = "x" * (3 * 1024 * 1024)

    async def handler(ws):
        await ws.send(json.dumps({"type": "hello", "events": []}))
        await ws.send(json.dumps({"type": "log", "message": big}))

    async def main():
        async with serve_with(handler) as server:
            port = server.sockets[0].getsockname()[1]
            async with proleak_client.connect(port=port, token=TOKEN) as client:
                async for m in client:
                    return m

    assert run(main())["message"] == big
