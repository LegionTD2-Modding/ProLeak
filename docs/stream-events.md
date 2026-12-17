---
icon: material/broadcast
---

# Stream events

ProLeak can stream game events and state to external programs such as OBS overlays, Twitch bots,
scripts and game viewers. It uses a WebSocket on `127.0.0.1`, disabled by default. Slow clients
do not slow down the game.

## Turning it on

Open **Mods**, select **Advanced** and press **Turn on the stream**. ProLeak saves the setting
and starts the stream automatically on future startups. In `ProLeak/config/proleak.yml`:

```yaml
stream: true  # (1)!
stream_port: 47600  # (2)!
stream_origins: ["null"]  # (3)!
```

1. Start listening when the game starts.
2. On `127.0.0.1`.
3. Allowed browser origins. `"null"` allows pages loaded from local files, such as an OBS
    overlay. See [Access](#access).

While the stream is active, ProLeak maintains `ProLeak/data/stream.json`:

```json
{"port": 47600, "token": "3f9a0c..."}
```

ProLeak deletes the file when the stream stops. It generates a token on the first stream startup
and saves it as `stream_token` in `proleak.yml`. **New token** in `Mods > Advanced` replaces it
and disconnects all clients using the old token. Clients can reconnect with the new token from
`stream.json`.

## Shared data

The stream settings in `Mods > Advanced` control which data every client receives. Clients
cannot request additional data.

| Setting | Key | Default | Sends |
|---|---|---|---|
| **Share events** | `stream_events` | on | The [game events](api/events.md), excluding raw network events (`net.*`). |
| **Share log lines** | `stream_log` | off | ProLeak and plugin log lines, which may contain local folder paths. |
| **Share the world** | `stream_world` | on | All players and units in the current game. See [The world](#the-world). |
| **World updates a second** | `stream_world_rate` | 5 | World updates per second, from 1 to 30. |

Changes apply immediately and connected clients receive a `shares` message. ProLeak sends
events, logs and world data only when a client is connected. It also reads the world only then.

## Game Viewer

[Game Viewer](https://github.com/LegionTD2-Modding/Game-Viewer) uses the stream to display a
live top-down view of any game you play, spectate or replay in a browser tab. It shows every
lane, its fighters and moving units, the kings and their upgrades, and each player's gold,
income, sends and leaks beside the map. Hover over a unit to see its card.

![Game Viewer drawing a game from the stream](images/home/stream.webp)

To run it:

1. In the game, open **Mods**, the **Advanced** tab, press **Turn on the stream**, and leave
    **Share the world** on.
2. Install [uv](https://docs.astral.sh/uv/getting-started/installation/) and
    [git](https://git-scm.com/downloads), then start Game Viewer in a terminal:

    ```sh
    uvx --from git+https://github.com/LegionTD2-Modding/Game-Viewer game-viewer
    ```

    The first launch downloads Game Viewer, the [proleak](https://pypi.org/project/proleak/)
    package and Python if Python 3.12 or later is not installed. Alternatively, use
    `pip install git+https://github.com/LegionTD2-Modding/Game-Viewer`, then run `game-viewer`.

3. Play, spectate or replay a game. Game Viewer opens a browser tab at
    `http://127.0.0.1:47610/game/<id>`. An existing tab automatically switches to the next game.
    `http://127.0.0.1:47610/` lists previously viewed games.
4. Stop it with ++ctrl+c++ in its terminal.

The terminal reports whether Game Viewer is waiting for the stream or for **Share the world** to
be enabled. Start Game Viewer before or after the game. It reconnects automatically when the
game restarts.

Game Viewer reads the port and token from `stream.json` and sends no `Origin` header, so
`stream_origins` does not need changing. It looks for the game in Steam's default library
(`~/.local/share/Steam/steamapps/common/Legion TD 2` on Linux,
`C:\Program Files (x86)\Steam\steamapps\common\Legion TD 2` on Windows). If your game is in
another library, specify it with `--game` or the `PROLEAK_GAME` environment variable.

| Option | Default | Effect |
|---|---|---|
| `--port` | `47610` | The page's port on `127.0.0.1`. |
| `--game` | `PROLEAK_GAME`, else Steam's default library | The game folder, for `stream.json` and the unit icons. |
| `--no-browser` | off | Print each game's address instead of opening a tab. |

While Game Viewer receives world data, ProLeak requests the entire map from the server to keep
all lanes up to date (see `view` in [The world](#the-world)).

## Access

- Every client must include the token in the URL: `ws://127.0.0.1:47600/?token=<token>`. Missing
  or incorrect tokens receive HTTP 403.
- Browsers add an `Origin` header identifying the connecting page. Only origins in
  `stream_origins` are allowed. Pages loaded from local files (such as a file-based OBS browser
  source) use origin `null`. Programs without an `Origin` header, such as the Python client,
  need only the token.
- Up to 8 clients can connect at once.
- Keep your game folder private because `stream.json` contains the token.

!!! warning "Listing `null`"

    Local files and sandboxed frames on any website also have origin `null`. If you allow
    `null`, the token is the only protection against other such pages. Do not include it in
    published pages.

## Messages

Each message is a JSON text frame. On connection, the server sends a hello message describing
shared data and available events:

```json
{
  "type": "hello",
  "protocol": 2,
  "proleak": "0.1.0",
  "shares": {"events": true, "log": false, "world": 10},
  "events": ["chat.received", "unit.built", "..."]
}
```

`world` is the world update rate in updates per second, or 0 if world data is disabled. `events`
is empty if event sharing is disabled.

| `type` | Fields |
|---|---|
| `shares` | `shares`, as in `hello`: the settings changed |
| `event` | `name`, `phase` (`pre` or `post`), `cancelled`, `frame`, `time` (UTC), `fields` (as the events reference lists them, with units and players by id) |
| `log` | `time`, `level`, `source` (a plugin id, or `core`), `message` |
| `world`, `world.update`, `world.end` | See [The world](#the-world) |
| `dropped` | `count`: messages this client missed since the last report |
| `error` | `message`: why a frame was rejected. Text frames receive `the stream takes no requests` without closing the connection. Binary, fragmented or oversized frames (over 64 KB) close it |

Each event is sent once in its post phase, and also in its pre phase if a plugin handles that
phase.

Slow clients drop messages instead of blocking the game. They receive a `dropped` message before
the next delivered message. ProLeak disconnects clients that accept no data for 10 s.

## The world

When world sharing is enabled, clients receive a full snapshot of the current game (`world`),
followed by changes (`world.update`) at the configured rate. `world.end` marks the end of the
displayed game or world sharing. New clients and clients that missed messages receive another
full `world` snapshot.

```json
{
  "type": "world", "frame": 1234, "time": "2026-11-27T18:00:00.123Z",
  "game": {"wave": 7, "phase": "fight", "countdown": 35, "paused": false,
           "enemies": {"west": 12, "east": 9},
           "view": [3.5, 60.2, 40.1, 101.5]},
  "map": {"regions": {"Lane1": [8, 77.5, 17, 91.5],
                      "LKing": [18, 38, 27, 46]}},
  "players": [{"slot": 1, "name": "Kidev", "team": 1, "gold": 412,
               "mythium": 40, "income": 38, "workers": 6, "food": 20,
               "food_cap": 24, "value": 1240, "connected": true,
               "afk": false, "legion": "element_legion_id",
               "mastermind": "", "rolls": [], "spell": "", "rerolls": 0,
               "attacking": 5, "defending": 5, "leaked": {"7": 0},
               "sent": {"7": ["imp_unit_id"]}, "received": {"7": []},
               "king_upgrades": {"attack": 2, "regen": 0, "spell": 1},
               "king_sent": {"7": ["king_attack_research_id"]},
               "king_received": {"7": []}, "lane": [8, 77.5, 17, 91.5],
               "rating": 1650,
               "rank": {"icon": "icons/Ranks/Platinum.png",
                        "division": "IV", "color": "74c3cc"},
               "avatar": "icons/Avatars/Peewee.png",
               "image": "Icons/Element.png", "build": []}],
  "teams": [{"id": 1, "players": [1, 2], "king": 21}],
  "units": [{"id": 812, "gen": 3, "type": "mudman_unit_id",
             "kind": "fighter", "owner": 1, "color": 1,
             "x": 10.5, "z": 82,
             "hp": 420, "max_hp": 600, "alive": true, "hidden": false,
             "placed": -1, "fighter": 845, "target": 901,
             "mana": 12, "max_mana": 40, "spell": "",
             "buffs": {"energize_buff_id": 1}}]
}
```

- `map.regions`: named map areas as `[left, bottom, right, top]` in map units, including lanes
  (`Lane1`...), spawns (`Spawn1`...), king areas and connecting paths.
- `phase`: `build`, `fight` or `none`. `countdown`: seconds shown on the wave timer. `paused`:
  whether the timer is stopped. `enemies`: the remaining enemies on each side during a fight, as
  shown on the top bar.
- `view`: the last area requested from the server as `[left, bottom, right, top]`. The server
  updates units inside this area. Units outside it stop updating and become `hidden`, and newly
  spawned units outside it are received only once the area includes them. Normally the requested
  area follows the camera and expands as it zooms out. While a client receives world data,
  ProLeak requests the entire map to keep every lane updated. It restores camera-based requests
  when no clients receive world data. Server-side fog of war still applies.
- `rating`: the rating shown on the loading screen (0 if none). `rank`: the game's rank icon,
  division and color. `avatar` and `image` (the legion or playstyle icon) are paths relative to
  the game's HUD images (`uiresources/AeonGT/hud/img`).
- `mastermind`: the player's Mastermind playstyle (`greed_mastermind_id`), or "" for another
  legion. `rolls`: available fighters in the current roll (unit type IDs). `spell`: the chosen
  legion spell (powerup ID), or "" before selection. `rerolls`: the number of roll changes that
  introduce a previously unavailable fighter, excluding the initial Mastermind selection.
- An enemy's `gold`, `mythium`, `income`, `workers`, `food`, `food_cap`, `value` and `rerolls`
  are `null` unless you are spectating, because the server does not send them to players.
  `build` contains enemy fighters as last shown on the scoreboard (Tab), `[{"type", "x", "z"}]`
  at the start of their last fight. It is empty for other players.
- `kind`: `fighter`, `wave_fighter`, `worker`, `king`, `mercenary`, `wave` or `other`. Placed
  fighters remain `hidden` while a separate `wave_fighter` fights for them. `fighter` identifies
  a placed fighter's wave fighter, and `placed` identifies a wave fighter's placed fighter (-1
  if none).
- `color`: the player whose color the unit uses. Mercenaries have a shared `owner`, while
  `color` identifies the sending player.
- `target`: the unit being attacked, or -1 if none.
- `mana` and `max_mana`. `spell`: the legion spell on the fighter (powerup ID, or "" if none).
  `buffs`: the unit's buffs and stack counts.
- `leaked`, `sent` and `received` contain each wave's leak percentage and sent and received
  mercenaries. `king_sent` and `king_received` contain king upgrades by wave, as displayed with
  the sends. `king_upgrades`: purchased levels.
- Positions are rounded to 0.01, health and mana to 0.1.

`world.update` contains only changes:

```json
{
  "type": "world.update", "frame": 1240, "time": "...",
  "game": {"phase": "build"},
  "players": {"1": {"gold": 430}},
  "units": {"812": {"x": 10.7, "hp": 380}},
  "gone": [845]
}
```

Merge each record in `units` into the unit with the same ID. If its `gen` changes or the ID is
new, the full record replaces the old unit (IDs may be reused after a unit dies). `teams`, if
present, contains the full team list. `map` also contains the full map when its regions load
after the first snapshot. `world.end` contains only `type` and `time`.

## Clients

Stream clients run outside the game. Start and stop them yourself. They do not appear in
the Mods menu.

=== ":material-monitor: OBS overlay"

    This HTML overlay runs as an OBS browser source. Its URL includes the token as
    `file:///path/overlay.html?token=<token>`, copied from `stream.json` (copy it again after
    **New token**). Add `"null"` to `stream_origins`:

    ```html
    <!doctype html>
    <meta charset="utf-8">
    <body style="color: white; font: 24px sans-serif">
    <div id="wave"></div>
    <script>
      const token = new URLSearchParams(location.search).get("token");
      const ws = new WebSocket(`ws://127.0.0.1:47600/?token=${token}`);
      ws.onmessage = (m) => {
        const msg = JSON.parse(m.data);
        if (msg.type === "event" && msg.name === "wave.started") {
          const wave = document.getElementById("wave");
          wave.textContent = `Wave ${msg.fields.wave}`;
        }
      };
    </script>
    ```

=== ":material-language-python: Python"

    `proleak.stream` in the [proleak](https://pypi.org/project/proleak/) package reads
    `stream.json` automatically, filters messages and maintains the current world state:

    ```python
    import asyncio
    from proleak import stream

    async def main():
        async with stream.connect() as client:
            client.keep(events=["unit.built"], world=False)
            async for message in client:
                print(message["name"], message["fields"])

    asyncio.run(main())
    ```
