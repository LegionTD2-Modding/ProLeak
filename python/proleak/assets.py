"""The game's assets as this player hears and sees them: sounds, music, models, the map, effects and lighting.

A plugin plays the game's sounds and effects wherever it likes, places the game's models or its
own (from a Unity asset bundle in its folder), puts its own sounds and models in place of the
game's, moves, hides and resizes the map's decorations, shows a model in place of the whole map,
and sets the lighting. The changes reach this player only.

What players buy (skins, monuments, and the models, effects and sounds that come with them) is a
cosmetic: a call that names one works on a local ProLeak server only, raises `NotAllowedHere`
elsewhere, and what it changed goes back to the game's own as the player leaves the local game.
What a plugin changes during a game goes back to the game's own as the player leaves that game,
and everything it changed goes back when the plugin unloads. A plugin registers the game's
assets it uses while it loads ([register][proleak.assets.register]).
"""
from __future__ import annotations

import json
import math
import re
from collections.abc import Callable, Mapping
from typing import TYPE_CHECKING

from . import _runtime, data
from .errors import mapped
from .world import Unit

if TYPE_CHECKING:
    from ._events import Event


class Sound:
    """A sound file of the plugin, from [load_sound][proleak.assets.load_sound].

    Example:
        from proleak import assets, on, sfx

        ding = assets.load_sound("sounds/ding.wav")

        @on("wave.ended")
        def ended(ev):
            if ding.state == "ready":
                sfx.play_global(ding.path)
    """

    def __init__(self, handle, file):
        self._handle = handle
        self.file: str = file
        """The file's path in the plugin folder."""

    @property
    def path(self) -> str:
        """Where the game finds the sound once ready: any call that takes a sound path takes it."""
        with mapped():
            return str(_runtime.bridge().AssetSoundPath(self._handle))

    @property
    def state(self) -> str:
        """`"loading"`, `"ready"`, or `"failed: "` and the reason. A sound loads in the background."""
        with mapped():
            return str(_runtime.bridge().AssetState(self._handle))

    def __repr__(self):
        return f"Sound({self.file!r})"


class Bundle:
    """A Unity asset bundle of the plugin, from [load_bundle][proleak.assets.load_bundle].

    Example:
        from proleak import assets, log, on

        statues = assets.load_bundle("plugin.bundle")

        @on("game.started")
        def place(ev):
            if statues.state == "ready":
                log.info(statues.names())
                assets.place(statues.model("assets/statue.prefab"), 70, 50, scale=2)
    """

    def __init__(self, handle, file):
        self._handle = handle
        self.file: str = file
        """The file's path in the plugin folder."""

    @property
    def state(self) -> str:
        """`"loading"`, `"ready"`, or `"failed: "` and the reason."""
        with mapped():
            return str(_runtime.bridge().AssetState(self._handle))

    def names(self) -> list[str]:
        """The assets and scenes the bundle holds, such as `"assets/models/tower.prefab"` and
        `"assets/scenes/arena.unity"`, or empty while it loads."""
        with mapped():
            return json.loads(str(_runtime.bridge().AssetBundleNames(self._handle)))

    def model(self, name: str) -> str:
        """The path of the bundle's model `name` (one of [names][proleak.assets.Bundle.names]), for
        [place][proleak.assets.place], [replace][proleak.assets.replace] and [replace_map][proleak.assets.replace_map].

        Args:
            name: One of [names][proleak.assets.Bundle.names], such as `"assets/statue.prefab"`.
        """
        return f"bundle:{self._handle}:{name}"

    def __repr__(self):
        return f"Bundle({self.file!r})"


class Effect:
    """An effect playing, from [play_effect][proleak.assets.play_effect].

    Example:
        from proleak import assets, on

        SNOW = "Particles/VFX/Equips/GentleSnow.pkfx"
        assets.register(SNOW)
        snow = None

        @on("phase.changed")
        def weather(ev):
            global snow
            if ev.phase == "fight":
                snow = assets.play_effect(SNOW, 40, 60)
            elif snow is not None:
                snow.stop()
    """

    def __init__(self, handle, path):
        self._handle = handle
        self.path: str = path
        """The effect's path."""

    def stop(self) -> None:
        """Ends the effect."""
        with mapped():
            _runtime.bridge().AssetEffectStop(self._handle)


_UNIT_TYPE = re.compile(r"[a-z0-9_]+")


