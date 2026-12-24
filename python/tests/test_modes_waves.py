import pytest

from proleak import modes


def test_a_mode_waits_for_its_own_wave_start(bridge):
    game = modes.Game(bridge.server_game)
    assert game.waves.manual is False
    game.waves.manual = True
    assert bridge.server_game.ManualWaves is True
    assert game.waves.manual is True
    game.start_wave()
    assert bridge.server_game.started_waves == 1


def test_a_mode_clears_a_lanes_wave(bridge):
    game = modes.Game(bridge.server_game)
    game.clear_wave(1)
    assert bridge.server_game.cleared_waves == [1]
    with pytest.raises(ValueError):
        game.clear_wave(7)


def test_a_wave_unit_knows_its_place_in_the_spawn(bridge):
    game = modes.Game(bridge.server_game)
    assert game.unit(7).spawn_index == 4
    assert game.unit(8).spawn_index is None


def test_an_order_can_give_the_unit_back_to_its_ai(bridge):
    game = modes.Game(bridge.server_game)
    crab, fighter = game.unit(7), game.unit(8)
    crab.order_move(3, 4, release=True)
    crab.order_route(5, 6)
    crab.order_attack(fighter, release=True)
    crab.order_move(7, 8, avoid_walls=True)
    crab.order_attack(fighter, release=True, avoid_walls=True)
    assert bridge.server_game.units[7].orders == [("move", 3.0, 4.0, "release"), ("route", 5.0, 6.0), ("attack", 8, "release"),
                                                   ("move", 7.0, 8.0, "walls"), ("attack", 8, "release", "walls")]
