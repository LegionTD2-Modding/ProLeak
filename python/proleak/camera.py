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


def _view(offset, pitch, show_unit):
    try:
        right, up, forward = (float(v) for v in offset)
    except (TypeError, ValueError):
        raise ValueError("offset must be three numbers: (right, up, forward)") from None
    return json.dumps({"right": right, "up": up, "forward": forward, "pitch": float(pitch), "show_unit": bool(show_unit)})


def pov(unit, offset=(0.0, 0.0, 0.0), pitch=0.0, show_unit=False):
    """Ride `unit` in first person; returns a [Pov][proleak.camera.Pov].

    The camera sits at the unit's head (or the top of its model when it has no head point),
    moved by `offset`, and looks where the unit faces, `pitch` degrees down. The unit's health
    bar is hidden while the view lasts, and ground rings lie flat. A placed fighter hidden during
    a wave is followed through the unit that fights for it. With `look`, the player looks around
    by dragging with the middle mouse button.

    One plugin holds the view at a time: calling again (or calling
    [third_person][proleak.camera.third_person]) from the same plugin moves the view to the new
    unit, from another plugin raises ValueError. The view ends with
    [end][proleak.camera.Pov.end], when its unit leaves the game, or when the plugin unloads,
    and the camera goes back to where it was.

    Args:
        unit: The unit, as a [Unit][proleak.world.Unit] or its id.
        offset: Moves the camera from the unit's head, as `(right, up, forward)` in the unit's own
            frame and in world units.
        pitch: How far the camera looks down from where the unit faces, in degrees.
        show_unit: Whether the unit's model stays visible.
        look: Lets the player look around within `(horizontal, vertical)` degrees, at most 180 each
            (90 is 45 each way, 0 turns an axis off). None: the view stays fixed.

    Example:
        from proleak import camera, input, world

        view = None

        @input.key("F8")
        def ride(ev):
            global view
            if view is not None and view.alive:
                view.end()
                return
            you = world.player()
            picked = you.selected() if you else []
            if picked:
                view = camera.pov(
                    picked[0], offset=(0, 0.5, 0), pitch=10, look=(90, 60)
                )
    """
    _runtime.require_main("camera.pov")
    view = _view(offset, pitch, show_unit)
    with mapped():
        token = _runtime.bridge().Pov(_runtime.owner_of(), int(getattr(unit, "id", unit)), view)
    return Pov(token, offset, pitch, show_unit)


class Pov:
    """A unit view from [pov][proleak.camera.pov] or [third_person][proleak.camera.third_person].
    Setting a property takes effect at the next frame.

    Example:
        from proleak import camera, ui

        def from_afar(unit):
            view = camera.third_person(unit)
            # From the next frame.
            view.distance = 12
            view.show_unit = False

        ui.unit_menu.add("Follow from afar", from_afar)
    """

    def __init__(self, token, offset, pitch, show_unit):
        self._token = token
        self._offset = tuple(float(v) for v in offset)
        self._pitch = float(pitch)
        self._show_unit = bool(show_unit)

    def _apply(self, offset, pitch, show_unit):
        _runtime.require_main("camera.pov")
        view = _view(offset, pitch, show_unit)
        with mapped():
            _runtime.bridge().PovSet(self._token, view)
        self._offset, self._pitch, self._show_unit = tuple(float(v) for v in offset), float(pitch), bool(show_unit)

    @property
    def offset(self):
        """First person: `(right, up, forward)` from the anchor, in the unit's frame."""
        return self._offset

    @offset.setter
    def offset(self, value):
        self._apply(value, self._pitch, self._show_unit)

    @property
    def pitch(self):
        """Degrees the camera looks down (negative: up)."""
        return self._pitch

    @pitch.setter
    def pitch(self, value):
        self._apply(self._offset, value, self._show_unit)

    @property
    def show_unit(self):
        """Whether the unit's model stays visible."""
        return self._show_unit

    @show_unit.setter
    def show_unit(self, value):
        self._apply(self._offset, self._pitch, value)

    @property
    def alive(self):
        """False once the view has ended."""
        return bool(_runtime.bridge().PovAlive(self._token))

    def _state(self):
        with mapped():
            return json.loads(str(_runtime.bridge().PovJson(self._token)))

    @property
    def unit(self):
        """The id of the unit the camera rides now (the wave fighter, during a wave)."""
        return self._state()["unit"]

    @property
    def type(self):
        """The unit type of the unit the view was started on."""
        return self._state()["type"]

    @property
    def anchor(self):
        """`"head"` or `"top"`: where the view is measured from."""
        return self._state()["anchor"]

    def end(self):
        """End the view and put the camera back; does nothing once it has ended."""
        _runtime.require_main("camera.pov")
        with mapped():
            _runtime.bridge().PovEnd(self._token)
