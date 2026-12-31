"""Read and move the game camera, read the mouse, view the game from a unit and split the screen
into panes. The camera only changes what this computer shows, so every call works on every
server."""
from __future__ import annotations

import json
from typing import TypedDict

from . import _runtime
from .errors import mapped
from .world import Unit
from .world import unit as _unit_of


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


def get() -> CameraDict | None:
    """Where the game camera is and where it looks, or None while the game has no camera (for a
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
    """Move or turn the camera. Omitted values stay as they are. A turn lasts until the game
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
    four lanes from high above. In a 4v4 game the screen splits in four, one quarter per pair of
    lanes. Once the players of a side (or of a pair) have finished the wave, their part of the
    screen cuts to their king corridor. At the end each half shows its king with the result. The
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


def invert(on: bool = True) -> None:
    """Turn the game's inverted camera on or off: the map seen from its other end, with the
    camera's dragging, edge panning and limits turned with it, as the game's own Invert camera
    key does. A plugin's inversion ends with the game.

    Args:
        on: True turns the camera round, False turns it back.

    Example:
        from proleak import camera, on

        @on("game.started")
        def from_the_spawn(ev):
            camera.invert()
    """
    _runtime.require_main("camera.invert")
    with mapped():
        _runtime.bridge().CameraInvert(_runtime.owner_of(), bool(on))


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


def _third_view(distance, yaw, pitch, show_unit, orbit, mouse_look=False, game_keys=True):
    view = {"mode": "third", "distance": float(distance)}
    if yaw is not None:
        view["yaw"] = float(yaw)
    view.update(pitch=float(pitch), show_unit=bool(show_unit), orbit=bool(orbit), mouse_look=bool(mouse_look),
                game_keys=bool(game_keys))
    return view


_views = {}             # plugin id -> the last unit view it started


def _start(unit, view):
    _runtime.require_main("camera.pov")
    owner = _runtime.owner_of()
    with mapped():
        token = _runtime.bridge().Pov(owner, int(getattr(unit, "id", unit)), json.dumps(view))
    started = _views[owner] = Pov(token, view)
    return started


def pov(unit: Unit | int, offset: tuple[float, float, float] = (0.0, 0.0, 0.0), pitch: float = 0.0,
        show_unit: bool = False, look: tuple[float, float] | None = None) -> Pov:
    """Ride `unit` in first person and return a [Pov][proleak.camera.Pov].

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

        @input.key("F8")
        def ride(ev):
            view = camera.view()
            if view is not None:
                view.end()
            elif world.selected():
                camera.pov(world.selected()[0], offset=(0, 0.5, 0), pitch=10,
                           look=(90, 60))
    """
    return _start(unit, _first_view(offset, pitch, show_unit, look))


def third_person(unit: Unit | int, distance: float = 6.0, yaw: float | None = None, pitch: float = 25.0,
                 show_unit: bool = True, orbit: bool = True, mouse_look: bool = False, game_keys: bool = True) -> Pov:
    """Follow `unit` from behind and above, and return a [Pov][proleak.camera.Pov].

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
            control. The cursor and the game's clicks on the world stay, so the player still
            selects units.

    Example:
        from proleak import camera, ui

        def follow(unit):
            camera.third_person(unit, distance=8, pitch=30)


        ui.unit_menu.add("Follow", follow)
    """
    return _start(unit, _third_view(distance, yaw, pitch, show_unit, orbit, mouse_look, game_keys))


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
                       "show_unit": self._view["show_unit"], "orbit": self._view["orbit"],
                       "mouse_look": self._view.get("mouse_look", False),
                       "game_keys": self._view.get("game_keys", True)}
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
    def mouse_look(self) -> bool:
        """Third person: whether the mouse turns the camera with no button held, as
        [third_person][proleak.camera.third_person] describes."""
        self._third("mouse_look")
        return self._view["mouse_look"]

    @mouse_look.setter
    def mouse_look(self, value):
        self._third("mouse_look")
        self._apply(mouse_look=value)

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
        """End the view and put the camera back. It does nothing once the view has ended."""
        _runtime.require_main("camera.pov")
        with mapped():
            _runtime.bridge().PovEnd(self._token)



