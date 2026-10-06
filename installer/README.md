# ProLeak installer

The installer of [ProLeak](https://github.com/LegionTD2-Modding/ProLeak), the mod loader for
Legion TD 2, in three forms: a Microsoft Store package (MSIX), `ProLeakSetup.exe` for Windows and
`ProLeakSetup-x86_64.AppImage` for Linux. The `.exe` and the AppImage keep these names in every
release and are not signed.

It is one window, with ProLeak's animated logo, which plays while it works. It finds Legion TD 2
through Steam (on Linux in its native, older and Flatpak folders), or lets the player choose its
folder, then:

- without ProLeak, installs ProLeak's latest release, downloaded from GitHub and checked against
  its `SHA256SUMS`, with the BepInEx 5 that release pins in its `install.ps1`, checked against the
  pinned sum;
- with ProLeak, updates it when a newer release is out, or removes it.

Installing puts BepInEx in the game folder when it has no `winhttp.dll` yet, sets
`HideManagerGameObject = true` in `BepInEx/config/BepInEx.cfg`, replaces `BepInEx/plugins/ProLeak`,
`ProLeak/lib` and `ProLeak/python` with the release's, and lists every file it put in place in
`ProLeak/.installed`. The player's plugins (`ProLeak/plugins`) and settings (`ProLeak/config`)
stay. Removing takes away what the installer put in place, BepInEx too when it came from the
installer, puts `BepInEx.cfg` back as it was, and on request deletes the plugins and settings as
well. The installer does nothing while the game runs. On Linux it shows the launch option Proton
needs to load BepInEx (`WINEDLLOVERRIDES="winhttp=n,b" %command%`).

The Store package also carries the ProLeak release that was latest when it was built, with
BepInEx, and installs it when GitHub cannot be reached.

Each release of this repository is built by the **Installers** workflow, run by hand with the
release's tag: it builds the `.exe` and the AppImage and publishes them as that release. The
Store package is built with `tools/build.sh msix` and is not part of a release.

The `gh-pages` branch is the site at https://get.proleak.org/, which serves the install scripts
of ProLeak's latest release (`install.sh`, `install.ps1`). ProLeak's release workflow writes it
for each release; nothing else should.

| Part | What it is |
|---|---|
| [src/ProLeakSetup.Core](src/ProLeakSetup.Core) | Finding the game, downloading and checking a release, installing and removing. |
| [src/ProLeakSetup](src/ProLeakSetup) | The window (Avalonia). |
| [package](package) | The MSIX manifest and the logos. |
| [tools/build.sh](tools/build.sh) | Builds each form. |
| [tests/ProLeakSetup.Tests](tests/ProLeakSetup.Tests) | Installing into and removing from a stand-in game folder, and the downloads. |
