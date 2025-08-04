#!/usr/bin/env python3
"""Print one value from versions.yml (flat key: value file, stdlib only)."""
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent


def pins():
    out = {}
    for line in (ROOT / "versions.yml").read_text().splitlines():
        line = line.split("#", 1)[0].strip()
        if not line:
            continue
        key, _, value = line.partition(":")
        out[key.strip()] = value.strip().strip('"')
    return out


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("usage: pin.py KEY")
    try:
        print(pins()[sys.argv[1]])
    except KeyError:
        sys.exit(f"no pin named {sys.argv[1]}")
