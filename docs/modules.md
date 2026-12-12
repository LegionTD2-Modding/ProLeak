---
icon: material/view-module
---

# Chat, camera, input and more

This page covers the smaller modules of the API, one section each. The [API
reference](api/index.md) lists every function and class.

| Module | For |
|---|---|
| [`chat`](#chat) | Chat commands and messages |
| [`timers`](#timers) | Code that runs later or every frame |
| [`tasks`](#tasks) | Work on other threads |
| [`game`](#game) | Your slot, raw unit records, the game version |
| [`actions`](#actions) | Acting as the player |
| [`sfx`](#sounds) | Sounds |
| [`camera`](#camera) | Moving the camera, first and third person views, a split screen, the spectator overview |
| [`input`](#input) | Keys and clicks |
| [`server`](#server) | The server kind and its capabilities |
| [`advanced`](#advanced) | Harmony patches and .NET types |

Players, units and game data have their own page: [Players, units and game data](world.md).

## chat

```python
from proleak import chat


@chat.command("hello")
def hello(cmd):
    cmd.reply(f"hi, args={cmd.args}", color="#33ff33")
```

A command stays on this client: teammates never see `!hello`. `cmd.name`, `cmd.args` and
`cmd.raw` describe what was typed, and `cmd.reply(text, color=None)` answers in your own chat.

- `send=True` (`@chat.command("hello", send=True)`) lets the message reach the server as typed
  and still runs the handler.
- When two plugins register the same name, the first keeps `!name`, and both stay reachable as
  `!<plugin id>:name`.
- `chat.say(text, color=None)` shows a line in your own chat.
- `chat.send(text)` sends a message as the player and needs `actions`.

Colors are `"#rrggbb"`. `chat.colored(text, color)` marks a stretch of a line in its own colour,
in the game's markup (`|c(rrggbb):text|r`). The `color` of `chat.say` covers only the parts
that `chat.colored` leaves unmarked, and `ui.toast` shows the marked parts in their colour too.
The prefix (`!` by default) is `chat_prefix` in [Settings](settings.md).

## timers

```python
from proleak import timers


@timers.every(5)
def poll():
    ...


timers.after(1.5, lambda: print("later"))
```

`timers.every(seconds, fn)`, `timers.after(seconds, fn)` and `timers.on_frame(fn)` work as
decorators or calls and return a timer with `cancel()`. Callbacks run on the main thread.

## tasks

| Call | Does |
|---|---|
| `tasks.run_in_thread(fn, *args)` | Runs `fn` on a worker thread and returns a `concurrent.futures.Future`. |
| `tasks.call_soon_main(fn, *args)` | Queues `fn` for the main thread at the next frame. Works from any thread. |
| `tasks.spawn(coro)` | Runs a coroutine on a shared asyncio loop. |

Worker threads receive `PluginUnloaded` when the plugin unloads.

```python
from proleak import chat, tasks


def fetch():
    ...  # (1)!
    tasks.call_soon_main(chat.say, "done")


tasks.run_in_thread(fetch)
```

1. Slow work, off the main thread.

## game

`@game.on_start` decorates a function the plugin runs for each game: as the game starts, and once
at the next frame when the plugin loads while a game is already on (turned on or reloaded in the
middle of it).

```python
from proleak import game, ui, world


@game.on_start
def name_fighters():
    for unit in world.me().fighters():
        ui.nameplate(unit, unit.name)
```

`@game.on_end` runs a function as each game ends, `@game.on_build_phase` as each build phase
begins and `@game.on_fight_phase` as each fight begins (`world.wave` is that phase's wave). Each
calls it without arguments.

| Call | Returns |
|---|---|
| `game.my_slot()` | Your player slot (1 to 8). [`world.me()`](world.md) gives the `Player` object. |
| `game.unit(unit_id)` | `{id, type, owner, x, z, alive, placed, wave_fighter}`, or `None`. |
| `game.units()` | Every unit, as those records. |
| `game.version()` | The running game's version. |
| `game.built_for()` | The game version this ProLeak was built for. |
| `game.weekly_winner()` | Last week's weekly challenge winner as the client holds it (name, rating, value, leak, the mercenaries sent to them and their tower build), or `None` until the client has it. |
| `game.available(name)` | `True` when an event, an action (`actions.hire`) or a feature (`world`) runs on this game, otherwise the reason, as a string. |

`wave_fighter` and `placed` link a placed fighter and the unit that fights for it in a wave
(see [Units](world.md#units)). Both are -1 for other units.

## actions

[:material-lock: Local games only](plugin-permissions.md#capabilities){ .pl-local title="Needs the actions capability, which only local games allow" }

| Call | Acts |
|---|---|
| `actions.build(builder_unit, unit_type, x, z)` | Places a fighter at map point `(x, z)`. |
| `actions.train(unit, unit_type)` | Trains a worker. |
| `actions.hire(unit, unit_type)` | Hires a mercenary from your king or barracks. |
| `actions.upgrade(upgrade_id, level)` | Buys a king upgrade or Upgrade Supply. |
| `actions.toggle_pause()` | Pauses or resumes the game, as the pause key does. |

They need `actions`, so they work in local games only (see [Plugin
permissions](plugin-permissions.md)), and return whether the game accepted the
request. The server may still refuse it.

!!! note

    The game's data calls upgrades *researches*: `upgrade_id` is a research id such as
    `king_attack_research_id`. `data.king_upgrades()` lists the king's.

## Sounds

Sounds play on this client only, on every server kind.

```python
from proleak import sfx

sfx.play_ui("goodjob")  # (1)!
sfx.announce("round-start")  # (2)!
sfx.what(unit)  # (3)!
sfx.play_from(path, unit)  # (4)!
sfx.play_at(path, x, z)  # (5)!
sfx.play_global(path)  # (6)!
```

1. A UI sound by name. `sfx.names()` lists them.
2. The same sounds, on the announcer's channel.
3. The line a unit says when selected.
4. A sound bank path, coming from a unit.
5. A sound bank path, at a map point.
6. A sound bank path, heard everywhere.

`play_ui` and `announce` refuse a name the game does not have and suggest close ones.

## camera

The camera only changes what the player sees, so every call works on every server.

`camera.get()` returns `{x, y, z, yaw, pitch, fov}`, or None while the game has no camera.
`camera.set(...)`, `camera.focus_unit(unit_id)` and `camera.reset()` move it.
`camera.invert()` turns the game's inverted camera on (the
map seen from its other end, its panning turned with it) until `camera.invert(False)` or the end
of the game.

### First person

```python
camera.pov(unit, offset=(0, 0, 0), pitch=0, show_unit=False, look=None)
```

Rides a unit in first person: the camera sits at the unit's head, moved by `offset`
(`(right, up, forward)` in the unit's own frame), and looks where the unit faces. With
`look=(horizontal, vertical)` the player can look around by dragging with ++middle-button++,
within those angles in degrees.

```python
from proleak import camera, input, world


@input.key("V")
def toggle(ev):
    view = camera.view()
    if view is not None:
        view.end()
    elif world.selected():
        camera.pov(world.selected()[0], offset=(0, 0.2, 0.1))
```

### Third person

```python
camera.third_person(
    unit, distance=6, yaw=None, pitch=25, show_unit=True, orbit=True,
    mouse_look=False, game_keys=True,
)
```

Follows a unit from `distance` world units away, looking at its head `pitch` degrees down.
`yaw=None` starts behind the unit. With `orbit=True` a middle-button drag turns the camera
around the unit and ++wheel++ moves it closer or further.

With `mouse_look=True` the view takes the mouse and keys from the game: the mouse turns the
camera with no button held, the cursor waits hidden under a crosshair at the screen's centre
(where `camera.mouse()` then points), and the game's own hotkeys and clicks on the world pause.
A menu, the chat or a popup gives the cursor back while it is open. `input.click` stays silent
during the view, while `input.key` and `input.held` keep working, mouse buttons included.

With `game_keys=False` only the game's own hotkeys pause (while no menu, chat or popup is open):
the cursor and the game's clicks on the world stay, so the player still selects units, and
`input.key` gives the plugin the keys.

### The view object

Both return a `Pov`:

| Member | Meaning |
|---|---|
| `mode` | `"first"` or `"third"`. |
| `offset`, `pitch`, `show_unit`, `look` | First person. They can change while the view lasts. |
| `yaw`, `pitch`, `distance` | Third person: as the player left them, and can be set. |
| `alive` | False once the view has ended. |
| `end()` | Ends the view. |

One plugin holds the view at a time. It ends with `view.end()`, when its unit leaves the game,
when the plugin unloads, or when the player moves the camera with the minimap or a camera key.
The camera then goes back to where it was. `camera.view()` gives the `Pov` the plugin holds, or
None once it has ended. `camera.end_view()` ends the view the plugin holds without its `Pov`, and
returns False when it holds none.

### A split screen

```python
camera.split(columns=2, rows=1, areas=None)
camera.unsplit()
```

`split` cuts the screen into panes, each showing the map through its own camera, and returns
them in reading order: left to right, then top to bottom. The first pane is the game camera's,
and the player keeps moving it. Pass `areas` in place of a grid to shape the panes yourself, each
as `(left, top, width, height)` in fractions of the screen from its top-left corner. `unsplit`
gives the whole screen back to the game camera, and `camera.is_split()` tells whether the plugin
holds a split now.

Every pane looks the way the game camera looks. Life bars, effects and units show in each pane
as they do in the game's own view, and units move in detail everywhere while the screen is
split.

| Pane member | Meaning |
|---|---|
| `look_at(x, z, zoom=None)` | Centres the pane on a map point. `zoom` is the camera's height, as the scroll wheel sets it. |
| `show(min_x, min_z, max_x, max_z)` | Fits a part of the map in the pane, as close as it can come. |
| `x`, `z`, `zoom` | Where the pane looks now. |
| `area` | The part of the screen the pane shows on. |
| `alive` | False once the split has ended. |

Up to four panes show at once: each draws the whole scene again, which costs frame time. One
plugin holds the split at a time. It ends with `unsplit()`, when the plugin unloads, when the game
ends, or when the [overview](#the-overview) takes the screen.

The game camera on the left half, and the two kings of a 2v2 game on the right:

```python
from proleak import camera, chat


@chat.command("kings")
def kings(cmd):
    lanes, west, east = camera.split(areas=[
        (0, 0, 0.5, 1), (0.5, 0, 0.5, 0.5), (0.5, 0.5, 0.5, 0.5)])
    west.look_at(x=22, z=48, zoom=23)
    east.look_at(x=65, z=48, zoom=23)


@chat.command("one")
def one(cmd):
    camera.unsplit()
```

Two halves, the right one showing the east team's two lanes of a 2v2 map:

```python
left, right = camera.split(2)
right.show(51, 74, 80, 102)
```

### The overview

```python
camera.overview(on=True)
camera.is_overview()
```

Shows a game watched as a spectator, a replay or a game spectated, the way the game's own stream
client shows it: all lanes from high above, each side cutting to its king once its players have
finished the wave (see [The overview](replay-your-games.md#the-overview)).
`camera.overview(False)` goes back to the standard view. The choice lasts for the session, so a
plugin can set it before the game starts. It needs no capability: it changes only how the
watcher's own screen shows the game.

```python
from proleak import camera, chat


@chat.command("overview")
def toggle(cmd):
    camera.overview(not camera.is_overview())
```

## input

```python
from proleak import input


@input.key("F8", ctrl=True)
def toggle_overlay(ev):
    ...


@input.click(button=1)
def right_click(ev):
    print(ev.world_x, ev.world_z, ev.unit)
```

| Decorator | Fires |
|---|---|
| `input.key(name, shift=False, ctrl=False, alt=False)` | For a Unity KeyCode name with exactly the given modifiers, also while the chat box has focus. Mouse buttons are `Mouse0` (left), `Mouse1` (right) and `Mouse2` (middle). `name` may be a `"key"` [setting](plugin-settings.md): the key it holds, and the new one once the player changes it. |
| `input.click(button=0, on=None)` | For a click of that mouse button (0 left, 1 right) on the game's world. `ev` has the screen and map positions (`ev.world_x`, `ev.world_z`). `on="unit"` keeps the clicks on a unit, `on="ground"` those on the map with no unit under the cursor. |
| `input.hover(fn)` | When the cursor moves onto a unit. |

`ev.unit` is a [world](world.md) `Unit`, or None when the cursor is over no unit. Handlers
observe, and the game still handles the input. `input.held(name)` tells whether a key or mouse
button is down now, for movement keys read every frame.

A [mouse-look view](#third-person) takes the mouse and keys from the game while it lasts.

## server

`server.kind` is `menu`, `official_ranked`, `official_casual`, `local` or `unknown`.
`server.allows(capability)` and `server.require(capability)` check a capability. [Plugin
permissions](plugin-permissions.md) describes both.

## advanced

[:material-lock: Local games only](plugin-permissions.md#capabilities){ .pl-local title="Needs the actions or raw.access capability, which only local games allow" }

!!! warning

    Names in both calls follow the game's code and change between game versions.

`advanced.patch("Namespace.Type:Method", pre=None, post=None)` installs a Harmony patch with
Python callbacks: `pre(instance, args)` may return `False` to skip the original, and
`post(instance, args, result)` sees the return value. It needs `actions`, at install and at every
call, so it works in local games only, and it refuses the types of ProLeak and its mod loader.

`advanced.type("Assets.Api.UnitApi")` returns a .NET class to call directly and works on local
servers only.
