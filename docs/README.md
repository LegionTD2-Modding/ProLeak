# ProLeak

ProLeak is a mod platform for Legion TD 2. It records and replays your games, streams what
happens in a game to overlays and bots, runs local games against bots on your own computer, and
loads Python plugins that add to the game's UI and react to its events.

## Features

| Feature | What it gives you |
|---|---|
| [Replaying your games](recording.md) | Every game saved to a file; watch it again as a spectator or from your seat, at up to 8x speed. A **Watch** button in your match history. |
| [Streaming events](streaming.md) | Waves, leaks, chat and every other game event sent to OBS overlays, Twitch bots and scripts, over a local WebSocket. |
| [Local games](local-games.md) | The official rules on a server inside the game: bots, teams, the sandbox, Giga Mercs, Gold Rush, and modes made by plugins. |
| [Plugins](first-plugin.md) | Python code that adds menus, pages, nameplates, chat commands and sounds, and reacts to the game. Installed from the Mods menu. |

In official games, plugins only watch the game and show things; anything that acts for the
player works in local games. See [Plugin permissions](plugin-permissions.md).

## Start here

### Playing

1. [Install ProLeak](install.md).
2. Open **Mods** in the game's main menu: browse and install plugins, turn on recording, and
   read the logs.
3. If something goes wrong, see [Troubleshooting](troubleshooting.md).

### Writing plugins

1. [Your first plugin](first-plugin.md): a working plugin in ten minutes.
2. [Plugin basics](writing-plugins.md) and [Handling events](events-guide.md): how a plugin
   loads and reacts to the game.
3. The [API reference](api/index.md) and the list of [events](events/index.md).
