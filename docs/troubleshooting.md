# Troubleshooting

## Logs

| Where | What |
|---|---|
| `BepInEx/LogOutput.log` | Everything: BepInEx, the core (`ProLeak/core`) and every plugin (`ProLeak/<id>`). |
| `ProLeak/logs/core.log` | The core alone. |
| `ProLeak/logs/<id>.log` | One plugin. Files rotate at 5 MB, and three old files are kept. |
| `Mods > Logs` | The last 200 lines, in the game. The tab shows in developer mode (`Mods > Advanced`). |

## ProLeak failed to start

    ProLeak failed to start; the game runs unmodified.

ProLeak hit an error while starting and switched itself off: the game runs without ProLeak and
its plugins. The rest of the line is the error. If it names `ProLeak/python` or a missing
Python file, run the installer again.

## Plugin states

The Mods menu shows each plugin's state, with a reason for every state except `loaded`.

| State | Meaning | What to do |
|---|---|---|
| `loaded` | Running. | |
| `disabled` | Switched off in the Mods menu (saved in `config/proleak.yml`). | Enable it in the Mods menu. |
| `refused` | `plugin.yml` is missing or invalid, the entry file is missing, a dependency did not load, or the module name collides with another plugin. | Fix what the reason names. |
| `unavailable` | The plugin's `proleak:` range excludes this version of ProLeak, or the plugin uses a part of the game that changed (see [Game updates](game-updates.md#what-a-plugin-needs)). | Update the plugin or ProLeak, or [run the changed part anyway](#another-game-version). |
| `faulted` | `on_load` failed, handlers ran past their budget three times within 10 s, or the plugin raised five errors within 10 s. | Read the traceback in the plugin's log, then reload it. |

## Another game version

    built for game 26.9, running 26.10; hooks that moved are disabled and listed above

ProLeak was built against another game version. Events whose game hooks still resolve keep
working; the lines above the warning name each hook that moved, and its events raise
`EventUnavailable` when a plugin subscribes. A ProLeak release built for the new game
version fixes it.
