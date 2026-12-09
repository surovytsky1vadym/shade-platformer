#!/usr/bin/env python3
"""
Extra art for Level 2 (Bamboo Gauntlet): cracked crumbling plank and bamboo decoration.
Reuses the Canvas helpers and palette of generate_art.py. Writes into Assets/Shade/Art/World2.

Usage:  python3 Tools/generate_level_art.py
"""
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_art as ga  # noqa: E402

BAMBOO = (34, 58, 52, 255)
BAMBOO_RIM = (74, 118, 98, 255)
BAMBOO_DARK = (20, 36, 34, 255)
PLANK = (96, 70, 52, 255)
PLANK_TOP = (150, 116, 84, 255)
CRACK = (24, 16, 14, 255)


def gen_crumble():
    """Pale, cracked planks with gaps so it reads as 'fragile' next to the solid dark platform."""
    c = ga.Canvas(96, 16)
    c.rect(0, 3, 96, 14, PLANK)
    c.rect(0, 12, 96, 14, PLANK_TOP)
    for x in (0, 31, 63, 95):
        c.rect(x, 1, x + 1.5, 15, ga.WOOD_DARK)
    rnd = random.Random(7)
    for x0 in (12, 40, 70):
        x, y = x0, 13
        for _ in range(5):
            nx, ny = x + rnd.uniform(-3, 3), y - rnd.uniform(1.5, 2.6)
            c.line((x, y), (nx, max(3, ny)), 1.2, CRACK)
            x, y = nx, ny
    for x in range(8, 96, 30):
        c.rect(x, 1, x + 4, 3, PLANK)  # frayed bottom edge
    ga.save(c.finish(), "World2/crumble.png")


def gen_bamboo():
    """Tall bamboo stalk (32x128, drawn bottom-up) with nodes and a few leaves."""
    h = 128
    c = ga.Canvas(32, h)
    x = 15
    c.rect(x - 3, 0, x + 3, h, BAMBOO)
    c.rect(x + 1.5, 0, x + 3, h, BAMBOO_DARK)
    c.rect(x - 3, 0, x - 1.5, h, BAMBOO_RIM)
    for y in range(14, h, 26):
        c.rect(x - 4, y, x + 4, y + 2.5, BAMBOO_DARK)
        c.rect(x - 4, y + 2.5, x - 1, y + 3.5, BAMBOO_RIM)
    for y, d in ((96, 1), (70, -1), (110, -1)):
        pts = [(x, y), (x + d * 12, y + 5), (x + d * 6, y + 1.5)]
        c.poly(pts, BAMBOO_RIM)
        c.poly([(x, y), (x + d * 12, y + 5), (x + d * 7, y - 1)], BAMBOO)
    ga.save(c.finish(), "World2/bamboo.png")


if __name__ == "__main__":
    gen_crumble()
    gen_bamboo()
    print("level art written")
