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

The examples on this page publish version 1.2.0 of one plugin. Replace `username` with your
GitHub account and `repo-name` with the repository's name. The plugin's `plugin.yml`:

```yaml
id: username.repo-name
name: My plugin
version: 1.2.0
author: username
description: See the game through the eyes of any unit.
proleak: ">=0.1"
icon: icon.png
update:
  github: username/repo-name
```

Check each of these for every version:

- [ ] The repository is public and belongs to your own GitHub account
      (`username/repo-name`). Only its owner can request it (or a member of the Reviewers team,
      or a maintainer of ProLeakApprovedPlugins, who may request any repository).
- [ ] `plugin.yml` sits at the root of the repository.
- [ ] `id` is your `author` and the repository's name, lowercased, with each run of characters
      other than letters and digits turned into one `-`: `username` and `repo-name` give
      `username.repo-name`, and so does a repository named `Repo_Name`. The first approved
      version fixes the id: later versions keep it, even after you rename the repository or
      change `author`. The `name` may change in any version.
- [ ] `update: github:` names the repository (`username/repo-name`), or is left out.
- [ ] `icon` is a PNG or JPG of at most 512 KB in the repository (`icon.png`), or is left out:
      the Mods tab and the plugin list then show ProLeak's helmet.
- [ ] `proleak:` is the range of ProLeak versions the plugin works with (`">=0.1"`). ProLeak
      refuses to install or update a plugin whose range excludes the running version, and the
      Mods tab shows the range.
- [ ] The commit carries the tag `v` followed by `version`: `v1.2.0` for `version: 1.2.0`. A
      GitHub release is not needed. Never move or delete a tag once its version is approved: an
      update is refused until every approved tag points at its approved commit again.

Tag the commit, push the tag and print the hash the request asks for:

```sh
git tag v1.2.0
git push origin v1.2.0
git rev-parse v1.2.0^{commit}
```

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
and fill in the form:

| Field | What to write | Example |
|---|---|---|
| Repository | The repository, as `owner/name` or its URL | `username/repo-name` |
| Commit | The full 40-character hash of the tagged commit | `3f9c2e7a1b8d4c6e0f5a9b2d7c1e8f4a6b3d0c92` |
| Version | The `version` in `plugin.yml` at that commit | `1.2.0` |
| Description | One line for the plugin list, at most 200 characters | `See the game through the eyes of any unit.` |
| What this version changes | What players see when the version installs; the first version may leave it empty | `- Add a key that switches to the next unit.` |
| Checklist | Tick both boxes | |

Leave the issue's title as GitHub fills it in. The bot names the issue and puts its title back
whenever someone changes it:

- until the request passes, after the repository: `Plugin: username/repo-name (temporary title)`;
- once it passes, after the `name` and `id` in `plugin.yml`: `Plugin: My plugin (username.repo-name)`;
- once a maintainer approves it, after the approved version too: `Plugin: My plugin v1.0.0 (username.repo-name)`.

An update changes the title only when a maintainer approves it. A new `name` in `plugin.yml`,
even one that only changes case, shows in the title from then on.

The Mods menu shows the plugin's name, author and icon from `plugin.yml` at the approved commit,
and the description from the request. The description is plain text: each run of characters
other than letters, digits, spaces and `. , : ; ' " ! ? ( ) / % + -` becomes one space. The bot
writes the plugin's name the same way in the issue and the pull request.

Keep the issue for the plugin's whole life: its first version and every later update go
through it. Each repository has one request. The bot closes a second request for the same
repository, labels it Duplicate and points to the first; continue there (if you withdrew it,
reopen it). Closing the issue yourself withdraws the request; reopening it takes it up again.

### What the bot does

1. It answers at once with a status comment and keeps it up to date: where the request stands,
   the plugin, and the history of the request, each line linked to the comment and the pull
   request it concerns.
2. It checks the request (see the list below). When a check fails, it lists the problems; edit
   the first post to fix them. The bot reads only the first post: comments on the issue are for
   people and change nothing.
3. When every check passes, it opens a pull request in ProLeakApprovedPlugins that adds the
   plugin's submodule at the commit and its entry in `approved.json`, and asks the Reviewers
   team to review it. Only the bot touches git.