class LaneShader:
    """A lane's skin drawn by a shader, from [lane_shader][proleak.assets.lane_shader].

    Example:
        from proleak import assets, on

        lanes = assets.load_bundle("plugin.bundle")
        heat = assets.lane_shader(1, lanes.model("assets/lanes/heat.mat"),
                                  display=lanes.model("assets/lanes/show.mat"),
                                  feedback=True)

        @on("player.leaked")
        def leaked(ev):
            heat.set("_Leak", ev.percent / 100)
    """

    def __init__(self, handle, lane):
        self._handle = handle
        self.lane: int = lane
        """The lane it draws."""

    def set(self, name: str, value: float | tuple[float, ...]) -> None:
        """Sets a value the shader reads each frame, from now on.

        Args:
            name: The material's property, such as `"_Leak"`.
            value: A number, or two to four numbers (a vector).
        """
        values = [value] if isinstance(value, (int, float)) else list(value)
        if not 1 <= len(values) <= 4:
            raise ValueError("a shader value is a number or two to four numbers")
        with mapped():
            _runtime.bridge().AssetLaneShaderSet(self._handle, str(name), ",".join(repr(float(v)) for v in values))

    def unit_values(self, values: Mapping[str, float]) -> None:
        """Gives each unit of these types a number the shader reads with it (`_UnitsInfo`'s w, and
        a fallen unit's in `_Fallen`). A unit of any other type reads 0. Each call replaces the
        last.

        Args:
            values: A number for each unit type, such as `{"crab_unit_id": 2}`.

        Example:
            shader.unit_values({"crab_unit_id": 1, "mecha_unit_id": 2})
        """
        pairs = []
        for unit_type, value in values.items():
            number = float(value)
            if not isinstance(unit_type, str) or not _UNIT_TYPE.fullmatch(unit_type) or not math.isfinite(number):
                raise ValueError("a unit value is a unit type and a finite number")
            pairs.append(f"{unit_type}={number!r}")
        with mapped():
            _runtime.bridge().AssetLaneShaderUnitValues(self._handle, ";".join(pairs))

    def remove(self) -> None:
        """Gives the lane its skin back."""
        with mapped():
            _runtime.bridge().AssetLaneShaderStop(self._handle)


def lane_shader(lane: int, material: str, *, display: str | None = None, feedback: bool = False,
                surface: bool = False, size: tuple[int, int] = (512, 1024), lift: float = 0.0,
                values: Mapping[str, float | tuple[float, ...]] | None = None) -> LaneShader:
    """Draws over a lane's skin with a shader: each frame `material` draws into a texture shown on a
    layer over the lane, above its skin (the game's, or the player's own lane skin) and below the
    build grid. The skin shows through wherever the texture is transparent.

    Every frame the material reads:

    | Property | |
    |---|---|
    | `_LaneTime` | seconds, a float |
    | `_Lane` | the lane, 1 to 8 (a seed that tells the lanes apart) |
    | `_Phase` | 0 in a build phase, 1 in a fight |
    | `_Floor` | the lane's own skin |
    | `_UnitCount` | how many units stand on the lane (at most 64) |
    | `_Units[64]` | each unit's place on the texture and its speed there: `(u, v, du/dt, dv/dt)` |
    | `_UnitsInfo[64]` | each unit's footprint radius (in u), side (1 the lane's team, -1 the other), 1 when it flies (0 on the ground) and its type's value from [LaneShader.unit_values][proleak.assets.LaneShader.unit_values] |
    | `_FallenCount` | how many units fell on the lane in the last 2 s (at most 16) |
    | `_Fallen[16]` | each fallen unit's place on the texture, the seconds since it fell and its type's value: `(u, v, seconds, value)` |
    | `_FallenInfo[16]` | what each fallen unit was as it stood, as `_UnitsInfo` gives it: `(radius, side, flies, value)` |
    | `_Grid` | where the lane's build grid lies on the texture: `(u_min, v_min, u_max, v_max)` |
    | `_Block` | one block's (map unit's) size on the texture: `(u, v)` |
    | `_MainTex` | with `feedback`, what it drew the frame before (transparent black on the first frame), else the lane's skin |
    | `_MainTex_TexelSize` | Unity's: `(1 / width, 1 / height, width, height)` of `_MainTex`, the texture's size with `feedback` |
    | `_LaneLook` | what the game draws on the lane under the layer, from straight above and lit as the scene is, without the units, the shaders' layers, the build grid or the build cursor, drawn again every 15 frames, and only for a material that declares it |
    | `_LaneLookFromLane` | a matrix from a point of the lane `(u, v, height, 1)` to its place on `_LaneLook` |

    and every value given in `values` or to [LaneShader.set][proleak.assets.LaneShader.set]. A
    `display` reads the same, with what `material` drew as `_MainTex`.

    With `surface`, the last material (`display`, else `material`) draws on the lane's layer in the
    scene, as any model of the map does, instead of into a texture. It sees the scene's camera, so
    what it draws can have a depth (a hole, a relief) that each camera sees from its own place. It
    also reads `_LaneFromWorld`, a matrix from a world point to its place on the texture and its
    height over the lane in map units, `(u, v, height, 1)`. A ray from the camera keeps its planes
    in those coordinates, so the shader finds walls at a constant u or v and a floor at a constant
    height. `_MainTex` is the lane's skin, or what `material` drew when `display` shows it.

    A `lift` raises the surface layer over the lane and draws it after the scene's solid models,
    tested against their depth: the part of each unit lower than the layer is hidden behind it,
    as if it stood in water that high. Such a layer covers the lane with whatever it draws, so it
    is mostly transparent: a second shader over a lane whose skin another one draws. It is a grid
    of points across the lane (64 by 32 quads), so the material's vertex function may move them
    and shape the surface, lower in one place than another. Its material reads the lift as
    `_Lift`.

    Args:
        lane: The lane, 1 to 8.
        material: A material of one of the plugin's bundles, from
            [Bundle.model][proleak.assets.Bundle.model].
        display: A second material, which draws what `material` drew (as `_MainTex`) into what the
            lane shows: with `feedback`, `material` keeps a state (a heat, a height) and `display`
            colours it.
        feedback: True gives `material` its own last frame as `_MainTex`, kept at half precision.
            With `surface`, it needs a `display` to show what it keeps.
        surface: True draws the last material on the lane in the scene, with the camera.
        size: The texture's width and height in pixels, 16 to 2048 each.
        lift: With `surface`, how far over the lane the layer stands, in map units (0 to 2).
        values: Values the materials start with, as [LaneShader.set][proleak.assets.LaneShader.set]
            takes them: `{"_Leak": 0.5}`.

    Example:
        from proleak import assets, game

        lanes = assets.load_bundle("plugin.bundle")
        heat = lanes.model("assets/lanes/heat.mat")
        show = lanes.model("assets/lanes/show.mat")

        @game.on_start
        def draw():
            for lane in (1, 2):
                assets.lane_shader(lane, heat, display=show, feedback=True,
                                   size=(128, 256), values={"_Decay": 0.02})
    """
    _runtime.require_main("assets.lane_shader")
    width, height = size
    lift = float(lift)
    if not 0.0 <= lift <= 2.0 or (lift > 0.0 and not surface):
        raise ValueError("lift is 0 to 2 map units, and only on the surface")
    with mapped():
        handle = _runtime.bridge().AssetLaneShader(int(lane), str(material), None if display is None else str(display), bool(feedback),
                                                  bool(surface), int(width), int(height), float(lift))
    shader = LaneShader(handle, int(lane))
    shader.set("_Lane", int(lane))
    if lift > 0.0:
        shader.set("_Lift", lift)
    for name, value in (values or {}).items():
        shader.set(name, value)
    return shader


