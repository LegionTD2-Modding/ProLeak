---
icon: material/shield-check
---

# Plugin permissions

What a plugin can do depends on the game you are in:

- In official games (matchmade, against bots, custom lobbies), a plugin can watch the game and
  change what you see. It can read events and the game state, build UI, play sounds, move the
  camera, split the screen and answer chat commands.
- In [local games](local-games.md), a plugin can also act for you (anything that reaches the game
  server: purchases, orders, chat), change cosmetics and use the game's classes directly.

Every call that needs more than watching checks the game first. A refused call raises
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

ProLeak checks the kind again each time a game server welcomes it, and goes back to `unknown`
when it disconnects. A queue type ProLeak does not know counts as `unknown`.

## Capabilities

| Capability | Allows | menu | official, unknown | local |
|---|---|:-:|:-:|:-:|
| `observe` | Events, editing and cancelling game events, including this player's [requests](player-actions.md) (each edit is checked against what the game's client could send), UI, sounds, the camera (moves, unit views, split-screen panes), selecting units, the game's [assets](assets.md) other than cosmetics, reading the game | :material-check:{ .pl-yes title="yes" } | :material-check:{ .pl-yes title="yes" } | :material-check:{ .pl-yes title="yes" } |
| `actions` | Requests a plugin sends on its own, and raw messages: editing or cancelling `net.in.*` and `net.out.*`, `actions.*`, `chat.send(text)`, and `advanced.patch` | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |
| `cosmetics.modify` | Editing cosmetic fields and messages, and the [assets](assets.md#cosmetics) players buy | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |
| `raw.access` | `advanced.type` | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |

Plugins can edit and cancel chat commands and the curated chat events in every game, so
commands work in official games too.

## Cosmetics

Skins, avatars, monuments and other looks that players buy or earn are cosmetics. Through
[`proleak.assets`](assets.md#cosmetics), a plugin can use the models, effects and sounds players
buy in local games only. They go back to the game's own when you leave the game. The game's other
assets work everywhere. [src/ProLeak.Core/Net/cosmetics.yml](../src/ProLeak.Core/Net/cosmetics.yml)
lists the cosmetic messages, fields and game types. Outside local games, those fields are
read-only, and plugins cannot edit or cancel those messages.

## Approved plugins

ProLeak's API refuses what these permissions forbid. The approved plugin list refuses any plugin
that tries to work around them.
