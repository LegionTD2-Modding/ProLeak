# proleak-client

Receive Legion TD 2 events from [ProLeak](https://github.com/LegionTD2-Modding/ProLeak)'s event
stream, for overlays, bots and scripts.

Turn the stream on in the game first: Mods > Advanced > Turn on the stream. ProLeak then writes
the port and the token to `ProLeak/data/stream.json` in the game folder, and this package reads
them from there.

```python
import asyncio
import proleak_client

async def main():
    async with proleak_client.connect() as client:
        await client.subscribe(["wave.*", "unit.built"], log=False)
        async for message in client:
            if message["type"] == "event":
                print(message["name"], message["fields"])

asyncio.run(main())
```

`connect()` finds the game in Steam's default library; pass the game folder
(`connect("/path/to/Legion TD 2")`) or set `PROLEAK_GAME` when it is elsewhere, or give
`port=` and `token=` directly. [Stream events](https://proleak.org/stream-events/) in the ProLeak
documentation describes the messages.

## License

GNU Affero General Public License v3.0.
