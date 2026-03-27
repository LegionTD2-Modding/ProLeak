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
[:material-language-python: Your first plugin](first-plugin.md){ .md-button }

</div>

<div class="grid cards" markdown>

-   :material-puzzle:{ .lg .middle } **[Plugins](first-plugin.md){ .pl-card-link }**

    ---

    Python plugins that read and change the game. A plugin can:

    - read every player, unit and wave, and the game's own data tables;
    - add menus, pages, toasts and labels on units, drawn with the game's UI;
    - answer chat commands and hotkeys, and play the game's sounds;
    - in local games, build, upgrade and hire mercenaries for the player, and move the camera,
      down to a first-person view from any unit.

    Python plugins that read and change the game: its players, units and data, its menus and
    sounds, chat commands and hotkeys. Players install them from the Mods menu, and each start of
    the game updates them; a plugin needs only a folder and a few lines of Python.

-   :material-replay:{ .lg .middle } **[Replay your games](replay-your-games.md){ .pl-card-link }**

    ---

    ProLeak can save every game you play, official or local, to a single file you can keep and
    share. Watch it again as a spectator or from your own seat with your HUD, from the **Watch**
    button in your match history.

-   :material-broadcast:{ .lg .middle } **[Stream events](stream-events.md){ .pl-card-link }**

    ---

    Waves, leaks, chat and every other game event, sent live from the game to OBS overlays,
    Twitch bots and scripts, over a local connection that a slow client never holds back.

-   :material-server:{ .lg .middle } **[Local games](local-games.md){ .pl-card-link }**

    ---

    ProLeak comes with its own game server. A local game plays the official rules against bots
    on your computer, with the sandbox and the special modes. A plugin can turn it into a
    [new game mode](modes.md): choose who holds each lane, switch whole systems of the game off,
    replace single rules, and drive the game from the server side.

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
