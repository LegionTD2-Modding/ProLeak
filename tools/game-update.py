#!/usr/bin/env python3
"""After a game update is installed: what changed and what ProLeak needs for it.

Reads the installed game (its version and Steam build) and keeps a copy of its client assemblies
and map rules with the report, so the next update compares with them. It decompiles this build
and the one before into a temporary folder and keeps their diff, regenerates ProLeak's game files
(tools/make-refs.sh: the refs, the message table, the event catalog and its pages, the
fingerprints, the docs' game tables and the game pin), extracts the maps (tools/extract-map.sh),
runs the map rules report when a command for it is given, runs every test suite against the new
files and builds the site. It ends with one report: a to-do list first, then what changed in the
client code, the network messages, the map data, the rules, the tests and the docs.

usage: tools/game-update.py --game DIR [--out DIR] [--maps DIR] [--rules DIR] [--before DIR]
                            [--rules-command CMD] [--extra-tests NAME=CMD] [--steps STEP,...]

Steps, in order: decompile, refs, maps, rules, tests, site (all by default). Nothing is committed:
the regenerated files stay in the working tree for review.
"""
import argparse
import datetime
import filecmp
import hashlib
import json
import os
import re
import shlex
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ElementTree
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HOME = os.path.expanduser("~")
STEPS = ("decompile", "refs", "maps", "rules", "tests", "site")
# The game's assemblies the decompile keeps, and the map whose rules it decompiles.
CLIENT_ASSEMBLIES = ("Assembly-CSharp", "GameData", "Natives")
RULES_MAP = "legiontd2"
# The copy of a build's game files kept with its report, which the next update compares with.
KEPT = "game"
GAME_SOURCES = re.compile(r"^<!-- game-sources (.*?) -->$", re.M)
HEADING = re.compile(r"^## (.+)$", re.M)


# Reading

def pin(key, versions_yml):
    """A pin of a versions.yml text, without its quotes."""
    for line in versions_yml.splitlines():
        if line.startswith(key + ":"):
            return line.split(":", 1)[1].strip().strip('"')
    raise KeyError(f"versions.yml has no {key} pin")


def steam_build(manifest):
    """The build id of a Steam app manifest (appmanifest_<app>.acf), or None."""
    match = re.search(r'"buildid"\s+"(\d+)"', manifest or "")
    return match.group(1) if match else None


def fingerprint_changes(before, after):
    """The game members ProLeak uses whose print changed or that went, from two fingerprints.json
    texts: [(member, features, "changed" | "missing")], and the features they turn off."""
    old = json.loads(before).get("members", {})
    new = json.loads(after).get("members", {})
    changes = []
    for key, member in sorted(old.items()):
        features = member.get("features", [])
        if key not in new:
            changes.append((key, features, "missing"))
        elif new[key].get("print") != member.get("print"):
            changes.append((key, features, "changed"))
    off = sorted({f for _, features, _ in changes for f in features})
    return changes, off


def message_changes(before, after):
    """The network messages added, removed and given a new tag or subject, from two messages.tsv texts."""
    def rows(text):
        out = {}
        for line in text.splitlines():
            if not line or line.startswith("#"):
                continue
            name, tag, subject = line.split("\t")[:3]
            out[name.rsplit(".", 1)[-1]] = (tag, subject)
        return out
    old, new = rows(before), rows(after)
    added = sorted(set(new) - set(old))
    removed = sorted(set(old) - set(new))
    moved = sorted((n, old[n], new[n]) for n in set(old) & set(new) if old[n] != new[n])
    return added, removed, moved


def event_names(catalog):
    """The event names of an events.json text (one event per line)."""
    return set(re.findall(r'^\{"name":"([^"]+)"', catalog, re.M))


def _value(text):
    """A map data value without its type prefix (`int:::12` is `12`)."""
    text = (text or "").strip()
    return text.split(":::", 1)[1] if ":::" in text else text


def _table(path):
    rows = {}
    for row in ElementTree.parse(path).getroot():
        key = row.get("id")
        if key is not None:
            rows[key] = {field.tag: _value(field.text) for field in row}
    return rows


def map_diff(before, after):
    """Each data file's changes between two extracted map folders:
    {file: {"added": [id], "removed": [id], "changed": {id: [(field, old, new)]}}}, files that
    changed only."""
    out = {}
    names = sorted(set(os.listdir(before)) | set(os.listdir(after)))
    for name in (n for n in names if n.endswith(".xml")):
        old_path, new_path = os.path.join(before, name), os.path.join(after, name)
        old = _table(old_path) if os.path.exists(old_path) else {}
        new = _table(new_path) if os.path.exists(new_path) else {}
        changed = {}
        for key in sorted(set(old) & set(new)):
            fields = sorted(set(old[key]) | set(new[key]))
            diffs = [(f, old[key].get(f, ""), new[key].get(f, "")) for f in fields if old[key].get(f, "") != new[key].get(f, "")]
            if diffs:
                changed[key] = diffs
        entry = {"added": sorted(set(new) - set(old)), "removed": sorted(set(old) - set(new)), "changed": changed}
        if entry["added"] or entry["removed"] or changed:
            out[name] = entry
    return out


