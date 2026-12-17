"""MkDocs hook: a link that leaves docs/ points at the file on GitHub, at the ref being built, the
API pages are rendered from the docstrings (tools/apidoc.py), and the site's logo comes from the
game UI's (ui/)."""
import html
import json
import logging
import math
import os
import pathlib
import posixpath
import re

# The image's alt text is captured so the image can be rewritten whole; a link needs only its target.
_LINK = re.compile(r"(?:!\[([^\]]*))?\]\(([^)\s]+)\)")
_ROOT = pathlib.Path(__file__).resolve().parent.parent
# MkDocs counts warnings from its own loggers, so strict mode fails on them.
_LOG = logging.getLogger("mkdocs.plugins.proleak_links")


class _DevToolsProbe(logging.Filter):
    """Chrome's developer tools ask every local server for this file; the preview server has none."""

    PATH = "/.well-known/appspecific/com.chrome.devtools.json"

    def filter(self, record):
        return self.PATH not in record.getMessage()


logging.getLogger("mkdocs.livereload").addFilter(_DevToolsProbe())
# The site's images by their path on the site, from the files the game UI draws.
IMAGES = {"images/emblem.svg": "ui/bot-base.svg", "images/proleak-logo.svg": "ui/proleak-logo.svg",
          "images/mode-card.svg": "ui/mode-card.svg"}
# The picture of a plugin without an icon: ProLeak's helmet, as the Mods menu shows it.
HELMET = "images/emblem.svg"
# The header's logo: the animated logo's emblem alone, in its square.
ANIMATED_EMBLEM = "images/emblem-animated.svg"
_EMBLEM_BOX = 'viewBox="-8.5 4 124 124" width="124" height="124"'


# The browser tab's icon: the helmet filled with the logo's orange, outlined dark, without its
# shadow, in a square that it fills.
FAVICON = "images/favicon.svg"
_FAVICON_BOX = 'viewBox="-1 8 112 112" width="112" height="112"'


def favicon(helmet):
    """ui/bot-base.svg as the tab's icon, which must stand out at 16 pixels on any tab colour."""
    head = re.search(r'viewBox="[^"]*" width="\d+" height="\d+"', helmet)
    shadow = re.search(r'<g transform="translate\(1\.2 1\.2\)"[^>]*>.*?</g>\n?', helmet, re.S)
    if head is None or shadow is None or 'fill="#5d6772"' not in helmet:
        raise ValueError("ui/bot-base.svg no longer has the size, shadow and steel parts the favicon is made from")
    out = helmet[:head.start()] + _FAVICON_BOX + helmet[head.end():shadow.start()] + helmet[shadow.end():]
    return (out.replace('fill="#5d6772"', 'fill="#f39321"')
               .replace('stroke="#eef1f4" stroke-width="1.5"', 'stroke="#2b3037" stroke-width="2.6"'))


def animated_emblem(logo):
    """ui/proleak-logo.svg cut to its emblem: the wordmark falls outside the square."""
    head = re.search(r'viewBox="[^"]*" width="\d+" height="\d+"', logo)
    if head is None:
        raise ValueError("ui/proleak-logo.svg has no viewBox, width and height to cut the emblem from")
    return logo[:head.start()] + _EMBLEM_BOX + logo[head.end():]


def rewrite(markdown, page_path, repo, ref, images=None):
    """Rewrite the links of the page at ``page_path`` (relative to docs/) that resolve outside docs/.

    ``images`` maps a repository file to its path on the site: an image of it is shown from there.
    """
    base = posixpath.dirname(page_path)
    served = {source: uri for uri, source in (images or {}).items()}

    def fix(match):
        alt, target = match.groups()
        if "://" in target or target.startswith(("#", "/", "mailto:")):
            return match.group(0)
        path, _, anchor = target.partition("#")
        resolved = posixpath.normpath(posixpath.join("docs", base, path))
        if resolved == "docs" or resolved.startswith("docs/"):
            return match.group(0)
        if not (_ROOT / resolved).exists():
            _LOG.warning("%s links to %s, which is not in the repository", page_path, resolved)
        # An image is shown from the file itself, a link opens the file's page.
        if alt is not None and resolved in served:
            return f"![{alt}]({posixpath.relpath(served[resolved], base or '.')})"
        if alt is not None:
            return f"![{alt}](https://raw.githubusercontent.com/{repo}/{ref}/{resolved})"
        url = f"https://github.com/{repo}/blob/{ref}/{resolved}"
        return f"]({url}#{anchor})" if anchor else f"]({url})"

    return _LINK.sub(fix, markdown)


