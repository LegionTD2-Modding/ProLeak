#!/usr/bin/env python3
"""Builds the GitHub wiki from docs/: one page per page of the site, in the site's order.

Usage: tools/wiki.py OUT_DIR. Run it through tools/wiki.sh, which provides griffe.

A page's name comes from its title in mkdocs.yml (``README.md`` becomes Home). Links between
pages point at wiki pages, links that leave docs/ point at the file on GitHub, and each
``::: module`` block is rendered from the docstrings as the site renders it. Admonitions become
GitHub alerts or folded sections, a page with several sections starts with their list, and each
page ends with links to its neighbours. The sidebar follows the site's navigation.
"""
import os
import pathlib
import posixpath
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
DOCS = ROOT / "docs"
sys.path.insert(0, str(ROOT / "tools"))
import mkdocs_hooks  # noqa: E402  (link rewriting shared with the site)

_LINK = re.compile(r"\]\(([^)\s]+)\)")
_DIRECTIVE = re.compile(r"^::: (\S+)\n((?:    .*\n?)*)", re.M)
_FENCE = re.compile(r"^```.*?^```", re.M | re.S)
_AUTOREF = re.compile(r"\[([^\]]+)\]\[(proleak\.[\w.]+)\]")


def nav():
    """The site's navigation as (section path, title, docs path) in order, from mkdocs.yml."""
    entries = []
    stack = []
    for raw in (ROOT / "mkdocs.yml").read_text().split("nav:", 1)[1].splitlines():
        if not raw.strip():
            continue
        if not raw.startswith(" "):
            break
        indent = len(raw) - len(raw.lstrip(" "))
        item = raw.strip()[2:]
        depth = indent // 4
        del stack[depth:]
        title, _, path = item.partition(":")
        path = path.strip()
        if not path and title.endswith(".md"):
            path, title = title, ""
        if path:
            entries.append((tuple(stack), title.strip(), path))
        else:
            stack.append(title.strip())
    return entries


def page_name(sections, title, path):
    """The wiki page name of a docs page: Home for README.md, else its sections and title."""
    if path == "README.md":
        return "Home"
    parts = list(sections[1:])           # the top section groups the sidebar only
    if not title:
        title = parts.pop() if parts else pathlib.Path(path).stem
    words = " ".join(parts + [title])
    return re.sub(r"[^A-Za-z0-9.]+", "-", words).strip("-")


def pages():
    """Docs path to wiki page name, for every page in the navigation."""
    names = {}
    for sections, title, path in nav():
        name = page_name(sections, title, path)
        if name in names.values():
            raise SystemExit(f"wiki: two pages would be named {name}")
        names[path] = name
    return names


def rewrite_links(markdown, path, names, repo, ref):
    """Links to other pages become wiki links; links leaving docs/ go to GitHub."""
    markdown = mkdocs_hooks.rewrite(markdown, path, repo, ref)
    base = posixpath.dirname(path)

    def fix(match):
        target = match.group(1)
        if "://" in target or target.startswith(("#", "mailto:")):
            return match.group(0)
        file, _, anchor = target.partition("#")
        resolved = posixpath.normpath(posixpath.join(base, file))
        if resolved not in names:
            raise SystemExit(f"wiki: {path} links to {target}, which is not in the navigation")
        return f"]({names[resolved]}#{anchor})" if anchor else f"]({names[resolved]})"

    return _outside_fences(markdown, lambda text: _LINK.sub(fix, text))


def autorefs(markdown, names):
    """``[text][proleak.mod.name]`` cross-references become links to the member's documentation."""
    def fix(match):
        text, parts = match.group(1), match.group(2).split(".")
        page = names["api/index.md"] if parts[1] == "_api" else names.get(f"api/{parts[1]}.md")
        if page is None:
            raise SystemExit(f"wiki: no API page for the reference {match.group(2)}")
        anchor = parts[-1].lower() if len(parts) > 2 else ""
        return f"[{text}]({page}#{anchor})" if anchor else f"[{text}]({page})"

    return _outside_fences(markdown, lambda text: _AUTOREF.sub(fix, text))


# MkDocs admonition kinds by the GitHub alert that shows them.
_ALERTS = {
    "TIP": ("tip", "hint"),
    "IMPORTANT": ("important",),
    "WARNING": ("warning", "caution", "attention"),
    "CAUTION": ("danger", "error", "failure", "fail", "missing", "bug"),
}
_ADMONITION = re.compile(r'^(!!!|\?\?\?\+?) (\w+)(?: "([^"]*)")?\n((?:(?:    .*)?\n)*)', re.M)


