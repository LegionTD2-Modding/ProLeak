---
icon: material/wrench
---

# Developer options

These settings in `ProLeak/config/proleak.yml` apply only in developer mode (`dev: true`, see
[Settings](settings.md#developer-mode)). Use them when developing ProLeak or its local server.

| Key | Meaning |
|---|---|
| `capture` | Capture each game in full detail (see below). Enabled unless `false`. Change it with **Record debug games** in `Mods > Advanced`. |
| `drift_dump` | Log game members that differ from the build at each startup (see below). |
| `authority`, `releases`, `release_key` | Point installs and updates at local files. See [Testing an install locally](publishing.md#testing-an-install-locally). |

In developer mode, a [recording](replay-your-games.md) also contains the decoded line of each
message.

## Debug games

In developer mode, ProLeak captures each game to
`ProLeak/captures/<date>-<time>-<game id>.jsonl` unless `capture: false`. Captures are separate
from [recordings](replay-your-games.md): clearing either does not affect the other. Local games
and replay sessions are also captured and marked as local games. **Record debug games** under
**Developer mode** in `Mods > Advanced` enables or disables capture from the next game. When
enabled, it shows the total number of captures, the number of official games and the disk space
used. Counting runs outside the game frame, so the menu briefly shows "Counting the debug
games...". It has three buttons:

**Share report**
:   Replays official games captured on the current game version against ProLeak's local server,
    using the player's commands at their original execution times. Saves a JSON comparison
    report to the chosen location. The menu shows which game is being replayed. A large 4v4 game
    takes several seconds. The report contains no player names or account IDs. For each game, it
    includes the map, queue, game and ProLeak versions, recorder's slot, result and waves. It
    compares spawns, unit IDs, hides, movement, waves, timers and the recorder's resources, with
    counts, first differences and breakdowns by unit type and owner. It also lists unsupported
    client messages. Games from other versions and failed replays are listed with the reason
    they were skipped.

**Share debug games**
:   Saves a ZIP of all completed official game captures to the chosen location. These files
    contain player names and account IDs.

**Clear**
:   Deletes all captures except the current one after confirmation.

Only the recorder's lane repeats the original commands. Other players' lanes differ by design.
[`tools/debug-report.py`](../tools/debug-report.py) summarizes shared reports: the number of
differing games and first differences by category, differing unit types in the recorder's lane,
unsupported client messages and skipped games.

### The capture format

Each capture holds one JSON object per line:

| Line | Holds |
|---|---|
| `header` | The game version, map, queue type, the local player's slot, the slot ids, the ProLeak version, whether the game ran on the local server, and the builder of each legion. |
| one per message | From the server or the client: `t` (milliseconds since the server's welcome), `frame`, `tick` (the client's estimate of the server clock), `from` (`server` or `client`), `tag`, `subject`, `name` and the decoded `msg`. |
| `footer` | Written when the player leaves the game, the connection ends or the game quits: the result, the highest wave and the number of lines dropped. A file without one was cut short. |

The client's session ticket is a credential, so its line contains an empty `msg`. A game lasting
thirty waves produces a file of about 50 MB.

!!! warning "Captures hold account ids and names"

    [`tools/scrub-capture.py`](../tools/scrub-capture.py) replaces them with placeholders (`P1`,
    `name1`) and can extract a range of ticks. Run it before sharing all or part of a capture.

## Drift dumps

`drift_dump: true` recalculates fingerprints for every game member and message ProLeak depends
on at startup, regardless of the game file hashes. It writes any differences from the build to
`ProLeak/logs/drift-dump.txt`, including the lines used to calculate each hash. The check adds
about one second to startup.
