"""Renders the API reference from the docstrings.

A module's page opens with its import line, its text and the tables of its classes, exceptions,
functions and attributes (its constants and type names among them). Then each class, framed as one
block: its heading, its text, its properties (or keys) and methods listed, each method's entry
and its example. Then each function's entry, and each attribute's. Every entry is a block in the
colour of its kind; a class's property or key is documented in its row.

An entry is a heading that names the call (its arguments by name, its return type) with its kind,
its docstring as text, a table of its arguments (their types, defaults and the descriptions of the
docstring's ``Args:`` section), and the docstring's ``Example:`` section, folded, last. Types that
ProLeak documents link to their entry, on this page or another.

The site renders ``::: path`` blocks with ``render`` (tools/mkdocs_hooks.py).
"""
import html
import re
import textwrap

# The documentation of a member is found at this id: a class at "name-class", one of its members at
# "class-member", a module-level member at its name.
_CLASS_SUFFIX = "-class"


def public(obj):
    """Members shown in the reference: public, defined here or exported, in source order."""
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
        if member.is_module or (member.is_attribute and not member.docstring and member.annotation is None):
            continue
        shown.append(member)
    return sorted(shown, key=lambda m: m.lineno or 0)


def anchor(obj):
    """The id of an object's documentation on its module's page."""
    if obj.is_class:
        return obj.name.lower() + _CLASS_SUFFIX
    if obj.parent is not None and obj.parent.is_class:
        return f"{obj.parent.name.lower()}-{obj.name.lower()}"
    return obj.name.lower()


def module_of(obj):
    while not obj.is_module:
        obj = obj.parent
    return obj


def is_exception(cls):
    """Whether a class is an exception: a base named as one, or a class of its module that is."""
    for base in (str(b).rsplit(".", 1)[-1] for b in cls.bases):
        if base.endswith(("Error", "Exception")):
            return True
        local = cls.parent.members.get(base) if cls.parent else None
        if local is not None and not local.is_alias and local.is_class and is_exception(local):
            return True
    return False


def _is_typed_dict(cls):
    return any(str(b).rsplit(".", 1)[-1] == "TypedDict" for b in cls.bases)


def _is_property(member):
    if member.is_function:
        return "property" in member.labels
    return member.is_attribute


def _writable(member):
    if member.parent is not None and member.parent.is_class and _is_typed_dict(member.parent):
        return True
    if member.is_function:
        return "writable" in member.labels
    value = str(member.value or "")
    if value.startswith("property("):
        return value.count("lambda") >= 2
    return "instance-attribute" in member.labels


def _paragraphs(doc):
    return [p.strip() for p in re.split(r"\n\s*\n", doc.strip())] if doc else []


# A docstring's arguments: an "Args:" line, then one "name: description" line per argument,
# indented, a description going on over lines indented further.
_ARGS = re.compile(r"^Args:[ \t]*\n((?:[ \t]+\S.*(?:\n|$)|[ \t]*\n(?=[ \t]+\S))*)", re.M)
_ARG = re.compile(r"^(\*{0,2}\w+): ?(.*)$")
# A docstring's example: an "Example:" line, then the code, indented; blank lines (any number) may part it.
_EXAMPLE = re.compile(r"^Example:[ \t]*\n((?:[ \t]+\S.*(?:\n|$)|[ \t]*\n(?=[ \t]+\S))*)", re.M)


def split_args(doc):
    """A docstring's text without its ``Args:`` section, and the descriptions it gives each
    argument by name (without its ``*`` marks)."""
    found = _ARGS.search(doc or "")
    if not found:
        return (doc or "").strip(), {}
    args, name = {}, None
    for line in textwrap.dedent(found.group(1)).split("\n"):
        start = None if line.startswith((" ", "\t")) else _ARG.match(line)
        if start:
            name = start.group(1).lstrip("*")
            args[name] = start.group(2).strip()
        elif line.strip() and name is not None:
            args[name] = (args[name] + " " + line.strip()).strip()
    return (doc[:found.start()] + doc[found.end():]).strip(), args


def split_example(doc):
    """A docstring's text without its ``Example:`` section, and the example's code (empty when it
    has none)."""
    found = _EXAMPLE.search(doc or "")
    if not found:
        return (doc or "").strip(), ""
    return (doc[:found.start()] + doc[found.end():]).strip(), textwrap.dedent(found.group(1)).strip("\n")


def example(obj):
    """An object's example code; empty when its docstring gives none."""
    return split_example(obj.docstring.value if obj.docstring else "")[1]


def text(obj):
    """An object's docstring without its arguments and its example."""
    return split_example(split_args(obj.docstring.value if obj.docstring else "")[0])[0]