# A placeholder for a value read from the game's code: <!-- game-table NAME -->.
_GAME_TABLE = re.compile(r"<!-- game-table ([a-z_]+) -->")
_MAPS = {"legiontd2": "the classic map", "legiontd2_2v2": "the 2v2 map"}


def _number(value):
    return f"{value:g}" if isinstance(value, float) else str(value)


def _names(units):
    names = [u["name"] for u in units]
    return names[0] if len(names) == 1 else ", ".join(names[:-1]) + " and " + names[-1]


def _skip_condition(rule):
    parts = []
    if rule.get("map"):
        parts.append("on " + _MAPS.get(rule["map"], rule["map"]))
    if rule.get("elo_below") is not None:
        parts.append(f"under {rule['elo_below']} Elo")
    if rule.get("playstyle"):
        parts.append(f"for {rule['playstyle']}")
    return ", ".join(parts) or "always"


# The waves the leak shares table and chart show (the map has a row for each).
_LEAK_WAVES = (1, 5, 10, 11, 15, 21)
_TEAMS = {4: "4 against 4", 3: "3 against 3", 2: "2 against 2"}
# The game sources a section of a page describes (<!-- game-sources rules: A, B; client: C -->),
# named so the section can be checked after a game update. The page shows nothing of it.
GAME_SOURCES = re.compile(r"^<!-- game-sources (.*?) -->\n?", re.M)


def _share(value):
    return f"{value:.2f}"


def _leak_rows(data):
    by_wave = {row["wave"]: row for row in data["leak_shares"]}
    missing = [w for w in _LEAK_WAVES if w not in by_wave]
    if missing:
        raise KeyError(f"leak_shares for waves {missing}")
    return [by_wave[w] for w in _LEAK_WAVES]


def _game_table(name, data):
    if name == "game":
        return data["game"]
    if name == "leak_shares":
        rows = [f"| {r['wave']} | {_share(r['leaker'])} | {_share(r['leaker_1v1'])} | {_share(r['catch'])} | {_share(r['hourglass'])} |"
                for r in _leak_rows(data)]
        return "\n".join(["| Wave | Leaker's share back | The same, one against one | Catch | Hourglass |",
                          "|---|---|---|---|---|"] + rows)
    if name == "leak_hourglass_chart":
        rows = _leak_rows(data)
        top = math.ceil(max(r["hourglass"] for r in rows) * 2) / 2
        return "\n".join([f"    x-axis \"Wave\" [{', '.join(str(r['wave']) for r in rows)}]",
                          f"    y-axis \"Share of the bounty\" 0 --> {_number(float(top))}",
                          f"    bar [{', '.join(_share(r['hourglass']) for r in rows)}]"])
    if name == "boss_fixed_bounties":
        bounties = [_number(b["bounty"]) for b in data[name]]
        return bounties[0] if len(bounties) == 1 else ", ".join(bounties[:-1]) + " and " + bounties[-1]
    if name == "hourglass_weights":
        rows = [f"| {_TEAMS.get(r['players'], r['players'])} | {_number(r['attacker'])} | {_number(r['others'])} |" for r in data[name]]
        return "\n".join(["| Teams | Leaker's attacker | Others |", "|---|---|---|"] + rows + ["| Any other | 1 | 1 |"])
    if name in ("mastermind_pick_weights", "mastermind_role_weights"):
        rows = [f"| {w['name']} | {_number(w['weight'])} |" for w in data[name]]
        return "\n".join(["| Fighter | Weight |", "|---|---|"] + rows)
    if name == "mastermind_skip_rules":
        rows = [f"| {_names(r['units'])} | {r['percent']}% | {_skip_condition(r)} |" for r in data[name]]
        return "\n".join(["| Fighters | Chance to be left out | When |", "|---|---|---|"] + rows)
    if name == "powerful_mercenaries":
        return _names(data[name])
    raise KeyError(name)


