# Your first plugin

This guide builds a small plugin: a toast at the start of every wave, a chat command, and a
setting the player can change from the Mods menu. It takes about ten minutes and needs ProLeak
[installed](install.md) and the game running.

## 1. Make the plugin folder

A plugin is a folder in `ProLeak/plugins/` inside the game folder. The folder name is the
plugin id. By the end of this step it holds two files:

```yaml
id: my.wave-toast
name: Wave toast
version: 0.1.0
author: me
description: Says what each wave is and how your value compares.
proleak: ">=0.1"
```

Every key is described in [Plugin basics](writing-plugins.md#pluginyml). Then a `main.py`
beside it:

```python
from proleak import on, ui, world


@on("wave.started")
def announce(ev):
    you = world.player()
    if you is None:
        return
    wave = ev.info
    ui.toast(f"{wave.name}: recommended value {wave.recommended_value}, yours {you.value}",
             header=f"Wave {ev.wave}")
```

1. `@on("wave.started")` calls `announce` each time a new wave number shows. [Handling
    events](events-guide.md) explains handlers, and [Events](events/index.md) lists every
    event.
2. `world.player()` is you: a [`Player`][proleak.world.Player] with your gold, value, fighters
    and more. It is None outside a game.
3. `ev.info` is the wave's data record ([`data.WaveInfo`][proleak.data.WaveInfo]): its name,
    unit, count and recommended value.

## 2. Load it

Start the game. ProLeak finds plugin folders as the game starts, so a folder made while the
game runs needs a restart. Open **Mods**: the page lists **Wave toast** as `loaded`. Play a game
and a toast shows at each wave.

After a change to `main.py`, press **Reload** on the plugin in the Mods page.

With `dev: true` in `ProLeak/config/proleak.yml`, ProLeak reloads a plugin each time a file
in its folder changes. Save `main.py` and the new code runs at once.

When something goes wrong the plugin shows another state with the reason, and its traceback goes to
the **Logs** tab of `Mods` (shown in developer mode) and to `ProLeak/logs/my.wave-toast.log`. See
[Troubleshooting](troubleshooting.md#plugin-states).

## 3. Add a chat command

Commands stay on your client: teammates never see them. Add to `main.py`:

```python
from proleak import chat


@chat.command("value")
def value(cmd):
    you = world.player()
    if you is None:
        cmd.reply("not in a game")
        return
    cmd.reply(f"value {you.value}, {len(you.fighters())} fighters", color="#33ff33")
```

Type `!value` in the game chat and press ++enter++. The reply shows in your chat only.

## 4. Add a setting

A setting gets a form in the Mods menu without any UI code. Make the toast optional (the
highlighted lines are new):

```python
from proleak import settings

show_toast = settings.add("show_toast", True, label="Toast each wave")


@on("wave.started")
def announce(ev):
    if not show_toast.value:
        return
    ...
```

The plugin now has a **Settings** button in the Mods menu. The value is saved in
`ProLeak/config/my.wave-toast.yml` and survives restarts. [Plugin settings](plugin-settings.md)
covers numbers, choices, colors and keys.

## A bigger example

This plugin keeps a log of the waves you leak, toasts each leak, and lists them on `!leaks`:

```python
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

1. The percent leaked of each wave, by wave. Module-level state such as `leaked` lasts until
    the plugin reloads.
2. `game.started` empties the log, so each game starts with a new one.
3. `player.leaked` fires for every player once a wave's leaks are known; `ev.player.is_local`
    keeps yours.

## Where to go next

| To | Read |
|---|---|
| Understand the folder, `plugin.yml` and when your code runs | [Plugin basics](writing-plugins.md) |
| React to more of the game | [Handling events](events-guide.md) |
| Show menus, pages and popups | [User interface](ui.md) |
| Read players, units and game data | [Players, units and game data](world.md) |
| Share the plugin | [Publishing plugins](publishing.md) |
