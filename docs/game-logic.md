# Game logic

How Legion TD 2 computes the numbers it shows or pays and the choices it makes for players, as of
game version <!-- game-table game -->. The power score and the MVP score come from `MvpScore` in
`Natives.dll`; the other rules come from the map's rules in `server_triggers.dll` and the map's data
files. ProLeak's [local server](local-games.md) plays each of them as described here. The leak
shares, the hourglass weights, the bosses' fixed bounty, the powerful mercenaries and the Mastermind
draw's tables are read from that version's files.

## Power score

The power score drives the scoreboard's stack rank, the shutdown bounty and the team gold split.
The game takes it at the start of a wave and again as its rewards are given.

```
PowerScore = NetWorth + PowerScoreValueOffset
           - IncomeGainedThisWave
           + 1.25 * (Mythium + MythiumSentForNextWave)
           + IncomeMultiplier
           + ExtraPowerScore + ExtraPowerScoreFromMastermind + ExtraPowerScoreFromFighters
           + ExtraPowerScoreOnWave[wave]
           + 25                 (wave 1 only)
           + 0.08 * Gold        (wave 2 only)
           + PlaystyleBias
           + ClassicIncomeBias
```

- `NetWorth` is the value of the player's fighters, plus gold in hand, gold spent on workers and
  `ExtraNetWorth`.
- `IncomeGainedThisWave` is the income now, less the income the player had as the last wave
  spawned. It is 0 on wave 1 and during sudden death.
- `MythiumSentForNextWave` is the mythium already sent to the next wave (on wave 21, the
  mythium sent during wave 21's battle phase).
- `IncomeMultiplier` weighs the income held as the last wave spawned by the waves left to earn
  it, scaled down for smaller games:

  ```
  1v1:       I * (3.49 + 1.38  * (1 - e^(0.06  * (w + 1))))
  4v4 full:  I * (3.49 + 0.403 * (1 - e^(0.108 * (w + 1))))
  otherwise: I * (3.49 + 0.8   * (1 - e^(0.08  * (w + 1))))
  ```

  - `PlaystyleBias` covers the Mastermind playstyles whose income changes at wave 10. It follows
    `BiasWave`, the wave number plus one while the wave's rewards are being given: linear from
    `BiasWave` 2 to `BiasWave` 11, and held at both ends.

  | Playstyle | At `BiasWave` 2 | At `BiasWave` 11 |
  |---|---|---|
  | Castle | +11 | +108 |
  | Cartel | -9 | -88 |
  | Champion | -3 | -34 |

- `ClassicIncomeBias` takes off the matchmaking income bonus, only while `IncomeMultiplier` is
  above 0. `SpecialModeWaves` is 2 in classic special mode 9 and 0 otherwise:

  ```
  -((3.49 + 0.403 * (1 - e^(0.108 * (w + 1)))) * B + B * (w - k))
  ```

## Shutdown bounty

When a player's lane leaks, the other team is paid that player's shutdown bounty, at most once
per player per wave. A player has a bounty only when their team is ahead.

A player's bounty on a wave, from the power scores of that wave:

1. Average the power scores of the playing players of each team (seats 1 to 4, 5 to 8). The
   team whose average is higher (left on a tie) is ahead; the other team's players have no
   bounty. When a team has nobody playing, in co-op games and on wave 1, nobody has a bounty.
2. The ahead team's pot is `abs(AverageLeft - AverageRight) / 5.75` times its number of playing
   players.
3. Each player of the ahead team weighs `max(0, PowerScore - AverageBehind)`, where
   `AverageBehind` is the other team's average. If the weights add up to 0, nobody has a bounty.
4. The player gets the pot times their share of the weights, rounded down to a multiple of 25:

   ```
   bounty = 25 * floor(pot * weight[p] / sum(weights) / 25)
   ```

Paying it, each player of the other team receives

```
round(bounty * receivingTeamSize * TeamGoldMultiplier(receiver))
```

The team gold multiplier splits team gold by power score. It is taken again each time a wave
finishes spawning (0.25 until the first one). On the classic map a team of 3 takes 0.33 each, a
team of 2 takes 0.5 each and a player alone takes 1. A team of 4 uses

| Player | Classic map | 2v2 map |
|---|---|---|
| Richest | `5 / 3 * LowestShare - 1 / 6` | `5 * LowestShare - 2` |
| Poorest | `1.5 - 5 * LowestShare` | `3 - 5 * LowestShare` |
| Others | `5 / 3 * LowestShare - 1 / 6` | 1 |

On the 2v2 map, `LowestShare` is held at 0.4 or more instead of 0.1, and a player alone takes 1.
Where two players tie, the first one checked takes the richest or poorest share.

The attacker of the player shut down earns a shutdown factor of `TotalGoldPaid / 1.1 ** (Wave - 1)`,
where `TotalGoldPaid` is the gold the other team received. The MVP score uses the sum of these
factors without the last wave's.

## MVP score

Each team's MVP is the player with the highest MVP score at the end of the game. The score is
truncated to a whole number:

```
MvpScore = 1.0 * WavesSavedFactor(you)
         + 1.0 * WavesSavedFactor(your attacker)
         + 1.0 * MythiumSpentOnKingUpgrades
         - 5.0 * LeakPercentValue(you)
         + 5.0 * LeakPercentValue(the player you send to)
         + 3.0 * LeakCaughtPercentValue(you)
         + 4.0 * ShutdownGoldEarnedFactor(you)
         - 4.0 * ShutdownGoldEarnedFactor(your attacker)
         + SpreadTheWealth
```

The code also lists the end value, total mythium, leak values and the power score, each weighed
0. In classic special mode 11 the weights become `0.2 * TotalMythium`, `-5 * LeakPercentValue`,
`3 * LeakCaughtPercentValue` and `-4 * ShutdownGoldEarnedFactor(Attacker)`, plus the Spread
the Wealth term.

- `WavesSavedFactor` adds, over each wave up to `LastWave`, the mythium the player kept
  unsent as that wave's mercenaries warped to the lanes, weighed by how early that was:

  ```
  WavesSavedFactor(N) = sum over k of MythiumKept_k * 1.17^(21 - k) / 7
  ```

- `LeakPercentValue` adds, for each wave a player's lane leaked, the share of the wave's bounty
  still alive when the lane fell, as a percentage. An enemy counts its bounty less the part its
  lost life already paid. The wave's bounty leaves out mercenaries; a wave with no bounty uses
  its hit points instead.
- `LeakCaughtPercentValue` adds, for each leaked enemy a player kills, the bounty that kill
  catches as a percentage of the leaking player's wave bounty.
- `SpreadTheWealth` is `5 * wave + 15` if the player took the Spread the Wealth spell, and the
  same amount taken off if their cross partner did.
