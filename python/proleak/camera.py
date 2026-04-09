"""Read the game camera and the mouse; moving the camera, riding a unit in first person, and
pointing a pane of a split screen from code need the `actions` capability (local games and
replays only). Reading, splitting the screen into panes, and the overview of a game watched as a
spectator need none."""
from __future__ import annotations

import json
from typing import TypedDict

from . import _runtime
from .errors import mapped
from .world import Unit


class CameraDict(TypedDict):
    """The game camera as [get][proleak.camera.get] gives it."""

    x: float
    """Map x position."""
    y: float
    """Height."""
    z: float
    """Map z position."""
    yaw: float
    """The direction it faces, in degrees (Unity's convention: 0 looks along +z)."""
    pitch: float
    """Degrees it looks down."""
    fov: float
    """Its vertical field of view, in degrees."""


def get() -> CameraDict:
    """Where the game camera is and where it looks; None while the game has no camera (for a
    moment between screens, as a game loads or ends).

    Example:
        from proleak import camera, chat

        @chat.command("where")
        def where(cmd):
            view = camera.get()
            if view is None:
                return
            x, y, z = view["x"], view["y"], view["z"]
            cmd.reply(f"x {x:.0f}, z {z:.0f}, height {y:.0f}")
    """
    _runtime.require_main("camera.get")
    return json.loads(str(_runtime.bridge().CameraJson()))


def set(x: float | None = None, y: float | None = None, z: float | None = None, yaw: float | None = None,  # noqa: A001
        pitch: float | None = None, fov: float | None = None) -> None:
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


def focus_unit(unit_id: int) -> None:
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


def overview(on: bool = True) -> None:
    """Show a game watched as a spectator (a replay, or a game spectated) in the overview, or
    back in the standard view with `on=False`.

    The overview is the view of the game's own stream client. In a 2v2 game one camera shows all
    four lanes from high above; in a 4v4 game the screen splits in four, one quarter per pair of
    lanes. Once the players of a side (or of a pair) have finished the wave, their part of the
    screen cuts to their king corridor; at the end each half shows its king with the result. The
    camera does not follow the mouse or the keys while it shows, and goes back where it was when
    the overview ends.

    The choice lasts for the session: set before a game is watched, the overview shows when it
    starts. Space switches it too while a game is watched.

    Args:
        on: True for the overview, False for the standard view.

    Example:
        from proleak import camera, on

        @on("game.started")
        def watch_from_above(ev):
            camera.overview()
    """
    _runtime.require_main("camera.overview")
    with mapped():
        _runtime.bridge().CameraOverview(_runtime.owner_of(), bool(on))


def is_overview() -> bool:
    """Whether the overview is chosen ([overview][proleak.camera.overview])."""
    _runtime.require_main("camera.is_overview")
    return bool(_runtime.bridge().CameraOverviewOn())


def reset() -> None:
    """Return the camera to the game's default."""
    _runtime.require_main("camera.reset")
    with mapped():
        _runtime.bridge().CameraReset(_runtime.owner_of())


def _offset(offset):
    try:
        right, up, forward = (float(v) for v in offset)
    except (TypeError, ValueError):
        raise ValueError("offset must be three numbers: (right, up, forward)") from None
    return right, up, forward


def _first_view(offset, pitch, show_unit, look=None):
    right, up, forward = _offset(offset)
    view = {"right": right, "up": up, "forward": forward, "pitch": float(pitch), "show_unit": bool(show_unit)}
    if look is not None:
        try:
            horizontal, vertical = (float(v) for v in look)
        except (TypeError, ValueError):
            raise ValueError("look must be two numbers: (horizontal, vertical) in degrees") from None
        view.update(look_h=horizontal, look_v=vertical)
    return view


def _third_view(distance, yaw, pitch, show_unit, orbit):
    view = {"mode": "third", "distance": float(distance)}
    if yaw is not None:
        view["yaw"] = float(yaw)
    view.update(pitch=float(pitch), show_unit=bool(show_unit), orbit=bool(orbit))
    return view


def _start(unit, view):
    _runtime.require_main("camera.pov")
    with mapped():
        token = _runtime.bridge().Pov(_runtime.owner_of(), int(getattr(unit, "id", unit)), json.dumps(view))
    return Pov(token, view)


def pov(unit: Unit | int, offset: tuple[float, float, float] = (0.0, 0.0, 0.0), pitch: float = 0.0,
        show_unit: bool = False, look: tuple[float, float] | None = None) -> Pov:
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
    return _start(unit, _first_view(offset, pitch, show_unit, look))


