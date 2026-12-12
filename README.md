# ProLeak

<p align="center"><img src="ui/proleak-logo.svg" alt="ProLeak" width="360"></p>

ProLeak loads Python plugins into Legion TD 2. It runs on BepInEx 5 and embeds CPython
3.12 through pythonnet. Plugins subscribe to game events (every network message plus
curated chat, gameplay, unit and input events), edit or cancel them within the rules of the
server they are on, add menus and pages to the game's UI, and log to one place.

Installing and writing plugins: [docs](docs/README.md), published at https://proleak.org/ with
each release. The [site workflow](.github/workflows/site.yml), run by hand, publishes it from the
latest commit of `main`. Its download links and the version it names still come from the latest
release.

## Layout

- [src/ProLeak.Core](src/ProLeak.Core): event bus, gate, manifests, logging. It references no
  game assembly.
- [src/ProLeak.Python](src/ProLeak.Python): CPython host, plugin manager, and the bridge Python
  calls.
- [src/ProLeak.Game](src/ProLeak.Game): the BepInEx plugin and its Harmony hooks.
- [python/proleak](python/proleak): the API plugins import, and
  [proleak.stream](python/proleak/stream.py), the client programs use to read the leak stream.
- [ui](ui): the script ProLeak loads into the game's UI page, with its tests.
- [tests](tests): the C# test projects and the installer test.
- [refs](refs): what ProLeak reads from the game's assemblies (message table, fingerprints, type
  names). [refs/stubs](refs/stubs) declares the game types and members ProLeak.Game uses, without
  bodies.
- [catalog/events.json](catalog/events.json): every event with its fields and rules.
- [tools](tools): the game assemblies build, generated docs pages, the docs site build,
  packaging, the approval bot and the debugging tools.
- [install.ps1](install.ps1), [install.sh](install.sh): installers for players.
- [installer](installer): ProLeak Setup, the installer window for Windows and Linux.
- [docs](docs): user documentation.

## Building and testing

The [Makefile](Makefile) builds and tests ProLeak, as CI does, and `make help` lists its targets.
ProLeak.Game compiles against the game's assemblies, which `make stubs` builds into [refs](refs)
from the declarations in [refs/stubs](refs/stubs). ProLeakServer's sources are read from
`SERVER_DIR`, `../ProLeakServer` by default.

    make stubs
    make build
    make test        # every suite CI runs
    make check-all   # those, the API reference tests and the strict site build

The documentation site builds from [docs](docs) and [mkdocs.yml](mkdocs.yml): `make docs` builds
it, strict, into `site/`, and `make docs-serve` previews it live.

[tools/docs.sh](tools/docs.sh) writes the event pages from
[catalog/events.json](catalog/events.json) and the API pages from the docstrings of
[python/proleak](python/proleak) before each build. Each public function describes every
argument in an `Args:` section, one `name: description` line per argument. A missing or unknown
one, or a second `Args:` section, fails the build. An `Example:` section holds indented code, shown
at the end of the entry's details. The tests compile each example and check the API names and
events it uses.

[tools/py-env.sh](tools/py-env.sh) installs the pinned CPython with uv when it is missing.
Every pinned version lives in [versions.yml](versions.yml).

`make package` builds the release zip, `make installers` the installers, and `make clean` removes
every build output. `make deploy` builds ProLeak against the game Steam has installed and installs
it there ([tools/deploy.sh](tools/deploy.sh)): `GAME=folder` picks another install,
`PLUGINS='["path", ...]'` installs plugin folders with it, and `CONFIG=path` puts a settings file or
folder in `ProLeak/config`, which it otherwise leaves as it is. The build's version is one patch
past the newest `v*` tag, with `-dev` (v0.3.4 gives 0.3.5-dev), and `TAGS=folder` reads the tags of
another git checkout.

After a game update, `make update-report` regenerates ProLeak's game files from the installed game
and writes a report of what changed and what ProLeak needs for it
([tools/game-update.py](tools/game-update.py)). It decompiles with the pinned `ilspycmd`, a local
dotnet tool, and keeps each build's game assemblies so the next update compares with them.

## License

GNU Affero General Public License v3.0 (see [LICENSE](LICENSE)).
