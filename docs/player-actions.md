---
icon: material/cursor-default-click
---

# Purchases, signals and pings

These events cover player requests (mercenaries, workers, king upgrades, Upgrade Supply and
mercenary send modes), purchases rejected by the client, and signals, pings and emotes. Fields
representing players or units return [world](world.md) objects. `ev.info` returns the unit
type's data record.

```python
from proleak import log, on, ui

@on("mercenary.buying", pre=True)
def no_snails(ev):
    if ev.info.name == "Snail":
        ev.cancel()  # (1)!

@on("purchase.failed")
def short(ev):
    if ev.reason == "mythium":
        ui.toast(f"Not enough mythium for {ev.type}", header="Shop")
```

1. The hire request is cancelled before it is sent. Cancellation works in every game.

## Player requests

The game checks gold, mythium, food, cooldown and stock before sending a purchase request. Each
click triggers either a request event below when the request is sent, or `purchase.failed` if
the client rejects it.

| Event | Fields | Raised when |
|---|---|---|
| `mercenary.buying` | `player`, `type`, `builder`, `queued`, `from_queue` | A mercenary is hired, queued, or sent from the queue |
| `worker.buying` | `player`, `type`, `builder`, `queued` | A worker is trained or queued |
| `king.upgrading` | `player`, `upgrade`, `research`, `level`, `queued` | A king upgrade is bought or queued |
| `upgrade.buying` | `player`, `research`, `level` | Another upgrade is bought (Upgrade Supply) |
| `roll.rerolling` | `player`, `research`, `level` | The player rerolls their fighter choices (Mastermind) |
| `unit.selling` | `player`, `units` | Placed fighters are sold |
| `unit.downgrading` | `player`, `units` | Placed fighters are downgraded, in the build phase of their upgrade |
| `spell.choosing` | `player`, `spell`, `sub_spell` | A legion spell is chosen |
| `spell.placing` | `player`, `spell`, `unit` | The chosen legion spell is put on a fighter |
| `spell.undoing` | `player`, `spell`, `unit` | A legion spell is removed from its fighter (only during the build phase in which it was placed) |
| `mastermind.choosing` | `player`, `mastermind`, `fighters`, `excluded` | A Mastermind playstyle is selected, including chosen Lock-in fighters and excluded Megamind playstyles |
| `ability.using` | `player`, `order`, `ability`, `units` | Units are ordered to use any other ability. `order` is the game's order name in snake case |
| `purchase.cancelled` | `player`, `kind`, `type`, `research`, `builder` | A queued purchase or a worker in training is cancelled |
| `send_mode.changing` | `player`, `mode` | The player switches the send mode: `save`, `income` (auto mercs) or `power` (auto power) |
| `signal.sending` | `player`, `key`, `type`, `research`, `amount`, `args` | The player signals teammates (see below) |
| `ping.sending` | `player`, `kind`, `x`, `z` | The player pings the map |
| `emote.sending` | `player`, `emote` | The player plays an emote |

`queued` is True when a purchase is queued until it becomes affordable. `level` is the resulting
upgrade level. `upgrade` is `attack`, `regen` or `spell`.

!!! note

    The game's data refers to upgrades as *research*. The `research` field contains the ID, such
    as `king_attack_research_id` or `upgrade_supply_research_id`.

All these events have pre and post phases. A pre handler can cancel the request before it
reaches the server, or edit fields marked editable in [Game events](api/events.md), such as the
`type` of `mercenary.buying`. ProLeak checks whether the game client could send the edited
request and raises `EditRefused` otherwise (see
[Edited requests](events-guide.md#edited-requests)). Cancellation and validated edits work on
all servers, including official servers (see [Plugin permissions](plugin-permissions.md)).

## Refused purchases

`purchase.failed` fires when the client rejects a purchase before sending a request. It has no
pre phase.

| Field | Meaning |
|---|---|
| `player` | This player |
| `kind` | `fighter` (placing or upgrading), `mercenary`, `worker`, `king_upgrade` or `upgrade` |
| `type` | The unit type, or `""` for an upgrade |
| `research` | The upgrade's id, or `""` for a unit |
| `reason` | `gold`, `mythium`, `food`, `cooldown`, `out_of_stock`, `queue_full`, `max_level`, `already_researched`, `already_built`, `unit_type`, `hp`, `mana` or `invalid` |

## Server events

| Event | Fields | Raised when |
|---|---|---|
| `send_mode.changed` | `player`, `mode`, `preview` | The server confirms a player's send mode. `preview` lists the mercenaries it will send |
| `signal.received` | `player`, `key`, `type`, `research`, `amount`, `args` | A teammate's signal or an echo of your own signal arrives from the server |
| `ping.received` | `player`, `kind`, `x`, `z` | Another player's map ping arrives. `player` is None for game-generated pings, such as the `warning` sent to a leaking team |
| `emote.received` | `player`, `emote` | An emote arrives |

Cancelling a signal, ping or emote hides it only on the local client, regardless of server type.
Edits also affect only the local client and are never sent to the server. `send_mode.changed`
cannot be cancelled.

## Signals

Use ++right-button++ or ++alt+left-button++ on a HUD element to signal teammates about it (for
example, a mercenary to hire, a worker or king upgrade to buy, or a player's gold on the
scoreboard). The game sends these signals as team chat messages. Plugins receive them as
`signal.sending` and `signal.received`, not as `chat.send` or `chat.received`.

`key` identifies the signal, such as `wants_to_hire`, `wants_to_hire_need_mythium`,
`wants_to_train`, `wants_to_research` or `ping_player_gold`. For a "wants to" signal, `type` or
`research` identifies the requested item. `amount` is the missing gold or mythium (0 if
affordable). `args` contains the raw signal arguments.

```python
@on("signal.received")
def plan(ev):
    if ev.key.startswith("wants_to_hire"):
        merc = ev.info.name if ev.info else ev.type
        log.info(f"{ev.player.name} wants to send {merc}")
```

## Pings

`kind` is `regular`, `on_my_way`, `target`, `warning`, `question`, `help`, `regular_ground`,
`checkmark`, `reached_king` or `leaked_them`. `x` and `z` are the map position.
