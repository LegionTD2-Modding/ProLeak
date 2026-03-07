"""What this player hears and sees of the game: music, sounds, the map's decorations and effects.

A plugin loads WAV or OGG files from its folder and puts them in place of the game's music and
sounds, or adds them to the music of a game. It moves, hides, resizes and adds the map's
decorations (doodads), and swaps the game's effects. The changes reach this player only, so they
work in every game. Units keep their own sounds and effects: they come with the units and skins
the game sells. Everything a plugin changes goes back to the game's own when the plugin unloads.
"""
from __future__ import annotations

import json

from . import _runtime
from .errors import mapped


class Sound:
    """A sound file of the plugin, from [load_sound][proleak.cosmetics.load_sound]."""

    def __init__(self, handle, file):
        self._handle = handle
        self.file: str = file
        """The file's path in the plugin folder."""

    @property
    def state(self) -> str:
        """`"loading"`, `"ready"`, or `"failed: "` and the reason. A sound loads in the background."""
        with mapped():
            return str(_runtime.bridge().CosmeticSoundState(self._handle))

    def __repr__(self):
        return f"Sound({self.file!r})"


def _handle(sound):
    if not isinstance(sound, Sound):
        raise TypeError("expected a Sound from cosmetics.load_sound")
    return sound._handle


def load_sound(file: str) -> Sound:
    """Loads a WAV or OGG file of the plugin's folder (at most 32 MB), such as `"music/theme.ogg"`,
    while the plugin loads (in its module or `on_load`).

    The sound loads in the background; whatever it is given to do waits for it.

    Args:
        file: The file's path in the plugin's folder, such as `"music/theme.ogg"`.

    Example:
        from proleak import assets

        assets.register("Sounds/Music/Menu")
        theme = assets.load_sound("music/theme.ogg")
        # The main menu's music.
        assets.replace("Sounds/Music/Menu", theme)
    """
    _runtime.require_main("cosmetics.load_sound")
    with mapped():
        return Sound(_runtime.bridge().CosmeticSoundLoad(str(file)), str(file))


def replace_sound(path: str, sound: Sound) -> None:
    """Plays `sound` in place of the game's sound at `path`, from the next time the game plays it.

    `path` is a path of the game's sound bank, such as `"Sounds/Music/Menu"`, in one of the
    folders listed in the [cosmetics guide](../cosmetics.md#sounds). A path another plugin
    replaced, or a unit's sound, raises `ValueError` with the reason.
    """
    _runtime.require_main("cosmetics.replace_sound")
    with mapped():
        _runtime.bridge().CosmeticSoundReplace(str(path), _handle(sound))


def replace_ui_sound(name: str, sound: Sound) -> None:
    """Plays `sound` in place of a UI sound, by its name in [sfx.names][proleak.sfx.names].

    Args:
        name: The UI sound's name, one of [sfx.names][proleak.sfx.names], such as `"click"`.
        sound: A [Sound][proleak.assets.Sound], or a path of the game's sounds.

    Example:
        from proleak import assets

        assets.replace_ui_sound("click", assets.load_sound("click.wav"))
    """
    replace_sound("ui:" + str(name), sound)


def restore_sound(path: str) -> None:
    """Gives the game its own sound at `path` back; a path the plugin did not replace is ignored."""
    _runtime.require_main("cosmetics.restore_sound")
    with mapped():
        _runtime.bridge().CosmeticSoundRestore(str(path))


def restore_ui_sound(name: str) -> None:
    """Gives the game its own UI sound `name` back.

    Args:
        name: The UI sound's name, one of [sfx.names][proleak.sfx.names], such as `"click"`.
    """
    restore_sound("ui:" + str(name))


def replaced() -> list[str]:
    """The sounds this plugin replaced: sound bank paths, and `ui:` with a UI sound's name."""
    with mapped():
        return json.loads(str(_runtime.bridge().CosmeticSoundsReplaced()))


def heard() -> list[str]:
    """The sound bank paths the game has played since it started, sorted: the names to replace."""
    _runtime.require_main("cosmetics.heard")
    with mapped():
        return json.loads(str(_runtime.bridge().CosmeticSoundsHeard()))


