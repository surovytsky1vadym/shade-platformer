#!/usr/bin/env python3
"""
Level layouts for Shade, written as rectangles and spawn points, exported to the
ASCII format read by the Unity LevelBuilder (Assets/Shade/Levels/*.txt).

Grid legend:  # solid   ^ spikes   P player start   G goal gate   K checkpoint lantern
              E ashigaru (patrol)  B boar (charge)  T toad (jump to player)
Meta lines after '---' (coordinates in tiles, y up, 0 = bottom row):
  sign X Y text...                    wooden sign with a hint
  platform X Y W DX DY SPEED [DELAY]  moving platform W tiles wide, travels by (DX,DY)
  saw X Y DX DY SPEED [DELAY]         moving saw blade
  trap X Y PERIOD [OFFSET]            timed spike trap (cycles retracted/extended)
  crow X Y RX1 RY1 RX2 RY2            flying enemy with a 2-point route relative to spawn
  lantern X Y                         hanging paper lantern (decoration)
"""
import os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Shade", "Levels")


class Level:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.g = [["." for _ in range(w)] for _ in range(h)]
        self.meta = []

    def fill(self, x0, y0, x1, y1, ch="#"):
        """Inclusive rectangle, y up."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if 0 <= x < self.w and 0 <= y < self.h:
                    self.g[y][x] = ch

    def clear(self, x0, y0, x1, y1):
        self.fill(x0, y0, x1, y1, ".")

    def put(self, x, y, ch):
        self.g[y][x] = ch

    def m(self, line):
        self.meta.append(line)

    def save(self, name):
        os.makedirs(OUT, exist_ok=True)
        rows = ["".join(self.g[y]) for y in range(self.h - 1, -1, -1)]
        with open(os.path.join(OUT, name), "w", encoding="utf-8") as f:
            f.write("\n".join(rows) + "\n---\n" + "\n".join(self.meta) + "\n")


def level1():
    """Level 1 — Control: teaches run, jump, double jump, wall jump, dash; ends with the four enemy behaviours."""
    L = Level(190, 34)
    L.fill(0, 0, 0, 33)  # left boundary

    # 1) Start: run + jump
    L.fill(0, 0, 22, 3)
    L.put(3, 4, "P")
    L.m("sign 6 4 A/D або стрілки — біг")
    L.m("sign 12 4 Space — стрибок. Утримуй — вище")
    L.fill(16, 4, 22, 5)
    L.fill(19, 6, 22, 7)

    # 2) Pit (single jump) onto a plateau
    L.fill(27, 0, 40, 7)
    L.put(29, 8, "K")
    L.m("sign 32 8 Space у повітрі — подвійний стрибок")
    # 3) High wall: needs a double jump
    L.fill(36, 8, 40, 11)
    # 4) Wide gap from the wall top: double jump
    L.fill(49, 0, 62, 10)
    L.put(51, 11, "K")
    L.m("sign 53 11 Притиснись до стіни і стрибай від неї")

    # 5) Wall-jump shaft between the left pillar and the high plateau
    L.fill(55, 15, 56, 25)
    L.fill(63, 0, 76, 21)
    L.put(66, 22, "K")
    L.m("sign 70 22 Shift — ривок. Під низькою стелею тільки ривок")

    # 6) Low corridor with dash-only pits
    L.fill(77, 0, 97, 21)
    L.fill(77, 24, 97, 33)
    for x0 in (82, 90):
        L.clear(x0, 17, x0 + 3, 21)
        L.fill(x0, 17, x0 + 3, 17, "^")
    L.m("lantern 79 23")
    L.m("lantern 95 23")

    # 7) Drop into the enemy arena
    L.fill(98, 0, 175, 7)
    L.put(101, 8, "K")
    L.m("sign 104 8 Вороги не б'ють — але відкидають. Перестрибуй")
    # Ashigaru: patrols between two bumps
    L.fill(106, 8, 106, 8)
    L.fill(118, 8, 118, 8)
    L.put(112, 8, "E")
    # Boar: charges along a long lane, escape platform above
    L.fill(138, 8, 138, 8)
    L.fill(125, 10, 130, 10)
    L.put(134, 8, "B")
    # Toad: hops toward the player, never leaves its lane
    L.fill(152, 8, 152, 8)
    L.put(146, 8, "T")
    # Crow over a spike pit with stepping stones
    L.clear(156, 0, 171, 7)
    L.fill(156, 0, 171, 0)
    L.fill(156, 1, 171, 1, "^")
    L.fill(159, 6, 161, 7)
    L.fill(165, 6, 167, 7)
    L.m("crow 163 12 -5 0 5 0")
    L.fill(172, 0, 189, 9)
    L.put(181, 10, "G")
    L.fill(189, 0, 189, 33)
    L.m("lantern 178 14")
    L.m("lantern 185 14")
    L.save("level1.txt")


if __name__ == "__main__":
    level1()
    print("levels written to", os.path.normpath(OUT))
