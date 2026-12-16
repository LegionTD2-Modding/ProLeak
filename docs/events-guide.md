---
icon: material/lightning-bolt
---

# Handling events

A plugin reacts to the game through events. A handler is a function decorated with `@on`, called
with the event each time it happens.

```python
from proleak import on


@on("chat.received", pre=True, priority=10)  # (1)!
def hide_spam(ev):
    if "free gold" in ev.text:
        ev.cancel()  # (2)!


@on("unit.spawned")  # (3)!
def spawned(ev):
    print(ev.unit, ev.type, ev.owner)
```

1. A pre handler runs before the game acts. `priority=10` runs it before handlers of a lower
    priority.
2. The game never shows the message, and post handlers never see it.
3. A post handler (the default) runs after the game acted, with the final values.

[Game events](api/events.md) lists every game event with its tags, its fields and an example.

## Before and after the game acts

| Phase | Subscribe with | The handler may |
|---|---|---|
| pre | `@on(name, pre=True)` | change editable fields, cancel the event |
| post (default) | `@on(name)` | read the final values. It never sees a cancelled event |

```mermaid
sequenceDiagram
  participant G as Game
  participant P as Pre handlers
  participant Q as Post handlers
  G->>P: the event, highest priority first
  alt a pre handler cancels
    P-->>G: the game skips its own handling
  else
    P-->>G: edited fields
    G->>G: acts on the event
    G->>Q: the final values
  end
```

Higher `priority` runs first, and ties go by plugin load order. `proleak.off(fn)` removes the
subscriptions of `fn`.

## Only some dispatches

Field values given to `@on` keep the dispatches whose fields hold them, and leave the others out:

```python
from proleak import on, ui


@on("phase.changed", phase="build")
def build(ev):
    ui.toast(f"Build for wave {ev.wave}")
```

A field that names a player or a unit takes the object, or its slot or id. `mine=True` keeps the
dispatches of the player this client controls ([`world.me()`](world.md)): those whose `sender`,
else `player`, else `owner` is that player, so `@on("mercenary.sent", mine=True)` hears the
mercenaries you send and `@on("mercenary.sent", target=world.me())` those sent at you. A field the
event does not have, or a value it never holds (`phase=3`), raises `ValueError` as the handler
registers, so the mistake shows when the plugin loads. `modes.on` takes server event fields the
same way (`@modes.on("lane.cleared", lane=1)`).

Some events have no pre phase, because the game has already acted when ProLeak sees them:

- the `unit.*` events other than `unit.selling`, `unit.downgrading` and `unit.trained`
- the `input.*` events
- `fighter.died`, `purchase.failed`, `mode.told` and the [world](world.md#events-with-objects)
  events

Subscribing to one of these with `pre=True` raises `PostOnlyEvent`.

!!! warning "Raw messages need a capability"

    Editing or cancelling a raw network message (`net.in.*` or `net.out.*`) needs the `actions`
    capability, which only local games allow. The game events work in every game: a pre handler
    can edit or cancel the player's own requests and the events the server sends. See [Plugin
    permissions](plugin-permissions.md).

## Edited requests

A pre handler can edit the requests the player sends, such as a hire, a sale or a chat line, in
every game. ProLeak checks each edit against what the game's own client could send at that
moment: the mercenary is in the shop, the units are yours, the spell is on offer. A refused edit
raises `EditRefused`, and the request leaves as the player clicked it.

```python
from proleak import on
from proleak.errors import EditRefused


@on("spell.choosing", pre=True)
def prefer_allowance(ev):
    try:
        ev.spell = "allowance_powerup_id"
    except EditRefused:
        pass  # not on offer, so the clicked spell goes out
```

One click sends one request, and an edit changes only its fields. The entry of each field in
[Game events](api/events.md) says what an edit may hold. Fields marked read-only stay as the game
filled them.

The events the server sends (`wave.started`, `chat.received`, `ping.received` and the others with
a pre phase) take edits without that check. An edit there changes what this client shows, and
the server never sees it.

## The event object

| Member | Meaning |
|---|---|
| `ev.<field>` | Each field of the event, as listed in [Game events](api/events.md). A pre handler can assign the editable fields. |
| `ev.name` | The event name, such as `unit.spawned`. |
| `ev.pre` | True in the pre phase. |
| `ev.cancelled` | True once a pre handler cancelled it. |
| `ev.cancel()` | Cancels the event: the remaining pre handlers and the game's own handling are skipped (pre phase only). |
| `ev.frame` | The Unity frame number of the dispatch. |
| `ev.net_ticks` | The game's network time of the dispatch, in 100 ns ticks (0 for events that carry none). |
| `ev.fields()` | Every field, as a dict. |

A curated field that names a player, unit, team, legion spell or playstyle arrives as the
[world](world.md) object, so `ev.player.name` and `ev.unit.hp` work directly.

!!! warning "Keep values, never the event"

    `ev` is valid only during the call. Using it later raises `EventExpired`, so copy the values
    you need instead.

## Kinds of events

| Kind | Names | Across game updates |
|---|---|---|
| [Game events](api/events.md) | chat, the game and its waves, units, the [world](world.md) events, [purchases, signals and pings](player-actions.md), input | Names and fields stay the same. |
| Incoming network messages | `net.in.<Message>`: each message the server sends | Follow the game's message classes and change with them. |
| Outgoing network messages | `net.out.<Message>`: each message the client sends | The same. |

!!! tip

    Prefer the game events: a plugin built on them keeps working when the game updates.

## Errors

Each of them is in `proleak.errors`.

| Exception | Raised when |
|---|---|
| `ReadOnlyField` | Writing a field that is read-only, or any field in a post handler. |
| `NotCancellable` | Cancelling an event that cannot be cancelled, or from a post handler. |
| `FieldTypeError` | Writing a value of the wrong type or out of range. |
| `EditRefused` | Editing a request into one the game's own client could not send now, or one ProLeak cannot check on this game version. The request leaves unedited. |
| `EventExpired` | Using `ev` after its dispatch ended. |
| `NotAllowedHere` | The current server kind does not allow the capability (see [Plugin permissions](plugin-permissions.md)). |
| `UnknownEvent` | Subscribing to a name that is not an event. |
| `EventUnavailable` | The event is off on this game version: its game hook is missing, or what it reads changed. |
| `FeatureUnavailable` | A ProLeak feature (`world`, `camera`, `chat`...) is off on this game version because what it uses changed. |
| `ActionUnavailable` | A player action's game calls changed on this game version. A `FeatureUnavailable`. |
| `AdvancedUnavailable` | The game type an advanced call names changed on this game version. A `FeatureUnavailable`. |
| `PostOnlyEvent` | Subscribing with `pre=True` to an event that has no pre phase. |
| `WrongThread` | Calling a main-thread API from another thread. |
| `BlockingCallOnMainThread` | Sleeping, waiting or blocking on a socket from a main-thread handler. |
| `PluginTimeout` | A handler ran past its budget. Derives from `BaseException`. |

[Game updates](game-updates.md) explains when events and features turn off.
