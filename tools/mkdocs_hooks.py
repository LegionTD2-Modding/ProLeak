"""MkDocs hook: a link that leaves docs/ points at the file on GitHub, at the ref being built, the
API pages are rendered from the docstrings (tools/apidoc.py), and the site's logo comes from the
game UI's (ui/)."""
import json
import logging
import os
import pathlib
import posixpath
import re

# The image's alt text is captured so the image can be rewritten whole; a link needs only its target.
_LINK = re.compile(r"(?:!\[([^\]]*))?\]\(([^)\s]+)\)")
_ROOT = pathlib.Path(__file__).resolve().parent.parent
# MkDocs counts warnings from its own loggers, so strict mode fails on them.
_LOG = logging.getLogger("mkdocs.plugins.proleak_links")
# The site's images by their path on the site, from the files the game UI draws.
IMAGES = {"images/emblem.svg": "ui/bot-base.svg", "images/proleak-logo.svg": "ui/proleak-logo.svg",
          "images/mode-card.svg": "ui/mode-card.svg"}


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


def _game_table(name, data):
    if name == "game":
        return data["game"]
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
        try:
            return _game_table(match.group(1), data)
        except KeyError:
            raise ValueError(f"{page_path} names the game table {match.group(1)}, which docs/game-tables.json does not hold")

    return _GAME_TABLE.sub(fill, markdown)


def _pin(key):
    for line in (_ROOT / "versions.yml").read_text().splitlines():
        if line.startswith(key + ":"):
            return line.split(":", 1)[1].strip().strip('"')
    raise RuntimeError(f"versions.yml has no {key} pin")


def _repo():
    return _pin("repo")


def on_config(config, **kwargs):
    """The game version the site is built for, shown in its announcement bar."""
    config.extra["game"] = _pin("game")
    return config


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


def on_files(files, config, **kwargs):
    from mkdocs.structure.files import File

    for uri, source in IMAGES.items():
        files.append(File.generated(config, uri, abs_src_path=str(_ROOT / source)))
    return files


def on_page_markdown(markdown, page, config, files, **kwargs):
    import sys

    if str(_ROOT / "tools") not in sys.path:
        sys.path.insert(0, str(_ROOT / "tools"))
    path = page.file.src_path.replace(os.sep, "/")

    def url_of(docs_path):
        found = files.get_file_from_path(docs_path)
        return None if found is None else found.url

    markdown = api(game_tables(markdown, path), path, page.url, url_of)
    return rewrite(markdown, path, _repo(), os.environ.get("PROLEAK_DOCS_REF", "main"), IMAGES)
