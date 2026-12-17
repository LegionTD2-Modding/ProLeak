import json

import pytest

from proleak import _runtime, world
from proleak.errors import UnitGone
from tests import worlddata
from tests.gamedata import TABLES


def as_plugin(fn):
    return _runtime.invoke("p.w", 2000, fn)


@pytest.fixture
def game(bridge):
    bridge.tables = TABLES
    bridge.world = json.dumps(worlddata.frame())
    bridge.local = 1
    return bridge


def test_me_players_teams(game):
    me = as_plugin(world.me)
    assert (me.slot, me.name, me.is_me) == (1, "Kidev", True)
    assert [p.slot for p in as_plugin(world.players)] == [1, 5]
    west, east = as_plugin(world.teams)
    assert [p.slot for p in west.players] == [1] and west.king.id == 2
    assert me.team.id == 0 and me.teammates == []
    assert me.attacking.slot == 5 and me.defending.slot == 5
    assert as_plugin(lambda: (world.wave, world.phase)) == (3, "build")
    assert as_plugin(lambda: world.player(9)) is None
    # A slot of None (a unit no one owns) is no player, never the local one.
    assert as_plugin(lambda: world.player(None)) is None
    # world.player needs a slot: the client's own player is world.me().
    with pytest.raises(TypeError):
        as_plugin(world.player)


def test_player_members(game):
    me = as_plugin(world.me)
    assert (me.gold, me.mythium, me.income, me.workers, me.food, me.food_cap, me.value) == (120, 40, 22, 3.0, 5, 15, 300)
    assert me.legion.name == "Element"
    assert me.spell.name == "Divine Blessing"
    assert [s.name for s in me.spell_choices] == ["Divine Blessing"]
    assert as_plugin(lambda: world.player(5)).spell_choices == []
    assert as_plugin(lambda: world.player(5)).mastermind.name == "Greed"
    assert [u.name for u in me.rolls] == ["Peewee"]
    assert me.king_upgrades == {"attack": 2, "regen": 0, "spell": 1}
    assert [u.name for u in me.mercenaries_sent()] == ["Snail"]
    assert [u.name for u in as_plugin(lambda: world.player(5)).mercenaries_received(wave=2)] == ["Snail"]
    assert me.leaked(wave=2) == 12.5 and me.leaked(wave=9) == 0.0
    assert [u.id for u in me.workers_units()] == [8]
    assert me.lane.contains(5, 5) and not me.lane.contains(25, 5)


def test_unit_members_and_info_shortcuts(game):
    u = as_plugin(lambda: world.unit(6))
    assert (u.type, u.kind, u.name, u.legion, u.tier, u.role) == ("peewee_unit_id", "fighter", "Peewee", "Element", 2, "dps")
    assert (u.hp, u.max_hp, u.x, u.z, u.alive) == (40.0, 100.0, 5.0, 5.0, True)
    assert u.owner.slot == 1 and u.buffs == {"hero_aura_buff": 1}
    assert u.spell.name == "Divine Blessing"
    assert u.target.id == 40 and [t.id for t in as_plugin(lambda: world.unit(40)).targeted_by] == [6]
    assert [e.name for e in u.evolves_to] == ["Veteran"]
    assert u.area.owner.slot == 1
    assert as_plugin(lambda: world.unit(7)).spell is None


def test_filters(game):
    me = as_plugin(world.me)
    ids = lambda units: sorted(u.id for u in units)
    assert ids(me.fighters()) == [6, 7]
    assert ids(me.fighters(legion="element")) == [6]
    assert ids(me.fighters(legion="Grove")) == [7]
    assert ids(me.fighters(name="PEEWEE")) == [6]
    assert ids(me.fighters(tier=1)) == [7]
    assert ids(me.fighters(role="tank")) == [7]
    assert ids(me.fighters(spell="Divine Blessing")) == [6]
    assert ids(as_plugin(lambda: world.units(owner=5))) == [9]
    assert ids(as_plugin(lambda: world.units(owner=world.player(5)))) == [9]
    assert ids(as_plugin(lambda: world.units(near=(5, 5, 1.5)))) == [6, 7]
    assert ids(me.fighters(where=lambda u: u.hp < 50)) == [6]
    assert ids(as_plugin(lambda: world.units(wave=True))) == [40]
    assert ids(as_plugin(lambda: world.units(kind="king"))) == [2, 3]
    assert ids(as_plugin(lambda: world.units(kind="wave"))) == [40]
    assert as_plugin(lambda: world.unit(40).kind) == "wave"


