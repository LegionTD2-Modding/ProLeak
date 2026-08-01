---
icon: material/wrench
---

# Developer options

These keys of `ProLeak/config/proleak.yml` apply in developer mode only (`dev: true`, see
[Settings](settings.md#developer-mode)). They help with work on ProLeak itself and on the local
server.

| Key | Meaning |
|---|---|
| `capture` | Capture every game in full detail (below); on unless `false`. **Record debug games** in `Mods > Advanced` sets it. |
| `drift_dump` | Write the game members that differ from the build at each start (below). |
| `authority`, `releases`, `release_key` | Point installs and updates at local files. See [Testing an install locally](publishing.md#testing-an-install-locally). |

In developer mode a [recording](replay-your-games.md) also holds each message's decoded line.

## Debug games

In developer mode, unless `capture: false`, ProLeak captures each game to
`ProLeak/captures/<date>-<time>-<game id>.jsonl`. Captures are apart from the
[recordings](replay-your-games.md): clearing one never touches the other. Watching a recording and
local games are captured too, marked as local games. **Record debug games** under **Developer mode**
in `Mods > Advanced` turns it on and off (from the next game), and while on shows how many games the
folder holds, how many were played on the official servers, and the space they take (counted away
from the game's frame, so the line reads "Counting the debug games..." for a moment after the menu
opens), with three buttons:

**Share report**
:   Replays each official game captured on the running game version against ProLeak's local
    server (the player's commands, at the times the official server ran them) and saves a report
    of where the two differ, as a JSON file where the player chooses. The menu shows which game it
    is replaying; a large 4v4 game takes several seconds. The report names no player and holds no
    account id. For each game it holds the map, queue, game and ProLeak versions, the recorder's
    slot, result and waves, then the replay harness's comparison: spawns, unit ids, hides,
    movement, waves, timers and the recorder's resources, each with its counts, first divergence
    and a breakdown by unit type and owner, and the client messages the server does not take yet.
    A game of another game version, or one whose replay fails, is listed with why.

**Share debug games**
:   Saves a zip of every official game captured (the game being captured stays out) where the
    player chooses. These files hold the players' names and account ids.

**Clear**
:   Removes every debug game but the one being captured, after asking.

Only the recorder's lane plays the same commands in a replay: in a game with other players their
lanes differ by design. [`tools/debug-report.py`](../tools/debug-report.py) sums shared reports:
per area how many games diverge and their first divergence, the recorder's own lane's divergent
unit types, the client messages not taken, and the games skipped.

### The capture format

Each capture holds one JSON object per line:

| Line | Holds |
|---|---|
| `header` | The game version, map, queue type, the local player's slot, the slot ids, the ProLeak version, whether the game ran on the local server, and the builder of each legion. |
| one per message | From the server or the client: `t` (milliseconds since the server's welcome), `frame`, `tick` (the client's estimate of the server clock), `from` (`server` or `client`), `tag`, `subject`, `name` and the decoded `msg`. |
| `footer` | Written when the player leaves the game, the connection ends or the game quits: the result, the highest wave and the number of lines dropped. A file without one was cut short. |

The session ticket the client sends is a credential: its line keeps an empty `msg`. A
thirty-wave game makes a file of about 50 MB.

!!! warning "Captures hold account ids and names"

    [`tools/scrub-capture.py`](../tools/scrub-capture.py) replaces them with placeholders (`P1`,
    `name1`) and can cut a tick range. Run it before sharing a capture or a slice of one.

## Drift dumps

`drift_dump: true` fingerprints every game member and message ProLeak depends on again at
startup, whatever the game files' hashes say, and writes those whose print differs from the
build's to `ProLeak/logs/drift-dump.txt`, each with the lines behind every hash. The check adds
about a second to startup.