def _path(source):
    if isinstance(source, Sound):
        return source.path
    if isinstance(source, str):
        return source
    raise TypeError("expected a Sound or a path")


def register(*paths: str) -> None:
    """Registers the game's sounds, models and effects this plugin uses, such as
    `"Sounds/Effects/GoldCoins"`, `"Models/Characters/Mech/Zeus"` and
    `"Particles/VFX/Equips/GentleSnow.pkfx"`.

    It works while the plugin loads (in its module or `on_load`). The game loads every registered
    asset ahead under a popup that reads "Loading ProLeak": at the game's start before its login,
    and when the plugin is turned on or reloaded from the Mods page. A game's
    loading screen also waits until they have all loaded, so their first use costs nothing. A call
    naming a game path the plugin did not register raises `ValueError`. The map's doodads, the
    plugin's own sounds and bundle models need no registering. A mode registers the assets only it
    uses with [modes.mode][proleak.modes.mode]'s `assets`.

    Args:
        paths: The game paths: sounds, models and effects, such as `"Sounds/Effects/GoldCoins"`.

    Example:
        from proleak import assets

        assets.register(
            "Sounds/Effects/GoldCoins",
            "Particles/VFX/Equips/GentleSnow.pkfx",
            "Models/Characters/Mech/APS",
        )
    """
    _runtime.require_main("assets.register")
    with mapped():
        _runtime.bridge().AssetRegister(json.dumps([str(p) for p in paths]))


def load_sound(file: str) -> Sound:
    """Loads a WAV or OGG file of the plugin's folder (at most 32 MB), such as `"music/theme.ogg"`,
    while the plugin loads (in its module or `on_load`).

    The sound loads in the background, and whatever it is given to do waits for it.

    Args:
        file: The file's path in the plugin's folder, such as `"music/theme.ogg"`.

    Example:
        from proleak import assets

        assets.register("Sounds/Music/Menu")
        theme = assets.load_sound("music/theme.ogg")
        # The main menu's music.
        assets.replace("Sounds/Music/Menu", theme)
    """
    _runtime.require_main("assets.load_sound")
    with mapped():
        return Sound(_runtime.bridge().AssetSoundLoad(str(file)), str(file))


