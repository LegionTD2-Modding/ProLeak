---
icon: material/timer-outline
---

# Top bar

ProLeak adds team signals, wave types and damage percentages to the game's top bar. Each addition
has its own toggle under **Special settings** in `Mods > Advanced` ([settings](settings.md)), and
all of them are enabled by default. Changes apply immediately.

## Team signals

Hover over the top bar's waves to display every wave, then click one to signal it to your team:

| Click | Signal | Color |
|---|---|---|
| Left | You want to send on this wave. | Green |
| Right | You expect a send on this wave. | Red |
| Middle | You want to start saving on this wave. | Blue |

Your teammates receive the signal in the team chat, with or without ProLeak. ProLeak uses the
game's own signal when the game has one for that wave. Otherwise, it sends a line of chat, such as
`Let's start saving on wave 12`. The game's limit on pings applies to both.

Waves already fought keep the game's ping, which shares the mythium you received. Signals are
disabled in debug mode and replays, where clicks jump to waves
([debug mode](local-games.md#sandbox), [replays](replay-your-games.md)).

### Votes

Each signal from your team counts as a vote for a wave. ProLeak counts its own signals and the
game's: the ping wheel's waves and save button, a send expected on a wave, and the mercenaries a
player wants to hire. Signals without a wave count for the next one.

- Each player has one vote per signal type, so you can signal a send, a send to expect and saving on
  three different waves. A new signal of the same type moves the vote.
- A different signal on the same wave replaces your vote there. Your team receives the new signal.
- Clicking a wave again with the same signal does nothing, and your team receives no second ping.
- Votes for a wave end when its fight begins.
- Muted players have no vote.

For each signal type, the wave with the most votes is marked, so up to three waves are marked at
once. If waves are tied, the nearest one is marked. The mark is an outline in the signal's color,
with the signal's icon on top and the number of votes if there are several. If two types lead to the
same wave, it displays both icons, in the outline of the type with the most votes. Marked waves
beyond the usual five appear to their right.

When you build for a marked wave, its signal is also displayed on screen: "Your team wants to send",
"Your team wants to prepare to receive a send" or "Your team wants to save". The game's ping sound
plays when a mark appears or moves, and with the message on screen.

Change it with **Team signals on the top bar's waves**.

## Wave types

During the build phase, the next wave's attack type is displayed to the left of the timer, and its
defense type to the right. Change it with **Wave types beside the timer**.

The wave tooltips replace the type names with a damage chart. Each row starts with one of the
wave's types, followed by the types it faces, from best to worst for you:

- The first row is the wave's defense type. The numbers show how much more (green) or less (red)
  damage each attack type deals to the wave, as a percentage.
- The second row is the wave's attack type. The numbers show how much less (green) or more (red)
  damage each defense type takes from the wave.

Change it with **Damage chart in the wave tooltips**.

## Recommended fighter

Hover over a wave to see the recommended fighter for that wave, circled in green in the fighter
bar. The game's own rules apply to the wave: it recommends a fighter you can afford, as long as
your value is below the wave's recommended value. The recommendation for the next wave returns when
you move the mouse away. Change it with **Recommended fighter for the wave under the mouse**.
