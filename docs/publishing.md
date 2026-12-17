---
icon: material/package-up
---

# Publishing plugins

Players install plugins from the Mods tab in the Mods menu. It lists entries from the ProLeak
registry
([approved.json](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins/blob/main/approved.json)
in the organization's
[ProLeakApprovedPlugins](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins)
repository) and installs each plugin's latest approved commit. See [Plugins](plugins.md) for the
list. The registry tracks each approved version, commit and changelog, and stores each plugin in
`plugins/<id>` as a submodule pinned to its latest approved commit. Plugins manually copied into
`ProLeak/plugins/` still load and appear as "Not from the registry" in the Mods menu.

## Preparing a version

The examples publish plugin version 1.2.0. Replace `username` with your GitHub username and
`repo-name` with your repository name. Example `plugin.yml`:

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

Check these requirements for each version:

- [ ] The repository is public and belongs to your GitHub account (`username/repo-name`). Only
      the owner can request approval for it. Reviewers team members and ProLeakApprovedPlugins
      maintainers can request any repository.
- [ ] `plugin.yml` sits at the root of the repository.
- [ ] `id` combines `author` and the repository name in lowercase, replacing each consecutive
      group of non-alphanumeric characters with one `-`. For example, `username` and either
      `repo-name` or `Repo_Name` produce `username.repo-name`. The first approved version fixes
      the ID permanently, even if the repository or `author` changes. The `name` can change with
      any version.
- [ ] `update: github:` specifies the repository (`username/repo-name`), or is omitted.
- [ ] `icon` is a PNG or JPG in the repository (`icon.png`), up to 512 KB. If omitted, the Mods
      tab and plugin list use ProLeak's helmet.
- [ ] `proleak:` specifies the supported ProLeak version range (`">=0.1"`). ProLeak refuses
      installations and updates incompatible with its current version. The Mods tab displays the
      range.
- [ ] The commit is tagged with `v` followed by `version` (`v1.2.0` for `version: 1.2.0`). A
      GitHub release is optional. Never move or delete an approved version's tag. Updates are
      rejected until every approved tag points to its approved commit.

Tag the commit, push the tag and print the commit hash needed for the request:

```sh
git tag v1.2.0
git push origin v1.2.0
git rev-parse v1.2.0^{commit}
```

ProLeak downloads the source archive at the approved commit and extracts only the following
files from anywhere in the repository except `bundle`:

```text
plugin.yml  *.py  *.js  *.css  *.html
*.png  *.jpg  *.jpeg  *.svg  *.gif  *.webp  *.ogg  *.wav
```

All other files are skipped and logged. ProLeak rejects archives larger than 20 MB, containing
more than 2,000 entries, absolute paths, `..` path segments or links.

### The bundle folder

Place Unity assets (shaders, materials with `.meta` files, textures, models, prefabs and scenes)
in a `bundle` folder at the repository root, organized like a Unity project's `Assets` folder.
On approval, the registry builds the folder into a single bundle with Unity 2022.3.62f2,
compatible with the game's Unity version. It records the bundle's SHA-256 in `approved.json`.
ProLeak verifies the hash and installs it as `plugin.bundle` beside `plugin.yml`. The plugin
loads it with `assets.load_bundle("plugin.bundle")`. The folder must contain assets only;
scripts, DLLs and assembly definitions cause the build to fail.

`tools/build-bundle.sh <plugin folder>` in ProLeak builds the same bundle locally with the
registry's Unity editor version, for plugins imported in developer mode.

## Requesting approval

