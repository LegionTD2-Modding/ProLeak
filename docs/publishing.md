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
these files, anywhere in the tree but the `bundle` folder:

```text
plugin.yml  *.py  *.js  *.css  *.html
*.png  *.jpg  *.jpeg  *.svg  *.gif  *.webp  *.ogg  *.wav
```

Every other file is skipped and named in the log. An archive larger than 20 MB, with more
than 2,000 entries, or with an absolute path, a `..` segment or a link is refused.

### The bundle folder

A plugin's Unity assets (shaders, materials with their `.meta` files, textures, models,
prefabs, scenes) go in a `bundle` folder at the root of its repository, laid out as a Unity
project's `Assets` folder. When it approves a version, the registry builds that folder into
one bundle with Unity 2022.3.62f2 (its bundles load in the game's own Unity) and records the
bundle's SHA-256 in `approved.json`. ProLeak installs it as `plugin.bundle` beside the
plugin's `plugin.yml`, after checking the hash, and the plugin loads it with
`assets.load_bundle("plugin.bundle")`. The folder holds assets only: a script, a DLL or an
assembly definition in it refuses the build.

`tools/build-bundle.sh <plugin folder>` in ProLeak builds the same bundle on your computer, with
the Unity editor the registry uses, for a plugin imported in developer mode.

## Requesting approval

Open a [plugin approval request](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins/issues/new?template=plugin-approval.yml)
and fill in the form: the repository, the full commit hash, the version, a one-line
description, and what the version changes (players see it when the version installs; the
first version may leave it empty). That issue is the plugin's request for good: the first
version and every update after it go through it.

Each repository has one request, opened by its owner (or by a reviewer or a maintainer). The bot
closes a second request for a repository that already has one, labels it Duplicate and points to the
first; continue there (if you withdrew it, reopen it).

The description is plain text: each run of characters other than letters, digits, spaces and
`. , : ; ' " ! ? ( ) / % + -` becomes one space. The bot writes the plugin's name the same way
in the issue and the pull request.

The bot answers at once with a status comment, which it keeps up to date: where the request
stands, the plugin, and the history of everything that happened to it, each line linked to
the comment and the pull request it concerns. It checks the request first:

- the repository exists, is public and belongs to the account that opened the request (unless
  that account is a reviewer or a maintainer), and the commit is in it;
- the tag `v<version>` points at the commit;
- `plugin.yml` at the commit is valid, its version is the requested one and its id follows the
  rule above;
- the icon, when there is one, is a PNG or JPG of at most 512 KB;
- the source archive passes the limits ProLeak installs with;
- the id and the repository are not listed for another request;
- the repository is the one the request first passed with (a renamed repository still counts
  as the same one);
- for an update: the repository is the listed one, the commit is new, the version is higher
  than the last approved one, the request says what it changes, and every approved version's
  tag still points at its approved commit.

When a check fails, the bot lists the problems and opens no pull request until the request
passes. When every check passes, it opens a pull request in ProLeakApprovedPlugins that adds
the plugin's submodule at the commit and its entry in `approved.json`, and asks the Reviewers
team to review it. Only the bot touches git.

| Issue label | Meaning |
|---|---|
| Pending review | the plugin's pull request waits for a maintainer |
| Approved | the plugin is listed |
| Update pending review | with Approved: an update's pull request waits for a maintainer |
| Changes required | a check failed, or a maintainer asked for changes |
| Unapproved | a maintainer closed the request: the decision is final |
| Withdrawn | the author closed the request |
| Duplicate | the repository already has a request: the bot closed this one |

The pull request carries New plugin, Plugin update or Description change.

A maintainer decides in the pull request:

- An approving review merges it once the registry check passes. The plugin is listed, and the
  bot says so in the issue.
- A review that requests changes leaves the pull request open; the bot copies the review and
  its comments on lines of code into the issue, so the author never has to open the pull
  request.
- Closing the pull request, or the issue, rejects the request for good: the bot closes the
  other one and locks the issue. A plugin that was already listed stays at its last approved
  version.

An approval given while the author owes changes, on a draft, or on a commit older than the
pull request's head merges nothing; the bot says so in the pull request.

Each pull request is built on the registry as it stands. When another plugin merges first, the
bot rebuilds every pull request still waiting for review on the updated registry (and checks
its request again). An approval covers the commit it saw: one given before a rebuild, or of a
pull request the registry has moved past, merges nothing, and the bot asks for a new review.

Closing the issue yourself withdraws the request; reopening it takes it up again.

### Changing a request, and updating a plugin

Edit the first post of the issue; the bot reads every edit as the new request. While a pull
request is open, the bot rebuilds it from the edit (and makes it a draft while the edit fails a
check). The repository stays the one the request first passed with; a plugin that moves to
another repository needs a new request.

Once a version is approved, the next edit with a new commit, a higher version and what it
changes is an update request: the bot opens a new pull request, and the maintainer reviews the
difference between the two commits. An edit that keeps the approved commit and version but
changes the description is a description change: its pull request, labelled Description
change, changes only the listed description. An edit back to exactly what is listed drops a
pending change and closes its pull request.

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
in dev mode that URL may also be `file://`. Its `donors` key links to the donors file
([authority/donors.json](https://github.com/LegionTD2-Modding/.github/blob/main/authority/donors.json)):
each entry names a player and one of the game's animations (a `.webm` file name of the game's
`hud/videos/animations/` folder, and nothing else), which their name card wears on loading screens.
`releases` is a folder with one subfolder per repository, `<owner>/<name>/`. For a plugin, it holds
`<commit>/plugin.yml` (and the icon under `<commit>/`) and the source archive `<commit>.zip` for
each approved commit the registry lists. For ProLeak itself, it holds the `release.json` that the
GitHub API would return for the latest release, whose download URLs may be `file://`. `release_key`
names a PEM public key that ProLeak trusts for its own updates besides the built-in ones, so a
locally signed ProLeak release can be installed. Outside dev mode these keys are ignored, with a
warning in the log.
