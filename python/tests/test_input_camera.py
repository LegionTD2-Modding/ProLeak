import pytest

from proleak import _runtime, camera, input as pl_input
from proleak.errors import NotAllowedHere


def as_plugin(owner, fn):
    return _runtime.invoke(owner, 2000, fn)


def test_key_registers_a_watch_and_filters_modifiers(bridge):
    got = []
    as_plugin("p.k", lambda: pl_input.key("F", lambda ev: got.append(ev.key), ctrl=True))
    assert ("p.k", "F") in bridge.keys
    sub = [s for s in bridge.subscriptions.values() if s[0] == "p.k" and s[1] == "input.key"][0]
    from tests.fakes import FakeCtx
    from proleak._events import Event
    sub[4](Event(FakeCtx(name="input.key", values={"key": "F", "ctrl": False, "shift": False, "alt": False})))
    sub[4](Event(FakeCtx(name="input.key", values={"key": "F", "ctrl": True, "shift": False, "alt": False})))
    assert got == ["F"]
    bridge.release_owner("p.k")
    assert ("p.k", "F") not in bridge.keys


def test_camera_set_needs_actions(bridge):
    bridge.kind = "official_ranked"
    with pytest.raises(NotAllowedHere):
        as_plugin("p.c", lambda: camera.set(yaw=90))
    bridge.kind = "official_casual"
    as_plugin("p.c", lambda: camera.set(yaw=90))
    assert bridge.camera_set[-1]["yaw"] == 90
    assert as_plugin("p.c", camera.get)["fov"] == 60
