---
icon: material/image-multiple
---

# Game assets

[`proleak.assets`](api/assets.md) works with the game's assets as this player hears and sees
them: it plays sounds and effects anywhere, places the game's models or a plugin's own anywhere,
puts a plugin's sounds and models in place of the game's, moves and hides the map's decorations,
shows a model in place of the whole map, and sets the lighting. The changes reach this player
only.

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

What players buy is a cosmetic: skins and monument cards (the `Skins/` models), the effects and
sounds a skin brings (its own attack, missile, aura and buff effects with their sounds), and the
monuments' pedestals. ProLeak reads the list from the game's own store data.

!!! warning "Cosmetics change in local games only"

    A call that names a cosmetic works on a local ProLeak server only and raises
    `NotAllowedHere` elsewhere. Everything else works in every game, official ones included.

## Change lifetime

Every change a plugin makes is held by that plugin: another plugin naming the same path, doodad
or effect gets `ValueError` with the first plugin's name. `changed()` lists what the plugin
holds.

A change made during a game (a replaced sound or model, a changed doodad, a placed model, a
played or swapped effect, the map, the lighting) goes back to the game's own as the player
leaves that game, so each game starts from the game's own assets, whichever plugin's mode it
plays. A change made outside a game, in the menu, stays until the plugin undoes it. When the
plugin unloads, everything it changed goes back to the game's own.

## Registering the game's assets

!!! tip "Register while loading"

    A plugin registers every sound, model and effect of the game it uses with
    `register(*paths)` while it loads (in its module or `on_load`). A call naming a path the
    plugin did not register raises `ValueError`, and so does `register` after the plugin has
    loaded.

