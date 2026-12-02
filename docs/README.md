---
icon: material/home
hide:
  - navigation
  - toc
---

<div class="pl-hero" markdown>

# ![ProLeak](../ui/proleak-logo.svg)

<p class="pl-tagline">The modding platform for Legion TD 2</p>

[:material-download:{ .pl-os-any }:fontawesome-brands-windows:{ .pl-os-windows }:fontawesome-brands-linux:{ .pl-os-linux } <span data-pl-setup-label>Download ProLeak</span>](install.md){ .md-button .md-button--primary data-pl-setup="auto" }

<p class="pl-setup-other" markdown>[Other platforms or manual install](install.md)</p>

</div>

<div class="pl-features" markdown>

<div class="pl-feature pl-feature--mods" markdown>

## [:material-puzzle: Install and create mods](plugins.md){ .pl-card-link }

Mods made with ProLeak are called plugins. They read and change the game, from its units and
data to its menus, sounds and hotkeys. The Mods menu installs them and keeps them up to date,
and a plugin of your own needs only a few lines of Python: see [Your first
plugin](first-plugin.md).

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Mods tour](https://youtu.be/aeXEHI3K0GA) [:fontawesome-brands-youtube: Gate breaker mode](https://youtu.be/6Zb24INS2HI)</p>

</div>

<div class="pl-feature pl-feature--replays" markdown>

<div class="pl-feature-shot" aria-hidden="true"></div>

## [:material-replay: Replay your games](replay-your-games.md){ .pl-card-link }

ProLeak can save every game you play, official or local, to a single file you can keep and
share. Watch it again as a spectator or from your own seat with your HUD, from the **Watch**
button in your match history.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: 4v4 replay](https://youtu.be/KSjOvbaCy_k) [:fontawesome-brands-youtube: 2v2 replay](https://youtu.be/I8v5h-Vilj8)</p>

</div>

<div class="pl-feature pl-feature--local" markdown>

## [:material-server: Local games](local-games.md){ .pl-card-link }

ProLeak's own game server plays the official rules on your computer, against bots or with
friends over Steam, with the sandbox and the special modes. A plugin can turn it into a [new
game mode](modes.md) with rules of its own.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Local server](https://youtu.be/IMC7o1Dvhz4)</p>

</div>

<div class="pl-feature pl-feature--stream" markdown>

## [:material-broadcast: Stream events](stream-events.md){ .pl-card-link }

Waves, leaks, chat and every other game event, sent live from the game to OBS overlays, Twitch
bots and scripts, over a local connection that a slow client never holds back.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Stream events](https://youtu.be/aExk1dnwN30)</p>

</div>

</div>

!!! abstract "Official and local games"

    In official games, plugins only watch the game and show things; anything that acts for the
    player works in local games. See [Plugin permissions](plugin-permissions.md).

## Start here

<div class="grid cards pl-start" markdown>

-   :material-download: [**Install ProLeak**](install.md){ .pl-card-link }

    Windows and Linux *(Proton)* installers.

-   :material-rocket-launch: [**Your first plugin**](first-plugin.md){ .pl-card-link }

    A working plugin in ten minutes.

-   :material-lifebuoy: [**Troubleshooting**](troubleshooting.md){ .pl-card-link }

    What to do when ProLeak or a plugin does not start.

-   :material-book-open-variant: [**API reference**](api/index.md){ .pl-card-link }

    Every module a plugin can import, and the [events](events/index.md).

-   :material-function-variant: [**Game logic**](game-logic.md){ .pl-card-link }

    How the game computes power scores, bounties, leak gold, MVP and the auto sends.

-   :material-github: [**Issues and requests**](https://github.com/LegionTD2-Modding/ProLeak/issues){ .pl-card-link }

    Report bugs and ask for what you want in ProLeak.

</div>

## Support ProLeak

ProLeak is free and open source. Donations go through [Ko-fi](https://ko-fi.com/kidev). A donor's
name card on the loading screen then plays one of the game's own animations, which every other
player running ProLeak sees in the games they share.

Paid commissions are open on Ko-fi too:

- [**Custom plugin**](https://ko-fi.com/c/b46f15e06f): a private plugin made for you.
- [**Feature request**](https://ko-fi.com/c/5473c1c570): a feature of your choice, worked on in
  priority and built into ProLeak for everyone.
