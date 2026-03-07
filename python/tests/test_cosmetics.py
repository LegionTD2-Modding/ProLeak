import pytest

from proleak import cosmetics


def test_a_sound_loads_from_the_plugin_and_takes_the_places_it_is_given(bridge):
    s = cosmetics.load_sound("music/theme.ogg")
    assert (s.file, s.state) == ("music/theme.ogg", "ready")
    cosmetics.replace_sound("Sounds/Music/Menu", s)
    cosmetics.replace_ui_sound("Click", s)
    cosmetics.add_music(s)
    cosmetics.play_music(s)
    cosmetics.stop_music()
    cosmetics.restore_ui_sound("Click")
    h = s._handle
    assert bridge.cosmetic_calls == [("load", "music/theme.ogg"), ("replace", "Sounds/Music/Menu", h), ("replace", "ui:Click", h), ("add", h),
                                     ("play", h), ("stop",), ("restore", "ui:Click")]
    assert cosmetics.replaced() == ["Sounds/Music/Menu", "ui:Click"]
    assert cosmetics.heard() == ["Sounds/Music/Menu"]


def test_only_a_loaded_sound_takes_a_place(bridge):
    with pytest.raises(TypeError):
        cosmetics.replace_sound("Sounds/Music/Menu", "theme.ogg")
    with pytest.raises(TypeError):
        cosmetics.add_music(3)
