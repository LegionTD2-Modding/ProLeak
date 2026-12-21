import pytest

from proleak import modes


def test_a_lane_builds_in_several_areas(bridge):
    game = modes.Game(bridge.server_game)
    corridor = modes.Area((17, 45.5, 28, 56.5), pull=(22.5, 47), shared_with=(2,))
    game.lanes[1].build_areas([modes.Area((8, 78, 17, 92)), corridor])
    assert bridge.server_game.areas[1] == [([8.0, 78.0, 17.0, 92.0], None, None, None),
                                           ([17.0, 45.5, 28.0, 56.5], [22.5, 47.0], None, [2])]


def test_one_area_is_the_same_as_build_area(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[1].build_areas([modes.Area((17, 45.5, 28, 56.5), leash=4)])
    assert bridge.server_game.areas[1] == [([17.0, 45.5, 28.0, 56.5], None, 4.0, None)]
    game.lanes[1].build_areas(None)
    assert 1 not in bridge.server_game.areas


def test_an_area_takes_a_region(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[1].build_areas([modes.Area(game.region("LKing"))])
    assert bridge.server_game.areas[1][0][0] == [18.0, 38.0, 27.0, 46.0]


def test_a_bad_area_list_is_refused(bridge):
    game = modes.Game(bridge.server_game)
    with pytest.raises(ValueError):
        game.lanes[1].build_areas([])
    with pytest.raises(TypeError):
        game.lanes[1].build_areas([(8, 78, 17, 92)])
    with pytest.raises(ValueError):
        modes.Area((1, 2, 3))
