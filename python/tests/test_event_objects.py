import json

from proleak import _runtime, world
from proleak._events import Event
from tests import worlddata
from tests.fakes import FakeCtx
from tests.gamedata import TABLES


def _ev(name, values, refers, types=None):
    return Event(FakeCtx(name=name, values=values, phase="Post", refers=refers, types=types))


def test_event_fields_become_objects(bridge):
    bridge.tables = TABLES
    bridge.world = json.dumps(worlddata.frame())

    def check():
        ev = _ev("unit.built", {"player": 1, "unit": 6, "type": "peewee_unit_id", "x": 5.0},
                 {"player": "player", "unit": "unit", "type": "unit_type"},
                 {"player": "Integer", "unit": "Integer", "x": "Float"})
        assert ev.player.name == "Kidev" and ev.player.is_local and ev.player == 1
        assert ev.unit.name == "Peewee" and int(ev.unit) == 6
        assert ev.type == "peewee_unit_id" and ev.info.name == "Peewee"
        assert ev.x == 5.0
        leak = _ev("team.leaked", {"team": 0, "players": [1], "wave": 3},
                   {"team": "team", "players": "player", "wave": "wave"},
                   {"team": "Integer", "players": "List", "wave": "Integer"})
        assert leak.team.id == 0 and [p.slot for p in leak.players] == [1]
        assert leak.wave == 3
        spell = _ev("spell.chosen", {"player": 1, "spell": "divine_blessing_powerup_id", "unit": -1},
                    {"player": "player", "spell": "spell", "unit": "unit"}, {"player": "Integer", "unit": "Integer"})
        assert spell.spell.name == "Divine Blessing" and spell.unit is None
        dead = _ev("unit.died", {"unit": 77, "killer": 40}, {"unit": "unit", "killer": "unit"},
                   {"unit": "Integer", "killer": "Integer"})
        assert dead.unit.id == 77 and not dead.unit.valid      # already gone from the world
        assert dead.killer.name == "Crab"
        wave = _ev("wave.started", {"wave": 1}, {"wave": "wave"}, {"wave": "Integer"})
        assert wave.wave == 1 and wave.info.name == "Crab"

    _runtime.invoke("p.ev", 2000, check)
