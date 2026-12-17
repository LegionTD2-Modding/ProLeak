---
icon: material/update
---

# Game updates

If the game updates before ProLeak, ProLeak checks the game code it depends on against the
version it was built for. It disables changed features. Everything else works normally.

| Using a disabled feature | Raises |
|---|---|
| Subscribing to an event | `EventUnavailable` |
| Calling an action | `ActionUnavailable` |
| Calling a feature (`world`, `camera`, `chat`...) | `FeatureUnavailable` |

Each exception describes what changed. You can manually enable a changed feature in
`Mods > About > Game version` (see [Troubleshooting](troubleshooting.md#another-game-version)).

## Plugin requirements

At startup, ProLeak scans each plugin's source (excluding `vendor/`) for uses of `proleak` and
literal event names such as `on("unit.died")`.

After a game update, plugins that use disabled features become `unavailable`. The Mods menu
identifies the dependency and explains what changed:

```text
proleak.actions.hire needs actions.hire, which changed in game 26.10b
```

Once the player enables the changed feature, reload the plugin to load it.

Only features actually used count as requirements. Unused imports add no requirements:

| Code | Needs |
|---|---|
| `proleak.chat.say("hi")` | `chat` |
| `from proleak.actions import hire` and `hire(...)` | `actions.hire` |
| `from proleak.game import version` and `version()` | nothing |
| `getattr(actions, name)`, or `actions` passed or stored | every action |
| `proleak` passed or stored | all features accessible through the package |

If ProLeak cannot determine which feature a call uses, it treats the entire module or package as
a requirement.

## Checking at run time

ProLeak cannot detect event names constructed at runtime. Subscribing to a disabled event raises
an exception, so a plugin can check availability before subscribing:

```python
from proleak import game, log, on


def show(ev):
    log.info(ev.fields())


def watch(message):
    name = f"net.in.{message}"
    if game.available(name) is True:
        on(name)(show)
```

`game.available(name)` accepts an event, an action (`actions.hire`) or a feature (`world`). It
returns `True` if available, or the reason it is disabled.
