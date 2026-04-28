---
icon: material/package-up
---

# Publishing plugins

Players install plugins from the Mods tab of the Mods menu. The tab lists the plugins of
the ProLeak registry,
[approved.json](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins/blob/main/approved.json)
in the organization's [ProLeakApprovedPlugins](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins)
repository, and installs the latest approved version of each one at its approved commit;
[Plugins](plugins.md) lists them. The registry keeps every version a plugin has gone through
(its commit, its version and what it changes), and each plugin sits in `plugins/<id>` as a
submodule pinned to its latest approved commit. A plugin copied into `ProLeak/plugins/` by hand
still loads; the Mods menu marks it "Not from the registry".

## Preparing a version

Check each of these for every version:

- [ ] Keep `plugin.yml` at the root of the repository. The repository must be public and belong
      to your own GitHub account: only its owner can request it (or a member of the Reviewers
      team, or a maintainer of ProLeakApprovedPlugins, who may request any repository).
- [ ] Set `id` to your `author` and the repository's name, lowercased, with each run of characters
      other than letters and digits turned into one `-`: author `kidev` and repository
      `Unit-POV` give `kidev.unit-pov`.
- [ ] Set `update: github: owner/repo` to the repository, or leave it out.
- [ ] Give it an `icon` (a PNG or JPG of at most 512 KB in the repository), or leave it out:
      the Mods tab and the plugin list then show ProLeak's helmet.
- [ ] Set the `proleak:` range to the ProLeak versions the plugin works with. ProLeak refuses to
      install or update a plugin whose range excludes the running version, and the Mods tab
      shows the range.
- [ ] Tag the commit `v` followed by the `version` in `plugin.yml`: `v1.2.0` for `version:
      1.2.0`. A GitHub release is not needed. Never move or delete a tag once its version is
      approved: an update is refused until every approved tag points at its approved commit again.

ProLeak downloads the repository's source archive at the approved commit and extracts only
these files, anywhere in the tree:

```text
plugin.yml  *.py  *.js  *.css  *.json  *.yml  *.yaml  *.txt  *.md
*.png  *.jpg  *.jpeg  *.ogg  *.wav
```

Every other file is skipped and named in the log. An archive larger than 20 MB, with more
than 2,000 entries, or with an absolute path, a `..` segment or a link is refused.

## Getting listed

Open a pull request against
[approved.json](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins/blob/main/approved.json)
that adds one entry:

```json
{
  "id": "my.wave-toast",
  "repo": "me/ltd2-wave-toast",
  "description": "Says what each wave is and how your value compares."
}
```

`id` must equal the id in `plugin.yml`, and `repo` is the GitHub `owner/name`. Each id and
each repository appears once. The repository's CI checks the file with ProLeak's own parser,
so a malformed entry fails before players see it.

## Updates

Each start of the game applies updates before the main menu. ProLeak updates itself first
when a newer signed release exists; that update takes effect at the next launch, so plugin
updates wait for it. Then every plugin installed from the registry whose latest approved
version is newer and fits the running ProLeak updates: ProLeak unloads it, swaps in the files
of the approved commit and loads them. A plugin whose new version needs a newer ProLeak keeps
its current version, and the Mods menu says which ProLeak it needs.

Each applied update shows one card in the main menu, in green, with the notes approved for that
version (for ProLeak, the first paragraph of its release notes). If a new version fails to load
(its `plugin.yml` is refused or `on_load` raises), ProLeak puts the previous files back, loads
them again and shows the reason; the plugin's entry in the Mods menu then offers
"Update to x.y.z" to try again.

Installs and updates leave the plugin's settings (`ProLeak/config/<id>.yml`) and its files in
`ProLeak/data/<id>/` alone.

ProLeak keeps the registry and each plugin's `plugin.yml` for an hour in
`ProLeak/cache/registry.json`.

## Testing an install locally

With `dev: true` in `ProLeak/config/proleak.yml`, three more keys point ProLeak at local files
instead of GitHub:

```yaml
dev: true
authority: file:///home/me/registry/authority.json
releases: /home/me/releases
release_key: /home/me/test-release.pem
```

`authority` names the file that holds the registry's URL, in the same format as
[authority/authority.json](https://github.com/LegionTD2-Modding/.github/blob/main/authority/authority.json);
in dev mode that URL may also be
`file://`. Its `donors` key links to the donors file
([authority/donors.json](https://github.com/LegionTD2-Modding/.github/blob/main/authority/donors.json)):
each entry names a player and one of the game's animations (a `.webm` file name of the game's
`hud/videos/animations/` folder, and nothing else), which their name card wears on loading
screens. `releases` is a folder with one subfolder per repository, `<owner>/<name>/`. For a
plugin, it holds `<commit>/plugin.yml` (and the icon under `<commit>/`) and the source archive
`<commit>.zip` for each approved commit the registry lists. For ProLeak itself, it holds the
`release.json` that the GitHub API would return for the latest release, whose download URLs may
be `file://`. `release_key` names a PEM public key that ProLeak trusts for its own updates
besides the built-in ones, so a locally signed ProLeak release can be installed. Outside dev
mode these keys are ignored, with a warning in the log.
