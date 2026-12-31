---
icon: material/earth
---

# Players, units and game data

`proleak.world` reads the current match state: players, teams, units, wave and phase.
`proleak.data` reads the game's data tables: unit types, legions, waves, mercenaries, legion
spells, Mastermind playstyles and king upgrades. Both are read-only and work on every server
kind. Plugins can change the game only through [`actions`](modules.md#actions), using the same
actions as a player.

```python
from proleak import log, on, world

@on("wave.ended")
def report(ev):
    me = world.me()
    fighters, king = len(me.fighters()), me.team.king.hp
    log.info(f"wave {ev.wave}: {fighters} fighters, king at {king:.0f}")
```

## Reading the world

| Call | Returns |
|---|---|
| `world.me()` | the [`Player`](#players-and-teams) controlled by this client, or None outside a game |
| `world.player(slot)` | the player in `slot` (1 to 8), or None |
| `world.players()` | all active players (excluding spectators) |
| `world.allies()` | all players on your team, including you |
| `world.enemies()` | the players of the other teams |
| `world.selected()` | the units you have selected |
| `world.teams()` | every [`Team`](#players-and-teams) |
| `world.units(**filters)` | every [`Unit`](#units) matching the [filters](#filters) |
| `world.unit(unit_id)` | the current unit with this id, or None |
| `world.wave` | the current wave number (0 before wave 1) |
| `world.wave_info` | the [`WaveInfo`](#game-data) of the current wave, or None before wave 1 |
| `world.phase` | `"build"`, `"fight"` or `"none"` |
| `world.region(name)` | a named map region (`"Lane1"`, `"Spawn1"` or another region name) with its `centre` and `contains(x, z)`, or None |
| `world.in_game()` | True during a game you play, spectate or replay |

Outside a game, lists are empty and lookups return None. Like other game APIs, these calls work
only on the main thread. ProLeak reads requested data once per frame, so repeated reads in one
handler are cheap. `world.unit(unit_id)` reads only that unit. `world.me()`, `world.players()`,
`world.teams()`, `world.wave` and `world.phase` read players and teams without reading units.
Only `world.units()` and other calls that list units read every unit. During a large fight, this
can consume much of a handler's [time budget](writing-plugins.md#time-budgets-and-faults). Store
unit ids and use `world.unit` when you only need a few units.

## Players and teams

`Player`:

| Member | Meaning |
|---|---|
| `slot`, `name`, `is_me` | slot number, display name, True for the player this client controls |
| `is_ally`, `is_enemy` | whether the player is on your team (you included), or on another team |
| `team`, `teammates` | the player's `Team`, the other players of that team |
| `attacking`, `defending` | the player receiving this player's mercenaries, and the player sending mercenaries to this player |
| `gold`, `mythium`, `income`, `workers`, `food`, `food_cap`, `value` | current economy |
| `connected`, `afk` | connection state |
| `legion` | `LegionInfo` of the chosen legion |
| `mastermind` | `MastermindInfo` of the playstyle, or None |
| `spell` | `SpellInfo` of the chosen legion spell, or None |
| `rolls` | `[UnitInfo]` of the fighters the player can build (Mastermind roll) |
| `king_upgrades` | `{"attack": n, "regen": n, "spell": n}`, the levels bought |
| `lane` | the player's lane as an [`Area`](#units) |
| `units(**filters)` | the units the player owns |
| `fighters(**filters)` | the placed fighters, as `units(kind="fighter", ...)` |
| `workers_units()` | the worker units |
| `mercenaries_sent(wave=None)`, `mercenaries_received(wave=None)` | `[UnitInfo]` for one wave or all waves |
| `leaked(wave=None)` | leak percentage for a wave (the current wave by default) |
| `selected()` | the units you have selected, empty for other players (the client never receives their selection) |
| `tab_build()` | the player's fighters as the scoreboard (Tab) shows them, each a `TabFighter` (below) |

A `Player` compares equal to its slot number and can be converted to that number with `int()`.
Both `ev.player == 3` and `world.player(3) == 3` are valid comparisons.

`tab_build()` reads the game's scoreboard grid. For enemies, it contains the fighters present at
the start of their last fight, including those that died. The game clears the grid when a fight
starts and fills it during the first few seconds as towers become fighters. For your team, it
contains the current build. Each `TabFighter` has `unit_type`, `unit_id` (the unit's id at that
time), the build coordinates `x` and `z` in the player's lane (or the shared middle area for
players building together), and `placed_at` (game time in milliseconds).

`world.stand_in(fighter)` recreates an enemy's placed fighter on your client using its fighter
from the last fight. Pass a `TabFighter` from `tab_build()` or the fighter's id as `fighter`.
Fog hides enemy placed fighters during the build phase. A stand-in appears at its original build
position using the fighter data the server sent at the start of the fight. The game treats it as
a unit: hovering, selecting, the unit panel and tooltips work as they do for enemy units during
a fight. Only your client sees it. It cannot receive orders, and your client sends no messages
referencing it to the server. It disappears when the next fight starts, when you call `remove()`
on the returned `StandIn`, or when the plugin unloads. `stand_in` returns None during fights, in
replays or when the client already shows that placed fighter.

`Team` has `id`, `players`, `king` (a `Unit`) and `leaked(wave=None)`, which adds its players'
leak percentages.

The leak percentage is the bounty of units that reached the king divided by the wave's bounty,
expressed as a percentage. Leaked mercenaries also count, so it can exceed 100%.

## Units

| Member | Meaning |
|---|---|
| `id`, `type` | game id, unit type id (`peewee_unit_id`) |
| `hidden` | True for a placed fighter while its wave fighter is fighting |
| `kind` | `fighter`, `wave_fighter`, `worker`, `king`, `mercenary`, `wave` or `other` |
| `info` | the `UnitInfo` of the unit's type |
| `name`, `legion`, `tier`, `role`, `attack_type`, `armor_type`, `evolves_to` | read from `info` |
| `owner` | the owning `Player`, or None |
| `can_reach(x, z)` | whether the unit can walk to the map point around the map's walls |
| `is_mine`, `is_ally`, `is_enemy` | whether its owner is you (`world.me()`), a player of your team (you included) or a player of another team. All three are False for the wave's units and the kings, which no player owns |
| `hp`, `max_hp`, `mana`, `max_mana`, `x`, `z`, `alive` | current state |
| `upgrades` | the unit's upgrade ids |
| `researches` | the game's ids (research ids) of the upgrades that apply to the unit, such as the king upgrades |
| `buffs` | `{buff_type: stacks}` |
| `abilities` | abilities added to the unit, including legion spells |
| `spell` | the `SpellInfo` of the legion spell placed on this fighter, or None |
| `target`, `targeted_by` | the unit it attacks (or None), the units attacking it |
| `placed`, `wave_fighter` | the corresponding placed fighter or wave fighter, respectively, or None |
| `area` | the lane the unit stands in, or None |
| `valid` | False after the unit dies or its id is reassigned |

During a wave, a placed fighter (`kind == "fighter"`) stays hidden on its tile while a separate
unit (`kind == "wave_fighter"`) fights. `unit.wave_fighter` and `unit.placed` link the two. The
placed fighter's handle remains valid throughout the wave and through upgrades and downgrades.

```mermaid
flowchart LR
  B["placed fighter<br/>kind = fighter"] -->|wave starts: hidden = True| W["wave fighter<br/>kind = wave_fighter"]
  W -->|"unit.placed"| B
  B -->|"unit.wave_fighter"| W
  W -->|"dies (fighter.died) or the fight ends"| X([removed])
```

!!! warning "A handle outlives its unit"

    A `Unit` handle refers to the original unit. When that unit dies or the game reuses its id,
    `valid` becomes False and every other member raises `proleak.errors.UnitGone`. Check
    `unit.valid` before using a handle stored across frames.

Upgrades and downgrades preserve the unit: its `type` changes, but its handle remains valid. A
`Unit` compares equal to its id and uses it as its hash, so it works as a dictionary key.

An `Area` has `name`, `owner`, `contains(x, z)` and `units(**filters)`.

## Filters

`world.units`, `Player.units`, `Player.fighters` and `Area.units` accept the same optional
keyword filters. Units must match every supplied filter:

| Filter | Keeps |
|---|---|
| `kind` | units of that kind |
| `type` | units of that type id |
| `name` | units whose display name or type id matches |
| `legion` | units of that legion, by id or name (`"element"`, `"Element"`) |
| `tier`, `role`, `attack_type`, `armor_type` | units with that value in their `UnitInfo` |
| `spell` | units carrying that legion spell, by id or name |
| `buff` | units carrying that buff type |
| `owner` | units of that `Player` or slot |
| `mine=True` | your units (`mine=False`: the others) |
| `wave=True` | wave units, the same as `kind="wave"` (mercenaries have their own kind) |
| `near=(x, z, radius)` | units within `radius` of the point |
| `where` | units for which the callable returns True |

Name comparisons ignore case.

To find units affected by an aura, filter by its buff: `world.units(buff="<buff type>")`.

## Selecting units

`world.select(*units, add=False)` selects units just like clicking them, updating selection
rings, the unit panel and selection keys. It replaces the current selection unless `add=True`
and returns the selected units. Hidden, dead or unselectable units are ignored. If no valid
units remain, the selection is unchanged. `world.deselect(*units)` removes units from the
selection, or clears it if no units are given.

Selection works on every server because it changes the local display. As with a click, the game
tells the server which unit is shown in the panel.

```python
from proleak import input, world


@input.key("F2")
def my_fighters(ev):
    world.select(*world.units(kind="fighter", where=lambda u: u.is_mine))
```

## Game data

| Call | Returns |
|---|---|
| `data.unit(type)`, `data.units(**filters)` | `UnitInfo`. `units` takes `kind`, `name`, `legion`, `tier`, `role`, `attack_type`, `armor_type`, `where` |
| `data.legion(id_or_name)`, `data.legions()` | `LegionInfo` |
| `data.wave(number)`, `data.waves()` | `WaveInfo` |
| `data.mercenaries()` | the mercenaries a player can send, cheapest first |
| `data.spell(id_or_name)`, `data.spells()` | `SpellInfo` (legion spells) |
| `data.ability(id_or_name)` | `AbilityInfo` (any ability: a fighter's, a king's) |
| `data.buff(id_or_name)` | `BuffInfo` (any buff a unit carries) |
| `data.mastermind(id_or_name)`, `data.masterminds()` | `MastermindInfo` |
| `data.king_upgrades()` | the three king upgrades: `attack`, `regen`, `spell` |

| Record | Fields |
|---|---|
| `UnitInfo` | `id`, `name`, `icon`, `legion`, `tier`, `role`, `unit_class`, `gold_cost`, `mythium_cost`, `food_cost`, `value`, `income`, `attack_type`, `armor_type`, `abilities`, `evolves_to`, `evolves_from` |
| `LegionInfo` | `id`, `name`, `playable`, `fighters()` |
| `WaveInfo` | `number`, `name`, `unit` (a `UnitInfo`), `count`, `recommended_value`, `bounty`, `leak_opponent_share`, `leak_leaker_share` |
| `SpellInfo` | `id`, `name`, `description`, `category`, `targets_fighter`, `income`, `offer_recommended_value`, `recommended_value_12`, `recommended_value_13`, `recommended_value_from_12` |
| `AbilityInfo` | `id`, `name`, `icon`, `cooldown`, `mana_cost`, `tooltip`, `area` (its radius, or each bounce's reach), `cast_range` |
| `BuffInfo` | `id`, `name`, `icon`, `tooltip`, `negative` |
| `MastermindInfo` | `id`, `name`, `description` |
| `KingUpgradeInfo` | `id`, `research`, `name`, `mythium_cost`, `income` |

`unit_class` is `fighter`, `mercenary`, `wave`, `worker`, `king` or `other`. A spell with
`targets_fighter` set applies to a single fighter. Other spells apply to the player.

Values come from the game's data tables, so balance patches can change them without a ProLeak
release. Lookups return None or empty lists until the game loads its tables in the main menu.

## Events with objects

Event fields referring to players, units, teams, legion spells or playstyles contain objects:
`ev.player`, `ev.sender` and `ev.target` are `Player`s, `ev.unit`, `ev.placed` and `ev.king` are
`Unit`s, `ev.team` is a `Team`, `ev.spell` is a `SpellInfo` and `ev.mastermind` is a
`MastermindInfo`. Received chat, ping and mercenary events identify the sending player as
`sender`. [Game events](api/events.md) lists each field's type. Other fields contain plain
values. `ev.info` contains the data record for the event's first unit type or wave field (the
old type for `unit.upgraded`). Removed units still have handles containing their `id`, with
`valid` set to False.

ProLeak raises these events by comparing the world between frames, after the game processes its
changes. They have no pre phase. When any plugin listens to these events, ProLeak compares
players, teams and kings every frame. `unit.upgraded`, `unit.downgraded`, `spell.placed` and
`spell.removed` also compare placed fighters, so listening to any of them requires reading every
unit each frame:

| Event | Fields |
|---|---|
| `wave.ended` | `wave` |
| `phase.changed` | `phase`, `wave` |
| `unit.upgraded` | `player`, `unit`, `old_type`, `new_type` |
| `team.leaked` | `team`, `wave`, `percent`, `players` |
| `king.damaged` | `king`, `team`, `amount`, `hp`, `max_hp` |
| `king.died` | `king`, `team` |
| `mercenary.sent` | `player`, `target`, `type`, `wave` |
| `spell.chosen` | `player`, `spell` |
| `spell.placed` | `player`, `spell`, `unit` (the fighter that now carries it) |
| `spell.removed` | `player`, `spell`, `unit` (the fighter that carried it, when the spell is undone) |
| `unit.downgraded` | `player`, `unit`, `old_type`, `new_type` |
| `mastermind.chosen` | `player`, `mastermind` |
| `roll.rerolled` | `player`, `old`, `new` |
| `king.upgraded` | `player`, `team`, `upgrade` (`attack`, `regen` or `spell`), `level` |
| `player.disconnected`, `player.reconnected`, `player.afk` | `player` |

`mercenary.sent` fires when a wave starts. `mercenary.hired` fires when a player hires a
mercenary.

`unit.sold` (`player`, `unit`, `type`) fires when your or a teammate's placed fighter is sold or
removed from the grid. The client cannot distinguish an enemy fighter sale from its lane leaving
view, so enemy fighters are excluded. `fighter.died` (`unit`, `placed`, `player`, `wave`) fires
when a wave fighter dies and includes its corresponding placed fighter.

## Examples

Your Element fighters, and your Peewees:

```python
element = world.units(kind="fighter", mine=True, legion="Element")
peewees = world.units(kind="fighter", mine=True, name="Peewee")
```

The fighter carrying your legion spell:

```python
@on("spell.placed")
def placed(ev):
    if ev.player.is_me:
        log.info(f"{ev.spell.name} is on {ev.unit.name}")
```

A warning when your team leaks:

```python
@on("team.leaked")
def leak(ev):
    if ev.team == world.me().team:
        text = f"Leaked {ev.percent:.0f}% on wave {ev.wave}"
        ui.toast(text, header="Leak")
```

Wounded fighters in the current fight:

```python
hurt = world.units(kind="wave_fighter", mine=True,
                   where=lambda u: u.hp < u.max_hp / 2)
```

The next waves and their units:

```python
for w in data.waves()[world.wave:world.wave + 3]:
    log.info(f"{w.number}: {w.name}, {w.count} x {w.unit.name}")
```
