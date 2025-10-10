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

## Installs and updates

| Message | Meaning |
|---|---|
| `the plugin registry could not be reached` | GitHub did not answer. Installed plugins keep running; the Mods tab lists no others until the next start. |
| `the donors file could not be read` | GitHub did not answer, or the file is invalid. Everything runs; no loading card wears a donor's animation until the next start. |
| `needs ProLeak >=x.y` | The release's `proleak:` range excludes this ProLeak version. Update ProLeak first. |
| `tag vX does not match plugin.yml Y` | The plugin's author tagged the release wrongly. ProLeak installed nothing. |
| `a plugin with the id X is already installed by hand` | Remove `ProLeak/plugins/<id>` to install the registry version. |
| `Install failed: ...` on a plugin to install | The download failed or the release was refused. ProLeak installed nothing. |
| `Update failed: ...` on a plugin | The download failed or the release was refused, and nothing changed; or the new version did not load, and the previous version was put back and loaded again. The text after the colon says which. |
| `SHA256SUMS does not carry a valid signature from a ProLeak release key` | The release was not signed with a ProLeak release key. ProLeak installed and changed nothing. |
| `this ProLeak build has no release key to check updates with` | This copy of ProLeak cannot check signatures. Run the installer to update. |
| `checksum mismatch` on a ProLeak update | The download was damaged or altered. ProLeak changed nothing; try again later. |
| `a ProLeak update was interrupted; the previous version was restored; restart the game to run it` | The game closed while files were being replaced. This start put the previous version back and left ProLeak off for the session; the next start runs it. |

## Another game version

    built for game 26.9, running 26.10; hooks that moved are disabled and listed above

ProLeak was built against another game version. Events whose game hooks still resolve keep
working; the lines above the warning name each hook that moved, and its events raise
`EventUnavailable` when a plugin subscribes. A ProLeak release built for the new game
version fixes it.
