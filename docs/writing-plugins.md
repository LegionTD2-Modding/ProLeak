---
icon: material/folder-cog
---

# Plugin basics

A plugin is a folder in `ProLeak/plugins/` containing `plugin.yml` and Python files. Its folder
name is the plugin ID. [Your first plugin](first-plugin.md) walks through creating one, and this
page describes each component.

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
| `proleak` | yes | Supported ProLeak version range. The plugin is `unavailable` outside this range. |
| `icon` | no | A PNG or JPG in the plugin folder, such as `art/icon.png`, up to 512 KB. Displayed beside the plugin in the Mods menu and [plugin list](plugins.md). Both use ProLeak's helmet if no valid icon is available. Missing, oversized or non-image files are ignored. |
| `card` | no | A PNG or JPG in the plugin folder, such as `card.png`, up to 2 MB, with the game's 300 by 422 proportions. Used for each registered [game mode](modes.md) unless it provides its own `image`. A mode with a missing card file fails to register. |
| `entry` | no | Python file to import, `main.py` by default. |
| `depends` | no | List of `<id> <range>`. Dependencies load first. |
| `update` | no | `github: owner/repo`, the plugin's repository. A registry install checks it against the registry entry (see [Publishing plugins](publishing.md)). |
| `settings` | no | Settings declared in the manifest, as an alternative to `settings.add` (see [Plugin settings](plugin-settings.md#settings-in-pluginyml)). |

ProLeak validates the manifest before running Python code. Unknown keys, missing required keys
and invalid values cause the plugin to be rejected. The Mods menu identifies the key and reason.

!!! note "Two ids, one module"

    Two plugin IDs can map to the same Python module name (`a.b` and `a-b` both become
    `proleak_plugins.a_b`). The plugin loaded later is rejected, with a reason identifying the
    conflicting plugin.

## Loading and unloading

ProLeak imports the entry file into `proleak_plugins.<id>`, replacing `.` and `-` in the ID with
`_`. Files in the plugin folder can use relative imports (`from .waves import describe`). If
present, `vendor/` is added to `sys.path` for pure-Python dependencies.

Plugin loading follows these steps. The Mods menu shows the resulting state:

```mermaid
flowchart TD
  M["plugin.yml checked,<br/>entry file found,<br/>dependencies loaded"] -->|any of them fails| R([refused])
  M --> L["entry file imported,<br/>on_load(ctx)"]
  L -->|raises or runs past 2 s| F([faulted])
  L --> OK([loaded])
  OK -->|disable, reload, update, quit...| U["on_unload(reason), then everything<br/>the plugin registered is removed"]
```

The entry file can define two optional functions called during loading and unloading:

```python
from proleak import log


def on_load(ctx):
    ctx.log.info(f"loaded from {ctx.dir}")


def on_unload(reason):
    if reason == "update":
        log.info("a new version takes over")
```

ProLeak calls these functions only in the entry file. If your plugin has multiple modules, call
their functions from the entry file (`def on_load(ctx): client.on_load(ctx)`). If the entry file
has no `on_load`, ProLeak logs a warning for each other module with an `on_load` that will never
run.

Plugins load at game startup and whenever the player enables or reloads them, in menus or during
a match. Put per-game setup in a function decorated with [`@game.on_start`](modules.md#game). It
runs when each game starts, or on the next frame if the plugin loads while a game is already
active.

| `ctx` member | Meaning |
|---|---|
| `id` | The plugin id. |
| `dir` | The plugin folder. |
| `settings` | The plugin's settings, read as attributes (`ctx.settings.show_toast`) or with `get`, `set` and `as_dict`. |
| `log` | The plugin's logger. |
| `data_dir` | Writable plugin data folder: `ProLeak/data/<id>`. Use the [store](plugin-settings.md#plugin-store) to persist values without managing your own files. |

Register game sounds, models and effects, and load custom sounds and bundles, during plugin
loading (see [Game assets](assets.md#registering-the-games-assets)).

On unload, ProLeak calls `on_unload(reason)` and removes everything the plugin registered in
reverse registration order: handlers, chat commands, timers, threads, UI, unit views and
patches. `on_unload` only needs to clean up resources the plugin opened itself, such as files.
Dependent plugins unload first. `reason` identifies why the plugin unloads:

| `reason` | The plugin |
|---|---|
| `disabled` | was disabled in the Mods menu |
| `reload` | reloads from the Mods menu or `plugins.reload()`, or after a file changes in developer mode |
| `update` | is replaced by another version, then loads again |
| `uninstall` | is uninstalled |
| `dependency` | depends on a plugin that unloads |
| `fault` | exceeded the failure limit (see [Time budgets and faults](#time-budgets-and-faults)) and remains disabled |
| `quit` | the game closes |

Use the Mods menu to reload, enable or disable plugins. `proleak.plugins.reload()` reloads the
calling plugin at the next frame boundary, after the calling handler finishes. In developer mode
(`dev: true` in [Settings](settings.md)), file changes in a plugin folder also trigger a reload.

## Threads

Handlers, UI callbacks and timers run on the game's main thread. Game APIs, `proleak.on`, `chat`
and `ui` work only on that thread and raise `WrongThread` elsewhere. `log` and
`tasks.call_soon_main` work from any thread.

Run long tasks on a worker thread with `tasks.run_in_thread` (see
[Chat, camera, input and more](modules.md#tasks)). Sleeping, waiting or blocking on a socket in
a main-thread handler raises `BlockingCallOnMainThread`.

## Time budgets and faults

| Code | Slow after | Stopped after |
|---|---|---|
| Handlers, UI callbacks, timers | 50 ms | 2 s |
| `on_timeout` | | 2 s |
| `on_load`, `on_unload` | | 10 s |

The game waits while a handler runs, so keep handlers well under 50 ms. A slow handler still
finishes. ProLeak logs a warning with the function's name and duration, at most once every 10 s
for each plugin. If slow calls take half of the last 10 s, ProLeak unloads the plugin as
`faulted`. Players can change the 50 ms limit in [Settings](settings.md#plugin-time-limits).

When a handler runs for 2 s, ProLeak raises `PluginTimeout` inside it, lets the game handle the
original event unchanged and skips the plugin's code for the rest of the frame. Three timeouts
within 10 s unload the plugin as `faulted`.

On the next frame, ProLeak calls the entry module's `on_timeout(where)`. `where` identifies the
event or callback that was stopped (such as `input.key` or `ui click`). A timeout may interrupt
code immediately after it creates a resource, such as a unit view, before the plugin can store
it. Use `on_timeout` to clean up such resources. If `on_timeout` itself times out, it
is not called again for that timeout.

```python
from proleak import camera


def on_timeout(where):
    camera.end_view()
```

Calls can trigger events before returning. For example, `chat.send` runs all `chat.send`
handlers first. Those handlers share the caller's 2 s. If that time expires inside one of them,
the handler stops and its plugin's `on_timeout` runs, but only the calling plugin is charged
with the timeout.

Handler exceptions are logged with their traceback, and the event continues as if the handler
had done nothing. Five exceptions from one plugin within 10 s unload it as `faulted`.

!!! warning "What ProLeak cannot contain"

    A crash in a C extension crashes the game. A loop catching `BaseException` also catches
    `PluginTimeout`, and a blocking native call cannot receive the timeout until it returns.

## Checking a plugin

`proleak.check` scans a plugin's source and reports API calls that would be rejected or never
run, with file and line numbers. It checks unknown events, filters for missing fields,
`pre=True` on post-only events, mode messages handled but never sent by the other scope, click
targets other than `"unit"` or `"ground"`, `@game.on_start` functions that cannot accept the
argument they receive, and duplicate setting keys. It does not require the game:

```bash
python -m proleak.check path/to/my-plugin
```

The command prints one line per problem and exits with status 1 if any are found. ProLeak runs
the same check on plugin loading and logs warnings (visible in developer mode).

## Logging

`log.debug`, `log.info`, `log.warning` and `log.error` log under the calling plugin's name to
the BepInEx console, `ProLeak/logs/<id>.log` and the **Logs** tab of `Mods` in developer mode.
Warnings are orange, errors red, and the dropdown beside the title filters log levels. Plugin
`print` calls and the `logging` module use the same destinations. Outside developer mode, only
`log.error` messages and plugin failure tracebacks are logged.

```python
from proleak import log

log.info("ready")
```