def game_tables(markdown, page_path, data_file=None):
    """Fill each game-table placeholder of a page from docs/game-tables.json."""
    if not _GAME_TABLE.search(markdown):
        return markdown
    data = json.loads((data_file or _ROOT / "docs" / "game-tables.json").read_text())

    def fill(match):
        # A value of several lines keeps the placeholder's indent (a table inside a list item).
        line_start = markdown.rfind("\n", 0, match.start()) + 1
        indent = markdown[line_start:match.start()]
        try:
            value = _game_table(match.group(1), data)
            return value.replace("\n", "\n" + indent) if indent.strip(" ") == "" else value
        except KeyError:
            raise ValueError(f"{page_path} names the game table {match.group(1)}, which docs/game-tables.json does not hold")

    return _GAME_TABLE.sub(fill, markdown)


def game_sources(markdown):
    """The page without its game-sources markers."""
    return GAME_SOURCES.sub("", markdown)


def _pin(key):
    for line in (_ROOT / "versions.yml").read_text().splitlines():
        if line.startswith(key + ":"):
            return line.split(":", 1)[1].strip().strip('"')
    raise RuntimeError(f"versions.yml has no {key} pin")


def _repo():
    return _pin("repo")


_GAME_IDS = re.compile(r"^<!-- game-ids -->$", re.M)
_GAME_IDS_VERSION = re.compile(r"<!-- game-ids version -->")


def game_ids(markdown, data_file=None):
    """Fill the game ids page from docs/game-ids.json: the game version, and the table that
    docs/javascripts/ids.js filters as the reader types or picks a kind."""
    if "<!-- game-ids" not in markdown:
        return markdown
    data = json.loads((data_file or _ROOT / "docs" / "game-ids.json").read_text())
    cell = html.escape
    rows = "\n".join(
        f'<tr data-kind="{cell(i["kind"])}"><td>{cell(i["kind"])}</td><td><code>{cell(i["id"])}</code></td>'
        f'<td>{cell(i["name"])}</td><td>{cell(i["detail"])}</td></tr>' for i in data["ids"])
    table = ('<div class="pl-ids">\n<table>\n<thead><tr><th>Kind</th><th>Id</th><th>Name</th><th>Detail</th></tr></thead>\n'
             f'<tbody>\n{rows}\n</tbody>\n</table>\n</div>')
    markdown = _GAME_IDS_VERSION.sub(lambda m: cell(data["game"]), markdown)
    return _GAME_IDS.sub(lambda m: table, markdown)


# Authority.Path and Authority.RawUrl in src/ProLeak.Core/Distribution/Registry.cs.
AUTHORITY_PATH = "authority/authority.json"
_PLUGIN_LIST = re.compile(r"^<!-- plugin-list -->$", re.M)


# The registry's file in its repository (the `registry` pin), which the authority file names.
REGISTRY_PATH = "approved.json"


def plugin_list(markdown, authority_repo, registry_repo, helmet):
    """The plugin list's place on a page, which docs/javascripts/plugins.js fills as the page opens.

    ``helmet`` is the page's relative URL of the picture a plugin without an icon shows.
    """
    url = f"https://raw.githubusercontent.com/{authority_repo}/main/{AUTHORITY_PATH}"
    registry = f"https://github.com/{registry_repo}/blob/main/{REGISTRY_PATH}"
    block = (f'<div class="pl-plugins" data-authority="{url}" data-helmet="{helmet}">\n'
             f'<p>Reading the registry, <a href="{registry}">{REGISTRY_PATH}</a>...</p>\n</div>')
    return _PLUGIN_LIST.sub(lambda m: block, markdown)