def load_bundle(file: str) -> Bundle:
    """Loads a Unity asset bundle of the plugin's folder (at most 256 MB) while the plugin loads (in
    its module or `on_load`). It loads in the background. A plugin's bundle is `"plugin.bundle"`,
    which the registry builds from its `bundle` folder.

    Args:
        file: The file's path in the plugin's folder, such as `"plugin.bundle"`.

    Example:
        from proleak import assets

        robots = assets.load_bundle("plugin.bundle")
        assets.register("Models/Characters/Mech/APS")
        robot = robots.model("assets/robot.prefab")
        assets.replace("Models/Characters/Mech/APS", robot)
    """
    _runtime.require_main("assets.load_bundle")
    with mapped():
        return Bundle(_runtime.bridge().AssetBundleLoad(str(file)), str(file))


def play_sound(sound: Sound | str, *, at: tuple[float, float] | None = None, unit: Unit | int | None = None) -> None:
    """Plays a sound everywhere, at a map point, or from a unit.

    Args:
        sound: A [Sound][proleak.assets.Sound], or a path of the game's sounds such as
            `"Sounds/Effects/GoldCoins"`.
        at: A map point `(x, z)` to play it at. None: everywhere.
        unit: A unit to play it from, as a [Unit][proleak.world.Unit] or its id.

    Example:
        from proleak import assets, on

        assets.register("Sounds/Effects/GoldCoins")

        @on("unit.died")
        def coins(ev):
            if ev.bounty_receiver is not None and ev.bounty_receiver.is_me:
                assets.play_sound("Sounds/Effects/GoldCoins", unit=ev.killer)
    """
    _runtime.require_main("assets.play_sound")
    path = _path(sound)
    with mapped():
        if unit is not None:
            _runtime.bridge().AssetPlaySound(path, "from", 0.0, 0.0, int(getattr(unit, "id", unit)))
        elif at is not None:
            _runtime.bridge().AssetPlaySound(path, "at", float(at[0]), float(at[1]), 0)
        else:
            _runtime.bridge().AssetPlaySound(path, "global", 0.0, 0.0, 0)


def play_effect(path: str, x: float | None = None, z: float | None = None, *, unit: Unit | int | None = None, y: float | None = None,
                seconds: float = 0.0, scale: float = 1.0) -> Effect:
    """Plays one of the game's effects at a map point, or on a unit, following it and ending with it.

    An effect is laid out from its own origin as the game made it. Unit effects (`Equips/`,
    `Buffs/`) stand around that point, and the map-wide ones under `Environment/` (the seasonal
    `FallingSnow.pkfx`) spread from it over the whole map, as the game plays them at `(0, 0)`.

    Args:
        path: A path of the game's effects, such as `"Particles/VFX/Equips/GentleSnow.pkfx"`.
        x: The map point's x. Give `x` and `z`, or `unit`.
        z: The map point's z.
        unit: A unit to play it on, as a [Unit][proleak.world.Unit] or its id.
        y: The height: above the ground at a map point, above the unit's feet on a unit. None: on
            the ground.
        seconds: How long it plays. 0 plays it until [Effect.stop][proleak.assets.Effect.stop] or
            the end of the game.
        scale: Its size against its own, above 0 and at most 10.

    Example:
        from proleak import assets, on

        SNOW = "Particles/VFX/Equips/GentleSnow.pkfx"
        assets.register(SNOW)

        @on("unit.built")
        def sparkle(ev):
            if ev.player.is_me:
                assets.play_effect(SNOW, unit=ev.unit, seconds=3)
    """
    _runtime.require_main("assets.play_effect")
    if (unit is None) == (x is None or z is None):
        raise TypeError("play_effect plays at a map point (x, z) or on a unit, one of them")
    target = -1 if unit is None else int(getattr(unit, "id", unit))
    with mapped():
        handle = _runtime.bridge().AssetEffectPlay(str(path), float(x or 0.0), float(z or 0.0), math.nan if y is None else float(y), float(seconds),
                                                   float(scale), target)
    return Effect(handle, str(path))


def replace(path: str, source: Sound | str) -> None:
    """Puts `source` in place of the game's sound or model at `path`, from the next time the game loads it.

    A path another plugin changed raises `ValueError` with its name.

    Args:
        path: The game's sound or model, such as `"Sounds/Music/Menu"` or
            `"Models/Characters/Mech/APS"`.
        source: A [Sound][proleak.assets.Sound], a model of a [Bundle][proleak.assets.Bundle], or
            another path of the game's.

    Example:
        from proleak import assets

        assets.register("Sounds/Units/APS_Attack")
        assets.replace("Sounds/Units/APS_Attack", assets.load_sound("pew.wav"))
    """
    _runtime.require_main("assets.replace")
    with mapped():
        _runtime.bridge().AssetReplace(str(path), _path(source))


