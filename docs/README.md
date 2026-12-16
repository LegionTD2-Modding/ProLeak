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

Mods made with ProLeak are called plugins. A plugin can read and change the game's units, data,
menus, sounds and hotkeys. The Mods menu installs plugins and keeps them up to date. Your own
plugin takes only a few lines of Python: see [Your first plugin](first-plugin.md).

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Mods tour](https://youtu.be/aeXEHI3K0GA) [:fontawesome-brands-youtube: Gate breaker mode](https://youtu.be/6Zb24INS2HI) [:fontawesome-brands-youtube: Shaders](https://youtu.be/RZ468ZmSh7A)</p>

</div>

<div class="pl-feature pl-feature--replays" markdown>

<div class="pl-feature-shot" aria-hidden="true"></div>

## [:material-replay: Replay your games](replay-your-games.md){ .pl-card-link }

ProLeak can save every game you play, official or local, to one file you can keep and share.
Press **Watch** in your match history to see it again, as a spectator or from your own seat with
your HUD.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: 4v4 replay](https://youtu.be/KSjOvbaCy_k) [:fontawesome-brands-youtube: 2v2 replay](https://youtu.be/I8v5h-Vilj8)</p>

</div>

<div class="pl-feature pl-feature--local" markdown>

## [:material-server: Local games](local-games.md){ .pl-card-link }

ProLeak runs its own game server on your computer, with the official rules. Play against bots
or with friends over Steam, in the sandbox or in the special modes. A plugin can add a [new game
mode](modes.md) with its own rules.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Local server](https://youtu.be/IMC7o1Dvhz4)</p>

</div>

<div class="pl-feature pl-feature--stream" markdown>

## [:material-broadcast: Stream events](stream-events.md){ .pl-card-link }

ProLeak sends every game event (waves, leaks, chat and more) live to OBS overlays, Twitch bots
and your own scripts. A slow client never holds the game back.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Stream events](https://youtu.be/aExk1dnwN30)</p>

</div>

</div>

!!! abstract "Official and local games"

    In official games, plugins can only watch the game and show you things. Plugins that act for
    you work in local games. See [Plugin permissions](plugin-permissions.md).

## Start here

<div class="grid cards pl-start" markdown>

-   :material-download: [**Install ProLeak**](install.md){ .pl-card-link }

    Windows and Linux *(Proton)* installers.

-   :material-rocket-launch: [**Your first plugin**](first-plugin.md){ .pl-card-link }

    A working plugin in ten minutes.

-   :material-lifebuoy: [**Troubleshooting**](troubleshooting.md){ .pl-card-link }

    What to do when ProLeak or a plugin does not start.

-   :material-book-open-variant: [**API reference**](api/index.md){ .pl-card-link }

    Every module available to a plugin, and the [game events](api/events.md).

-   :material-function-variant: [**Game logic**](game-logic.md){ .pl-card-link }

    How the game computes power scores, bounties, leak gold, MVP and the auto sends.

-   :material-github: [**Issues and requests**](https://github.com/LegionTD2-Modding/ProLeak/issues){ .pl-card-link }

    Report bugs and ask for what you want in ProLeak.

</div>

## Support ProLeak

ProLeak is free and open source. You can donate through [Ko-fi](https://ko-fi.com/kidev). As a
donor, your name card on the loading screen plays one of the game's animations. Other players
running ProLeak see it in your games.

Paid commissions are open on Ko-fi too:

- [**Custom plugin**](https://ko-fi.com/c/b46f15e06f): a private plugin made for you.
- [**Feature request**](https://ko-fi.com/c/5473c1c570): a feature you choose, worked on first
  and added to ProLeak for everyone.