def third_person(unit: Unit | int, distance: float = 6.0, yaw: float | None = None, pitch: float = 25.0,
                 show_unit: bool = True, orbit: bool = True) -> Pov:
    """Follow `unit` from behind and above; returns a [Pov][proleak.camera.Pov].

    The camera looks at the unit's head (or the top of its model). With `orbit`, read the view's
    `yaw`, `pitch` and `distance` to keep where the player left it. The view is held and ends as
    [pov][proleak.camera.pov] describes.

    Args:
        unit: The unit, as a [Unit][proleak.world.Unit] or its id.
        distance: How far the camera is from the unit's head, in world units.
        yaw: The direction the camera faces, in degrees (Unity's convention: 0 looks along +z).
            None: behind the unit.
        pitch: How far the camera looks down, in degrees.
        show_unit: Whether the unit's model stays visible.
        orbit: Whether the player can turn the camera around the unit (middle mouse button) and move
            it closer or further (wheel).
        mouse_look: Whether the mouse turns the camera with no button held. The cursor is hidden
            at the screen's centre under a crosshair, [mouse][proleak.camera.mouse] reads the
            centre, and the game's own hotkeys and clicks on the world wait, so
            [input.key][proleak.input.key] and [input.held][proleak.input.held] (mouse buttons
            included) are the plugin's controls. A menu, the chat or a popup frees the cursor while
            it is open.
        game_keys: Whether the game's own hotkeys work during the view. False: they wait while
            no menu, chat or popup is open, and [input.key][proleak.input.key] is the plugin's
            control; the cursor and the game's clicks on the world stay, so the player still
            selects units.

    Example:
        from proleak import camera, ui

        def follow(unit):
            camera.third_person(unit, distance=8, pitch=30)


        ui.unit_menu.add("Follow", follow)
    """
    return _start(unit, _third_view(distance, yaw, pitch, show_unit, orbit))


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

    def __init__(self, token, view):
        self._token = token
        self._view = dict(view)

    @property
    def mode(self) -> str:
        """`"first"` or `"third"`."""
        return self._view.get("mode", "first")

    def _third(self, name):
        if self.mode != "third":
            raise ValueError(f"{name} applies to the third person view only")

    def _first(self, name):
        if self.mode != "first":
            raise ValueError(f"{name} applies to the first person view only")

    def _apply(self, **changes):
        _runtime.require_main("camera.pov")
        if self.mode == "third":
            state = self._state()               # keep where the mouse left the camera
            current = {"distance": state["distance"], "yaw": state["yaw"], "pitch": state["pitch"],
                       "show_unit": self._view["show_unit"], "orbit": self._view["orbit"]}
            current.update(changes)
            view = _third_view(**current)
        else:
            current = {"offset": self.offset, "pitch": self._view["pitch"], "show_unit": self._view["show_unit"],
                       "look": self.look if "look_h" in self._view else None}
            current.update(changes)
            view = _first_view(**current)
        with mapped():
            _runtime.bridge().PovSet(self._token, json.dumps(view))
        self._view = view

    @property
    def offset(self) -> tuple[float, float, float]:
        """First person: `(right, up, forward)` from the anchor, in the unit's frame."""
        self._first("offset")
        return (self._view["right"], self._view["up"], self._view["forward"])

    @offset.setter
    def offset(self, value):
        self._first("offset")
        self._apply(offset=value)

    @property
    def look(self) -> tuple[float, float] | None:
        """First person: `(horizontal, vertical)` look ranges in degrees, or None when off."""
        self._first("look")
        return (self._view["look_h"], self._view["look_v"]) if "look_h" in self._view else None

    @look.setter
    def look(self, value):
        self._first("look")
        self._apply(look=value)

    @property
    def pitch(self) -> float:
        """Degrees the camera looks down (negative: up)."""
        return self._state()["pitch"] if self.mode == "third" else self._view["pitch"]

    @pitch.setter
    def pitch(self, value):
        self._apply(pitch=value)

    @property
    def distance(self) -> float:
        """Third person: how far the camera is from the unit."""
        self._third("distance")
        return self._state()["distance"]

    @distance.setter
    def distance(self, value):
        self._third("distance")
        self._apply(distance=value)

    @property
    def yaw(self) -> float | None:
        """Third person: the direction the camera faces, or `None` until it is first placed."""
        self._third("yaw")
        return self._state()["yaw"]

    @yaw.setter
    def yaw(self, value):
        self._third("yaw")
        self._apply(yaw=value)

    @property
    def show_unit(self) -> bool:
        """Whether the unit's model stays visible."""
        return self._view["show_unit"]

    @show_unit.setter
    def show_unit(self, value):
        self._apply(show_unit=value)

    @property
    def alive(self) -> bool:
        """False once the view has ended."""
        return bool(_runtime.bridge().PovAlive(self._token))

    def _state(self):
        with mapped():
            return json.loads(str(_runtime.bridge().PovJson(self._token)))

    @property
    def unit(self) -> int:
        """The id of the unit the camera rides now (the wave fighter, during a wave)."""
        return self._state()["unit"]

    @property
    def type(self) -> str:
        """The unit type of the unit the view was started on."""
        return self._state()["type"]

    @property
    def anchor(self) -> str:
        """`"head"` or `"top"`: where the view is measured from."""
        return self._state()["anchor"]

    def end(self) -> None:
        """End the view and put the camera back; does nothing once it has ended."""
        _runtime.require_main("camera.pov")
        with mapped():
            _runtime.bridge().PovEnd(self._token)


Area = tuple[float, float, float, float]


def _area(area):
    if area is None:
        return None
    values = [float(v) for v in area]
    if len(values) != 4:
        raise ValueError("an area is (left, top, width, height)")
    return values


