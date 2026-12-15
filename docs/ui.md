---
icon: material/view-dashboard
---

# User interface

`proleak.ui` builds game UI from Python widgets, drawn with the game's own components. UI works
on every server kind. Everything a plugin shows goes away when the plugin unloads, and an open
page closes as if the player pressed Back.

## Menus

```python
from proleak import ui

ui.main_menu.add("Overlay", page="settings")
ui.game_menu.add("Say hi", on_click=lambda: ui.toast("hi"))
```

`main_menu` is the launcher list and `game_menu` the in-game menu.
`add(label, page=None, on_click=None, after=None, before=None, huge=False, badge=None)` takes
either a page name of the plugin or a callback, and returns an item with `remove()`.

By default the item goes at the end of the list, above the game's own last
entries (Quit and Return to game in a match). `after="<name>"` and `before="<name>"` place it
next to the game item with that name, or at the end when there is none.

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

`ui.unit_menu.add(label, on_click, when=None, alt=False)` adds an entry to a menu that opens on
++right-button++ on a unit. `on_click(unit)` gets the [world](world.md) `Unit` clicked, and
`when(unit)` decides whether the entry shows for it. With `alt=True` the entry shows on
++alt+right-button++ only. A boolean [setting](plugin-settings.md) as `alt` lets the player
choose, and the entry follows its changes. The call returns an item with `remove()`.

When at least one entry shows, the menu replaces the game's ping wheel for that click. A
right-click on the ground still opens the wheel.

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

A page opens in the game's own menu frame, with its title at the top left. Back returns to the
menu it was opened from. The builder runs each time the page opens. `ui.open(name)` and
`ui.close(name)` show and hide a page of the calling plugin, and `ui.refresh(name)` runs the
builder again when the page is open. Registering a page name again replaces its builder.
`p.add(*widgets)` appends widgets, `p.tabs(*tabs)` adds a tab bar, and `p.redraw()` runs the
builder again.

| Widget | Arguments | Callback |
|---|---|---|
| `text(s)` | | |
| `heading(s)` | | |
| `button(label, on_click=None, style="standard", tone=None)` | `style`: `standard`, `emphasized` or `text` (menu buttons), `small` (for lists). A small button's `tone` is `primary` (gold, the main action), `quiet` (dimmed) or `danger` (red, removes something) | `on_click()` |
| `toggle(label, bind=None, on_change=None)` | an On/Off button like the game options | `on_change(value)` |
| `slider(label, min, max, step=1, bind=None, on_change=None)` | the game's slider, which sends its value on release | `on_change(value)` |
| `choice(label, options, bind=None, on_change=None)` | `options`: list of strings, in the game's drop-down | `on_change(value)` |
| `multi(label, options, bind=None, on_change=None)` | a drop-down where any number of `options` can be ticked. Its value is the ticked list, in option order | `on_change(value)` |
| `key(label, bind=None, on_change=None)` | a hotkey button: click it, then press a key or a mouse button (Escape cancels). Its value is the Unity key name (`Mouse0` for the left button) | `on_change(value)` |
| `color(label, bind=None, on_change=None)` | a `#rrggbb` color with a color picker | `on_change(value)` |
| `input(label, bind=None, on_change=None)` | reports on Enter or on losing focus | `on_change(value)` |
| `image(src)` | a path in the game's UI files, such as `hud/img/icons/Gold.png` | |
| `row(*widgets, align="start")`, `column(*widgets)` | side by side (`align="end"` against the right, `align="split"` with the last one against the right), stacked | |
| `group(*widgets)` | stacked in a framed box, one entry of a list | |
| `entry(title, *lines, buttons=(), badge=None, tone="neutral", author=None, version=None)` | a `group` with a heading, lines of text and small buttons, as the Mods menu lists plugins. `buttons` holds `(label, on_click)` pairs, and `badge` is a short status beside the title, colored by `tone` (`neutral`, `good`, `bad` or `busy`) | |
| `table(headers, rows)` | lists of strings | |
| `tab(label, *widgets, unavailable="")` | one tab for `p.tabs`. With `unavailable` set, the tab shows greyed out with that text as its tooltip and cannot be opened | |

`ui.settings_form()` returns the widgets for every setting the plugin declares (with
`settings.add` or in `plugin.yml`), the same form the Mods menu shows, ready to add to a page.
A plugin needs no page for its settings: the Mods menu gives every plugin with settings a
**Settings** button.

`bind` connects an input widget to a value:

- `ui.state(value)` holds a value in memory. Setting `state.value` redraws the widgets bound to
  it.
- A `Setting` from `settings.add`, or `ui.setting(key)`, binds to one of the plugin's settings.
  ProLeak checks and saves each change as `settings.set` does.