def test_buff_carriers(game):
    assert sorted(u.id for u in as_plugin(lambda: world.units(buff="hero_aura_buff"))) == [6, 7]


def test_reused_id_raises_unit_gone(game):
    u = as_plugin(lambda: world.unit(6))
    game.frame = 2
    reused = worlddata.frame(frame=2)
    reused["units"][2]["generation"] = 7          # a new unit on id 6
    game.world = json.dumps(reused)
    assert not u.valid
    with pytest.raises(UnitGone):
        u.hp
    assert as_plugin(lambda: world.unit(6)).valid       # a fresh handle sees the new unit


def test_world_reads_once_per_frame(game):
    before = game.world_calls
    for _ in range(200):
        as_plugin(lambda: [u.hp for u in world.units()])
    assert game.world_calls - before == 1
    game.frame = 2
    as_plugin(lambda: [u.hp for u in world.units()])
    assert game.world_calls - before == 2


def test_a_player_or_the_phase_reads_the_header_alone_once_a_frame(game):
    game.frame = 5
    before = (game.world_calls, game.header_calls)
    as_plugin(lambda: [world.me(), world.phase, world.wave, world.players(), world.teams()])
    assert (game.world_calls - before[0], game.header_calls - before[1]) == (0, 1)


def test_one_unit_is_read_alone_and_kept_for_the_frame(game):
    game.frame = 6
    before = (game.world_calls, game.unit_calls)
    for _ in range(50):
        as_plugin(lambda: world.unit(2).hp)
    assert (game.world_calls - before[0], game.unit_calls - before[1]) == (0, 1)
    # Once every unit is read in the frame, a unit comes from that read.
    as_plugin(lambda: world.units())
    game.frame = 7
    as_plugin(lambda: world.units())
    calls = game.unit_calls
    as_plugin(lambda: world.unit(3))
    assert game.unit_calls == calls


def test_a_unit_that_came_or_went_reads_only_the_units_asked_again(game):
    game.frame = 8
    as_plugin(lambda: world.unit(2).hp)
    before = (game.world_calls, game.unit_calls)
    game.world_epoch += 1
    as_plugin(lambda: world.unit(2).hp)
    assert (game.world_calls - before[0], game.unit_calls - before[1]) == (0, 1)


def test_a_unit_that_appears_mid_frame_is_seen(game):
    assert as_plugin(lambda: world.unit(30)) is None
    added = worlddata.frame()
    added["units"].append(dict(added["units"][2], id=30, generation=40))
    game.world = json.dumps(added)
    game.world_epoch += 1                 # a unit hook dropped the frame read earlier
    u = as_plugin(lambda: world.unit(30))
    assert u is not None and u.valid and u.hp == added["units"][2]["hp"]


def test_unit_lookup_takes_a_unit(game):
    u = as_plugin(lambda: world.unit(6))
    assert as_plugin(lambda: world.unit(u)) == u


def test_a_placed_fighter_and_its_wave_fighter_link_each_other(game):
    frame = worlddata.frame()
    frame["units"][3]["wave_fighter"] = 41
    frame["units"].append(worlddata._u(id=41, type="mudman_unit_id", owner=1, placed=7, fights=True, **{"class": "ai_fighter"}))
    game.world = json.dumps(frame)
    game.world_epoch += 1
    placed = as_plugin(lambda: world.unit(7))
    copy = as_plugin(lambda: world.unit(41))
    assert (placed.kind, copy.kind) == ("fighter", "wave_fighter")
    assert as_plugin(lambda: (placed.wave_fighter.id, copy.placed.id)) == (41, 7)
    assert as_plugin(lambda: (placed.placed, copy.wave_fighter)) == (None, None)


def test_a_wave_fighter_whose_placed_fighter_is_in_the_fog_is_still_one(game):
    frame = worlddata.frame()
    frame["units"].append(worlddata._u(id=19, type="pulsebot_unit_id", owner=5, fights=True, **{"class": "ai_fighter"}))
    game.world = json.dumps(frame)
    game.world_epoch += 1
    fighter = as_plugin(lambda: world.unit(19))
    assert (fighter.kind, fighter.placed) == ("wave_fighter", None)


