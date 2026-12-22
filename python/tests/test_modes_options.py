import json

import pytest

from proleak import modes


def _declared(bridge, name):
    return json.loads(bridge.mode_options[name])


def test_an_option_infers_its_type_from_its_default():
    assert modes.option("fast", False).spec()["type"] == "bool"
    assert modes.option("count", 3).spec()["type"] == "int"
    assert modes.option("share", 0.5).spec()["type"] == "float"
    assert modes.option("game", "versus", choices=["survival", "versus"]).spec()["type"] == "choice"


def test_a_choice_needs_choices():
    with pytest.raises(ValueError):
        modes.option("game", "versus", type="choice")


def test_an_option_is_a_bool_int_float_or_choice():
    with pytest.raises(ValueError):
        modes.option("name", "text")
    with pytest.raises(ValueError):
        modes.option("tint", "#ffffff", type="color")


def test_a_mode_sends_its_options_with_their_rows(bridge):
    @modes.mode("swarm", title="Swarm", subtitle="Waves.", options=[
        modes.option("game", "versus", choices=["survival", "versus"], label="Game", help="Who plays."),
        modes.option("wave_seconds", 30, min=5, max=300, label="Wave every", subtitle="In seconds"),
        modes.option("share", 20, min=0, max=100, active_if={"game": "versus"}),
    ])
    def setup(game):
        pass

    declared = _declared(bridge, "swarm")
    assert [o["key"] for o in declared] == ["game", "wave_seconds", "share"]
    assert declared[0] == {"key": "game", "type": "choice", "default": "versus", "choices": ["survival", "versus"], "label": "Game",
                           "subtitle": "", "help": "Who plays.", "min": None, "max": None, "active_if": {},
                           "choice_labels": {}, "unit": "", "step": 1, "group": "", "max_if": {}}
    assert declared[1]["min"] == 5 and declared[1]["max"] == 300 and declared[1]["subtitle"] == "In seconds"
    assert declared[2]["active_if"] == {"game": "versus"}


def test_an_option_says_how_its_row_looks_and_what_limits_it():
    lanes = modes.option("lanes", 1, min=1, max=4, max_if={"map": {"2v2": 2}}, unit="lanes", step=1, group="Lanes").spec()
    assert (lanes["max_if"], lanes["unit"], lanes["group"]) == ({"map": {"2v2": 2}}, "lanes", "Lanes")
    named = modes.option("economy", "1", choices={"1": "x1", "2": "x2"}).spec()
    assert (named["choices"], named["choice_labels"]) == (["1", "2"], {"1": "x1", "2": "x2"})


def test_active_if_names_another_option_of_the_mode(bridge):
    with pytest.raises(ValueError):
        @modes.mode("odd", title="Odd", subtitle="Odd.", options=[modes.option("share", 20, active_if={"nope": 1})])
        def setup(game):
            pass


def test_two_options_cannot_share_a_key(bridge):
    with pytest.raises(ValueError):
        @modes.mode("twice", title="Twice", subtitle="Twice.", options=[modes.option("a", 1), modes.option("a", 2)])
        def setup(game):
            pass


def test_a_mode_without_options_sends_an_empty_list(bridge):
    @modes.mode("plain", title="Plain", subtitle="Plain.")
    def setup(game):
        pass

    assert _declared(bridge, "plain") == []
    assert bridge.mode_maps["plain"] is None


def test_the_map_may_be_a_function_of_the_options(bridge):
    @modes.mode("maps", title="Maps", subtitle="Maps.", map=lambda o: "legiontd2" if o["map"] == "4v4" else "legiontd2_2v2",
                options=[modes.option("map", "2v2", choices=["2v2", "4v4"])])
    def setup(game):
        pass

    pick = bridge.mode_maps["maps"]
    assert pick(json.dumps({"map": "4v4"})) == "legiontd2"
    assert pick(json.dumps({"map": "2v2"})) == "legiontd2_2v2"


def test_the_setup_reads_the_options_of_the_start(bridge):
    seen = {}

    @modes.mode("read", title="Read", subtitle="Read.", options=[modes.option("wave_seconds", 30)])
    def setup(game):
        seen.update(game.options)

    bridge.mode_options_values = {"wave_seconds": 45}
    bridge.modes[-1][-1](bridge.server_game)
    assert seen == {"wave_seconds": 45}


def test_the_seat_function_reads_the_options_of_the_start(bridge):
    seen = {}

    def seat(lobby):
        seen.update(lobby.options)
        return {1: lobby.players[0]}

    @modes.mode("seated", title="Seated", subtitle="Seated.", seat=seat, options=[modes.option("game", "versus", choices=["survival", "versus"])])
    def setup(game):
        pass

    player = {"key": "s1", "name": "Lea", "leader": True, "me": True}
    raw = json.dumps({"west": [None] * 4, "east": [None] * 4, "others": [player], "solo": True, "seed": 0, "options": {"game": "survival"}})
    bridge.mode_seats["seated"](raw)
    assert seen == {"game": "survival"}
