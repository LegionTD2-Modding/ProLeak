---
icon: material/view-module
---

# Chat, camera, input and more

This page covers the smaller API modules. The [API reference](api/index.md) lists every function
and class.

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

Chat commands run locally. Your teammates never see `!hello`. `cmd.name`, `cmd.args` and
`cmd.raw` describe the command, and `cmd.reply(text, color=None)` responds in your local chat.

- `send=True` (`@chat.command("hello", send=True)`) sends the original message to the server and
  still runs the handler.
- If two plugins register the same command, the first owns `!name`. Both remain accessible as
  `!<plugin id>:name`.
- `chat.say(text, color=None)` shows a line in your own chat.
- `chat.send(text)` sends a message on the player's behalf and requires `actions`.

Use colors in `"#rrggbb"` format. `chat.colored(text, color)` colors part of a line using the
game's markup (`|c(rrggbb):text|r`). The `color` argument of `chat.say` applies to unmarked text
only. `ui.toast` also renders marked text in its specified color. Set the command prefix (`!` by
default) with `chat_prefix` in [Settings](settings.md).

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

1. Run slow work outside the main thread.

## game

`@game.on_start` runs a function at the start of each game. If the plugin loads or reloads
during a game, the function also runs once on the next frame.

```python
from proleak import game, ui, world


@game.on_start
def name_fighters():
    for unit in world.me().fighters():
        ui.nameplate(unit, unit.name)
```

`@game.on_end` runs at the end of each game, `@game.on_build_phase` at the start of each build
phase and `@game.on_fight_phase` at the start of each fight (`world.wave` is the current phase's
wave). Each function receives no arguments.

| Call | Returns |
|---|---|
| `game.my_slot()` | Your player slot (1 to 8). [`world.me()`](world.md) gives the `Player` object. |
| `game.unit(unit_id)` | `{id, type, owner, x, z, alive, placed, wave_fighter}`, or `None`. |
| `game.units()` | All units in the same record format. |
| `game.version()` | The running game's version. |
| `game.built_for()` | The game version this ProLeak was built for. |
| `game.weekly_winner()` | The previous weekly challenge winner's client data (name, rating, value, leak, received mercenaries and tower build), or `None` until the client receives it. |
| `game.available(name)` | `True` if an event, action (`actions.hire`) or feature (`world`) is available on this game version, or a string explaining why not. |

`wave_fighter` and `placed` link a placed fighter to the unit that fights for it during a wave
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

These calls require `actions` and work only in local games (see
[Plugin permissions](plugin-permissions.md)). They return whether the game client accepted the
request. The server may still reject it.

!!! note

    The game data refers to upgrades as *researches*. `upgrade_id` is a research ID such as
    `king_attack_research_id`. `data.king_upgrades()` lists the king upgrades.

## Sounds

Sounds play only on the local client and work on any server type.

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
4. Play a sound bank path from a unit.
5. Play a sound bank path at a map point.
6. Play a sound bank path globally.

`play_ui` and `announce` reject unknown sound names and suggest similar ones.

## camera

Camera changes affect only the local client's view and work on any server.

`camera.get()` returns `{x, y, z, yaw, pitch, fov}`, or None if no camera is available.
`camera.set(...)`, `camera.focus_unit(unit_id)` and `camera.reset()` control it.
`camera.invert()` switches to the game's inverted camera (viewing the map from the opposite end
with reversed panning orientation) until `camera.invert(False)` or the end of the game.

### First person

```python
camera.pov(unit, offset=(0, 0, 0), pitch=0, show_unit=False, look=None)
```

The camera follows a unit in first person, positioned at its head and looking in its facing
direction. `offset` moves the camera by `(right, up, forward)` in the unit's local coordinates.
With `look=(horizontal, vertical)`, the player can look around by dragging with
++middle-button++, within the specified angles in degrees.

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

The camera follows a unit from `distance` world units away, looking down at its head by `pitch`
degrees. `yaw=None` starts behind the unit. With `orbit=True`, drag with the middle mouse button
to orbit the unit and use ++wheel++ to zoom in or out.

With `mouse_look=True`, the view takes control of mouse and keyboard input. Moving the mouse
rotates the camera without holding a button. The cursor is hidden at a crosshair in the center
of the screen (where `camera.mouse()` points), and the game's hotkeys and world clicks are
disabled. Menus, chat and popups temporarily restore the cursor. `input.click` does not fire
during this view, but `input.key` and `input.held` still work, including mouse buttons.

With `game_keys=False`, only the game's hotkeys are disabled while no menu, chat or popup is
open. The cursor and world clicks still work, including unit selection, and `input.key` still
receives key events.