A callback that raises counts against the plugin like a failing handler, and the page keeps
working.

## Popups and toasts

```python
ui.popup("Reset?", "Clear all names?", buttons=("Yes", "No"),
         on_result=lambda label: label == "Yes" and names.clear())
ui.toast("Names loaded", header="Overlay", seconds=4)
```

`on_result` receives the label of the clicked button. A toast appears with the launcher's
notifications in the menus and in the game's message feed during a match. In a match,
`image="icons/Leaked.png"` shows one of the game's HUD images (a path under `hud/img/`) beside
the text, as the game's own leak and challenge messages do.

## Labels on units

```python
ui.nameplate(unit, "alice", color="#33ff33")
ui.world_text(x, z, "rally here")
```

`ui.nameplate(unit, text)` shows a text label above a unit's health bar until the unit dies or
is sold, and `ui.world_text(x, z, text)` places one at a map point. The [User interface
reference](api/ui.md) lists their options.

## The game's unit panel

`ui.unit_panel(unit)` keeps the game's unit panel (top left) for a unit as it is now: its
portrait, name, life, mana, attack, defence, abilities and buffs. It returns None for a unit the
game does not hold. `panel.show()` puts it back in the game's panel later, the unit gone or not,
until the player selects a unit, and `ui.hide_unit_panel()` closes it. `panel.release()` forgets
a kept panel, and so does unloading the plugin.

`ui.unit_panel(unit, follow=True)` keeps a panel that follows its unit: ProLeak takes it again as
the unit dies or the game hides it for good (sold, removed, gone at the end of a fight), so it
shows the unit as it last was in the game. That last take costs a few milliseconds in the frame
the unit leaves, for each panel following it.

```python
kept = ui.unit_panel(fighter)  # while the fighter is in the game
kept.show()  # later, as the game showed it then
last = ui.unit_panel(fighter, follow=True)  # as the fighter leaves
```

## Right-click pings

`ui.right_click_pings(False)` stops the game's right click from pinging the map, for a plugin whose
right click orders units or casts. It holds until the plugin calls `ui.right_click_pings(True)` or
unloads. The player's own option stays as it is, and the other pings (Alt and a click, the
minimap, the ping wheel) still work.

## Marks on the ground

```python
ui.ground_text("rally", x, z, "rally here", width=6, color="#ffd700")
ui.ground_image("crab", x, z, image="icons/Crab.png")
ui.ground_board("tally", x, z, ["Wave", "Leaked"], [[3, "12%"]])
ui.ground_line("aim", unit, "target", color="#ff4040")
```

A ground mark lies flat on the map: a text, a picture (one of the game's HUD images, or a PNG or
JPG from the plugin's folder with `file=`) or a black board. It fills a rectangle centred on
`(x, z)`, its width and depth in map units (a cell of the build grid is 1). It keeps its place
and size on the ground as the camera moves or zooms, in the game's view, its split view and each
pane of the spectator overview, and draws over the units. The same name again replaces a mark.
`mark.move(x, z)` moves it and `mark.remove()` takes it away. Every mark goes when the player
leaves the game.

A ground line runs from a unit or a map point to another unit or point, or to the unit the first
one attacks (`"target"`). It follows its units as they walk, lies under them, and hides while an
end is missing: a unit dead or out of sight, or no target.

## Boards and the waves bar

```python
board = ui.board("tally", ["Wave", "Leaked"], [[3, "12%"]], anchor="top")
board.set(rows=[[3, "12%"], [4, "0%"]])
ui.waves_bar(expanded=True, labels={3: "+120", 4: "+40"})
```

`ui.board` draws a black board in the style of the spectator boards. `x` and `y` place it as
fractions of the screen, `anchor` names the point of the board that sits there, and `pane`
places it in one pane of the spectator overview in place of the whole screen. Every cell shows
as text.

`ui.waves_bar(expanded=True)` shows every wave of the game on the top bar in place of the five
the game shows, and `labels` puts a short text (12 characters at most) on some waves. Each
plugin's texts get their own line. `ui.waves_bar()` gives the bar back to the game, and so does
leaving the game.

## Additions to the game's HUD

```python
ui.king_bar("west", 0.6)
ui.top_buttons([("Start", start), ("Reset", reset)])
ui.hide_hud("ready_button", "fighter_buttons")
ui.screen_button("weekly_challenge", "Play the reverse", play)
ui.objectives(["Your best: 12", ("Reset wave", reset)])
ui.ready_button(start, text="Press Ready to start the wave.")
```

These add to the game's own HUD in its own looks, and hold until the plugin calls again or
unloads. Leaving the game takes the king bars, the top bar buttons, the objectives, the Ready
button and the hidden parts away (a menu over the game keeps them). A screen's button stays.

- `ui.king_bar(side, value)` draws a thin bar under a king's life bar (`"west"` or `"east"`),
  filled from 0 to 1 and emptying toward the middle as the kings' bars do. Each plugin has one bar
  a side, and `value=None` takes it away. `image=` picks another of the game's HUD images for the
  fill (gold by default).
- `ui.top_buttons([(label, on_click), ...])` puts buttons under the top bar's pause button, in the
  look of the replay's wave buttons. An empty list takes them away.
- `ui.hide_hud(*parts)` hides `"ready_button"`, `"fighter_buttons"` (the bottom bar's fighter
  buttons, the bar itself staying) or `"lane_mercenaries"` (the mercenaries each lane received,
  shown over its cave) however often the game draws them, while any plugin hides them.
  `ui.hide_hud()` shows the plugin's parts again.
- `ui.screen_button(screen, label, on_click)` adds a button at the bottom of a game screen, in
  the look of the screen's main button (the weekly challenge's Start Challenge):
  `"weekly_challenge"`, the weekly challenge's. `label=None` takes it away.