# What a decompile holds besides the game's own code.
_NOT_CODE = ("Properties/AssemblyInfo.cs",)


def tree_changes(before, after, suffix=".cs"):
    """The files with `suffix` added, removed and changed between two folders, by relative path.
    A decompile that keeps its files under src/ compares with one that does not."""
    def files(root):
        found = {}
        for folder, _, names in os.walk(root):
            for name in names:
                if name.endswith(suffix):
                    full = os.path.join(folder, name)
                    rel = os.path.relpath(full, root).replace(os.sep, "/")
                    rel = rel[len("src/"):] if rel.startswith("src/") else rel
                    if rel not in _NOT_CODE:
                        found[rel] = full
        return found
    old, new = files(before), files(after)
    changed = sorted(p for p in set(old) & set(new) if not filecmp.cmp(old[p], new[p], shallow=False))
    return sorted(set(new) - set(old)), sorted(set(old) - set(new)), changed


def class_names(paths):
    """The class names of decompiled file paths (a file is named after its class)."""
    return sorted({os.path.splitext(os.path.basename(p))[0] for p in paths})


def rule_report(text):
    """What a rule report (RuleReport) lists: {"ported": [rule], "unported": [rule], "tuning":
    [(field, before, after, woke)], "lists": {section: [item]}}."""
    out = {"ported": [], "unported": [], "tuning": [], "lists": {}}
    section = None
    for line in text.splitlines():
        if line.startswith("## "):
            section = line[3:].strip()
            continue
        if line.startswith("### ") and section in ("Changed rules ProLeak ports", "Changed rules with no port"):
            out["ported" if section == "Changed rules ProLeak ports" else "unported"].append(line[4:].strip())
        elif section == "Tuning values" and line.startswith("| ") and not line.startswith(("| Field", "|---")):
            cells = [c.strip() for c in line.strip("|").split("|")]
            out["tuning"].append((cells[0], cells[1], cells[2], bool(cells[3]) if len(cells) > 3 else False))
        elif section and line.startswith("- "):
            out["lists"].setdefault(section, []).append(line[2:].strip())
    return out


def rule_names(rules):
    """The simple type names of rule names (`server_triggers.Gameplay.Waves.SpawnWave+Inner` is `SpawnWave`)."""
    return sorted({r.split("+", 1)[0].rsplit(".", 1)[-1] for r in rules})


def doc_sections(markdown):
    """Each `##` section of a page with the game sources it names: [(heading, rules, client)]."""
    sections = []
    starts = [(m.start(), m.group(1).strip()) for m in HEADING.finditer(markdown)]
    for i, (start, heading) in enumerate(starts):
        end = starts[i + 1][0] if i + 1 < len(starts) else len(markdown)
        rules, client = set(), set()
        for marker in GAME_SOURCES.findall(markdown[start:end]):
            for part in marker.split(";"):
                kind, _, names = part.partition(":")
                target = rules if kind.strip() == "rules" else client if kind.strip() == "client" else None
                if target is None:
                    raise ValueError(f"section {heading}: game-sources part {part.strip()!r} is neither rules nor client")
                target.update(n.strip() for n in names.split(",") if n.strip())
        sections.append((heading, sorted(rules), sorted(client)))
    return sections


def sections_to_recheck(pages, changed_rules, changed_classes):
    """The doc sections whose game sources changed: [(page, heading, [source])]."""
    rules, classes = set(changed_rules), set(changed_classes)
    out = []
    for page, markdown in sorted(pages.items()):
        for heading, section_rules, section_client in doc_sections(markdown):
            hit = sorted(set(section_rules) & rules) + sorted(set(section_client) & classes)
            if hit:
                out.append((page, heading, hit))
    return out


CHECK_CLASS = re.compile(r"^\s*(?:\w+\s+)*class\s+(\w+)\s*:\s*RequestCheck\b")
CODE_MARKER = re.compile(r"^\s*// game-sources (.*)$")
CODE_EVENTS = re.compile(r"^\s*// events: (.*)$")
MAPPING = re.compile(r'new CuratedMapping\("([a-z_.]+)",\s*"(\w+)"')


def _names(text):
    return [n.strip() for n in text.split(",") if n.strip()]