def replace_ui_sound(name: str, sound: Sound | str) -> None:
    """Plays `sound` in place of a UI sound, by its name in [sfx.names][proleak.sfx.names].

    Args:
        name: The UI sound's name, one of [sfx.names][proleak.sfx.names], such as `"click"`.
        sound: A [Sound][proleak.assets.Sound], or a path of the game's sounds.

    Example:
        from proleak import assets

        assets.replace_ui_sound("click", assets.load_sound("click.wav"))
    """
    replace("ui:" + str(name), sound)


def restore(path: str) -> None:
    """Gives the game its own asset at `path` back. A path the plugin did not replace is ignored.

    Args:
        path: The path given to [replace][proleak.assets.replace].

    Example:
        from proleak import assets, chat

        @chat.command("stock-music")
        def stock(cmd):
            assets.restore("Sounds/Music/Menu")
    """
    _runtime.require_main("assets.restore")
    with mapped():
        _runtime.bridge().AssetRestore(str(path))


def restore_ui_sound(name: str) -> None:
    """Gives the game its own UI sound `name` back.

    Args:
        name: The UI sound's name, one of [sfx.names][proleak.sfx.names], such as `"click"`.
    """
    restore("ui:" + str(name))


def changed() -> list[str]:
    """What this plugin changed: replaced paths, doodads, effects, the map and the lighting.

    Example:
        from proleak import assets, chat

        @chat.command("changes")
        def changes(cmd):
            cmd.reply(", ".join(assets.changed()) or "nothing changed")
    """
    with mapped():
        return json.loads(str(_runtime.bridge().AssetChanged()))


def loaded() -> list[str]:
    """The paths of the sounds and models the game has loaded since it started, sorted: the paths to replace.

    Example:
        from proleak import assets, chat

        # In the chat: !paths music
        @chat.command("paths")
        def paths(cmd):
            wanted = cmd.raw.lower()
            for path in assets.loaded():
                if wanted in path.lower():
                    cmd.reply(path)
    """
    _runtime.require_main("assets.loaded")
    with mapped():
        return json.loads(str(_runtime.bridge().AssetLoaded()))


def add_music(sound: Sound) -> None:
    """Adds `sound` to the music of each game, after the game's own tracks.

    Args:
        sound: A [Sound][proleak.assets.Sound] from [load_sound][proleak.assets.load_sound].

    Example:
        from proleak import assets

        assets.add_music(assets.load_sound("music/theme.ogg"))
    """
    _runtime.require_main("assets.add_music")
    with mapped():
        _runtime.bridge().AssetMusicAdd(_handle(sound))


def remove_music(sound: Sound) -> None:
    """Takes `sound` out of the music of the games to come.

    Args:
        sound: A sound given to [add_music][proleak.assets.add_music].
    """
    with mapped():
        _runtime.bridge().AssetMusicRemove(_handle(sound))


def play_music(sound: Sound) -> None:
    """Plays `sound` as the music now, until the game changes its music. It must be ready.

    Args:
        sound: A [Sound][proleak.assets.Sound] from [load_sound][proleak.assets.load_sound]. Its
            `state` must be `ready`.

    Example:
        from proleak import assets, on

        theme = assets.load_sound("music/theme.ogg")

        @on("wave.started")
        def boss(ev):
            if ev.wave == 21 and theme.state == "ready":
                assets.play_music(theme)
    """
    _runtime.require_main("assets.play_music")
    with mapped():
        _runtime.bridge().AssetMusicPlay(_handle(sound))


def stop_music() -> None:
    """Stops the music playing."""
    _runtime.require_main("assets.stop_music")
    with mapped():
        _runtime.bridge().AssetMusicStop()


def _handle(sound):
    if not isinstance(sound, Sound):
        raise TypeError("expected a Sound from assets.load_sound")
    return sound._handle


