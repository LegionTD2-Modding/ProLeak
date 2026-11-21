import math

import pytest

from proleak import assets
from tests.gamedata import TABLES


def test_sounds_load_and_play_anywhere_and_take_a_games_place(bridge):
    s = assets.load_sound("music/theme.ogg")
    assert (s.file, s.state, s.path) == ("music/theme.ogg", "ready", "ProLeak/sounds/p.test/1")
    assets.play_sound(s)
    assets.play_sound("Sounds/Effects/GoldCoins", at=(3, 4))
    assets.play_sound(s, unit=12)
    assets.replace("Sounds/Music/Menu", s)
    assets.replace_ui_sound("Click", "Sounds/Effects/GoldCoins")
    assets.restore("Sounds/Music/Menu")
    assert bridge.asset_calls[1:] == [
        ("play_sound", s.path, "global", 0.0, 0.0, 0), ("play_sound", "Sounds/Effects/GoldCoins", "at", 3.0, 4.0, 0),
        ("play_sound", s.path, "from", 0.0, 0.0, 12), ("replace", "Sounds/Music/Menu", s.path),
        ("replace", "ui:Click", "Sounds/Effects/GoldCoins"), ("restore", "Sounds/Music/Menu")]
    assert assets.changed() == ["Sounds/Music/Menu", "ui:Click"]
    assert assets.loaded() == ["Sounds/Music/Menu"]


def test_music_takes_loaded_sounds_only(bridge):
    s = assets.load_sound("a.ogg")
    assets.add_music(s)
    assets.play_music(s)
    assets.stop_music()
    assets.remove_music(s)
    assert [c[0] for c in bridge.asset_calls] == ["load_sound", "add_music", "play_music", "stop_music", "remove_music"]
    with pytest.raises(TypeError):
        assets.add_music("a.ogg")


def test_a_unit_types_model_is_placed_and_faces_as_the_game_shows_it(bridge):
    bridge.tables = TABLES
    statue = assets.place_unit("peewee_unit_id", 5, 6)
    assert bridge.asset_calls[-1] == ("place", "unit:peewee_unit_id", {"x": 5.0, "z": 6.0, "scale": 1.0})
    assert statue.like == "unit:peewee_unit_id"
    assets.place_unit("peewee_unit_id", 5, 6, turn=90)
    assert bridge.asset_calls[-1][2]["turn"] == 90.0
    with pytest.raises(ValueError, match="no unit type"):
        assets.place_unit("nobody_unit_id", 5, 6)


def test_a_placed_unit_model_takes_the_cursor_only_when_pickable(bridge):
    bridge.tables = TABLES
    assets.place_unit("peewee_unit_id", 5, 6)
    assert "pickable" not in bridge.asset_calls[-1][2]
    assets.place_unit("peewee_unit_id", 5, 6, pickable=True)
    assert bridge.asset_calls[-1][2]["pickable"] is True


def test_a_bundles_models_are_placed_or_put_in_place_of_the_games(bridge):
    b = assets.load_bundle("models.bundle")
    assert b.names() == ["assets/tower.prefab"]
    tower = b.model("assets/tower.prefab")
    assert tower == "bundle:1:assets/tower.prefab"
    placed = assets.place(tower, 5, 6, turn=30)
    assert (placed.path, placed.like, placed.x) == ("placed:p.test:1", tower, 5)
    assets.replace("Models/Characters/Mech/APS", tower)
    assets.replace_map(tower)
    assets.restore_map()
    assert bridge.asset_calls[1:] == [("place", tower, {"x": 5.0, "z": 6.0, "turn": 30.0, "scale": 1.0}),
                                      ("replace", "Models/Characters/Mech/APS", tower), ("replace_map", tower), ("restore_map",)]


def test_effects_play_and_swap(bridge):
    e = assets.play_effect("Particles/VFX/Environment/FallingSnow.pkfx", 1, 2, seconds=3)
    e.stop()
    assets.swap_effect("Particles/VFX/Effects/GoldCoins.pkfx", "Particles/VFX/Environment/FallingSnow.pkfx")
    assets.restore_effect("Particles/VFX/Effects/GoldCoins.pkfx")
    play = bridge.asset_calls[0]
    assert play[:4] == ("play_effect", "Particles/VFX/Environment/FallingSnow.pkfx", 1.0, 2.0) and math.isnan(play[4]) and play[5:] == (3.0, 1.0, -1)
    assert [c[0] for c in bridge.asset_calls[1:]] == ["stop_effect", "swap", "restore_effect"]


