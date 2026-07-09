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

## Captures

`capture: true` records each game to `ProLeak/captures/<date>-<time>-<game id>.jsonl`, one JSON
object per line:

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

## Performance figures

`perf: true` measures every frame of a game or a replay:

- the frame time, the main and render thread times, the GPU time when the driver reports it;
- Unity's render counters (batches, SetPass calls, draw calls, triangles, shadow casters) and the
  memory the frame allocated;
- the time the game spends in its update, its snapshot, its logic, its network code, its HUD,
  its health bars and their canvases;
- the time every camera takes to render, and ProLeak's own time, split by part (plugins, the
  interface, the world read, assets, panes, the rest, and its late update);
- each step of Unity's player loop, summed by phase and by kind (scripts, animation, particles,
  skinning, canvases, rendering, presenting, physics), and the time outside the loop;
- once a second, how many units, health bars, bar canvases and realtime lights the scene holds
  (that frame's times are left out). Baked lights are left out of the count: they cost nothing
  as a frame renders.

Frames group by wave, phase (build or fight) and view (standard or overview). When a group ends,
the log gets a `PERF` line with its frame count, each time's p50/p95/p99 and each count's average
and maximum. Every frame goes to `ProLeak/logs/perf-<date>-<time>.csv`, one row per frame.

The measuring hooks cost a little time of their own.

## Drift dumps

`drift_dump: true` fingerprints every game member and message ProLeak depends on again at
startup, whatever the game files' hashes say, and writes those whose print differs from the
build's to `ProLeak/logs/drift-dump.txt`, each with the lines behind every hash. The check adds
about a second to startup.
