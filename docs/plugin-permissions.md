---
icon: material/shield-check
---

# Plugin permissions

What a plugin can do depends on the game you are in:

- In official games (matchmaking, games against bots and custom lobbies), plugins can observe
  the game and change what you see. They can read events and game state, build UI, play sounds,
  move the camera, split the screen and respond to chat commands.
- In [local games](local-games.md), plugins can also act on your behalf (send purchases, orders
  and chat to the server), change cosmetics and access game classes directly.

Calls that require additional permissions check the server type first and raise `NotAllowedHere`
if they are not allowed.

## Server kinds

`proleak.server.kind` identifies the current server type:

| Kind | Decided by |
|---|---|
| `menu` | No game server connection. |
| `official_ranked` | A matchmade queue: Normal, Casual, CasualNoob, Classic, ClassicNoob, ClassicSortaNoob, Arcade, QuickMatch, Challenge. |
| `official_casual` | Games against bots, custom lobbies, practice, sandbox and PvE. |
| `local` | A direct connection to a host whose welcome carries a build id starting with `proleak-local:`. |
| `unknown` | Anything else, including the time between connecting and the server's welcome. |

ProLeak checks the server type on each welcome message and resets it to `unknown` on disconnect.
Unrecognized queue types also count as `unknown`.

## Capabilities

| Capability | Allows | menu | official, unknown | local |
|---|---|:-:|:-:|:-:|
| `observe` | Events, editing and cancelling game events, including this player's [requests](player-actions.md) (each edit is checked against what the game's client could send), UI, sounds, the camera (moves, unit views, split-screen panes), selecting units, the game's [assets](assets.md) other than cosmetics, reading the game | :material-check:{ .pl-yes title="yes" } | :material-check:{ .pl-yes title="yes" } | :material-check:{ .pl-yes title="yes" } |
| `actions` | Requests a plugin sends on its own, and raw messages: editing or cancelling `net.in.*` and `net.out.*`, `actions.*`, `chat.send(text)`, and `advanced.patch` | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |
| `cosmetics.modify` | Editing cosmetic fields and messages, and the [assets](assets.md#cosmetics) players buy | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |
| `raw.access` | `advanced.type` | :material-close:{ .pl-no title="no" } | :material-close:{ .pl-no title="no" } | :material-check:{ .pl-yes title="yes" } |

Plugins can edit and cancel chat commands and curated chat events on any server, including
official servers.

## Cosmetics

Cosmetics include skins, avatars, monuments and other visual items players buy or earn. Plugins
can use purchased models, effects and sounds through [`proleak.assets`](assets.md#cosmetics) in
local games only. These assets return to their defaults when you leave the game. Other game
assets work everywhere.
[src/ProLeak.Core/Net/cosmetics.yml](../src/ProLeak.Core/Net/cosmetics.yml) lists the cosmetic
messages, fields and game types. Outside local games, these fields are read-only and plugins
cannot edit or cancel these messages.

## Approved plugins

The ProLeak API enforces these permissions. Plugins that try to bypass them are rejected from
the approved list.
