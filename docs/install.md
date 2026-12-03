---
icon: material/download
---

# Installing

ProLeak runs on BepInEx 5. Both ways below find the game through Steam and put BepInEx and
ProLeak's latest release into the game folder. Installing again over an install upgrades it.

## Automatic install

ProLeak Setup does it all in one window: it finds the game and installs ProLeak; run again, it
updates or removes it. Both files are unsigned.

=== ":fontawesome-brands-windows: Windows"

    1. Download [ProLeakSetup.exe](https://github.com/LegionTD2-Modding/ProLeak/releases/latest){ data-pl-setup="windows" }
        and run it.
    2. Start the game. A **Mods** entry appears in the main menu.

=== ":fontawesome-brands-linux: Linux (Proton)"

    1. Close Steam.
    2. Download [ProLeakSetup-x86_64.AppImage](https://github.com/LegionTD2-Modding/ProLeak/releases/latest){ data-pl-setup="linux" },
        make it executable (`chmod +x` on it, or the file's **Properties**) and run it.
        It installs ProLeak and adds this launch option to the game's launch options in Steam:

        ```text
        WINEDLLOVERRIDES="winhttp=n,b" %command%
        ```

        The override makes Proton load BepInEx's `winhttp.dll` instead of its own. Steam rewrites
        its settings as it closes, so the installer waits for Steam to close before it installs,
        updates or removes ProLeak. Removing ProLeak takes the option out again, unless a
        BepInEx you installed yourself stays.

    3. Start the game. A **Mods** entry appears in the main menu.

## Manual install

The install scripts do the same from a terminal, and check every download against its SHA-256
sum. They need nothing else.

=== ":fontawesome-brands-windows: Windows"

    One line, in PowerShell or the Command Prompt, downloads the latest script and runs it:

    ```powershell
    powershell -c "irm https://get.proleak.org/install.ps1 | iex"
    ```

    Or keep the script, which also takes the [switches](#switches):

    1. Download [install.ps1](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.ps1)
        from the latest release.
    2. Right-click an empty spot of the folder that holds it and pick **Open in Terminal**
        (on Windows 10, hold ++shift++ and pick **Open PowerShell window here**). Run:

        ```powershell
        powershell -ExecutionPolicy Bypass -File install.ps1
        ```

    Then start the game. A **Mods** entry appears in the main menu.

=== ":fontawesome-brands-linux: Linux (Proton)"

    One line downloads the latest script and runs it:

    ```bash
    curl -fsSL https://get.proleak.org/install.sh | bash
    ```

    Or download [install.sh](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.sh)
    from the latest release and run it:

    ```bash
    bash install.sh
    ```

    It ends with the launch option to set, unless Steam already starts the game with it: in
    Steam, open the game's **Properties**, **General**, and set its launch options to:

    ```text
    WINEDLLOVERRIDES="winhttp=n,b" %command%
    ```

    The override makes Proton load BepInEx's `winhttp.dll` instead of its own. Start the game: a
    **Mods** entry appears in the main menu.

If the **Mods** entry does not show, see [Troubleshooting](troubleshooting.md).

## Switches

| [install.ps1](../install.ps1) | [install.sh](../install.sh) | Effect |
|---|---|---|
| `-Game DIR` | `--game DIR` | Game folder. Without it, the installer reads Steam's `libraryfolders.vdf`. |
| `-Version vX.Y.Z` | `--version vX.Y.Z` | Release to install. The default is the latest release. |
| `-Uninstall` | `--uninstall` | Remove the files the installer put in place. |
| `-Purge` | `--purge` | With uninstall: remove the whole `ProLeak` folder too. |

On Linux the one-line install takes the switches after `bash -s --`
(`curl -fsSL https://get.proleak.org/install.sh | bash -s -- --version v1.2.0`). On Windows they go
to the downloaded script.

## Updates

Each start of the game checks GitHub for a newer ProLeak release and for newer releases of the
plugins installed from the registry, and applies them before the main menu. Each return to the
main menu checks again (at most once a minute) and applies what it finds there. When GitHub does
not answer, ProLeak uses the answers it saved at the last check. A ProLeak update runs from the
next start: until then the Mods menu title reads "Mods (restart to finish the update)".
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

```tree
Legion TD 2/  the game folder
  winhttp.dll  BepInEx's loader (Doorstop), with `doorstop_config.ini` and `.doorstop_version`
  BepInEx/plugins/ProLeak/  ProLeak's assemblies, pythonnet and YamlDotNet
  ProLeak/
    python/  embeddable CPython 3.12 (Windows build)
    lib/proleak/  the Python API plugins import
    plugins/<id>/  your plugins
    config/
      proleak.yml  core settings and the disabled plugin list
      <id>.yml  the settings of each plugin
      cameras.json  the replay views' camera settings
      run-anyway.json  changed game parts the player runs anyway
    data/
      <id>/  files a plugin writes (`ctx.data_dir`)
      stream.json  port and token of the event stream, while it listens
      old-logs-asked.txt  when the game last asked to delete its old logs
    recordings/  the games ProLeak saved, to watch again
    logs/  `core.log` and `<id>.log`
    cache/registry.json  the last registry and release answers, used when GitHub does not answer
    cache/plugin-needs.json  what each plugin uses, from its source
    cache/solid/  the game's swords, shield and arrows made solid, once
    cache/friends-lobby.txt  the friend's lobby, joined again at start
    .installed  the list of installed files
```

The installer installs BepInEx only when `winhttp.dll` is missing. It records which files it
installed in `ProLeak/.installed`, so uninstalling removes BepInEx too when the installer
put it there, and leaves a BepInEx you installed yourself in place.

The installer also sets `HideManagerGameObject = true` in `BepInEx/config/BepInEx.cfg`, which
ProLeak needs to run alongside the game.

## Uninstalling

=== ":fontawesome-brands-windows: Windows"

    In PowerShell, in the folder that holds
    [install.ps1](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.ps1):

    ```powershell
    Set-ExecutionPolicy -Scope Process Bypass -Force
    .\install.ps1 -Uninstall  # (1)!
    .\install.ps1 -Uninstall -Purge  # (2)!
    ```

    1. Keeps `ProLeak/plugins` and `ProLeak/config`.
    2. Removes `ProLeak/` entirely.

=== ":fontawesome-brands-linux: Linux (Proton)"

    In the folder that holds
    [install.sh](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.sh):

    ```bash
    bash install.sh --uninstall  # (1)!
    bash install.sh --uninstall --purge  # (2)!
    ```

    1. Keeps `ProLeak/plugins` and `ProLeak/config`.
    2. Removes `ProLeak/` entirely.

    Then remove `WINEDLLOVERRIDES="winhttp=n,b"` from the game's launch options in Steam, unless
    a BepInEx you installed yourself stays. ProLeak Setup removes it for you: close Steam, run it
    and press **Remove ProLeak**.

Uninstalling puts `BepInEx.cfg` back as the installer found it. BepInEx's logs stay.
