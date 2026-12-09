#!/usr/bin/env python3
"""
Level layouts for Shade, written as rectangles and spawn points, exported to the
ASCII format read by the Unity LevelBuilder (Assets/Shade/Levels/*.txt).

Grid legend:  # solid   ^ spikes   P player start   G goal gate   K checkpoint lantern
              E ashigaru (patrol)  B boar (charge)  T toad (jump to player)
Meta lines after '---' (coordinates in tiles, y up, 0 = bottom row):
  sign X Y text...                    wooden sign with a hint
  platform X Y W DX DY SPEED [DELAY]  moving platform W tiles wide, travels by (DX,DY)
  saw X Y DX DY SPEED [DELAY]         moving saw blade, X Y = blade centre (Y may be fractional)
  trap X Y PERIOD [OFFSET] [W]        timed spike trap, X = left tile, Y = floor height, W tiles wide
  crumble X Y W                       crumbling platform: X = left tile, Y = top surface, W tiles wide
  bamboo X Y                          bamboo decoration standing at height Y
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


def level2():
    """Level 2 — Bamboo Gauntlet: eight sections combining navigation, static, moving, timing and NPC obstacles."""
    L = Level(244, 30)
    L.fill(0, 0, 0, 29)      # left boundary
    L.fill(243, 0, 243, 29)  # right boundary

    # 1) Warm-up (static): spike patch and a 3-tile pit, floor at y=4
    L.fill(0, 0, 18, 3)
    L.fill(22, 0, 30, 3)
    L.put(3, 4, "P")
    for x in (11, 12, 13):
        L.put(x, 4, "^")
    L.put(24, 4, "K")

    # 2) Moving platforms (navigation): chasm 31..49, a sliding and a rising platform, landing on y=8
    L.m("sign 27 4 Платформи рухаються. Чекай на свою і стрибай")
    L.m("platform 32 4 3 6 0 2.6")
    L.m("platform 44 4 3 0 4 2.2 0.8")
    L.fill(50, 0, 80, 7)

    # 3) Saws (moving): a floor sweeper to jump over, then a guillotine to run under when it is up
    L.put(52, 8, "K")
    L.m("sign 55 8 Пилка їздить по рейці. Перестрибни її або проскочи, коли вона вгорі")
    L.m("saw 60 8.5 8 0 3.5")
    L.m("saw 74 9.4 0 4.2 3.0 1.0")
    L.put(77, 8, "K")

    # 4) Crumbling bridge (timing): four planks over a chasm, each falls 0.5 s after you step on it
    L.m("sign 79 8 Хиткі дошки падають. Не зупиняйся")
    L.m("crumble 83 8 3")
    L.m("crumble 88 9 3")
    L.m("crumble 93 8 3")
    L.m("crumble 98 9 3")

    # 5) Tower (navigation): wall-jump shaft up to the corridor floor at y=19
    L.fill(103, 0, 116, 7)
    L.put(105, 8, "K")
    L.fill(109, 12, 110, 22)
    L.fill(117, 0, 147, 18)

    # 6) Spike-trap corridor (timing): low ceiling forces you to wait on the safe islands
    L.put(118, 19, "K")
    L.fill(120, 22, 147, 29)
    L.m("sign 119 19 Шипи б'ють за таймером. Блимання — попередження, шип ще безпечний")
    L.m("trap 122 19 2.4 0 5")
    L.m("trap 130 19 2.4 1.2 5")
    L.m("trap 138 19 2.2 0.5 5")
    L.m("lantern 124 21")
    L.m("lantern 134 21")
    L.m("lantern 142 21")

    # 7) Enemy yard (NPC): ashigaru lane, boar on a long lane with a ledge, toad lane, crow over a spike gap
    L.fill(148, 0, 204, 7)
    L.put(150, 8, "K")
    L.fill(161, 8, 161, 8)
    L.put(155, 8, "E")
    L.fill(190, 8, 190, 8)
    L.fill(170, 9, 174, 9)
    L.put(184, 8, "B")
    L.fill(204, 8, 204, 8)
    L.put(197, 8, "T")
    L.put(202, 8, "K")
    L.clear(205, 0, 216, 7)
    L.fill(205, 0, 216, 0)
    L.fill(205, 1, 216, 1, "^")
    L.m("crumble 207 8 2")
    L.m("crumble 212 8 2")
    L.m("crow 210 12 -5 0 5 0")

    # 8) Finale: traps, a guillotine saw and the gate
    L.fill(217, 0, 242, 7)
    L.put(218, 8, "K")
    L.m("trap 222 8 2.2 0 4")
    L.m("saw 231 9.4 0 4.2 3.2 0.5")
    L.m("trap 235 8 2.4 1.2 4")
    L.put(240, 8, "G")
    L.m("lantern 227 13")
    L.m("lantern 238 13")

    for x, y in [(5, 4), (9, 4), (16, 4), (26, 4), (28, 4), (53, 8), (57, 8), (71, 8),
                 (104, 8), (113, 8), (152, 8), (166, 8), (180, 8), (198, 8), (220, 8), (229, 8), (241, 8)]:
        L.m(f"bamboo {x} {y}")
    L.save("level2.txt")


if __name__ == "__main__":
    level1()
    level2()
    print("levels written to", os.path.normpath(OUT))
