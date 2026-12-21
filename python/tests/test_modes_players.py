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
