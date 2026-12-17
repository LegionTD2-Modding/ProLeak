---
icon: material/image-multiple
---

# Game assets

[`proleak.assets`](api/assets.md) controls how the game looks and sounds on the local client.
Play sounds and effects, place game or custom models anywhere, replace sounds and models, move
or hide map decorations, replace the map's visuals and change the lighting. These changes affect
only the local client.

```python
from proleak import assets

SNOW = "Particles/VFX/Equips/GentleSnow.pkfx"
assets.register(
    "Sounds/Effects/GoldCoins",
    SNOW,
    "Models/Characters/Mech/APS",
    "Sounds/Music/Menu",
)
theme = assets.load_sound("music/theme.ogg")
assets.replace("Sounds/Music/Menu", theme)  # (1)!
assets.play_sound("Sounds/Effects/GoldCoins", at=(40, 60))  # (2)!
assets.play_effect(SNOW, 40, 60, seconds=10)
assets.place("Models/Characters/Mech/APS", 42, 61, turn=90)  # (3)!
assets.set_lighting("night", lock=True)
```

1. The main menu's music.
2. A game sound at a map point.
3. A game model on the map.

## Cosmetics

Cosmetics include purchased skins and monument cards (the `Skins/` models), skin-specific
attack, missile, aura and buff effects and their sounds, and monument pedestals. ProLeak reads
the list from the game store data.

!!! warning "Cosmetics change in local games only"

    Calls involving cosmetics work only on a local ProLeak server and raise `NotAllowedHere`
    elsewhere. All other assets work in any game, including official games.

## Change lifetime

Each change belongs to the plugin that made it. If another plugin tries to change the same path,
doodad or effect, it receives a `ValueError` naming the first plugin. `changed()` lists the
changes owned by the current plugin.

Changes made during a game (sound and model replacements, doodad edits, placed models, played or
swapped effects, map replacements and lighting) reset when you leave it. Each game starts with
the default assets, regardless of which plugin mode you play. Changes made in the menu persist
until the plugin reverses them. Unloading a plugin resets all its changes.

## Registering the game's assets

!!! tip "Register while loading"

    Register every game sound, model and effect the plugin uses with `register(*paths)` during
    plugin loading (in the module or `on_load`). Using an unregistered path or calling
    `register` after the plugin loads raises `ValueError`.