def test_a_fighter_of_the_other_team_stands_in_as_its_placed_fighter_until_removed(game):
    build = as_plugin(lambda: world.player(5).tab_build())
    tab = world.TabFighter({"type": "antler_unit_id", "unit": 10, "x": 72.5, "z": 91.0, "placed_at": 29800})
    stood = as_plugin(lambda: world.stand_in(tab))
    assert stood.unit_id == 9 and game.stand_ins == [("p.w", 9)]
    assert as_plugin(lambda: world.stand_in(11)).unit_id == 8
    stood.remove()
    stood.remove()
    assert game.stand_ins == [("p.w", 8)]
    assert as_plugin(lambda: world.stand_in(build[0].unit_id)) is None


def test_hidden_fighter(game):
    hidden = worlddata.frame()
    hidden["units"][2]["hidden"] = True
    game.world = json.dumps(hidden)
    game.world_epoch += 1
    assert as_plugin(lambda: world.unit(6)).hidden


def test_selected_only_for_me(game):
    assert [u.id for u in as_plugin(world.me).selected()] == [6]
    assert as_plugin(lambda: world.player(5)).selected() == []


def test_area_contains_and_units(game):
    lane = as_plugin(world.me).lane
    assert sorted(u.id for u in lane.units(kind="fighter")) == [6, 7]


def test_no_game_means_no_world(bridge):
    bridge.world = None
    assert as_plugin(world.me) is None
    assert as_plugin(world.players) == [] and as_plugin(world.units) == []


def test_a_region_is_read_by_name_with_its_centre(game):
    spawn = as_plugin(lambda: world.region("Spawn1"))
    assert spawn.centre == (12.5, 98.5) and spawn.contains(12, 98)
    assert as_plugin(lambda: world.region("Spawn9")) is None


def test_a_players_tab_build_is_read_from_the_scoreboard(game):
    enemy = as_plugin(lambda: world.player(5))
    build = as_plugin(enemy.tab_build)
    assert game.tab_read == 5
    assert [(f.unit_type, f.unit_id, f.x, f.z, f.placed_at) for f in build] == [("peewee_unit_id", 31, 12.5, 20.0, 64000)]


def test_select_replaces_the_selection_or_adds_to_it_and_leaves_out_what_the_game_would_not_select(game):
    for kind in ("official_ranked", "local"):
        game.kind = kind
        picked = as_plugin(lambda: world.select(6, world.unit(8)))
        assert [u.id for u in picked] == [6, 8] and game.selection == [6, 8]
    assert [u.id for u in as_plugin(lambda: world.select(40, add=True))] == [40]
    assert game.selection == [6, 8, 40]
    # A king here cannot be selected: with nothing left to select, the selection stays.
    assert as_plugin(lambda: world.select(2)) == []
    assert game.selection == [6, 8, 40]
    as_plugin(lambda: world.deselect(8))
    assert game.selection == [6, 40]
    as_plugin(world.deselect)
    assert game.selection == []


def test_the_players_split_into_your_team_and_the_others(game):
    assert [p.slot for p in as_plugin(world.allies)] == [1]
    assert [p.slot for p in as_plugin(world.enemies)] == [5]
    me, them = as_plugin(world.me), as_plugin(lambda: world.player(5))
    assert (me.is_ally, me.is_enemy) == (True, False)
    assert (them.is_ally, them.is_enemy) == (False, True)


def test_a_unit_is_yours_an_allys_or_an_enemys_by_its_owner(game):
    def relation(unit_id):
        u = world.unit(unit_id)
        return u.is_mine, u.is_ally, u.is_enemy

    assert as_plugin(lambda: relation(6)) == (True, True, False)
    assert as_plugin(lambda: relation(9)) == (False, False, True)
    # The wave's units and the kings belong to no player.
    assert as_plugin(lambda: relation(40)) == (False, False, False)
    assert as_plugin(lambda: relation(2)) == (False, False, False)


def test_your_selection_and_the_game_itself(game):
    assert as_plugin(world.in_game) is True
    assert [u.id for u in as_plugin(world.selected)] == [6]


def test_outside_a_game_nobody_is_an_ally_an_enemy_or_selected(bridge):
    bridge.world = None
    assert as_plugin(world.in_game) is False
    assert as_plugin(world.allies) == [] and as_plugin(world.enemies) == []
    assert as_plugin(world.selected) == []


def test_mine_keeps_your_units_or_the_others(game):
    assert sorted(u.id for u in as_plugin(lambda: world.units(kind="fighter", mine=True))) == [6, 7]
    assert sorted(u.id for u in as_plugin(lambda: world.units(kind="fighter", mine=False))) == [9]
    assert as_plugin(lambda: world.units(kind="worker", mine=False)) == []
