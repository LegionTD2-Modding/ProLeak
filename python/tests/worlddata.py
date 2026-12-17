"""One frame of a 1v1 world in the shape WorldFrame.ToJson writes."""
import copy

_UNIT = {"owner": 0, "class": "", "hp": 100.0, "max_hp": 100.0, "mana": 0.0, "max_mana": 0.0, "x": 0.0, "z": 0.0,
         "alive": True, "generation": 1, "placed": -1, "fights": False, "wave_fighter": -1, "target": -1, "targeted_by": [],
         "upgrades": [], "researches": [], "abilities": [], "buffs": {}, "hidden": False, "spell": ""}


def _u(**kw):
    u = dict(_UNIT)
    u.update(kw)
    return u


FRAME = {
    "frame": 1, "wave": 3, "phase": "build",
    "players": [
        {"slot": 1, "name": "Kidev", "team": 0, "gold": 120, "mythium": 40, "income": 22, "workers": 3.0, "food": 5,
         "food_cap": 15, "value": 300, "connected": True, "afk": False, "attacking": 5, "defending": 5,
         "legion": "element_legion_id", "mastermind": "", "spell": "divine_blessing_powerup_id",
         "spell_choices": ["divine_blessing_powerup_id", "gone_powerup_id"], "rolls": ["peewee_unit_id"], "king_upgrades": {"attack": 2, "regen": 0, "spell": 1},
         "mercs_sent": {"2": ["snail_unit_id"]}, "mercs_received": {}, "leaked": {"2": 12.5},
         "selected": [6], "lane": [0.0, 0.0, 10.0, 20.0]},
        {"slot": 5, "name": "Bot", "team": 1, "gold": 10, "mythium": 0, "income": 20, "workers": 1.0, "food": 3,
         "food_cap": 15, "value": 100, "connected": True, "afk": False, "attacking": 1, "defending": 1,
         "legion": "grove_legion_id", "mastermind": "greed_mastermind_id", "spell": "", "spell_choices": [], "rolls": [],
         "king_upgrades": {}, "mercs_sent": {}, "mercs_received": {"2": ["snail_unit_id"]}, "leaked": {},
         "selected": [], "lane": [20.0, 0.0, 30.0, 20.0]},
    ],
    "teams": [{"id": 0, "players": [1], "king": 2}, {"id": 1, "players": [5], "king": 3}],
    "units": [
        _u(id=2, type="earthking_unit_id", owner=11, **{"class": "ai_king"}, hp=900.0, max_hp=1000.0),
        _u(id=3, type="skyking_unit_id", owner=12, **{"class": "ai_king"}),
        _u(id=6, type="peewee_unit_id", owner=1, **{"class": "ai_fighter"}, hp=40.0, x=5.0, z=5.0,
           abilities=["divine_blessing_effect_ability"], spell="divine_blessing_powerup_id", buffs={"hero_aura_buff": 1},
           target=40),
        _u(id=7, type="mudman_unit_id", owner=1, **{"class": "ai_fighter"}, x=6.0, z=5.0, buffs={"hero_aura_buff": 2}),
        _u(id=8, type="worker_unit_id", owner=1, **{"class": "ai_worker"}),
        _u(id=9, type="mudman_unit_id", owner=5, **{"class": "ai_fighter"}, x=25.0, z=5.0),
        _u(id=40, type="crab_unit_id", owner=13, **{"class": "ai_creature"}, x=5.0, z=8.0, targeted_by=[6]),
    ],
}


def frame(**changes):
    f = copy.deepcopy(FRAME)
    f.update(changes)
    return f
