---
icon: material/view-dashboard
---

# User interface

`proleak.ui` builds interfaces with Python widgets using the game's own components. It works on
every server type. When a plugin unloads, its UI is removed and any open page closes as if the
player pressed Back.

## Menus

```python
from proleak import ui

ui.main_menu.add("Overlay", page="settings")
ui.game_menu.add("Say hi", on_click=lambda: ui.toast("hi"))
```

`main_menu` is the launcher menu, and `game_menu` is the in-game menu.
`add(label, page=None, on_click=None, after=None, before=None, huge=False, badge=None)` accepts
a plugin page name or a callback and returns an item with `remove()`.

Items appear at the end of the list by default, above the game's final entries (Quit and Return
to game during a match). Use `after="<name>"` or `before="<name>"` to place the item beside a
named game entry, or at the end if no match exists.

### Unit menu

```python
from proleak import camera, ui

ui.unit_menu.add("First person", lambda unit: camera.pov(unit))


def mine(unit):
    return unit.is_mine


def follow(unit):
    camera.third_person(unit)


ui.unit_menu.add("Follow", follow, when=mine)
```

`ui.unit_menu.add(label, on_click, when=None, alt=False)` adds an entry to the menu opened by
++right-button++ on a unit. `on_click(unit)` receives the clicked [world](world.md) `Unit`, and
`when(unit)` determines whether the entry appears. With `alt=True`, the entry appears only on
++alt+right-button++. Pass a boolean [setting](plugin-settings.md) as `alt` to let the player
choose. The entry follows changes to that setting. The returned item has `remove()`.

If at least one entry is visible, the menu replaces the game's ping wheel for that click.
Right-clicking the ground still opens the ping wheel.

## Pages

```python
mode = ui.state("fast")  # (1)!

@ui.page("settings", title="Overlay settings")
def build(p): # (2)!
    p.add(
        ui.heading("Display"),
        ui.toggle("Show names", bind=ui.setting("enabled")),  # (3)!
        ui.slider("Size", 1, 5, bind=ui.setting("size")),
        ui.choice("Mode", ["fast", "full"], bind=mode),
        ui.button("Close", on_click=lambda: ui.close("settings")),
    )
```

1. A value kept in memory. The widgets bound to it redraw when it changes.
2. The builder runs each time the page opens.
3. Bound to the plugin's `enabled` setting: a change is validated and saved.

Pages open in the game's menu frame with their title at the top left. Back returns to the
previous menu. The builder runs each time the page opens. `ui.open(name)` and `ui.close(name)`
open and close a page belonging to the calling plugin. `ui.refresh(name)` reruns its builder if
open. Registering the same page name replaces its builder. `p.add(*widgets)` appends widgets,
`p.tabs(*tabs)` adds a tab bar, and `p.redraw()` reruns the builder.

| Widget | Arguments | Callback |
|---|---|---|
| `text(s)` | | |
| `heading(s)` | | |
| `button(label, on_click=None, style="standard", tone=None)` | `style`: `standard`, `emphasized` or `text` for menu buttons, or `small` for lists. Small button `tone`: `primary` (gold, main action), `quiet` (dimmed) or `danger` (red, removal action) | `on_click()` |
| `toggle(label, bind=None, on_change=None)` | an On/Off button like the game options | `on_change(value)` |
| `slider(label, min, max, step=1, bind=None, on_change=None)` | the game's slider, reporting its value on release | `on_change(value)` |
| `choice(label, options, bind=None, on_change=None)` | `options`: list of strings, in the game's drop-down | `on_change(value)` |
| `multi(label, options, bind=None, on_change=None)` | a dropdown with checkboxes for any number of `options`. Returns selected options in their original order | `on_change(value)` |
| `key(label, bind=None, on_change=None)` | a hotkey button: click it, then press a key or a mouse button (Escape cancels). Its value is the Unity key name (`Mouse0` for the left button) | `on_change(value)` |
| `color(label, bind=None, on_change=None)` | a `#rrggbb` color with a color picker | `on_change(value)` |
| `input(label, bind=None, on_change=None)` | reports its value on Enter or when it loses focus | `on_change(value)` |
| `image(src)` | a path in the game's UI files, such as `hud/img/icons/Gold.png` | |
| `row(*widgets, align="start")`, `column(*widgets)` | horizontal layout (`align="end"` aligns right, `align="split"` puts the last widget on the right), or vertical layout | |
| `group(*widgets)` | a vertical group in a framed box, like a list entry | |
| `entry(title, *lines, buttons=(), badge=None, tone="neutral", author=None, version=None)` | a `group` with a heading, text and small buttons, like a plugin listing in the Mods menu. `buttons` contains `(label, on_click)` pairs, and `badge` is a short status next to the title, colored by `tone` (`neutral`, `good`, `bad` or `busy`) | |
| `table(headers, rows)` | lists of strings | |
| `tab(label, *widgets, unavailable="")` | a tab for `p.tabs`. If `unavailable` is set, the tab is disabled and shows that text in its tooltip | |

