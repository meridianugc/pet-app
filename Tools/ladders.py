#!/usr/bin/env python3
"""Adds what the "ladderplan" tours found (docs/screens/tours/ladderplan*/ladders-report.txt) to the game's ladder files.

    python3 Tools/ladders.py ladders-report.txt [more files]

Each line is one ladder: the building's box (x z w d), the ladder's foot (x y z), which way it faces, how high it goes,
how far it stands off the wall, and 1 if it leans. The game reads them as 11 floats each, one file per country
(Life/LifeLadders.cs). A building that already has a ladder keeps it.
"""
import os
import re
import struct
import sys

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Unity/PocketPetWorld/Assets/Resources/PocketPet")


def cities():
    """Where each rail city lies, read from its own file: Origin plus Ground."""
    src = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Unity/PocketPetWorld/Assets/PocketPet/Scripts/Life")
    out = {}
    for f in sorted(os.listdir(src)):
        if not f.startswith("City"):
            continue
        s = open(os.path.join(src, f)).read()
        num = {k: float(v) for k, v in re.findall(r"\b(OX|OZ) = (-?\d+)", s)}
        i = re.search(r'string Id => "(\w+)"', s)
        o = re.search(r"Vector2 Origin => new Vector2\((-?\w+), (-?\w+)\)", s)
        g = re.search(r"Rect Ground => Rect\.MinMaxRect\((-?\d+), (-?\d+), (-?\d+), (-?\d+)\)", s)
        if i and o and g:
            x, z = (num[v] if v in num else float(v) for v in o.groups())
            a = [float(v) for v in g.groups()]
            out[i.group(1)] = (x + a[0], z + a[1], x + a[2], z + a[3])
    return out


CITIES = cities()


def land(x, z):
    if z > -5000:
        return "home"
    if x > 3000:
        return "west"
    # The cities you reach by rail lie in columns of their own (EuroCity.Origin and Ground).
    for name, (x0, z0, x1, z1) in CITIES.items():
        if x0 <= x <= x1 and z0 <= z <= z1:
            return name
    # Same places as Abroad.Lands.
    return "italy" if z > -15000 else "sweden" if z > -25000 else "norrland"


def key(row):
    return tuple(round(v, 1) for v in row[:4])


def main():
    found = {}
    for name in ["home", "west", "italy", "sweden", "norrland"] + list(CITIES):
        path = os.path.join(OUT, "ladders-%s.bytes" % name)
        raw = open(path, "rb").read() if os.path.exists(path) else b""
        found[name] = {key(r): r for r in struct.iter_unpack("<11f", raw)}
    for path in sys.argv[1:]:
        for line in open(path):
            row = [float(v) for v in line.split()]
            if len(row) == 11 and min(row[2], row[3]) >= 3.1:
                found[land(row[0], row[1])].setdefault(key(row), row)
    for name, rows in found.items():
        if not rows:
            continue
        with open(os.path.join(OUT, "ladders-%s.bytes" % name), "wb") as f:
            for row in rows.values():
                f.write(struct.pack("<11f", *row))
        print(name, len(rows))


main()
