import pytest
from proleak import modes


def test_sell_value_gets_the_player_and_unit(bridge):
    game = modes.Game(bridge.server_game)
    game.building.sell_value = lambda player, unit, default: default * unit.life // unit.max_life
    price = bridge.policies["sell_value"]
    # Unit 8 has 120 of its 200 life.
    assert price(1, 8, 20) == 12
    game.building.sell_value = lambda player, unit, default: None if player.slot == 1 else 0
    assert bridge.policies["sell_value"](1, 8, 20) is None


def test_sell_value_clears(bridge):
    game = modes.Game(bridge.server_game)
    game.building.sell_value = lambda player, unit, default: 1
    game.building.sell_value = None
    assert bridge.policies["sell_value"] is None


def test_a_sale_can_go_by_the_gold_spent_and_the_lowest_life(bridge):
    game = modes.Game(bridge.server_game)
    fighter, crab = game.unit(8), game.unit(7)
    assert (fighter.value, fighter.lowest_life_share) == (45, 0.25)
    assert crab.value is None


def test_the_sell_tooltip_takes_a_text(bridge):
    game = modes.Game(bridge.server_game)
    assert game.building.sell_text is None
    game.building.sell_text = "Half price."
    assert bridge.server_game.SellText == "Half price."
    game.building.sell_text = None
    assert game.building.sell_text is None
    with pytest.raises(TypeError):
        game.building.sell_text = 5
    with pytest.raises(AttributeError):
        game.building.sell_txt = "Half price."


def test_clear_notices_can_be_skipped(bridge):
    game = modes.Game(bridge.server_game)
    game.notices.clears = lambda lane: False
    assert bridge.policies["clears"](1) is False


def test_leak_notices_can_be_skipped(bridge):
    game = modes.Game(bridge.server_game)
    game.notices.leaks = lambda lane: lane != 2
    assert bridge.policies["leaks"](1) is True
    assert bridge.policies["leaks"](2) is False


def test_the_versus_screen_can_be_skipped(bridge):
    game = modes.Game(bridge.server_game)
    game.notices.versus = lambda: False
    assert bridge.policies["versus"]() is False


def test_delivery_can_send_nowhere(bridge):
    game = modes.Game(bridge.server_game)
    game.mercenaries.delivery = lambda player, lane: modes.NO_DELIVERY
    assert bridge.policies["delivery"](1, 5) == 0
