---
icon: material/rocket-launch
---

# Your first plugin

Create a simple plugin that shows a toast at the start of each wave, adds a chat command and has
a setting in the Mods menu. This takes about ten minutes. You need ProLeak
[installed](install.md) and the game running.

## 1. Make the plugin folder

Create a plugin folder in `ProLeak/plugins/` inside the game folder. Its name is the plugin ID.
This step creates two files:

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

[Plugin basics](writing-plugins.md#pluginyml) describes every key. Next, create a `main.py` in
the same folder:

!!! tip
    `pip install proleak` installs the plugin API modules for editor autocompletion and type
    checking. Calls that access the game work only inside it.


```python title="main.py"
from proleak import on, ui, world


@on("wave.started")  # (1)!
def announce(ev):
    me = world.me()  # (2)!
    if me is None:
        return
    wave = ev.info  # (3)!
    values = f"recommended {wave.recommended_value}, yours {me.value}"
    ui.toast(f"{wave.name}: {values}", header=f"Wave {ev.wave}")
```

1. `@on("wave.started")` calls `announce` each time a new wave number appears.
    [Handling events](events-guide.md) explains handlers, and [Game events](api/events.md) lists
    all events.
2. `world.me()` returns your [`Player`][proleak.world.Player] object, with your gold, value,
    fighters and more. It returns None outside a game.
3. `ev.info` is the wave's data record ([`data.WaveInfo`][proleak.data.WaveInfo]): its name,
    unit, count and recommended value.

## 2. Load it

Start or restart the game. ProLeak discovers plugin folders at startup. Open **Mods** to find
**Wave toast** marked `loaded`. Start a game to see a toast at each wave.

After editing `main.py`, press **Reload** on the plugin in the Mods menu.

!!! tip "Reload on save"

    With `dev: true` in `ProLeak/config/proleak.yml`, ProLeak automatically reloads plugins when
    files in their folders change. Save `main.py` to run the new code immediately.

If loading fails, the plugin shows its state and the reason. The traceback appears in the
**Logs** tab of `Mods` (in developer mode) and in `ProLeak/logs/my.wave-toast.log`. See
[Troubleshooting](troubleshooting.md#plugin-states).

## 3. Add a chat command

Chat commands run locally. Your teammates never see them. Add this to `main.py`:

```python title="main.py"
from proleak import chat


@chat.command("value")
def value(cmd):
    me = world.me()
    if me is None:
        cmd.reply("not in a game")
        return
    fighters = len(me.fighters())
    cmd.reply(f"value {me.value}, {fighters} fighters", color="#33ff33")
```

Type `!value` in the game chat and press ++enter++. The reply shows in your chat only.

## 4. Add a setting

ProLeak generates a settings form in the Mods menu, with no UI code required. Make the toast
optional (the highlighted lines are new):

```python title="main.py" hl_lines="1 3 8 9"
from proleak import settings

show_toast = settings.add("show_toast", True, label="Toast each wave")


@on("wave.started")
def announce(ev):
    if not show_toast.value:
        return
    ...
```

The plugin now has a **Settings** button in the Mods menu. ProLeak saves the value in
`ProLeak/config/my.wave-toast.yml` between sessions. [Plugin settings](plugin-settings.md)
covers numbers, choices, colors and keys.

??? example "The whole `main.py`"

    ```python title="main.py"
    from proleak import chat, on, settings, ui, world

    show_toast = settings.add("show_toast", True, label="Toast each wave")


    @on("wave.started")
    def announce(ev):
        if not show_toast.value:
            return
        me = world.me()
        if me is None:
            return
        wave = ev.info
        values = f"recommended {wave.recommended_value}, yours {me.value}"
        ui.toast(f"{wave.name}: {values}", header=f"Wave {ev.wave}")


    @chat.command("value")
    def value(cmd):
        me = world.me()
        if me is None:
            cmd.reply("not in a game")
            return
        fighters = len(me.fighters())
        cmd.reply(f"value {me.value}, {fighters} fighters", color="#33ff33")
    ```

## A bigger example

This plugin logs the waves you leak, displays a toast for each leak and lists them with `!leaks`:

```python title="main.py"
from proleak import chat, on, ui

leaked = {}  # (1)!


@on("game.started")  # (2)!
def reset(ev):
    leaked.clear()


@on("player.leaked")
def record(ev):
    if not ev.player.is_me or ev.percent == 0: # (3)!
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

1. The leak percentage for each wave, indexed by wave number. Module-level state such as
    `leaked` lasts until the plugin reloads.
2. `game.started` empties the log, so each game starts with a new one.
3. `player.leaked` fires for each player when a wave's leaks are known. `ev.player.is_me`
    filters the events to your own leaks.

## Next steps

| To | Read |
|---|---|
| Understand the folder, `plugin.yml` and when your code runs | [Plugin basics](writing-plugins.md) |
| React to more of the game | [Handling events](events-guide.md) |
| Show menus, pages and popups | [User interface](ui.md) |
| Read players, units and game data | [Players, units and game data](world.md) |
| Share the plugin | [Publishing plugins](publishing.md) |
