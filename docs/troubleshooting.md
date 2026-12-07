---
icon: material/lifebuoy
---

# Troubleshooting

## Logs

| Where | What |
|---|---|
| `BepInEx/LogOutput.log` | Everything: BepInEx, the core (`ProLeak/core`) and every plugin (`ProLeak/<id>`). |
| `ProLeak/logs/core.log` | The core alone. |
| `ProLeak/logs/<id>.log` | One plugin. Files rotate at 5 MB, and three old files are kept. |
| `Mods > Logs` | The last 200 lines, in the game. The tab shows in developer mode (`Mods > Advanced`). |

Outside developer mode, ProLeak and the plugins write only their errors, so the game writes as
little as it can. At start, until ProLeak has read its settings, it writes warnings too. To follow
a problem, turn developer mode on (**Enabled** under **Developer mode** in `Mods > Advanced`).
ProLeak then writes every line from that moment.

## At the game's start

While the game's popup reads "Loading ProLeak", the game's login waits for ProLeak to start. Each
part of the start has its own time limit. A part that fails or runs past its limit turns off only
what depends on it. A card at the top right of the main menu then says what failed and why. It
stays until you click it, and it is red when ProLeak itself failed.

| Part | Time limit | When it fails |
|---|---|---|
| ProLeak itself: Python, the Mods menu, its patches | | ProLeak is off for the session, and none of its menus show. Card: "ProLeak failed to load". |
| The game's data read | 60 s | Players, units and game data are off for plugins. Card: "ProLeak's game data failed to load". |
| Code compiled ahead | 120 s | Nothing is off. The first local game may stutter. Card: "ProLeak's code compiled ahead failed to load". |
| Plugins' own sounds and models | 120 s | Nothing is off. Each file's state says why. Card: "ProLeak's plugin files failed to load". |
| A plugin: its load and the game assets it registered | 60 s | That plugin is off, as `faulted` in the Mods menu. Card: "*Plugin* failed to load". Reloading it or turning it on again fails the same way while its assets are missing. |
| The online files: the plugin registry, ProLeak and plugin updates, the donors | 60 s (20 s per request) | Nothing is off. The card says which file could not be read and why (the site is offline, a file is invalid). Card: "ProLeak could not read its online files". |

When its debug logs older than 14 days take 200 MB or more, the game asks at each start to
delete them. With ProLeak, it asks at most once every 14 days, whatever you answer. ProLeak keeps
the time of the last question in `ProLeak/data/old-logs-asked.txt`. Delete that file to get the
question at the next start.

## ProLeak failed to start

```text
ProLeak failed to start. The game runs unmodified.
```

ProLeak hit an error while starting and turned itself off. The game runs without ProLeak and
its plugins. The rest of the line is the error. If it names `ProLeak/python` or a missing
Python file, run the installer again.

ProLeak still installs a newer release of itself when one exists. After a game update, that
release is usually the fix. Once it is installed, a card in the main menu says "ProLeak updated
to x.y.z". Restart the game to run it.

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
| `the plugin registry could not be reached` | GitHub did not answer, and no earlier answer is saved. Installed plugins keep running. The Mods tab lists no others until a later check (the next start, or a return to the main menu). |
| `the donors file could not be read` | GitHub did not answer and no earlier answer is saved, or the file is invalid. Everything else runs. No loading card shows a donor's animation until a later check. |
| `needs ProLeak >=x.y` | The release's `proleak:` range excludes this ProLeak version. Update ProLeak first. |
| `tag vX does not match plugin.yml Y` | The plugin's author tagged the release wrongly. ProLeak installed nothing. |
| `a plugin with the id X is already installed by hand` | Remove `ProLeak/plugins/<id>` to install the registry version. |
| `Install failed: ...` on a plugin to install | The download failed or the release was refused. ProLeak installed nothing. |
| `Update failed: ...` on a plugin | Either the download failed or the release was refused, and nothing changed. Or the new version did not load, and ProLeak put the previous version back and loaded it again. The text after the colon says which. |
| `SHA256SUMS does not carry a valid signature from a ProLeak release key` | The release was not signed with a ProLeak release key. ProLeak installed and changed nothing. |
| `this ProLeak build has no release key to check updates with` | This copy of ProLeak cannot check signatures. Run the installer to update. |
| `checksum mismatch` on a ProLeak update | The download was damaged or altered. ProLeak changed nothing. Try again later. |
| `a ProLeak update was interrupted, so the previous version was restored. Restart the game to run it.` | The game closed while files were being replaced. This start put the previous version back and left ProLeak off for this session. The next start runs it. |

## Another game version

```text
built for game 26.10a, running 26.10b: 3 changed, 0 missing
  (checked in 410 ms)
changed: method
  Assets.Api.HudApi::TryHireUnit(System.Int16,System.String):System.Boolean
  (actions.hire): its code or signature changed
```

The game updated after this ProLeak was built. At start ProLeak checks every part of the game it
uses, and switches off only the features that depend on a part that changed (an event, a player
action, the recorder, and so on). The rest works as usual. `Mods > About > Game version` lists each
feature that is off and why.

| State | Meaning |
|---|---|
| changed | Off. Its **Run *feature* anyway** button (such as **Run actions.hire anyway**) turns it back on, at every start, until the game no longer changes it. The feature may misbehave. |
| missing | Off. The game no longer has something it needs, so it cannot run. |
| failed | Off until the game restarts. It hit an error, which the log shows. |
| running anyway | Turned back on. Each start says so in a toast. |

!!! warning "A crash turns them off again"

    If the game crashes while features run anyway, the next start leaves them off and says so.
    Their **Run *feature* anyway** buttons turn them back on.

When the game's UI itself changed, the Game version panel cannot open. Write the parts to run
anyway in `ProLeak/config/run-anyway.json`:

```json
{"features": ["ui"]}
```

The recorder is the exception. If the game changed how it logs in, recording stays off and you
cannot run it anyway. That way, a recording never holds your login.

`The server sent X (2, 371) 3 times. ProLeak does not know this message.` means the server sends a message
this ProLeak was not built for. `the game left 4 bytes of X unread` means a message's format
changed. Recordings that hold that message do not play back. A ProLeak release built for the new game version
fixes all of these.