`ui.settings_form()` returns the widgets for all declared settings (from `settings.add` or
`plugin.yml`), matching the Mods menu form and ready to add to a page. Plugins do not need a
dedicated settings page because the Mods menu automatically provides a **Settings** button.

`bind` connects an input widget to a value:

- `ui.state(value)` stores a value in memory. Assigning to `state.value` redraws bound widgets.
- A `Setting` from `settings.add` or `ui.setting(key)` binds to a plugin setting. ProLeak
  validates and saves changes as `settings.set` does.

Callback exceptions count as plugin handler failures, but the page continues working.

## Popups and toasts

```python
ui.popup("Reset?", "Clear all names?", buttons=("Yes", "No"),
         on_result=lambda label: label == "Yes" and names.clear())
ui.toast("Names loaded", header="Overlay", seconds=4)
```

`on_result` receives the clicked button's label. Popups and toasts display HTML tags as text. Use
`chat.colored` for color. Toasts appear with launcher notifications in menus and in the game's
message feed during matches. During a match, `image="icons/Leaked.png"` displays a HUD image (a
path under `hud/img/`) beside the text, like the game's leak and challenge messages.

## Labels on units

```python
ui.nameplate(unit, "alice", color="#33ff33")
ui.world_text(x, z, "rally here")
```

`ui.nameplate(unit, text)` shows a text label above a unit's health bar until the unit dies or
is sold, and `ui.world_text(x, z, text)` places one at a map point. The [User interface
reference](api/ui.md) lists their options.

## The game's unit panel

`ui.unit_panel(unit)` saves a snapshot of the game's unit panel (top left), including portrait,
name, health, mana, attack, defense, abilities and buffs. It returns None if the unit is not
present in the game. `panel.show()` restores the saved panel, even if the unit is gone, until
the player selects another unit. `ui.hide_unit_panel()` closes it. `panel.release()` discards
the snapshot, as does unloading the plugin.

`ui.unit_panel(unit, follow=True)` tracks the unit and updates the saved panel one last time
when the unit dies or permanently disappears (sold, removed or gone at the end of a fight). It
then shows the unit's final state. This final snapshot costs a few milliseconds in the frame the
unit disappears, for each tracking panel.

```python
kept = ui.unit_panel(fighter)  # while the fighter is in the game
kept.show()  # later, as the game showed it then
last = ui.unit_panel(fighter, follow=True)  # as the fighter leaves
```

## Right-click pings

`ui.right_click_pings(False)` disables map pings from normal right clicks, useful for plugins
that use right clicks for unit orders or spell casts. It remains disabled until
`ui.right_click_pings(True)` or plugin unload. The player's setting is unchanged, and other
pings (Alt-click, minimap and ping wheel) still work.

## Marks on the ground

```python
ui.ground_text("rally", x, z, "rally here", width=6, color="#ffd700")
ui.ground_image("crab", x, z, image="icons/Crab.png")
ui.ground_board("tally", x, z, ["Wave", "Leaked"], [[3, "12%"]])
ui.ground_line("aim", unit, "target", color="#ff4040")
```

A ground mark is text, an image (a game HUD image or a plugin PNG or JPG via `file=`), or a
black board drawn flat on the map. Its rectangle is centered on `(x, z)`, with width and depth
in map units (one build grid cell is 1). Its map position and size stay fixed as the camera
moves or zooms, in the main view, split view and each spectator overview pane. It renders above
units. Reusing the same name replaces the mark. `mark.move(x, z)` moves it and `mark.remove()`
removes it. All marks are removed when the player leaves the game.

A ground line connects a unit or map point to another unit or point, or to the first unit's
attack target (`"target"`), or to the unit or ground under the mouse (`"mouse"`). It follows moving
units and renders below them. It hides when an endpoint is unavailable (a dead or invisible unit,
no target, or the mouse over the HUD).