def view() -> Pov | None:
    """The unit view this plugin holds now ([pov][proleak.camera.pov] or
    [third_person][proleak.camera.third_person]), or None once it has ended or when it holds none.

    Example:
        from proleak import camera, input

        @input.key("Escape")
        def leave(ev):
            held = camera.view()
            if held is not None:
                held.end()
    """
    _runtime.require_main("camera.view")
    held = _views.get(_runtime.owner_of())
    return held if held is not None and held.alive else None


def end_view() -> bool:
    """End the unit view this plugin holds and put the camera back. It returns False when it holds none.

    It ends the view whether or not the plugin still has its [Pov][proleak.camera.Pov]: a handler
    stopped right after [pov][proleak.camera.pov] returned never kept it.

    Example:
        from proleak import camera

        def on_timeout(where):
            camera.end_view()
    """
    _runtime.require_main("camera.end_view")
    with mapped():
        return bool(_runtime.bridge().PovEndHeld(_runtime.owner_of()))


Area = tuple[float, float, float, float]

_held = {}              # plugin id -> its split's token


class Pane:
    """One pane of a split screen, from [split][proleak.camera.split]. The first pane is the
    game camera's. Every pane looks the game camera's way, from its own place.

    Example:
        from proleak import camera

        lanes, king = camera.split(2)
        king.look_at(x=22, z=48, zoom=23)
    """

    def __init__(self, token, index):
        self._token = token
        self.index = index
        """The pane's place in the split: 0 for the game camera's."""

    def _state(self):
        with mapped():
            return json.loads(str(_runtime.bridge().PaneJson(self._token, self.index)))

    @property
    def has_controls(self) -> bool:
        """True for the pane the game camera draws: the one the player's keys, screen edges, wheel
        and clicks move. With `follow_mouse`, that is the pane under the mouse."""
        return self.index == 0

    @property
    def alive(self) -> bool:
        """False once the split has ended."""
        return bool(_runtime.bridge().SplitAlive(self._token))

    @property
    def area(self) -> Area:
        """`(left, top, width, height)`: the part of the screen the pane shows on, as fractions of
        the screen from its top-left corner."""
        return tuple(self._state()["area"])

    @property
    def x(self) -> float:
        """The map x at the pane's centre."""
        return self._state()["x"]

    @property
    def z(self) -> float:
        """The map z at the pane's centre."""
        return self._state()["z"]

    @property
    def zoom(self) -> float:
        """The pane camera's height, as the game camera's zoom."""
        return self._state()["zoom"]

    def look_at(self, x: float, z: float, zoom: float | None = None) -> None:
        """Centre the pane on a map point.

        Args:
            x: The map x to centre on.
            z: The map z to centre on.
            zoom: The camera's height, as the game camera's zoom. None keeps the pane's.
        """
        _runtime.require_main("camera.pane")
        values = {"x": x, "z": z}
        if zoom is not None:
            values["zoom"] = zoom
        with mapped():
            _runtime.bridge().PaneLook(self._token, self.index, json.dumps(values))

    def show(self, min_x: float, min_z: float, max_x: float, max_z: float) -> None:
        """Point the pane so a part of the map fills it: the pane centres on it and comes as close
        as it can while showing all of it.

        Args:
            min_x: The part's smaller map x.
            min_z: The part's smaller map z.
            max_x: The part's larger map x.
            max_z: The part's larger map z.
        """
        _runtime.require_main("camera.pane")
        with mapped():
            _runtime.bridge().PaneFit(self._token, self.index, float(min_x), float(min_z), float(max_x), float(max_z))


def _areas(columns, rows):
    if columns < 1 or rows < 1 or columns * rows > 4:
        raise ValueError("a split has 1 to 4 panes")
    return [[c / columns, r / rows, 1 / columns, 1 / rows] for r in range(rows) for c in range(columns)]


