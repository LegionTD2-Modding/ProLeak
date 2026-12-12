# proleak

The plugin API of [ProLeak](https://github.com/LegionTD2-Modding/ProLeak), the mod loader for
Legion TD 2, and `proleak.stream`, a client of ProLeak's leak stream.

```sh
pip install proleak
```

The version matches ProLeak's: install the one your plugin's `proleak:` range names, or the one
matching the ProLeak that runs the stream.

## Writing plugins

ProLeak carries this package inside the game and runs plugins against it. The copy on PyPI gives
an editor the same modules, signatures and docstrings, for completion and type checks while
writing a plugin. Outside the game every call that reaches the game raises an error.

The [documentation](https://proleak.org/) describes every module and has guides for writing
plugins.

## Reading the leak stream

`proleak.stream` receives Legion TD 2 events and the game world from the leak stream, for
overlays, bots, scripts and programs that draw the game. It runs outside the game.

Turn the stream on in the game first: Mods > Advanced > Turn on the stream. ProLeak then writes
the port and the token to `ProLeak/data/stream.json` in the game folder, and `proleak.stream`
reads them from there. What the stream sends (events, log lines, the world and how often) is set
under the stream in the same tab, and a program cannot ask for more.

```python
import asyncio
from proleak import stream

async def main():
    async with stream.connect() as client:
        print("the stream shares", client.shares)
        client.keep(events=["wave.*", "unit.built"], log=False, world=False)
        async for message in client:
            print(message["name"], message["fields"])
            if client.world is not None:
                print(len(client.world.units), "units on the map")

asyncio.run(main())
```

- `client.shares`: what the stream shares, as `{"events": True, "log": False, "world": 10}`
  (`world` is its updates a second, 0 when off). It follows changes made in the game.
- `client.keep(events=True, log=True, world=True)`: the messages the iteration returns. `events`
  takes event names and patterns (`*` stands for whole name parts), or True or False.
- `client.world`: the game shown, kept up to date from the stream's world messages whether the
  program keeps them or not: `game`, `map`, `players` by slot, `teams` and `units` by id. None
  when no game is shown or the world is not shared.

`stream.connect()` finds the game in Steam's default library. Pass the game folder
(`stream.connect("/path/to/Legion TD 2")`) or set `PROLEAK_GAME` when it is elsewhere, or give
`port=` and `token=` directly. [Stream events](https://proleak.org/stream-events/) in the ProLeak
documentation describes the messages.
