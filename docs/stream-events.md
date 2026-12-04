---
icon: material/broadcast
---

# Stream events

ProLeak can send what happens in the game to programs outside it: an OBS overlay, a Twitch bot,
a script, a page that draws the game. The stream is a WebSocket on `127.0.0.1`. It is off until
you turn it on, and a slow client never slows the game.

## Turning it on

In the game, open **Mods**, the **Advanced** tab, and press **Turn on the stream**. The setting
is saved, so the stream starts with the game from then on. In `ProLeak/config/proleak.yml`:

```yaml
stream: true  # (1)!
stream_port: 47600  # (2)!
stream_origins: ["null"]  # (3)!
```

1. Listen when the game starts.
2. On `127.0.0.1`.
3. The browser pages allowed to connect. `"null"` lets in a page loaded from a local file,
    such as an OBS overlay. See [Access](#access).

While the stream listens, ProLeak keeps `ProLeak/data/stream.json`:

```json
{"port": 47600, "token": "3f9a0c..."}
```

ProLeak deletes the file when the stream stops. It makes the token the first time the stream
starts, and keeps it as `stream_token` in `proleak.yml` until you press **New token** in
`Mods > Advanced`. A new token disconnects every client that used the old one. Clients then
connect again with the new token from `stream.json`.

## What it shares

The settings in the stream's box in `Mods > Advanced` decide what every client receives.
Clients cannot ask for anything else.

| Setting | Key | Default | Sends |
|---|---|---|---|
| **Share events** | `stream_events` | on | The [game events](events/curated.md). Raw network events (`net.*`) never go out. |
| **Share log lines** | `stream_log` | off | ProLeak's and the plugins' log lines. They may name folders on your computer. |
| **Share the world** | `stream_world` | on | Every player and every unit of the game shown. See [The world](#the-world). |
| **World updates a second** | `stream_world_rate` | 5 | How often the world goes out, 1 to 30. |

A change applies at once, and connected clients get a `shares` message. ProLeak sends events,
log lines and the world only while a client is connected, and reads the world only then.

## Game Viewer

[Game Viewer](https://github.com/LegionTD2-Modding/Game-Viewer) is a program built on the stream.
It draws each game on your screen (one you play, watch or replay) from above in a browser tab,
live: every lane with its fighters and the units walking down it, the kings and their upgrades,
and beside the map each player's gold, income, sends and leaks. Hovering a unit shows its card.

![Game Viewer drawing a game from the stream](images/home/stream.webp)

To run it:

1. In the game, open **Mods**, the **Advanced** tab, press **Turn on the stream**, and leave
    **Share the world** on.
2. Install [uv](https://docs.astral.sh/uv/getting-started/installation/) and
    [git](https://git-scm.com/downloads), then start Game Viewer in a terminal:

    ```sh
    uvx --from git+https://github.com/LegionTD2-Modding/Game-Viewer game-viewer
    ```

    The first start downloads Game Viewer, the [proleak](https://pypi.org/project/proleak/)
    package and, when your computer has no Python 3.12 or later, Python itself. With pip instead:
    `pip install git+https://github.com/LegionTD2-Modding/Game-Viewer`, then `game-viewer`.

3. Play, watch or replay a game. Game Viewer opens a tab for each game on your screen, at
    `http://127.0.0.1:47610/game/<id>`. A tab already open moves on to the next game by itself.
    `http://127.0.0.1:47610/` lists the games it has seen.
4. Stop it with ++ctrl+c++ in its terminal.

The terminal says what Game Viewer waits for: the stream, or **Share the world** when it is off.
Game Viewer can start before the game or after it, and connects again when the game restarts.

Game Viewer reads the stream's port and token from `stream.json` itself and sends no `Origin`,
so `stream_origins` needs no change. It finds the game in Steam's default library
(`~/.local/share/Steam/steamapps/common/Legion TD 2` on Linux,
`C:\Program Files (x86)\Steam\steamapps\common\Legion TD 2` on Windows). A game installed in
another library needs `--game` or the `PROLEAK_GAME` environment variable.

| Option | Default | Effect |
|---|---|---|
| `--port` | `47610` | The page's port on `127.0.0.1`. |
| `--game` | `PROLEAK_GAME`, else Steam's default library | The game folder, for `stream.json` and the unit icons. |
| `--no-browser` | off | Print each game's address instead of opening a tab. |

While Game Viewer receives the world, ProLeak asks the server for the whole map, so every lane
stays up to date (see `view` in [The world](#the-world)).

## Access

- Every client sends the token in the address: `ws://127.0.0.1:47600/?token=<token>`. A
  missing or wrong token is refused with HTTP 403.
- A browser adds an `Origin` header naming the page that connects. Only the origins listed in
  `stream_origins` get in. A page loaded from a local file (an OBS browser source pointing at a
  file) has the origin `null`. Programs that send no `Origin`, such as the Python client, need
  only the token.
- At most 8 clients connect at once.
- `stream.json` holds the token, so keep your game folder private.

!!! warning "Listing `null`"

    Every local file and every sandboxed frame on any website also has the origin `null`. Once
    you list `null`, the token is what keeps other pages out, so keep it out of pages you
    publish.

## Messages

Every message is a JSON text frame. On connecting, the server says hello, with what it shares
and the events it can send:

```json
{
  "type": "hello",
  "protocol": 2,
  "proleak": "0.1.0",
  "shares": {"events": true, "log": false, "world": 10},
  "events": ["chat.received", "unit.built", "..."]
}
```

`world` is the number of world updates a second, 0 when the world is not shared. `events` is
empty when events are not shared.

| `type` | Fields |
|---|---|
| `shares` | `shares`, as in `hello`: the settings changed |
| `event` | `name`, `phase` (`pre` or `post`), `cancelled`, `frame`, `time` (UTC), `fields` (as the events reference lists them, with units and players by id) |
| `log` | `time`, `level`, `source` (a plugin id, or `core`), `message` |
| `world`, `world.update`, `world.end` | See [The world](#the-world) |
| `dropped` | `count`: messages this client missed since the last report |
| `error` | `message`: why a frame was refused. A text frame gets `the stream takes no requests` and the connection stays open. A malformed frame (binary, fragmented, or larger than 64 KB) closes it |

Each event arrives once for its post phase, and also for its pre phase when a plugin handles
that phase.

A client that reads slowly loses messages instead of holding the game back. It gets a `dropped`
message before the next one it receives. ProLeak disconnects a client that accepts no data for
10 s.

## The world

While the world is shared, a client receives the whole state of the game shown (`world`), then
what changed (`world.update`) at the set rate, then `world.end` when no game is shown any more
or the world is no longer shared. A new client, and a client that lost messages, gets a whole
`world` again.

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

- `map.regions`: the map's named areas, `[left, bottom, right, top]` in map units: the lanes
  (`Lane1`...), the spawns (`Spawn1`...), the kings' areas and the paths between them.
- `phase`: `build`, `fight` or `none`. `countdown`: the seconds the game's wave timer shows,
  `paused` whether it stands still. `enemies`: the enemies left on each side in a fight, as the
  game's top bar counts them.
- `view`: the area the game last asked the server for, `[left, bottom, right, top]`. The server
  keeps the units inside it up to date. A unit outside it stops changing and turns `hidden`, and
  a unit that appears outside it reaches your game only once the area covers it. The game asks
  for the area its camera shows, larger as the camera zooms out. While a client receives the
  world, ProLeak makes the game ask for the whole map instead, so every lane stays up to date. It
  gives the camera's area back once no client receives the world. Fog of war still hides what
  the server hides.
- `rating`: the player's rating as the game's loading screen showed it (0 when it showed none).
  `rank`: the game's own icon, division and colour for it. `avatar` and `image` (the legion's or
  playstyle's icon) are paths under the game's HUD images (`uiresources/AeonGT/hud/img`).
- `mastermind`: the mastermind the player plays (`greed_mastermind_id`), or "" for another
  legion. `rolls`: the fighters their roll offers now (unit type ids). `spell`: the legion spell
  they chose (a powerup id), or "" before they choose. `rerolls`: how often their roll changed to bring
  in a fighter it lacked (a Mastermind's first pick from the fighters offered is no reroll).
- An enemy's `gold`, `mythium`, `income`, `workers`, `food`, `food_cap`, `value` and `rerolls`
  are `null` unless you watch the game as a spectator, because the game keeps them from its
  players. `build` holds an enemy's fighters as the game's scoreboard (Tab) last showed them,
  `[{"type", "x", "z"}]` at the start of their last fight. It is empty for the others.
- `kind`: `fighter`, `wave_fighter`, `worker`, `king`, `mercenary`, `wave` or `other`. A placed
  fighter stays `hidden` during a wave while a `wave_fighter` fights for it: `fighter` names the
  wave fighter of a placed one, and `placed` the placed fighter of a wave fighter (-1 for none).
- `color`: the player whose colour the unit wears. A mercenary belongs to an `owner` the game
  keeps for all of them, and `color` is the player who sent it.
- `target`: the unit this one attacks, -1 for none.
- `mana` and `max_mana`. `spell`: the legion spell placed on the fighter (a powerup id, or ""
  for none). `buffs`: the effects on the unit and their stacks.
- `leaked`, `sent` and `received` are by wave: the leaked percent, the mercenaries sent and
  received. `king_sent` and `king_received` are the king upgrades bought by wave, as the game
  shows them with the sends. `king_upgrades`: the levels bought.
- Positions are rounded to 0.01, health and mana to 0.1.

`world.update` holds only what changed:

```json
{
  "type": "world.update", "frame": 1240, "time": "...",
  "game": {"phase": "build"},
  "players": {"1": {"gold": 430}},
  "units": {"812": {"x": 10.7, "hp": 380}},
  "gone": [845]
}
```

A unit in `units` merges into the unit with the same id. When its `gen` differs or the id is new,
the unit arrives whole and replaces the old one (the game gives a dead unit's id to a new one).
`teams`, when present, is the whole list. So is `map`, when the map's regions loaded after the game
was first sent. `world.end` has `type` and `time` only.

## Clients

Programs built on the stream run outside the game. You start and stop them yourself, and the
Mods menu does not list them.

=== ":material-monitor: OBS overlay"

    This overlay is an HTML file shown by an OBS browser source. Its URL carries the token,
    `file:///path/overlay.html?token=<token>`, copied once from `stream.json` (again after a
    **New token**), and `stream_origins` lists `"null"`:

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

    `proleak.stream`, in the [proleak](https://pypi.org/project/proleak/) package, reads
    `stream.json` itself, keeps the messages a program wants and keeps the world up to date:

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