# ProLeak Setup's repository, the names every release gives the setup files (release.yml), where
# GitHub serves a release's files, and where it serves the latest release's.
SETUP_REPO = _pin("repo")
_SETUP_FILES = {"windows": "ProLeakSetup.exe", "linux": "ProLeakSetup-x86_64.AppImage"}
_SETUP_SERVED = re.compile(rf"^https://github\.com/{re.escape(SETUP_REPO)}/releases/download/[^/?#\s\"]+/[^/?#\s\"]+$")
SETUP_LATEST = f"https://github.com/{SETUP_REPO}/releases/latest/download/"
# A link a release build fills: [text](target){ ... data-pl-setup="windows|linux|auto" ... }.
_SETUP_LINK = re.compile(r'\[((?:[^\[\]]|\[[^\]]*\])*)\]\(([^)\s]+)\)\{([^}]*?)data-pl-setup="(windows|linux|auto)"([^}]*)\}')
_RELEASE_TAG = re.compile(r"^v([0-9]+\.[0-9]+\.[0-9]+[0-9A-Za-z.+-]*)$")


def setup_files(release):
    """Each system's setup file in ProLeak Setup's release (GitHub's JSON), as (name, address of
    the latest release's file); none for a system the release has no file for, or a file served
    from anywhere else."""
    try:
        data = json.loads(release)
    except (TypeError, ValueError):
        return {}
    found = {}
    for asset in (data.get("assets") or []) if isinstance(data, dict) else []:
        name = asset.get("name") if isinstance(asset, dict) else None
        url = asset.get("browser_download_url") if isinstance(asset, dict) else None
        if not isinstance(name, str) or not isinstance(url, str) or not _SETUP_SERVED.match(url):
            continue
        for system, setup in _SETUP_FILES.items():
            if name == setup:
                found[system] = (name, SETUP_LATEST + name)
    return found


def release_version(ref):
    """The version a release tag names (v1.2.0: 1.2.0); None for a branch."""
    match = _RELEASE_TAG.match(ref or "")
    return match.group(1) if match else None


def site_version(ref, release):
    """The ProLeak version the site names: the tag of the release it was given (GitHub's JSON),
    so a site built from a commit of main still names the latest release; else the tag it is
    built at; None for neither."""
    try:
        data = json.loads(release) if release else {}
    except (TypeError, ValueError):
        data = {}
    tag = data.get("tag_name") if isinstance(data, dict) else None
    return release_version(tag if isinstance(tag, str) else None) or release_version(ref)


def setup_links(markdown, files, version):
    """The links to ProLeak Setup as a release build fills them: a system's link names and links
    its file; the home page's (auto) names the version and carries each system's file for
    docs/javascripts/setup.js to pick from. Without a file or a version, a link stays as written."""
    def fill(match):
        text, target, before, system, after = match.groups()
        attrs = before + f'data-pl-setup="{system}"' + after
        if system != "auto":
            if system not in files:
                return match.group(0)
            name, url = files[system]
            return f"[{name}]({url}){{{attrs}}}"
        if version:
            text = text.replace(">Download ProLeak<", f">Download ProLeak {version}<")
            attrs = attrs.rstrip() + f' data-pl-version="{version}" '
        for each in sorted(files):
            attrs = attrs.rstrip() + f' data-pl-{each}="{files[each][1]}" '
        return f"[{text}]({target}){{{attrs}}}"
    return _SETUP_LINK.sub(fill, markdown)


def _setup_release():
    """ProLeak's latest release as the site build read it (PROLEAK_SETUP_RELEASE, a file of
    GitHub's JSON); empty when the build was not given one."""
    path = os.environ.get("PROLEAK_SETUP_RELEASE", "")
    try:
        return pathlib.Path(path).read_text() if path else ""
    except OSError:
        return ""


_PACKAGE = []


