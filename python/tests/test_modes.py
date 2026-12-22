import json

import pytest

from proleak import _runtime, modes
from proleak.errors import ModeError, NotAllowedHere


def as_plugin(fn):
    return _runtime.invoke("p.test", 2000, fn)


def test_a_mode_registers_its_setup_and_its_card_with_the_bridge(bridge):
    @modes.mode("revenge", title="Weekly Revenge", subtitle="Attack the weekly build.", image="card.png", tooltip="Two lanes.", hue=120,
                info="Rules", info_popup="Attack it.", players=4)
    def setup(game):
        game.lanes[1].human()

    *card, wrapped = bridge.modes[0]
    assert tuple(card) == ("revenge", "Weekly Revenge", "Attack the weekly build.", "", 4, "card.png", "Two lanes.", 120.0, "Rules",
                           "Attack it.")
    wrapped(bridge.server_game)
    assert bridge.server_game.lanes == {1: "Human"}
    assert bridge.mode_assets == []
    assert bridge.mode_record is False


def test_a_mode_asks_to_be_recorded(bridge):
    @modes.mode("kept", title="Kept", subtitle="Recorded.", record=True)
    def setup(game):
        pass

    assert bridge.mode_record is True


def test_a_mode_lists_the_assets_only_it_uses(bridge):
    @modes.mode("snow", title="Snow", subtitle="It snows.", assets=["Particles/VFX/Environment/FallingSnow.pkfx"])
    def setup(game):
        pass

    assert bridge.mode_assets == ["Particles/VFX/Environment/FallingSnow.pkfx"]


def test_a_card_left_bare_takes_no_tooltip_the_default_hue_and_no_link(bridge):
    @modes.mode("plain", title="Plain", subtitle="As it is.")
    def setup(game):
        pass

    _, _, _, _, _, image, tooltip, hue, info, popup, _ = bridge.modes[0]
    assert (image, tooltip, info, popup) == ("", "", "", "")
    assert hue != hue  # NaN: the default purple


def test_a_mode_needs_a_title_and_a_subtitle(bridge):
    with pytest.raises(TypeError):
        modes.mode("bare")
    with pytest.raises(TypeError):
        modes.mode("half", title="Half")


