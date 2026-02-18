# Plugin basics

A plugin is a folder in `ProLeak/plugins/` holding a `plugin.yml` and Python files. The folder
name is the plugin id. [Your first plugin](first-plugin.md) makes one step by step; this page
describes each part.

## plugin.yml

```yaml
# ProLeak/plugins/kidev.twitch-names/plugin.yml
id: kidev.twitch-names
name: Twitch names
version: 1.2.0
author: kidev
description: Shows Twitch follower names above your units.
proleak: ">=0.1,<0.2"
entry: main.py
depends:
  - kidev.utils >=1.0
update:
  github: kidev/ltd2-twitch-names
settings:
  refresh_seconds: {type: int, min: 10, max: 600, default: 60, label: Refresh every}
  channel:         {type: string, default: "", label: Channel}
  style:           {type: choice, values: [small, large], default: small}
```

| Key | Required | Meaning |
|---|---|---|
| `id` | yes | Lowercase letters and digits, with single `.` or `-` between them; at most 64 characters. A plugin in the registry uses its author and its repository's name (see [Preparing a version](publishing.md#preparing-a-version)). |
| `name` | yes | Display name. |
| `version` | yes | Semantic version of the plugin. |
| `author` | yes | Author name. |
| `description` | no | One line for the Mods menu. |
| `proleak` | yes | Range of ProLeak versions the plugin works with. Outside it the plugin is `unavailable`. |
| `icon` | no | A PNG or JPG in the plugin's folder, such as `art/icon.png`, at most 512 KB. The Mods menu shows it on the plugin's left and the [plugin list](plugins.md) beside its name (both show ProLeak's helmet for a plugin without one); a file that is missing, larger or not a picture is left out. |
| `entry` | no | Python file to import, `main.py` by default. |
| `depends` | no | List of `<id> <range>`. Dependencies load first. |
| `update` | no | `github: owner/repo`, the plugin's repository. A registry install checks it against the registry entry (see [Publishing plugins](publishing.md)). |
| `settings` | no | Settings declared in the manifest, as an alternative to `settings.add` (see [Plugin settings](plugin-settings.md#settings-in-pluginyml)). |

ProLeak validates the manifest before running any Python. An unknown key, a missing required
key or a bad value refuses the plugin, and the Mods menu shows the key and the reason.

Two plugin ids can map to the same Python module name (`a.b` and `a-b` both become
`proleak_plugins.a_b`). The plugin later in load order is then refused, with a reason naming
the other one.

## Lifecycle

ProLeak imports the entry file inside the package `proleak_plugins.<id>` (with `.` and `-` in
the id turned into `_`), so files in the plugin folder import each other with relative imports
(`from .waves import describe`). A `vendor/` folder inside the plugin goes on `sys.path` for
pure-Python dependencies.

```python
def on_load(ctx):
    ctx.log.info(f"loaded from {ctx.dir}")

def on_unload():
    pass
```

`ctx` carries `id`, `dir`, `settings`, `log` and `data_dir` (a folder the plugin may write
to, `ProLeak/data/<id>`). Both functions are optional and have a 2 s budget.

On unload ProLeak calls `on_unload()`, then removes everything the plugin registered, newest
first: handlers, chat commands, timers, threads, UI and patches, so `on_unload` only has to
close what the plugin opened itself, such as files. Unloading a plugin unloads its dependents
first.

The Mods menu reloads, enables and disables plugins. `proleak.plugins.reload()` reloads the
calling plugin at the next frame boundary; the handler that called it finishes first. In dev
mode (`dev: true` in [Settings](settings.md)) a plugin also reloads when a file in its folder
changes.

## Core settings

`ProLeak/config/proleak.yml`:

```yaml
dev: false            # true: reload a plugin when a file in its folder changes
chat_prefix: "!"      # prefix of chat commands
disabled: []          # plugin ids that stay unloaded
budgets:              # per-plugin time budgets
  kidev.twitch-names: {handler_ms: 50, load_ms: 2000}
record: false         # true: record every game to ProLeak/recordings
```

A value of the wrong type falls back to the default for that key, with a warning in the
log; the rest of the file still applies. In dev mode, `authority:`, `releases:` and
`release_key:` point installs and updates at local files
([Testing an install locally](publishing.md#testing-an-install-locally)), and
`local_game_elo:` sets the game Elo of a local game (started from the PROLEAK MODES screen of
the main menu, which dev mode shows). Some game rules read it (under 2000, the Mastermind draw
usually leaves the Crab Warlock out); unset, none of them applies. `local_map:` names the map
that game plays, as its zip in the game's `Maps` folder is named (`legiontd2_2v2`); unset, it
is the classic map, `legiontd2`.

`local_teams:` seats players on both sides: `2v2` puts the player in slot 1 and bots named
ProLeak BOT in slots 2, 5 and 6. Each bot is the Mastermind with a playstyle picked at random
as the game is set up, then plays its lane as described in
[Game modes](modes.md#lanes): it builds, buys workers, sends and heals its king. Waves come
down every one of those lanes, each side's leaks reach its own king, and every player's
mercenaries cross to the other team. The 2v2 map seats two a side; `3v3` and `4v4` need the classic map. Unset, the
player plays alone.

A leaked unit pays as it does online: its catcher a share of its bounty (a tenth on most
waves), its leaker part of it back as it dies, and the other team its hourglass gold, most of it
to the leaker's attacker. The gold left panel counts all of it.

By default a local game, like an online one, waits for the player to pick a legion.
`local_autopick:` picks for a player still choosing once `local_autopick_seconds:` (20 by
default) remain of wave 1's build phase:

| Value | Picks |
|---|---|
| `random` | any legion but the Mastermind |
| `forsaken` | that legion, by its builder's name |
| `mastermind`, `mastermind:random` | the Mastermind, with a random playstyle |
| `mastermind:greed` | the Mastermind, with that playstyle |
| `random:random` | any legion, the Mastermind included, with a random playstyle |
| `random:chaos` | any legion, with Chaos if the Mastermind comes up |

A playstyle window left open is finished the same way. A value naming no legion or playstyle
keeps the local game from starting, with the reason.

`local_bot_autopick:` takes the same values for every bot, as the game is set up; unset, each
bot is the Mastermind with one of a bot's fourteen playstyles at random.

`local_sandbox: true` plays local games as the game's sandbox: 10000 gold and mythium, a supply
cap of 100, an hour to build before the first wave, sales at full value and the debug bar. Its
chat commands work as they do there:

| Command | Does |
|---|---|
| `greedisgood` | +10000 gold and mythium, supply cap 100 |
| `-gold N`, `-mythium N`, `-workers N`, `-income N` | sets that value |
| `-supply N` | sets the supply cap, up to 100 |
| `-builder N` | picks the legion of index N, again at any time |
| `-wave N` | sets the wave to N at any time, with an hour on the timer; past 21 it counts the sudden deaths already gone |
| `-mana N` | sets the selected unit's mana to N percent of its most |
| `-nodouble` | turns double workers on or off: with them on, every town trains the double worker once wave 15 is cleared |
| `-start` | starts the wave in a second |
| `-clear` | removes the wave's units once all have spawned |
| `-lockwave` | repeats the wave: each clear gives back the gold and mythium held when it was locked and hires the waiting mercenaries again; workers stop gathering and a leak clears the wave; again to unlock |

On the classic map each pair of neighbouring lanes shares a middle below their ends, and a local
game lets every player build there from the start. A tower in the middle closes both partners'
lanes (in wave 1 it sells their lane towers at full value); a tower in a lane closes the middle.
A pair with a tower in the middle as a wave spawns crosses: both waves walk the empty lanes to
the middle's fighters, take 40% less damage from area spells, and the pair leaks and clears as
one while their workers gather as the pair's average.

`local_special_mode: giga_mercs` plays local games in the Giga Mercs mode: each mercenary a
player hires merges into the first of its type still waiting, which grows a stack and counts once
more for its bounty, the sends and the king's targeting. Hiring a Brute, Hermit, Honey Bear, Four
Eyes, Shaman or Kraken also scales its slow, healing aura, honey pot, ramping damage, Blood Rush
or stun by the stacks of the mercenary it joined, for all of the sender's units of that type; the
latest hire of a type sets the value. A single hire's values are lower than the plain unit's (one
Honey Bear's pot heals 500, not 1400).

`local_gold_rush: true` plays local games in the game's Gold Rush event (on any map but the 2v2
one): mythium gathers at 0.94, each cleared wave pays every player its number squared in gold
before the income, a king upgrade adds 5 income, and a mercenary adds a quarter of its mythium
cost (a fifth for the stronger ones, such as the Kraken). The client shows these incomes in its
tooltips for the length of the game.

`local_income_and_chill: true` plays local games in the Income and Chill mode: each wave's spawn
sets the send choice back to Auto Income, the bots send for income all game (and with Auto Power
from wave 21), and in a Gold Rush a player who keeps 20 mythium or more with the auto send off at a
wave's rewards misses that wave's gold. The mode and any special mode are announced a few seconds
after the legion is picked.

The surrender button (or `-ff` in chat) surrenders a local game once: the team's king falls and
the game ends lost. Typing `-abandon` ends it lost at once. Either way the end screen follows. When the client leaves
a local game it forgets the game's id, so nothing about the game reaches the official servers;
the Last Game line of your profile still opens its end screen.

[Recording games](recording.md) (`record: true`) keeps every game in a compact file meant for
playback; in dev mode those files also hold each message's decoded line.

In dev mode, `capture: true` records each game to
`ProLeak/captures/<date>-<time>-<game id>.jsonl`, one JSON object per line:

- a `header` line: game version, map, queue type, the local player's slot, the slot ids, the
  ProLeak version, whether the game ran on the local server, and the builder of each legion;
- one line per message, from the server or the client: `t` (milliseconds since the server's
  welcome), `frame`, `tick` (the client's estimate of the server clock), `from` (`server` or
  `client`), `tag`, `subject`, `name` and the decoded `msg` (empty for the session ticket the
  client sends, which is a credential);
- a `footer` line when the player leaves the game, the connection ends or the game quits: the
  result, the highest wave and the number of lines dropped. A file without one was cut short.

A thirty-wave game makes a file of about 50 MB. Captures hold account ids and player names;
[`tools/scrub-capture.py`](https://github.com/LegionTD2-Modding/ProLeak/blob/main/tools/scrub-capture.py)
replaces them with placeholders (`P1`, `name1`) and can cut a tick range, before a capture or a
slice of one is shared. The option is off unless set.

In dev mode, `drift_dump: true` fingerprints every game member and message ProLeak depends on
again at startup, whatever the game files' hashes say, and writes those whose print differs
from the build's to `ProLeak/logs/drift-dump.txt`, each with the lines behind every hash. The
check adds about a second to startup.

## Events

```python
from proleak import on

@on("chat.received", pre=True, priority=10)
def hide_spam(ev):
    if "free gold" in ev.text:
        ev.cancel()

@on("unit.spawned")
def spawned(ev):
    print(ev.unit, ev.type, ev.owner)
```

Pre handlers (`pre=True`) run before the game acts and may change editable fields or cancel
the event. Post handlers (the default) run after, see the final values, and skip cancelled
events. Higher `priority` runs first; ties go by plugin load order. `proleak.off(fn)` removes
the subscriptions of `fn`.

Events raised from the game's own callbacks or from comparing one frame with the next have no
pre phase: the game has already acted when ProLeak sees them. These are the `unit.*` events
other than `unit.selling`, `unit.downgrading` and `unit.trained`, the `input.*` events,
`fighter.died`, the [world](world.md) events and `purchase.failed`. Subscribing to one with
`pre=True` raises `PostOnlyEvent`.
[Events](events/index.md) gives the phases of each event.

The handler receives `ev`. Fields read and write as attributes; `ev.name`, `ev.pre`,
`ev.cancelled`, `ev.frame` and `ev.net_ticks` describe the dispatch, and `ev.fields()` returns
every field as a dict. `ev` is valid only during the call: keep the values, never the event.

[Events](events/index.md) lists every event with its fields. `net.in.<Message>` and
`net.out.<Message>` follow the game's network messages and change with game updates. The
curated events keep their names across game updates: chat, the game and its waves, units, the
[world](world.md) events, [purchases, signals and pings](player-actions.md), and
input. A curated field that names a player, unit, team, legion spell or playstyle arrives as
the [world](world.md) object.

### Errors

Each of them is in `proleak.errors`.

| Exception | Raised when |
|---|---|
| `ReadOnlyField` | Writing a field that is read-only, or any field in a post handler. |
| `NotCancellable` | Cancelling an event that cannot be cancelled, or from a post handler. |
| `FieldTypeError` | Writing a value of the wrong type or out of range. |
| `EventExpired` | Using `ev` after its dispatch ended. |
| `NotAllowedHere` | The current server kind does not allow the capability (see [Rules](rules.md)). |
| `UnknownEvent` | Subscribing to a name that is not an event. |
| `EventUnavailable` | The event is off on this game version: its game hook is missing, or what it reads changed. |
| `FeatureUnavailable` | A ProLeak feature (`world`, `camera`, `chat`...) is off on this game version because what it uses changed. |
| `ActionUnavailable` | A player action's game calls changed on this game version. A `FeatureUnavailable`. |
| `AdvancedUnavailable` | The game type an advanced call names changed on this game version. A `FeatureUnavailable`. |
| `PostOnlyEvent` | Subscribing with `pre=True` to an event that has no pre phase. |
| `WrongThread` | Calling a main-thread API from another thread. |
| `BlockingCallOnMainThread` | Sleeping, waiting or blocking on a socket from a main-thread handler. |
| `PluginTimeout` | A handler ran past its budget. Derives from `BaseException`. |

## Time budgets and faults

Past the budget ProLeak raises `PluginTimeout` inside the handler, lets the game continue with
the event unchanged, and skips the plugin's code for the rest of that frame. The third time
within 10 s, it unloads the plugin as `faulted`. A player can raise one plugin's budgets in
[Settings](settings.md#plugin-time-limits).

An exception in a handler is logged with its traceback, and the event goes on as if that
handler had done nothing. Five exceptions from one plugin within 10 s unload it as `faulted`.

A crash inside a C extension takes the game down with it. A loop that catches
`BaseException` swallows `PluginTimeout`, and a call blocked inside native code sees the
timeout only when it returns.

## Modules

The [API reference](api/index.md) lists every function and class with its docstring.

### chat

```python
from proleak import chat

@chat.command("hello")
def hello(cmd):
    cmd.reply(f"hi, args={cmd.args}", color="#33ff33")
```

A command stays on this client: teammates never see `!hello`. `send=True` lets the message
reach the server as typed and still runs the handler. `cmd.name`, `cmd.args` and `cmd.raw`
describe what was typed. When two plugins register the same name, the first keeps
`!name`, and both stay reachable as `!<plugin id>:name`.

`chat.say(text, color=None)` shows a line in your own chat. `chat.send(text)` sends a
message as the player and needs `actions`. Colors are `"#rrggbb"`.

### timers

`timers.every(seconds, fn)`, `timers.after(seconds, fn)` and `timers.on_frame(fn)` work as
decorators or calls and return a timer with `cancel()`. Callbacks run on the main thread.

### tasks

`tasks.run_in_thread(fn, *args)` runs `fn` on a worker thread and returns a
`concurrent.futures.Future`. `tasks.call_soon_main(fn, *args)` queues `fn` for the main
thread at the next frame and works from any thread. `tasks.spawn(coro)` runs a coroutine
on a shared asyncio loop. Worker threads receive `PluginUnloaded` when the plugin unloads.

Game APIs, `proleak.on`, `chat` and `ui` are main-thread only. `log` and `call_soon_main`
work from any thread.

### settings

```python
from proleak import settings

refresh = settings.add("refresh_seconds", 60, min=10, max=600, label="Refresh every",
                       subtitle="In seconds")
channel = settings.add("channel", "", label="Channel",
                       help="The channel name as it appears in its address, without the hash sign")
style = settings.add("style", "small", choices=["small", "large"])
lanes = settings.add("lanes", ["left"], choices=["left", "middle", "right"], label="Lanes")
tint = settings.add("tint", "#9146ff", type="color", label="Tint")
key = settings.add("show_key", "F6", type="key", label="Show key")

@refresh.on_change
def reschedule(value):
    ...
```

`settings.add(key, default, type=None, label=None, subtitle=None, help=None, min=None, max=None, choices=None)`
declares a setting and returns it. The type follows the default (`bool`, `int`, `float` or
text) unless `type` names one of these:

| `type` | Value | Form control |
|---|---|---|
| `"choice"` | one of `choices` | a drop-down |
| `"multi"` | a list of any of `choices`, in their order | a drop-down with ticks |
| `"color"` | `#rrggbb` | a color picker |
| `"key"` | a Unity key name (`V`, `F12`, `PageUp`, `Mouse1`) | a hotkey button: click it, press a key or a mouse button |

A `choices` list with a list default makes a `"multi"`; its choices cannot contain a comma.
`min` and `max` bound a number. `subtitle` is a short line the form shows under the label, in
smaller grey text; `help` is longer text shown in a "?" box beside the label. In the form, a
right click on a control puts it back to its default. Declare settings when the plugin loads,
in the module body or `on_load`.

ProLeak saves the values to `ProLeak/config/<id>.yml` and keeps a saved value when the plugin
declares the setting again in a later session. A plugin with at least one setting gets a
Settings button in the Mods menu, with a form ProLeak builds from the declarations; a plugin
without settings gets none.

`setting.value` reads the saved value, and assigning to it validates and saves a new one
(`ValueError` when it is out of range). `setting.on_change(fn)` calls `fn(value)` after the
setting changes, from code or from the Mods menu, so a plugin can apply it at once (in a match
too). Pass the setting itself where the UI takes a value, such as
`ui.nameplate(unit, name, color=tint)` or a widget's `bind=`, and it follows every change.

Settings can also be declared in `plugin.yml` under `settings:`, as in the manifest above, with
the same `type`, `default`, `label`, `subtitle`, `help`, `min`, `max` and `values` (the
choices). A multi-select default there is a YAML list (`default: [left]`).
`settings.get(key)`, `settings.set(key, value)`, `settings.as_dict()` and `ctx.settings` work
for both kinds, and `settings.on_change(fn)` calls `fn(key, value)` after any of the plugin's
settings changes. A hand-edited value of the wrong type or out of range falls back to its
default with a warning, and the plugin still loads.

### log

`log.debug`, `log.info`, `log.warning` and `log.error` write as the calling plugin to the BepInEx
console, `ProLeak/logs/<id>.log` and the **Logs** tab of `Mods` in developer mode (warnings in
orange, errors in red; the dropdown beside the title picks the levels). `print` and the `logging`
module inside a plugin go to the same place.

### world and data

`world` reads players, teams, units, the wave and the phase as objects; `data` reads unit
types, legions, waves, mercenaries, legion spells and playstyles from the game's tables. See
[World and game data](world.md).

### game

`game.local_player()` returns your player slot (1 to 8). `game.unit(unit_id)` returns
`{id, type, owner, x, z, alive, placed, wave_fighter}` or `None`; `game.units()` returns every
unit. In a wave a placed fighter sends a separate unit to fight: `wave_fighter` names that unit
for a placed fighter, `placed` names the placed fighter for a wave fighter, and both are -1
otherwise.

`game.version()` is the running game's version and `game.built_for()` the version this
ProLeak was built for. `game.available(name)` is `True` when an event, an action
(`actions.hire`) or a feature (`world`) runs on this game, and otherwise the reason as a string.

### Another game version

When the game updates before ProLeak does, ProLeak compares what it uses in the game with
what it was built against. Anything that changed is off: subscribing to such an event raises
`EventUnavailable`, and calling such an action or feature raises `ActionUnavailable` or
`FeatureUnavailable`, each naming what changed. The rest runs as usual. The player can run a
changed item anyway from Mods > Advanced > Game version.

ProLeak reads each plugin's source (not `vendor/`) for what it uses from `proleak` and for
the event names it writes out in `on("unit.died")`. It does so once, when the game starts,
keeps the result in `ProLeak/cache/plugin-needs.json`, and reads a plugin again only when its
files or ProLeak changed. On a changed game, a plugin that uses something off is
`unavailable`, and the Mods menu names the use and what changed, such as
`proleak.actions.hire needs actions.hire, which changed in game 26.10b`. Once the player runs
it anyway, reloading the plugin loads it.

A use counts for what it reaches; an import that is never used needs nothing:

| Code | Needs |
|---|---|
| `proleak.chat.say("hi")` | `chat` |
| `from proleak.actions import hire` and `hire(...)` | `actions.hire` |
| `from proleak.game import version` and `version()` | nothing |
| `getattr(actions, name)`, or `actions` passed or stored | every action |
| `proleak` passed or stored | everything the package reaches |

When ProLeak cannot follow a use, it counts the whole module or package it came from.

An event name built at run time is not read; subscribing to it fails on its own when the
event is off, so a plugin can check `game.available(name)` first and do without.

### actions

`actions.build(builder_unit, unit_type, x, z)`, `actions.train(unit, unit_type)`,
`actions.hire(unit, unit_type)` and `actions.upgrade(upgrade_id, level)` act as the
player. They need `actions` and return whether the game accepted the request; the server
may still refuse it.

### sfx

Sounds play on this client only, on every server kind.

```python
from proleak import sfx

sfx.play_ui("goodjob")            # a UI sound by name; sfx.names() lists them
sfx.announce("round-start")       # the same sounds, on the announcer's channel
sfx.what(unit)                    # the line a unit says when selected
sfx.play_from(path, unit)         # a sound bank path, coming from a unit
sfx.play_at(path, x, z)           # a sound bank path, at a map point
sfx.play_global(path)             # a sound bank path, heard everywhere
```

`play_ui` and `announce` refuse a name the game does not have and suggest close ones.

### camera

`camera.get()` returns `{x, y, z, yaw, pitch, fov}`, or None while the game has no camera.
`camera.set(...)`,
`camera.focus_unit(unit_id)`, `camera.reset()`, `camera.pov(...)`,
`camera.third_person(...)`, `camera.split(...)` and `camera.invert()` need `actions`;
`camera.split` also works in replays. `camera.invert()` turns the game's inverted camera on (the
map seen from its other end, its panning turned with it) until `camera.invert(False)` or the end
of the game.

`camera.pov(unit, offset=(0, 0, 0), pitch=0, show_unit=False, look=None)` rides a unit in first
person.
The camera sits at the unit's head, or the top of its model, moved by `offset`
(`(right, up, forward)` in the unit's own frame) and looks where the unit faces. It returns a
`Pov`, whose `offset`, `pitch`, `show_unit` and `look` can change while it lasts. With
`look=(horizontal, vertical)` the player looks around by dragging with the middle mouse button,
inside those angles in degrees (90 is 45 each way, 0 turns an axis off). In first person the
unit's own health bar is hidden and ground rings lie flat:

```python
from proleak import camera, input, world

view = None

@input.key("V")
def toggle(ev):
    global view
    if view is not None and view.alive:
        view.end()
        return
    selected = world.player().selected()
    if selected:
        view = camera.pov(selected[0], offset=(0, 0.2, 0.1))
```

`camera.third_person(unit, distance=6, yaw=None, pitch=25, show_unit=True, orbit=True)` follows
a unit from `distance` world units away, looking at its head `pitch` degrees down; `yaw=None`
starts behind the unit. With `orbit=True` a middle-button drag turns the camera around the unit
and the mouse wheel moves it closer or further. The returned `Pov` reads back `yaw`, `pitch`
and `distance` as the player left them, and they can be set too. `view.mode` is `"first"` or
`"third"`; `offset` belongs to first person, `distance` and `yaw` to third.

One plugin holds the view at a time, in either mode. It ends with `view.end()`, when its unit
leaves the game, or when the plugin unloads; the camera then goes back to where it was, with
any pan or zoom the game made under the view undone. A camera jump the player makes (a click on
the minimap, a camera shortcut such as a lane or king key, a camera bookmark) also ends it, and
the jump then happens from the normal camera; `view.alive` turns false as for any other end.

### input

```python
from proleak import input

@input.key("F8", ctrl=True)
def toggle_overlay(ev):
    ...

@input.click(button=1)
def right_click(ev):
    print(ev.world_x, ev.world_z, ev.unit)
```

`input.key` fires for a Unity KeyCode name with exactly the given modifiers, also while the
chat box has focus. `input.hover(fn)` fires when the cursor moves onto a unit. `ev.unit` is a
[world](world.md) `Unit`, or None when the cursor is over no unit. Handlers observe; the game
still handles the input.

### server

`server.kind` is `menu`, `official_ranked`, `official_casual`, `local` or `unknown`.
`server.allows(capability)` and `server.require(capability)` check a capability.

### advanced

`advanced.patch("Namespace.Type:Method", pre=None, post=None)` installs a Harmony patch with
Python callbacks: `pre(instance, args)` may return `False` to skip the original, and
`post(instance, args, result)` sees the return value. It needs `actions`, at install and at every
call, so it works in local games only, and it refuses the types of ProLeak and its mod loader.

`advanced.type("Assets.Api.UnitApi")` returns a .NET class to call directly and works on
local servers only. Names in both follow the game and change between game versions.

## Example: names above your fighters

```python
# ProLeak/plugins/kidev.fighter-names/main.py
from proleak import on, settings, ui

tag_color = settings.add("tag_color", "#9146ff", type="color", label="Tag color")
_names = ["alice", "bob", "carol"]
_carried = {}           # unit id -> name


@on("unit.built")
def name_fighter(ev):
    if not ev.player.is_local:
        return
    free = [n for n in _names if n not in _carried.values()]
    if free:
        _carried[ev.unit.id] = free[0]
        ui.nameplate(ev.unit, free[0], color=tag_color, name_suffix=True)


@on("unit.sold")
def free_name(ev):
    _carried.pop(ev.unit.id, None)
```

`unit.built` fires once for each fighter a player places, for every player. A fighter keeps
its unit id, and so its nameplate, when it is upgraded. During a wave the placed fighter stays
out of the fight and a separate unit fights for it; the nameplate follows that unit and comes
back to the placed fighter after the wave. Selling the fighter removes its nameplate, and
`unit.sold` frees the name for the next fighter.

The nameplate sits just above the health bar, shows the name after the unit's name when the
player selects it and takes a new color as soon as the setting changes.
