---
icon: material/lifebuoy
---

# Troubleshooting

## Logs

| Where | What |
|---|---|
| `BepInEx/LogOutput.log` | All logs: BepInEx, core (`ProLeak/core`) and plugins (`ProLeak/<id>`). |
| `ProLeak/logs/core.log` | Core logs only. |
| `ProLeak/logs/<id>.log` | One plugin. Files rotate at 5 MB, and three old files are kept. |
| `Mods > Logs` | The last 200 log lines in the game. Available in developer mode (`Mods > Advanced`). |

Outside developer mode, ProLeak and its plugins log only errors to minimize logging. At startup,
ProLeak also logs warnings until its settings are loaded. To investigate a problem, enable
developer mode (**Enabled** under **Developer mode** in `Mods > Advanced`). All log lines are
recorded from then on.

The game also writes its own logs: HTML logs in `Dev/Logs` and the local server's text logs in
`Logs`. ProLeak adds a line that starts with `TAINTED GAME:` and identifies the ProLeak version
and each running plugin with its version. The line appears in red at the top of each HTML log,
including the log of each game, and again whenever the running plugins change. The local server's
log receives it at the start of each local game. When you share these logs, for example in a
bug report to the game's developers, they can see that ProLeak was running.

## At the game's start

The game waits for ProLeak to load before logging in, showing a "Loading ProLeak" popup. Each
startup task has its own time limit. If a task fails or times out, only dependent features are
disabled. A card at the top right of the main menu identifies the failure and its cause. It
remains until clicked and is red if ProLeak itself failed.

| Part | Time limit | When it fails |
|---|---|---|
| ProLeak itself: Python, the Mods menu, its patches | | ProLeak is disabled for the session, and none of its menus appear. Card: "ProLeak failed to load". |
| Loading game data | 60 s | Plugins cannot access players, units or game data. Card: "ProLeak's game data failed to load". |
| Ahead-of-time compiled code | 120 s | No features are disabled. The first local game may stutter. Card: "ProLeak's code compiled ahead failed to load". |
| Plugins' custom sounds and models | 120 s | No features are disabled. Each file's state explains the failure. Card: "ProLeak's plugin files failed to load". |
| Loading a plugin and its registered game assets | 60 s | The plugin is disabled and marked `faulted` in the Mods menu. Card: "*Plugin* failed to load". Reloading or enabling it again fails while its assets are missing. |
| Online files: plugin registry, ProLeak and plugin updates, donors | 60 s (20 s per request) | No features are disabled. The card identifies the unreadable file and the cause (such as an offline site or invalid file). Card: "ProLeak could not read its online files". |

If debug logs older than 14 days occupy at least 200 MB, the game normally asks to delete them
at each startup. ProLeak limits this prompt to once every 14 days, regardless of your answer.
The last prompt time is stored in `ProLeak/data/old-logs-asked.txt`. Delete that file to show
the prompt at the next startup.

## ProLeak failed to start

```text
ProLeak failed to start. The game runs unmodified.
```

ProLeak encountered an error during startup and disabled itself. The game runs without ProLeak
or its plugins. The rest of the message describes the error. If it mentions `ProLeak/python` or
a missing Python file, run the installer again.

ProLeak can still install newer releases when available. After a game update, this usually fixes
the problem. Once installed, a main menu card reads "ProLeak updated to x.y.z". Restart the game
to use the new version.

## Plugin states

The Mods menu shows each plugin's state, with a reason for every state except `loaded`.

| State | Meaning | What to do |
|---|---|---|
| `loaded` | Running. | |
| `disabled` | Switched off in the Mods menu (saved in `config/proleak.yml`). | Enable it in the Mods menu. |
| `refused` | `plugin.yml` is missing or invalid, the entry file is missing, a dependency failed to load, or the module name conflicts with another plugin. | Fix the issue described in the reason. |
| `unavailable` | The plugin's `proleak:` range excludes this version of ProLeak, or the plugin uses a part of the game that changed (see [Game updates](game-updates.md#plugin-requirements)). | Update the plugin or ProLeak, or [run the changed part anyway](#another-game-version). |
| `faulted` | `on_load` failed, handlers exceeded their budget three times within 10 s, or the plugin raised five errors within 10 s. | Read the traceback in the plugin's log, then reload it. |

## Installs and updates

| Message | Meaning |
|---|---|
| `the plugin registry could not be reached` | GitHub did not respond and no cached response exists. Installed plugins keep running. Other plugins are hidden until the next successful check (at startup or on returning to the main menu). |
| `the donors file could not be read` | GitHub did not respond and no cached response exists, or the file is invalid. All other features work. Donor animations are hidden on loading cards until a later successful check. |
| `needs ProLeak >=x.y` | The release's `proleak:` range excludes this ProLeak version. Update ProLeak first. |
| `tag vX does not match plugin.yml Y` | The author used an incorrect release tag. Nothing was installed. |
| `a plugin with the id X is already installed by hand` | Remove `ProLeak/plugins/<id>` to install the registry version. |
| `Install failed: ...` on a plugin to install | The download failed or the release was refused. ProLeak installed nothing. |
| `Update failed: ...` on a plugin | The download failed or the release was rejected, leaving the plugin unchanged. Alternatively, the new version failed to load and ProLeak restored and reloaded the previous version. The message explains which occurred. |
| `SHA256SUMS does not carry a valid signature from a ProLeak release key` | The release lacks a valid signature from a ProLeak release key. Nothing was installed or changed. |
| `this ProLeak build has no release key to check updates with` | This copy of ProLeak cannot check signatures. Run the installer to update. |
| `checksum mismatch` on a ProLeak update | The download was damaged or altered. ProLeak changed nothing. Try again later. |
| `a ProLeak update was interrupted, so the previous version was restored. Restart the game to run it.` | The game closed during file replacement. ProLeak restored the previous version at startup and disabled itself for this session. Restart the game to use it. |

## Another game version

```text
built for game 26.10a, running 26.10b: 3 changed, 0 missing
  (checked in 410 ms)
changed: method
  Assets.Api.HudApi::TryHireUnit(System.Int16,System.String):System.Boolean
  (actions.hire): its code or signature changed
```

The game updated after this ProLeak version was built. At startup, ProLeak checks its game
dependencies and disables only affected features (events, player actions, the recorder and so
on). Everything else works normally. `Mods > About > Game version` lists disabled features and
their reasons.

| State | Meaning |
|---|---|
| changed | Disabled. **Run *feature* anyway** (such as **Run actions.hire anyway**) reenables it immediately and at each later startup until its game dependency no longer differs. The feature may behave incorrectly. |
| missing | Disabled because a required part of the game no longer exists. |
| failed | Disabled until restart. The log describes the error. |
| running anyway | Reenabled despite changes. A toast reports this at each startup. |

!!! warning "A crash turns them off again"

    If the game crashes while changed features are enabled, ProLeak disables them at the next
    startup and reports it. Use **Run *feature* anyway** to reenable them.

If game UI changes prevent the Game version panel from opening, list the features to enable
anyway in `ProLeak/config/run-anyway.json`:

```json
{"features": ["ui"]}
```

The recorder is an exception. If the game's login process changes, recording remains disabled
and cannot be manually enabled, preventing login credentials from entering recordings.

`The server sent X (2, 371) 3 times. ProLeak does not know this message.` means the server sent
an unsupported message. `the game left 4 bytes of X unread` means a message format changed.
Recordings containing that message cannot play. A ProLeak release built for the new game version
resolves these issues.
