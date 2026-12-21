"""Zones: game.combat.zones, game.zone_of, game.enemies_in and the unit's home, tower and zoned."""

import pytest

from proleak import modes


@pytest.fixture
def game(bridge):
    return modes.Game(bridge.server_game), bridge.server_game


def test_zones_switch(game):
    g, raw = game
    assert g.combat.zones is False
    g.combat.zones = True
    assert raw.Zones is True and g.combat.zones is True
    with pytest.raises(TypeError):
        g.combat.zones = 1
    with pytest.raises(AttributeError):
        g.combat.zone = True


def test_zone_of_and_enemies_in(game):
    g, _ = game
    assert g.zone_of(12.5, 80) == "lane:1"
    assert g.zone_of(22.5, 67) == "open"
    assert g.enemies_in("lane:1", "west") == 3
    assert g.enemies_in("lane:1", "east") == 0
    with pytest.raises(ValueError):
        g.enemies_in("lane:1", "north")
    with pytest.raises(ValueError):
        g.enemies_in("nowhere", "west")


def test_unit_home_tower_zoned(game):
    g, raw = game
    fighter, crab = g.unit(8), g.unit(7)
    assert fighter.home == (12.5, 80.0) and fighter.tower == 30
    assert crab.home is None and crab.tower is None
    assert fighter.zoned is True
    fighter.zoned = False
    assert raw.units[8].Zoned is False
    with pytest.raises(TypeError):
        fighter.zoned = 0