def _package():
    if not _PACKAGE:
        import griffe

        _PACKAGE.append(griffe.load("proleak", search_paths=[str(_ROOT / "python")], resolve_aliases=False))
    return _PACKAGE[0]


def module_doc(module):
    """The docs path of an API module's page; the package and its private modules are on the API index."""
    name = module.split(".", 1)[1] if "." in module else ""
    return "api/index.md" if name == "" or name.startswith("_") else f"api/{name}.md"


def _relative_url(target, base):
    base_dir = base if base.endswith("/") or not base else posixpath.dirname(base) + "/"
    out = posixpath.relpath(target or ".", base_dir or ".")
    return out + "/" if target.endswith("/") and not out.endswith("/") else out


def api(markdown, page_path, page_url, url_of):
    """Render the page's API blocks and cross-references; ``url_of(docs_path)`` is a page's URL or None."""
    import apidoc

    if "::: " not in markdown and "][proleak." not in markdown:
        return markdown
    package = _package()

    def page(module):
        url = url_of(module_doc(module))
        return None if url is None else _relative_url(url, page_url)

    def link(module, anchor):
        target = posixpath.relpath(module_doc(module), posixpath.dirname(page_path) or ".")
        if url_of(module_doc(module)) is None:
            raise ValueError(f"{page_path} refers to {module}, which has no API page")
        return f"{target}#{anchor}" if anchor else target

    return apidoc.autorefs(apidoc.render(markdown, package, page), package, page, link)


# The font diagrams are drawn in (docs/stylesheets/proleak.css, --md-mermaid-font-family): each
# diagram measures its labels in it too, so no label comes out wider than its box.
MERMAID_FONT = 'system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif'
_MERMAID = re.compile(r"^(?P<indent> *)```mermaid\n(?:(?P=indent)%%\{init: (?P<init>.*?)\}%%\n)?", re.M)


def mermaid_font(markdown):
    """Each diagram's settings with the font its labels are drawn in."""
    def setting(match):
        indent = match.group("indent")
        init = json.loads(match.group("init")) if match.group("init") else {}
        init["fontFamily"] = MERMAID_FONT
        init.setdefault("themeVariables", {})["fontFamily"] = MERMAID_FONT
        return f"{indent}```mermaid\n{indent}%%{{init: {json.dumps(init)}}}%%\n"

    return _MERMAID.sub(setting, markdown)


# A file tree: a ```tree block, one file or folder a line, two spaces deeper for each level, a
# folder's name ending in "/", and what it holds after two spaces or more.
_TREE = re.compile(r"^```tree\n(.*?)^```$", re.M | re.S)
_TREE_LINE = re.compile(r"^( *)(\S(?:.*?\S)?)(?: {2,}(.*))?$")
_ICONS = {
    "folder": "M10 4H4c-1.11 0-2 .89-2 2v12a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-8z",
    "file": "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8zm4 18H6V4h7v5h5z",
}


def _inline(text):
    return re.sub(r"`([^`]+)`", r"<code>\1</code>", html.escape(text, quote=False))


def _tree(block, page_path):
    rows, depth = [], 0
    for line in block.splitlines():
        if not line.strip():
            continue
        indent, name, note = _TREE_LINE.match(line).groups()
        if len(indent) % 2:
            raise ValueError(f"{page_path}: a tree line is indented by an odd number of spaces: {line!r}")
        level = len(indent) // 2
        if level > depth + 1:
            raise ValueError(f"{page_path}: a tree line is two levels deeper than the one before: {name!r}")
        depth = level
        icon = _ICONS["folder" if name.endswith("/") else "file"]
        # One grid for the whole tree, so every note starts in the same column.
        rows.append(f'<span class="pl-tree-name" style="--depth: {level}"><span class="twemoji">'
                    f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24"><path d="{icon}"/></svg></span>'
                    f"<code>{html.escape(name, quote=False)}</code></span>"
                    f'<span class="pl-tree-note">{_inline(note or "")}</span>')
    return "\n".join(['<div class="pl-tree">'] + rows + ["</div>"])


