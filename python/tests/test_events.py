import pytest

from proleak import errors, world
from proleak._events import Event
from proleak.data import UnitInfo
from proleak.errors import EditRefused, EventExpired, FieldTypeError, NotCancellable, ReadOnlyField
from tests.fakes import EditRefusedException, FakeCtx


def test_reads_fields_lazily():
    ctx = FakeCtx()
    ev = Event(ctx)
    assert ev.text == "hi"
    assert ev.tags == ["a"]
    assert ev.name == "chat.send"
    assert ev.pre is True
    assert ev.frame == 7


@pytest.mark.parametrize("value,kind", [
    (True, "Bool"), (5, "Long"), (0.5, "Double"), ("x", "String"), (None, "Null"),
])
def test_setter_is_chosen_by_python_type(value, kind):
    ctx = FakeCtx(values={"text": "hi", "count": 1, "ratio": 0.1, "flag": False})
    ev = Event(ctx)
    field = {"Bool": "flag", "Long": "count", "Double": "ratio", "String": "text", "Null": "text"}[kind]
    setattr(ev, field, value)
    assert ctx.calls[-1][0] == kind


def test_unsupported_python_type_is_a_type_error():
    with pytest.raises(FieldTypeError):
        Event(FakeCtx()).text = ["not", "a", "string"]


def test_dotnet_errors_are_mapped():
    ctx = FakeCtx()
    ev = Event(ctx)
    with pytest.raises(ReadOnlyField):
        ev.tags = None
    with pytest.raises(FieldTypeError):
        ev.text = 3
    with pytest.raises(AttributeError):
        _ = ev.nope
    with pytest.raises(NotCancellable):
        Event(FakeCtx(cancellable=False)).cancel()
    ctx.IsLive = False
    with pytest.raises(EventExpired):
        _ = ev.text


def test_fields_snapshot():
    assert Event(FakeCtx()).fields() == {"text": "hi", "count": 1, "tags": ["a"]}


def test_private_names_are_not_fields():
    with pytest.raises(AttributeError):
        _ = Event(FakeCtx())._missing


def test_a_feature_off_on_this_game_version_reaches_python_by_its_kind():
    from proleak.errors import ActionUnavailable, AdvancedUnavailable, FeatureUnavailable, mapped

    class ActionUnavailableException(Exception): # noqa: N818 - named as the C# exception
        Message = "actions.hire is unavailable on this game version: TryHireUnit changed"

    class AdvancedUnavailableException(Exception): # noqa: N818
        Message = "advanced is unavailable"

    with pytest.raises(ActionUnavailable) as e:
        with mapped():
            raise ActionUnavailableException()
    assert isinstance(e.value, FeatureUnavailable)
    assert "TryHireUnit" in str(e.value)
    with pytest.raises(AdvancedUnavailable):
        with mapped():
            raise AdvancedUnavailableException()


def _request():
    return FakeCtx(name="spell.placing", values={"player": 1, "unit": 4, "units": [4], "type": "a", "types": ["a"]},
                   types={"player": "Integer", "unit": "Integer", "units": "List", "types": "List"})


def test_assigning_a_unit_sends_its_id():
    ctx = _request()
    ev = Event(ctx)
    ev.unit = world.Unit(9, 0)
    ev.player = world.Player(2)
    ev.unit = world.Team(1)
    info = UnitInfo.__new__(UnitInfo)
    info.id = "imp_unit_id"
    ev.type = info
    assert ctx.calls == [("Long", "unit", 9), ("Long", "player", 2), ("Long", "unit", 1), ("String", "type", "imp_unit_id")]


def test_assigning_a_list_of_units_sends_their_ids():
    ctx = _request()
    ev = Event(ctx)
    ev.units = [world.Unit(7, 0), 8, world.Unit(9, 3)]
    ev.units = (world.Unit(5, 0),)
    ev.units = []
    ev.types = ["snail_unit_id", "imp_unit_id"]
    assert ctx.calls == [("Longs", "units", [7, 8, 9]), ("Longs", "units", [5]), ("Longs", "units", []),
                         ("Strings", "types", ["snail_unit_id", "imp_unit_id"])]
    for bad in ([7, "x"], [True], [1.5], [2 ** 64]):
        with pytest.raises(FieldTypeError):
            ev.units = bad
    assert len(ctx.calls) == 4


def test_edit_refused_maps_from_dotnet():
    with pytest.raises(EditRefused) as e:
        with errors.mapped():
            raise EditRefusedException("spell.choosing: spell: x is not offered")
    assert "x is not offered" in str(e.value)
    assert issubclass(EditRefused, errors.ProLeakError)