4. A maintainer decides in the pull request:
    - An approving review merges it once the registry check passes. The plugin is listed, and
      the bot says so in the issue.
    - A review that requests changes leaves the pull request open. The bot copies the review
      and its comments on lines of code into the issue, so you never have to open the pull
      request.
    - Closing the pull request, or the issue, rejects the request for good: the bot closes the
      other one and locks the issue. A plugin that was already listed stays at its last
      approved version.

The bot checks that:

- the repository exists, is public and belongs to the account that opened the request (unless
  that account is a reviewer or a maintainer), and the commit is in it;
- the tag `v<version>` points at the commit;
- `plugin.yml` at the commit is valid, its version is the requested one and its id follows the
  rule above (for an update, the id is the listed one);
- the icon, when there is one, is a PNG or JPG of at most 512 KB;
- the source archive passes the limits ProLeak installs with;
- no other request lists the same id or repository;
- the repository is the one the request first passed with (a renamed repository still counts
  as the same one);
- for an update: the repository is the listed one, the commit is new, the version is higher
  than the last approved one, the request says what it changes, and every approved version's
  tag still points at its approved commit.

| Issue label | Meaning |
|---|---|
| Pending review | the plugin's pull request waits for a maintainer |
| Approved | the plugin is listed |
| Update pending review | with Approved: an update's pull request waits for a maintainer |
| Changes required | a check failed, or a maintainer asked for changes |
| Unapproved | a maintainer closed the request: the decision is final |
| Withdrawn | the author closed the request |
| Duplicate | the repository already has a request: the bot closed this one |

### Updating a plugin

Prepare the new version as above, then edit the first post of the issue: set the new commit,
the higher version and what it changes.

| Field | Approved version | Update |
|---|---|---|
| Commit | `3f9c2e7a1b8d4c6e0f5a9b2d7c1e8f4a6b3d0c92` | `8b2e4d6f0a1c3e5b7d9f2a4c6e8b0d1f3a5c7e94` |
| Version | `1.2.0` | `1.3.0` |
| What this version changes | (empty) | `- Follow the unit's head when it turns.` |

The bot opens a new pull request, and the maintainer reviews the difference between the two
commits.

To change only the line in the plugin list, keep the approved commit and version and edit the
description. Its pull request, labelled Description change, changes only the listed
description.

The bot reads every edit of the first post as the new request:

- While a pull request is open, the bot rebuilds it from the edit, and makes it a draft while
  the edit fails a check.
- An edit back to exactly what is listed drops a pending change and closes its pull request.
- The repository stays the one the request first passed with. A plugin that moves to another
  repository needs a new request.

### Reviewing a request

The bot labels each pull request New plugin, Plugin update or Description change.

An approval given while the author owes changes, on a draft, or on a commit older than the
pull request's head merges nothing; the bot says so in the pull request.

Each pull request is built on the registry as it stands. When another plugin merges first, the
bot rebuilds every pull request still waiting for review on the updated registry (and checks
its request again). An approval covers the commit it saw: one given before a rebuild, or of a
pull request the registry has moved past, merges nothing, and the bot asks for a new review.

## Updates

Each start of the game applies updates before the main menu, and each return to the main menu
applies the updates approved since. ProLeak updates itself first when a newer signed release exists;
that update takes effect at the next launch, so plugin updates wait for it. Then every plugin
installed from the registry whose latest approved version is newer and fits the running ProLeak
updates: ProLeak unloads it, swaps in the files of the approved commit and loads them. A plugin
whose new version needs a newer ProLeak keeps its current version, and the Mods menu says which
ProLeak it needs.

Each applied update shows one card in the main menu, in green. A plugin's card carries the notes
approved for that version. ProLeak's card says to restart the game and has a button that quits
the game and starts it again. If a new version fails to load
(its `plugin.yml` is refused or `on_load` raises), ProLeak puts the previous files back, loads
them again and shows the reason; the plugin's entry in the Mods menu then offers
"Update to x.y.z" to try again.

Installs and updates leave the plugin's settings (`ProLeak/config/<id>.yml`) and its files in
`ProLeak/data/<id>/` alone.

ProLeak saves the registry and each plugin's `plugin.yml` in `ProLeak/cache/registry.json`. Each
check asks GitHub whether the registry changed, so an approved version reaches a player at their
next start or return to the main menu. GitHub serves `approved.json` from a cache that can lag up
to five minutes behind the approval.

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
