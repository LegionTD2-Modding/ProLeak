---
icon: material/download
---

# Installing

ProLeak runs on BepInEx 5. Both installation methods locate the game through Steam and install
BepInEx and the latest ProLeak release in the game folder. Run the installer again to upgrade an
existing installation.

## Automatic install

ProLeak Setup locates the game and installs ProLeak from a single window. Run it again to update
or uninstall ProLeak. Both installers are unsigned.

=== ":fontawesome-brands-windows: Windows"

    1. Download [ProLeakSetup.exe](https://github.com/LegionTD2-Modding/ProLeak/releases/latest){ data-pl-setup="windows" }
        and run it.
    2. Start the game. A **Mods** entry appears in the main menu.

=== ":fontawesome-brands-linux: Linux (Proton)"

    1. Close Steam.
    2. Download [ProLeakSetup-x86_64.AppImage](https://github.com/LegionTD2-Modding/ProLeak/releases/latest){ data-pl-setup="linux" },
        make it executable (with `chmod +x` or the file's **Properties**) and run it. The
        installer adds the following Steam launch option:

        ```text
        WINEDLLOVERRIDES="winhttp=n,b" %command%
        ```

        The override makes Proton load BepInEx's `winhttp.dll` instead of its own. Steam saves
        its settings when it closes, so the installer waits for Steam to exit before installing,
        updating or removing ProLeak. Uninstalling ProLeak also removes the option unless you
        keep your own BepInEx installation.

    3. Start the game. A **Mods** entry appears in the main menu.

## Manual install

The install scripts perform the same installation from a terminal. They verify every download
against its SHA-256 checksum and require no additional software.

=== ":fontawesome-brands-windows: Windows"

    Run this command in PowerShell or Command Prompt to download and execute the latest script:

    ```powershell
    powershell -c "irm https://get.proleak.org/install.ps1 | iex"
    ```

    Or download the script, which also accepts the [switches](#switches):

    1. Download [install.ps1](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.ps1)
        from the latest release.
    2. In the download folder, right-click an empty area and select **Open in Terminal** (on
        Windows 10, hold ++shift++ and select **Open PowerShell window here**). Run:

        ```powershell
        powershell -ExecutionPolicy Bypass -File install.ps1
        ```

    Then start the game. A **Mods** entry appears in the main menu.

=== ":fontawesome-brands-linux: Linux (Proton)"

    Run this command to download and execute the latest script:

    ```bash
    curl -fsSL https://get.proleak.org/install.sh | bash
    ```

    Or download [install.sh](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.sh)
    from the latest release and run it:

    ```bash
    bash install.sh
    ```

    The script displays the required launch option unless Steam already uses it. In Steam, open
    the game's **Properties**, then **General**, and set the launch options to:

    ```text
    WINEDLLOVERRIDES="winhttp=n,b" %command%
    ```

    The override makes Proton load BepInEx's `winhttp.dll` instead of its own. Start the game. A
    **Mods** entry appears in the main menu.

If the **Mods** entry does not show, see [Troubleshooting](troubleshooting.md).

## Switches

| [install.ps1](../install.ps1) | [install.sh](../install.sh) | Effect |
|---|---|---|
| `-Game DIR` | `--game DIR` | Game folder. Without it, the installer reads Steam's `libraryfolders.vdf`. |
| `-Version vX.Y.Z` | `--version vX.Y.Z` | Release to install. The default is the latest release. |
| `-Uninstall` | `--uninstall` | Remove the files added by the installer. |
| `-Purge` | `--purge` | With uninstall: also remove the entire `ProLeak` folder. |

On Linux, pass switches to the one-line install after `bash -s --`
(`curl -fsSL https://get.proleak.org/install.sh | bash -s -- --version v1.2.0`). On Windows, pass
them to the downloaded script.

## Updates

At startup, ProLeak checks GitHub for updates to itself and installed registry plugins. It
installs available updates before the main menu opens. It checks again whenever you return to
the main menu, at most once per minute. If GitHub is unavailable, ProLeak uses the cached
results from its last check.

ProLeak updates take effect on the next startup. Until then, the Mods menu title reads "Mods
(restart to finish the update)". If an update fails, it reads "Mods (ProLeak x.y.z available)".
The last tab (the ProLeak logo) shows a link to the release notes, the error and an
**Update ProLeak** button to retry.

!!! info "What an update checks and keeps"

    ProLeak accepts only releases signed with a ProLeak release key, and verifies every download
    against its checksum. Updates replace only ProLeak's own files. Plugins, settings, data and
    logs remain unchanged. If an update fails during installation, ProLeak restores the original
    files.

Plugin updates are covered in [Publishing plugins](publishing.md#updates).

## File layout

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
      run-anyway.json  changed game parts you chose to run anyway
    data/
      <id>/  files a plugin writes (`ctx.data_dir`)
      stream.json  port and token of the event stream, while it listens
      old-logs-asked.txt  when the game last asked to delete its old logs
    recordings/  the games ProLeak saved, to watch again
    logs/  `core.log` and `<id>.log`
    cache/registry.json  the last registry and release answers, used when GitHub does not answer
    cache/plugin-needs.json  what each plugin uses, from its source
    cache/solid/  solid copies of the game's swords, shield and arrows, made once
    cache/friends-lobby.txt  the friend's lobby to join again at start
    .installed  the list of installed files
```

The installer adds BepInEx only if `winhttp.dll` is missing. `ProLeak/.installed` lists the
installed files. Uninstalling removes BepInEx only if the ProLeak installer added it, preserving
your own BepInEx installation.

The installer also sets `HideManagerGameObject = true` in `BepInEx/config/BepInEx.cfg`. ProLeak
needs this setting to run alongside the game.

## Uninstalling

=== ":fontawesome-brands-windows: Windows"

    In PowerShell, from the folder containing
    [install.ps1](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.ps1):

    ```powershell
    Set-ExecutionPolicy -Scope Process Bypass -Force
    .\install.ps1 -Uninstall  # (1)!
    .\install.ps1 -Uninstall -Purge  # (2)!
    ```

    1. Keeps `ProLeak/plugins` and `ProLeak/config`.
    2. Removes `ProLeak/` entirely.

=== ":fontawesome-brands-linux: Linux (Proton)"

    From the folder containing
    [install.sh](https://github.com/LegionTD2-Modding/ProLeak/releases/latest/download/install.sh):

    ```bash
    bash install.sh --uninstall  # (1)!
    bash install.sh --uninstall --purge  # (2)!
    ```

    1. Keeps `ProLeak/plugins` and `ProLeak/config`.
    2. Removes `ProLeak/` entirely.

    Remove `WINEDLLOVERRIDES="winhttp=n,b"` from the game's Steam launch options unless you keep
    your own BepInEx installation. ProLeak Setup removes it automatically: close Steam, run the
    setup and press **Remove ProLeak**.

Uninstalling restores the original `BepInEx.cfg` and keeps BepInEx's logs.
