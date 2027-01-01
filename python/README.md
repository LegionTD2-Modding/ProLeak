# proleak

The plugin API of [ProLeak](https://proleak.org/), the modding platform for Legion TD 2, and
`proleak.stream`, a client that reads live game data from ProLeak's leak stream.

```sh
pip install proleak
```

The package has the same version number as ProLeak. Install the version your plugin requires in its
`proleak:` range, or the version of ProLeak that runs the stream. It requires Python 3.12 or later.

## Writing plugins

ProLeak includes this package and runs plugins inside the game. Install it from PyPI to get
autocompletion, type checking and docstrings in your editor. Outside the game, calls that access
the game raise an error.

A plugin is a folder in `ProLeak/plugins/` in the game folder, with two files. `plugin.yml`
describes the plugin:

```yaml
id: my.wave-toast
name: Wave toast
version: 0.1.0
author: me
description: Shows each wave and how your value compares.
proleak: ">=1.0"
```

`main.py` contains its code:

```python
from proleak import on, ui, world


@on("wave.started")
def announce(ev):
    me = world.me()
    if me is None:
        return
    wave = ev.info
    ui.toast(f"{wave.name}: recommended {wave.recommended_value}, yours {me.value}", header=f"Wave {ev.wave}")
```

Check a plugin without starting the game:

```sh
python -m proleak.check path/to/my.wave-toast
```

[Your first plugin](https://proleak.org/first-plugin/) explains this example step by step. The
[documentation](https://proleak.org/api/) also covers game modes, events, menus and every module.

## Reading the leak stream

`proleak.stream` receives Legion TD 2 events and the game world from the leak stream, for
overlays, bots, scripts and programs that draw the game. It runs outside the game.

Start the stream in the game first: open **Mods**, select **Advanced** and press **Turn on the
stream**. ProLeak writes the port and the token to `ProLeak/data/stream.json` in the game folder,
and `proleak.stream` reads them from there. The settings in the same tab control what the stream
shares (events, log lines and the world), and programs cannot request more.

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
  (`world` is the number of updates per second, 0 when disabled). It follows changes made in the
  game.
- `client.keep(events=True, log=True, world=True)`: the messages the iteration returns. `events`
  accepts event names and patterns (`*` stands for whole name parts), or True or False.
- `client.world`: the game shown, kept up to date from the stream's world messages whether the
  program keeps them or not: `game`, `map`, `players` by slot, `teams` and `units` by id. None
  when no game is shown or the world is not shared.

`stream.connect()` finds the game in Steam's default library. Pass the game folder
(`stream.connect("/path/to/Legion TD 2")`) or set `PROLEAK_GAME` when it is elsewhere, or give
`port=` and `token=` directly. [Stream events](https://proleak.org/stream-events/) in the ProLeak
documentation describes the messages.