def admonitions(markdown):
    """``!!! kind "title"`` blocks become GitHub alerts, and ``??? kind "title"`` blocks folded
    ``<details>`` sections (``???+`` opens it)."""
    def one(match):
        marker, kind, title, block = match.groups()
        body = block.rstrip("\n")
        trailing = "\n" * (len(block) - len(body) - 1)
        lines = [line[4:] for line in body.split("\n")]
        if marker == "!!!":
            alert = next((a for a, kinds in _ALERTS.items() if kind in kinds), "NOTE")
            head = [f"> [!{alert}]"] + ([f"> **{title}**", ">"] if title else [])
            out = "\n".join(head + [f"> {line}" if line else ">" for line in lines]) + "\n"
        else:
            opened = " open" if marker.endswith("+") else ""
            out = f"<details{opened}>\n<summary>{title or kind.capitalize()}</summary>\n\n" + "\n".join(lines) + "\n\n</details>\n"
        return out + trailing

    return _outside_fences(markdown, lambda text: _ADMONITION.sub(one, text))


def anchor(heading):
    """The anchor GitHub gives a heading."""
    text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", heading).lower()
    return re.sub(r"[^\w\- ]", "", text).replace(" ", "-")


_CONTENTS_FOLDED = 12


# The order of the groups on an API page.
_KINDS = ("Classes", "Exceptions", "Functions", "Values")


def contents(markdown, kinds=None):
    """A page with three sections or more gets a list of them before the first; a long list folds away."""
    kinds = kinds or {}
    # A page that lists its own contents keeps that list.
    if re.search(r"^\*\*Contents\*\*$", markdown, re.M):
        return markdown
    headings, seen, fenced = [], {}, False
    lines = markdown.split("\n")
    first = None
    for i, line in enumerate(lines):
        if line.startswith("```"):
            fenced = not fenced
            continue
        found = None if fenced else re.match(r"^(#{1,6}) (.+)$", line)
        if not found:
            continue
        slug = anchor(found.group(2))
        count = seen.get(slug, 0)
        seen[slug] = count + 1
        if len(found.group(1)) == 2:
            first = i if first is None else first
            text = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", found.group(2))
            entry = f"- [{text}](#{slug}-{count})" if count else f"- [{text}](#{slug})"
            headings.append((kinds.get(found.group(2), "Contents"), entry))
    if len(headings) < 3:
        return markdown
    groups = [k for k in ("Contents",) + _KINDS if any(kind == k for kind, _ in headings)]
    if groups == ["Contents"]:
        listing = "\n".join(entry for _, entry in headings)
        summary = f"Contents ({len(headings)} sections)"
        block = f"**Contents**\n\n{listing}\n"
    else:
        listing = "\n\n".join(f"**{k}**\n\n" + "\n".join(e for kind, e in headings if kind == k) for k in groups)
        named = [k.lower() for k in groups]
        summary = (", ".join(named[:-1]) + " and " + named[-1] if len(named) > 1 else named[0]).capitalize()
        summary = f"{summary} ({len(headings)})"
        block = f"{listing}\n"
    if len(headings) > _CONTENTS_FOLDED:
        block = f"<details>\n<summary>{summary}</summary>\n\n{listing}\n\n</details>\n"
    return "\n".join(lines[:first] + [block] + lines[first:])


def neighbours(order, path):
    """The links to the pages before and after this one, in the site's order."""
    at = [p for p, _, _ in order].index(path)
    links = []
    if at > 0:
        links.append(f"[Previous: {order[at - 1][1]}]({order[at - 1][2]})")
    if at + 1 < len(order):
        links.append(f"[Next: {order[at + 1][1]}]({order[at + 1][2]})")
    return "\n---\n\n" + " | ".join(links) + "\n"


def _outside_fences(markdown, change):
    out, last = [], 0
    for m in _FENCE.finditer(markdown):
        out.append(change(markdown[last:m.start()]))
        out.append(m.group(0))
        last = m.end()
    out.append(change(markdown[last:]))
    return "".join(out)


def _options(block):
    opts = {}
    for line in block.splitlines():
        key, _, value = line.strip().partition(":")
        if value.strip():
            opts[key.strip()] = value.strip()
    return opts


def _signature(func, drop_first):
    params = list(func.parameters)
    if drop_first and params and params[0].name in ("self", "cls"):
        params = params[1:]
    out, star_done, slash_due = [], False, False
    for p in params:
        kind = p.kind.value
        if kind == "positional-only":
            slash_due = True
        elif slash_due:
            out.append("/")
            slash_due = False
        if kind == "variadic positional":
            out.append("*" + p.name)
            star_done = True
        elif kind == "variadic keyword":
            out.append("**" + p.name)
        else:
            if kind == "keyword-only" and not star_done:
                out.append("*")
                star_done = True
            out.append(p.name if p.default is None else f"{p.name}={p.default}")
    if slash_due:
        out.append("/")
    return f"{func.name}({', '.join(out)})"


def _public(obj):
    """Members shown by the site: public, defined here or exported, in source order."""
    exported = set(getattr(obj, "exports", None) or [])
    shown = []
    for name, member in obj.members.items():
        if name.startswith("_"):
            continue
        if member.is_alias:
            if name not in exported:
                continue
            try:
                member = member.final_target
            except Exception:
                continue
        shown.append(member)
    return sorted(shown, key=lambda m: m.lineno or 0)


