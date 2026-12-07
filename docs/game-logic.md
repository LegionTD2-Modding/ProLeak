---
icon: material/function-variant
---

# Game logic

How Legion TD 2 computes the numbers it shows or pays and the choices it makes for players, as of
game version <!-- game-table game -->. The power score and the MVP score come from `MvpScore` in
`Natives.dll`; the other rules come from the map's rules in `server_triggers.dll` and the map's data
files. ProLeak's [local server](local-games.md) plays each of them as described here. The leak
shares, the hourglass weights, the bosses' fixed bounty, the powerful mercenaries and the Mastermind
draw's tables are read from that version's files.

## Power score

<!-- game-sources client: MvpScore -->
The power score drives the scoreboard's stack rank, the shutdown bounty and the team gold split.
The game takes it at the start of a wave and again as its rewards are given.

```python
PowerScore = (
    NetWorth + PowerScoreValueOffset
    - IncomeGainedThisWave
    + 1.25 * (Mythium + MythiumSentForNextWave)
    + IncomeMultiplier
    + ExtraPowerScore
    + ExtraPowerScoreFromMastermind
    + ExtraPowerScoreFromFighters
    + ExtraPowerScoreOnWave[Wave]
    + (25 if Wave == 1 else 0)
    + (0.08 * Gold if Wave == 2 else 0)
    + PlaystyleBias
    + ClassicIncomeBias
)
```

- `NetWorth` is the value of the player's fighters, plus gold in hand, gold spent on workers and
  `ExtraNetWorth`.
- `IncomeGainedThisWave` is the income now, less the income the player had as the last wave
  spawned. It is 0 on wave 1 and during sudden death.
