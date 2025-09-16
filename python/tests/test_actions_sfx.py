import pytest

from proleak import _runtime, actions, sfx
from proleak.errors import NotAllowedHere


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


@pytest.mark.parametrize("call", [
    lambda: actions.build(3, "gargoyle_unit_id", 1.0, 2.0),
    lambda: actions.train(3, "gargoyle_unit_id"),
    lambda: actions.hire(4, "snail_unit_id"),
    lambda: actions.research("upgrade_king_attack", 1),
])
def test_actions_refused_in_ranked_and_allowed_in_casual(bridge, call):
    bridge.kind = "official_ranked"
    with pytest.raises(NotAllowedHere):
        as_plugin("p.act", call)
    bridge.kind = "official_casual"
    assert as_plugin("p.act", call) is True


def test_sfx_plays_everywhere(bridge):
    bridge.kind = "official_ranked"
    as_plugin("p.snd", lambda: sfx.play_ui("click"))
    assert bridge.sounds[-1] == ("ui", "click")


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
