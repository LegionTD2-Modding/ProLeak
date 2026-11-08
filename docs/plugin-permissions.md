---
icon: material/shield-check
---

# Plugin permissions

ProLeak decides what a plugin may do from the game you are in:

- In official games (matchmade, against bots, custom lobbies), a plugin watches the game and
  changes what this computer shows: it reads events and the game state, builds UI, plays sounds,
  moves the camera, splits the screen and answers chat commands.
- In [local games](local-games.md), a plugin may also act for the player (anything that reaches
  the game server: purchases, orders, chat), change cosmetics and reach the game's classes
  directly.

Each call that needs more than watching checks the game first, and a refused call raises
`NotAllowedHere`.

## Server kinds

`proleak.server.kind` names the game you are in:

| Kind | Decided by |
|---|---|
| `menu` | No game server connection. |
| `official_ranked` | A matchmade queue: Normal, Casual, CasualNoob, Classic, ClassicNoob, ClassicSortaNoob, Arcade, QuickMatch, Challenge. |
| `official_casual` | Games against bots, custom lobbies, practice, sandbox and PvE. |
| `local` | A direct connection to a host whose welcome carries a build id starting with `proleak-local:`. |
| `unknown` | Anything else, including the time between connecting and the server's welcome. |

ProLeak decides again on every welcome from a game server and resets to `unknown` on every
disconnect. A queue type it does not know is `unknown`.

## Capabilities

| Capability | Allows | menu | official, unknown | local |
|---|---|:-:|:-:|:-:|
| `observe` | Events, editing incoming messages and game events, UI, sounds, the camera (moves, unit views, split-screen panes), selecting units, the game's [assets](assets.md) other than cosmetics, reading the game | :material-check:{ .pl-yes title="yes" } | :material-check:{ .pl-yes title="yes" } | :material-check:{ .pl-yes title="yes" } |
| `actions` | What reaches the game server: editing or cancelling `net.out.*` and this player's [purchases, send mode, signals, pings and emotes](player-actions.md), `actions.*`, `chat.send(text)`; and `advanced.patch` | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |
| `cosmetics.modify` | Editing cosmetic fields and messages, and the [assets](assets.md#cosmetics) players buy | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |
| `raw.access` | `advanced.type` | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |

Chat commands and the curated chat events can be edited and cancelled everywhere, so
commands work in official games too.

## Cosmetics

Skins, avatars, monuments and other paid or earned looks are cosmetic. Through
[`proleak.assets`](assets.md#cosmetics), the models, effects and sounds players buy work on a local
server only, and go back to the game's own when the player leaves it; the game's other assets work
everywhere. [src/ProLeak.Core/Net/cosmetics.yml](../src/ProLeak.Core/Net/cosmetics.yml) lists the
cosmetic messages, fields and game types. Outside local servers those fields are read-only and those
messages cannot be edited or cancelled. [Events](events/index.md) marks every cosmetic event and
field.

## A policy boundary

!!! danger "The API enforces these permissions; the approved list covers the rest"

    ProLeak's API refuses what these permissions refuse. Plugins share the game's process, so
    Python's `ctypes` or a separate BepInEx plugin can still reach the game's memory. Plugin
    modules cannot import `clr` or `Python.Runtime` directly, and the approved plugin list
    refuses plugins that work around the permissions.
