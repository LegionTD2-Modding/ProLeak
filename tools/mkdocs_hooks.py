"""MkDocs hook: a link that leaves docs/ points at the file on GitHub, at the ref being built, the
API pages are rendered from the docstrings (tools/apidoc.py), and the site's logo comes from the
game UI's (ui/)."""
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


def rewrite(markdown, page_path, repo, ref):
    """Rewrite the links of the page at ``page_path`` (relative to docs/) that resolve outside docs/.

    ``images`` maps a repository file to its path on the site: an image of it is shown from there.
    """
    base = posixpath.dirname(page_path)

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
        if alt is not None:
            return f"![{alt}](https://raw.githubusercontent.com/{repo}/{ref}/{resolved})"
        url = f"https://github.com/{repo}/blob/{ref}/{resolved}"
        return f"]({url}#{anchor})" if anchor else f"]({url})"

    return _LINK.sub(fix, markdown)


def _repo():
    for line in (_ROOT / "versions.yml").read_text().splitlines():
        if line.startswith("repo:"):
            return line.split(":", 1)[1].strip().strip('"')
    raise RuntimeError("versions.yml has no repo pin")


def on_page_markdown(markdown, page, config, files, **kwargs):
    return rewrite(markdown, page.file.src_path.replace(os.sep, "/"), _repo(),
                   os.environ.get("PROLEAK_DOCS_REF", "main"))
