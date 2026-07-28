#!/usr/bin/env python3
"""Sums ProLeak debug reports (Mods > Advanced > Share report) to show what to fix first.

Usage: tools/debug-report.py REPORT.json...

For each area the harness compares, it prints how many games diverge there and the first
divergence of each, then the spawn breakdown rows of the recorder's own lane (the only lane whose
commands a capture holds; the other players' lanes differ by design), most divergent first, and
the games that could not be compared, with why.
"""
import collections
import json
import re
import sys


def load(paths):
    games = []
    for path in paths:
        with open(path, encoding="utf-8") as f:
            report = json.load(f)
        for game in report.get("reports", []):
            game["_report"] = path
            game["_proleak"] = report.get("proleak_version", "")
            games.append(game)
    return games


def own_rows(game):
    """The spawn breakdown rows of the recorder's lane: (type, divergences)."""
    slot = game.get("slot")
    for area in game.get("areas", []):
        if area.get("area") != "spawns":
            continue
        for row in area.get("breakdown", []):
            m = re.match(r"(\S+) owner (\d+): reference (\d+), ProLeak (\d+), divergences (\d+)", row)
            if m and int(m.group(2)) == slot and int(m.group(5)) > 0:
                yield m.group(1), int(m.group(5))


def summarize(games):
    lines = []
    compared = [g for g in games if "skipped" not in g]
    lines.append(f"{len(games)} game(s), {len(compared)} compared, {sum(1 for g in compared if g.get('matches'))} matching")
    by_area = collections.defaultdict(list)
    for g in compared:
        for area in g.get("areas", []):
            if area.get("divergences", 0) > 0:
                by_area[area["area"]].append((g["file"], area.get("first") or ""))
    for area, hits in sorted(by_area.items(), key=lambda kv: -len(kv[1])):
        lines.append(f"{area}: {len(hits)} game(s) diverge")
        for file, first in hits[:5]:
            lines.append(f"  {file}: {first}")
    own = collections.Counter()
    for g in compared:
        for unit, n in own_rows(g):
            own[unit] += n
    if own:
        lines.append("the recorder's own lane, spawn divergences by type:")
        for unit, n in own.most_common(20):
            lines.append(f"  {unit}: {n}")
    unsupported = collections.Counter()
    for g in compared:
        unsupported.update(g.get("unsupported", {}))
    if unsupported:
        lines.append("client messages the match does not take:")
        for name, n in unsupported.most_common(10):
            lines.append(f"  {name}: {n}")
    for g in games:
        if "skipped" in g:
            lines.append(f"skipped {g['file']}: {g['skipped']}")
    return lines


def main(argv):
    if len(argv) < 2:
        print(__doc__.strip(), file=sys.stderr)
        return 2
    print("\n".join(summarize(load(argv[1:]))))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