class View:
    """A camera added to the screen by [add_view][proleak.camera.add_view]. Setting a property
    moves it at once; [move][proleak.camera.View.move] changes several together.

    Example:
        from proleak import camera

        view = camera.add_view(x=20, z=80, area=(0.75, 0, 0.25, 0.25))
        view.pitch = 80
        view.move(x=60, z=80, yaw=180)
    """

    def __init__(self, token):
        self._token = token

    def _state(self):
        with mapped():
            return json.loads(str(_runtime.bridge().ViewJson(self._token)))

    @property
    def alive(self) -> bool:
        """False once the view was removed, its plugin unloaded or the game ended."""
        return bool(_runtime.bridge().ViewAlive(self._token))

    def move(self, x: float | None = None, y: float | None = None, z: float | None = None, yaw: float | None = None,
             pitch: float | None = None, fov: float | None = None, area: Area | None = None) -> None:
        """Change the view; omitted values stay as they are.

        Args:
            x: The map x it stands over.
            y: Its height.
            z: The map z it stands over.
            yaw: The direction it faces, in degrees (0 looks along +z).
            pitch: How far it looks down, in degrees.
            fov: Its vertical field of view, in degrees.
            area: `(left, top, width, height)`: the part of the screen it shows on, as fractions of
                the screen from its top-left corner.
        """
        _runtime.require_main("camera.view")
        values = {k: v for k, v in {"x": x, "y": y, "z": z, "yaw": yaw, "pitch": pitch, "fov": fov}.items() if v is not None}
        if area is not None:
            values["area"] = _area(area)
        with mapped():
            _runtime.bridge().ViewSet(self._token, json.dumps(values))

    def remove(self) -> None:
        """Take the view off the screen. Removing it twice does nothing."""
        _runtime.require_main("camera.view")
        _runtime.bridge().ViewRemove(self._token)

    def _get(name):
        return property(lambda self: self._state()[name],
                        lambda self, value: self.move(**{name: value}),
                        doc=f"The view's {name}; setting it moves the view.")

    x = _get("x")
    y = _get("y")
    z = _get("z")
    yaw = _get("yaw")
    pitch = _get("pitch")
    fov = _get("fov")

    @property
    def area(self) -> Area:
        """`(left, top, width, height)`: the part of the screen the pane shows on, as fractions of
        the screen from its top-left corner."""
        return tuple(self._state()["area"])

    @area.setter
    def area(self, value):
        self.move(area=value)

    del _get


def add_view(x: float, z: float, area: Area, y: float = 30.0, yaw: float = 0.0, pitch: float = 60.0,
             fov: float | None = None) -> View:
    """Add a camera of your own on part of the screen, over the game camera. It needs the
    `actions` capability, or a replay playing. Up to four views
    show at once (each draws the whole scene again, which costs frame time). A view ends with
    [remove][proleak.camera.View.remove], when its plugin unloads, or when the game ends.

    Together with [main_area][proleak.camera.main_area] it splits the screen any way you like.
    Views are drawn by copies of the game camera: they show what it shows, but the game animates
    units in detail only around its own camera.

    Args:
        x: The map x it stands over.
        z: The map z it stands over.
        area: `(left, top, width, height)`: the part of the screen it shows on, as fractions of the
            screen from its top-left corner.
        y: Its height.
        yaw: The direction it faces, in degrees (0 looks along +z).
        pitch: How far it looks down, in degrees.
        fov: Its vertical field of view in degrees; None for the game camera's.

    Example:
        from proleak import camera, chat

        views = []

        @chat.command("split")
        def split(cmd):
            # The game camera on the left half, a view over each king on the right.
            camera.main_area((0, 0, 0.5, 1))
            king = camera.add_view(x=22, z=35, y=23, pitch=50,
                                   area=(0.5, 0, 0.5, 0.5))
            views.append(king)
            king = camera.add_view(x=65, z=35, y=23, pitch=50,
                                   area=(0.5, 0.5, 0.5, 0.5))
            views.append(king)

        @chat.command("unsplit")
        def unsplit(cmd):
            for view in views:
                view.remove()
            views.clear()
            camera.main_area(None)
    """
    _runtime.require_main("camera.add_view")
    values = {"x": x, "y": y, "z": z, "yaw": yaw, "pitch": pitch, "area": _area(area)}
    if fov is not None:
        values["fov"] = fov
    with mapped():
        return View(_runtime.bridge().ViewAdd(_runtime.owner_of(), json.dumps(values)))


def main_area(area: Area | None) -> None:
    """Give the game camera part of the screen only, `(left, top, width, height)` as fractions of
    the screen from its top-left corner, or all of it again with None. One plugin holds it at a
    time; it goes back to the whole screen when that plugin unloads. While the
    [overview][proleak.camera.overview] shows, the overview lays out the game camera itself.

    Args:
        area: The part of the screen, or None for all of it.
    """
    _runtime.require_main("camera.main_area")
    with mapped():
        _runtime.bridge().MainArea(_runtime.owner_of(), None if area is None else json.dumps(_area(area)))