### The view object

Both return a `Pov`:

| Member | Meaning |
|---|---|
| `mode` | `"first"` or `"third"`. |
| `offset`, `pitch`, `show_unit`, `look` | First person settings. Can be changed while the view is active. |
| `yaw`, `pitch`, `distance` | Third person settings. Reflect the player's current adjustments and can be changed. |
| `alive` | False once the view has ended. |
| `end()` | Ends the view. |

Only one plugin can own the view at a time. The view ends with `view.end()`, when its unit
leaves the game, when the plugin unloads, or when the player moves the camera through the
minimap or a camera key. The camera returns to its previous position. `camera.view()` returns
the calling plugin's `Pov`, or None if it has ended. `camera.end_view()` ends the calling
plugin's view without needing its `Pov` and returns False if it has no view.

### A split screen

```python
camera.split(columns=2, rows=1, areas=None)
camera.unsplit()
```

`split` divides the screen into panes with independent cameras and returns them in reading order
(left to right, then top to bottom). The first pane uses the game camera, which the player still
controls. Use `areas` instead of a grid to define custom panes as `(left, top, width, height)`
in screen fractions measured from the top left. `unsplit` restores the game camera to the full
screen. `camera.is_split()` reports whether the calling plugin owns an active split.

Each pane renders the scene like the game camera, including health bars, effects and units.
Units move in full detail across all panes.

| Pane member | Meaning |
|---|---|
| `look_at(x, z, zoom=None)` | Centers the pane on a map point. `zoom` is the camera height, like the scroll wheel setting. |
| `show(min_x, min_z, max_x, max_z)` | Fits the specified map area in the pane as closely as possible. |
| `x`, `z`, `zoom` | Current camera position and zoom. |
| `area` | The pane's screen area. |
| `alive` | False once the split has ended. |

Up to four panes can appear at once. Each renders the entire scene, adding frame time. Only one
plugin can own the split at a time. It ends with `unsplit()`, when the plugin unloads, when the
game ends or when the [overview](#the-overview) takes over the screen.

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

Displays spectator games and replays like the game's stream client: all lanes viewed from above,
with each side switching to its king once its players finish the wave (see
[The overview](replay-your-games.md#the-overview)). `camera.overview(False)` restores the
standard view. The setting lasts for the session, so plugins can set it before a game starts. It
requires no special capability because it affects only the spectator's screen.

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
| `input.key(name, shift=False, ctrl=False, alt=False)` | On a Unity KeyCode with exactly the specified modifiers, even when chat has focus. Mouse buttons use `Mouse0` (left), `Mouse1` (right) and `Mouse2` (middle). `name` can be a `"key"` [setting](plugin-settings.md), which automatically uses the player's current key choice. |
| `input.click(button=0, on=None, pre=False)` | On a mouse click in the game world (0 left, 1 right). `ev` contains screen and map coordinates (`ev.world_x`, `ev.world_z`). `on="unit"` filters clicks to units, and `on="ground"` to ground with no unit under the cursor. With `pre=True` the handler runs before the game handles the click, and `ev.cancel()` prevents the game from selecting, deselecting or placing anything. |
| `input.release(button=0, on=None)` | On the release of a mouse button after a click that did not drag. Use it for actions on the left button, which also draws the selection box. |
| `input.hover(fn)` | When the cursor moves onto a unit. |

`ev.unit` is a [world](world.md) `Unit`, or None if no unit is under the cursor. Handlers
observe input without preventing the game's own handling, except for a click cancelled by a
`pre=True` handler. `input.held(name)` reports whether a
key or mouse button is currently held, for example to check movement keys every frame.

A [mouse-look view](#third-person) takes control of mouse and keyboard input while active.

## server

`server.kind` is `menu`, `official_ranked`, `official_casual`, `local` or `unknown`.
`server.allows(capability)` and `server.require(capability)` check a capability. [Plugin
permissions](plugin-permissions.md) describes both.

## advanced

[:material-lock: Local games only](plugin-permissions.md#capabilities){ .pl-local title="Needs the actions or raw.access capability, which only local games allow" }

!!! warning

    Both calls use names from the game code, which may change between versions.

`advanced.patch("Namespace.Type:Method", pre=None, post=None)` installs a Harmony patch with
Python callbacks. `pre(instance, args)` can return `False` to skip the original method, and
`post(instance, args, result)` receives its return value. It requires `actions` both when
installing the patch and whenever it runs, so it works only in local games. ProLeak and mod
loader types cannot be patched.

`advanced.type("Assets.Api.UnitApi")` returns a .NET class for direct access. It works only on
local servers.
