"""Gate maximum life, closing with a life, the units attacking it, its armor and the waves' damage to it."""

import pytest

from proleak import modes
from tests.fakes import FakeServerUnit


@pytest.fixture
def gate(bridge):
    return modes.Game(bridge.server_game).gate("west"), bridge.server_game.gates[True]


def test_close_with_a_life(gate):
    g, raw = gate
    raw.IsOpen = True
    g.close(life=100)
    assert (raw.IsOpen, raw.Life) == (False, 100.0)
    raw.IsOpen = True
    g.close()
    assert (raw.IsOpen, raw.Life) == (False, 100.0)


def test_max_life(gate):
    g, raw = gate
    assert g.max_life is None
    g.max_life = 500
    assert raw.MaxLife == 500.0 and g.max_life == 500.0


def test_attackers_are_units(gate):
    g, raw = gate
    assert g.attackers == []
    raw.Attackers = [FakeServerUnit(12)]
    assert [u.id for u in g.attackers] == [12]


def test_king_regen(bridge):
    game = modes.Game(bridge.server_game)
    assert game.king("west").regen == (0.01, 0.02)
    assert game.unit(7).regen is None


def test_armor_is_a_name(gate):
    g, raw = gate
    assert g.armor == "fortified"
    g.armor = "immaterial"
    assert raw.Armor == "immaterial" and g.armor == "immaterial"


def test_a_waves_damage_per_second_and_its_share_against_gates(bridge):
    game = modes.Game(bridge.server_game)
    assert game.waves.dps(2) == 120.0
    with pytest.raises(ValueError):
        game.waves.dps(22)
    game.gates.damage_share = lambda wave: game.waves.dps(1) / game.waves.dps(wave)
    assert bridge.policies["damage_share"](4) == 0.25
    game.gates.damage_share = None
    assert bridge.policies["damage_share"] is None
