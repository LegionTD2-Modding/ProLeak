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


def test_a_doodad_is_read_from_the_map_and_each_change_names_its_fields(bridge):
    pine = cosmetics.doodad("Trees/Pine")
    assert (pine.x, pine.y, pine.z, pine.turn, pine.visible, pine.effect) == (10.0, 0.5, 20.0, 90.0, True, "")
    pine.hide()
    pine.move(1, 2)
    pine.move(1, 2, y=3)
    pine.turn_to(45)
    pine.resize(2)
    pine.show_effect("Particles/VFX/Environment/FallingSnow.pkfx")
    pine.reset()
    assert bridge.cosmetic_calls == [
        ("doodad", "Trees/Pine", {"visible": False}), ("doodad", "Trees/Pine", {"x": 1.0, "z": 2.0}),
        ("doodad", "Trees/Pine", {"x": 1.0, "z": 2.0, "y": 3.0}), ("doodad", "Trees/Pine", {"turn": 45.0}),
        ("doodad", "Trees/Pine", {"scale": 2.0}), ("doodad", "Trees/Pine", {"effect": "Particles/VFX/Environment/FallingSnow.pkfx"}),
        ("reset", "Trees/Pine")]
    with pytest.raises(KeyError):
        cosmetics.doodad("Trees/Oak")


def test_an_added_doodad_and_a_swapped_effect(bridge):
    made = cosmetics.add_doodad("Trees/Pine", 5, 6, turn=30)
    assert (made.path, made.like, made.x, made.z) == ("added:p.test:1", "Trees/Pine", 5, 6)
    cosmetics.swap_effect("Particles/VFX/Effects/GoldCoins.pkfx", "Particles/VFX/Environment/FallingSnow.pkfx")
    cosmetics.restore_effect("Particles/VFX/Effects/GoldCoins.pkfx")
    assert bridge.cosmetic_calls == [("add_doodad", "Trees/Pine", {"x": 5.0, "z": 6.0, "turn": 30.0, "scale": 1.0}),
                                     ("swap", "Particles/VFX/Effects/GoldCoins.pkfx", "Particles/VFX/Environment/FallingSnow.pkfx"),
                                     ("restore_effect", "Particles/VFX/Effects/GoldCoins.pkfx")]
