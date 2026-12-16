---
icon: material/earth
---

# Players, units and game data

`proleak.world` reads the match as it stands: players, teams, units, the wave and the phase.
`proleak.data` reads the game's own data tables: unit types, legions, waves, mercenaries,
legion spells, Mastermind playstyles and king upgrades. Both are read-only and work on every
server kind. A plugin changes the game only through [`actions`](modules.md#actions),
as a player can.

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
| `world.me()` | the [`Player`](#players-and-teams) this client controls, or None outside a game |
| `world.player(slot)` | the player in `slot` (1 to 8), or None |
| `world.players()` | every playing player (spectators left out) |
| `world.allies()` | the players of your team, you included |
| `world.enemies()` | the players of the other teams |
| `world.selected()` | the units you have selected |
| `world.teams()` | every [`Team`](#players-and-teams) |
| `world.units(**filters)` | every [`Unit`](#units) matching the [filters](#filters) |
| `world.unit(unit_id)` | the unit with this id now, or None |
| `world.wave` | the current wave number (0 before wave 1) |
| `world.wave_info` | the [`WaveInfo`](#game-data) of the current wave, or None before wave 1 |
| `world.phase` | `"build"`, `"fight"` or `"none"` |
| `world.region(name)` | one of the map's named regions (`"Lane1"`, `"Spawn1"` and the others the map names) with its `centre` and `contains(x, z)`, or None |
| `world.in_game()` | True while a game is on: one you play, watch or replay |

Outside a game the lists are empty and the lookups return None. Like the other game APIs, these work
on the main thread only. Reading many members in one handler is cheap: ProLeak reads what is asked
once per frame. `world.unit(unit_id)` reads that unit alone. `world.me()`, `world.players()`,
`world.teams()`, `world.wave` and `world.phase` read the players and teams without the units. Only
`world.units()` (and what lists units) reads every unit, which in a large fight takes a good part of
a handler's [time budget](writing-plugins.md#time-budgets-and-faults): keep a unit's id and use
`world.unit` when a few units are enough.

## Players and teams

`Player`:

| Member | Meaning |
|---|---|
| `slot`, `name`, `is_me` | slot number, display name, True for the player this client controls |
| `is_ally`, `is_enemy` | whether the player is on your team (you included), or on another team |
| `team`, `teammates` | the player's `Team`, the other players of that team |
| `attacking`, `defending` | the player this one sends mercenaries to, the player sending to this one |
| `gold`, `mythium`, `income`, `workers`, `food`, `food_cap`, `value` | economy now |
| `connected`, `afk` | connection state |
| `legion` | `LegionInfo` of the chosen legion |
| `mastermind` | `MastermindInfo` of the playstyle, or None |
| `spell` | `SpellInfo` of the chosen legion spell, or None |
| `rolls` | `[UnitInfo]` the player can build (Mastermind roll) |
| `king_upgrades` | `{"attack": n, "regen": n, "spell": n}`, the levels bought |
| `lane` | the player's lane as an [`Area`](#units) |
| `units(**filters)` | the units the player owns |
| `fighters(**filters)` | the placed fighters, as `units(kind="fighter", ...)` |
| `workers_units()` | the worker units |
| `mercenaries_sent(wave=None)`, `mercenaries_received(wave=None)` | `[UnitInfo]` for one wave, or for all |
| `leaked(wave=None)` | leaked percent for a wave (the current one by default) |
| `selected()` | the units you have selected, empty for other players (the client never receives their selection) |
| `tab_build()` | the player's fighters as the scoreboard (Tab) shows them, each a `TabFighter` (below) |

A `Player` compares equal to its slot number and converts with `int()`, so
`ev.player == 3` and `world.player(3) == 3` both hold.

`tab_build()` reads the game's own scoreboard grid. For a player of the other team it holds the
fighters their last fight started with, those that fell in it included. The game clears it as a
fight starts and fills it in the first seconds, as the towers turn into fighters. For your own
team it holds the build as it stands. Each `TabFighter` has `unit_type`, `unit_id` (the unit
it was then), the build spot `x` and `z` on the player's lane (in the middle they share, for a
pair building together), and `placed_at` (game time, in milliseconds).

`world.stand_in(fighter)` puts on your client the placed fighter that a fighter of the other
team fought for in the last fight (`fighter` is a `TabFighter` from `tab_build()`, or the
fighter's id). The fog hides the other team's placed fighters through the build phase. A
stand-in is that placed fighter on its build spot, as the server sent its fighter when the fight
began, and the game holds it as one of its units: hovering it, selecting it, its unit panel and
its tooltips work as for a unit of the other team during a fight. Only your computer sees it. It
takes no orders, and your client sends the server nothing that names it. It goes when the next
fight begins, when you call `remove()` on the returned `StandIn`, or when the plugin unloads.
`stand_in` returns None during a fight, in a replay, and when your client already shows that
placed fighter.

`Team` has `id`, `players`, `king` (a `Unit`) and `leaked(wave=None)`, the sum of its players'
leak percent.

A leak percent is the bounty that reached the king as a share of the wave's bounty. Leaked
mercenaries count too, so it can pass 100.

## Units

| Member | Meaning |
|---|---|
| `id`, `type` | game id, unit type id (`peewee_unit_id`) |
| `hidden` | True for a placed fighter while its wave fighter fights |
| `kind` | `fighter`, `wave_fighter`, `worker`, `king`, `mercenary`, `wave` or `other` |
| `info` | the `UnitInfo` of the unit's type |
| `name`, `legion`, `tier`, `role`, `attack_type`, `armor_type`, `evolves_to` | read from `info` |
| `owner` | the owning `Player`, or None |
| `is_mine`, `is_ally`, `is_enemy` | whether its owner is you (`world.me()`), a player of your team (you included) or a player of another team. All three are False for the wave's units and the kings, which no player owns |
| `hp`, `max_hp`, `mana`, `max_mana`, `x`, `z`, `alive` | state now |
| `upgrades` | the unit's upgrade ids |
| `researches` | the game's ids (research ids) of the upgrades that apply to the unit, such as the king upgrades |
| `buffs` | `{buff_type: stacks}` |
| `abilities` | abilities added to the unit, legion spells among them |
| `spell` | the `SpellInfo` of the legion spell placed on this fighter, or None |
| `target`, `targeted_by` | the unit it attacks (or None), the units attacking it |
| `placed`, `wave_fighter` | the placed fighter a wave fighter fights for, and the unit that fights in a wave for a placed fighter, else None |
| `area` | the lane the unit stands in, or None |
| `valid` | False once the unit died or its id went to another unit |

A placed fighter (`kind == "fighter"`) stays on its tile, hidden, during a wave and sends a separate
unit (`kind == "wave_fighter"`) to fight. `unit.wave_fighter` and `unit.placed` link the two. The
placed fighter keeps its handle through the wave, and through an upgrade or a downgrade.

```mermaid
flowchart LR
  B["placed fighter<br/>kind = fighter"] -->|wave starts: hidden = True| W["wave fighter<br/>kind = wave_fighter"]
  W -->|"unit.placed"| B
  B -->|"unit.wave_fighter"| W
  W -->|"dies (fighter.died) or the fight ends"| X([removed])
```

!!! warning "A handle outlives its unit"

    A `Unit` keeps naming the unit it was created for. Once that unit dies, or the game gives
    its id to a new unit, `valid` is False and every other member raises
    `proleak.errors.UnitGone`. Check `unit.valid` before reading a handle kept across frames.

An upgrade or a downgrade keeps the unit: its `type` changes and the handle stays valid. A
`Unit` compares equal to its id and hashes by it, so it works as a dictionary key.

An `Area` has `name`, `owner`, `contains(x, z)` and `units(**filters)`.

## Filters

`world.units`, `Player.units`, `Player.fighters` and `Area.units` take the same keywords, all
optional and combined with "and":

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

To find the units an aura touches, look for its buff: `world.units(buff="<buff type>")`.

## Selecting units

`world.select(*units, add=False)` selects units for you as clicking them does: the selection
rings, the unit panel and the game's selection keys follow. It replaces the selection unless
`add=True`, and returns the units now selected. A unit the game would not let you select (hidden,
dead, or marked unselectable) is left out. With none left, the selection stays as it is.
`world.deselect(*units)` takes units out of the selection, and with none given clears it.

Selecting works on every server: it changes what your computer shows. As for a click, the game
tells its server which unit the panel shows.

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
| `WaveInfo` | `number`, `name`, `unit` (a `UnitInfo`), `count`, `recommended_value` |
| `SpellInfo` | `id`, `name`, `description`, `category`, `targets_fighter` |
| `AbilityInfo` | `id`, `name`, `icon`, `cooldown`, `mana_cost`, `tooltip`, `area` (its radius, or each bounce's reach), `cast_range` |
| `BuffInfo` | `id`, `name`, `icon`, `tooltip`, `negative` |
| `MastermindInfo` | `id`, `name`, `description` |
| `KingUpgradeInfo` | `id`, `research`, `name` |

`unit_class` is `fighter`, `mercenary`, `wave`, `worker`, `king` or `other`. A spell with
`targets_fighter` set goes on one fighter, and the others apply to the player.

The values come from the tables the game ships, so a balance patch changes them without a
ProLeak release. Early in the main menu, before the game has loaded its tables, lookups return
None or empty lists.

## Events with objects

Event fields that name a player, unit, team, legion spell or playstyle arrive as objects:
`ev.player`, `ev.sender` and `ev.target` are `Player`s, `ev.unit`, `ev.placed` and `ev.king` are
`Unit`s, `ev.team` is a `Team`, `ev.spell` is a `SpellInfo` and `ev.mastermind` a
`MastermindInfo`. A received chat message, ping or mercenary names the player who sent it
`sender`. [Game events](api/events.md) gives the type of each such field, and other fields stay
plain values. `ev.info` is the data record of the event's first unit type or wave field (for
`unit.upgraded`, the old type). A unit that has already left the world is still a handle with its `id`, with `valid`
False.

ProLeak raises these events by comparing the world from one frame to the next, after the game
has acted, so they have no pre phase. While a plugin listens to any of them, the comparison runs
every frame on the players, teams and kings. `unit.upgraded`, `unit.downgraded`, `spell.placed`
and `spell.removed` compare the placed fighters too, so while one of them has a listener every
unit is read each frame:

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

`mercenary.sent` fires when a wave starts, and `mercenary.hired` the moment a player hires
one.

`unit.sold` (`player`, `unit`, `type`) fires when a placed fighter of yours or a teammate's
leaves the grid, sold or removed by the game. The client cannot tell an enemy's sale from its
lane going out of view, so enemy fighters are left out. `fighter.died` (`unit`, `placed`,
`player`, `wave`) fires when a wave fighter dies, with the placed fighter it fought for.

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