def split(columns: int = 2, rows: int = 1, areas: list[Area] | None = None, follow_mouse: bool = False) -> tuple[Pane, ...]:
    """Split the screen into panes, each showing the map through its own camera, and return them
    in reading order (left to right, then top to bottom). The first pane is the game camera's: the
    player keeps moving it. Life bars, effects and units show in every pane as in the game's own
    view.

    Up to four panes show at once (each draws the whole scene again, which costs frame time).
    One plugin holds the split at a time. It ends with [unsplit][proleak.camera.unsplit], when
    the plugin unloads, when the game ends, or when the [overview][proleak.camera.overview] takes
    the screen.

    Args:
        columns: How many panes side by side.
        rows: How many panes one above the other.
        areas: In place of a grid, each pane's `(left, top, width, height)` as fractions of the
            screen from its top-left corner.
        follow_mouse: True moves the game camera to whichever pane the mouse is over, trading
            places with that pane's camera: the player's own controls (keys, edges, wheel, clicks)
            then move the pane under the mouse, and the others keep where they were left.

    Example:
        from proleak import camera, chat

        @chat.command("kings")
        def kings(cmd):
            # The game camera on the left half, a king on each right quarter.
            lanes, west, east = camera.split(areas=[
                (0, 0, 0.5, 1), (0.5, 0, 0.5, 0.5), (0.5, 0.5, 0.5, 0.5)])
            west.look_at(x=22, z=48, zoom=23)
            east.look_at(x=65, z=48, zoom=23)

        @chat.command("one")
        def one(cmd):
            camera.unsplit()
    """
    _runtime.require_main("camera.split")
    chosen = [list(map(float, a)) for a in areas] if areas is not None else _areas(columns, rows)
    owner = _runtime.owner_of()
    with mapped():
        token = _runtime.bridge().Split(owner, json.dumps(chosen), bool(follow_mouse))
    _held[owner] = token
    return tuple(Pane(token, i) for i in range(len(chosen)))


class MouseDict(TypedDict):
    x: float
    """Its place across the screen, 0 at the left edge to 1 at the right."""
    y: float
    """Its place down the screen, 0 at the top to 1 at the bottom."""
    pane: int | None
    """The index of the pane of a split screen it is over; None when the screen is not split or
    the mouse is between panes."""
    map: tuple[float, float] | None
    """The map point `(x, z)` it points at, through the camera under it; None off the map."""
    unit: Unit | None
    """The living [Unit][proleak.world.Unit] under it, None when there is none."""
    over_hud: bool
    """Whether it is over the game's HUD or a popup, where a click does not reach the map."""
    aiming: bool
    """Whether the player is placing a fighter or aiming a spell or an ability, which the next click
    confirms or cancels."""


def mouse() -> MouseDict:
    """Where the mouse is, the pane of a split screen it is over, and the map point and unit it points at.
    Reading it changes nothing in the game, so it works on any server. While a mouse-look
    [third_person][proleak.camera.third_person] view has the cursor, the mouse is the screen's
    centre, under the crosshair.

    Example:
        from proleak import camera, chat

        @chat.command("here")
        def here(cmd):
            m = camera.mouse()
            if m["map"] is not None:
                x, z = m["map"]
                cmd.reply(f"x {x:.1f}, z {z:.1f}, pane {m['pane']}")
    """
    _runtime.require_main("camera.mouse")
    with mapped():
        state = json.loads(str(_runtime.bridge().MouseJson()))
    if state.get("map") is not None:
        state["map"] = tuple(state["map"])
    state["unit"] = _unit_of(state.get("unit"))
    state["over_hud"] = bool(state.get("over_hud"))
    state["aiming"] = bool(state.get("aiming"))
    return state


def is_split() -> bool:
    """Whether this plugin holds a split screen ([split][proleak.camera.split]) now.

    Example:
        from proleak import camera, input

        @input.key("F7")
        def toggle(ev):
            if camera.is_split():
                camera.unsplit()
            else:
                camera.split(2)
    """
    _runtime.require_main("camera.is_split")
    token = _held.get(_runtime.owner_of())
    return token is not None and bool(_runtime.bridge().SplitAlive(token))


def unsplit() -> None:
    """Give the whole screen back to the game camera. Does nothing when the plugin has no split."""
    _runtime.require_main("camera.unsplit")
    token = _held.pop(_runtime.owner_of(), None)
    if token is not None:
        _runtime.bridge().Unsplit(token)