def trees(markdown, page_path):
    """Each ```tree block of a page as a list of files and folders with their notes."""
    return _TREE.sub(lambda m: _tree(m.group(1), page_path), markdown)


# Code in a table: what it may break at depends on its length and shape.
_TABLE = re.compile(r"<table>.*?</table>", re.S)
_PLAIN_CODE = re.compile(r"<code>(.*?)</code>", re.S)
_TAG = re.compile(r"<[^>]+>")
# Up to this many characters a code span stays on one line.
_SHORT = 28
# A word longer than this may break anywhere rather than widen its column past the page.
_LONGEST_WORD = 48


def _call(inner):
    """A call as pieces that each stay whole: its name and first argument, then each argument."""
    head, _, rest = inner.partition("(")
    args, _, tail = rest.rpartition(")")
    parts = args.split(", ")
    pieces = [f"{head}({parts[0]},"] + [f"{p}," for p in parts[1:-1]] + [f"{parts[-1]}){tail}"]
    return '<code class="pl-call">' + " ".join(f'<span class="pl-arg">{p}</span>' for p in pieces) + "</code>"


def _table_code(match):
    inner = match.group(1)
    visible = html.unescape(_TAG.sub("", inner))
    if len(visible) <= _SHORT:
        return f'<code class="pl-nowrap">{inner}</code>'
    if "<" not in inner and "(" in inner and inner.rstrip().endswith(")") and ", " in inner.partition("(")[2]:
        return _call(inner)
    if " " not in visible:
        kind = "pl-nowrap" if len(visible) <= _LONGEST_WORD else "pl-anywhere"
        return f'<code class="{kind}">{inner}</code>'
    return f'<code class="pl-words">{inner}</code>'


def table_code(page_html):
    """Each code span of a table: short ones whole, a long call broken between its arguments,
    long text broken between its words only."""
    return _TABLE.sub(lambda t: _PLAIN_CODE.sub(_table_code, t.group(0)), page_html)


# A link the preview extension marked, and the address it goes to.
_PREVIEWED = re.compile(r'<a ([^>]*?)data-preview="" ([^>]*?)href="([^"]*)"')


def own_previews(page_html):
    """Previews only of other pages: a heading's permanent link and any link to a place on the
    page itself would show the page the reader is on."""
    def drop(match):
        before, middle, href = match.groups()
        if href.startswith("#") or 'class="headerlink"' in before + middle:
            return f'<a {before}{middle}href="{href}"'
        return match.group(0)

    return _PREVIEWED.sub(drop, page_html)


def on_page_content(html, page, config, files, **kwargs):
    return table_code(own_previews(html))


def on_files(files, config, **kwargs):
    from mkdocs.structure.files import File

    for uri, source in IMAGES.items():
        files.append(File.generated(config, uri, abs_src_path=str(_ROOT / source)))
    files.append(File.generated(config, ANIMATED_EMBLEM, content=animated_emblem((_ROOT / "ui" / "proleak-logo.svg").read_text())))
    files.append(File.generated(config, FAVICON, content=favicon((_ROOT / "ui" / "bot-base.svg").read_text())))
    return files


def on_page_markdown(markdown, page, config, files, **kwargs):
    import sys

    if str(_ROOT / "tools") not in sys.path:
        sys.path.insert(0, str(_ROOT / "tools"))
    path = page.file.src_path.replace(os.sep, "/")

    def url_of(docs_path):
        found = files.get_file_from_path(docs_path)
        return None if found is None else found.url

    markdown = api(mermaid_font(trees(plugin_list(game_ids(game_tables(game_sources(markdown), path)), _pin("authority"), _pin("registry"),
                                                   _relative_url(HELMET, page.url)), path)), path, page.url, url_of)
    ref = os.environ.get("PROLEAK_DOCS_REF", "main")
    release = _setup_release()
    markdown = setup_links(markdown, setup_files(release), site_version(ref, release))
    return rewrite(markdown, path, _repo(), ref, IMAGES)
