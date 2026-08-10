---
icon: material/rocket-launch
---

# Your first plugin

This guide builds a small plugin: a toast at the start of every wave, a chat command, and a
setting the player can change from the Mods menu. It takes about ten minutes and needs ProLeak
[installed](install.md) and the game running.

## 1. Make the plugin folder

A plugin is a folder in `ProLeak/plugins/` inside the game folder. The folder name is the
plugin id. By the end of this step it holds two files:

```tree
ProLeak/plugins/
  my.wave-toast/  the plugin's folder, named as its id
    plugin.yml  what the plugin is: its id, name, version and the ProLeak it needs
    main.py  its code
```

Make the folder and put a `plugin.yml` in it:

```yaml title="plugin.yml"
id: my.wave-toast
name: Wave toast
version: 0.1.0
author: me
description: Says what each wave is and how your value compares.
proleak: ">=0.1"
```

Every key is described in [Plugin basics](writing-plugins.md#pluginyml). Then a `main.py`
beside it:

!!! tip
    `pip install proleak` puts the plugin API's modules in your editor's reach, for completion and
    type checks. Calls that reach the game only work inside it.


```python title="main.py"
from proleak import on, ui, world


@on("wave.started")  # (1)!
def announce(ev):
    you = world.player()  # (2)!
    if you is None:
        return
    wave = ev.info  # (3)!
    values = f"recommended {wave.recommended_value}, yours {you.value}"
    ui.toast(f"{wave.name}: {values}", header=f"Wave {ev.wave}")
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

!!! tip "Reload on save"

    With `dev: true` in `ProLeak/config/proleak.yml`, ProLeak reloads a plugin each time a file
    in its folder changes. Save `main.py` and the new code runs at once.

When something goes wrong the plugin shows another state with the reason, and its traceback goes to
the **Logs** tab of `Mods` (shown in developer mode) and to `ProLeak/logs/my.wave-toast.log`. See
[Troubleshooting](troubleshooting.md#plugin-states).

## 3. Add a chat command

Commands stay on your client: teammates never see them. Add to `main.py`:

```python title="main.py"
from proleak import chat


@chat.command("value")
def value(cmd):
    you = world.player()
    if you is None:
        cmd.reply("not in a game")
        return
    fighters = len(you.fighters())
    cmd.reply(f"value {you.value}, {fighters} fighters", color="#33ff33")
```

Type `!value` in the game chat and press ++enter++. The reply shows in your chat only.

## 4. Add a setting

A setting gets a form in the Mods menu without any UI code. Make the toast optional (the
highlighted lines are new):

```python title="main.py" hl_lines="1 3 8 9"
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

??? example "The whole `main.py`"

    ```python title="main.py"
    from proleak import chat, on, settings, ui, world

    show_toast = settings.add("show_toast", True, label="Toast each wave")


    @on("wave.started")
    def announce(ev):
        if not show_toast.value:
            return
        you = world.player()
        if you is None:
            return
        wave = ev.info
        values = f"recommended {wave.recommended_value}, yours {you.value}"
        ui.toast(f"{wave.name}: {values}", header=f"Wave {ev.wave}")


    @chat.command("value")
    def value(cmd):
        you = world.player()
        if you is None:
            cmd.reply("not in a game")
            return
        fighters = len(you.fighters())
        cmd.reply(f"value {you.value}, {fighters} fighters", color="#33ff33")
    ```

## A bigger example

This plugin keeps a log of the waves you leak, toasts each leak, and lists them on `!leaks`:

```python title="main.py"
from proleak import chat, on, ui

leaked = {}  # (1)!


@on("game.started")  # (2)!
def reset(ev):
    leaked.clear()


@on("player.leaked")
def record(ev):
    if not ev.player.is_local or ev.percent == 0: # (3)!
        return
    leaked[ev.wave] = ev.percent
    ui.toast(f"You leaked {ev.percent:.0f}% of wave {ev.wave}")


@chat.command("leaks")
def leaks(cmd):
    if not leaked:
        cmd.reply("no leaks yet")
        return
    lines = [f"wave {w}: {p:.0f}%" for w, p in sorted(leaked.items())]
    cmd.reply(", ".join(lines))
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