ProLeak loads each registered asset the same way the game loads its assets on first use, with a
"Loading ProLeak" popup. At startup, the game waits for plugin assets and the rest of ProLeak to
load before logging in (see [Troubleshooting](troubleshooting.md#at-the-games-start)). A
nonexistent asset path disables the plugin. Enabling or reloading a plugin from the Mods page
shows the popup for assets no plugin has registered before. The game loading screen also waits
for registered assets and any pending sound or bundle loads, so the first call using them has no
loading cost.

List assets used only by a game mode in the `assets=` argument of
[`modes.mode`](api/modes.md#mode). They load when the mode's server starts, before the loading
screen closes. The plugin can use them while that mode runs.

Map doodads and custom sounds and bundle models do not require registration.

## Loading a plugin's assets

| Call | Loads | Returns |
|---|---|---|
| `load_sound(file)` | a WAV or OGG file in the plugin folder, up to 32 MB | a `Sound`, with its game asset path in `sound.path` |
| `load_bundle(file)` | a Unity asset bundle in the plugin folder, up to 256 MB | a `Bundle`. `bundle.names()` lists its assets and scenes, and `bundle.model(name)` returns an asset or scene path |

Both functions run during plugin loading (in the module or `on_load`) and load files in the
background. Their `state` is `loading`, `ready`, or `failed:` followed by the reason. A sound or
model placed while loading appears once ready. The plugin's bundle is `plugin.bundle`, built
from its `bundle` folder (see [The bundle folder](publishing.md#the-bundle-folder)). Game sounds
need no separate loading: pass their paths to any function that accepts a sound, such as
`"Sounds/Effects/GoldCoins"`.

## Playing

`play_sound(sound)` plays a `Sound` or a game sound path globally. Use `at=(x, z)` to play it at
a map point or `unit=` to play it from a unit. `play_effect(path, x, z)` plays a game effect at
a map point, on the ground or at height `y`. `play_effect(path, unit=unit)` attaches the effect
to a unit, following it until the unit disappears. Set its duration with `seconds` (0 lasts
until `effect.stop()` or the end of the game) and its size with `scale`.

`loaded()` lists sound and model paths loaded by the game since startup. Play the game and check
the list to find asset paths.

## Replacing

`replace(path, source)` replaces the game's sound or model at `path` with `source` the next time
it loads. `source` can be a `Sound`, a bundle model or another game asset path:

```python
assets.replace("Sounds/Units/APS_Attack", assets.load_sound("pew.wav"))
robot = bundle.model("assets/robot.prefab")
assets.replace("Models/Characters/Mech/APS", robot)
assets.replace_ui_sound("Click", assets.load_sound("click.wav"))
```

A unit's model is defined by its data row's `prefabpath` (such as `Models/Characters/Mech/APS`).
Replacing it changes every unit of that type. The replacement should have the bones and
animations the game uses. `restore(path)` and `restore_ui_sound(name)` restore the original
assets.

The game's music tracks are these paths:

| Path | Plays |
|---|---|
| `Sounds/Music/Login` | while the game starts |
| `Sounds/Music/Menu` | in the main menu |
| `Sounds/Music/LoadingScreen` | on the loading screen |
| `Sounds/Music/01` to `Sounds/Music/08` | in a game, one after the other |
| `Sounds/Music/Campaign/<mission>` | on a campaign mission's screen |
| `Sounds/Music/CardTraderBackground` | at the card trader |
| `Sounds/Music/MonumentBackground` | on the profile's monument tab |

`add_music(sound)` adds a track after the game's eight tracks in each game, and
`remove_music(sound)` removes it. `play_music(sound)` plays music immediately until the game
changes the track. `stop_music()` stops it.

## The map

Doodads are map decorations such as trees, rocks, buildings, lights and water effects.
`doodads()` lists those on the current map. Each has a `path` (siblings with the same name use
`#2`, `#3`), position (`x`, `z`, height `y`), `turn`, `scale`, `visible`, `effect` and
`children`. Groups such as `DoodadsV1/_ROCKS` contain child doodads (hiding a group hides all
its children). Individual models have no children. `doodads(near=(x, z), radius=r)` lists only
those within `r` of a map point. The Legion TD 2 map has about 2500 doodads, and listing them
all uses a significant part of a handler's
[time budget](writing-plugins.md#time-budgets-and-faults). Limit queries to the area you need,
reuse full lists and use `doodad(path)` for known paths.

Trees, shrubs, ferns and flowers painted on the terrain also appear in the list as
`Terrain/<kind>/<n>` (such as `Terrain/Fern/216`, where `n` is the item's index in the terrain
list). They have no individual model. Only `hide()` and `show()` work on them. Other changes log
a warning.

```python
pine = assets.doodad("Trees/Pine_03")
pine.hide()  # (1)!
pine.move(42, 61)  # (2)!
pine.turn_to(90)
pine.resize(1.5)  # (3)!
pine.show_effect("Particles/VFX/Equips/GentleSnow.pkfx")
pine.reset()  # (4)!

assets.place("Trees/Pine_03", 40, 60)  # (5)!
assets.place("Models/Doodads/CrystalCoast/Lightshafts_Day", 90, 80)  # (6)!
assets.place(bundle.model("assets/statue.prefab"), 70, 50, scale=2)  # (7)!
assets.place_unit("peewee_unit_id", 60, 40)  # (8)!
```

1. `show()` shows it again.
2. On the ground. `move(42, 61, y=3)` puts it at a height.
3. Scale relative to the original size, up to 10.
4. Restore the original state.
5. A copy of a doodad.
6. A game model.
7. A plugin's model.
8. A unit type's model as shown in the build preview. `turn=` sets its orientation.

`place` and `place_unit` return a `Doodad` that you can move, rotate, resize and hide like a map
doodad. `reset()` removes it. Placed unit models are visual only: there is no actual unit to
select or target. `ring("hover")` and `ring("selected")` show the game's partial hover ring or
full selection ring. The ring is red by default for an enemy unit (`side="mine"` is green,
`"ally"` is yellow). `ring(None)` removes it.

`place_unit(..., pickable=True)` gives the model the hitbox of its unit type. The game then
detects the cursor over it like a unit. It raises `model.hovered`, `model.unhovered` and
`model.clicked` (with `button`), each with `ev.model` referencing the model itself (models
compare by `path`). Clicking it does not issue a ground order. `on_click`, `on_hover` and
`on_unhover` register callbacks for that model until it is reset. Any of them makes the model
pickable.

```python
from proleak import assets


def lit(ev):
    ev.model.ring("hover")


def unlit(ev):
    ev.model.ring(None)


assets.place_unit("peewee_unit_id", 60, 40, on_hover=lit, on_unhover=unlit)
```

The game loads and creates models and starts effects over several frames, spending a few
milliseconds per frame. These calls return immediately, and their results appear one or more
frames later.

`replace_map(model)` replaces the map's ground and decorations whenever the map loads. It
accepts a game or bundle model, or a bundle scene (a name ending in `.unity`, loaded alongside
the game scene). `restore_map()` restores the original map. Lanes, the build grid and unit paths
remain unchanged. Only the visuals change.

## Effects

Game effect paths look like `Particles/VFX/Effects/GoldCoins.pkfx`. `swap_effect(path, to)`
replaces future instances of `path` with `to`. `restore_effect(path)` restores the original
effect.

## Lane skins drawn by a shader

`lane_shader(lane, material)` renders a material from a plugin bundle over a lane each frame,
above the lane skin and below the build grid. The original skin shows through transparent areas
of the material's output (alpha). The material receives the time, phase, original lane skin
(`_Floor`), the position and velocity of each visible unit in texture coordinates, its footprint
and side, and the lane number (`_Lane`, a unique seed for each lane). `values={...}` sets
initial values, and `set(name, value)` updates values later, such as the percentage leaked last
wave. Unity provides the size of `_MainTex` in `_MainTex_TexelSize`. With `feedback=True`, the
material receives its previous frame's output, allowing persistent state such as accumulating
heat or spreading ripples. A `display` material colors that state on the lane. It receives the
same values, including unit data, so it can render state and react to units in one pass. The
material renders on every lane each frame, so its state keeps building out of view. The display
renders only for lanes a camera sees, once per frame before that camera renders, so a lane out
of view costs only its material. Lane shaders work on any server because the game's lane skins
are free.

With `surface=True`, the final material renders directly on the lane in the scene from each
camera's perspective. This allows depth effects such as holes or raised surfaces. It receives
`_LaneFromWorld`, a matrix that converts a world point to its texture position and height above
the lane, and the scene camera position. Transparent areas show the original skin, and the build
grid remains on top. A material that declares `_LaneLook` also receives a top-down view of the
lane without units, with `_LaneLookFromLane` mapping lane coordinates to that texture. This lets
a surface reproduce the lane's appearance inside a hole. A `lift` raises the layer above the
lane and renders it after the units, hiding parts of units below it, like deep water. The
material receives this height as `_Lift`.

Build the bundle for Windows from the plugin's `bundle` folder. Use a ShaderLab `CGPROGRAM` pass
with `Graphics.Blit` (`vert_img`, `v2f_img`). A surface material uses a transparent pass with
its own vertex and fragment programs (`Blend SrcAlpha OneMinusSrcAlpha`, `ZWrite Off`).

## Lighting

`set_lighting` sets any of:

| Argument | Sets |
|---|---|
| `theme` | the game's `day`, `night` or `fade` lighting |
| `lock=True` | keep the chosen theme even when the game requests another (it changes between day and night with its phases) |
| `color` | the main light's colour, `(red, green, blue)` from 0 to 1 |
| `intensity` | the main light's intensity, 0 to 10 |
| `ambient` | the ambient light's colour, `(red, green, blue)` from 0 to 1 |

Unspecified settings keep their default values. `reset_lighting()` restores the original lighting.