def brief(obj):
    """The first paragraph of an object's docstring, on one line."""
    first = _paragraphs(text(obj))
    return " ".join(first[0].split()) if first else ""


# A sentence ends at a stop that is not part of "..." and comes before the next sentence or the end.
_SENTENCE = re.compile(r"^(.+?(?<!\.)[.!?])(?=\s+[A-Z`\"(\[]|\s*$)", re.S)


def summary(obj):
    """The first sentence of an object's docstring: what a list of members shows."""
    first = brief(obj)
    found = _SENTENCE.match(first)
    return found.group(1) if found else first


def details(obj):
    """An object's docstring after its first paragraph."""
    return "\n\n".join(_paragraphs(text(obj))[1:])


def _arguments(func):
    """A function's parameters a caller gives: a method's ``self`` or ``cls`` is left out."""
    params = list(func.parameters)
    if (_method(func) or func.name == "__init__") and params and params[0].name in ("self", "cls"):
        params = params[1:]
    return params


def undescribed(func):
    """What is wrong with a function's ``Args:``: each parameter it does not describe, each name
    it describes that is no parameter, a second ``Args:`` section. Empty when every argument is
    described once."""
    doc = func.docstring.value if func.docstring else ""
    described = split_args(doc)[1]
    names = [p.name for p in _arguments(func)]
    return ([f"{n} is not described" for n in names if not described.get(n)]
            + [f"{n} is described but is no parameter" for n in described if n not in names]
            + (["Args: is given twice"] if len(_ARGS.findall(doc)) > 1 else []))


class Links:
    """Writes the link to an object's documentation: ``here`` is the page's module path,
    ``page(module_path)`` the address of another module's page (None: not documented)."""

    def __init__(self, package, here, page):
        self.package = package
        self.here = here
        self.page = page

    def find(self, path):
        """The documented object at a dotted path, or None."""
        parts = path.split(".")
        if not parts or parts[0] != self.package.name:
            return None
        obj = self.package
        for part in parts[1:]:
            member = obj.members.get(part)
            if member is None:
                return None
            if member.is_alias:
                try:
                    member = member.final_target
                except Exception:
                    return None
            obj = member
        return obj

    def href(self, obj):
        module = module_of(obj).path
        page = self.page(module)
        if module == self.here or (self.here is not None and page is not None and page == self.page(self.here)):
            return "#" + anchor(obj)
        return None if page is None else f"{page}#{anchor(obj)}"

    def to(self, path):
        obj = self.find(path)
        return None if obj is None or obj.is_module else self.href(obj)


def annotation(expr, links):
    """A type as HTML, each ProLeak type in it a link to its documentation."""
    if expr is None:
        return ""
    if isinstance(expr, str):
        return html.escape(expr)
    out = []
    for part in expr.iterate(flat=True):
        if isinstance(part, str):
            out.append(html.escape(part))
            continue
        target = None
        try:
            target = links.to(part.canonical_path)
        except Exception:
            target = None
        name = html.escape(part.name)
        out.append(f'<a href="{target}">{name}</a>' if target else name)
    return "".join(out)


def _default(value):
    # A private sentinel stands for "not given"; the docstring says what that means.
    text = str(value)
    return "..." if text.startswith("_") else html.escape(text, quote=False)


def _parts(func, drop_first):
    """A function's parameters in order, each as (prefix, parameter), with the ``*`` and ``/``
    marks between them as (mark, None)."""
    params = list(func.parameters)
    if drop_first and params and params[0].name in ("self", "cls"):
        params = params[1:]
    out, star_done, slash_due = [], False, False
    for p in params:
        kind = p.kind.value
        if kind == "positional-only":
            slash_due = True
        elif slash_due:
            out.append(("/", None))
            slash_due = False
        if kind == "variadic positional":
            out.append(("*", p))
            star_done = True
        elif kind == "variadic keyword":
            out.append(("**", p))
        else:
            if kind == "keyword-only" and not star_done:
                out.append(("*", None))
                star_done = True
            out.append(("", p))
    if slash_due:
        out.append(("/", None))
    return out


def _parameter(prefix, p, kind_of):
    """One parameter as a signature shows it; ``kind_of(annotation)`` writes its type."""
    typed = f": {kind_of(p.annotation)}" if p.annotation is not None else ""
    if prefix or p.default is None:
        return f"{prefix}{p.name}{typed}"
    return f"{p.name}{typed} = {_default(p.default)}" if typed else f"{p.name}={_default(p.default)}"


