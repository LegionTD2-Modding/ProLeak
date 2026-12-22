from proleak import data
from tests.gamedata import TABLES


def test_unit_info_fields_and_evolutions(bridge):
    bridge.tables = TABLES
    p = data.unit("peewee_unit_id")
    assert (p.name, p.legion, p.tier, p.role, p.unit_class) == ("Peewee", "element_legion_id", 2, "dps", "fighter")
    assert (p.gold_cost, p.value, p.attack_type, p.armor_type, p.skin_type) == (50, 50, "Magic", "Swift", "skin_flesh")
    assert data.unit("veteran_unit_id").skin_type == ""
    assert (p.move_type, data.unit("veteran_unit_id").move_type) == ("move_fly", "")
    assert (p.selection_scale, data.unit("veteran_unit_id").selection_scale) == ("size_small", "")
    assert [u.name for u in p.evolves_to] == ["Veteran"]
    assert [u.name for u in data.unit("veteran_unit_id").evolves_from] == ["Peewee"]
    assert data.unit("nope_unit_id") is None
    assert data.unit("crab_unit_id").unit_class == "wave"


def test_lookups_are_cached_for_the_session(bridge):
    bridge.tables = TABLES
    data.unit("mudman_unit_id")
    calls = bridge.data_calls
    data.unit("mudman_unit_id")
    data.unit("mudman_unit_id")
    assert bridge.data_calls == calls


def test_a_module_loads_in_one_call(bridge):
    bridge.tables = TABLES
    calls = bridge.data_calls
    data.units()
    data.mercenaries()
    data.legion("Element").fighters()
    assert bridge.data_calls - calls == 2          # units and legions, once each


def test_data_before_tables_load_is_empty(bridge):
    bridge.tables = {}
    assert data.unit("peewee_unit_id") is None
    assert data.waves() == [] and data.legions() == []
    bridge.tables = TABLES                       # the tables load later; nothing empty was cached
    assert data.unit("peewee_unit_id").name == "Peewee"


def test_mercenaries_and_waves_in_order(bridge):
    bridge.tables = TABLES
    assert [w.name for w in data.waves()] == ["Crab", "Wale"]
    w1 = data.wave(1)
    assert (w1.number, w1.unit.name, w1.count, w1.recommended_value) == (1, "Crab", 12, 250)
    assert [(m.name, m.mythium_cost, m.income) for m in data.mercenaries()] == [("Snail", 20, 6)]


def test_legions_spells_masterminds_kings(bridge):
    bridge.tables = TABLES
    element = data.legion("Element")
    assert element.id == "element_legion_id"
    assert sorted(u.name for u in element.fighters()) == ["Peewee", "Veteran"]
    spell = data.spell("Divine Blessing")
    assert spell.targets_fighter and not data.spell("allowance_powerup_id").targets_fighter
    assert [m.name for m in data.masterminds()] == ["Greed"]
    assert data.mastermind("greed_mastermind_id").number == 2
    assert data.mastermind(2).name == "Greed" and data.mastermind(3) is None
    assert [k.id for k in data.king_upgrades()] == ["attack", "regen", "spell"]


def test_economy_fields_of_waves_spells_and_king_upgrades(bridge):
    bridge.tables = TABLES
    crab, wale = data.waves()
    assert (crab.bounty, crab.leak_opponent_share, crab.leak_leaker_share) == (72, 0.2, 0.75)
    assert (wale.bounty, wale.leak_opponent_share, wale.leak_leaker_share) == (0, 0.0, 0.0)
    loan = data.spell("Loan")
    assert (loan.income, loan.offer_recommended_value) == (-30, 100)
    assert (loan.recommended_value_12, loan.recommended_value_13, loan.recommended_value_from_12) == (120, 160, 95)
    assert data.spell("Allowance").offer_recommended_value == 0
    attack = data.king_upgrades()[0]
    assert (attack.mythium_cost, attack.income) == (20, 6)


def test_filters_on_data_units(bridge):
    bridge.tables = TABLES
    assert sorted(u.name for u in data.units(legion="element")) == ["Peewee", "Veteran"]
    assert [u.name for u in data.units(name="peewee")] == ["Peewee"]
    assert [u.name for u in data.units(role="tank")] == ["Mudman"]
    assert [u.name for u in data.units(kind="fighter", where=lambda u: u.gold_cost > 60)] == ["Veteran"]


def test_warm_reads_the_modules_before_any_plugin_asks(bridge):
    bridge.tables = TABLES
    from proleak import _runtime
    _runtime.warm_data()
    calls = bridge.data_calls
    data.units()
    data.legions()
    data.waves()
    data.spells()
    data.ability("judgment_ability_id")
    data.buff("none_buff_id")
    assert bridge.data_calls == calls


def test_waves_leave_out_the_template_and_legions_say_if_playable(bridge):
    bridge.tables = TABLES
    assert [w.number for w in data.waves()] == [1, 2]
    assert data.wave(0) is None
    assert [lg.name for lg in data.legions() if lg.playable] == ["Element", "Grove"]


def test_a_unit_has_its_icon(bridge):
    bridge.tables = TABLES
    assert (data.unit("peewee_unit_id").icon, data.unit("veteran_unit_id").icon) == ("Icons/Peewee.png", "")


def test_a_buff_has_its_name_icon_and_tooltip(bridge):
    bridge.tables = TABLES
    frost = data.buff("chain_frost_buff_id")
    assert (frost.name, frost.icon, frost.tooltip, frost.negative) == ("Chain Frost", "Icons/ChainFrost.png", "This unit attacks slower", True)
    assert data.buff("nope_buff_id") is None


def test_an_ability_has_its_icon_cooldown_mana_area_and_range(bridge):
    bridge.tables = TABLES
    judgment = data.ability("Judgment")
    assert (judgment.id, judgment.icon, judgment.cooldown, judgment.mana_cost) == ("judgment_ability_id", "Icons/Judgment.png", 10.0, 4.0)
    assert judgment.tooltip == "Slams his staff on the ground"
    assert (judgment.area, judgment.cast_range) == (7.75, 2.5)
    assert (data.ability("chain_frost_ability_id").area, data.ability("chain_frost_ability_id").cast_range) == (0.0, 0.0)
    assert (data.ability("chain_frost_ability_id").cooldown, data.ability("nope_ability_id")) == (0.0, None)


def test_emotes_by_slot_or_name(bridge):
    bridge.tables = {"emotes": {
        "0": {"name": "cheer", "image": "emotes/cheer.png", "item": "cheerful_game_coach_item_id"},
        "2": {"name": "clap", "image": "emotes/clap.png", "item": ""},
        "10": {"name": "DarthCoach", "image": "icons/Coach/DarthCoach.png", "item": "darth_game_coach_item_id"},
    }}
    assert [(e.slot, e.name) for e in data.emotes()] == [(0, "cheer"), (2, "clap"), (10, "DarthCoach")]
    assert data.emote("Clap").slot == 2 and data.emote(10).item == "darth_game_coach_item_id"
    assert data.emote("nope") is None and data.emote(5) is None