With `avoid_walls=True`, the line follows the path the unit walks around the map's walls when a
[mode](modes.md) orders it with `avoid_walls=True`. The line hides when the unit cannot reach the endpoint, for
example inside a wall. [`unit.can_reach(x, z)`](world.md) returns the same answer. To preview an order before the player clicks, draw a faint line to
the mouse:

```python
ui.ground_line("preview", unit, "mouse", opacity=0.25,
               avoid_walls=True)
```

`camera.mouse()` returns the unit under the mouse (`unit`), whether the mouse is over the HUD
(`over_hud`) and whether the player is placing a fighter or aiming a spell or an ability
(`aiming`). Use them to choose the line's color or to hide it.

## Boards and the waves bar

```python
board = ui.board("tally", ["Wave", "Leaked"], [[3, "12%"]], anchor="top")
board.set(rows=[[3, "12%"], [4, "0%"]])
ui.waves_bar(expanded=True, labels={3: "+120", 4: "+40"})
```

`ui.board` draws a black board styled like the spectator boards. `x` and `y` position it in
screen fractions, `anchor` identifies the board point aligned with that position, and `pane`
positions it relative to a spectator overview pane instead of the full screen. All cells display
text.

`ui.waves_bar(expanded=True)` expands the top bar to show every wave instead of the usual five.
Use `labels` to add short text (up to 12 characters) to waves. Each plugin gets a separate line
of labels. `ui.waves_bar()` restores the original bar, as does leaving the game.

## Additions to the game's HUD

```python
ui.king_bar("west", 0.6, tooltip="540 / 900")
ui.end_line("12:34 held")
ui.end_banner("12:34", file="time.png")
ui.announce("Wave 3 incoming")
ui.image_popup("trophy.png", title="Victory", header="First win")
ui.top_buttons([("Start", start), ("Reset", reset)])
ui.hide_hud("ready_button", "fighter_buttons")
ui.screen_button("weekly_challenge", "Play the reverse", play)
ui.objectives(["Your best: 12", ("Reset wave", reset)])
ui.ready_button(start, text="Press Ready to start the wave.")
```

These controls match the game's HUD style and remain until the plugin changes them or unloads.
Leaving the game removes king bars, announcements, top bar buttons, objectives and Ready button
overrides, and restores hidden HUD parts. Opening a menu during the game does not reset them.
Screen buttons remain. End screen lines and banners remain until the next game loads.

- `ui.king_bar(side, value)` draws a thin bar below a king's health bar (`"west"` or `"east"`).
  Values range from 0 to 1, and the bar empties toward the middle like the king's health bar.
  Each plugin can add one bar per side. `value=None` removes it. `image=` selects a HUD image
  for its fill (gold by default). `tooltip=` sets text shown below the bar on hover, in the
  game's tooltip style, such as the exact health the bar represents.
- `ui.end_line(text)` adds a line under the end screen's title (Victory, Defeat), styled like
  the game's subtitle there. Each plugin has one line. `ui.end_line(None)` removes it.
- `ui.end_banner(text, file=, color=)` replaces Victory or Defeat with a text when a game ends, and
  the emblem above it with a PNG or JPG of the plugin (750 by 250 pixels, at most 2 MB). `color`
  sets the glow behind the text. Line breaks in the text are kept. `ui.end_banner(None)` restores
  the game's banner.
- `ui.announce(text, look=, seconds=)` shows a text in the game's announcer, where the game shows
  Fight and Build. `look="battle"` (the default) and `look="defend"` select the pictures around
  the text. `top="record.png"` replaces the upper picture with a PNG or JPG of the plugin (640 by
  70 pixels, at most 2 MB). The text disappears after 3 seconds by default. `ui.announce(None)`
  removes it early.
- `ui.image_popup(file, title=, header=, text=)` shows a PNG or JPG of the plugin (500 by 500
  pixels, at most 2 MB) in the middle of the screen, in the popup the game shows for an unlocked
  trophy. It stays until the player selects Ok. `title` appears above the picture, `header` and
  `text` below it.
- `ui.top_buttons([(label, on_click), ...])` adds buttons below the top bar's pause button,
  styled like the replay wave controls. Pass an empty list to remove them.
- `ui.hide_hud(*parts)` hides `"ready_button"`, `"fighter_buttons"` (only the bottom bar's fighter
  buttons, not the bar itself), `"lane_mercenaries"` (received mercenaries above each cave),
  `"announcements"` (the game's Fight and Build texts), or `"west_king"` and `"east_king"` (a king's
  portrait, health bar and tooltip in the top bar). Parts remain hidden across HUD redraws
  while any plugin hides them. `ui.hide_hud()` restores the parts hidden by the calling plugin.
