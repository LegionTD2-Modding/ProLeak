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
menus, sounds and hotkeys. Install and update plugins from the Mods menu. Create your own plugin
with just a few lines of Python: see [Your first plugin](first-plugin.md).

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Mods tour](https://youtu.be/aeXEHI3K0GA) [:fontawesome-brands-youtube: Shaders](https://youtu.be/F-_txzsC1W0)</p>

</div>

<div class="pl-feature pl-feature--modes" markdown>

## [:material-gamepad-variant: Game modes](modes.md){ .pl-card-link }

Plugins add new game modes to play alone or with friends. In Onslaught, waves spawn on a timer and
you place fighters at any time. In Weekly Revenge, you control the wave to leak last week's
challenge winner. You can also create your own mode in Python.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Onslaught](https://youtu.be/I8FUjgZh20g) [:fontawesome-brands-youtube: Weekly Revenge](https://youtu.be/6wPAabQt_ek)</p>

</div>

<div class="pl-feature pl-feature--replays" markdown>

<div class="pl-feature-shot" aria-hidden="true"></div>

## [:material-replay: Replay your games](replay-your-games.md){ .pl-card-link }

Save your official or local games into files you can keep and share. Press **Watch** in
your match history to replay a game as a spectator. Anyone can watch a shared file in their
browser with Demo Viewer, without the game.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: 4v4 replay](https://youtu.be/KSjOvbaCy_k) [:fontawesome-brands-youtube: 2v2 replay](https://youtu.be/I8v5h-Vilj8) [:material-map-search: Demo Viewer](https://viewer.proleak.org/)</p>

</div>

<div class="pl-feature pl-feature--multiplayer" markdown>

## [:material-account-group: Multiplayer](local-games.md#playing-with-friends){ .pl-card-link }

Play local games with up to 7 friends over Steam. Open a lobby from the Mods menu, invite your
friends, choose the teams and add bots. The game runs on the lobby leader's computer, with no open
port required.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Multiplayer](https://youtu.be/yC05GON3kmU)</p>

</div>

<div class="pl-feature pl-feature--ui" markdown>

<div class="pl-feature-shot" aria-hidden="true"></div>

## [:material-monitor-dashboard: Improved UI](top-bar.md){ .pl-card-link }

Click a wave in the top bar to tell your team you want to send or save on it, or expect a send. The
next wave's attack and defense types are displayed beside the timer. Hover over a wave to see its
damage chart and the recommended fighter. In the [sandbox](local-games.md#sandbox), use buttons to
start, clear or lock a wave, and a slider to set the game speed.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Improved UI](https://youtu.be/PEcR6XV7hHE)</p>

</div>

<div class="pl-feature pl-feature--local" markdown>

## [:material-server: Local games](local-games.md){ .pl-card-link }

ProLeak runs a local server on your computer using the official game rules. Play against bots or
with friends over Steam, in the sandbox or in special modes. Plugins can add
[new game modes](modes.md) with custom rules.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Local server](https://youtu.be/IMC7o1Dvhz4)</p>

</div>

<div class="pl-feature pl-feature--stream" markdown>

## [:material-broadcast: Stream events](stream-events.md){ .pl-card-link }

Stream every game event (waves, leaks, chat and more) live to OBS overlays, Twitch bots and your
own scripts. Slow clients do not affect game performance.

<p class="pl-videos" markdown>[:fontawesome-brands-youtube: Stream events](https://youtu.be/aExk1dnwN30)</p>

</div>

</div>

!!! abstract "Official and local games"

    In official games, plugins can only observe the game and change what you see. Plugins that
    perform actions for you work only in local games. See
    [Plugin permissions](plugin-permissions.md).

## Start here

<div class="grid cards pl-start" markdown>

-   :material-download: [**Install ProLeak**](install.md){ .pl-card-link }

    Windows and Linux *(Proton)* installers.

-   :material-rocket-launch: [**Your first plugin**](first-plugin.md){ .pl-card-link }

    A working plugin in ten minutes.

-   :material-lifebuoy: [**Troubleshooting**](troubleshooting.md){ .pl-card-link }

    What to do when ProLeak or a plugin does not start.

-   :material-book-open-variant: [**API reference**](api/index.md){ .pl-card-link }

    All plugin API modules and [game events](api/events.md).

-   :material-function-variant: [**Game logic**](game-logic.md){ .pl-card-link }

    How the game calculates power scores, bounties, leak gold, MVP scores and automatic sends.

-   :material-github: [**Issues and requests**](https://github.com/LegionTD2-Modding/ProLeak/issues){ .pl-card-link }

    Report bugs and request ProLeak features.

</div>

## Support ProLeak

ProLeak is free and open source. You can donate through [Ko-fi](https://ko-fi.com/kidev). Donors
get a game animation on their loading screen name card, visible to other ProLeak users in their
games.

You can also commission work through Ko-fi:

- [**Custom plugin**](https://ko-fi.com/c/b46f15e06f): a private plugin made for you.
- [**Feature request**](https://ko-fi.com/c/5473c1c570): request a feature to be prioritized and
  added to ProLeak for everyone.
