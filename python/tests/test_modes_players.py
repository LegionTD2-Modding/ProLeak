import pytest

from proleak import modes


def player(bridge, slot=1):
    return next(p for p in modes.Game(bridge.server_game).players if p.slot == slot)


def test_a_cooldown_covers_its_line(bridge):
    p = player(bridge)
    p.cooldown("bone_crusher_unit_id", 10000)
    assert p.cooldowns == {"bone_warrior_unit_id": 10000}
    assert bridge.server_game.Players[0].cooling["bone_warrior_unit_id"] == (10000, True)


def test_a_cooldown_can_let_upgrades_through(bridge):
    p = player(bridge)
    p.cooldown("bone_warrior_unit_id", 4000, upgrade=False)
    assert bridge.server_game.Players[0].cooling["bone_warrior_unit_id"] == (4000, False)


def test_clear_cooldown_ends_it(bridge):
    p = player(bridge)
    p.cooldown("bone_warrior_unit_id", 10000)
    p.clear_cooldown("bone_crusher_unit_id")
    assert p.cooldowns == {}


def test_a_bad_cooldown_is_refused(bridge):
    p = player(bridge)
    with pytest.raises(ValueError):
        p.cooldown("nothing", 1000)
    with pytest.raises(ValueError):
        p.cooldown("bone_warrior_unit_id", 0)
    with pytest.raises(TypeError):
        p.cooldown("bone_warrior_unit_id", 1.5)


def test_a_unit_knows_its_line_and_tier(bridge):
    unit = modes.Unit(bridge.server_game.Unit(7))
    assert (unit.line, unit.tier) == ("crab_unit_id", 0)


def test_a_type_cooldown_covers_the_type_alone(bridge):
    p = player(bridge)
    p.cooldown("bone_warrior_unit_id", 10000, line=False)
    p.cooldown("bone_crusher_unit_id", 5000, line=False)
    assert p.cooldowns == {"bone_warrior_unit_id": 10000, "bone_crusher_unit_id": 5000}
    p.clear_cooldown("bone_warrior_unit_id", line=False)
    assert p.cooldowns == {"bone_crusher_unit_id": 5000}


def test_a_legion_change_costs_whole_gold(bridge):
    game = modes.Game(bridge.server_game)
    assert game.legion_change is None
    game.legion_change = 50
    assert (game.legion_change, bridge.server_game.LegionChangeGold) == (50, 50)
    with pytest.raises(TypeError):
        game.legion_change = 1.5
    with pytest.raises(ValueError):
        game.legion_change = -1
    game.legion_change = None
    assert game.legion_change is None


def test_mastermind_playstyles_can_be_disabled(bridge):
    game = modes.Game(bridge.server_game)
    assert game.mastermind_playstyles is True
    game.mastermind_playstyles = False
    assert bridge.server_game.MastermindPlaystyles is False
