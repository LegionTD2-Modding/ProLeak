# Server rules

What a plugin may do depends on the server the game is connected to. ProLeak works out the
server kind, and each call that needs a capability checks it. A refused call raises
`NotAllowedHere`.

## Server kinds

`proleak.server.kind` is one of:

| Kind | Decided by |
|---|---|
| `menu` | No game server connection. |
| `official_ranked` | A matchmade queue: Normal, Casual, CasualNoob, Classic, ClassicNoob, ClassicSortaNoob, Arcade, QuickMatch, Challenge. |
| `official_casual` | Games against bots, custom lobbies, practice, sandbox and PvE. |
| `local` | A direct connection to a host whose welcome carries a build id starting with `proleak-local:`. |
| `unknown` | Anything else, including the time between connecting and the server's welcome. |

ProLeak decides again on every welcome from a game server and resets to `unknown` on every
disconnect. A queue type it does not know is `unknown`, and `unknown` has the rights of
`official_ranked`.

## Capabilities

| Capability | Allows | menu | ranked, unknown | casual | local |
|---|---|---|---|---|---|
| `observe` | Events, editing incoming messages and game events, UI, sounds, reading the game | yes | yes | yes | yes |
| `actions` | Editing or cancelling `net.out.*` and this player's [purchases, send mode, signals, pings and emotes](player-actions.md), `actions.*`, `chat.send(text)`, camera moves, `advanced.patch` | no | no | yes | yes |
| `cosmetics.modify` | Editing cosmetic fields and messages | no | no | no | yes |
| `raw.access` | `advanced.type` | no | no | no | yes |

Chat commands and the curated chat events can be edited and cancelled everywhere, so
commands work in ranked games too.

## Cosmetics

Skins, avatars, monuments and other paid or earned looks are cosmetic.
[src/ProLeak.Core/Net/cosmetics.yml](../src/ProLeak.Core/Net/cosmetics.yml) lists the
cosmetic messages, fields and game types. Outside local servers those fields are read-only,
those messages cannot be edited or cancelled, and `advanced.patch` refuses the listed types
and methods. [Events](events/index.md) marks every cosmetic event and field.

## A policy boundary

ProLeak's API refuses what the rules refuse. Plugins share the game's process, so Python's
`ctypes` or a separate BepInEx plugin can still reach the game's memory. Plugin modules cannot
import `clr` or `Python.Runtime` directly, and the approved plugin list refuses plugins that
work around the rules.
