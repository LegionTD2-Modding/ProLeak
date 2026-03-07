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
