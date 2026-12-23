---
icon: material/lightning-bolt
---

# Handling events

Plugins react to the game through events. A handler is a function decorated with `@on` that
receives an event each time it occurs.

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

1. A pre handler runs before the game handles the event. `priority=10` makes it run before lower
    priority handlers.
2. The game never shows the message, and post handlers never see it.
3. A post handler (the default) runs after the game handles the event, with its final values.

[Game events](api/events.md) lists all game events with their tags, fields and examples.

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

Higher priority handlers run first. Handlers with the same `priority` run in plugin load order.
`proleak.off(fn)` removes all subscriptions for `fn`.

## Only some dispatches

Pass field values to `@on` to receive only events that match those values:

```python
from proleak import on, ui


@on("phase.changed", phase="build")
def build(ev):
    ui.toast(f"Build for wave {ev.wave}")
```

For player or unit fields, pass the object or its slot or ID. `mine=True` matches events for the
local player ([`world.me()`](world.md)), checking `sender`, then `player`, then `owner`. For
example, `@on("mercenary.sent", mine=True)` matches mercenaries you send, and
`@on("mercenary.sent", target=world.me())` matches those sent to you. Unknown fields or invalid
values (`phase=3`) raise `ValueError` during handler registration, so errors appear when the
plugin loads. `modes.on` supports the same filtering for server events
(`@modes.on("lane.cleared", lane=1)`).

Some events have no pre phase because the game has already handled them when ProLeak detects them:

- the `unit.*` events other than `unit.selling`, `unit.downgrading` and `unit.trained`
- the `input.*` events
- `fighter.died`, `purchase.failed`, `mode.told` and the [world](world.md#events-with-objects)
  events

Subscribing to one of these with `pre=True` raises `PostOnlyEvent`.

!!! warning "Raw messages need a capability"

    Editing or cancelling raw network messages (`net.in.*` or `net.out.*`) requires the
    `actions` capability, available only in local games. Game events work on all servers: pre
    handlers can edit or cancel the player's own requests and incoming server events. See
    [Plugin permissions](plugin-permissions.md).

## Edited requests

Pre handlers can edit player requests such as hires, sales and chat messages in any game.
ProLeak verifies that the game client could send the edited request at that moment (the
mercenary is in the shop, the units belong to you, the spell is available). Invalid edits raise
`EditRefused`, and the original request is sent unchanged.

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

Each click sends one request, and edits affect only its fields. [Game events](api/events.md)
describes the allowed values for each field. Read-only fields retain their original values.

Incoming server events (`wave.started`, `chat.received`, `ping.received` and other events with a
pre phase) can be edited without this check. These edits affect only the local client and are
never sent to the server.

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

Curated fields representing players, units, teams, legion spells or playstyles return
[world](world.md) objects. Use `ev.player.name` and `ev.unit.hp` directly.

!!! warning "Keep values, never the event"

    `ev` is valid only while the handler runs. Accessing it later raises `EventExpired`. Copy
    any values you need to keep.

## Kinds of events

| Kind | Names | Across game updates |
|---|---|---|
| [Game events](api/events.md) | chat, the game and its waves, units, the [world](world.md) events, [purchases, signals and pings](player-actions.md), input | Names and fields stay the same. |
| Incoming network messages | `net.in.<Message>`: each message the server sends | Depend on the game's message classes and change with them. |
| Outgoing network messages | `net.out.<Message>`: each message the client sends | The same. |

!!! tip

    Prefer game events for compatibility with game updates.

## Errors

All exceptions below are in `proleak.errors`.

| Exception | Raised when |
|---|---|
| `ReadOnlyField` | Writing a field that is read-only, or any field in a post handler. |
| `NotCancellable` | Cancelling an event that cannot be cancelled, or from a post handler. |
| `FieldTypeError` | Writing a value of the wrong type or out of range. |
| `EditRefused` | Editing a request that the game client could not send at that moment, or one ProLeak cannot validate on this version. The original request is sent unchanged. |
| `EventExpired` | Using `ev` after its dispatch ended. |
| `NotAllowedHere` | The current server kind does not allow the capability (see [Plugin permissions](plugin-permissions.md)). |
| `UnknownEvent` | Subscribing to a name that is not an event. |
| `EventUnavailable` | The event is disabled on this game version because its game hook is missing or its dependencies changed. |
| `FeatureUnavailable` | A feature (`world`, `camera`, `chat`...) is disabled on this game version because its dependencies changed. |
| `ActionUnavailable` | A player action's game calls changed on this game version. A `FeatureUnavailable`. |
| `AdvancedUnavailable` | The game type referenced by an advanced call changed on this game version. A `FeatureUnavailable`. |
| `PostOnlyEvent` | Subscribing with `pre=True` to an event that has no pre phase. |
| `WrongThread` | Calling a main-thread API from another thread. |
| `BlockingCallOnMainThread` | Sleeping, waiting or blocking on a socket from a main-thread handler. |
| `PluginTimeout` | A handler ran for more than 2 s and was stopped. Derives from `BaseException`. |

[Game updates](game-updates.md) explains when events and features are disabled.