class Doodad:
    """One decoration of the map (a tree, a rock, a building, a light), or a model a plugin placed.

    A tree painted on the terrain (path `Terrain/<kind>/<n>`) only shows or hides.

    From [doodads][proleak.assets.doodads], [place][proleak.assets.place] and
    [place_unit][proleak.assets.place_unit]. Changing a doodad
    holds it for this plugin until [reset][proleak.assets.Doodad.reset], or until the player
    leaves the game the change was made in.

    Example:
        from proleak import assets, on

        snow = "Particles/VFX/Equips/GentleSnow.pkfx"
        assets.register(snow)

        @on("game.started")
        def garden(ev):
            pine = assets.doodad("Trees/Pine_03")
            # On the ground (move(42, 61, y=3) puts it at a height).
            pine.move(42, 61)
            pine.turn_to(90)
            pine.resize(1.5)
            pine.show_effect(snow)
    """

    def __init__(self, row):
        self.path: str = row["path"]
        """Where it sits under the map's doodads, such as `"Trees/Pine_03"`; a placed model's id."""
        self.x: float = float(row["x"])
        """Map x."""
        self.y: float = float(row["y"])
        """Height."""
        self.z: float = float(row["z"])
        """Map z."""
        self.turn: float = float(row["turn"])
        """Its turn in degrees."""
        self.scale: float = float(row["scale"])
        """Its size against its own."""
        self.visible: bool = bool(row["visible"])
        """Whether it shows."""
        self.effect: str = row.get("effect") or ""
        """The effect it shows; empty for none."""
        self.children: int = int(row.get("children") or 0)
        """How many doodads sit directly under it: a group such as `"DoodadsV1/_ROCKS"` holds
        others (hiding it hides them all); 0 for a single model."""
        self.like: str | None = row.get("like")
        """For a placed model: the model it shows."""

    def __repr__(self):
        return f"Doodad({self.path!r}, x={self.x:g}, z={self.z:g})"

    def __eq__(self, other):
        return isinstance(other, Doodad) and other.path == self.path

    def __hash__(self):
        return hash(self.path)

    def _set(self, **look):
        with mapped():
            _runtime.bridge().AssetDoodadSet(self.path, json.dumps(look))

    def hide(self) -> None:
        """It no longer shows."""
        self._set(visible=False)

    def show(self) -> None:
        """It shows again."""
        self._set(visible=True)

    def move(self, x: float, z: float, y: float | None = None) -> None:
        """It stands at map point `(x, z)`, on the ground or at height `y`.

        Args:
            x: The map point's x.
            z: The map point's z.
            y: The height. None: on the ground.
        """
        look = {"x": float(x), "z": float(z)}
        if y is not None:
            look["y"] = float(y)
        self._set(**look)

    def turn_to(self, degrees: float) -> None:
        """It faces `degrees` round the vertical axis.

        Args:
            degrees: The direction it faces, in degrees round the vertical axis.
        """
        self._set(turn=float(degrees))

    def resize(self, scale: float) -> None:
        """Its size against its own, above 0 and at most 10.

        Args:
            scale: Its size against its own, above 0 and at most 10.
        """
        self._set(scale=float(scale))

    def show_effect(self, path: str) -> None:
        """Its effects show the game's effect at `path` (an empty path shows none).

        Args:
            path: A path of the game's effects, such as
                `"Particles/VFX/Equips/GentleSnow.pkfx"`. An empty path shows none.
        """
        self._set(effect=str(path))

    def ring(self, state: str | None, side: str = "enemy") -> None:
        """The game's selection ring under it, as the game rings a unit: `"hover"` shows it half
        seen and the game's hover cursor, `"selected"` whole, None takes it away. A unit's model
        takes its unit type's ring size.

        Args:
            state: `"hover"`, `"selected"` or None.
            side: Whose unit it shows, coloured as the game does: `"mine"` (green), `"ally"`
                (yellow) or `"enemy"` (red).

        Example:
            from proleak import assets, on

            @on("game.started")
            def marked(ev):
                statue = assets.place_unit("peewee_unit_id", 42, 61)
                statue.ring("selected", side="mine")
        """
        if state not in (None, "hover", "selected"):
            raise ValueError(f"a ring is 'hover', 'selected' or None, not {state!r}")
        if side not in ("mine", "ally", "enemy"):
            raise ValueError(f"a ring's side is 'mine', 'ally' or 'enemy', not {side!r}")
        self._set(ring=state or "", ring_side=side)

    def reset(self) -> None:
        """It looks as the game made it again. A placed model goes, and with it its
        [place_unit][proleak.assets.place_unit] callbacks."""
        with mapped():
            _runtime.bridge().AssetDoodadReset(self.path)
        _placed.pop(self.path, None)
        for calls in _model_calls.values():
            calls.pop(self.path, None)


_placed = {}            # path -> the Doodad place or place_unit handed back
_model_calls = {}       # plugin id -> {path: {event: callback}}
_MODEL_EVENTS = {"on_click": "model.clicked", "on_hover": "model.hovered", "on_unhover": "model.unhovered"}


def _model(path):
    """The model a `model.*` event names: the plugin's own object while it stands, else a handle
    with its path (equal to the plugin's object, as models compare by path)."""
    placed = _placed.get(path)
    if placed is not None:
        return placed
    return Doodad({"path": path, "x": 0.0, "y": 0.0, "z": 0.0, "turn": 0.0, "scale": 1.0, "visible": False})


def _call_model(owner, path, callbacks):
    """Route the model events of `path` to `callbacks` ({event: fn(ev)}), as plugin `owner`."""
    from ._api import on
    calls = _model_calls.get(owner)
    if calls is None:
        calls = _model_calls[owner] = {}
        _runtime.own(owner, "model callbacks", lambda: _model_calls.pop(owner, None))
        for event in _MODEL_EVENTS.values():
            def route(ev, event=event):
                fn = _model_calls.get(owner, {}).get(ev.model.path, {}).get(event)
                if fn is not None:
                    fn(ev)
            on(event)(route)
    calls[path] = callbacks


