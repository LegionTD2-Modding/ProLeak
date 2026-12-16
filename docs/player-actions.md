---
icon: material/cursor-default-click
---

# Purchases, signals and pings

These events cover what the player asks the server for (mercenaries, workers, king upgrades,
Upgrade Supply, the mercenary send mode), what the game refuses before asking, and the
signals, pings and emotes players send each other. Fields that name a player or a unit arrive
as [world](world.md) objects, and `ev.info` gives the data record of a unit type.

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

1. The hire is never sent. Cancelling works in every game.

## Player requests

The game checks a purchase (gold, mythium, food, cooldown, stock) before it sends anything, so
each click raises either the request event below, as the request leaves for the server, or
`purchase.failed` when the game refused it.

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
| `spell.undoing` | `player`, `spell`, `unit` | The legion spell is taken back off its fighter (only in the build phase it was placed in) |
| `mastermind.choosing` | `player`, `mastermind` | A Mastermind playstyle is chosen |
| `ability.using` | `player`, `order`, `ability`, `units` | Units are ordered to use any other ability. `order` is the game's order name in snake case |
| `purchase.cancelled` | `player`, `kind`, `type`, `research`, `builder` | A queued purchase is taken back out of the queue, or a worker in training is cancelled |
| `send_mode.changing` | `player`, `mode` | The player switches the send mode: `save`, `income` (auto mercs) or `power` (auto power) |
| `signal.sending` | `player`, `key`, `type`, `research`, `amount`, `args` | The player signals teammates (see below) |
| `ping.sending` | `player`, `kind`, `x`, `z` | The player pings the map |
| `emote.sending` | `player`, `emote` | The player plays an emote |

`queued` is True when the purchase goes into the queue, to be bought once it is affordable.
`level` is the level the upgrade reaches. `upgrade` is `attack`, `regen` or `spell`.

!!! note

    The game's data calls every upgrade a *research*: the `research` field holds that id, such
    as `king_attack_research_id` or `upgrade_supply_research_id`.

Each of these has a pre and a post phase. A pre handler may cancel the request, which keeps it
from reaching the server. It may also edit the fields that [Game events](api/events.md) leaves
unlocked, such as the `type` of `mercenary.buying`. ProLeak checks each edit against what the
game's client could send and raises `EditRefused` when it could not (see [Edited
requests](events-guide.md#edited-requests)). Cancelling and checked edits work in every game,
official games included (see [Plugin permissions](plugin-permissions.md)).

## Refused purchases

`purchase.failed` fires when the game refuses a purchase the player clicked, before anything is
sent. It has no pre phase.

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
| `signal.received` | `player`, `key`, `type`, `research`, `amount`, `args` | A signal arrives: a teammate's, or this player's own as the server echoes it back |
| `ping.received` | `player`, `kind`, `x`, `z` | Another player's map ping arrives. `player` is None for the game's own pings, such as the `warning` it sends a team that leaks |
| `emote.received` | `player`, `emote` | An emote arrives |

Cancelling a signal, ping or emote hides it on this client only, on every server kind. An edit
changes what this client shows, and the server never sees it.
`send_mode.changed` cannot be cancelled.

## Signals

++right-button++ or ++alt+left-button++ on a HUD element tells teammates about it: a mercenary to
hire, a worker or a king upgrade to buy, a player's gold on the scoreboard. The game sends the
signal as a team chat line, so it reaches plugins as `signal.sending` and `signal.received`, never
as `chat.send` or `chat.received`.

`key` says what the signal means, for example `wants_to_hire`, `wants_to_hire_need_mythium`,
`wants_to_train`, `wants_to_research` or `ping_player_gold`. For a "wants to" signal, `type`
or `research` names what it is about and `amount` is the gold or mythium still missing (0 when
none is). `args` holds the signal's raw arguments.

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