Open a [plugin approval request](https://github.com/LegionTD2-Modding/ProLeakApprovedPlugins/issues/new?template=plugin-approval.yml)
and fill in the form:

| Field | What to write | Example |
|---|---|---|
| Repository | The repository, as `owner/name` or its URL | `username/repo-name` |
| Commit | The full 40-character hash of the tagged commit | `3f9c2e7a1b8d4c6e0f5a9b2d7c1e8f4a6b3d0c92` |
| Version | The `version` in `plugin.yml` at that commit | `1.2.0` |
| Description | One line for the plugin list, at most 200 characters | `See the game through the eyes of any unit.` |
| What this version changes | What players see when the version installs. The first version may leave it empty | `- Add a key that switches to the next unit.` |
| Checklist | Tick both boxes | |

Keep the issue's automatically generated title. The bot assigns it and restores it if someone
changes it:

- before validation passes, the title uses the repository name:
  `Plugin: username/repo-name (temporary title)`
- after validation passes, it uses the `name` and `id` in `plugin.yml`:
  `Plugin: My plugin (username.repo-name)`
- after maintainer approval, it also includes the approved version:
  `Plugin: My plugin v1.0.0 (username.repo-name)`

Updates change the title only after maintainer approval. Any new `name` in `plugin.yml`,
including capitalization changes, then appears in the title.

The Mods menu uses the plugin name, author and icon from `plugin.yml` at the approved commit,
and the description from the request. Descriptions are plain text. Consecutive characters other
than letters, digits, spaces and `. , : ; ' " ! ? ( ) / % + -` are replaced with one space. The
bot applies the same rule to the plugin name in the issue and pull request.

Use the same issue for the plugin's first release and all updates. Each repository has one
request. The bot closes duplicate requests, labels them Duplicate and links to the original.
Continue using the original issue (reopen it if withdrawn). Closing the issue withdraws the
request, and reopening it resumes the request.

### Request handling

1. The bot immediately posts a status comment and keeps it updated with the current request
   status, plugin details and request history, with each entry linked to the relevant comment
   and pull request.
2. It validates the request against the checks below and lists any problems. Edit the initial
   issue description to fix them. The bot reads only that description. Issue comments do not
   change the request.
3. Once all checks pass, the bot opens a pull request in ProLeakApprovedPlugins with the plugin
   submodule at the requested commit and its entry in `approved.json`. It requests a review from
   the Reviewers team. Only the bot modifies git.
4. A maintainer decides in the pull request:
    - An approving review merges the pull request once registry checks pass. The plugin is
      listed, and the bot confirms it in the issue.
    - A review requesting changes keeps the pull request open. The bot copies the review and
      inline code comments to the issue, so the author does not need to open the pull request.
    - Closing the pull request or issue permanently rejects the request. The bot closes the
      other one and locks the issue. Previously listed plugins remain at their last approved
      version.

The bot checks that:

- the repository exists, is public, belongs to the requester (unless they are a reviewer or
  maintainer), and contains the commit
- the tag `v<version>` points at the commit
- `plugin.yml` at the commit is valid, its version matches the request, and its ID follows the
  naming rule above (or matches the registered ID for updates)
- the icon, when there is one, is a PNG or JPG of at most 512 KB
- the source archive meets ProLeak's installation limits
- no other request lists the same ID or repository
- the repository is the same one that first passed validation (renaming it is allowed)
- for updates: the repository matches the listing, the commit is new, the version is higher than
  the last approved version, the request includes a changelog, and every approved tag still
  points to its approved commit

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

Prepare the new version as above, then edit the original issue description with the new commit,
higher version and changelog.

| Field | Approved version | Update |
|---|---|---|
| Commit | `3f9c2e7a1b8d4c6e0f5a9b2d7c1e8f4a6b3d0c92` | `8b2e4d6f0a1c3e5b7d9f2a4c6e8b0d1f3a5c7e94` |
| Version | `1.2.0` | `1.3.0` |
| What this version changes | (empty) | `- Follow the unit's head when it turns.` |

The bot opens a new pull request. The maintainer reviews the changes between the two commits.

To change only the plugin list description, keep the approved commit and version and edit the
description. The resulting pull request is labeled Description change and updates only that
description.

Every edit to the issue description replaces the current request:

- If a pull request is open, the bot rebuilds it with the edited request. It becomes a draft if
  validation fails.
- Restoring the currently listed values cancels a pending change and closes its pull request.
- The repository must remain the one that first passed validation. Moving a plugin to another
  repository requires a new request.

### Reviewing a request

The bot labels each pull request New plugin, Plugin update or Description change.

Approvals are ignored while changes are required, on draft pull requests or on commits older
than the current pull request head. The bot explains why in the pull request.

Each pull request is based on the current registry. When another plugin is merged first, the bot
rebuilds all pending pull requests on the updated registry and validates their requests again.
An approval applies only to the reviewed commit. Approvals from before a rebuild or for a pull
request based on an outdated registry do not merge. The bot requests another review.

## Updates

Updates apply before the main menu at startup and on each return to the main menu. ProLeak
updates itself first if a newer signed release is available. That update requires a restart, so
plugin updates wait until then. ProLeak then updates registry plugins whose latest approved
version is newer and compatible with the current ProLeak version. It unloads each plugin,
replaces its files with the approved commit and loads it again. Incompatible plugins keep their
current version, and the Mods menu shows the required ProLeak version.

Each successful update displays a green card in the main menu. Plugin cards show the approved
release notes. The ProLeak card requests a restart and provides a button to close and reopen the
game. If the new version fails to load (invalid `plugin.yml` or an exception in `on_load`),
ProLeak restores and reloads the previous version and displays the reason. The plugin's Mods
menu entry offers "Update to x.y.z" to retry.

Installation and updates preserve plugin settings (`ProLeak/config/<id>.yml`) and data files in
`ProLeak/data/<id>/`.

ProLeak caches the registry and each plugin's `plugin.yml` in `ProLeak/cache/registry.json`.
Every check asks GitHub whether the registry changed, so players receive approved versions at
the next startup or return to the main menu. GitHub's cached `approved.json` can lag up to five
minutes after approval.

## Testing an install locally

With `dev: true` in `ProLeak/config/proleak.yml`, use three additional keys to load files
locally instead of from GitHub:

```yaml
dev: true
authority: file:///home/me/registry/authority.json
releases: /home/me/releases
release_key: /home/me/test-release.pem
```

`authority` specifies a file containing the registry URL in the format of
[authority/authority.json](https://github.com/LegionTD2-Modding/.github/blob/main/authority/authority.json).
In developer mode, the URL can use `file://`. Its `donors` key points to the donors file
([authority/donors.json](https://github.com/LegionTD2-Modding/.github/blob/main/authority/donors.json)).
Each entry contains a player and a game animation (only the `.webm` filename from
`hud/videos/animations/`), displayed on their loading screen name card. `releases` specifies a
folder containing a subfolder per repository, `<owner>/<name>/`. For each approved plugin
commit, it contains `<commit>/plugin.yml`, the icon under `<commit>/`, and `<commit>.zip` with
the source archive. For ProLeak itself, it contains a `release.json` matching the latest release
response from the GitHub API, with download URLs that may use `file://`. `release_key` specifies
an additional trusted PEM public key for ProLeak updates, allowing installation of locally
signed ProLeak releases. Outside developer mode, ProLeak ignores these keys and logs a warning.