def parameters(func, links, drop_first):
    """A function's parameters as HTML: names, types and defaults, with ``*`` and ``/`` marks."""
    return ", ".join(mark if p is None else _parameter(mark, p, lambda a: annotation(a, links))
                     for mark, p in _parts(func, drop_first))


def _plain(expr):
    return "" if expr is None else str(expr)


# A signature longer than this puts each parameter on its own line.
_SIGNATURE_WIDTH = 88


def code_signature(func, name, drop_first):
    """A function's signature as Python, for a highlighted code block."""
    params = [mark if p is None else _parameter(mark, p, _plain).replace("&lt;", "<").replace("&gt;", ">").replace("&amp;", "&")
              for mark, p in _parts(func, drop_first)]
    tail = f" -> {_plain(func.returns)}" if func.returns is not None else ""
    head = f"def {name}" if func.name != "__init__" else name
    line = f"{head}({', '.join(params)}){tail}"
    if len(line) <= _SIGNATURE_WIDTH or not params:
        return line
    return f"{head}(\n" + "".join(f"    {p},\n" for p in params) + f"){tail}"


def _method(func):
    return func.parent is not None and func.parent.is_class and "staticmethod" not in func.labels


def _returns(func, links):
    return annotation(func.returns, links) if func.returns is not None else ""


def _is_alias(member):
    """A name for a type, such as ``Handler = Callable[[Event], None]``."""
    return (member.is_attribute and member.annotation is None and member.value is not None
            and str(member.value).startswith("Callable["))


def _type_of(member, links):
    if member.is_function:
        return _returns(member, links)
    if _is_alias(member):
        return "type"
    return annotation(member.annotation, links)


def _cell(text):
    return text.replace("|", "\\|").replace("\n", " ")


def _link(obj, text=None):
    return f'<a href="#{anchor(obj)}">{text or html.escape(obj.name)}</a>'


def _row_function(func, links):
    signature = f"{_link(func, '<b>' + html.escape(func.name) + '</b>')}({parameters(func, links, _method(func))})"
    return f"| <code>{_pipes(signature)}</code> | <code>{_pipes(_returns(func, links))}</code> | {_cell(summary(func))} |"


def _row_value(member, links):
    """A property's or a key's row, its whole documentation: the row is its entry."""
    kind = _type_of(member, links)
    note = "" if not _is_property(member) or _writable(member) or _is_alias(member) else " <sub>read-only</sub>"
    described = " ".join(_paragraphs(text(member))) or "*Not documented.*"
    return (f'| <a id="{anchor(member)}"></a><code><b>{html.escape(member.name)}</b></code>{note} | <code>{_pipes(kind)}</code> '
            f"| {_cell(described)} |")


def _row_class(cls):
    return f"| <code>{_link(cls, '<b>' + html.escape(cls.name) + '</b>')}</code> | {_cell(summary(cls))} |"


def _pipes(html_text):
    """HTML for a table cell: a pipe there would end the cell."""
    return html_text.replace("|", "&#124;")


def _table(head, rows):
    if not rows:
        return []
    columns = head.count("|") - 1
    return [head, "|" + "---|" * columns] + rows + [""]


def _code(source):
    return ["```python", source, "```", ""]


# A link or a reference in a comment reads as its text, and code as itself.
_MARKUP = ((re.compile(r"\[([^\]]+)\]\[[^\]]+\]"), r"\1"), (re.compile(r"\[([^\]]+)\]\([^)]+\)"), r"\1"),
           (re.compile(r"`([^`]*)`"), r"\1"))


# A comment's lines stay clear of the code block's copy button.
_COMMENT_WIDTH = 76


def comment(paragraph):
    """A paragraph of a docstring as Python comment lines, its markup dropped."""
    plain = " ".join(paragraph.split())
    for pattern, keep in _MARKUP:
        plain = pattern.sub(keep, plain)
    return ["# " + line for line in textwrap.wrap(plain, _COMMENT_WIDTH - 2)]


def _declaration(member, source):
    """A member's declaration as highlighted Python."""
    described = comment(brief(member)) if brief(member) else []
    return ['<div class="api-signature" markdown="1">', ""] + _code("\n".join(described + [source])) + ["</div>", ""]


def _arguments_table(func, links, drop_first):
    """Each argument of a function with its type, its default and what it is."""
    described = split_args(func.docstring.value if func.docstring else "")[1]
    rows = []
    for mark, p in _parts(func, drop_first):
        if p is None:
            continue
        kind = f"<code>{_pipes(annotation(p.annotation, links))}</code>" if p.annotation is not None else ""
        if mark:
            default = "any number" if mark == "*" else "any keywords"
        else:
            default = "required" if p.default is None else f"<code>{_pipes(_default(p.default))}</code>"
        rows.append(f"| <code>{mark}{html.escape(p.name)}</code> | {kind} | {default} | {_cell(described.get(p.name, ''))} |")
    return _table("| Argument | Type | Default | Description |", rows)


