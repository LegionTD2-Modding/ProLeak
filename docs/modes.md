---
icon: material/gamepad-variant
---

# Game modes

A game mode is a plugin's own rules for ProLeak's local server. The mode sets who holds each
lane, switches whole systems of the game off, replaces single rules (policies), reacts to what
happens on the server, and drives the game through a server-side `game` object. Everything
it does not change plays as the official game.

Modes run on the [local server](local-games.md) only.

## A first mode

```python
from proleak import modes


@modes.mode(
    "half", title="Half damage", subtitle="Every hit does half its damage."
)
def setup(game):
    """Runs on the server once, before the player joins."""
    game.lanes[1].human()  # (1)!
    game.lanes[2].bot(modes.bots.basic())
    game.lanes[5].idle()
    game.lanes[6].idle()
    game.mercenaries.enabled = False  # (2)!
    game.waves.build_seconds = lambda wave, seconds: 20  # (3)!


@modes.on("unit.damaged", pre=True)  # (4)!
def halve(ev):
    ev.damage *= 0.5


@modes.on("wave.ended")
def bonus(ev):
    for player in ev.game.players:
        player.gold += 10
```

1. Who holds each lane: you, a bot, or nobody. See [Lanes](#lanes).
2. A whole system of the game, switched off. See [Systems](#systems).
3. A policy: one rule replaced by a function. See [Policies](#policies).
4. A server event, raised by the server itself. See [Server events](#server-events).

![A mode's card without an image of its own](../ui/mode-card.svg){ align=right width=150 }

The game's **Solo & Co-op** screen shows each mode as a card after the game's own cards. The card
takes these from `modes.mode`:

| Argument | | The card shows |
|---|---|---|
| `title` | required | its name |
| `subtitle` | required | the line under the name. With many cards on the screen, the card cuts a long one at its foot |
| `image` | | a PNG or JPG of at most 2 MB in the plugin's folder, such as `"art/card.png"`, in the game's 300 by 422 shape. Without one, the card shows the `card` of the plugin's [plugin.yml](writing-plugins.md#pluginyml), else ProLeak's helmet |
| `tooltip` | | a text shown below the subtitle while the pointer is on it, as the game's PvE card |
| `hue` | | the colour of the glow round the card under the pointer, in degrees on the colour wheel (0 red, 120 green, 240 blue), purple (275) by default |
| `info` | with `info_popup` | a link under the card, as the game's Ranked FAQ |
| `info_popup` | with `info` | the text the link opens in a popup: a blank line starts a paragraph, and a paragraph whose lines all start with `- ` is a list |

```python
RULES = "Every wave pays double.\n\n- 15 s build phases\n- No mercenaries"


@modes.mode(
    "tower_rush",
    title="Tower rush",
    subtitle="Twice the gold, half the time.",
    tooltip="Build phases last 15 seconds.",
    hue=20,
    info="Rules",
    info_popup=RULES,
)
def setup(game):
    ...
```

`modes.mode` also takes `map`, `"legiontd2"` (the classic map) or `"legiontd2_2v2"`. Without it,
the mode plays on `local_map` when set, otherwise on the map the lanes call for. The other
arguments are `players` (the players a side the mode is made for), `assets` (the game assets only
the mode uses: see [Game assets](assets.md#registering-the-games-assets)) and `record=True`, which
records the mode's games while the player [records games](replay-your-games.md#recording-your-games).

Past one row of cards (six, with the game's own), the cards shrink into even rows of at most six,
with room under each row for the links. Past two rows, the rows scroll. `modes.play("half")`
starts a mode from the plugin's own code and raises `ModeError` with the reason when the game
cannot start.

## Client scope and server scope

A mode plugin runs code in two places of the same game process:

- **Client scope** is the rest of the plugin: `proleak.on`, `ui`, `camera`, `actions` and the
  others, under the [permissions](plugin-permissions.md) of a local server. It changes what this
  player sees and sends.
- **Server scope** is the code ProLeak calls for the mode: the `setup` given to `modes.mode`,
  the handlers given to `modes.on`, and the policies and timers they set. It changes the game
  itself.

```mermaid
flowchart LR
  subgraph process[The game process]
    subgraph client[Client scope]
      C["proleak.on, ui, camera, actions"]
    end
    subgraph server[Server scope: the local server]
      S["setup, modes.on handlers, policies, timers"]
    end
    C -- "messages, as any client sends" --> S
    S -- "messages, as any server sends" --> C
  end
```

Only the server scope of the mode the server is playing reaches the server. A call from client
scope, from another plugin, or with no mode playing raises `NotAllowedHere`. Server handlers
receive server units and players, never the client's `world` objects.

The two scopes talk in named messages. `modes.tell(name, data)` sends one from client scope to
the server, and `game.tell(slot, name, data)` one from the server to the player in a slot. The
data is anything `json.dumps` writes, and the handler gets it back decoded as `ev.data`.
`modes.heard(name)` decorates the server's handler of one message (`ev.sender` is the player
who sent it), and `modes.told(name)` the client's:

```python
from proleak import modes, ui


@modes.heard("shield")
def shield(ev):
    ev.sender.gold -= ev.data["cost"]
    ev.game.tell(ev.sender.slot, "shielded", {"seconds": 10})


@modes.told("shielded")
def shielded(ev):
    ui.toast(f"Shielded for {ev.data['seconds']} s")
```

`modes.playing(name)` is True while the local server plays the plugin's mode `name`, from its
setup until its game ends. In any later game (another mode's, the plain local game or an
official one) it is False.

## Lanes

In `setup`, `game.lanes[slot]` (slots 1 to 8, the west team's 1 to 4) takes one of:

| Call | The lane |
|---|---|
| `human()` | the human player (slot 1) |
| `bot(modes.bots.basic())` | ProLeak's bot (see below) |
| `idle()` | plays: its waves come and nobody builds. The lane's player never readies, so wave 1 waits for its timer |
| `closed()` | is no lane at all |

A lane left unset in `setup` is closed: `local_teams` seats the plain local game only. Only a
team with a player has a king. The lanes are fixed once the game starts.

A mode where a player builds nothing picks that player's legion as the game starts, with
`player.pick_legion(builder)` (a builder unit type such as `element_builder_unit_id`). The pick
comes as the player's own `-builder` line, shown in their team's chat, and the game's legion
window closes on it.

`player.hire(unit_type)` hires a mercenary for the player at their barracks, free and without
income, as the weekly challenge hires the mercenaries its build received. It goes with the next
wave as the player's own send, down their own lane when they play alone.

ProLeak's basic bot plays the Mastermind with a random playstyle. Each build phase it builds
toward the wave's recommended value, upgrades and buys workers, sends mercenaries for income,
and buys King Regen after a wave that hurt its king. `modes.bots.basic(king_heal=0.2)` makes it
heal only after a wave that took more than a fifth of the king's life (by default, after any
damage).

## Official modes

A mode can also play the game's own modes, set in `setup`: `game.special_mode` takes one classic
special mode and `game.arcade_modes` a list of arcade modes, by the names in
[Local games](local-games.md#special-modes). Both are fixed once the game starts, and a name the
game does not have raises `ValueError`.

`game.challenge` takes a weekly challenge as the game's own JSON (its `towerBuild` as `-save`
writes it, the `leakPercent` to beat, its player's `displayName` and `rating`, and the
`mercenariesReceived`). The player in slot 1 then plays it as the game's Challenge: the towers to
deploy, ten minutes on the challenge's wave, the wave cleared 2 s after any leak, each try scored
against the challenge and the build reset for the next one. The barracks, King upgrades, town and
rerolls are closed, and the HUD greys them out. `-loadbest` shows the best try of the game, and
`-skip` (the **Reset wave** button) ends a try in progress without a score. Scores stay in the
game that made them.

```python
@modes.mode(
    "open_book", title="Open book", subtitle="All seen, Masterminds only."
)
def setup(game):
    game.lanes[1].human()
    game.lanes[5].bot(modes.bots.basic())
    game.arcade_modes = ["all_visible", "mastermind"]
```

## Systems

Each system has a switch, `game.<system>.enabled`, on by default. A switch can change at any
time from server scope.

| System | Switched off |
|---|---|
| `economy` | no income, no bounty, no mythium gathered |
| `building` | placing and upgrading fighters are refused |
| `waves` | no wave comes, and each build phase ends as if its wave were cleared |
| `movement` | units stand where they are |
| `combat` | nobody attacks |
| `mercenaries` | hiring is refused |
| `spells` | no legion spell is offered |
| `notices` | no banners, pings or music |
| `bots` | bots do nothing |
| `gates` | no corridor gate is placed (2v2 map): the waves walk straight to their king |

A switched-off `building` or `mercenaries` system also greys out the build bar or the barracks on
every player's HUD, and the server still refuses the action. A policy decides one action at a time,
so the HUD shows nothing for it.

## Locks

A lock closes one control to one player: the server refuses it and the player's HUD greys it out
with a reason. `player.lock(control, reason)` sets one, `player.unlock(control)` lifts it, and
`player.locks` lists every closed control with its reason, whatever closed it (the mode, a
switched-off system, Embargo, PvE, the weekly challenge). Unlocking lifts only the mode's own lock.

| Control | Closed |
|---|---|
| `mercenaries` | the barracks |
| `king_upgrades` | the King's upgrades |
| `town` | workers and every research |
| `rerolls` | the rerolls |
| `selling` | selling and undoing an upgrade |
| `building` | placing and upgrading fighters (the HUD shows the game's own text) |

```python
@modes.on("wave.started")
def no_refunds(ev):
    for player in ev.game.players:
        player.lock("selling", "No refunds during a wave")


@modes.on("wave.ended")
def refunds(ev):
    for player in ev.game.players:
        player.unlock("selling")
```

The HUD changes at the end of the server tick. When a lock refuses an action, the server tells
the player's HUD every control again, in case it missed one.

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
| waves | `next_wave` | the wave cleared, the next one | the next wave, or 0 to end the game, won by the player |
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

`modes.on(event, pre=False, priority=0, **fields)` subscribes a server handler. `ev.game` is the
game. Pre handlers may change the editable fields or cancel. Field values keep the dispatches
that hold them, as with [`@on`](events-guide.md#only-some-dispatches): `@modes.on("lane.cleared",
lane=1)` runs for lane 1 only.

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
| `unit.attacking` | `unit`, `target`: a unit is about to attack a new target | yes, cancellable |
| `player.income` | `player`, `amount` (editable) | yes |
| `lane.leaked` | `lane`, `wave`, `percent`: once a wave, when the lane's fighters have all fallen | |
| `wave.leaked` | `lane`, `wave`, `unit`, `percent`: once a wave, when the first of the lane's wave walks past the end of the lane, its fighters standing or not | |
| `lane.cleared` | `lane`, `wave`: once a wave, when the lane's fighters killed its last wave unit without a leak | |
| `mode.message` | `message`, `data` (decoded), `sender` (the player who sent it): what the mode's own client-scope code sent with `modes.tell(name, data)`, on the next tick. `modes.heard(name)` handles one message | |
| `gate.opened` | `side`, `reason` (`wave`, `mode` or `broken`) | |
| `gate.damaged` | `side`, `life`: each hit on a gate a mode gave a life, with the life left after it | |
| `unit.order_done` | `unit`, `order` (`move` or `attack`): a move order (`order_move`, `order_route`) reached its last point, or the target of an `order_attack` is gone. A new order, or `controlled = False`, drops the last one without the event | |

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
| `game.player(slot)` | the player in that slot, or None |
| `game.units(owner=, lane=, type=)` | the units alive, filtered |
| `game.unit(id)` | the unit with that id while it lives, else None |
| `game.wave`, `game.tick` | the wave, the server clock in milliseconds |
| `game.random(n)`, `game.random_float()` | the game's own seeded stream |
| `game.after(ms, fn)`, `game.every(ms, fn)`, `game.cancel(timer)` | timers on the server clock. None runs after the game ends |
| `game.start_wave()` | starts the wave in a second, as `-start` does but paying no mythium. Out of a build phase it does nothing |
| `game.end(won=True)` | ends the game at once, won or lost by the players |
| `game.pause()` | pauses the game as its own pause does. The player's pause key or button resumes it. A paused game runs no mode handler or timer |
| `game.speed` | how many seconds of the game pass in a second. Set it (above 0, at most 8) for slow motion or fast forward, over the game's own faster battles, and to None to give the game its own back. A mode's wave 1 keeps its battle speed to the end (the game's own doubles it after 65 s). Timers follow the game's time: `game.speed = 0.25` then `game.after(1000, ...)` waits 4 s |
| `game.spawn(type, owner, x, z)` | a new unit, which stands until ordered and fights what comes in range |
| `game.send(type, lane, x=None, z=None, fight=True)` | a new unit that walks `lane` as its waves do (from its spawn, or from a point on its route), on the side that attacks that lane |
| `game.gate(side)` | a corridor gate, `west` or `east` (see below) |
| `game.tell(slot, name, data)` | tells the mode's client-scope code at the player in that slot, here or at a friend's computer: their plugin gets `mode.told` with `ev.message` and `ev.data` (decoded). `modes.tell` answers back, and the server's `mode.message` has the player who sent it as `ev.sender` |
| `game.king(side)` | the `west` or `east` king as a unit. It `learn`s any of `modes.KING_SPELLS` and `cast`s them, with mana and cooldowns as the auto king, and `spell_ready_in(spell)` gives the wait in ms. A cast turns the king to its target and plays the spell's caster effect. `area` sets the spell's reach in map units. A spell cast on an enemy given a point and no target misses there: its missile flies to the point and hits nothing (Judgment's missile goes to its point's centre too). The king stands where it is, `controlled` or not. A `controlled` king casts Giant Slayer once per attack interval instead of carrying it on each hit |
| `game.king_facing(side, degrees)` | in `setup`: the `west` or `east` king starts facing that way (90 looks up a 2v2 king's corridor, and the map places kings at 270, looking down it). A mode's game keeps both kings, even one whose team has no players, as the game's end screen plays the losing king's death |
| `game.effect(effect, x, z)` | plays one of the map's effects (an id such as `teleport_effect_id`) at a map point, for every player |
| `game.load_build(build)` | loads a saved build (the game's `-save` text, or a weekly challenge winner's `towerBuild`) onto the player's lane |
| `game.monument(slot, flag, unit_type, pedestal="")` | the monument on a lane's flag (1 to 10) in place of the player's card: a unit type, `""` for a bare flag, None to give it back to the cards. The pedestal is `""`, `silver`, `gold`, `platinum` or `ruby` |

A unit has `id`, `type`, `owner`, `lane`, `x`, `z`, `alive`, `life` (settable), `is_fighter` (a
fighter a builder placed), and:

- `controlled = True`: the mode drives it. It stops, leaves its route and attacks only what it
  is ordered to. `controlled = False` gives it back to its AI: it takes its own targets, and a
  wave unit walks its route again from where it stands.
- `ai_choice`: what its own AI would do now, controlled or not: `{"target": unit, "x": ...,
  "z": ...}` with the enemy it would attack and where it stands, or `target` None and the point
  its route leads to. It is None for a dead unit, or one with neither.
- `fights = False`: it takes no target of its own, but still walks its route and follows orders.
  With `controlled`, `spawn` and `send`, a unit can stand still, stand and fight, walk a lane, or
  walk it and fight.
- `sprint(on=True)`: the game's sprint (its buff and speed) on or off.
- `order_move(x, z)`, `order_route(x, z)`, `order_attack(unit)`. `order_move` walks straight, and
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
- `max_life` and `max_mana`. `max_mana` is settable: the unit's mana stays within it, `mana` set
  past it stops there, and a king's attacks fill its mana up to it.
- `enemies_in_range()`: the enemies it can hit from where it stands, nearest first.
- `is_enemy_of(other)`.
- `animate(name)`: plays one of the game's unit animations (`Spell`, `Attack`, `Idle`, `Forward`,
  `Breathe`, `Burrow`, `Unburrow`), as a cast or a swing plays it.
- `steer(x, z, velocity_x, velocity_z)`, `speed`: a controlled unit its player walks on their own
  computer stands where that computer has it. The server refuses a step farther than the unit's
  `speed` allows since the last one, or into a wall, and shows the unit back where it was.

## Regions

`game.region(name)` gives a named rectangle of the map (`left`, `bottom`, `right`, `top`,
`centre`, `contains(x, z)`), or None: `Spawn1` to `Spawn8`, `Lane1` to `Lane8`, `LKing` and `RKing`
(the kings' areas) and, on the 2v2 map, `LCorridorVisibility` and `RCorridorVisibility` (a king's
area with its corridor up to the gate).

## Corridor gates

On the 2v2 map each side's wave waits behind a gate at the bottom of its corridor. By default
the gate opens once the wave is through the corridor top, and closes again when the next wave
has come. A mode changes this with the `gates` system and its policies, or drives a gate
directly:

- `gate.x`, `gate.z`: where it stands.
- `gate.is_open`, `gate.open()`, `gate.close()`.
- `gate.life = 500` on a closed gate: the gate becomes a target of the wave waiting behind it
  (armoured, without an attack) and opens when its life is gone. A gate with a life ignores the
  default opening, but the `opens` policy and `gate.open()` still open it.

```python
@modes.on("wave.started")
def sturdy_gates(ev):
    for side in ("west", "east"):
        ev.game.gate(side).life = 400
```

## Randomness and time

!!! tip "Use the game's clock and dice"

    Use `game.random`, `game.after`, `game.every` and `game.tick` in a mode rather than
    Python's `random` and `time` modules. They follow the game's own seed and clock, so the same
    game played again from its commands gives the same result. A recording replays exactly
    whatever the mode does.

## Chat commands

The server answers the game's chat commands: a line that starts with `-`, in any case, such as
`-gold 500`. The cheats among them work only while the game's debug mode is on, and the mode
decides when that is with `game.commands.cheats`:

| Value | Debug mode |
|---|---|
| `"off"` (the default) | never: `-debug` is refused, and each cheat tells its player that debug mode is off |
| `"debug"` | once a player types `-debug`, for the rest of the game, as in an official custom game |
| `"on"` | from the start |

`game.commands.allow(fn)` decides who may cheat and type `-debug`: `fn` gets each `Player` and
returns True or False. `game.commands.disable(name)` switches a command off (typed, it does
nothing, as an unknown command) and `enable(name)` brings it back. A game without a mode has its
cheats on in a sandbox and off otherwise. The game's Codex leaves out `-ratings`, `-next`, `-info`
and the type and wave kind commands. The server answers them all the same.

| Command | Cheat | What it does |
|---|---|---|
| `-debug` | | turns debug mode on, when the mode lets the player |
| `-ready` | | votes to start wave 1 early |
| `-ff` | | votes to forfeit |
| `-abandon` | | leaves the game, lost |
| `-keep 1 2 3 4 5 6` | | keeps those of a Mastermind roll |
| `-kills`, `-dps`, `-lifetime` | | in the build phase, shows over each fighter its kills this game, its damage per second in the last fight, or how long it lasted, at most once every 8 s |
| `-loadbest` | | in a weekly challenge, shows the best try of the game |
| `-skip` | | in a weekly challenge, once the wave is in progress, clears it without a score |
| `-save`, `-saveplayer X` | | copies the player's build (or player X's, an opponent's only out of the build phase) to the clipboard: towers with their stacks, rolls, legion spell, champion, gold, mythium and wave |
| `-load`, `-reload` | while debug mode is on | in the build phase, replaces the player's fighters with the build on the clipboard (or the last one copied), its stacks, rolls, wave, gold, mythium, legion spell and champion |
| `-ratings` | | answers that the command is disabled, as the game always does |
| `-next`, `-info X` | | shows the next wave, or wave X: its units with their life, types and gold, its total gold and its recommended value |
| `-pierce` (or `-piercing`), `-impact`, `-magic`, `-pure` | | shows what the attack type does to each defense, and the waves that attack with it |
| `-immaterial`, `-swift`, `-natural`, `-arcane`, `-fortified` | | shows what each attack type does to the defense, and the waves that defend with it |
| `-ranged`, `-air` (or `-flying`), `-boss`, `-miniboss` | | lists the waves of that kind |
| `-builder X` | yes, once a legion is picked | picks legion X |
| `-greedisgood` | yes | +10000 gold and mythium, supply cap at the sandbox's |
| `-gold X`, `-mythium X`, `-income X` | yes | sets the player's gold, mythium or income to X |
| `-goldall X`, `-mythiumall X` | yes | sets every player's gold or mythium to X |
| `-supply X` | yes | sets the supply cap to X, at most the sandbox's |
| `-workers X` | yes | sets the player's workers to X |
| `-nodouble` | yes | switches double workers on or off (each town trains a double worker once wave 15 is cleared) |
| `-wave X` | yes | sets the wave to X |
| `-start` | yes | starts the wave in a second. Past wave 1, with less than the build time left, each player first gets the mythium their workers would have gathered in the time skipped |
| `-clear` | yes | clears the wave, once it has finished spawning |
| `-clearwest`, `-cleareast` | yes | clears one side's wave at any time: its fighters warp to their catch area and its gate opens |
| `-win`, `-lose` | yes | sends thirty Dire Toads at the east king or the west one |
| `-heal` | yes | fills both kings' life and mana |
| `-healwest`, `-healeast` | yes | fills one king's life |
| `-autoheal` | yes | switches on or off a king about to die being healed whole |
| `-smite X` | yes | sets the selected unit's life to X percent (0 kills it, paying nothing) |
| `-powerup` | yes | offers every legion spell at any time, and the player may pick again |
| `-maphack` | yes | shows the whole map for the rest of the game |
| `-mana X` | yes | sets the selected unit's mana to X percent |
| `-lockwave` | yes | the wave comes again with the same sends and resources until typed again |
| `-sethp X`, `-setdamage X` | yes | sets the selected unit's max life and life, or its base damage, to X |
| `-setaspd X` | yes | sets the selected unit's attack rate multiplier to X |
| `-stacks X` | yes | sets the selected fighter's stacks to X: a Hydra's, Sakura's or Nekomata's buff stacks, a Kingpin's mana, a Mud Man's or Golem's harden (1 active, -1 recovering) |
| `-playback X` | yes | sets the game's speed to X (0 stands it still, at most 100). A battle still speeds up in steps to its own rate, and from then on build phases keep the speed they find |
| `-blitz` | yes | turns Blitz on from the next wave's start or end (wave 1 included) |
| `-eg` | yes | offers the Extra Gold choice again |
| `-bigbattle` | yes | each player builds the same 36 fighters on their lane, with 99999 gold |
| `-mob` | yes | twenty crabs of the west waves appear at random by the player's king |
| `-disablecoop X` | yes | ends coop mode (a game with one side empty) for the rest of the game, whatever X |

## Budgets and faults

Each handler, policy and timer has the plugin's handler budget (50 ms by default, set by
`plugin_handler_ms` or the plugin's own `budgets` entry in [settings](settings.md)), and all of a
mode's server code in one server tick shares that same budget. A tick past it logs a warning naming
the code that ran last. The third such tick within 10 s of game time is a fault, and so is a single
tick past 1 s.

!!! danger "A fault ends the game"

    A mode that raises, runs past its handler budget, runs past the tick budget as above, or loses
    its plugin (turned off or reloaded) stops: the game ends at once with the reason across the
    screen and in the log.