def test_an_effect_plays_on_a_unit_or_at_a_point_never_both(bridge):
    assets.play_effect("Particles/VFX/Buffs/X.pkfx", unit=12, y=1.5, seconds=4)
    on = bridge.asset_calls[0]
    assert on[1:4] == ("Particles/VFX/Buffs/X.pkfx", 0.0, 0.0) and on[4:] == (1.5, 4.0, 1.0, 12)
    with pytest.raises(TypeError):
        assets.play_effect("Particles/VFX/Buffs/X.pkfx", 1, 2, unit=12)
    with pytest.raises(TypeError):
        assets.play_effect("Particles/VFX/Buffs/X.pkfx")


def test_a_doodad_is_read_from_the_map_and_each_change_names_its_fields(bridge):
    pine = assets.doodad("Trees/Pine")
    assert (pine.x, pine.y, pine.z, pine.turn, pine.visible) == (10.0, 0.5, 20.0, 90.0, True)
    pine.hide()
    pine.move(1, 2, y=3)
    pine.turn_to(45)
    pine.resize(2)
    pine.show_effect("")
    pine.reset()
    assert bridge.asset_calls == [("doodad", "Trees/Pine", {"visible": False}), ("doodad", "Trees/Pine", {"x": 1.0, "z": 2.0, "y": 3.0}),
                                  ("doodad", "Trees/Pine", {"turn": 45.0}), ("doodad", "Trees/Pine", {"scale": 2.0}),
                                  ("doodad", "Trees/Pine", {"effect": ""}), ("reset", "Trees/Pine")]
    with pytest.raises(KeyError):
        assets.doodad("Trees/Oak")
    # One doodad is looked up alone: the whole map is listed only when asked for.
    assert getattr(bridge, "doodad_lists", 0) == 0


def test_a_models_ring_is_the_games_hover_or_selection_ring_for_one_side(bridge):
    pine = assets.doodad("Trees/Pine")
    pine.ring("hover")
    pine.ring("selected", side="mine")
    pine.ring(None)
    assert bridge.asset_calls == [("doodad", "Trees/Pine", {"ring": "hover", "ring_side": "enemy"}),
                                  ("doodad", "Trees/Pine", {"ring": "selected", "ring_side": "mine"}),
                                  ("doodad", "Trees/Pine", {"ring": "", "ring_side": "enemy"})]
    with pytest.raises(ValueError):
        pine.ring("glow")
    with pytest.raises(ValueError):
        pine.ring("hover", side="west")


def test_a_group_of_doodads_counts_the_ones_under_it(bridge):
    assert [(d.path, d.children) for d in assets.doodads()] == [("Trees", 1), ("Trees/Pine", 0)]


def test_doodads_near_a_point_list_only_those_within_the_radius(bridge):
    lists = getattr(bridge, "doodad_lists", 0)
    assert [d.path for d in assets.doodads(near=(10, 21), radius=1.5)] == ["Trees/Pine"]
    assert [d.path for d in assets.doodads(near=(0, 0), radius=1)] == ["Trees"]
    assert getattr(bridge, "doodad_lists", 0) == lists
    with pytest.raises(ValueError):
        assets.doodads(near=(0, 0))
    with pytest.raises(ValueError):
        assets.doodads(radius=3)


def test_the_lighting_names_only_what_it_changes(bridge):
    assets.set_lighting("night", lock=True, color=(1, 0.5, 0))
    assets.set_lighting(intensity=2)
    assets.reset_lighting()
    assert bridge.asset_calls == [("lighting", {"lock": True, "theme": "night", "color": [1.0, 0.5, 0.0]}),
                                  ("lighting", {"lock": False, "intensity": 2.0}), ("reset_lighting",)]


def test_a_plugin_registers_the_games_assets_it_uses_as_one_list(bridge):
    assets.register("Sounds/Effects/GoldCoins", "Particles/VFX/Environment/FallingSnow.pkfx")
    assert bridge.asset_calls[-1] == ("register", ["Sounds/Effects/GoldCoins", "Particles/VFX/Environment/FallingSnow.pkfx"])


def test_a_lane_shader_draws_a_lane_with_a_bundle_material(bridge):
    lanes = assets.load_bundle("art/lanes.bundle")
    shader = assets.lane_shader(2, lanes.model("assets/heat.mat"), display=lanes.model("assets/show.mat"), feedback=True, size=(256, 512))
    shader.set("_Leak", 0.5)
    shader.set("_Tint", (1, 0, 0, 1))
    with pytest.raises(ValueError):
        shader.set("_Tint", (1, 2, 3, 4, 5))
    shader.remove()
    calls = [c for c in bridge.asset_calls if c[0].startswith("lane")]
    assert calls[0][1:] == (2, "bundle:1:assets/heat.mat", "bundle:1:assets/show.mat", True, False, 256, 512, 0.0)
    assert calls[1][1:] == (shader._handle, "_Lane", "2.0")
    assert calls[2][1:] == (shader._handle, "_Leak", "0.5")
    assert calls[3][1:] == (shader._handle, "_Tint", "1.0,0.0,0.0,1.0")
    assert calls[4] == ("lane_stop", shader._handle)