def request_checks(sources):
    """Each request check's event with the client classes it mirrors and the messages it guards,
    from the check sources' `// game-sources` and `// events:` comments and the curated mappings:
    [(event, [class], [message])], by event. A check class without the comments is an error."""
    classes, messages = {}, {}
    for path, text in sorted(sources.items()):
        for event, message in MAPPING.findall(text):
            messages.setdefault(event, [])
            if message not in messages[event]:
                messages[event].append(message)
        lines = text.splitlines()
        for i, line in enumerate(lines):
            if not CODE_MARKER.match(line) or (i > 0 and CODE_MARKER.match(lines[i - 1]) or i > 0 and CODE_EVENTS.match(lines[i - 1])):
                continue
            block, client, events, end = [], [], None, i
            while end < len(lines) and (CODE_MARKER.match(lines[end]) or CODE_EVENTS.match(lines[end])):
                block.append(lines[end])
                end += 1
            for comment in block:
                marker, listed = CODE_MARKER.match(comment), CODE_EVENTS.match(comment)
                if listed:
                    events = _names(listed.group(1))
                    continue
                for part in marker.group(1).split(";"):
                    kind, _, names = part.partition(":")
                    if kind.strip() not in ("client", "hud"):
                        raise ValueError(f"{path}: game-sources part {part.strip()!r} is neither client nor hud")
                    if kind.strip() == "client":
                        client += _names(names)
            if events is None:
                raise ValueError(f"{path}:{i + 1}: a game-sources marker with no events line")
            for event in events:
                classes.setdefault(event, [])
                classes[event] += [c for c in client if c not in classes[event]]
        for i, line in enumerate(lines):
            check = CHECK_CLASS.match(line)
            if check and not (i > 0 and (CODE_MARKER.match(lines[i - 1]) or CODE_EVENTS.match(lines[i - 1]))):
                raise ValueError(f"{path}: {check.group(1)} has no game-sources marker")
    return [(event, sorted(classes[event]), messages.get(event, [])) for event in sorted(classes)]


def checks_to_recheck(checks, changed_classes, changed_messages):
    """The request checks whose client classes or messages changed: [(event, [class], [message])]."""
    classes, msgs = set(changed_classes), set(changed_messages)
    out = []
    for event, sources, guarded in checks:
        hit_classes, hit_messages = sorted(set(sources) & classes), sorted(set(guarded) & msgs)
        if hit_classes or hit_messages:
            out.append((event, hit_classes, hit_messages))
    return out


def message_print_changes(before, after):
    """The messages whose print changed or that went, from two catalog/history files: [name]."""
    old = json.loads(before).get("messages", {})
    new = json.loads(after).get("messages", {})
    return sorted(m["name"] for key, m in old.items() if key not in new or new[key].get("print") != m.get("print"))


# A value the client's HUD files fix and a check copies: (HUD file, its pattern, source file, its pattern).
HUD_VALUES = [
    ("chat-views.js", re.compile(r'maxLength: "(\d+)" /\* should correspond with what is allowed by server'),
     "MessageChecks.cs", re.compile(r"ChatLength = (\d+);")),
]


def hud_value_changes(hud, sources):
    """The HUD values a check copies that the game no longer shows as copied: [(HUD file, source
    file, kept value, game value or None when the HUD file lost it)]."""
    out = []
    for hud_file, hud_pattern, source_file, source_pattern in HUD_VALUES:
        kept = source_pattern.search(sources.get(source_file, ""))
        shown = hud_pattern.search(hud.get(hud_file, ""))
        kept_value = kept.group(1) if kept else None
        shown_value = shown.group(1) if shown else None
        if kept_value != shown_value:
            out.append((hud_file, source_file, kept_value, shown_value))
    return out


def dotnet_failures(output):
    """The failed tests of `dotnet test` output: [(test, message lines)]."""
    failures, current = [], None
    for line in output.splitlines():
        match = re.match(r"^\s*Failed (\S+) \[", line)
        if match:
            current = (match.group(1), [])
            failures.append(current)
            continue
        if current is None:
            continue
        if re.match(r"^\s*Stack Trace:", line) or re.match(r"^\s*(Passed|Failed)!", line):
            current = None
        elif line.strip() and not re.match(r"^\s*Error Message:", line) and len(current[1]) < 40:
            current[1].append(line.rstrip())
    return failures


def pytest_failures(output):
    return [(m, []) for m in re.findall(r"^FAILED (\S+)", output, re.M)]


def node_failures(output):
    return [(m.strip(), []) for m in re.findall(r"^not ok \d+ - (.+)$", output, re.M)]


# The to-do list