ProLeak loads each registered asset as the game loads its own on first use, under the game's loading
popup reading "Loading ProLeak". At the game's start the popup comes before the game's login, which
waits until the plugins' assets have loaded, so the main menu opens with them ready. The login also
waits for the rest of ProLeak's start (see
[Troubleshooting](troubleshooting.md#at-the-games-start)). A registered path the game does not have
turns the plugin off. A plugin turned on or reloaded from the Mods page later gets the same popup
for the assets no plugin registered before. A game's loading screen also waits for every registered
asset, and every sound and bundle still loading, so the plugin's first call with one costs nothing.

A game mode lists the assets only it uses in `assets=` of [`modes.mode`](api/modes.md#mode): they
load as the mode's server starts, its loading screen waits for them, and the plugin may use them
while its mode plays.

The map's doodads and the plugin's own sounds and bundle models need no registering.

## Loading a plugin's assets

| Call | Loads | Kept |
|---|---|---|
| `load_sound(file)` | a WAV or OGG file of the plugin's folder, at most 32 MB | a `Sound`, whose `sound.path` is where the game finds it |
| `load_bundle(file)` | a Unity asset bundle of the plugin's folder, at most 256 MB | a `Bundle`. `bundle.names()` lists its assets and scenes, and `bundle.model(name)` gives the path of one |

Both work while the plugin loads (in its module or `on_load`) and load in the background: `state` is
`loading`, `ready`, or `failed:` and the reason. A sound or model given a place while it loads takes
it once ready. A plugin's bundle is `plugin.bundle`, built from its `bundle` folder (see
[The bundle folder](publishing.md#the-bundle-folder)). A game sound needs no loading: every call
that takes a sound takes its path, such as `"Sounds/Effects/GoldCoins"`.

## Playing

`play_sound(sound)` plays a `Sound` or a game sound path everywhere. `at=(x, z)` plays it at a
map point and `unit=` from a unit. `play_effect(path, x, z)` plays a game effect at a map point,
on the ground or at height `y`, and `play_effect(path, unit=unit)` plays it on a unit, following it and
ending with it. It lasts `seconds` (0 keeps it until `effect.stop()` or the end of the game), at
`scale`.

`loaded()` lists the sound and model paths the game has loaded since it started: play the game,
then read the list to find a path.

## Replacing

`replace(path, source)` puts `source` in place of the game's sound or model at `path`, from the
next time the game loads it. `source` is a `Sound`, a bundle model, or another game path:

```python
assets.replace("Sounds/Units/APS_Attack", assets.load_sound("pew.wav"))
robot = bundle.model("assets/robot.prefab")
assets.replace("Models/Characters/Mech/APS", robot)
assets.replace_ui_sound("Click", assets.load_sound("click.wav"))
```

A unit's model comes from its row's `prefabpath` (such as `Models/Characters/Mech/APS`). A model
put in its place shows for every unit of that type and should carry the bones and animations the
game drives. `restore(path)` and `restore_ui_sound(name)` give the game its own back.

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

`add_music(sound)` plays a sound after the game's eight tracks in each game, and
`remove_music(sound)` takes it out. `play_music(sound)` plays a sound as the music now, until the
game changes its music, and `stop_music()` stops it.

## The map

The map's decorations are its doodads: trees, rocks, buildings, lights, the water's effects.
`doodads()` lists those of the map loaded now, each with its `path` under the map's doodads
(siblings of one name are told apart by `#2`, `#3`), its place (`x`, `z`, height `y`), `turn`,
`scale`, `visible`, the `effect` it shows and its `children`: a group such as `DoodadsV1/_ROCKS`
holds the doodads under it (hiding it hides them all), a single model holds none.
`doodads(near=(x, z), radius=r)` lists only those within `r` of a map point. The Legion TD 2 map has
some 2500, and listing them all costs a good part of a handler's
[time budget](writing-plugins.md#time-budgets-and-faults): list the area needed, keep a full list
rather than asking again, and use `doodad(path)` for one whose path is known.

The trees, shrubs, ferns and flowers painted on the terrain are listed too, under
`Terrain/<kind>/<n>` (such as `Terrain/Fern/216`, `n` being the tree's place in the terrain's
list). They have no model of their own: `hide()` and `show()` work on them, and any other
change only logs a warning.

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
3. Against its own size, at most 10.
4. As the game made it.
5. A copy of a doodad.
6. A game model.
7. A plugin's model.
8. A unit type's own model, as the build aimer shows it. `turn=` sets the way it faces.

`place` and `place_unit` return a `Doodad` that moves, turns, resizes and hides like the map's,
and `reset()` removes it. No unit stands behind a unit's model: the game selects and targets nothing
there. `ring("hover")` and `ring("selected")` show the game's own selection ring under it, half
seen with the game's hover cursor or whole, red for an enemy's unit (`side="mine"` green, `"ally"`
yellow). `ring(None)` takes it away.

`place_unit(..., pickable=True)` gives the model the hitbox the game gives a unit of its type.
The game then reports the cursor on it as on a unit: the plugin hears `model.hovered` and
`model.unhovered` as the cursor comes and goes, and `model.clicked` (with `button`) on a click,
each with `ev.model`, the model itself (models compare by their `path`). A click on it gives no
ground order. `on_click`, `on_hover` and `on_unhover` hand one model's events to a function of
its own, until the model is reset. Any of them makes it pickable.

```python
from proleak import assets


def lit(ev):
    ev.model.ring("hover")


def unlit(ev):
    ev.model.ring(None)


assets.place_unit("peewee_unit_id", 60, 40, on_hover=lit, on_unhover=unlit)
```

The game loads and makes models, and starts effects,
over the next frames (a few milliseconds of each), so these calls return at once and their result
shows a frame or more later.

`replace_map(model)` shows a model of the game or of a bundle, or a bundle's scene (a name ending
`.unity`, loaded beside the game's scene), in place of the map's ground and decorations, on every
map load, and `restore_map()` brings the map back. The lanes, the grid and where units walk stay
the game's: the model only changes what the map looks like.

## Effects

The game's effects are paths such as `Particles/VFX/Effects/GoldCoins.pkfx`.
`swap_effect(path, to)` shows `to` wherever the game starts `path` from then on, and
`restore_effect(path)` gives the game its own back.

## Lane skins drawn by a shader

`lane_shader(lane, material)` draws over a lane with a material from one of the plugin's bundles,
every frame. What it draws lies on a layer above the lane's skin and below the build grid. The
skin shows through wherever the material's output is transparent (its alpha). The material reads the
time, the phase, the lane's own skin (`_Floor`) and the units the game draws on the lane: where each
is on the texture and how fast it moves there, its footprint and its side, and the lane's number
(`_Lane`, a seed that tells the lanes apart). `values={...}` gives it values to start with, and
`set(name, value)` hands it any other value later, such as how much of the last wave leaked. Unity
gives it the size of `_MainTex` as `_MainTex_TexelSize`. With `feedback=True` the material also
reads what it drew the frame before, which lets it keep a state (a heat that builds up, a ripple
that spreads), and a `display` material colours that state for the lane. The display reads the same
values as the material, the units included, so it can draw the state and react to the units in one
pass. A shader draws on any server, since the game's own lane skins are free.

With `surface=True` the last material draws on the lane in the scene, seen by each camera from
its own place, which gives it a depth: a hole the lane's walls go down into, a relief. It reads
`_LaneFromWorld`, a matrix from a world point to its place on the texture and its height over the
lane, and the scene's camera position. The skin shows through wherever it is transparent, and the
build grid stays over it. A material that declares `_LaneLook` also reads what the game draws on
the lane, from straight above and without the units, with `_LaneLookFromLane` placing a lane point
on it: a surface can carry the lane's own look down into a hole. A `lift` raises that layer over
the lane and draws it after the units, so the part of each unit below it is hidden, as in water
that deep. The material reads the lift as `_Lift`.

The bundle is built from the plugin's `bundle` folder for Windows, the shader as a ShaderLab
`CGPROGRAM` pass drawn with `Graphics.Blit` (`vert_img`, `v2f_img`). A surface material is a
transparent pass of its own vertex and fragment programs (`Blend SrcAlpha OneMinusSrcAlpha`,
`ZWrite Off`).

## Lighting

`set_lighting` sets any of:

| Argument | Sets |
|---|---|
| `theme` | the game's `day`, `night` or `fade` lighting |
| `lock=True` | the theme stays whatever theme the game asks for (the game turns day and night with its phases) |
| `color` | the main light's colour, `(red, green, blue)` from 0 to 1 |
| `intensity` | the main light's intensity, 0 to 10 |
| `ambient` | the ambient light's colour, `(red, green, blue)` from 0 to 1 |

What is left out stays the game's. `reset_lighting()` gives the game its own lighting back.