def add_music(sound: Sound) -> None:
    """Adds `sound` to the music of each game, after the game's own tracks.

    Args:
        sound: A [Sound][proleak.assets.Sound] from [load_sound][proleak.assets.load_sound].

    Example:
        from proleak import assets

        assets.add_music(assets.load_sound("music/theme.ogg"))
    """
    _runtime.require_main("cosmetics.add_music")
    with mapped():
        _runtime.bridge().CosmeticMusicAdd(_handle(sound))


def remove_music(sound: Sound) -> None:
    """Takes `sound` out of the music of the games to come.

    Args:
        sound: A sound given to [add_music][proleak.assets.add_music].
    """
    _runtime.require_main("cosmetics.remove_music")
    with mapped():
        _runtime.bridge().CosmeticMusicRemove(_handle(sound))


def play_music(sound: Sound) -> None:
    """Plays `sound` as the music now, until the game changes its music; it must be ready.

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
    _runtime.require_main("cosmetics.play_music")
    with mapped():
        _runtime.bridge().CosmeticMusicPlay(_handle(sound))


def stop_music() -> None:
    """Stops the music playing."""
    _runtime.require_main("cosmetics.stop_music")
    with mapped():
        _runtime.bridge().CosmeticMusicStop()


class Doodad:
    """One decoration of the map (a tree, a rock, a building, a light), from [doodads][proleak.cosmetics.doodads].

    Changing it holds it for this plugin until [reset][proleak.cosmetics.Doodad.reset]; the change
    stays for every map that has the doodad, each time the map loads.
    """

    def __init__(self, row):
        self.path: str = row["path"]
        """Where it sits under the map's doodads, such as `"Trees/Pine_03"`; an added one's id."""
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
        """The effect it shows, such as `"Particles/VFX/Environment/FallingSnow.pkfx"`; empty for none."""
        self.like: str | None = row.get("like")
        """For a doodad a plugin added: the doodad or model it copies."""

    def __repr__(self):
        return f"Doodad({self.path!r}, x={self.x:g}, z={self.z:g})"

    def _set(self, **look):
        with mapped():
            _runtime.bridge().CosmeticDoodadSet(self.path, json.dumps(look))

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

    def reset(self) -> None:
        """It looks as the game made it again; a doodad the plugin added goes."""
        with mapped():
            _runtime.bridge().CosmeticDoodadReset(self.path)


def doodads() -> list[Doodad]:
    """The map's decorations now, the ones plugins added among them; empty while no map is loaded."""
    _runtime.require_main("cosmetics.doodads")
    with mapped():
        return [Doodad(r) for r in json.loads(str(_runtime.bridge().CosmeticDoodadsJson()))]


def doodad(path: str) -> Doodad:
    """The map's doodad at `path`; `KeyError` when the map has none there.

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
    found = next((d for d in doodads() if d.path == path), None)
    if found is None:
        raise KeyError(f"the map has no doodad {path!r}; cosmetics.doodads() lists them")
    return found


def add_doodad(like: str, x: float, z: float, *, y: float | None = None, turn: float = 0.0, scale: float = 1.0) -> Doodad:
    """Adds a copy of a doodad of the map (its path) or of a doodad model of the game (a path in
    `Models/Doodads/`) at map point `(x, z)`, and returns it."""
    _runtime.require_main("cosmetics.add_doodad")
    look = {"x": float(x), "z": float(z), "turn": float(turn), "scale": float(scale)}
    if y is not None:
        look["y"] = float(y)
    with mapped():
        path = str(_runtime.bridge().CosmeticDoodadAdd(str(like), json.dumps(look)))
    return Doodad({"path": path, "x": x, "y": y or 0.0, "z": z, "turn": turn, "scale": scale, "visible": True, "effect": "", "like": like})


def swap_effect(path: str, to: str) -> None:
    """Shows the game's effect `to` wherever the game starts the effect `path`, from then on.

    Both are effect paths such as `"Particles/VFX/Effects/GoldCoins.pkfx"`, in the folders the
    [cosmetics guide](../cosmetics.md#effects) lists.
    """
    _runtime.require_main("cosmetics.swap_effect")
    with mapped():
        _runtime.bridge().CosmeticEffectSwap(str(path), str(to))


def restore_effect(path: str) -> None:
    """The game shows its own effect at `path` again.

    Args:
        path: The path given to [swap_effect][proleak.assets.swap_effect].
    """
    _runtime.require_main("cosmetics.restore_effect")
    with mapped():
        _runtime.bridge().CosmeticEffectRestore(str(path))