- `MythiumSentForNextWave` is the mythium already sent to the next wave (on wave 21, the
  mythium sent during wave 21's battle phase).
- `IncomeMultiplier` weighs the income held as the last wave spawned by the waves left to earn
  it, scaled down for smaller games:

  ```python
  IncomeMultiplier = IncomeAtLastSpawn * (
      3.49 + 0.8 * (1 - math.exp(0.08 * (Wave + 1)))
  ) / Scale
  ```

  | Game | `Scale` |
  |---|---|
  | One against one | 1.1025 |
  | Four against four, all eight seats playing | 1 |
  | Any other (a 2v2, an uneven game) | 1.05 |

- `PlaystyleBias` covers the Mastermind playstyles whose income changes at wave 10. It follows
  `BiasWave`, the wave number plus one while the wave's rewards are being given: linear from
  `BiasWave` 2 to `BiasWave` 11, and held at both ends.

  | Playstyle | At `BiasWave` 2 | At `BiasWave` 11 |
  |---|---|---|
  | Castle | +11 | +108 |
  | Cartel | -10 | -96 |
  | Champion | -3 | -34 |

- `ClassicIncomeBias` takes off the matchmaking income bonus, only while `IncomeMultiplier` is
  above 0. `SpecialModeWaves` is 2 in classic special mode 9 and 0 otherwise:

  ```python
  ClassicIncomeBias = -MatchmakingIncomeBonus * (
      3.49 + 0.403 * (1 - math.exp(0.108 * (Wave + 1)))
      + (Wave - SpecialModeWaves)
  )
  ```

The factor that weighs `IncomeAtLastSpawn` in `IncomeMultiplier`, by wave (orange one against
one, blue four against four, green any other):

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321, #3b8fd9, #3fae5a", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    x-axis "Wave" [1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21]
    y-axis "Factor" -0.5 --> 3.5
    line [3.04, 2.89, 2.72, 2.52, 2.28, 2.00, 1.67, 1.28, 0.83, 0.30, -0.33]
    line [3.35, 3.19, 3.00, 2.77, 2.51, 2.20, 1.84, 1.41, 0.91, 0.33, -0.36]
    line [3.19, 3.04, 2.85, 2.64, 2.39, 2.10, 1.75, 1.35, 0.87, 0.31, -0.34]
```

## Shutdown bounty

<!-- game-sources rules: Shutdowns, Equalizer; client: MvpScore -->
When a player's lane leaks, the other team is paid that player's shutdown bounty, at most once
per player per wave. A player has a bounty only when their team is ahead. A coop game (see
[Recommended value](#recommended-value)) pays none.

A player's bounty on a wave, from the power scores of that wave:

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
flowchart TD
    A[Power scores of the wave] --> B[Average of each team]
    B --> C{Higher<br/>average}
    C -- ahead --> D["Pot:<br/>abs(AverageLeft - AverageRight)<br/>/ 5.75 * Players"]
    C -- behind --> X[No bounty]
    D --> E["Weight:<br/>max(0, PowerScore - AverageBehind)"]
    E --> F["Pot times the share<br/>of the weights,<br/>down to 25"]
```

1. Average the power scores of the playing players of each team (seats 1 to 4, 5 to 8). The
   team whose average is higher (left on a tie) is ahead; the other team's players have no
   bounty. When a team has nobody playing, in co-op games and on wave 1, nobody has a bounty.
2. The ahead team's pot is `abs(AverageLeft - AverageRight) / 5.75` times its number of playing
   players.
3. Each player of the ahead team weighs `max(0, PowerScore - AverageBehind)`, where
   `AverageBehind` is the other team's average. If the weights add up to 0, nobody has a bounty.
4. The player gets the pot times their share of the weights, rounded down to a multiple of 25:

   ```python
   Bounty = 25 * math.floor(Pot * Weight[Player] / sum(Weights) / 25)
   ```

Paying it, each player of the other team receives

```python
GoldReceived = round(
    Bounty * ReceivingTeamSize * TeamGoldMultiplier(Receiver)
)
```

The team gold multiplier splits team gold by power score. It is taken again each time a wave
finishes spawning (0.25 until the first one). On the classic map a team of 3 takes 0.33 each, a
team of 2 takes 0.5 each and a player alone takes 1. A team of 4 uses

```python
LowestShare = min(1, max(0.1, LowestPowerScore / TeamPowerScoreSum))
```

| Player | Classic map | 2v2 map |
|---|---|---|
| Richest | `5 / 3 * LowestShare - 1 / 6` | `5 * LowestShare - 2` |
| Poorest | `1.5 - 5 * LowestShare` | `3 - 5 * LowestShare` |
| Others | `5 / 3 * LowestShare - 1 / 6` | 1 |

On the classic map the richest and poorest shares meet at 0.25 as the team evens out (orange
richest, blue poorest):

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321, #3b8fd9", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    x-axis "LowestShare" [0.10, 0.13, 0.16, 0.19, 0.22, 0.25]
    y-axis "Share" 0 --> 1
    line [0.00, 0.05, 0.10, 0.15, 0.20, 0.25]
    line [1.00, 0.85, 0.70, 0.55, 0.40, 0.25]
```

On the 2v2 map, `LowestShare` is held at 0.4 or more instead of 0.1, and a player alone takes 1.
Where two players tie, the first one checked takes the richest or poorest share.

The attacker of the player shut down earns a shutdown factor of `TotalGoldPaid / 1.1 ** (Wave - 1)`,
where `TotalGoldPaid` is the gold the other team received. The MVP score uses the sum of these
factors without the last wave's.

## Leak gold

<!-- game-sources rules: EnemyLeaks, EnemyDeath, Equalizer, UpdateGoldBountyRemaining, Globals -->
When a lane leaks, each of its wave units still alive pays out in its own way as it dies. The
wave's row in the map data sets the shares:

<!-- game-table leak_shares -->

The fields are `goldbountyleakleakerpercent`, `leakpercent1v1`, `goldbountyleakkillpercent`
and `goldbountyleakhgpercent`, and every wave has its own values; the table shows some. A
leaked unit killed by its own lane's player pays none of these: that player gets the unit's whole
`goldbounty`, and the kill counts as no catch.

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    title "Hourglass share by wave"
<!-- game-table leak_hourglass_chart -->
```

Where the bounty of a leaked unit goes as it dies:

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
flowchart TD
    U["Leaked unit dies"] --> H["Other team:<br/>round(Bounty * HourglassShare)"]
    U --> L["Leaker:<br/>round(Bounty * LeakerShare)"]
    U --> K{Killed by}
    K -- a unit --> KU["Killer:<br/>Bounty * CatchShare"]
    K -- a king --> KK["King's team:<br/>round(0.10 * Bounty)"]
```

As a leaked unit dies with its `Bounty`:

1. The other team shares the hourglass gold, `round(Bounty * HourglassShare)` (half of that one
    against one). Each of its players takes the gold times their team gold multiplier (see [Shutdown
    bounty](#shutdown-bounty)) times a weight, rounded. The leaker's attacker takes at least 1.

    <!-- game-table hourglass_weights -->

2. The leaker gets `round(Bounty * LeakerShare)` back. A player whose worker score is below the
    game's average gets more:

    ```python
    if WorkerRatio < 1:
        LeakerShare = min(1, LeakerShare + 2.5 * (1 - WorkerRatio))
    ```

    `WorkerRatio` is the player's worker score over the average of every player's. The worker score
    is the power score, plus 50 for each worker, plus `ExtraNetWorth`, taken with the power scores.

3. The unit's killer earns its bounty times the catch share. When a king kills it,
    `round(0.10 * Bounty)` goes to the king's team instead: each player takes it times their team
    gold multiplier and the "Others" weight above, and the leaker's share back is added to the
    leaker's part.

Waves 10 and 20 hold a boss with a fixed part of its bounty, `BossFixedBounty`
(`goldbountybossconstfactor`: <!-- game-table boss_fixed_bounties -->). The hourglass gold and the
share back use, in place of `Bounty`:

```python
BossBounty = BossFixedBounty + LifeLeftShare * (Bounty - BossFixedBounty)
```

`LifeLeftShare` is the boss's share of life left as it leaked.

## Target choice

<!-- game-sources rules: FindAnotherTarget; client: NearbyTargets, UnitProperties -->
A unit looks for a target every 0.5 seconds among the enemies within 1.2 times its radius plus
its acquisition range, and keeps its target in between. Each candidate gets a score, and the
lowest wins. A [game mode](modes.md#policies) can replace the choice.

A king (or any other building) scores a target by the hits it needs to kill it:

```python
HitsToKill = math.ceil(Life / Attack)
Score = (100 * HitsToKill + 100 * Life / MaxLife) / Threat
if not InRange:
    Score += 1000 + Distance ** 2
```

`Attack` holds the king's upgrades. With Giant Slayer each hit counts
`Attack + 0.24 * LifeLeft`. `Threat` is the target's `effectivethreat`; a merged
mercenary of Giga Mercs counts once for each mercenary it stands for.

Any other unit adds these terms:

| Term | Value |
|---|---|
| Dead target | 100000 |
| Out of range | `10000 + 10 * Distance` |
| Health | 10000 for a target out of range or unhurt (a target the game treats as injured counts as missing 0.01 life). Otherwise, for a wave unit or a mercenary, `10000 - 2 * MissingLife / TypeLife`; for a fighter, `9000 - 5000 * MissingLife / TypeLife`. |
| Distance to the cave | Wave units and mercenaries only, for a target in range: how far the target's fighter (or the fighter that summoned it) stands from the top of its lane, up to 20. A Great Boar or Red Eyes counts 14 further, a Sea Serpent or Deepcoiler 6.5 nearer. |
| Back of the send | For a mercenary target in range whose `spawnbias` is 0.75 or more: 5 up to wave 3, falling to 0 at wave 8. |
| Tie break | For a target in range: `0.01 * Distance` when the two units touch (less than 1.05 apart beyond both radii), otherwise `10 * Distance`. A Sea Serpent or Deepcoiler target counts at least 60. |

`MissingLife` is the type's base life (`TypeLife`) less the target's life now. A fighter therefore
goes for the most hurt enemy in range. A wave unit weighs a fighter's distance to the top of the
lane (up to 20) against ten times its own distance to that fighter.

## Purchase queues

<!-- game-sources rules: HireMercenary, KingUpgrades, TrainWorkerRateBased; client: TrainingQueue -->
A shift-click, or a click without enough mythium or gold, queues a mercenary, a worker or a
king upgrade. The server tries the queues when the resources change, at these moments only:

- Mercenaries: in the build phase, when mythium rises past a multiple of 20. The dearest type
  goes first, and the queue stops at the first one it cannot pay for.
- King upgrades: in the build phase, when mythium changes and is 20 or more. The dearest goes
  first, as many as mythium pays for.
- Workers: when gold crosses a multiple of 50, either way. One of each queued kind is trained,
  the dearest first, as gold allows.

A mythium gain that ends between 410 and 3000 (both left out) tries neither mercenaries nor
king upgrades. As the wave spawns, the mercenary queue sends what mythium pays for (the dearest
first, passing over any it cannot pay for), the king upgrades are tried once more, and both
queues empty. The worker queue stays from one wave to the next.

## Recommended value

<!-- game-sources rules: UpdateRecommendedValues, BotRecommendedValue -->
After each wave's rewards, and at the end of each sudden death wave, the server sets each
player's extra recommended value. The HUD adds it to the next wave's own recommended value. It
is what the player's attacker can send next:

```python
ExtraRecommendedValue = (
    1.5 * (
        AttackerMythium
        + BuildSeconds * GatherRate * 0.1 * AttackerWorkers
    )
    + 0.1 * AttackerGold
)
```

- `AttackerMythium` is the attacker's mythium plus the mythium they already sent for the next
  wave (in sudden death also their waiting mercenaries). A player without an attacker uses the
  other team's average, and a player alone their own.
- `BuildSeconds` is the next wave's build time. `GatherRate` is the attacker's mythium gather
  rate (1 by default).
- Around waves 11 to 13 the legion spells' extra values are added, and from wave 20 the growth
  of sudden death, `round(RecommendedValue * (1.1 ** SuddenDeathSteps - 1))`. `RecommendedValue`
  is the wave's own; `SuddenDeathSteps` is the number of sudden deaths on the 2v2 map, or twice
  that plus 2 on the classic map.
- After wave 10 a bot's extra is at most `25 * Wave`.

The result is rounded to tens. Allies see the new values at once, and enemies as the
mercenaries warp to the lanes.

A game with one side empty (a player alone, or a team against nobody) runs in coop mode: the
server skips the update after each wave's rewards, so only the end of a sudden death wave sets
the extra value, and it pays no shutdown bounty. `-wave` sets every extra value back to 0.

## MVP score

<!-- game-sources rules: VictoryDefeat; client: MvpScore -->
Each team's MVP is the player with the highest MVP score at the end of the game. The score is
truncated to a whole number:

```python
MvpScore = int(
    1.0 * WavesSavedFactor(Player)
    + 1.0 * WavesSavedFactor(Attacker)
    + 1.0 * MythiumSpentOnKingUpgrades
    - 5.0 * LeakPercentValue(Player)
    + 5.0 * LeakPercentValue(Defender)
    + 3.0 * LeakCaughtPercentValue(Player)
    + 4.0 * ShutdownGoldEarnedFactor(Player)
    - 4.0 * ShutdownGoldEarnedFactor(Attacker)
    + SpreadTheWealth
)
```

`Attacker` is the player who sends mercenaries to this one; `Defender` is the player this one
sends to.

The code also lists the end value, total mythium, leak values and the power score, each weighed
0. In classic special mode 11 the weights become `0.2 * TotalMythium`, `-5 * LeakPercentValue`,
`3 * LeakCaughtPercentValue` and `-4 * ShutdownGoldEarnedFactor(Attacker)`, plus the Spread
the Wealth term.

- `WavesSavedFactor` adds, over each wave up to `LastWave`, the mythium the player kept
  unsent as that wave's mercenaries warped to the lanes, weighed by how early that was:

  ```python
  WavesSavedFactor = sum(
      MythiumKept[Wave] * 1.17 ** (21 - Wave) / 7
      for Wave in range(1, LastWave + 1)
  )
  ```

- `LeakPercentValue` adds, for each wave a player's lane leaked, the share of the wave's bounty
  still alive when the lane fell, as a percentage. An enemy counts its bounty less the part its
  lost life already paid. The wave's bounty leaves out mercenaries; a wave with no bounty uses
  its hit points instead.
- `LeakCaughtPercentValue` adds, for each leaked enemy a player kills, the bounty that kill
  catches as a percentage of the leaking player's wave bounty.
- `SpreadTheWealth` is `5 * wave + 15` if the player took the Spread the Wealth spell, and the
  same amount taken off if their cross partner did.

## Auto Power send

<!-- game-sources rules: AutoPower, SpawnWave -->
The **Auto Power** choice of the send menu spends the player's mythium (20 or more) as each
wave's rewards come, and again as the wave spawns, after which the choice goes back to saving.
The send at the spawn comes before the wave takes its mercenaries, so they go with that wave.
Past wave 1, the send at the spawn happens only when Auto Power sent at that wave's rewards, or
a powerful mercenary is already sent or queued.

It spends in steps of the Snail's cost. Each step picks the mercenary with the best score among
those the player can buy, with at most 8 of one type for the wave:

- 10, less 0.02 for each place the mercenary takes in the wave's preference list (`mercpref`
  in its row); 8 for a mercenary not in the list.
- Plus `(MythiumCost / 20 - min(20, Mythium / 20)) / 4`, so a dearer mercenary scores higher.
- Less 0.4 for each of the same type already sent, from wave 10.
- Less 0.5 (20 from wave 10) when the send would leave 20 to 39 mythium.
- Plus the fit with the defending build, from its fighters' values by attack type, armor type
  and role (damage, tank, area damage, scaling, healing), each as a share of the build's value:
    - The mercenary's attack against the build's armors, and the build's attacks against the
      mercenary's armor: the average damage multiplier away from 1, weighted by the
      mercenary's role (tank, melee or ranged, from its `spawnbias`).
    - From wave 8, melee and ranged mercenaries gain against a build with little damage, tanks
      against one with much. Tanks gain 1.5 on the ranged waves (8, 11, 15, 19).
    - Area damage over 15% of the build favors Safety Mole, Honey Bear and Hermit (less on waves
      6, 10, 13, 18 and 20) and ranged mercenaries; below it Honey Bear and Hermit lose 1.5.
    - Scaling over 30% favors melee and ranged mercenaries, and Pack Leader by 2.
- Plus the game's own preferences for single mercenaries:

| Mercenary | Bonus |
|---|---|
| Powerful mercenaries (below) | 8 |
| Giant Snail | 20 |
| Robo, with 59 mythium or less, up to wave 3 | 0.5 (in place of the powerful bonus) |
| Brute, with 60 to 79 mythium | 3.5 |
| Ogre, up to wave 10 | 2.5 |
| Imp, on wave 7 | -1 |
| Shaman | 50 on wave 21, 15 on wave 20, 3 on waves 15 and 18, -2 otherwise |
| Witch, from wave 10 | `1.5 * Crowding` |
| Mimic, before wave 17 | `5 * Crowding` |
| Four Eyes, from wave 10 | `1.5 * (1 - Crowding)`, plus 12 times the healing share |
| Centaur | 1.5 times the melee share |
| Ghost Knight | 2 times the build's damage per second over its value |
| Siege Ram | 1.5 times the ranged share |

`Crowding` is the build's fighter count over 30, at most 1. Safety Mole and Pack Leader lose 2.5
when the other is already sent, and a second support mercenary (Safety Mole, Pack Leader, Hermit,
Shaman) of a type scores 0.

The powerful mercenaries are <!-- game-table powerful_mercenaries -->.

## Auto Income send

<!-- game-sources rules: EndWaveRegulation, NoSavingMode -->
The **Auto Income** choice of the send menu spends the player's mythium (a Snail's cost or more)
just before each wave's rewards; its mercenaries go with the next wave. Wave 1 gets none, since
the first send comes at its rewards. The choice stays on.

It spends in steps of the Snail's cost. Each step picks the mercenary with the most income
(`incomebonus`) among those the player can buy, the first in the barracks' list on a tie. The
powerful mercenaries are picked only when nothing else can be bought.

The send menu previews the send from the wave's spawn until its rewards, except on wave 21.
The preview counts the queued mercenaries the player can pay for first (the dearest first), then
fills the rest with at most 8 of one type.

## Proc chances

<!-- game-sources client: Rng, PseudoRng, AbilityProperties -->
An ability that procs on a chance rolls 1 to 100 against the chance in whole percent: 15.9%
procs on rolls up to 15. Bash, Evasion and Shadowbreeder use a pseudo random roll instead. It
starts at a small chance, `Step`, and adds `Step` after each miss, back to `Step` after a proc,
so procs come at the stated rate but more evenly:

| Stated chance | `Step` |
|---|---|
| 5% or less | 0.2% |
| 10% | 1.47% |
| 15% | 3.22% |
| 20% | 5.57% |
| 25% | 8.47% |

```mermaid
%%{init: {"xyChart": {"width": 640, "height": 300}, "themeVariables": {"xyChart": {"backgroundColor": "transparent", "plotColorPalette": "#f39321", "titleColor": "#8b95a1", "xAxisLabelColor": "#8b95a1", "xAxisTitleColor": "#8b95a1", "xAxisTickColor": "#8b95a1", "xAxisLineColor": "#8b95a1", "yAxisLabelColor": "#8b95a1", "yAxisTitleColor": "#8b95a1", "yAxisTickColor": "#8b95a1", "yAxisLineColor": "#8b95a1"}}}}%%
xychart-beta
    title "Pseudo random step by stated chance"
    x-axis "Stated chance (%)" [5, 10, 15, 20, 25]
    y-axis "Step (%)" 0 --> 10
    bar [0.2, 1.47, 3.22, 5.57, 8.47]
```

Above 5%, `Step` is the value whose average proc rate equals the stated chance. In game version
<!-- game-table game -->, the rows of some of these abilities count hits instead (every so many
attacks), with no roll.

## Mastermind draws

<!-- game-sources rules: MastermindPlaystyles, BotRolls, RerollFighters; client: MastermindBuilderV2 -->
A Mastermind offer holds 11 fighters from every legion, drawn in this order:

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
flowchart LR
    G[Guaranteed fighters] --> R[3 damage dealers, 3 tanks]
    R --> P[One per missing roll group]
    P --> W[The rest by roll weight]
    W --> S[Sorted by gold cost]
```

1. The guaranteed fighters (a Lock In).
2. Three damage dealers of different attack types and three tanks of different armor types, no
   more than two of one tier. A type is picked as likely as the number of fighters that have it.
3. One fighter for each roll group the offer still lacks, the groups taken in random order:
   tier 1, arcane, fortified or natural, swift or natural, magic, pierce, impact, tier 6, tier 4
   or 5, tier 2 and tier 3. The groups are the `mm_groups` flags of the fighters' rows.
4. The rest by roll weight: each fighter holds `mm_roll_weight` tickets, drawn without return.
   Past three tier 6 fighters, tier 6 holds none.

The offer is shown sorted by gold cost. A reroll keeps six fighters and draws five more, at
most one of tier 1.

Within each step a fighter is picked as likely as its pick weight against the others' 1. Step 2
picks the damage dealers and tanks by the role weights instead. Pick weights:

<!-- game-table mastermind_pick_weights -->

Role weights:

<!-- game-table mastermind_role_weights -->

Some rules leave fighters out of a whole draw by chance:

<!-- game-table mastermind_skip_rules -->

Aristocrat's offer holds a second tier 2 and a second tier 6 check. Swarm's starts with its
tier 1 fighters, then draws without tier 1, one damage dealer and one tank, with its own groups
and no pick weights.

## Announcements

<!-- game-sources rules: WinProbabilities; client: Extensions -->
The game announces swings of the spectators' win chance across the screen:

- **Game changer** and **Power play**: as the scoreboard refreshes before a wave's rewards, from
  wave 4, when the west's chance moved by 0.25 or more since the last refresh. Game changer
  when the favourite changed, Power play otherwise.
- **Not even close**: 0.3 seconds after a side clears its enemies, when its king is low and was
  hurt this wave: `LifeLeft * 20 - LifeTaken < 30` and `LifeTaken > 0.1`, both in percent of
  the king's life. Once a wave.

One announcement shows every 2.5 seconds at most. The sandbox's `-wave` command stops them for
the rest of the game.

## Sudden death

<!-- game-sources rules: BeginSuddenDeath, EndWaveSuddenDeath -->
Sudden death begins as wave 20 ends. From then on each wave ends as a sudden death and the
game plays wave 21 again; the HUD shows wave 21 plus the number of sudden deaths. Players earn
no income at a sudden death's end. Legion Lords and the Legion King wear Indomitable (more
attack speed and less damage taken), each stack showing them 5% larger:

| Map | Stacks after `n` sudden deaths |
|---|---|
| Classic | `2 + 2 * n` |
| 2v2 | `n` |

The stacks are the plain buff after the first sudden death and the red one otherwise, so wave
21 itself has two red stacks on the classic map. X2 doubles `n`. The sandbox's `-wave` command
sets `n` from the wave number (`-wave 23` sets 2) without beginning sudden death: the wave it
sets ends as a regular wave, and sudden death begins as it ends.

The recommended value grows as described in [Recommended value](#recommended-value); as a sudden
death wave ends, the mythium sent for it stops counting toward it.

At the end of the fourteenth sudden death, 30 Dire Toads appear at the west king's waypoint,
whatever the teams.

```mermaid
%%{init: {"flowchart": {"padding": 24, "nodeSpacing": 40, "rankSpacing": 40}, "state": {"padding": 16}}}%%
stateDiagram-v2
    direction LR
    Wave21: Wave 21
    SD: Sudden death n<br/>wave 21 again
    Toads: 30 Dire Toads<br/>at the west king
    Wave21 --> SD: no king fell
    SD --> SD: n + 1
    SD --> Toads: end of n = 14
```
