---
icon: material/folder-cog
---

# Plugin basics

A plugin is a folder in `ProLeak/plugins/` holding a `plugin.yml` and Python files. The folder
name is the plugin id. [Your first plugin](first-plugin.md) makes one step by step, and this page
describes each part.

```tree
ProLeak/plugins/
  my.wave-toast/  the plugin's folder, named as its id
    plugin.yml  the manifest
    main.py  the entry file
    waves.py  more modules, imported with relative imports
    vendor/  pure-Python dependencies (optional)
```

## plugin.yml

```yaml title="ProLeak/plugins/my.wave-toast/plugin.yml"
id: my.wave-toast
name: Wave toast
version: 1.2.0
author: me
description: Says what each wave is and how your value compares.
proleak: ">=0.1,<0.2"
entry: main.py
depends:
  - my.utils >=1.0
update:
  github: me/ltd2-wave-toast
settings:
  show_toast: {type: bool, default: true, label: Toast each wave}
```

| Key | Required | Meaning |
|---|---|---|
| `id` | yes | Lowercase letters and digits, with single `.` or `-` between them, at most 64 characters. A plugin in the registry uses its author and its repository's name (see [Preparing a version](publishing.md#preparing-a-version)). |
| `name` | yes | Display name. |
| `version` | yes | Semantic version of the plugin. |
| `author` | yes | Author name. |
| `description` | no | One line for the Mods menu. |
| `proleak` | yes | Range of ProLeak versions the plugin works with. Outside it the plugin is `unavailable`. |
| `icon` | no | A PNG or JPG in the plugin's folder, such as `art/icon.png`, at most 512 KB. The Mods menu shows it on the plugin's left and the [plugin list](plugins.md) beside its name (both show ProLeak's helmet for a plugin without one). ProLeak leaves out a file that is missing, larger or not a picture. |
| `card` | no | A PNG or JPG in the plugin's folder, such as `card.png`, at most 2 MB, in the game's 300 by 422 card shape. Each [game mode](modes.md) the plugin registers shows it on its card, unless the mode gives an `image` of its own. A mode whose card file is missing fails to register. |
| `entry` | no | Python file to import, `main.py` by default. |
| `depends` | no | List of `<id> <range>`. Dependencies load first. |
| `update` | no | `github: owner/repo`, the plugin's repository. A registry install checks it against the registry entry (see [Publishing plugins](publishing.md)). |
| `settings` | no | Settings declared in the manifest, as an alternative to `settings.add` (see [Plugin settings](plugin-settings.md#settings-in-pluginyml)). |

ProLeak validates the manifest before running any Python. An unknown key, a missing required
key or a bad value refuses the plugin, and the Mods menu shows the key and the reason.

!!! note "Two ids, one module"

    Two plugin ids can map to the same Python module name (`a.b` and `a-b` both become
    `proleak_plugins.a_b`). The plugin later in load order is then refused, with a reason naming
    the other one.

## Loading and unloading

ProLeak imports the entry file inside the package `proleak_plugins.<id>` (with `.` and `-` in
the id turned into `_`), so files in the plugin folder import each other with relative imports
(`from .waves import describe`). A `vendor/` folder inside the plugin goes on `sys.path` for
pure-Python dependencies.

A plugin goes through these steps, and the Mods menu shows the state it ends in:

```mermaid
flowchart TD
  M["plugin.yml checked,<br/>entry file found,<br/>dependencies loaded"] -->|any of them fails| R([refused])
  M --> L["entry file imported,<br/>on_load(ctx)"]
  L -->|raises or runs past 2 s| F([faulted])
  L --> OK([loaded])
  OK -->|disable, reload, update, quit...| U["on_unload(reason), then everything<br/>the plugin registered is removed"]
```

Two optional functions in the entry file run as the plugin loads and unloads:

```python
from proleak import log


def on_load(ctx):
    ctx.log.info(f"loaded from {ctx.dir}")


def on_unload(reason):
    if reason == "update":
        log.info("a new version takes over")
```

Only the entry file's functions run. A plugin split into modules calls the others' from its entry
file (`def on_load(ctx): client.on_load(ctx)`). With no `on_load` in the entry file, ProLeak logs a
warning for each other module's `on_load`, which would never run.

A plugin loads when the game starts, and again whenever the player turns it on or reloads it, in
the menus or in the middle of a game. Setup that belongs to a game goes in a function decorated
with [`@game.on_start`](modules.md#game): it runs as each game starts, and once at the next frame
when the plugin loads while a game is already on.

| `ctx` member | Meaning |
|---|---|
| `id` | The plugin id. |
| `dir` | The plugin folder. |
| `settings` | The plugin's settings, read as attributes (`ctx.settings.show_toast`) or with `get`, `set` and `as_dict`. |
| `log` | The plugin's logger. |
| `data_dir` | A folder the plugin may write to: `ProLeak/data/<id>`. For values to keep between sessions, the [store](plugin-settings.md#plugin-store) needs no file of the plugin's own. |

A plugin registers the game's sounds, models and effects it uses, and loads its own sound and
bundle files, while it loads (see [Game assets](assets.md#registering-the-games-assets)).

On unload ProLeak calls `on_unload(reason)`, then removes everything the plugin registered,
newest first: handlers, chat commands, timers, threads, UI, unit views and patches, so
`on_unload` only has to close what the plugin opened itself, such as files. Unloading a plugin
unloads its dependents first. `reason` says why:

| `reason` | The plugin |
|---|---|
| `disabled` | was disabled in the Mods menu |
| `reload` | reloads: a reload from the Mods menu or `plugins.reload()`, or a file changed in dev mode |
| `update` | is replaced by another version, then loads again |
| `uninstall` | is uninstalled |
| `dependency` | depends on a plugin that unloads |
| `fault` | failed too often (see [Time budgets and faults](#time-budgets-and-faults)) and stays off |
| `quit` | the game closes |

The Mods menu reloads, enables and disables plugins. `proleak.plugins.reload()` reloads the
calling plugin at the next frame boundary, after the handler that called it finishes. In dev
mode (`dev: true` in [Settings](settings.md)) a plugin also reloads when a file in its folder
changes.

## Threads

Handlers, UI callbacks and timers run on the game's main thread. Game APIs, `proleak.on`,
`chat` and `ui` work there only, and raise `WrongThread` elsewhere. `log` and
`tasks.call_soon_main` work from any thread.

Long work goes to a worker thread with `tasks.run_in_thread` (see [Chat, camera, input and
more](modules.md#tasks)). Sleeping, waiting or blocking on a socket in a main-thread handler
raises `BlockingCallOnMainThread`.

## Time budgets and faults

| Code | Budget |
|---|---|
| Handlers, UI callbacks, timers, `on_timeout` | 50 ms |
| `on_load`, `on_unload` | 2 s |

Past the budget ProLeak raises `PluginTimeout` inside the handler, lets the game continue with
the event unchanged, and skips the plugin's code for the rest of that frame. The third time
within 10 s, it unloads the plugin as `faulted`. A player can raise one plugin's budgets in
[Settings](settings.md#plugin-time-limits).

At the next frame, the entry module's `on_timeout(where)` runs, with `where` naming what ran
past its budget (an event name such as `input.key`, or a callback such as `ui click`). The
timeout can land just after a call that started something the plugin then never kept, such as a
unit view, so `on_timeout` puts such things back. An `on_timeout` that runs past its own budget
is not called again for it.

```python
from proleak import camera


def on_timeout(where):
    camera.end_view()
```

A call can raise an event that handlers see before the call returns: `chat.send` reaches every
`chat.send` handler first. Those handlers run inside the caller's budget. When the caller's budget
runs out while one of them runs, that handler stops and its plugin's `on_timeout` runs, but only
the caller's plugin counts the timeout.

An exception in a handler is logged with its traceback, and the event goes on as if that
handler had done nothing. Five exceptions from one plugin within 10 s unload it as `faulted`.

!!! warning "What ProLeak cannot contain"

    A crash inside a C extension takes the game down with it. A loop that catches
    `BaseException` swallows `PluginTimeout`, and a call blocked inside native code sees the
    timeout only when it returns.

## Checking a plugin

`proleak.check` reads a plugin's source and reports, with the file and line, what the API would
refuse or never call: an event that does not exist, a filter on a field the event lacks, `pre=True`
on an event raised after the game acts, a mode message one scope handles and the other never
sends, a click target other than `"unit"` or `"ground"`, a function `@game.on_start` would call
with an argument it does not take, and a setting key declared twice. It needs no game:

```bash
python -m proleak.check path/to/my-plugin
```

It prints one line per problem and exits with 1 when it found any. ProLeak runs the same check as
each plugin loads and logs what it finds as warnings (shown in developer mode).

## Logging

`log.debug`, `log.info`, `log.warning` and `log.error` write as the calling plugin to the BepInEx
console, `ProLeak/logs/<id>.log` and the **Logs** tab of `Mods` in developer mode (warnings in
orange, errors in red, the levels picked in the dropdown beside the title). `print` and the `logging`
module inside a plugin go to the same place. Outside developer mode only `log.error` lines (and
the tracebacks of a plugin's failures) are written.

```python
from proleak import log

log.info("ready")
```
