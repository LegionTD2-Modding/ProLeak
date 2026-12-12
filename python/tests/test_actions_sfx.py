import pytest

from proleak import _runtime, actions, sfx
from proleak.errors import NotAllowedHere


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


@pytest.mark.parametrize("call", [
    lambda: actions.build(3, "gargoyle_unit_id", 1.0, 2.0),
    lambda: actions.train(3, "gargoyle_unit_id"),
    lambda: actions.hire(4, "snail_unit_id"),
    lambda: actions.upgrade("king_attack_research_id", 1),
    actions.toggle_pause,
])
def test_actions_refused_in_official_games_and_allowed_in_local_ones(bridge, call):
    for kind in ("official_ranked", "official_casual"):
        bridge.kind = kind
        with pytest.raises(NotAllowedHere):
            as_plugin("p.act", call)
    bridge.kind = "local"
    assert as_plugin("p.act", call) is True


def test_sfx_plays_everywhere(bridge):
    bridge.kind = "official_ranked"
    as_plugin("p.snd", lambda: sfx.play_ui("click"))
    assert bridge.sounds[-1] == ("ui", "click")


def test_sfx_lists_the_ui_sounds(bridge):
    bridge.sound_names = ["click", "goodjob", "round-start"]
    assert as_plugin("p.snd", sfx.names) == ["click", "goodjob", "round-start"]


def test_an_unknown_ui_sound_is_refused_with_close_names(bridge):
    bridge.sound_names = ["click", "goodjob", "round-start"]
    with pytest.raises(ValueError, match="goodjob"):
        as_plugin("p.snd", lambda: sfx.play_ui("good_job"))
    assert bridge.sounds == []
    as_plugin("p.snd", lambda: sfx.play_ui("goodjob"))
    assert bridge.sounds[-1] == ("ui", "goodjob")


def test_ui_sounds_pass_while_the_game_has_not_listed_them(bridge):
    as_plugin("p.snd", lambda: sfx.play_ui("click"))
    assert bridge.sounds[-1] == ("ui", "click")


def test_the_announcer_and_unit_sounds(bridge):
    bridge.sound_names = ["round-start"]
    as_plugin("p.snd", lambda: sfx.announce("round-start"))
    assert bridge.sounds[-1] == ("announce", "round-start")

    class Unit:
        id = 7

    as_plugin("p.snd", lambda: sfx.play_from("Sounds/Units/Crab/What1", Unit()))
    assert bridge.sounds[-1] == ("from", "Sounds/Units/Crab/What1", 7)
    as_plugin("p.snd", lambda: sfx.what(9))
    assert bridge.sounds[-1] == ("what", "", 9)


class ArgumentException(Exception):
    """Stands for the .NET exception pythonnet raises."""


def test_bridge_errors_reach_plugins_as_python_errors(bridge, monkeypatch):
    from proleak import input as pl_input

    def bad(*args):
        raise ArgumentException("not a sound")

    monkeypatch.setattr(bridge, "Sound", bad, raising=False)
    monkeypatch.setattr(bridge, "KeyWatch", bad, raising=False)
    with pytest.raises(ValueError):
        as_plugin("p.snd2", lambda: sfx.play_ui("nope"))
    with pytest.raises(ValueError):
        as_plugin("p.snd2", lambda: pl_input.key("Nope")(lambda ev: None))