def test_the_setup_seats_bots_idle_and_closed_lanes(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[2].bot(modes.bots.basic())
    game.lanes[3].idle()
    game.lanes[4].closed()
    assert bridge.server_game.lanes == {2: "Bot", 3: "Idle", 4: "Closed"}
    assert game.lanes[2].kind == "bot"


def test_an_idle_lane_can_be_held_by_another_player(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[2].idle(held_by=1)
    game.lanes[3].idle()
    assert bridge.server_game.lanes == {2: "Idle", 3: "Idle"}
    assert bridge.server_game.held == {"2": 1, "3": 0}
    with pytest.raises(TypeError):
        game.lanes[4].idle(held_by="1")


def test_an_open_lane_is_a_seat_its_bot_plays_when_nobody_takes_it(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[2].open()
    game.lanes[3].open(modes.bots.basic(king_heal=0.5))
    assert bridge.server_game.lanes == {2: "Open", 3: "Open"}
    assert bridge.server_game.heals == {2: 0.0, 3: 0.5}
    assert game.lanes[2].kind == "open"
    with pytest.raises(TypeError):
        game.lanes[4].open("basic")


def test_a_basic_bot_takes_its_king_heal_threshold(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[2].bot(modes.bots.basic(king_heal=0.25))
    assert bridge.server_game.heals == {2: 0.25}
    with pytest.raises(ValueError):
        modes.bots.basic(king_heal=2)


def test_a_flexible_bot_is_seated_as_one(bridge):
    game = modes.Game(bridge.server_game)
    game.lanes[2].bot(modes.bots.flexible(king_heal=0.25))
    game.lanes[3].open(modes.bots.flexible())
    assert bridge.server_game.lanes == {2: "Flexible", 3: "Open"}
    assert bridge.server_game.heals == {2: 0.25, 3: 0.0}
    assert bridge.server_game.flexible_open == {3}
    with pytest.raises(ValueError):
        modes.bots.flexible(king_heal=-1)


def test_a_seat_runner_marks_a_flexible_bot(bridge):
    @modes.mode("flexduo", title="Duo", subtitle="Two.", seat=lambda lobby: {1: lobby.players[0], 2: modes.bots.flexible()})
    def setup(game):
        pass

    run = bridge.mode_seats["flexduo"]
    raw = json.dumps({"west": [None] * 4, "east": [None] * 4, "others": [_player("s1", "Lea", me=True)], "solo": True, "seed": 3})
    assert json.loads(run(raw))["lanes"]["2"] == {"bot": 0.0, "flexible": True}


def test_systems_switch_by_name_and_the_session_does_not(bridge):
    game = modes.Game(bridge.server_game)
    game.waves.enabled = False
    assert bridge.systems["waves"] is False
    assert game.combat.enabled is True
    with pytest.raises(AttributeError):
        game.session.enabled = False


def test_a_policy_gets_server_units_and_answers_with_values(bridge):
    game = modes.Game(bridge.server_game)
    game.combat.damage = lambda attacker, target, base: base / 2 if target.owner == 11 else None
    damage = bridge.policies["damage"]
    assert damage(8, 7, 30.0) == 15.0
    assert damage(7, 8, 30.0) is None
    game.combat.target = lambda unit, candidates: candidates[-1]
    assert bridge.policies["target"](8, [7, 8]) == 8
    game.economy.income = None
    assert bridge.policies["income"] is None


def test_a_policy_name_must_be_one_of_its_systems(bridge):
    game = modes.Game(bridge.server_game)
    with pytest.raises(AttributeError):
        game.combat.income = lambda p, d: 1


def test_a_player_locks_and_unlocks_a_control(bridge):
    player = modes.Game(bridge.server_game).players[0]
    player.lock("selling", "No refunds")
    player.lock("town")
    assert player.locks == {"selling": "No refunds", "town": "Switched off by the game mode"}
    player.unlock("selling")
    assert player.locks == {"town": "Switched off by the game mode"}


def test_locking_an_unknown_control_raises(bridge):
    player = modes.Game(bridge.server_game).players[0]
    with pytest.raises(ValueError):
        player.lock("king")
    with pytest.raises(ValueError):
        player.unlock("king")


def test_a_controlled_unit_is_steered_and_says_why_another_is_not(bridge):
    game = modes.Game(bridge.server_game)
    crab = game.unit(7)
    assert crab.steer(1.0, 2.0, 0.5, 0.0) == "the mode does not control the unit"
    crab.controlled = True
    assert crab.steer(1.0, 2.0, 0.5, 0.0) is None
    assert bridge.server_game.units[7].orders == [("steer", 1.0, 2.0, 0.5, 0.0)]
    assert crab.speed == 3.0


def test_a_unit_is_teleported_buffed_and_knows_its_enemies(bridge):
    game = modes.Game(bridge.server_game)
    crab, fighter = game.unit(7), game.unit(8)
    for raw in bridge.server_game.units.values():
        raw.game = bridge.server_game
    crab.teleport(5.0, 6.0)
    assert (crab.x, crab.z) == (5.0, 6.0)
    crab.add_buff("stunned_buff_id", 1)
    assert bridge.server_game.units[7].buffs == [("stunned_buff_id", 1.0)]
    assert crab.is_enemy_of(fighter) and [u.id for u in crab.enemies_in_range()] == [8]
    assert (crab.max_life, crab.max_mana) == (200.0, 10.0)


def test_a_region_of_the_map_has_its_corners_and_centre(bridge):
    game = modes.Game(bridge.server_game)
    king = game.region("LKing")
    assert (king.left, king.top, king.centre) == (18.0, 46.0, (22.5, 42.0))
    assert king.contains(20, 40) and not king.contains(20, 50)
    assert game.region("Nowhere") is None


def test_a_unit_turns_to_face_a_point(bridge):
    game = modes.Game(bridge.server_game)
    game.unit(7).face(4.0, 9.0)
    assert bridge.server_game.units[7].orders == [("face", 4.0, 9.0)]


def test_players_units_and_the_clock(bridge):
    game = modes.Game(bridge.server_game)
    player = game.players[0]
    player.gold += 10
    assert bridge.server_game.Players[0].Gold == 260
    assert [u.id for u in game.units(owner=11)] == [7]
    crab = game.unit(7)
    crab.order_move(1.0, 2.0)
    crab.order_route(3.0, 4.0)
    crab.sprint()
    crab.order_attack(game.unit(8))
    crab.ignore(game.unit(8))
    crab.unignore(game.unit(8))
    crab.controlled = True
    assert bridge.server_game.units[7].orders == [("move", 1.0, 2.0), ("route", 3.0, 4.0), ("sprint", True), ("attack", 8), ("ignore", 8), ("unignore", 8)]
    assert crab.controlled is True
    assert (crab.is_fighter, game.unit(8).is_fighter) == (False, True)
    assert (game.wave, game.tick, game.random(6), game.random_float()) == (3, 4200, 5, 0.25)
    spawned = game.spawn("crab_unit_id", 11, 3.0, 4.0)
    assert spawned.id == 99


def test_a_build_is_loaded_from_a_dict_or_its_text(bridge):
    game = modes.Game(bridge.server_game)
    game.load_build({"Towers": [], "Wave": 3})
    assert bridge.server_game.loaded == {"Towers": [], "Wave": 3}
    game.load_build('{"Wave": 4}')
    assert bridge.server_game.loaded == {"Wave": 4}


def test_a_monument_names_its_lane_flag_unit_and_pedestal(bridge):
    game = modes.Game(bridge.server_game)
    game.monument(1, 3, "proton_unit_id", "gold")
    game.monument(1, 3, None)
    assert bridge.server_game.monuments == [(1, 3, "proton_unit_id", "gold"), (1, 3, None, "")]


def test_a_sent_unit_walks_a_lane_from_its_spawn_or_a_point(bridge):
    game = modes.Game(bridge.server_game)
    scout = game.send("crab_unit_id", 2, fight=False)
    raw = bridge.server_game.units[98]
    assert (scout.id, raw.Lane, raw.X, raw.Z, scout.fights) == (98, 2, None, None, False)
    scout.fights = True
    assert raw.Fights is True
    game.send("crab_unit_id", 1, 12.5, 80.0)
    raw = bridge.server_game.units[98]
    assert (raw.Lane, raw.X, raw.Z, raw.Fights) == (1, 12.5, 80.0, True)
    with pytest.raises(TypeError):
        game.send("crab_unit_id", 1, 12.5)


def test_gates_open_close_and_take_a_life(bridge):
    game = modes.Game(bridge.server_game)
    west = game.gate("west")
    assert west.is_open is False and west.life is None
    assert (west.x, west.z) == (22.5, 40.0)
    west.life = 300
    assert bridge.server_game.gates[True].Life == 300.0
    west.open()
    assert west.is_open is True
    with pytest.raises(ValueError):
        game.gate("north")
    game.gates.enabled = False
    assert bridge.systems["gates"] is False
    game.gates.opens = lambda side, units: side == "west"
    assert bridge.policies["opens"](True, [7]) is True
    game.gates.holds = lambda unit: unit.controlled
    assert bridge.policies["holds"](7) is False


def test_timers_go_through_the_bridge(bridge):
    game = modes.Game(bridge.server_game)
    calls = []
    t = game.after(1000, lambda: calls.append(1))
    game.every(500, lambda: calls.append(2))
    assert [(ms, repeat) for ms, _, repeat in bridge.timers] == [(1000, False), (500, True)]
    game.cancel(t)
    assert bridge.cancelled == [1]


def test_server_handlers_subscribe_with_the_bridge(bridge):
    @modes.on("unit.damaged", pre=True, priority=3)
    def halve(ev):
        ev.damage *= 0.5

    assert bridge.mode_handlers[0][:3] == ("unit.damaged", True, 3)


def test_play_says_why_it_cannot(bridge):
    assert modes.play("revenge") is None
    bridge.mode_answer = "there is no mode revenge"
    with pytest.raises(ModeError, match="there is no mode revenge"):
        modes.play("revenge")
    assert bridge.mode_plays == ["revenge", "revenge"]


def test_server_scope_refusals_are_not_allowed_here(bridge):
    bridge.mode_refused = True
    with pytest.raises(NotAllowedHere):
        modes.game()
    with pytest.raises(NotAllowedHere):
        modes.Game(bridge.server_game).waves.enabled = False


def test_the_modes_lists_the_default_game_first(bridge):
    assert [m["id"] for m in modes.list_modes()] == ["proleak:classic"]


def test_the_cheats_rule_is_read_and_set(bridge):
    commands = modes.Game(bridge.server_game).commands
    assert commands.cheats == "debug"
    commands.cheats = "off"
    assert commands.cheats == "off"
    with pytest.raises(ValueError):
        commands.cheats = "always"


def test_who_may_cheat_is_asked_with_players(bridge):
    commands = modes.Game(bridge.server_game).commands
    commands.allow(lambda player: player.slot == 1)
    assert bridge.policies["cheats_allowed"](1) is True
    commands.allow(lambda player: player.slot != 1)
    assert bridge.policies["cheats_allowed"](1) is False
    commands.allow(None)
    assert bridge.policies["cheats_allowed"] is None


def test_a_command_is_switched_off_and_back_on(bridge):
    commands = modes.Game(bridge.server_game).commands
    assert "maphack" in commands.names
    commands.disable("maphack")
    assert not commands.enabled("maphack")
    commands.enable("maphack")
    assert commands.enabled("maphack")
    with pytest.raises(ValueError):
        commands.disable("teleport")


def test_a_mode_tells_its_server_and_reads_the_weekly_winner(bridge):
    from proleak import game
    _runtime.invoke("p.m", 2000, lambda: modes.tell("boost", {"gold": 50}))
    assert bridge.tells[-1] == ("p.m", "boost", {"gold": 50})
    winner = _runtime.invoke("p.m", 2000, game.weekly_winner)
    assert (winner["displayName"], winner["towerBuild"]["Wave"]) == ("Winner", 9)


def test_a_king_learns_and_casts_its_spells(bridge):
    game = modes.Game(bridge.server_game)
    king = game.king("west")
    king.learn("judgment_ability_id")
    assert king.cast("judgment_ability_id", x=1.0, z=2.0) == "not enough mana"
    king.mana = 4
    assert king.cast("chain_frost_ability_id", target=game.unit(7)) is None
    assert king.cast("judgment_ability_id", x=3, z=4, area=2) is None
    raw = bridge.server_game.units[50]
    assert raw.learned == ["judgment_ability_id"]
    assert raw.casts == [("judgment_ability_id", None, 1.0, 2.0, None), ("chain_frost_ability_id", 7, None, None, None),
                         ("judgment_ability_id", None, 3.0, 4.0, 2.0)]
    with pytest.raises(ValueError):
        game.king("north")


def test_the_server_tells_one_players_client_with_checked_names(bridge):
    game = modes.Game(bridge.server_game)
    game.tell(2, "king", {"unit": 50})
    assert bridge.server_game.told == [(2, "king", {"unit": 50})]
    with pytest.raises(ValueError):
        game.tell(2, "", None)
    with pytest.raises(ValueError):
        game.tell(2, "big", "x" * 20000)


def test_a_units_ai_choice_is_its_target_or_its_route_point(bridge):
    from types import SimpleNamespace
    game = modes.Game(bridge.server_game)
    crab = game.unit(7)
    assert crab.ai_choice is None
    bridge.server_game.units[7].AiChoice = SimpleNamespace(Item1=bridge.server_game.units[8], Item2=3.0, Item3=4.0)
    choice = crab.ai_choice
    assert (choice["target"].id, choice["x"], choice["z"]) == (8, 3.0, 4.0)
    bridge.server_game.units[7].AiChoice = SimpleNamespace(Item1=None, Item2=5.0, Item3=6.0)
    assert crab.ai_choice == {"target": None, "x": 5.0, "z": 6.0}


def test_a_mode_ends_the_build_phase(bridge):
    game = modes.Game(bridge.server_game)
    game.start_wave()
    assert bridge.server_game.started_waves == 1


def test_a_mode_picks_a_players_legion(bridge):
    player = modes.Game(bridge.server_game).players[0]
    player.pick_legion("element_builder_unit_id")
    assert bridge.server_game.Players[0].legion == "element_builder_unit_id"
    with pytest.raises(ValueError):
        player.pick_legion("nobody")


def test_a_mode_hires_a_mercenary_for_a_player(bridge):
    player = modes.Game(bridge.server_game).players[0]
    player.hire("brute_unit_id")
    assert bridge.server_game.Players[0].hired == ["brute_unit_id"]
    with pytest.raises(ValueError):
        player.hire("nobody")


def test_a_mode_sets_the_games_speed_and_gives_it_back(bridge):
    game = modes.Game(bridge.server_game)
    game.speed = 0.25
    assert game.speed == 0.25
    game.speed = None
    assert game.speed == 1.3
    with pytest.raises(ValueError):
        game.speed = 0


def test_a_mode_ends_and_pauses_the_game(bridge):
    game = modes.Game(bridge.server_game)
    game.pause()
    game.end(won=False)
    assert (bridge.server_game.paused, bridge.server_game.ended) == (True, False)


def test_a_kings_spell_says_how_long_it_waits(bridge):
    king = modes.Game(bridge.server_game).king("west")
    assert king.spell_ready_in("judgment_ability_id") == 0
    king.mana = 8
    king.cast("judgment_ability_id", x=1.0, z=2.0)
    assert king.spell_ready_in("judgment_ability_id") == 10000


def _message(name, data, slot=None):
    from tests.fakes import FakeCtx
    values = {"message": name, "data": data} if slot is None else {"message": name, "data": data, "slot": slot}
    return FakeCtx(name="mode.message" if slot is not None else "mode.told", values=values, phase="Post",
                   refers={"data": "json"}, types={"slot": "Integer"})


def test_heard_calls_only_for_its_message_with_the_data_decoded(bridge):
    got = []

    @modes.heard("gold")
    def gold(ev):
        got.append((ev.slot, ev.data))

    event, _, _, handler = bridge.mode_handlers[-1]
    assert event == "mode.message"
    handler(modes._server_event(_message("score", '{"amount": 1}', slot=1)))
    handler(modes._server_event(_message("gold", '{"amount": 5}', slot=1)))
    handler(modes._server_event(_message("gold", "null", slot=1)))
    assert got == [(1, {"amount": 5}), (1, None)]


def test_told_calls_only_for_its_message_with_the_data_decoded(bridge):
    from proleak._events import Event
    got = []
    as_plugin(lambda: modes.told("score")(lambda ev: got.append(ev.data)))
    handler = [s[4] for s in bridge.subscriptions.values() if s[0] == "p.test" and s[1] == "mode.told"][0]
    handler(Event(_message("ready", "{}")))
    handler(Event(_message("score", '{"points": [1, 2]}')))
    assert got == [{"points": [1, 2]}]
    bridge.release_owner("p.test")


def test_playing_names_only_the_plugins_own_mode_while_it_plays(bridge):
    bridge.modes_json.append({"id": "p.test:half", "owner": "p.test", "name": "half", "playing": False})
    assert as_plugin(lambda: modes.playing("half")) is False
    bridge.modes_json[-1]["playing"] = True
    assert as_plugin(lambda: modes.playing("half")) is True
    assert _runtime.invoke("p.other", 2000, lambda: modes.playing("half")) is False


def test_a_player_is_found_by_slot(bridge):
    game = modes.Game(bridge.server_game)
    assert game.player(1).slot == 1
    assert game.player(4) is None


def test_unit_gives_a_living_unit_only(bridge):
    game = modes.Game(bridge.server_game)
    assert game.unit(7).id == 7
    assert game.unit(99) is None
    bridge.server_game.units[7].Alive = False
    assert game.unit(7) is None


def test_a_policy_still_gets_a_unit_that_died(bridge):
    game = modes.Game(bridge.server_game)
    bridge.server_game.units[7].Alive = False
    seen = []
    game.economy.bounty = lambda dead, killer, default: seen.append((dead.id, killer.id)) or default
    bridge.policies["bounty"](7, 8, 3)
    assert seen == [(7, 8)]


def test_a_server_filter_calls_only_for_its_lane_and_refuses_a_field_it_lacks(bridge):
    from tests.fakes import FakeCtx
    got = []
    modes.on("lane.cleared", lane=1)(lambda ev: got.append(ev.lane))
    handler = bridge.mode_handlers[-1][3]
    for lane in (2, 1):
        handler(modes._server_event(FakeCtx(name="lane.cleared", values={"lane": lane, "wave": 3}, phase="Post",
                                            types={"lane": "Integer", "wave": "Integer"})))
    assert got == [1]
    with pytest.raises(ValueError, match="has no field 'side'"):
        modes.on("lane.cleared", side="west")(lambda ev: None)


def test_a_server_player_equals_its_slot(bridge):
    player = modes.Game(bridge.server_game).player(1)
    assert player == 1 and player == modes.Game(bridge.server_game).players[0] and player != 2


def _player(key, name=None, leader=False, me=False):
    return {"key": key, "name": name or key, "leader": leader, "me": me}


def _lobby(west=(), east=(), others=(), solo=False, seed=0):
    def places(team):
        team = list(team) + [None] * (4 - len(team))
        return [{"bot": True} if p == "bot" else None if p is None else _player(p) for p in team]
    return modes.Lobby._read({"west": places(west), "east": places(east), "others": [_player(p) for p in others],
                              "solo": solo, "seed": seed})


def _lanes(seated):
    return {lane: "bot" if isinstance(who, modes.Bot) else who.name for lane, who in seated.items()}


def test_a_lobby_counts_its_teams_players_and_bots():
    lobby = _lobby(west=["Lea", None, "bot"], east=["Ann"], others=["Bob"])
    assert [p.name if isinstance(p, modes.LobbyPlayer) else p for p in lobby.west.places][::3] == ["Lea", None]
    assert isinstance(lobby.west.places[2], modes.Bot)
    assert (lobby.west.count, lobby.east.count, len(lobby.others), lobby.total) == (2, 1, 1, 4)
    assert [p.name for p in lobby.players] == ["Lea", "Ann", "Bob"]
    assert len(lobby.bots) == 1
    assert lobby.solo is False


def test_seat_default_keeps_grid_order():
    assert _lanes(modes.seat_default(_lobby(west=["Lea", None, "bot"], east=[None, "Ann", None, "bot"]))) == \
        {1: "Lea", 2: "bot", 5: "Ann", 6: "bot"}


def test_seat_default_balances_others():
    seated = modes.seat_default(_lobby(west=["Lea", "Ann"], others=["Bob", "Cid"]))
    assert sorted(_lanes(seated).items())[:2] == [(1, "Lea"), (2, "Ann")]
    assert sorted(_lanes(seated)[lane] for lane in (5, 6)) == ["Bob", "Cid"]


def test_seat_default_moves_random_others():
    reds = {_lanes(modes.seat_default(_lobby(others=["Lea", "Ann", "Bob", "Cid"], seed=seed)))[1] for seed in range(20)}
    assert len(reds) > 1


def test_seat_default_puts_a_lone_player_on_lane_1():
    assert _lanes(modes.seat_default(_lobby(east=[None, None, "Lea"]))) == {1: "Lea"}
    assert _lanes(modes.seat_default(_lobby(others=["Lea"], solo=True))) == {1: "Lea"}


def test_seat_default_refuses_unequal_teams():
    refused = modes.seat_default(_lobby(west=["Lea", "Ann"], east=["Bob"]))
    assert isinstance(refused, modes.Refusal)
    assert refused.reason == "West has 2 and East 1. Teams need the same number of players and bots."


def test_seat_default_refuses_more_than_8():
    lobby = _lobby(west=["bot"] * 4, east=["bot"] * 4, others=["Lea"])
    assert modes.seat_default(lobby).reason == "There are more players and bots than lanes."


def test_a_refusal_needs_a_reason():
    assert modes.refuse("Only one.").reason == "Only one."
    with pytest.raises(ValueError):
        modes.refuse("  ")


def test_a_seat_runner_returns_lanes_as_json(bridge):
    @modes.mode("duo", title="Duo", subtitle="Two.", seat=lambda lobby: {1: lobby.players[0], 2: modes.bots.basic(king_heal=0.25)})
    def setup(game):
        pass

    run = bridge.mode_seats["duo"]
    raw = json.dumps({"west": [None] * 4, "east": [None] * 4, "others": [_player("s1", "Lea", me=True)], "solo": True, "seed": 3})
    assert json.loads(run(raw)) == {"lanes": {"1": {"key": "s1"}, "2": {"bot": 0.25, "flexible": False}}}


def test_a_seat_runner_reports_a_refusal(bridge):
    @modes.mode("solo", title="Solo", subtitle="One.", seat=lambda lobby: modes.refuse("Solo is for one player."))
    def setup(game):
        pass

    raw = json.dumps({"west": [None] * 4, "east": [None] * 4, "others": [], "solo": False, "seed": 0})
    assert json.loads(bridge.mode_seats["solo"](raw)) == {"refuse": "Solo is for one player."}


def test_a_seat_runner_rejects_what_is_not_a_table(bridge):
    @modes.mode("odd", title="Odd", subtitle="Odd.", seat=lambda lobby: {1: "Lea"})
    def setup(game):
        pass

    raw = json.dumps({"west": [None] * 4, "east": [None] * 4, "others": [], "solo": False, "seed": 0})
    with pytest.raises(TypeError, match="a player or a bot"):
        bridge.mode_seats["odd"](raw)


def test_a_mode_without_seat_registers_none(bridge):
    @modes.mode("plain", title="Plain", subtitle="Plain.")
    def setup(game):
        pass

    assert bridge.mode_seats["plain"] is None


def test_a_mode_sets_the_wave_interval_for_continuous_play(bridge):
    game = modes.Game(bridge.server_game)
    assert game.waves.interval is None
    game.waves.interval = 30000
    assert game.waves.interval == 30000
    assert bridge.server_game.WaveInterval == 30000
    game.waves.interval = None
    assert game.waves.interval is None
    with pytest.raises(ValueError):
        game.waves.interval = 0
    with pytest.raises(TypeError):
        game.waves.interval = "30s"