def _details(body):
    """An entry's heading: its call or name as code, its kind beside it, its id for links, and
    its bare name in the page's contents."""
    if not body:
        return []
    return ['<details class="api-details" markdown="1">', "<summary><em>Details</em></summary>", ""] + body + ["</details>", ""]


def _example(obj):
    """An object's example, folded; nothing when it has none."""
    code = example(obj)
    return _code(code) if code else []


def _title(level, name, anchor_id, headings):
    """An entry's text: its whole docstring but its arguments and example."""
    if headings:
        return [f"{'#' * level} {name} {{ #{anchor_id} .api-title }}", ""]
    return [f'<a id="{anchor_id}"></a>', ""]


def _source(member, name):
    """A member's declaration as Python."""
    if member.is_function and not _is_property(member):
        return code_signature(member, name, _method(member) or member.name == "__init__")
    if _is_alias(member):
        return f"{member.name} = {_plain(member.value)}"
    kind = _plain(member.annotation) if member.is_attribute else _plain(member.returns)
    flags = "" if not _is_property(member) or _writable(member) else "  # read-only"
    return f"{member.name}{': ' + kind if kind else ''}{flags}"


def _entry(member, links, level, headings, name=None):
    """One function's or method's documentation: its heading, its text, its arguments, then its
    example."""
    name = name or member.name
    lines = _title(level, name, anchor(member), headings) + _declaration(member, _source(member, name))
    if not brief(member):
        lines += ["*Not documented.*", ""]
    rest = details(member)
    body = ([rest, ""] if rest else [])
    if member.is_function and not _is_property(member):
        body += _arguments_table(member, links, _method(member) or member.name == "__init__")
    return lines + _details(body + _example(member))


# Between the entries of one list.
_RULE = ["---", ""]


def _entries(members, links, level, headings, name_of=lambda m: None):
    """Each member's entry."""
    lines = []
    for i, m in enumerate(members):
        lines += (_RULE if i else []) + _entry(m, links, level, headings, name_of(m))
    return lines


def _members(obj):
    classes, functions, values = [], [], []
    for member in public(obj):
        if member.is_class:
            classes.append(member)
        elif member.is_function and not _is_property(member):
            functions.append(member)
        else:
            values.append(member)
    return classes, functions, values


def _class_section(cls, links, level, headings):
    """A class as one framed group: its heading and text, its properties and methods listed, each
    method's entry, its nested classes, then its example."""
    typed_dict = _is_typed_dict(cls)
    bases = [b for b in cls.bases if str(b).rsplit(".", 1)[-1] not in ("object", "TypedDict")]
    named = [_plain(b).rsplit(".", 1)[-1] for b in cls.bases if str(b).rsplit(".", 1)[-1] != "object"]
    lines = _title(level, cls.name, anchor(cls), headings)
    lines += _declaration(cls, f"class {cls.name}" + (f"({', '.join(named)})" if named else ""))
    if not brief(cls):
        lines += ["*Not documented.*", ""]
    if bases:
        lines += ["Inherits " + ", ".join(f"<code>{annotation(b, links)}</code>" for b in bases) + ".", ""]
    if typed_dict:
        lines += ["A plain `dict` with these keys.", ""]
    rest = details(cls)
    lines += _details(([rest, ""] if rest else []) + _example(cls))
    nested, methods, props = _members(cls)
    # A constructor is listed when it is documented: the others are the API's own business.
    init = cls.members.get("__init__")
    if init is not None and init.is_function and init.docstring and not typed_dict:
        methods = [init] + methods
    lines += _table("| " + ("Key" if typed_dict else "Property") + " | Type | Description |", [_row_value(m, links) for m in props])
    lines += _table("| Method | Returns | Description |", [_row_function(m, links) if m.name != "__init__" else _row_constructor(cls, m, links)
                                              for m in methods])
    lines += _table("| Class | Description |", [_row_class(c) for c in nested])
    documented = [m for m in methods if m.name != "__init__" or m.docstring]
    lines += _entries(documented, links, level + 1, headings, lambda m: cls.name if m.name == "__init__" else None)
    for c in nested:
        lines += _class_section(c, links, level + 1, headings)
    return lines


def _row_constructor(cls, init, links):
    return f"| <code>{_pipes('<b>' + html.escape(cls.name) + '</b>(' + parameters(init, links, True) + ')')}</code> | | {_cell(summary(init))} |"


