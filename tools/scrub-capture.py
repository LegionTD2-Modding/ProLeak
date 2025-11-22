#!/usr/bin/env python3
"""Replaces account ids and player names in a capture (format 2) with stable placeholders.

Usage: scrub-capture.py SOURCE DEST [--from-tick N] [--to-tick N] [--name NAME ...]

Account ids (16 hex digits) become P1, P2, ... and player names name1, name2, ..., numbered by
first appearance, in keys and values alike. Names are taken from the game's player fields and
from --name. A session ticket, if one is present, is emptied. Menu chat-room messages are
dropped, and so are lines that are not JSON. A tick range keeps the header and footer and the
messages inside it. The output is checked before it is kept: if any id or name survives, DEST is
removed and the exit status is 1.
"""
import argparse
import json
import pathlib
import re
import sys
from dataclasses import dataclass

ID = re.compile(r"(?<![0-9A-Fa-f])[0-9A-F]{16}(?![0-9A-Fa-f])")
NAME_LISTS = {"displayNames", "subscribersDisplayNames", "occupants"}
NAME_KEYS = {"DisplayName", "displayName", "playerName"}
PLAYER_MESSAGES = {"SyncPlayerControllerMessage", "ForceSyncPlayerMessage", "PostGameStatsMessage"}
DROPPED_PREFIX = "RefreshChatRoom"
SECRET_KEYS = {"sessionTicket"}


class ScrubError(Exception):
    pass


@dataclass
class Report:
    ids: int = 0
    names: int = 0
    dropped: int = 0
    unreadable: int = 0
    kept: int = 0


class Table:
    def __init__(self, extra_names=()):
        self.ids = {}
        self.names = {}
        for n in extra_names:
            self.name(n)
        self._pattern = None

    def id(self, value):
        return self.ids.setdefault(value, f"P{len(self.ids) + 1}")

    def name(self, value):
        if not isinstance(value, str) or not value or value.startswith("_") or ID.fullmatch(value):
            return
        if value not in self.names:
            self.names[value] = f"name{len(self.names) + 1}"
            self._pattern = None

    def pattern(self):
        if self._pattern is None and self.names:
            alternatives = "|".join(re.escape(n) for n in sorted(self.names, key=len, reverse=True))
            self._pattern = re.compile(rf"(?<!\w)(?:{alternatives})(?!\w)")
        return self._pattern

    def text(self, value):
        value = ID.sub(lambda m: self.id(m.group(0)), value)
        p = self.pattern()
        return p.sub(lambda m: self.names[m.group(0)], value) if p else value

    def key(self, value):
        return ID.sub(lambda m: self.id(m.group(0)), value)


def _parse(text):
    try:
        o = json.loads(text)
    except ValueError:
        return None
    return o if isinstance(o, dict) else None


def _collect(o, table, player, key=None):
    if isinstance(o, dict):
        for k, v in o.items():
            ID.sub(lambda m: table.id(m.group(0)), k)
            _collect(v, table, player, k)
    elif isinstance(o, list):
        for v in o:
            if key in NAME_LISTS:
                table.name(v)
            _collect(v, table, player, key)
    elif isinstance(o, str):
        for m in ID.finditer(o):
            table.id(m.group(0))
        if key in NAME_KEYS or (player and key == "name"):
            table.name(o)


def _rewrite(o, table):
    if isinstance(o, dict):
        return {table.key(k): "" if k in SECRET_KEYS else _rewrite(v, table) for k, v in o.items()}
    if isinstance(o, list):
        return [_rewrite(v, table) for v in o]
    if isinstance(o, str):
        return table.text(o)
    return o


def _kind(o):
    if "header" in o:
        return "header"
    if "footer" in o:
        return "footer"
    return "message"


def _wanted(o, from_tick, to_tick):
    tick = o.get("tick", 0)
    return (from_tick is None or tick >= from_tick) and (to_tick is None or tick <= to_tick)


def collect(lines, table):
    for text in lines:
        o = _parse(text)
        if o is None or str(o.get("name", "")).startswith(DROPPED_PREFIX):
            continue
        if _kind(o) == "message":
            _collect(o.get("msg"), table, o.get("name") in PLAYER_MESSAGES)
        else:
            _collect(o, table, False)


def rewrite(lines, table, report, from_tick=None, to_tick=None):
    for text in lines:
        if not text.strip():
            continue
        o = _parse(text)
        if o is None:
            report.unreadable += 1
            continue
        kind = _kind(o)
        if kind == "message":
            if str(o.get("name", "")).startswith(DROPPED_PREFIX):
                report.dropped += 1
                continue
            if not _wanted(o, from_tick, to_tick):
                continue
            o["msg"] = _rewrite(o.get("msg"), table)
        else:
            o = _rewrite(o, table)
        report.kept += 1
        yield json.dumps(o, separators=(",", ":"))


def check(lines, secrets):
    """Raises ScrubError naming the first secret (id or name) still present in a string or key."""
    names = [s for s in secrets if not ID.fullmatch(s)]
    pattern = re.compile(rf"(?<!\w)(?:{'|'.join(re.escape(n) for n in names)})(?!\w)") if names else None
    ids = set(secrets) - set(names)

    def strings(o):
        if isinstance(o, dict):
            for k, v in o.items():
                yield k, False
                yield from strings(v)
        elif isinstance(o, list):
            for v in o:
                yield from strings(v)
        elif isinstance(o, str):
            yield o, True

    for number, text in enumerate(lines, 1):
        o = _parse(text)
        if o is None:
            raise ScrubError(f"line {number} is not JSON")
        for s, is_value in strings(o):
            for m in ID.finditer(s):
                if m.group(0) in ids:
                    raise ScrubError(f"line {number} still holds an account id")
            if is_value and pattern and (m := pattern.search(s)):
                raise ScrubError(f"line {number} still holds the name {m.group(0)}")


def scrub_lines(lines, extra_names=(), from_tick=None, to_tick=None):
    table = Table(extra_names)
    collect(lines, table)
    report = Report()
    out = list(rewrite(lines, table, report, from_tick, to_tick))
    report.ids, report.names = len(table.ids), len(table.names)
    check(out, set(table.ids) | set(table.names))
    return out, report


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("source", type=pathlib.Path)
    parser.add_argument("dest", type=pathlib.Path)
    parser.add_argument("--from-tick", type=int)
    parser.add_argument("--to-tick", type=int)
    parser.add_argument("--name", action="append", default=[], help="a further name to replace")
    args = parser.parse_args(argv)
    if args.source.resolve() == args.dest.resolve():
        print("scrub-capture: SOURCE and DEST are the same file", file=sys.stderr)
        return 2

    def source():
        with args.source.open(encoding="utf-8") as f:
            yield from f

    table = Table(args.name)
    collect(source(), table)
    report = Report()
    with args.dest.open("w", encoding="utf-8") as out:
        for text in rewrite(source(), table, report, args.from_tick, args.to_tick):
            out.write(text + "\n")
    report.ids, report.names = len(table.ids), len(table.names)
    try:
        with args.dest.open(encoding="utf-8") as f:
            check(f, set(table.ids) | set(table.names))
    except ScrubError as e:
        args.dest.unlink()
        print(f"scrub-capture: {e}; {args.dest} removed", file=sys.stderr)
        return 1
    print(f"scrub-capture: {report.kept} lines kept, {report.ids} ids and {report.names} names replaced, "
          f"{report.dropped} chat-room lines and {report.unreadable} unreadable lines dropped", file=sys.stderr)
    return 0


if __name__ == "__main__":
    sys.exit(main())