def todo(r):
    """The to-do list of a run's findings (a dict the steps fill), most urgent first."""
    items = []
    for step, (code, log) in r.get("failed_steps", {}).items():
        items.append(f"The {step} step failed (exit {code}): read {log}.")
    fp = r.get("fingerprints")
    if fp is not None:
        changes, off = fp
        if changes:
            items.append(f"{len(changes)} game members ProLeak uses changed or went: the released ProLeak turns off "
                         f"{', '.join(off)} on game {r['version']}. Check each member below against the client diff, "
                         "fix what moved, then release ProLeak built for this version.")
        else:
            items.append(f"Every game member ProLeak uses is unchanged: the released ProLeak keeps every feature on in game "
                         f"{r['version']}. Release it again only for the regenerated files.")
    msgs = r.get("messages")
    if msgs and any(msgs):
        added, removed, moved = msgs
        items.append(f"Network messages changed ({len(added)} added, {len(removed)} removed, {len(moved)} renumbered): "
                     "recordings of this version play back only with a ProLeak release that knows them.")
    rules = r.get("rules")
    if rules:
        for rule in rules["ported"]:
            items.append(f"Port the change of rule {rule} (the rule report names the code that ports it).")
        for rule in rules["unported"]:
            items.append(f"Read the changed rule {rule}: port it, or record it as not ported.")
        for field, before, after, woke in rules["tuning"]:
            if woke:
                items.append(f"Tuning value {field} moved from {before} to {after} and wakes code the local server does not play.")
        for section, entries in rules["lists"].items():
            if section.lower().startswith("added"):
                for entry in entries:
                    items.append(f"New rule {entry}: port it, or record it as not ported.")
    for suite, failures in r.get("test_failures", {}).items():
        for test, _ in failures:
            items.append(f"Fix the failing test {test} ({suite}).")
    data = r.get("map_data") or {}
    new_units = [u for diff in data.values() for u in diff.get("units.xml", {}).get("added", [])]
    if new_units:
        items.append(f"New units: {', '.join(sorted(set(new_units)))}. The tests check that the local server plays every "
                     "ability they carry; check their abilities against their tooltips in a local game.")
    for page, heading, sources in r.get("recheck", []):
        items.append(f"Recheck docs/{page}, section {heading}: its game sources changed ({', '.join(sources)}).")
    for event, classes, messages in r.get("request_recheck", []):
        if classes:
            items.append(f"Recheck the request check of {event}: its game sources changed ({', '.join(classes)}).")
        for message in messages:
            items.append(f"Recheck the request check of {event}: its message {message} changed.")
    for hud_file, source_file, kept, shown in r.get("hud_values", []):
        now = f"now reads {shown}" if shown is not None else "no longer shows the value"
        items.append(f"The game's {hud_file} {now} where {source_file} keeps {kept}: update the check.")
    if r.get("site") not in (None, 0):
        items.append("The site does not build: read the site log.")
    if r.get("worktree"):
        items.append("Review and commit the regenerated files: " + ", ".join(r["worktree"]) + ".")
    return items


# Running