def test_a_lane_shader_starts_with_the_values_given(bridge):
    lanes = assets.load_bundle("art/lanes.bundle")
    shader = assets.lane_shader(3, lanes.model("assets/heat.mat"), values={"_Decay": 0.02, "_Tint": (1, 0, 0)})
    sets = [c[1:] for c in bridge.asset_calls if c[0] == "lane_set"]
    assert sets == [(shader._handle, "_Lane", "3.0"), (shader._handle, "_Decay", "0.02"), (shader._handle, "_Tint", "1.0,0.0,0.0")]
    with pytest.raises(ValueError):
        assets.lane_shader(3, lanes.model("assets/heat.mat"), values={"_Tint": ()})


def test_a_lane_shader_gives_unit_types_their_values(bridge):
    lanes = assets.load_bundle("art/lanes.bundle")
    shader = assets.lane_shader(2, lanes.model("assets/heat.mat"))
    shader.unit_values({"crab_unit_id": 2, "mecha_unit_id": 0.5})
    call = [c for c in bridge.asset_calls if c[0] == "lane_unit_values"][-1]
    assert call[1:] == (shader._handle, "crab_unit_id=2.0;mecha_unit_id=0.5")
    for bad in ({"": 1}, {"Crab Unit": 1}, {"crab_unit_id=1;x": 1}, {"crab_unit_id": float("nan")}, {"crab_unit_id": float("inf")}):
        with pytest.raises(ValueError):
            shader.unit_values(bad)


def test_a_lane_shader_can_draw_on_the_lane_itself(bridge):
    lanes = assets.load_bundle("art/lanes.bundle")
    assets.lane_shader(4, lanes.model("assets/hole.mat"), surface=True)
    call = [c for c in bridge.asset_calls if c[0] == "lane_shader"][-1]
    assert call[1:] == (4, "bundle:1:assets/hole.mat", None, False, True, 512, 1024, 0.0)
    assert [c[2] for c in bridge.asset_calls if c[0] == "lane_set"] == ["_Lane"]


def test_a_lane_shader_on_the_surface_can_stand_over_the_lane(bridge):
    lanes = assets.load_bundle("art/lanes.bundle")
    assets.lane_shader(4, lanes.model("assets/line.mat"), surface=True, lift=0.12)
    call = [c for c in bridge.asset_calls if c[0] == "lane_shader"][-1]
    assert call[1:] == (4, "bundle:1:assets/line.mat", None, False, True, 512, 1024, 0.12)
    assert [c[2:] for c in bridge.asset_calls if c[0] == "lane_set"] == [("_Lane", "4.0"), ("_Lift", "0.12")]
    for bad in ({"lift": 0.12}, {"lift": -0.1, "surface": True}, {"lift": 2.5, "surface": True}, {"lift": float("nan"), "surface": True}):
        with pytest.raises(ValueError):
            assets.lane_shader(4, lanes.model("assets/line.mat"), **bad)


def test_a_placed_models_callbacks_get_its_own_events_with_the_model(bridge):
    from proleak import _runtime
    from proleak._events import Event
    from tests.fakes import FakeCtx
    bridge.tables = TABLES
    got = []

    def place():
        a = assets.place_unit("peewee_unit_id", 1, 1, on_click=lambda ev: got.append(("a", ev.model, ev.button)))
        b = assets.place_unit("peewee_unit_id", 2, 2, on_hover=lambda ev: got.append(("b", ev.model)))
        return a, b

    a, b = _runtime.invoke("p.mdl", 2000, place)
    assert bridge.asset_calls[-1][-1]["pickable"] is True

    def fire(event, model):
        for sub in [s for s in bridge.subscriptions.values() if s[0] == "p.mdl" and s[1] == event]:
            sub[4](Event(FakeCtx(name=event, values={"model": model.path, "button": 0}, phase="Post",
                                 refers={"model": "model"}, types={"button": "Integer"})))

    fire("model.clicked", a)
    fire("model.clicked", b)
    fire("model.hovered", b)
    assert got == [("a", a, 0), ("b", b)] and got[0][1] is a
    _runtime.invoke("p.mdl", 2000, a.reset)
    fire("model.clicked", a)
    assert len(got) == 2
    bridge.release_owner("p.mdl")
    assert "p.mdl" not in assets._model_calls
