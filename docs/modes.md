# Game modes

A game mode is a plugin's own rules for ProLeak's local server. The mode sets who holds each
lane, switches whole systems of the game off, replaces single rules (policies), reacts to what
happens on the server, and drives the game through a server-side `game` object. Everything
it does not change plays as the official game.

Modes run on the [local server](local-games.md) only, which for now needs developer mode
(`dev: true` in [Settings](settings.md#developer-mode)).

## A first mode

```python
from proleak import modes

@modes.mode("half", title="Half damage", description="Every hit does half its damage.")
def setup(game):
    """Runs on the server once, before the player joins."""
    game.lanes[1].human()
    game.lanes[2].bot(modes.bots.basic())
    game.lanes[5].idle()
    game.lanes[6].idle()
    game.mercenaries.enabled = False
    game.waves.build_seconds = lambda wave, seconds: 20

@modes.on("unit.damaged", pre=True)
def halve(ev):
    ev.damage *= 0.5

@modes.on("wave.ended")
def bonus(ev):
    for player in ev.game.players:
        player.gold += 10
```

The **More game modes** screen of the main menu shows each mode as a card with its `title`,
`description` and `image` (`modes.mode(..., image="art/card.png")`, a PNG or JPG of at most
2 MB in the plugin's folder).
`modes.play("half")` starts it from the plugin's own code; it raises `ModeError` with the
reason when the game cannot start.

## Client scope and server scope

A mode plugin runs code in two places of the same game process:

- **Client scope** is the rest of the plugin: `proleak.on`, `ui`, `camera`, `actions` and the
  others, under the [permissions](plugin-permissions.md) of a local server. It changes what this
  player sees and sends.
- **Server scope** is the code ProLeak calls for the mode: the `setup` given to `modes.mode`,
  the handlers given to `modes.on`, and the policies and timers they set. It changes the game
  itself.

Only the server scope of the mode the server is playing reaches the server. A call from client
scope, from another plugin, or with no mode playing raises `NotAllowedHere`. Server handlers
receive server units and players, never the client's `world` objects.

## Lanes

In `setup`, `game.lanes[slot]` (slots 1 to 8; 1 to 4 are the west team) takes one of:

| Call | The lane |
|---|---|
| `human()` | the player at this computer (slot 1) |
| `bot(modes.bots.basic())` | ProLeak's bot (see below) |
| `idle()` | plays: its waves come and nobody builds. The lane's player never readies, so wave 1 waits for its timer |
| `closed()` | is no lane at all |

A lane `setup` leaves unset is closed: `local_teams` seats the plain local game only. A team with
nobody on it has no king. The lanes are fixed once the game starts.

ProLeak's basic bot plays the Mastermind with a random playstyle. Each build phase it builds
toward the wave's recommended value, upgrades and buys workers, sends mercenaries for income,
and buys King Regen after a wave that hurt its king. `modes.bots.basic(king_heal=0.2)` makes it
heal only after a wave that took more than a fifth of the king's life (by default, after any
damage).

## Systems

Each system has a switch, `game.<system>.enabled`, on by default. A switch can change at any
time from server scope.

| System | Switched off |
|---|---|
| `economy` | no income, no bounty, no mythium gathered |
| `building` | placing and upgrading fighters are refused |
| `waves` | no wave comes; each build phase ends as if its wave were cleared |
| `movement` | units stand where they are |
| `combat` | nobody attacks |
| `mercenaries` | hiring is refused |
| `spells` | no legion spell is offered |
| `notices` | no banners, pings or music |
| `bots` | bots do nothing |
| `gates` | no corridor gate is placed (2v2 map): the waves walk straight to their king |

## Policies

A policy is one decision of the server, replaced by a function: `game.combat.damage = fn`. A policy
that returns `None` lets the server decide as the official game does, so it can change only the
cases it cares about. Setting a policy to `None` restores the official rule. Units are server units,
players `Player`.

| System | Policy | Arguments | Answer |
|---|---|---|---|
| economy | `income` | player, the income it would pay | the gold paid when a wave is cleared |
| economy | `bounty` | dead unit, killer, the bounty | the gold the kill pays |
| economy | `mythium_rate` | player, its gather rate | the workers' rate (1 is the game's) |
| building | `can_build` | player, unit type, x, z | whether it may be placed there (`True` lifts the lane and grid rules) |
| building | `cost` | player, unit type, its gold cost | what placing it costs |
| waves | `units` | wave, lane | the unit types that come down the lane, in order |
| waves | `build_seconds` | wave, its build seconds | the build phase before it |
| waves | `next_wave` | the wave cleared, the next one | the next wave; 0 ends the game, won by the player |
| movement | `route` | unit | the points it walks instead of its lane's route |
| movement | `warps` | lane | whether a lane that cleared its wave warps its fighters to the catch area (False: they stay where they stand) |
| combat | `damage` | attacker, target, the damage | the damage dealt |
| combat | `target` | unit, the units it could attack | the one it attacks |
| mercenaries | `stock` | player, mercenary type, its stock | how many can be hired now |
| mercenaries | `delivery` | player, the lane it would go to | the lane a mercenary goes to |
| spells | `offer` | player, the legion spells offered | the ones offered instead |
| gates | `holds` | unit | whether a gate waits for it and sends it on when it opens (default: every wave unit the mode neither controls nor routes) |
| gates | `opens` | side (`west`, `east`), the units the gate waits for | whether it opens now (default: once they are all through the corridor top) |

A wave number or lane a policy names that the game does not have stops the mode.

## Server events

`modes.on(event, pre=False, priority=0)` subscribes a server handler. `ev.game` is the game.
Pre handlers may change the editable fields or cancel.

| Event | Fields | Pre |
|---|---|---|
| `game.started` | | |
| `game.ended` | `won_side` (`west`, `east`), `reason` | |
| `game.tick` | `tick`, the server clock in milliseconds | |
| `wave.started` | `wave` | |
| `wave.ended` | `wave` | |
| `unit.spawned` | `unit`, `type`, `owner`, `lane` | |
| `unit.died` | `unit`, `killer` | |
| `unit.damaged` | `unit`, `source`, `damage` (editable) | yes, cancellable |
| `unit.attacking` | `unit`, `target`; raised as a unit is about to attack a new target | yes, cancellable |
| `player.income` | `player`, `amount` (editable) | yes |
| `lane.leaked` | `lane`, `wave`, `percent`; once a wave, when the lane's fighters have all fallen | |
| `wave.leaked` | `lane`, `wave`, `unit`, `percent`; once a wave, when the first of the lane's wave walks past the end of the lane, its fighters standing or not | |
| `lane.cleared` | `lane`, `wave`; once a wave, when the lane's fighters killed its last wave unit without a leak | |
| `mode.message` | `message`, `data` (JSON text), `slot`; what the mode's own client-scope code sent with `modes.tell(name, data)`, on the next tick | |
| `gate.opened` | `side`, `reason` (`wave`, `mode` or `broken`) | |

`game.tick` and `unit.damaged` are raised only while a handler is subscribed.

A cancelled `unit.attacking` holds that swing only. The unit keeps the target, so the event is
raised again on the next server tick (every 100 ms) for as long as the target stays the unit's
best. To keep a unit off a target, call `unit.ignore(target)`: the unit then picks another
target, and the event is not raised for that pair while the ignore holds. The
[`target`](#policies) policy chooses among every candidate instead.

## The game

| Member | |
|---|---|
| `game.lanes[slot]` | the lanes, set in `setup` |
| `game.players` | each lane's player: `slot`, `gold`, `mythium`, `income`, `workers` (settable, shown at once), `value` |
| `game.units(owner=, lane=, type=)` | the units alive, filtered |
| `game.unit(id)` | one unit |
| `game.wave`, `game.tick` | the wave, the server clock in milliseconds |
| `game.random(n)`, `game.random_float()` | the game's own seeded stream |
| `game.after(ms, fn)`, `game.every(ms, fn)`, `game.cancel(timer)` | timers on the server clock; none runs after the game ends |
| `game.start_wave()` | ends the build phase now, as `-start` does; nothing out of a build phase |
| `game.end(won=True)` | ends the game at once, won or lost by the players |
| `game.pause()` | pauses the game as its own pause does; the player's pause key or button resumes it, and a paused game runs no mode handler or timer |
| `game.speed` | how many seconds of the game pass in a second; set it (above 0, at most 8) for slow motion or fast forward, over the game's own faster battles, and to None to give the game its own back. A mode's wave 1 keeps its battle speed to the end (the game's own doubles it after 65 s). Timers follow the game's time: `game.speed = 0.25` then `game.after(1000, ...)` waits 4 s |
| `game.spawn(type, owner, x, z)` | a new unit, which stands until ordered and fights what comes in range |
| `game.send(type, lane, x=None, z=None, fight=True)` | a new unit that walks `lane` as its waves do (from its spawn, or from a point on its route), on the side that attacks that lane |
| `game.gate(side)` | a corridor gate, `west` or `east` (see below) |
| `game.tell(slot, name, data)` | tells the mode's client-scope code at the player in that slot, here or at a friend's computer: their plugin gets `mode.told` with `ev.message` and `ev.data`; `modes.tell` answers back, and the server's `mode.message` has the sender's `ev.slot` |
| `game.king(side)` | the `west` or `east` king as a unit: it `learn`s any of `modes.KING_SPELLS`, `cast`s them (mana and cooldowns as the auto king; `spell_ready_in(spell)` gives the wait in ms; a cast turns the king to its target and plays the spell's caster effect; `area` sets the spell's reach in map units; a spell cast on an enemy given a point and no target misses there: its missile flies to the point and nothing is hit; Judgment's missile goes to its point's centre too), and stands where it is, `controlled` or not; a `controlled` king casts Giant Slayer instead of carrying it on each hit, once per attack interval |
| `game.king_facing(side, degrees)` | in `setup`: the `west` or `east` king starts facing that way (90 looks up a 2v2 king's corridor; the map places kings at 270, looking down it). A mode's game keeps both kings, even one whose team has no players, as the game's end screen plays the losing king's death |
| `game.effect(effect, x, z)` | plays one of the map's effects (an id such as `teleport_effect_id`) at a map point, for every player |
| `game.load_build(build)` | loads a saved build (the game's `-save` text, or a weekly challenge winner's `towerBuild`) onto the player's lane |
| `game.monument(slot, flag, unit_type, pedestal="")` | the monument on a lane's flag (1 to 10) in place of the player's card: a unit type, `""` for a bare flag, None to give it back to the cards; pedestal `""`, `silver`, `gold`, `platinum` or `ruby` |

A unit has `id`, `type`, `owner`, `lane`, `x`, `z`, `alive`, `life` (settable), `is_fighter` (a
fighter a builder placed), and:

- `controlled = True`: the mode drives it; it stops, leaves its route and attacks only what it
  is ordered to. `controlled = False` gives it back to its AI: it takes its own targets, and a
  wave unit walks its route again from where it stands.
- `ai_choice`: what its own AI would do now, controlled or not: `{"target": unit, "x": ...,
  "z": ...}` with the enemy it would attack and where it stands, or `target` None and the point
  its route leads to. None for a dead unit, or one with neither.
- `fights = False`: it takes no target of its own, but still walks its route and follows orders.
  With `controlled`, `spawn` and `send`, a unit can stand still, stand and fight, walk a lane, or
  walk it and fight.
- `sprint(on=True)`: the game's sprint (its buff and speed) on or off.
- `order_move(x, z)`, `order_route(x, z)`, `order_attack(unit)`. `order_move` walks straight;
  `order_route` walks the way the waves of the unit's lane go (out at the lane's end, never through
  a wall). An attack order lifts an ignore on that unit.
- `ignore(unit)`, `unignore(unit)`: it never takes `unit` as its own target, and drops it at once
  if it is attacking it. The ignore holds for that unit only: a later unit given the same id is
  not ignored.
- `kill()`: it dies at once and nobody earns its bounty.
- `face(x, z)`: it turns to face the map point, as it turns to a target.
- `teleport(x, z)`: it stands at the map point at once and goes on from there.
- `add_buff(buff, seconds)`: one stack of a buff of the map for that long, as an ability gives it
  (`stunned_buff_id` stuns).
- `max_life`; `max_mana` (settable: its mana stays within it, and `mana` set past it stops
  there; a king's attacks fill its mana up to it); `enemies_in_range()`, the enemies it can hit
  from where it stands, nearest first; `is_enemy_of(other)`.
- `animate(name)`: plays one of the game's unit animations (`Spell`, `Attack`, `Idle`, `Forward`,
  `Breathe`, `Burrow`, `Unburrow`), as a cast or a swing plays it.
- `steer(x, z, velocity_x, velocity_z)`, `speed`: a controlled unit its player walks on their own
  computer stands where that computer has it. The server refuses a step farther than the unit's
  `speed` allows since the last one, or into a wall, and shows the unit back where it was.

## Corridor gates

On the 2v2 map each side's wave waits behind a gate at the bottom of its corridor; by default
the gate opens once the wave is through the corridor top, and closes again when the next wave
has come. A mode changes this with the `gates` system and its policies, or drives a gate
directly:

- `gate.x`, `gate.z`: where it stands.
- `gate.is_open`, `gate.open()`, `gate.close()`.
- `gate.life = 500` on a closed gate: the gate becomes a target of the wave waiting behind it
  (armoured, without an attack) and opens when its life is gone. A gate with a life ignores the
  default opening; the `opens` policy and `gate.open()` still open it.

```python
@modes.on("wave.started")
def sturdy_gates(ev):
    for side in ("west", "east"):
        ev.game.gate(side).life = 400
```

## Randomness and time

Use `game.random`, `game.after`, `game.every` and `game.tick` in a mode rather than
Python's `random` and `time` modules. They follow the game's own seed and clock, so the same
game played again from its commands gives the same result. A recording replays exactly
whatever the mode does.

## Budgets and faults

A mode that raises, runs past its handler budget, runs past the tick budget as above, or loses
its plugin (turned off or reloaded) stops: the game ends at once with the reason across the
screen and in the log.
