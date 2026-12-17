---
icon: material/tune
---

# Plugin settings

Plugins declare their settings. ProLeak saves the values between sessions and automatically
creates a settings form under the plugin's **Settings** button in the Mods menu.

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

1. An `int` inferred from the default, with a range of 10 to 600.
2. Text. `help` adds a "?" box beside the label.
3. A drop-down of two choices.
4. A list default and choices create a multi-select dropdown.
5. A hotkey button: the player clicks it and presses a key.
6. Runs each time the value changes, from code or from the Mods menu.

## Declaring a setting

```python
settings.add(key, default, type=None, label=None, subtitle=None, help=None,
             min=None, max=None, choices=None)
```

Declare settings during plugin loading, in the module body or `on_load`. ProLeak infers the type
from the default (`bool`, `int`, `float` or text) unless you specify one of these `type` values:

| `type` | Value | Form control |
|---|---|---|
| `"choice"` | one of `choices` | a drop-down |
| `"multi"` | a list of selected `choices`, in option order | a dropdown with checkboxes |
| `"color"` | `#rrggbb` | a color picker |
| `"key"` | a Unity key name (`V`, `F12`, `PageUp`, `Mouse1`) | a hotkey button: click it, press a key or a mouse button |

| Argument | Effect |
|---|---|
| `choices` | Available options. A list default creates a `"multi"` setting, whose choices cannot contain commas. |
| `min`, `max` | Minimum and maximum numeric values. |
| `label` | The name the form shows. |
| `subtitle` | A short line under the label, in smaller grey text. |
| `help` | Longer text in a "?" box beside the label. |

Use ++right-button++ on a setting control to restore its default.

## Reading and changing values

| Code | Does |
|---|---|
| `setting.value` | The saved value. |
| `setting.value = x` | Validates and saves a new value (`ValueError` when it is out of range). |
| `@setting.on_change` | Calls `fn(value)` after the setting changes, from code or from the Mods menu. |
| `settings.get(key)`, `settings.set(key, value)`, `settings.as_dict()` | Read or write settings by key, or return them as a dictionary. |
| `@settings.on_change` | Calls `fn(key, value)` after any of the plugin's settings changes. |

Use `on_change` to apply setting changes immediately, including during games.

!!! tip "Pass the setting itself"

    Pass the setting itself rather than `setting.value` to UI bindings such as `bind=`. The UI
    updates automatically when its value changes.

## Setting storage

ProLeak saves settings in `ProLeak/config/<id>.yml` and restores saved values when the plugin
declares the settings again. If a manually edited value has the wrong type or is out of range,
ProLeak logs a warning, uses the default and still loads the plugin.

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

## Plugin store

Use the plugin store for data collected or choices made during gameplay rather than through the
Mods menu ([Stored values](api/store.md)). The store contains named tables of keys and JSON
values. ProLeak saves them in `ProLeak/data/<id>/store.sqlite` and writes changes immediately,
so the plugin does not need to manage its own files.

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

1. The plugin's `offsets` table, initially empty. Each plugin has its own tables, even if they
    share a name.
2. The saved value, or the default. A tuple is saved as a list, so `tuple()` turns it back.
3. Saves the new value immediately, replacing the previous one.

| Call | Does |
|---|---|
| `table.get(key, default)` | The value under `key`, or `default`. |
| `table.set(key, value)` | Saves `value` (numbers, strings, booleans, None, lists and dicts of them). |
| `table.delete(key)` | Deletes `key`. Returns True if it existed. |
| `table.keys()`, `table.items()` | Every key, or every key and value, sorted by key. |
| `table.clear()` | Deletes all keys. |
| `key in table`, `len(table)` | Whether `key` exists, and the number of keys. |

Keys are strings up to 256 characters long, and values are limited to 1 MB of JSON each. If
ProLeak cannot read the store file, it keeps it as `store.sqlite.damaged` and starts with an
empty store.
