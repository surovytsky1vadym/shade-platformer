#!/usr/bin/env python3
"""
Level layouts for Shade, written as rectangles and spawn points, exported to the
ASCII format read by the Unity LevelBuilder (Assets/Shade/Levels/*.txt).

Grid legend:  # solid   ^ spikes   P player start   G goal gate   K checkpoint lantern
              E ashigaru (patrol)  B boar (charge)  T toad (jump to player)
Meta lines after '---' (coordinates in tiles, y up, 0 = bottom row):
  sign X Y text...                    wooden sign with a hint ("|" in the text = forced line break)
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
    """Level 1 - Control: every lesson is followed by a short exam; ends with a combat lesson and the torii."""
    L = Level(223, 34)
    L.fill(0, 0, 0, 33)  # left boundary

    # 1) Start: run + jump. Exam: a 2-tile spike patch on the floor
    L.fill(0, 0, 22, 3)
    L.put(3, 4, "P")
    L.m("sign 6 4 A/D або стрілки — біг")
    L.m("sign 12 4 Space — стрибок. Утримуй — вище.|Шипи вбивають одразу")
    for x in (9, 10):
        L.put(x, 4, "^")
    L.fill(16, 4, 22, 5)
    L.fill(19, 6, 22, 7)

    # 2) Pit (single jump) onto a plateau
    L.fill(27, 0, 35, 7)
    L.put(29, 8, "K")
    L.m("sign 32 8 Space у повітрі — подвійний стрибок")
    # 3) High wall: needs a double jump
    L.fill(36, 0, 40, 11)
    # 4) Wide gap from the wall top (8 tiles): double jump. Exam: a 6-tile pit, then a patrolling ashigaru
    L.fill(49, 0, 55, 10)
    L.put(51, 11, "K")
    L.m("sign 53 11 Проліт 6 тайлів:|стрибок і ще раз у повітрі.|Далі — ворог")
    L.fill(62, 0, 72, 10)
    L.fill(64, 11, 64, 11)
    L.fill(71, 11, 71, 11)
    L.put(68, 11, "E")
    L.m("sign 62 11 Ворог забирає серце.|Перестрибуй його або вдар ривком")

    # 5) Wall-jump shaft; exam: spikes at the bottom (safe tiles only next to the walls)
    L.fill(73, 0, 80, 10)
    L.fill(73, 15, 74, 25)
    for x in (76, 77, 78, 79):
        L.put(x, 11, "^")
    L.fill(81, 0, 94, 21)
    L.put(84, 22, "K")
    L.m("sign 75 11 Притиснись до стіни і стрибай від неї.|На дні шипи")
    L.m("sign 88 22 Shift — ривок і удар.|Під низькою стелею тільки ривок")

    # 6) Low corridor with three dash-only pits
    L.fill(95, 0, 125, 21)
    L.fill(95, 24, 125, 33)
    for x0 in (100, 108, 116):
        L.clear(x0, 17, x0 + 3, 21)
        L.fill(x0, 17, x0 + 3, 17, "^")
    L.m("lantern 97 23")
    L.m("lantern 121 23")

    # 7) Combat lesson (arena floor y=8, a = first arena tile)
    a = 126
    L.fill(a, 0, a + 56, 7)
    L.put(a + 3, 8, "K")
    L.m(f"sign {a+5} 8 Shift — ривок-удар (J теж б'є).|Щит і броня спереду: ривок у лоб|забирає серце. Бий у спину")
    # Ashigaru lane: you have to get behind it
    L.fill(a + 10, 8, a + 10, 8)
    L.fill(a + 22, 8, a + 22, 8)
    L.put(a + 16, 8, "E")
    # Toad lane (slashable from the front)
    L.m(f"sign {a+23} 8 Жабу і ворона можна|вбити ривком спереду")
    L.put(a + 28, 8, "T")
    L.fill(a + 34, 8, a + 34, 8)
    L.put(a + 36, 8, "K")
    # Boar lane with an escape ledge (+2)
    L.fill(a + 38, 8, a + 38, 8)
    L.m(f"sign {a+39} 8 Кабан розганяється.|Стрибни через нього й ривком у спину")
    L.fill(a + 43, 9, a + 48, 9)
    L.put(a + 50, 8, "B")
    L.fill(a + 54, 8, a + 54, 8)
    # Crow over a spike pit with three small stones
    L.m(f"sign {a+55} 8 Ворон пікірує.|Пролети ривком крізь нього")
    L.clear(a + 57, 0, a + 76, 7)
    L.fill(a + 57, 0, a + 76, 0)
    L.fill(a + 57, 1, a + 76, 1, "^")
    for sx in (a + 60, a + 66, a + 72):
        L.fill(sx, 6, sx + 1, 7)
    L.m(f"crow {a+64} 12 -5 0 5 0")
    L.fill(a + 77, 0, a + 96, 9)
    L.put(a + 88, 10, "G")
    L.fill(a + 96, 0, a + 96, 33)
    L.m(f"lantern {a+85} 14")
    L.m(f"lantern {a+92} 14")
    L.save("level1.txt")


def level2():
    """Level 2 - Bamboo Gauntlet: eight sections of combined navigation, static, moving, timing and NPC obstacles."""
    L = Level(308, 30)
    L.fill(0, 0, 0, 29)      # left boundary
    L.fill(307, 0, 307, 29)  # right boundary

    # 1) Warm-up (static): two spike patches and a 3-tile pit, floor at y=4
    L.fill(0, 0, 20, 3)
    L.fill(24, 0, 32, 3)
    L.put(3, 4, "P")
    for x in (10, 11, 12, 15, 16, 17):
        L.put(x, 4, "^")
    L.put(26, 4, "K")

    # 2) Moving platforms (navigation) with a saw over the sliding one; landing on y=8
    L.m("sign 28 4 Платформи рухаються.|Пилка зверху: не стрибай під нею")
    L.m("platform 33 4 3 6 0 3.0")
    L.m("saw 37 7.4 0 3.6 2.4")
    L.m("platform 45 4 3 0 4 2.6 0.8")
    L.fill(52, 0, 86, 7)

    # 3) Saws (moving): floor sweeper, then two guillotines out of phase
    L.put(54, 8, "K")
    L.m("sign 56 8 Пилки їздять по рейці.|Перестрибуй або проскакуй,|коли вони вгорі")
    L.m("saw 61 8.5 8 0 4.0")
    L.put(71, 8, "K")
    L.m("saw 75 9.4 0 4.2 3.4 1.0")
    L.m("saw 81 9.4 0 4.2 3.4 2.2")
    L.put(85, 8, "K")

    # 4) Crumbling bridge (timing) under a swooping crow: five short planks
    L.m("sign 87 8 Хиткі дошки падають,|а ворон пікірує.|Не зупиняйся")
    for cx, cy in ((89, 8), (94, 9), (99, 8), (104, 9), (109, 8)):
        L.m(f"crumble {cx} {cy} 2")
    L.m("crow 101 13 -8 0 8 0")

    # 5) Tower (navigation): wall-jump shaft, spikes at the bottom and a crow inside
    L.fill(114, 0, 127, 7)
    L.put(116, 8, "K")
    L.fill(120, 12, 121, 22)
    for x in (123, 124, 125, 126):
        L.put(x, 8, "^")
    L.m("crow 124 16 -2 0 2 0")
    L.fill(128, 0, 190, 18)

    # 6) Spike-trap corridor (timing): low ceiling, three faster traps with safe islands; then a boar corridor
    L.put(129, 19, "K")
    L.fill(131, 22, 158, 29)
    L.m("sign 130 19 Шипи б'ють за таймером.|Блимання — попередження:|шип ще безпечний")
    L.m("trap 133 19 2.0 0 5")
    L.m("trap 141 19 1.9 1.0 5")
    L.m("trap 149 19 1.8 0.4 5")
    L.m("lantern 136 21")
    L.m("lantern 144 21")
    L.m("lantern 152 21")
    L.put(156, 19, "K")
    # High ceiling: boar lane with two short traps; jump over the boar and slash it from behind
    L.fill(159, 26, 190, 29)
    L.put(160, 19, "K")
    L.m("sign 161 19 Кабан: перестрибни його|й ривком у спину.|Під ногами шипи")
    L.fill(162, 19, 162, 19)
    L.m("trap 167 19 2.2 0 2")
    L.m("trap 172 19 2.2 1.1 2")
    L.put(183, 19, "B")
    L.fill(186, 19, 186, 19)

    # 7) Enemy yard (NPC): two ashigaru, toad lane, long boar lane with a ledge, crumbling pit under two crows
    L.fill(191, 0, 247, 7)
    L.put(193, 8, "K")
    L.m("sign 194 8 Ашігару й кабан закриті спереду:|бий ривком у спину")
    L.fill(195, 8, 195, 8)
    L.put(199, 8, "E")
    L.put(205, 8, "E")
    L.fill(208, 8, 208, 8)
    L.put(215, 8, "T")
    L.fill(220, 8, 220, 8)
    L.fill(227, 9, 231, 9)
    L.put(238, 8, "B")
    L.fill(244, 8, 244, 8)
    L.put(246, 8, "K")
    L.clear(248, 0, 265, 7)
    L.fill(248, 0, 265, 0)
    L.fill(248, 1, 265, 1, "^")
    for cx in (251, 256, 261):
        L.m(f"crumble {cx} 8 2")
    L.m("crow 254 12 -6 0 6 0")
    L.m("crow 260 13 -4 0 4 0")

    # 8) Finale: traps, sweeper, guillotine, ashigaru and the gate
    L.fill(266, 0, 306, 7)
    L.put(267, 8, "K")
    L.m("trap 271 8 2.0 0 4")
    L.m("saw 277 8.5 7 0 4.5")
    L.m("saw 288 9.4 0 4.2 3.4 0.5")
    L.m("trap 292 8 1.8 0.9 4")
    L.fill(298, 8, 298, 8)
    L.put(301, 8, "E")
    L.fill(304, 8, 304, 8)
    L.put(306, 8, "G")
    L.m("lantern 275 13")
    L.m("lantern 299 13")

    for x, y in [(5, 4), (8, 4), (19, 4), (28, 4), (31, 4), (55, 8), (72, 8), (84, 8),
                 (115, 8), (126, 8), (194, 8), (234, 8), (246, 8), (268, 8), (290, 8)]:
        L.m(f"bamboo {x} {y}")
    L.save("level2.txt")


if __name__ == "__main__":
    level1()
    level2()
    print("levels written to", os.path.normpath(OUT))
