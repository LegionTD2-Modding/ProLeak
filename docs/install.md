---
icon: material/download
---

# Installing

ProLeak runs on BepInEx 5. Both ways below find the game through Steam and put BepInEx and
ProLeak's latest release into the game folder. Installing again over an install upgrades it.

## Install

=== ":fontawesome-brands-windows: Windows"

    1. Download [install.ps1](https://get.proleak.org/install.ps1)
        from the latest release.
    2. Right-click an empty spot of the folder that holds it and pick **Open in Terminal**
        (on Windows 10, hold ++shift++ and pick **Open PowerShell window here**). Run:

        ```powershell
        powershell -ExecutionPolicy Bypass -File install.ps1
        ```

    3. Start the game. A **Mods** entry appears in the main menu.

=== ":fontawesome-brands-linux: Linux (Proton)"

    1.  Download [install.sh](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.sh)
        from the latest release, then run it:

        ```bash
        bash install.sh
        ```

    2.  In Steam, open the game's **Properties**, **General**, and set its launch options to:

        ```text
        WINEDLLOVERRIDES="winhttp=n,b" %command%
        ```

        The override makes Proton load BepInEx's `winhttp.dll` instead of its own.

    3. Start the game. A **Mods** entry appears in the main menu.

If the **Mods** entry does not show, see [Troubleshooting](troubleshooting.md).

## Switches

| [install.ps1](../install.ps1) | [install.sh](../install.sh) | Effect |
|---|---|---|
| `-Game DIR` | `--game DIR` | Game folder. Without it, the installer reads Steam's `libraryfolders.vdf`. |
| `-Version vX.Y.Z` | `--version vX.Y.Z` | Release to install. The default is the latest release. |
| `-Uninstall` | `--uninstall` | Remove the files the installer put in place. |
| `-Purge` | `--purge` | With uninstall: remove the whole `ProLeak` folder too. |

## Updates

Each start of the game checks GitHub for a newer ProLeak release and for newer releases of the
plugins installed from the registry, and applies them before the main menu. A ProLeak update runs
from the next start: until then the Mods menu title reads "Mods (restart to finish the update)".
When an update fails, the title reads "Mods (ProLeak x.y.z available)", and the menu's last tab
(the ProLeak logo, at the right end of the tabs) shows the address of the release notes, the
error and an **Update ProLeak** button to try again.

!!! info "What an update checks and keeps"

    The update checks that the release is signed with a ProLeak release key and that every
    download matches its sum, and refuses it otherwise. It replaces only ProLeak's own files:
    your plugins, settings, data and logs stay as they are. If it fails halfway, it puts every
    file back.

Plugin updates are covered in [Publishing plugins](publishing.md#updates).

## What goes where

```text
<game>/
  winhttp.dll, doorstop_config.ini, .doorstop_version   BepInEx (Doorstop)
  BepInEx/plugins/ProLeak/    ProLeak assemblies, pythonnet, YamlDotNet
  ProLeak/
    python/                   embeddable CPython 3.12 (Windows build)
    lib/proleak/              the Python API plugins import
    plugins/<id>/             your plugins
    config/proleak.yml        core settings and the disabled plugin list
    config/<id>.yml           settings of each plugin
    data/<id>/                files a plugin writes (ctx.data_dir)
    data/stream.json          port and token of the leak stream, while it listens
    logs/                     core.log and <id>.log
    cache/registry.json       registry and release lookups, kept for an hour
    .installed                the list of installed files
```

The installer installs BepInEx only when `winhttp.dll` is missing. It records which files it
installed in `ProLeak/.installed`, so uninstalling removes BepInEx too when the installer
put it there, and leaves a BepInEx you installed yourself in place.

The installer also sets `HideManagerGameObject = true` in `BepInEx/config/BepInEx.cfg`, which
ProLeak needs to run alongside the game.

## Uninstalling

=== ":fontawesome-brands-windows: Windows"

    ```powershell
    powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall          # keeps ProLeak/plugins and ProLeak/config
    powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall -Purge   # removes ProLeak/ entirely
    ```

=== ":fontawesome-brands-linux: Linux (Proton)"

    ```bash
    bash install.sh --uninstall           # keeps ProLeak/plugins and ProLeak/config
    bash install.sh --uninstall --purge   # removes ProLeak/ entirely
    ```

    Remove the `WINEDLLOVERRIDES` launch option afterwards.

Uninstalling puts `BepInEx.cfg` back as the installer found it. BepInEx's logs stay.