def import_line(module):
    """How a plugin imports a module."""
    parent, _, name = module.path.rpartition(".")
    return f"from {parent} import {name}" if parent else f"import {name}"


# A module page's sections, in order, by their titles.
_SECTIONS = ("Classes", "Exceptions", "Functions", "Values")


def render_module(module, links, headings=True):
    """A module's whole page body, below its title: its import and text, the lists of what it
    holds (the page's own contents), then each class and function."""
    classes, functions, values = _members(module)
    exceptions = [c for c in classes if is_exception(c)]
    others = [c for c in classes if c not in exceptions]
    lines = _code(import_line(module))
    if module.docstring:
        lines += [brief(module), ""]
    rest = details(module)
    if rest:
        lines += [rest, ""]
    lines += _example(module)
    present = [t for t, items in zip(_SECTIONS, (others, exceptions, functions, values)) if items]
    if present:
        lines += [" | ".join(f"[{t}](#{t.lower()})" for t in present), ""]
    for title, column, listed in (("Classes", "Class", others), ("Exceptions", "Exception", exceptions)):
        if listed:
            lines += [f"## {title}", ""] + _table(f"| {column} | Description |", [_row_class(c) for c in listed])
            for c in listed:
                lines += _class_section(c, links, 3, headings)
    if functions:
        lines += ["## Functions", ""] + _table("| Function | Returns | Description |", [_row_function(f, links) for f in functions])
        lines += _entries(functions, links, 3, headings)
    if values:
        lines += ["## Values", ""] + _table("| Value | Type | Description |", [_row_value(v, links) for v in values])
    return "\n".join(lines).rstrip() + "\n"


def render_object(obj, links, headings=True):
    """One function or class on its own (a page that documents a member of another module)."""
    if obj.is_class:
        return "\n".join(_class_section(obj, links, 2, headings)).rstrip() + "\n"
    if obj.is_function and not _is_property(obj):
        return "\n".join(_entry(obj, links, 3, headings)).rstrip() + "\n"
    return "\n".join(_table("| Value | Type | Description |", [_row_value(obj, links)])).rstrip() + "\n"


_DIRECTIVE = re.compile(r"^::: (\S+)\n((?:    .*\n?)*)", re.M)


def has_directives(markdown):
    """Whether a page holds a ``::: path`` block."""
    return _DIRECTIVE.search(markdown) is not None


def _documented_functions(obj):
    """The functions and methods a page documents under ``obj``, constructors among them."""
    if obj.is_function:
        return [] if _is_property(obj) else [obj]
    found = []
    classes, functions, _ = _members(obj)
    found += functions
    if obj.is_class:
        init = obj.members.get("__init__")
        if init is not None and init.is_function and init.docstring and not _is_typed_dict(obj):
            found.append(init)
    for c in classes:
        found += _documented_functions(c)
    return found


def check(obj):
    """Each argument a page documenting ``obj`` would leave undescribed, as "path: problem"."""
    return [f"{f.path}: {problem}" for f in _documented_functions(obj) for problem in undescribed(f)]


def render(markdown, package, page, headings=True):
    """Each ``::: path`` block of a page, rendered. ``page(module_path)`` addresses a module's page;
    the module of the first block is the page's own. An argument without its description in the
    docstring's ``Args:`` raises ValueError."""
    def one(match):
        links = Links(package, None, page)
        obj = links.find(match.group(1))
        if obj is None:
            raise ValueError(f"no API object {match.group(1)}")
        problems = check(obj)
        if problems:
            raise ValueError("arguments without a description in Args:\n" + "\n".join(problems))
        links.here = module_of(obj).path
        return render_module(obj, links, headings) if obj.is_module else render_object(obj, links, headings)

    return _DIRECTIVE.sub(one, markdown)


def autorefs(markdown, package, page, markdown_link):
    """``[text][package.mod.name]`` cross-references become links to their documentation.

    ``markdown_link(module_path, anchor)`` writes the target; it raises for an unknown module.
    """
    links = Links(package, None, page)
    pattern = re.compile(r"\[([^\]]+)\]\[(" + re.escape(package.name) + r"\.[\w.]+)\]")

    def fix(match):
        text, path = match.group(1), match.group(2)
        obj = links.find(path)
        if obj is None:
            raise ValueError(f"no API object for the reference {path}")
        if obj.is_module:
            return f"[{text}]({markdown_link(obj.path, '')})"
        return f"[{text}]({markdown_link(module_of(obj).path, anchor(obj))})"

    return pattern.sub(fix, markdown)
