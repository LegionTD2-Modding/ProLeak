"""Flexible bots: the bots policies and game.bot(slot).areas."""

import json

import pytest

from proleak import modes


def test_target_value_gets_the_bot_player(bridge):
    game = modes.Game(bridge.server_game)
    game.bots.target_value = lambda player, wave, default: default * 2 if player.slot == 1 else None
    assert bridge.policies["target_value"](1, 5, 300) == 600


def test_king_upgrade_and_sends_get_offers(bridge):
    game = modes.Game(bridge.server_game)
    game.bots.king_upgrade = lambda player, offers: "regen" if "regen" in offers else None
    game.bots.sends = lambda player, offers: offers[:1]
    assert bridge.policies["king_upgrade"](1, ["attack", "regen"]) == "regen"
    assert bridge.policies["sends"](1, ["snail_unit_id", "kraken_unit_id"]) == ["snail_unit_id"]


def test_plan_crosses_as_a_dict(bridge):
    game = modes.Game(bridge.server_game)

    def plan(player, p):
        p["places"] = [place for place in p["places"] if place[2] > 80]
        return p

    game.bots.plan = plan
    text = json.dumps({"places": [["a", 10.5, 85.0], ["b", 10.5, 40.0]], "upgrades": [[12, "c"]], "workers": 1})
    assert json.loads(bridge.policies["plan"](1, text)) == {"places": [["a", 10.5, 85.0]], "upgrades": [[12, "c"]], "workers": 1}
    game.bots.plan = lambda player, p: None
    assert bridge.policies["plan"](1, text) is None


def test_bot_areas(bridge):
    game = modes.Game(bridge.server_game)
    game.bot(2).areas = [(0, 0.5), (1, 0.5)]
    assert game.bot(2).areas == [(0, 0.5), (1, 0.5)]
    with pytest.raises(ValueError):
        game.bot(1).areas = [(0, 1.0)]