def doodads(*, near: tuple[float, float] | None = None, radius: float | None = None) -> list[Doodad]:
    """The map's decorations now, the placed models among them. The list is empty while no map is loaded.

    Without `near`, every group and model under the map's doodads is listed (some 2500 on the
    Legion TD 2 map), which costs a good part of a handler's time budget: ask for the area
    needed, keep a full list rather than asking again, and use [doodad][proleak.assets.doodad]
    for one whose path is known.

    Args:
        near: A map point `(x, z)`. Give it with `radius`. None: the whole map.
        radius: How far from `near` a doodad may stand, on the ground plane.

    Example:
        from proleak import assets, on

        @on("game.started")
        def clear(ev):
            for doodad in assets.doodads(near=(40, 60), radius=8):
                if doodad.children == 0:
                    doodad.hide()
    """
    _runtime.require_main("assets.doodads")
    if (near is None) != (radius is None):
        raise ValueError("assets.doodads: near and radius go together")
    with mapped():
        if near is None:
            rows = _runtime.bridge().AssetDoodadsJson()
        else:
            rows = _runtime.bridge().AssetDoodadsNearJson(float(near[0]), float(near[1]), float(radius))
        return [Doodad(r) for r in json.loads(str(rows))]


def doodad(path: str) -> Doodad:
    """The map's doodad at `path`. It raises `KeyError` when the map has none there.

    Args:
        path: The doodad's path under the map's doodads, such as `"Trees/Pine_03"` (siblings of one
            name are `#2`, `#3`).

    Example:
        from proleak import assets, on

        @on("game.started")
        def bigger(ev):
            try:
                assets.doodad("Trees/Pine_03").resize(1.5)
            except KeyError:
                # A map without it.
                pass
    """
    _runtime.require_main("assets.doodad")
    with mapped():
        row = json.loads(str(_runtime.bridge().AssetDoodadJson(str(path))))
    if row is None:
        raise KeyError(f"the map has no doodad {path!r}; assets.doodads() lists them")
    return Doodad(row)


def place(model: str, x: float, z: float, *, y: float | None = None, turn: float = 0.0, scale: float = 1.0) -> Doodad:
    """Places a model at map point `(x, z)`, and returns it.

    Args:
        model: A doodad's path (copies it), a model of the game such as
            `"Models/Characters/Mech/APS"`, or a model of a [Bundle][proleak.assets.Bundle].
        x: The map point's x.
        z: The map point's z.
        y: The height. None: on the ground.
        turn: The direction it faces, in degrees round the vertical axis.
        scale: Its size against its own, above 0 and at most 10.

    Example:
        from proleak import assets, on

        assets.register("Models/Characters/Mech/APS")

        @on("game.started")
        def decorate(ev):
            assets.place("Models/Characters/Mech/APS", 42, 61, turn=90)
            # A copy of a doodad.
            assets.place("Trees/Pine_03", 40, 60)
    """
    _runtime.require_main("assets.place")
    look = {"x": float(x), "z": float(z), "turn": float(turn), "scale": float(scale)}
    if y is not None:
        look["y"] = float(y)
    with mapped():
        path = str(_runtime.bridge().AssetPlace(str(model), json.dumps(look)))
    return Doodad({"path": path, "x": x, "y": y or 0.0, "z": z, "turn": turn, "scale": scale, "visible": True, "effect": "", "like": model})