def _kind(obj):
    """What an API member is, as its page's contents group it."""
    if obj.is_class:
        return "Exceptions" if _raises(obj) else "Classes"
    return "Functions" if obj.is_function else "Values"


def _raises(cls):
    """Whether a class is an exception: a base named as one, or a class of its module that is."""
    for base in (str(b).rsplit(".", 1)[-1] for b in cls.bases):
        if base.endswith(("Error", "Exception")):
            return True
        local = cls.parent.members.get(base) if cls.parent else None
        if local is not None and not local.is_alias and local.is_class and _raises(local):
            return True
    return False


def _render(obj, level, heading, full_path, kinds):
    lines = []
    if heading:
        title = obj.path if full_path else obj.name
        lines += ["#" * level + " " + title, ""]
        if level == 2:
            kinds[title] = _kind(obj)
    if obj.is_function:
        lines += ["```python", _signature(obj, obj.parent is not None and obj.parent.is_class), "```", ""]
    elif obj.is_class and "__init__" in obj.members and obj.members["__init__"].is_function:
        init = obj.members["__init__"]
        lines += ["```python", _signature(init, True).replace("__init__", obj.name, 1), "```", ""]
    if obj.docstring:
        lines += [obj.docstring.value.strip(), ""]
    if obj.is_module or obj.is_class:
        child = level if not heading else level + 1
        for member in _public(obj):
            if member.is_attribute and not member.docstring:
                continue
            lines += _render(member, child, True, False, kinds)
    return lines


def render_directives(markdown, package, kinds=None):
    """Each ``::: path`` block, rendered from the docstrings with the site's options.

    ``kinds`` collects what each second-level heading names (a class, a function...).
    """
    kinds = {} if kinds is None else kinds

    def one(match):
        path, opts = match.group(1), _options(match.group(2))
        obj = package
        for part in path.split(".")[1:]:
            obj = obj.members[part]
            if obj.is_alias:
                obj = obj.final_target
        level = int(opts.get("heading_level", "2"))
        heading = opts.get("show_root_heading", "false") == "true"
        full = opts.get("show_root_full_path", "true") == "true"
        return "\n".join(_render(obj, level, heading, full, kinds)).rstrip() + "\n"

    return _DIRECTIVE.sub(one, markdown)


def sidebar(names):
    lines, last = [], None
    for sections, title, path in nav():
        top = sections[0] if sections else ""
        if top != last and top:
            lines += ["", f"**{top}**", ""]
        last = top
        # A section's landing page (no title) heads its section's pages.
        depth = max(0, len(sections) - (1 if title else 2))
        label = title or names[path].replace("-", " ")
        lines.append("  " * depth + f"- [{label}]({names[path]})")
    return "\n".join(lines).strip() + "\n"


def build(out):
    import griffe

    package = griffe.load("proleak", search_paths=[str(ROOT / "python")], resolve_aliases=False)
    names = pages()
    repo = mkdocs_hooks._repo()
    ref = os.environ.get("PROLEAK_DOCS_REF", "main")
    out.mkdir(parents=True, exist_ok=True)
    for old in out.glob("*.md"):
        old.unlink()
    order = [(path, title or names[path].replace("-", " "), names[path]) for _, title, path in nav()]
    for path, name in names.items():
        text = (DOCS / path).read_text()
        kinds = {}
        text = mkdocs_hooks.game_tables(text, path)
        text = render_directives(text, package, kinds)
        text = rewrite_links(text, path, names, repo, ref)
        text = autorefs(text, names)
        text = admonitions(text)
        text = contents(text, kinds)
        (out / f"{name}.md").write_text(text.rstrip("\n") + "\n" + neighbours(order, path))
    (out / "_Sidebar.md").write_text(sidebar(names))
    (out / "_Footer.md").write_text(footer(names, repo))
    return names


# The pages a reader looks for from anywhere, in the footer of every page.
_FOOTER = (("README.md", "Home"), ("install.md", "Install"), ("first-plugin.md", "Your first plugin"),
           ("troubleshooting.md", "Troubleshooting"))


def footer(names, repo):
    """Quick links shown under every page: the wiki allows one footer for all of them."""
    site = next(line.split(":", 1)[1].strip() for line in (ROOT / "mkdocs.yml").read_text().splitlines()
                if line.startswith("site_url:"))
    links = [f"[{label}]({names[path]})" for path, label in _FOOTER]
    links += [f"[Issues and Requests](https://github.com/{repo}/issues)", f"[Documentation website]({site})"]
    return " | ".join(links) + "\n"


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: tools/wiki.py OUT_DIR")
    built = build(pathlib.Path(sys.argv[1]))
    print(f"wiki: {len(built)} pages in {sys.argv[1]}")
