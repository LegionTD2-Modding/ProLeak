# ProLeak

<p align="center"><img src="ui/proleak-logo.svg" alt="ProLeak" width="360"></p>

ProLeak loads Python plugins into Legion TD 2. It runs on BepInEx 5 and embeds CPython
3.12 through pythonnet. Plugins subscribe to game events (every network message plus
curated chat, gameplay, unit and input events), edit or cancel them within the rules of the
server they are on, add menus and pages to the game's UI, and log to one place.

Installing and writing plugins: [docs](docs/README.md), published for each release at
https://proleak.org/.

## Layout

- [src/ProLeak.Core](src/ProLeak.Core): event bus, gate, manifests, logging; it references no game
  assembly.
- [src/ProLeak.Python](src/ProLeak.Python): CPython host, plugin manager, and the bridge Python
  calls.
- [src/ProLeak.Game](src/ProLeak.Game): the BepInEx plugin and its Harmony hooks.
- [python/proleak](python/proleak): the API plugins import.
- [ui](ui): the script ProLeak loads into the game's UI page, with its tests.
- [tests](tests): the C# test projects and the installer test.
- [refs](refs): what ProLeak reads from the game's assemblies (message table, fingerprints, type
  names). [refs/stubs](refs/stubs) declares the game types and members ProLeak.Game uses, without
  bodies.
- [catalog/events.json](catalog/events.json): every event with its fields and rules.
- [clients/python](clients/python): `proleak-client`, the Python package that reads the
  leak stream.
- [tools](tools): the game assemblies build, generated docs pages, the docs site build,
  packaging, the approval bot and the debugging tools.
- [install.ps1](install.ps1), [install.sh](install.sh): installers for players.
- [installer](installer): ProLeak Setup, the installer window for Windows and Linux.
- [docs](docs): user documentation.

## Building and testing

ProLeak.Game compiles against the game's assemblies. [tools/game-stubs.sh](tools/game-stubs.sh)
builds them into [refs](refs) from the declarations in [refs/stubs](refs/stubs), then:

    tools/game-stubs.sh
    dotnet build -c Release
    eval "$(tools/py-env.sh | sed 's/^/export /')"
    dotnet test
    cd python && uv run --no-project --python "$(python3 ../tools/pin.py python)" --with "pytest==$(python3 ../tools/pin.py pytest)" pytest -q
    node --test ui/tests/*.test.js
    tests/install/test_install.sh

The documentation site builds from [docs](docs) and [mkdocs.yml](mkdocs.yml):

    tools/docs.sh build      # strict, into site/
    tools/docs.sh serve      # live preview

[tools/docs.sh](tools/docs.sh) writes the event pages from
[catalog/events.json](catalog/events.json) and the API pages from the docstrings of
[python/proleak](python/proleak) before each build. Each public function describes every
argument in an `Args:` section, one `name: description` line per argument; a missing or unknown
one, or a second `Args:` section, fails the build. An `Example:` section
holds indented code, shown at the end of the entry's details; the tests compile each example and
check the API names and events it uses.

[tools/py-env.sh](tools/py-env.sh) installs the pinned CPython with uv when it is missing.
Every pinned version lives in [versions.yml](versions.yml).

The [Makefile](Makefile) runs the same steps and builds the installers and the release zip;
`make help` lists its targets, and `make clean` removes every build output. `make deploy` builds
ProLeak against the game Steam has installed and installs it there
([tools/deploy.sh](tools/deploy.sh)): `GAME=folder` picks another install,
`PLUGINS='["path", ...]'` installs plugin folders with it, and `CONFIG=path` puts a settings file
or folder in `ProLeak/config`, which it otherwise leaves as it is.

After a game update, `make update-report` regenerates ProLeak's game files from the installed game
and writes a report of what changed and what ProLeak needs for it
([tools/game-update.py](tools/game-update.py)). It decompiles with the pinned `ilspycmd`, a local
dotnet tool, and keeps each build's game assemblies so the next update compares with them.

## License

GNU Affero General Public License v3.0; see [LICENSE](LICENSE).