def place_unit(unit_type: str, x: float, z: float, *, turn: float | None = None, scale: float = 1.0,
               pickable: bool = False, on_click: Callable[[Event], None] | None = None,
               on_hover: Callable[[Event], None] | None = None,
               on_unhover: Callable[[Event], None] | None = None) -> Doodad:
    """Places a unit type's own model at map point `(x, z)`, as the game previews one (the build
    aimer and the Codex show it so), and returns it. No unit stands behind it: the game selects
    and targets nothing there. [ring][proleak.assets.Doodad.ring] shows the game's own selection
    ring under it. It needs no [register][proleak.assets.register].

    A pickable model takes the cursor as the game's units do, with the hitbox the game gives a
    unit of its type: the plugin hears `model.hovered`, `model.unhovered` and `model.clicked`
    with the model as `ev.model`, and a click on it gives no ground order. `on_click`,
    `on_hover` and `on_unhover` get those events for this model alone, until it is reset.

    Args:
        unit_type: The unit type, such as `"peewee_unit_id"`. One the game does not have raises
            `ValueError`.
        x: The map point's x.
        z: The map point's z.
        turn: The direction it faces, in degrees round the vertical axis. None: as the game
            shows a fighter being placed.
        scale: Its size against its own, above 0 and at most 10.
        pickable: True: hovered and clicked as a unit is.
        on_click: Called with each `model.clicked` event of this model (`ev.button` the
            button). Giving any callback makes the model pickable.
        on_hover: Called with each `model.hovered` event of this model.
        on_unhover: Called with each `model.unhovered` event of this model.

    Example:
        from proleak import assets, game

        def lit(ev):
            ev.model.ring("hover")

        def unlit(ev):
            ev.model.ring(None)

        @game.on_start
        def place():
            assets.place_unit("peewee_unit_id", 42, 61,
                              on_hover=lit, on_unhover=unlit)
    """
    _runtime.require_main("assets.place_unit")
    if data.unit(unit_type) is None:
        raise ValueError(f"assets.place_unit: the game has no unit type {unit_type!r}")
    look = {"x": float(x), "z": float(z), "scale": float(scale)}
    if turn is not None:
        look["turn"] = float(turn)
    callbacks = {event: fn for name, event in _MODEL_EVENTS.items()
                 if (fn := {"on_click": on_click, "on_hover": on_hover, "on_unhover": on_unhover}[name]) is not None}
    if pickable or callbacks:
        look["pickable"] = True
    with mapped():
        path = str(_runtime.bridge().AssetPlace("unit:" + str(unit_type), json.dumps(look)))
    model = _placed[path] = Doodad({"path": path, "x": x, "y": 0.0, "z": z, "turn": turn or 0.0, "scale": scale,
                                    "visible": True, "effect": "", "like": "unit:" + str(unit_type)})
    if callbacks:
        _call_model(_runtime.owner_of(), path, callbacks)
    return model


def swap_effect(path: str, to: str) -> None:
    """Shows the game's effect `to` wherever the game starts the effect `path`, from then on.

    Args:
        path: The game's effect to show something else for, such as
            `"Particles/VFX/Effects/GoldCoins.pkfx"`.
        to: The game's effect to show in its place.

    Example:
        from proleak import assets

        coins = "Particles/VFX/Effects/GoldCoins.pkfx"
        snow = "Particles/VFX/Equips/GentleSnow.pkfx"
        assets.register(coins, snow)
        assets.swap_effect(coins, snow)
    """
    _runtime.require_main("assets.swap_effect")
    with mapped():
        _runtime.bridge().AssetEffectSwap(str(path), str(to))


def restore_effect(path: str) -> None:
    """The game shows its own effect at `path` again.

    Args:
        path: The path given to [swap_effect][proleak.assets.swap_effect].
    """
    with mapped():
        _runtime.bridge().AssetEffectRestore(str(path))


def replace_map(model: str) -> None:
    """Shows `model` in place of the map's ground and decorations, on every map load: a model of
    the game, or a model or scene (a name ending `.unity`) of a [Bundle][proleak.assets.Bundle].
    Lanes, units and placing stay the game's.

    Args:
        model: A model of the game, or a model or scene (a name ending `.unity`) of a
            [Bundle][proleak.assets.Bundle].

    Example:
        from proleak import assets

        arena = assets.load_bundle("plugin.bundle")
        assets.replace_map(arena.model("assets/scenes/arena.unity"))
    """
    _runtime.require_main("assets.replace_map")
    with mapped():
        _runtime.bridge().AssetMapReplace(str(model))


def restore_map() -> None:
    """The game's own map again."""
    with mapped():
        _runtime.bridge().AssetMapRestore()


def set_lighting(theme: str | None = None, *, lock: bool = False, color: tuple[float, float, float] | None = None,
                 intensity: float | None = None, ambient: tuple[float, float, float] | None = None) -> None:
    """Sets the map's lighting. What is left out stays the game's.

    Args:
        theme: The game's `"day"`, `"night"` or `"fade"`. None: the game's theme.
        lock: True keeps `theme` whatever theme the game asks for (the game turns day and night with
            its phases).
        color: The main light's colour, `(red, green, blue)` from 0 to 1.
        intensity: The main light's intensity, 0 to 10.
        ambient: The ambient light's colour, `(red, green, blue)` from 0 to 1.

    Example:
        from proleak import assets, on

        @on("phase.changed")
        def mood(ev):
            if ev.phase == "fight":
                warm = (1.0, 0.6, 0.4)
                assets.set_lighting("night", lock=True, color=warm, intensity=1.5)
            else:
                assets.reset_lighting()
    """
    _runtime.require_main("assets.set_lighting")
    look = {"lock": bool(lock)}
    if theme is not None:
        look["theme"] = str(theme)
    if color is not None:
        look["color"] = [float(c) for c in color]
    if intensity is not None:
        look["intensity"] = float(intensity)
    if ambient is not None:
        look["ambient"] = [float(c) for c in ambient]
    with mapped():
        _runtime.bridge().AssetLighting(json.dumps(look))


def reset_lighting() -> None:
    """The game's own lighting again."""
    with mapped():
        _runtime.bridge().AssetLightingReset()