- `ui.screen_button(screen, label, on_click)` adds a button at the bottom of a game screen,
  styled like its main button (Start Challenge on `"weekly_challenge"`, the weekly challenge
  screen). `label=None` removes it.
- `ui.objectives(items)` adds content to the Objectives panel on the right of the HUD, where the
  weekly challenge shows scores and Reset wave. Strings become text in the dark panel, and
  `(label, on_click)` pairs become yellow buttons. Game objectives appear first, followed by
  plugin objectives. Buttons remain after clicks until the plugin changes its items. Pass an
  empty list to remove them.
- `ui.ready_button(on_press, text=...)` overrides the game's Ready button for the plugin. It
  remains visible with `text` above it even when the game would hide it. Pressing it calls
  `on_press` without notifying the game. The plugin with the first ID in sort order owns the
  button. `ui.ready_button(None)` releases it.

## Tooltips

Hovering a bottom bar action (fighter, mercenary, upgrade or king upgrade) raises
`tooltip.shown` with the action number and plain text fields: `header`, `subheader`, `text` and
`long_text` (the extended text shown with Ctrl). `tooltip.hidden` fires when it disappears.
`ui.extend_tooltip(action)` displays the extended text, like holding Ctrl.
`ui.extend_tooltip(action, on=False)` restores the default text, as does releasing Ctrl. The
default is the extended text when the [`detailed_tooltips`](settings.md) setting is enabled.

```python
from proleak import on, ui


@on("tooltip.shown")
def always_extended(ev):
    if ev.long_text:
        ui.extend_tooltip(ev.action)
```

## Profiles and loading screens

`profile.shown` fires when the game displays a player's profile, with the player's `name` and
`player_id` (their account ID). `profile.hidden` fires when the profile's Overview tab closes or
displays another player.

`loading.player_shown` fires for each player on the loading screen, with their `slot`, `name` and
the game's `queue`. It fires again if the name or queue changes.

```python
from proleak import on, ui


@on("profile.shown")
def opened(ev):
    ui.toast(f"Looking at {ev.name}")
```

## Menu navigation

`ui.open_menu(view, tab=None, unit=None)` opens a game menu as if the player navigated there.
`view` is one of `ui.MENUS` (the game's view names: `"codex"`, `"options"`, `"store"`,
`"leaderboards"`...). `tab` selects a tab by its index from the left or its game menu name
(`"Units"` in the Codex), once the view is drawn. In the Codex, `unit` opens the specified unit
type's page. During a game, only menus accessible from the Escape menu can open
(`ui.IN_GAME_MENUS`).

```python
from proleak import input, ui, world


@input.key("C", alt=True)
def codex(ev):
    picked = world.selected()
    if picked:
        ui.open_menu("codex", tab="Units", unit=picked[0].type)
```

## Panels and scripts

!!! warning "Reviewed by the approved list"

    Panels and scripts access the game's page directly and can change anything on screen,
    including protected cosmetics. They are subject to review for the approved plugin list.

Use panels and scripts for features not supported by the other UI functions. Scripts depend on
the game's current page structure and may break after a game update.

```python
hud = ui.panel("score", '<button data-proleak-evt="reset">Reset</button>',
               css="button { color: gold; }", anchor="top-left")

@ui.on_js("reset")
def reset(data):
    ...

hud.send("score", 42)
```

`ui.panel(name, html, css="", anchor="top-right")` renders raw HTML at `top-left`, `top-right`,
`bottom-left`, `bottom-right` or `center`. Clicking an element with `data-proleak-evt` calls the
plugin's `on_js` handler for that event, using the element's `data-value` as `data`.
`panel.send(evt, data)` sends data to the plugin's scripts and dispatches a `proleak` DOM event
on the panel (`event.detail` contains `evt` and `data`).

`ui.script(path)` loads a `.js` file from the plugin folder into the game's page. It runs with
one variable, `api`:

| Member | Use |
|---|---|
| `api.send(evt, data)` | Call the plugin's `on_js(evt)` handler. |
| `api.on(evt, fn)` | Receive `panel.send(evt, data)`, or the script handle's own `send(evt, data)`, from Python. |
| `api.onUnload(fn)` | Clean up when the script or plugin unloads. |
| `api.React`, `api.globalState` | The game's React and state. |