- `ui.objectives(items)` fills the game's Objectives panel at the right of the HUD, where the
  weekly challenge shows its scores and its Reset wave button. A string is a line in the
  panel's dark box, a `(label, on_click)` pair one of its yellow buttons. The game's own
  objectives come first, then each plugin's. A button stays after a click until the plugin
  changes its items. An empty list takes them away.
- `ui.ready_button(on_press, text=...)` takes the game's own Ready button for the plugin. It
  stands while the plugin holds it, even where the game would hide it, with `text` over it. A
  press calls `on_press` and never reaches the game. The plugin whose id sorts first holds it,
  and `ui.ready_button(None)` gives it back to the game.

## Tooltips

When the tooltip of a HUD action shows (the cursor moves onto a button of the bottom bar: a
fighter, a mercenary, an upgrade, a king upgrade), plugins get a `tooltip.shown` event with the
action's number and its texts as plain text: `header`, `subheader`, `text` and `long_text`, the
extended text Ctrl shows. `tooltip.hidden` follows when it goes. `ui.extend_tooltip(action)` shows
the extended text as holding Ctrl does, and `ui.extend_tooltip(action, on=False)` the short one
again. Letting go of Ctrl also shows the short one.

```python
from proleak import on, ui


@on("tooltip.shown")
def always_extended(ev):
    if ev.long_text:
        ui.extend_tooltip(ev.action)
```

## Menu navigation

`ui.open_menu(view, tab=None, unit=None)` goes straight to a place in the game's menus, as the
player's clicks would. `view` is one of `ui.MENUS` (the game's own view names: `"codex"`,
`"options"`, `"store"`, `"leaderboards"`...). `tab` picks a tab by its number from the left or by
the name the game gives it in its menu items (`"Units"` in the Codex), once the game has drawn
the view. In the Codex, `unit` shows that unit type's page. During a game only the menus the
Escape menu reaches open (`ui.IN_GAME_MENUS`).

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

    Panels and scripts reach the game's page directly. They can change anything on screen,
    including what the cosmetic rule protects, so the approved plugin list reviews them.

Panels and scripts are for what the rest of this page cannot do. A script depends on the game's
page as it is drawn today, and a game update can break it without notice.

```python
hud = ui.panel("score", '<button data-proleak-evt="reset">Reset</button>',
               css="button { color: gold; }", anchor="top-left")

@ui.on_js("reset")
def reset(data):
    ...

hud.send("score", 42)
```

`ui.panel(name, html, css="", anchor="top-right")` shows raw HTML in a corner: `top-left`,
`top-right`, `bottom-left`, `bottom-right` or `center`. Clicking an element with
`data-proleak-evt` calls the plugin's `on_js` handler for that event, with the element's
`data-value` as `data`. `panel.send(evt, data)` delivers to the plugin's scripts and fires a
`proleak` DOM event on the panel (`event.detail` holds `evt` and `data`).

`ui.script(path)` loads a `.js` file from the plugin folder into the game page. The script
runs with one variable, `api`:

| Member | Use |
|---|---|
| `api.send(evt, data)` | Call the plugin's `on_js(evt)` handler. |
| `api.on(evt, fn)` | Receive `panel.send(evt, data)`, or the script handle's own `send(evt, data)`, from Python. |
| `api.onUnload(fn)` | Clean up when the script or plugin unloads. |
| `api.React`, `api.globalState` | The game's React and state. |