class Run:
    def __init__(self, out, env=None):
        self.out = out
        self.logs = os.path.join(out, "logs")
        os.makedirs(self.logs, exist_ok=True)
        self.env = dict(os.environ, **(env or {}))
        self.findings = {"failed_steps": {}, "test_failures": {}}

    def sh(self, name, args, cwd=ROOT, required=False):
        """Runs a command, keeps its output in logs/<name>.log and returns (exit code, output)."""
        log = os.path.join(self.logs, name + ".log")
        print(f"STEP: {name}: {' '.join(args)}", flush=True)
        started = datetime.datetime.now()
        proc = subprocess.run(args, cwd=cwd, env=self.env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        with open(log, "w") as f:
            f.write(proc.stdout)
        print(f"STEP RESULT: {name} -> exit {proc.returncode} ({(datetime.datetime.now() - started).seconds} s)", flush=True)
        if proc.returncode != 0 and required:
            self.findings["failed_steps"][name] = (proc.returncode, os.path.relpath(log, self.out))
        return proc.returncode, proc.stdout


def git(args, cwd=ROOT):
    return subprocess.run(["git", *args], cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True).stdout


def decompile_order(label):
    """How builds sort, oldest first: by game version (`26.10a` after `26.10`), and a Steam build
    (`build26243044`) after every version, by its id."""
    build = re.fullmatch(r"build(\d+)", label)
    if build:
        return (1, [int(build.group(1))])
    return (0, [(0, int(p), "") if p.isdigit() else (1, 0, p) for p in re.findall(r"\d+|[^\d.]+", label)])


def run_label(name):
    """The build label of a report folder (`26.11b-build26742156` is `build26742156`)."""
    return name.split("-", 1)[1] if "-" in name else name


def previous_run(out_root, current):
    """The report folder of the build just before `current` that kept its game files, or None."""
    mine = decompile_order(run_label(os.path.basename(current)))
    found = []
    for name in os.listdir(out_root) if os.path.isdir(out_root) else []:
        path = os.path.join(out_root, name)
        if path != current and os.path.isdir(os.path.join(path, KEPT)):
            order = decompile_order(run_label(name))
            if order < mine:
                found.append((order, path))
    return max(found)[1] if found else None


def map_zip(game):
    return os.path.join(game, "Legion TD 2_Data", "StreamingAssets", "Maps", RULES_MAP + ".zip")


def keep_game_files(game, kept):
    """Copies the client assemblies the report decompiles and the map's rules DLL into `kept`."""
    os.makedirs(kept, exist_ok=True)
    managed = os.path.join(game, "Legion TD 2_Data", "Managed")
    for asm in CLIENT_ASSEMBLIES:
        shutil.copy2(os.path.join(managed, asm + ".dll"), os.path.join(kept, asm + ".dll"))
    with zipfile.ZipFile(map_zip(game)) as z:
        with z.open("server_triggers.dll") as src, open(os.path.join(kept, "server_triggers.dll"), "wb") as dst:
            shutil.copyfileobj(src, dst)


def game_files_of(before):
    """The kept game files of `before`: a report folder holding them, a folder of them, or a game
    folder (copied first). None when `before` holds none."""
    for folder in (os.path.join(before, KEPT), before):
        if all(os.path.exists(os.path.join(folder, n)) for n in [a + ".dll" for a in CLIENT_ASSEMBLIES] + ["server_triggers.dll"]):
            return folder
    if os.path.exists(os.path.join(before, "Legion TD 2_Data", "Managed")) and os.path.exists(map_zip(before)):
        return before
    return None


def decompile(run, game, out_root, ilspy, before=None):
    """Keeps this build's game files, then decompiles them and the previous build's into a
    temporary folder and keeps the diffs of the client code and the map rules."""
    r = run.findings
    managed = os.path.join(game, "Legion TD 2_Data", "Managed")
    kept = os.path.join(run.out, KEPT)
    keep_game_files(game, kept)
    if before:
        older = game_files_of(before)
        if older is None:
            r["failed_steps"]["decompile"] = (1, f"{before} holds no game files to compare with")
            return
        if older == before and os.path.isdir(os.path.join(before, "Legion TD 2_Data")):
            with tempfile.TemporaryDirectory(prefix="proleak-before-") as tmp:
                keep_game_files(before, tmp)
                return _compare(run, managed, tmp, kept, os.path.basename(os.path.normpath(before)), ilspy)
        label = os.path.basename(os.path.normpath(before))
    else:
        previous = previous_run(out_root, run.out)
        if previous is None:
            r["decompile_note"] = (f"No earlier build to compare with: this build's game files are kept in `{kept}`, "
                                   "and the next update compares with them.")
            return
        older, label = os.path.join(previous, KEPT), os.path.basename(previous)
    _compare(run, managed, older, kept, label, ilspy)


def _compare(run, managed, older, newer, label, ilspy):
    r = run.findings
    r["client_changes"], r["rules_changes"], r["changed_classes"] = {}, {}, []
    with tempfile.TemporaryDirectory(prefix="proleak-decompile-") as tmp:
        for side, folder in (("before", older), ("after", newer)):
            for asm in CLIENT_ASSEMBLIES:
                target = os.path.join(tmp, side, "client", asm)
                run.sh(f"decompile-{side}-{asm}", ilspy + ["-p", "-o", target, "-r", managed, os.path.join(folder, asm + ".dll")], required=True)
            run.sh(f"decompile-{side}-rules", ilspy + ["-p", "-o", os.path.join(tmp, side, "rules"), "-r", managed,
                                                      os.path.join(folder, "server_triggers.dll")], required=True)
        for kind in ("client", "rules"):
            old, new = os.path.join(tmp, "before", kind), os.path.join(tmp, "after", kind)
            if not (os.path.isdir(old) and os.path.isdir(new)):
                continue
            added, removed, changed = tree_changes(old, new)
            r[kind + "_changes"] = {"before": label, "after": r["label"], "added": added, "removed": removed, "changed": changed}
            if kind == "client":
                r["changed_classes"] = class_names(added + removed + changed)
            diff = subprocess.run(["diff", "-ruN", "-x", "*.csproj", "before/" + kind, "after/" + kind], cwd=tmp,
                                  stdout=subprocess.PIPE, text=True).stdout
            with open(os.path.join(run.out, kind + ".diff"), "w") as f:
                f.write(diff)


def refs(run, game):
    r = run.findings
    before = {p: git(["show", "HEAD:" + p]) for p in ("refs/fingerprints.json", "refs/messages.tsv", "catalog/events.json")}
    code, _ = run.sh("make-refs", ["tools/make-refs.sh", game], required=True)
    if code != 0:
        return
    def read(p):
        with open(os.path.join(ROOT, p)) as f:
            return f.read()
    r["fingerprints"] = fingerprint_changes(before["refs/fingerprints.json"], read("refs/fingerprints.json"))
    r["messages"] = message_changes(before["refs/messages.tsv"], read("refs/messages.tsv"))
    old_events, new_events = event_names(before["catalog/events.json"]), event_names(read("catalog/events.json"))
    r["events"] = (sorted(new_events - old_events), sorted(old_events - new_events))
    old_history, new_history = f"catalog/history/{r['built_before']}.json", f"catalog/history/{r['version']}.json"
    if os.path.exists(os.path.join(ROOT, new_history)):
        old = subprocess.run(["git", "show", "HEAD:" + old_history], cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True)
        if old.returncode == 0:
            r["message_prints"] = message_print_changes(old.stdout, read(new_history))


def maps(run, game, maps_dir, rules_dir, built_before):
    r = run.findings
    code, _ = run.sh("extract-map", ["tools/extract-map.sh", game, maps_dir, rules_dir], required=True)
    if code != 0:
        return
    new = os.path.join(maps_dir, r["version"])
    candidates = [built_before] if built_before != r["version"] and os.path.isdir(os.path.join(maps_dir, built_before)) else []
    candidates += sorted((v for v in os.listdir(maps_dir) if v != r["version"]), key=lambda v: os.path.getmtime(os.path.join(maps_dir, v)), reverse=True)
    if not candidates:
        return
    old = os.path.join(maps_dir, candidates[0])
    r["maps_before"] = candidates[0]
    r["map_data"] = {m: map_diff(os.path.join(old, m), os.path.join(new, m))
                     for m in sorted(os.listdir(new)) if os.path.isdir(os.path.join(old, m))}
    def digest(path):
        with open(path, "rb") as f:
            return hashlib.sha256(f.read()).hexdigest()
    rules_old, rules_new = (os.path.join(d, RULES_MAP, "server_triggers.dll") for d in (old, new))
    r["rules_moved"] = not (os.path.exists(rules_old) and os.path.exists(rules_new) and digest(rules_old) == digest(rules_new))


def rules(run, command, rules_dir):
    """Runs the map rules report: `command MAP RULES_DIR`, which prints `rule-report: <report.md>`."""
    r = run.findings
    if r.get("rules_moved") is False:
        r["rules"] = {"ported": [], "unported": [], "tuning": [], "lists": {}}
        r["rules_note"] = f"The map rules are the same build as in game {r.get('maps_before')}."
        return
    if not command:
        r["rules_note"] = "No map rules report: no command for it was given (--rules-command)."
        return
    code, output = run.sh("rule-report", shlex.split(command) + [RULES_MAP, rules_dir], required=True)
    match = re.search(r"rule-report: (\S+\.md)", output)
    if code != 0 or not match:
        r["rules_note"] = output.strip().splitlines()[-1] if output.strip() else "no rule report"
        return
    with open(match.group(1)) as f:
        r["rules"] = rule_report(f.read())
    r["rules_report"] = match.group(1)
    uncovered = os.path.join(rules_dir, RULES_MAP, "uncovered.txt")
    if os.path.exists(uncovered):
        with open(uncovered) as f:
            r["uncovered"] = [l.strip() for l in f if l.strip()]


def python_env():
    out = subprocess.run([os.path.join(ROOT, "tools", "py-env.sh")], stdout=subprocess.PIPE, text=True).stdout
    return dict(line.split("=", 1) for line in out.splitlines() if "=" in line)


def tests(run, extra):
    """Runs ProLeak's suites, then each extra suite (`NAME=COMMAND`, run by the shell here)."""
    r = run.findings
    # The suites run as CI runs them, through the Makefile.
    make = ["make", "--no-print-directory"]
    suites = [
        ("ProLeak", make + ["test-cs"], ROOT, dotnet_failures),
        ("python", make + ["test-python"], ROOT, pytest_failures),
        ("tools", make + ["test-tools"], ROOT, pytest_failures),
        ("ui", make + ["test-ui"], ROOT, node_failures),
    ]
    for entry in extra:
        name, _, command = entry.partition("=")
        suites.append((name.strip(), ["sh", "-c", command], ROOT, dotnet_failures))
    r["test_results"] = {}
    for name, args, cwd, failures in suites:
        code, output = run.sh("test-" + name, args, cwd=cwd)
        found = failures(output)
        r["test_results"][name] = code
        if code != 0 and not found:
            found = [(f"{name} suite (exit {code}, see logs/test-{name}.log)", [])]
        if found:
            r["test_failures"][name] = found


def site(run):
    code, _ = run.sh("site", ["tools/docs.sh", "build", "--strict"])
    run.findings["site"] = code


def request_sources():
    """The request checks' sources and the curated specs that map their messages."""
    out = {}
    for folder, pattern in (("Requests", ".cs"), ("Curated", "Specs.cs")):
        path = os.path.join(ROOT, "src", "ProLeak.Core", folder)
        for name in sorted(os.listdir(path)):
            if name.endswith(pattern):
                with open(os.path.join(path, name)) as f:
                    out[f"{folder}/{name}"] = f.read()
    return out


def hud_files(game):
    """The game's HUD files a check copies a value from, by name (empty when the game lacks one)."""
    js = os.path.join(game, "Legion TD 2_Data", "uiresources", "AeonGT", "hud", "js")
    out = {}
    for name, _, _, _ in HUD_VALUES:
        path = os.path.join(js, name)
        if os.path.exists(path):
            with open(path, encoding="utf-8", errors="replace") as f:
                out[name] = f.read()
    return out


def pages():
    docs = os.path.join(ROOT, "docs")
    out = {}
    for name in sorted(os.listdir(docs)):
        if name.endswith(".md"):
            with open(os.path.join(docs, name)) as f:
                out[name] = f.read()
    return out


# The report

def report(r, steps):
    lines = [f"# Game update: {r['version']} ({r['label']})", "",
             f"{datetime.datetime.now():%Y-%m-%d %H:%M}, steps: {', '.join(steps)}. ProLeak was built for game {r['built_before']}.", ""]
    if r.get("decompiler"):
        lines += [f"Decompiled with {r['decompiler']}.", ""]
    if r.get("decompile_note"):
        lines += [r["decompile_note"], ""]
    lines += ["## To do", ""] + [f"{i}. {item}" for i, item in enumerate(todo(r), 1)] + [""]

    for kind, title in (("client", "Client code"), ("rules", "Map rules code")):
        c = r.get(kind + "_changes")
        if c:
            lines += [f"## {title}", "", f"From {c['before']} to {c['after']}: {len(c['changed'])} files changed, "
                      f"{len(c['added'])} added, {len(c['removed'])} removed. The whole diff is `{kind}.diff`.", ""]
            lines += [f"- {state} `{p}`" for state, paths in (("changed", c["changed"]), ("added", c["added"]), ("removed", c["removed"]))
                      for p in paths[:200]] + [""]
    fp = r.get("fingerprints")
    if fp:
        changes, off = fp
        lines += ["## Game members ProLeak uses", ""]
        lines += [f"- {state}: `{member}` ({', '.join(features)})" for member, features, state in changes] or ["None changed."]
        lines += [""]
    msgs = r.get("messages")
    if msgs:
        added, removed, moved = msgs
        lines += ["## Network messages and events", ""]
        lines += [f"- added {m}" for m in added] + [f"- removed {m}" for m in removed]
        lines += [f"- {m}: tag and subject {a[0]}, {a[1]} became {b[0]}, {b[1]}" for m, a, b in moved]
        new_events, gone_events = r.get("events", ([], []))
        lines += [f"- new event {e}" for e in new_events] + [f"- event gone: {e}" for e in gone_events]
        if not any(msgs) and not new_events and not gone_events:
            lines += ["No message or event changed."]
        lines += [""]
    data = r.get("map_data")
    if data is not None:
        lines += [f"## Map data (from game {r.get('maps_before')})", "",
                  "The local server reads these files at each game start: these changes play without a ProLeak change.", ""]
        for m, files in data.items():
            if not files:
                lines += [f"{m}: no change.", ""]
                continue
            lines += [f"### {m}", ""]
            for name, diff in files.items():
                lines += [f"- `{name}`: {len(diff['added'])} added, {len(diff['removed'])} removed, {len(diff['changed'])} changed"]
                lines += [f"    - added `{k}`" for k in diff["added"][:100]] + [f"    - removed `{k}`" for k in diff["removed"][:100]]
                for key, fields in list(diff["changed"].items())[:150]:
                    lines += [f"    - `{key}`: " + "; ".join(f"{f} `{a}` to `{b}`" for f, a, b in fields[:12])
                              + (f"; and {len(fields) - 12} more" if len(fields) > 12 else "")]
            lines += [""]
    if r.get("rules") is not None or r.get("rules_note"):
        lines += ["## Map rules", ""]
        if r.get("rules_note"):
            lines += [r["rules_note"], ""]
        if r.get("rules_report"):
            lines += [f"The full report is `{r['rules_report']}`.", ""]
        rr = r.get("rules") or {}
        lines += [f"- changed and ported: {x}" for x in rr.get("ported", [])] + [f"- changed, no port: {x}" for x in rr.get("unported", [])]
        lines += [f"- tuning {f}: {a} to {b}" + (" (wakes code the server does not play)" if w else " (read at each game start)")
                  for f, a, b, w in rr.get("tuning", [])]
        for section, entries in rr.get("lists", {}).items():
            lines += [f"- {section}: {e}" for e in entries]
        if r.get("uncovered"):
            lines += [f"- {len(r['uncovered'])} rule types have neither a port nor a not-ported line (uncovered.txt)."]
        lines += [""]
    if r.get("test_results"):
        lines += ["## Tests", ""]
        for suite, code in r["test_results"].items():
            lines += [f"- {suite}: " + ("passed" if code == 0 else f"failed (exit {code}, logs/test-{suite}.log)")]
        for suite, failures in r["test_failures"].items():
            for test, message in failures:
                lines += ["", f"### {test} ({suite})", ""] + (["```text"] + message + ["```"] if message else [])
        lines += [""]
    lines += ["## Docs", ""]
    if r.get("site") is not None:
        lines += ["The site builds with the regenerated files." if r["site"] == 0 else "The site does not build: read logs/site.log."]
    lines += [f"- recheck docs/{p}, {h}: {', '.join(s)} changed" for p, h, s in r.get("recheck", [])] or ["No section's game sources changed."]
    lines += [""]
    if r.get("worktree"):
        lines += ["## Regenerated files", ""] + [f"- `{p}`" for p in r["worktree"]] + [""]
    return "\n".join(lines)


def main(argv=None):
    cache = os.environ.get("XDG_CACHE_HOME") or os.path.join(HOME, ".cache")
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--game", required=True, help="the updated game's folder")
    parser.add_argument("--out", default=os.path.join(cache, "proleak", "updates"),
                        help="where each build's report folder goes; it keeps the build's game files for the next update")
    parser.add_argument("--maps", help="where the maps are extracted, one folder per game version (default: OUT/maps)")
    parser.add_argument("--rules", help="where each build of a map's rules DLL is kept (default: OUT/rules)")
    parser.add_argument("--before", help="compare with this build instead of the previous report's: a report folder, "
                                         "a folder of kept game files or a game folder")
    parser.add_argument("--rules-command", default="", help="the map rules report: run as COMMAND MAP RULES_DIR")
    parser.add_argument("--extra-tests", action="append", default=[], metavar="NAME=COMMAND",
                        help="a test suite to run besides ProLeak's")
    parser.add_argument("--steps", default=",".join(STEPS))
    args = parser.parse_args(argv)
    steps = [s.strip() for s in args.steps.split(",") if s.strip()]
    unknown = [s for s in steps if s not in STEPS]
    if unknown:
        parser.error(f"unknown steps {unknown}; the steps are {', '.join(STEPS)}")
    bad = [e for e in args.extra_tests if "=" not in e or not e.split("=", 1)[0].strip()]
    if bad:
        parser.error(f"--extra-tests takes NAME=COMMAND, not {bad[0]!r}")

    game = args.game
    version_file = os.path.join(game, "gameversion.txt")
    if not os.path.exists(version_file):
        print(f"game-update: no gameversion.txt in {game}", file=sys.stderr)
        return 1
    with open(version_file) as f:
        version = f.read().strip()
    manifest = os.path.join(os.path.dirname(os.path.dirname(game)), "appmanifest_469600.acf")
    build = steam_build(open(manifest).read()) if os.path.exists(manifest) else None
    label = f"build{build}" if build else version
    out = os.path.join(args.out, f"{version}-{label}")
    maps_dir = args.maps or os.path.join(args.out, "maps")
    rules_dir = args.rules or os.path.join(args.out, "rules")
    if os.path.exists(os.path.join(out, "logs")):
        shutil.rmtree(os.path.join(out, "logs"))
    with open(os.path.join(ROOT, "versions.yml")) as f:
        versions = f.read()
    built_before = pin("game", git(["show", "HEAD:versions.yml"]) or versions)

    run = Run(out, python_env() if any(s in steps for s in ("tests", "site")) else None)
    r = run.findings
    r.update(version=version, label=label, built_before=built_before)
    print(f"STEP: environment: game {version} ({label}) in {game}; ProLeak built for {built_before}", flush=True)

    if "decompile" in steps:
        wanted = pin("ilspycmd", versions)
        subprocess.run(["dotnet", "tool", "restore"], cwd=ROOT, stdout=subprocess.DEVNULL)
        ilspy = ["dotnet", "tool", "run", "ilspycmd", "--"]
        found = subprocess.run(ilspy + ["--version"], cwd=ROOT, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True).stdout
        if wanted not in found:
            r["failed_steps"]["decompile"] = (1, f"ilspycmd {wanted} is needed (versions.yml); dotnet tool restore gave {found.strip() or 'none'}")
        else:
            r["decompiler"] = f"ilspycmd {wanted}"
            decompile(run, game, args.out, ilspy, args.before)
    if "refs" in steps:
        refs(run, game)
    if "maps" in steps:
        maps(run, game, maps_dir, rules_dir, built_before)
    if "rules" in steps:
        rules(run, args.rules_command, rules_dir)
    if "tests" in steps:
        tests(run, args.extra_tests)
    if "site" in steps:
        site(run)

    changed_rules = rule_names((r.get("rules") or {}).get("ported", []) + (r.get("rules") or {}).get("unported", []))
    r["recheck"] = sections_to_recheck(pages(), changed_rules, r.get("changed_classes", []))
    sources = request_sources()
    r["request_recheck"] = checks_to_recheck(request_checks(sources), r.get("changed_classes", []), r.get("message_prints", []))
    r["hud_values"] = hud_value_changes(hud_files(game), {os.path.basename(p): text for p, text in sources.items()})
    r["worktree"] = [line[3:] for line in git(["status", "--short"]).splitlines() if line.strip()]
    path = os.path.join(out, "report.md")
    with open(path, "w") as f:
        f.write(report(r, steps))
    print(f"game-update: {path}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
