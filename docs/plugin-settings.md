---
icon: material/tune
---

# Plugin settings

A plugin declares its settings. ProLeak saves the values between sessions and gives the plugin a
**Settings** button in the Mods menu with a form built from the declarations.

```python title="main.py"
from proleak import settings

# (1)!
refresh = settings.add(
    "refresh_seconds", 60, min=10, max=600,
    label="Refresh every", subtitle="In seconds",
)
# (2)!
greeting = settings.add(
    "greeting", "", label="Greeting",
    help="A line said in your chat at the start of each game",
)
style = settings.add("style", "small", choices=["small", "large"])  # (3)!
# (4)!
lanes = settings.add(
    "lanes", ["left"], choices=["left", "middle", "right"], label="Lanes"
)
tint = settings.add("tint", "#9146ff", type="color", label="Tint")
key = settings.add("show_key", "F6", type="key", label="Show key")  # (5)!


@refresh.on_change  # (6)!
def reschedule(value):
    ...
```

1. An `int`, from the default, bounded to 10 to 600.
2. Text. `help` adds a "?" box beside the label.
3. A drop-down of two choices.
4. A list default with choices: a drop-down with ticks.
5. A hotkey button: the player clicks it and presses a key.
6. Runs each time the value changes, from code or from the Mods menu.

## Declaring a setting

```python
settings.add(key, default, type=None, label=None, subtitle=None, help=None,
             min=None, max=None, choices=None)
```

Declare settings when the plugin loads, in the module body or in `on_load`. The type follows the
default (`bool`, `int`, `float` or text) unless `type` names one of these:

| `type` | Value | Form control |
|---|---|---|
| `"choice"` | one of `choices` | a drop-down |
| `"multi"` | a list of any of `choices`, in their order | a drop-down with ticks |
| `"color"` | `#rrggbb` | a color picker |
| `"key"` | a Unity key name (`V`, `F12`, `PageUp`, `Mouse1`) | a hotkey button: click it, press a key or a mouse button |

| Argument | Effect |
|---|---|
| `choices` | The values of a choice. With a list default it makes a `"multi"`, whose choices cannot contain a comma. |
| `min`, `max` | Bound a number. |
| `label` | The name the form shows. |
| `subtitle` | A short line under the label, in smaller grey text. |
| `help` | Longer text in a "?" box beside the label. |

In the form, ++right-button++ on a control puts it back to its default.

## Reading and changing values

| Code | Does |
|---|---|
| `setting.value` | The saved value. |
| `setting.value = x` | Validates and saves a new value (`ValueError` when it is out of range). |
| `@setting.on_change` | Calls `fn(value)` after the setting changes, from code or from the Mods menu. |
| `settings.get(key)`, `settings.set(key, value)`, `settings.as_dict()` | The same by key. |
| `@settings.on_change` | Calls `fn(key, value)` after any of the plugin's settings changes. |

With `on_change` a plugin applies a change at once, during a game too.

!!! tip "Pass the setting itself"

    Where the UI takes a value, such as a widget's `bind=`, pass the setting rather than
    `setting.value`. The UI then follows every change.

## Where values are saved

ProLeak saves the values to `ProLeak/config/<id>.yml`, and keeps a saved value when the plugin
declares the setting again in a later session. A hand-edited value of the wrong type or out of
range falls back to its default with a warning, and the plugin still loads.

## Settings in plugin.yml

Settings can also be declared in `plugin.yml` under `settings:`, with the same `type`,
`default`, `label`, `subtitle`, `help`, `min`, `max` and `values` (the choices):

```yaml
settings:
  refresh_seconds:
    {type: int, min: 10, max: 600, default: 60, label: Refresh every}
  greeting: {type: string, default: "", label: Greeting}
  style: {type: choice, values: [small, large], default: small}
  lanes: {type: multi, values: [left, middle, right], default: [left]}
```

A multi-select default there is a YAML list. `settings.get`, `settings.set`,
`settings.as_dict()` and `ctx.settings` work for settings declared either way.

## Values that are not settings

What a plugin learns or the player chooses while playing, rather than in the Mods menu, goes in
the plugin's store ([Stored values](api/store.md)). A store holds named tables of keys and JSON
values; ProLeak keeps them in `ProLeak/data/<id>/store.sqlite` and writes each change as it is
made, so the plugin needs no file of its own.

```python title="main.py"
from proleak import store

offsets = store.table("offsets")  # (1)!


def offset_for(unit_type):
    return tuple(offsets.get(unit_type, (0.0, 0.0, 0.0)))  # (2)!


def remember(unit_type, offset):
    offsets.set(unit_type, offset)  # (3)!


def forget(unit_type):
    offsets.delete(unit_type)
```

1. The plugin's table `offsets`, empty the first time. Another plugin's table of the same name
    is its own.
2. The saved value, or the default. A tuple is saved as a list, so `tuple()` turns it back.
3. Saved at once, in place of the last value.

| Call | Does |
|---|---|
| `table.get(key, default)` | The value under `key`, or `default`. |
| `table.set(key, value)` | Saves `value` (numbers, strings, booleans, None, lists and dicts of them). |
| `table.delete(key)` | Forgets `key`; True when something was there. |
| `table.keys()`, `table.items()` | Every key, or every key and value, sorted by key. |
| `table.clear()` | Forgets every key. |
| `key in table`, `len(table)` | Whether `key` is saved, and how many keys are. |

Keys are strings of at most 256 characters, and a value is at most 1 MB of JSON. A store file
that cannot be read is kept as `store.sqlite.damaged` and the plugin starts from an empty store.
