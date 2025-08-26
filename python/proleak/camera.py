"""Read the game camera and the mouse; moving the camera, riding a unit in first person, and
pointing a pane of a split screen from code need the `actions` capability (local games and
replays only). Reading, splitting the screen into panes, and the overview of a game watched as a
spectator need none."""
import json

from . import _runtime
from .errors import mapped


def get():
    """`{x, y, z, yaw, pitch, fov}` of the game camera."""
    _runtime.require_main("camera.get")
    return json.loads(str(_runtime.bridge().CameraJson()))


def set(x=None, y=None, z=None, yaw=None, pitch=None, fov=None):  # noqa: A001
    """Move or turn the camera; omitted values stay as they are. A turn lasts until the game
    ends. To see the map from its other end, [invert][proleak.camera.invert] turns the game's
    panning with the camera.

    Args:
        x: The map x to move to.
        y: The height to move to.
        z: The map z to move to.
        yaw: The direction to face, in degrees (Unity's convention: 0 looks along +z).
        pitch: How far to look down, in degrees.
        fov: The vertical field of view, in degrees.

    Example:
        from proleak import camera, input

        @input.key("F7")
        def top_down(ev):
            camera.set(pitch=90, fov=40)
    """
    _runtime.require_main("camera.set")
    values = {k: v for k, v in {"x": x, "y": y, "z": z, "yaw": yaw, "pitch": pitch, "fov": fov}.items() if v is not None}
    with mapped():
        _runtime.bridge().CameraSet(_runtime.owner_of(), json.dumps(values))


def focus_unit(unit_id):
    """Center the camera on a unit.

    Args:
        unit_id: The unit's id.

    Example:
        from proleak import camera, on

        @on("king.died")
        def look(ev):
            camera.focus_unit(ev.king)
    """
    _runtime.require_main("camera.focus_unit")
    with mapped():
        _runtime.bridge().CameraFocus(_runtime.owner_of(), int(unit_id))


def reset():
    """Return the camera to the game's default."""
    _runtime.require_main("camera.reset")
    with mapped():
        _runtime.bridge().CameraReset(_runtime.owner_of())
