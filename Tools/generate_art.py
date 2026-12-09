#!/usr/bin/env python3
"""
Procedural pixel-art generator for Shade.

Draws every sprite and animation frame from code (posed skeletons, simple shapes),
so the art can be regenerated or restyled without an external asset pack.
Everything is drawn at 4x and downsampled with a hard alpha threshold => crisp pixel silhouettes.

Usage:  python3 Tools/generate_art.py   (writes into Assets/Shade/Art)
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Shade", "Art")
S = 4  # supersampling factor

# ---- Palette: cold night, black silhouettes, sparse warm accents ----------------------------
INK = (12, 11, 20, 255)
INK_RIM = (44, 52, 86, 255)
SCARF = (214, 48, 58, 255)
SCARF_DARK = (150, 28, 40, 255)
EYE = (232, 240, 255, 255)
STEEL = (196, 206, 224, 255)
SLASH = (240, 246, 255, 255)
ENEMY = (40, 22, 30, 255)
ROBE = (30, 38, 74, 255)
ROBE_HI = (52, 64, 112, 255)
PANTS = (18, 18, 32, 255)
OBI = (132, 34, 46, 255)
RIM_PLAYER = (112, 132, 176, 255)   # ~35% softer than the original (150, 176, 232)
RIM_ENEMY = (132, 44, 38, 255)      # ~33% softer than the original (190, 62, 52)
STRAW = (190, 158, 98, 255)
STRAW_DARK = (132, 104, 62, 255)
STRAW_LINE = (96, 72, 44, 255)
SAYA = (58, 46, 78, 255)
SAYA_HI = (110, 98, 140, 255)
GOLD = (218, 176, 84, 255)
TSUKA = (150, 36, 48, 255)
IRON = (132, 140, 160, 255)
IRON_HI = (206, 214, 232, 255)
EYE_COLORS = {(255, 138, 42), (255, 70, 50), (190, 255, 90), (255, 220, 80)}
ENEMY_EYE = (255, 138, 42, 255)
BOAR_EYE = (255, 70, 50, 255)
TOAD_EYE = (190, 255, 90, 255)
CROW_EYE = (255, 220, 80, 255)
BONE = (230, 222, 200, 255)
HAT = (58, 40, 34, 255)
WOOD = (70, 48, 36, 255)
WOOD_DARK = (44, 30, 24, 255)
FLAME = (255, 180, 70, 255)
FLAME_CORE = (255, 240, 180, 255)
TORII = (192, 52, 43, 255)
METAL = (138, 147, 166, 255)
METAL_HI = (205, 212, 226, 255)


def out(path):
    full = os.path.join(ROOT, path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    return full


class Canvas:
    """A supersampled RGBA canvas with y-up coordinates in final-pixel units."""

    def __init__(self, w, h, ox=0):
        self.w, self.h = w, h
        self.ox = ox  # x shift in final pixels: lets a wider canvas keep drawing in the 48px-frame coordinates
        self.img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)

    def p(self, x, y):
        return ((x + self.ox) * S, (self.h - y) * S)

    def line(self, a, b, width, color):
        self.d.line([self.p(*a), self.p(*b)], fill=color, width=max(1, int(width * S)))
        r = width * S / 2
        for q in (a, b):
            x, y = self.p(*q)
            self.d.ellipse([x - r, y - r, x + r, y + r], fill=color)

    def poly(self, pts, color):
        self.d.polygon([self.p(*q) for q in pts], fill=color)

    def circle(self, c, r, color):
        x, y = self.p(*c)
        self.d.ellipse([x - r * S, y - r * S, x + r * S, y + r * S], fill=color)

    def ellipse(self, c, rx, ry, color):
        x, y = self.p(*c)
        self.d.ellipse([x - rx * S, y - ry * S, x + rx * S, y + ry * S], fill=color)

    def rect(self, x0, y0, x1, y1, color):
        a, b = self.p(x0, y1), self.p(x1, y0)
        self.d.rectangle([a, b], fill=color)

    def finish(self, threshold=110, soft=False):
        small = self.img.resize((self.w, self.h), Image.BOX)
        if soft:
            return small
        px = small.load()
        for y in range(self.h):
            for x in range(self.w):
                r, g, b, a = px[x, y]
                px[x, y] = (r, g, b, 255) if a >= threshold else (0, 0, 0, 0)
        return small


def rotate_pts(pts, center, deg):
    a = math.radians(deg)
    cx, cy = center
    res = []
    for x, y in pts:
        dx, dy = x - cx, y - cy
        res.append((cx + dx * math.cos(a) - dy * math.sin(a), cy + dx * math.sin(a) + dy * math.cos(a)))
    return res


def polar(origin, length, deg_from_down):
    """Angle measured from straight down, positive = towards facing (+x)."""
    a = math.radians(deg_from_down)
    return (origin[0] + math.sin(a) * length, origin[1] - math.cos(a) * length)


# ---- Humanoid rig -------------------------------------------------------------------------

def humanoid(c, pose, *, body=INK, limb=3.6, torso_len=11.0, head_r=4.6, cx=24.0, rot=0.0,
             scale=1.0, extras=None, leg_col=None, head_col=None):
    """
    pose keys: hip (x,y), lean (deg, + = forward), arm_f/arm_b = (shoulder_deg, elbow_deg),
    leg_f/leg_b = (hip_deg, knee_deg). Angles from straight down; elbow/knee are relative.
    Returns key joint positions for accessories.
    """
    hx, hy = pose.get("hip", (0.0, 15.5))
    hip = (cx + hx * scale, hy * scale + 1.5)
    lean = pose.get("lean", 0.0)
    top = polar(hip, torso_len * scale, 180 - lean)  # torso goes up
    neck = top
    head = polar(neck, (head_r + 1.2) * scale, 180 - lean * 0.6)

    def limb_chain(root, a1, a2, l1, l2):
        j1 = polar(root, l1 * scale, a1)
        j2 = polar(j1, l2 * scale, a1 + a2)
        return j1, j2

    pts = {"hip": hip, "neck": neck, "head": head}
    legs = []
    for key in ("leg_b", "leg_f"):
        a1, a2 = pose.get(key, (0, 0))
        knee, foot = limb_chain(hip, a1, -abs(a2) if a2 < 0 else a2, 7.6, 7.8)
        legs.append((key, knee, foot))
    arms = []
    shoulder = polar(hip, (torso_len - 1.5) * scale, 180 - lean)
    for key in ("arm_b", "arm_f"):
        a1, a2 = pose.get(key, (10, 20))
        elbow, hand = limb_chain(shoulder, a1, a2, 6.0, 6.0)
        arms.append((key, elbow, hand))
        pts[key + "_hand"] = hand
        pts[key + "_elbow"] = elbow
    pts["shoulder"] = shoulder
    for key, knee, foot in legs:
        pts[key + "_foot"] = foot

    def R(q):
        return rotate_pts([q], (cx, 18 * scale), rot)[0] if rot else q

    # draw order: back limbs, torso, head, front limbs
    if extras and "behind" in extras:
        extras["behind"](c, {k: R(v) for k, v in pts.items()})
    shade = tuple(max(0, v - 6) for v in body[:3]) + (255,)
    lcol = leg_col or body
    lshade = tuple(max(0, v - 6) for v in lcol[:3]) + (255,)
    hcol = head_col or body
    for key, knee, foot in legs:
        if key == "leg_b":
            c.line(R(hip), R(knee), limb * scale, lshade)
            c.line(R(knee), R(foot), limb * scale, lshade)
    for key, elbow, hand in arms:
        if key == "arm_b":
            c.line(R(shoulder), R(elbow), limb * 0.9 * scale, shade)
            c.line(R(elbow), R(hand), limb * 0.9 * scale, shade)
    c.line(R(hip), R(top), (limb + 2.4) * scale, body)
    c.circle(R(head), head_r * scale, hcol)
    for key, knee, foot in legs:
        if key == "leg_f":
            c.line(R(hip), R(knee), limb * scale, lcol)
            c.line(R(knee), R(foot), limb * scale, lcol)
    for key, elbow, hand in arms:
        if key == "arm_f":
            c.line(R(shoulder), R(elbow), limb * 0.9 * scale, body)
            c.line(R(elbow), R(hand), limb * 0.9 * scale, body)
    if extras and "front" in extras:
        extras["front"](c, {k: R(v) for k, v in pts.items()})
    return {k: R(v) for k, v in pts.items()}


def rim(img, color, halo_eyes=True):
    """1px outer outline in `color` (readability against dark backgrounds) + soft glow around bright eyes."""
    w, h = img.size
    src = img.copy().load()
    px = img.load()
    if halo_eyes:
        for y in range(h):
            for x in range(w):
                r, g, b, a = src[x, y]
                if a and (r, g, b) in EYE_COLORS:
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] and tuple(src[nx, ny][:3]) not in EYE_COLORS:
                            q = px[nx, ny]
                            px[nx, ny] = tuple(int(q[i] * 0.65 + (r, g, b)[i] * 0.35) for i in range(3)) + (255,)
    for y in range(h):
        for x in range(w):
            if src[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3]:
                    # lit from above: brighter on top edges, dimmer underneath
                    k = 1.0 if dy <= 0 else 0.62
                    px[x, y] = tuple(int(v * k) for v in color[:3]) + (255,)
                    break
    return img


def tilt_pts(pts, center, deg):
    return rotate_pts(pts, center, deg)


def ninja_extras(scarf_wave=0.0, scarf_lift=0.0, katana=None, slash=None, eye=True, scarf_len=1.0, lean=0.0, rot=0.0):
    tilt = rot - lean * 0.6  # head/hat rotation (deg, CCW positive)

    def behind(c, j):
        n = j["neck"]
        base = (n[0] - 1.0, n[1] + 0.8)
        pts = [base]
        for i in range(1, 6):
            t = i / 5.0
            x = base[0] - 11.0 * t * scarf_len
            y = base[1] + scarf_lift * t + math.sin(scarf_wave + t * 4.2) * 1.8 * t
            pts.append((x, y))
        for i in range(len(pts) - 1):
            w = 2.6 * (1.0 - i / 6.0) + 0.8
            col = SCARF if i < 3 else SCARF_DARK
            c.line(pts[i], pts[i + 1], w, col)

    def front(c, j):
        hd = j["head"]
        n = j["neck"]
        h = j["hip"]
        # --- robe: skirt flap + obi belt, oriented along the torso
        tx, ty = n[0] - h[0], n[1] - h[1]
        tl = math.hypot(tx, ty) or 1.0
        d = (tx / tl, ty / tl)           # hip -> neck
        pp = (-d[1], d[0])               # perpendicular
        def at(a, b):
            return (h[0] + d[0] * a + pp[0] * b, h[1] + d[1] * a + pp[1] * b)
        c.poly([at(1.5, 3.4), at(1.5, -3.4), at(-5.0, -4.8), at(-5.5, 0.0), at(-5.0, 4.8)], ROBE)
        c.line(at(-4.6, -4.4), at(-4.6, 4.4), 1.0, ROBE_HI)
        c.line(at(1.0, -3.5), at(1.0, 3.5), 2.2, OBI)
        # collar highlight
        c.line(at(tl - 1.0, -2.8), at(tl - 4.5, 0.6), 1.0, ROBE_HI)
        # --- scarf wrap
        c.line((n[0] - 2.2, n[1] + 0.6), (n[0] + 2.4, n[1] + 1.0), 2.4, SCARF)
        # --- katana in its saya through the obi: handle forward, scabbard trailing back
        sa = (h[0] + d[0] * 1.5, h[1] + d[1] * 1.5)
        ang = rot - lean * 0.8
        if katana is None:
            hilt_end = polar(sa, 6.6, 100 + ang)
            c.line(sa, hilt_end, 1.9, TSUKA)
            c.line(polar(sa, -0.2, 100 + ang), polar(sa, 0.8, 100 + ang), 3.2, GOLD)  # tsuba
            c.line(hilt_end, polar(hilt_end, 0.8, 100 + ang), 2.2, GOLD)
        saya_end = polar(sa, 21.0, -72 + ang)
        c.line(sa, saya_end, 2.4, SAYA)
        c.line(polar(sa, 1.5, -72 + ang), polar(sa, 20.0, -72 + ang), 0.8, SAYA_HI)
        c.line(polar(sa, 1.0, -72 + ang), polar(sa, 2.4, -72 + ang), 2.4, GOLD)  # koiguchi
        c.line(polar(sa, 20.1, -72 + ang), saya_end, 2.4, GOLD)                 # kojiri
        # --- eye under the hat brim
        if eye:
            c.rect(hd[0] + 0.8, hd[1] - 0.3, hd[0] + 4.1, hd[1] + 0.9, EYE)
        # --- kasa: wide straw cone hat (tilts with the head)
        def H(x, y):
            return rotate_pts([(hd[0] + x, hd[1] + y)], hd, tilt)[0]
        cone = [H(-11.5, 1.2), H(-3, 5.4), H(0.6, 9.4), H(4.5, 5.2), H(11.5, 1.2), H(6, 2.6), H(-6, 2.6)]
        c.poly(cone, STRAW)
        c.poly([H(-11.5, 1.2), H(11.5, 1.2), H(6, 2.8), H(-6, 2.8)], STRAW_DARK)   # shaded underside of the brim
        for x in (-6.0, -2.4, 1.2, 4.6):                                           # weave lines
            c.line(H(0.6, 9.0), H(x * 1.45, 1.9), 0.5, STRAW_LINE)
        c.line(H(-11.0, 1.3), H(11.0, 1.3), 0.7, STRAW_LINE)
        c.line(H(0.6, 9.4), H(0.6, 8.2), 1.2, GOLD)                                # finial
        c.line(H(3.2, 2.2), H(3.6, -4.4), 0.6, SCARF)                              # chin cord
        # --- drawn blade + slash arc
        if katana is not None:
            hand = j["arm_f_hand"]
            # longer blade, but never past the 48px frame edge (keeps canvas / pivot / collider unchanged)
            sin_k = math.sin(math.radians(katana))
            blen = min(25.0, (52.0 - hand[0]) / sin_k) if sin_k > 0.05 else 25.0  # 52 = right edge of the 64px canvas in frame coords
            tip = polar(hand, blen, katana)
            c.line(polar(hand, -4.6, katana), hand, 2.2, TSUKA)
            c.line(hand, tip, 2.1, STEEL)
            c.line(polar(hand, 1.5, katana), polar(hand, blen - 1.0, katana), 0.7, SLASH)
            guard = polar(hand, 1.2, katana)
            c.line(polar(guard, 2.6, katana + 90), polar(guard, 2.6, katana - 90), 1.5, GOLD)
        if slash is not None:
            cx_, cy_, r, a0, a1 = slash
            steps = 16
            for rr, col, wm in ((r + 1.8, (150, 184, 255, 255), 0.55), (r, SLASH, 1.0)):
                for i in range(steps):
                    t0 = a0 + (a1 - a0) * i / steps
                    t1 = a0 + (a1 - a0) * (i + 1) / steps
                    w = (1.0 + 3.0 * math.sin(math.pi * (i + 0.5) / steps)) * wm
                    c.line(polar((cx_, cy_), rr, t0), polar((cx_, cy_), rr, t1), w, col)

    return {"behind": behind, "front": front}


def save(img, path):
    img.save(out(path))


def frame48():
    return Canvas(48, 48)


# ---- Player animations --------------------------------------------------------------------

def gen_player():
    P = "Characters/Player/"

    def draw(pose, name, **kw):
        c = Canvas(64, 48, ox=8)  # 8px of extra room each side: the long katana and slash arc fit; pivot stays at the centre
        ex = ninja_extras(lean=pose.get("lean", 0.0), rot=kw.get("rot", 0.0),
                          **{k: v for k, v in kw.items() if k in ("scarf_wave", "scarf_lift", "katana", "slash", "eye", "scarf_len")})
        humanoid(c, pose, body=ROBE, extras=ex, rot=kw.get("rot", 0.0), leg_col=PANTS, head_col=INK)
        save(rim(c.finish(), RIM_PLAYER), P + name + ".png")

    # Idle: breathing, scarf drifting
    for i in range(4):
        t = i / 4 * math.tau
        bob = math.sin(t) * 0.5
        draw({"hip": (0, 15.2 + bob), "lean": 4, "arm_f": (18, 40), "arm_b": (-10, 35),
              "leg_f": (12, -14), "leg_b": (-10, -8)}, f"idle_{i}", scarf_wave=t, scarf_lift=-2.5)

    # Run: 8 frames, strong forward lean
    for i in range(8):
        t = i / 8 * math.tau
        s = math.sin(t)
        bob = abs(math.cos(t)) * 1.2
        legf = (s * 48, -(35 + 30 * max(0, math.cos(t))))
        legb = (-s * 48, -(35 + 30 * max(0, -math.cos(t))))
        draw({"hip": (0, 14.0 + bob), "lean": 22, "arm_f": (-s * 55 + 10, 70), "arm_b": (s * 55 + 10, 70),
              "leg_f": legf, "leg_b": legb}, f"run_{i}", scarf_wave=t * 2, scarf_lift=1.5)

    # Jump (rise) and fall
    draw({"hip": (0, 16.5), "lean": 8, "arm_f": (150, 20), "arm_b": (-150, -20),
          "leg_f": (40, -80), "leg_b": (-5, -30)}, "jump_0", scarf_wave=0.5, scarf_lift=-5)
    draw({"hip": (0, 16.5), "lean": 6, "arm_f": (130, 30), "arm_b": (-130, -30),
          "leg_f": (35, -70), "leg_b": (0, -40)}, "jump_1", scarf_wave=1.0, scarf_lift=-4)
    draw({"hip": (0, 16.0), "lean": 2, "arm_f": (110, 40), "arm_b": (-110, -30),
          "leg_f": (20, -25), "leg_b": (-15, -15)}, "fall_0", scarf_wave=2.0, scarf_lift=5)
    draw({"hip": (0, 16.0), "lean": 0, "arm_f": (120, 30), "arm_b": (-120, -20),
          "leg_f": (25, -20), "leg_b": (-20, -10)}, "fall_1", scarf_wave=3.0, scarf_lift=6)

    # Land (squash)
    draw({"hip": (0, 10.5), "lean": 25, "arm_f": (40, 60), "arm_b": (-20, 50),
          "leg_f": (60, -110), "leg_b": (-30, -100)}, "land_0", scarf_wave=0.0, scarf_lift=-1)

    # Dash: horizontal, low, scarf streaming straight back
    # The dash is the attack: katana drawn forward, slash arc on the strike frame (1, "Dash Slash" event) and after it.
    dash_kat = [(112, None), (98, (21, 14, 19, 25, 135)), (92, (21, 14, 19, 45, 150))]
    for i, (kat, sl) in enumerate(dash_kat):
        draw({"hip": (-1 + i * 0.3, 13.0), "lean": 55, "arm_f": (95, 10), "arm_b": (-60, 20),
              "leg_f": (35, -60), "leg_b": (-70, -20)}, f"dash_{i}", scarf_wave=i * 2.0, scarf_lift=1.0,
             scarf_len=1.35, katana=kat, slash=sl)

    # Wall slide: back to the wall (wall is at -x side in sprite space => sprite faces away)
    for i in range(2):
        draw({"hip": (-3, 15.5), "lean": -10, "arm_f": (40, 50), "arm_b": (-160, 15 + i * 6),
              "leg_f": (40, -70), "leg_b": (-25, -60)}, f"wallslide_{i}", scarf_wave=i * 1.5, scarf_lift=7)

    # Double jump: tucked spin (4 frames, full rotation)
    for i in range(4):
        draw({"hip": (0, 17.0), "lean": 30, "arm_f": (60, 90), "arm_b": (20, 90),
              "leg_f": (95, -140), "leg_b": (80, -130)}, f"doublejump_{i}", scarf_wave=i, scarf_lift=0,
             rot=-i * 90.0)

    # Hurt: recoil
    draw({"hip": (-1, 15.5), "lean": -22, "arm_f": (-40, -20), "arm_b": (-70, -30),
          "leg_f": (25, -20), "leg_b": (-10, -15)}, "hurt_0", scarf_wave=1, scarf_lift=4, eye=False)
    draw({"hip": (-1.5, 15.0), "lean": -15, "arm_f": (-20, -30), "arm_b": (-50, -30),
          "leg_f": (20, -25), "leg_b": (-12, -20)}, "hurt_1", scarf_wave=2, scarf_lift=2, eye=False)

    # Death: knees buckle, collapse, fade to a lying silhouette
    death = [
        ({"hip": (-1, 14.5), "lean": -25, "arm_f": (-40, -30), "arm_b": (-70, -20), "leg_f": (25, -40), "leg_b": (-10, -30)}, 0),
        ({"hip": (-1, 11.0), "lean": -5, "arm_f": (20, 20), "arm_b": (-20, 20), "leg_f": (70, -120), "leg_b": (40, -110)}, 0),
        ({"hip": (0, 8.0), "lean": 35, "arm_f": (40, 10), "arm_b": (10, 10), "leg_f": (90, -150), "leg_b": (80, -140)}, 0),
        ({"hip": (0, 5.0), "lean": 70, "arm_f": (80, 10), "arm_b": (60, 10), "leg_f": (90, -170), "leg_b": (95, -160)}, 0),
        ({"hip": (-4, 2.5), "lean": 88, "arm_f": (90, 0), "arm_b": (85, 0), "leg_f": (-90, 0), "leg_b": (-88, 0)}, 0),
        ({"hip": (-4, 2.5), "lean": 88, "arm_f": (90, 0), "arm_b": (85, 0), "leg_f": (-90, 0), "leg_b": (-88, 0)}, 0),
    ]
    for i, (pose, _) in enumerate(death):
        draw(pose, f"death_{i}", scarf_wave=i * 0.7, scarf_lift=-6 + i * -0.5, eye=i < 2)

    # Attack (katana slash): draw → windup → slash (event frame) → follow-through → recover
    atk = [
        ({"hip": (0, 15.0), "lean": 6, "arm_f": (-30, 60), "arm_b": (-20, 50), "leg_f": (18, -16), "leg_b": (-12, -8)}, 200, None),
        ({"hip": (-0.5, 14.6), "lean": -6, "arm_f": (-150, 40), "arm_b": (-120, 40), "leg_f": (22, -20), "leg_b": (-16, -10)}, 160, None),
        ({"hip": (1, 14.2), "lean": 20, "arm_f": (60, 10), "arm_b": (30, 30), "leg_f": (40, -40), "leg_b": (-25, -10)}, 85, (26, 22, 13, -10, 150)),
        ({"hip": (1.5, 14.0), "lean": 26, "arm_f": (30, 10), "arm_b": (10, 30), "leg_f": (42, -44), "leg_b": (-28, -10)}, 40, (26, 22, 13, 60, 170)),
        ({"hip": (1, 14.6), "lean": 15, "arm_f": (20, 30), "arm_b": (-10, 40), "leg_f": (30, -30), "leg_b": (-20, -10)}, 30, None),
        ({"hip": (0, 15.0), "lean": 6, "arm_f": (10, 40), "arm_b": (-10, 35), "leg_f": (14, -14), "leg_b": (-10, -8)}, 20, None),
    ]
    for i, (pose, kat, sl) in enumerate(atk):
        draw(pose, f"attack_{i}", scarf_wave=i * 0.9, scarf_lift=-1 + i * 0.5, katana=kat, slash=sl)


# ---- Enemies ------------------------------------------------------------------------------

def ashigaru_extras(eye_color=ENEMY_EYE, spear=True, spear_angle=160, eye=True, shield=True):
    def behind(c, j):
        if spear:
            hand = j["arm_b_hand"]
            a = polar(hand, -6, spear_angle)
            b = polar(hand, 17, spear_angle)
            c.line(a, b, 1.2, (60, 46, 38, 255))
            tip = polar(b, 3.5, spear_angle)
            c.line(b, tip, 1.8, METAL_HI)

    def front(c, j):
        hd = j["head"]
        # jingasa conical hat
        c.poly([(hd[0] - 8, hd[1] + 1.2), (hd[0] + 8, hd[1] + 1.2), (hd[0] + 0.5, hd[1] + 6.5)], HAT)
        if eye:
            c.rect(hd[0] + 1.0, hd[1] - 1.2, hd[0] + 3.6, hd[1] + 0.0, eye_color)
        if shield:
            n, h = j["neck"], j["hip"]
            # lamellar chest bands
            for k in range(3):
                yy = h[1] + 3.0 + k * 3.0
                c.line((n[0] - 3.0, yy), (n[0] + 3.0, yy), 0.9, (150, 70, 60, 255))
            # big tate shield held in front: wood, iron rim, red mon
            sx, sy = n[0] + 7.0, (n[1] + h[1]) * 0.5 - 0.5
            c.rect(sx - 3.4, sy - 9.4, sx + 3.4, sy + 9.4, IRON)
            c.rect(sx - 2.4, sy - 8.4, sx + 2.4, sy + 8.4, (96, 62, 42, 255))
            c.rect(sx - 2.4, sy - 8.4, sx - 1.2, sy + 8.4, (132, 92, 62, 255))
            c.circle((sx + 0.3, sy), 1.9, TORII)
            c.rect(sx - 0.3, sy - 0.3, sx + 0.9, sy + 0.9, BONE)
            for yy in (sy - 7.2, sy + 7.2):
                c.rect(sx - 0.4, yy - 0.5, sx + 1.0, yy + 0.5, IRON_HI)

    return {"behind": behind, "front": front}


def gen_patrol():
    P = "Characters/Ashigaru/"

    def draw(pose, name, **kw):
        c = frame48()
        humanoid(c, pose, body=ENEMY, limb=4.0, torso_len=11.5, head_r=4.2,
                 extras=ashigaru_extras(**kw))
        save(rim(c.finish(), RIM_ENEMY), P + name + ".png")

    for i in range(6):
        t = i / 6 * math.tau
        s = math.sin(t)
        draw({"hip": (0, 15.2 + abs(math.cos(t)) * 0.7), "lean": 8, "arm_f": (-s * 30 + 10, 50), "arm_b": (100, 60),
              "leg_f": (s * 32, -(20 + 25 * max(0, math.cos(t)))), "leg_b": (-s * 32, -(20 + 25 * max(0, -math.cos(t))))},
             f"walk_{i}", spear_angle=150 + s * 4)
    for i in range(2):
        draw({"hip": (0, 15.4 - i * 0.4), "lean": 2, "arm_f": (10, 30), "arm_b": (100, 60),
              "leg_f": (10, -10), "leg_b": (-8, -6)}, f"idle_{i}", spear_angle=170)
    draw({"hip": (-1, 15.0), "lean": -20, "arm_f": (-50, -20), "arm_b": (70, 60),
          "leg_f": (20, -20), "leg_b": (-12, -14)}, "hurt_0", spear_angle=130, eye=False)
    draw({"hip": (-1.5, 14.6), "lean": -12, "arm_f": (-30, -30), "arm_b": (80, 60),
          "leg_f": (18, -24), "leg_b": (-12, -18)}, "hurt_1", spear_angle=140, eye=False)
    death = [
        {"hip": (-1, 13.5), "lean": -25, "arm_f": (-50, -30), "arm_b": (40, 40), "leg_f": (30, -40), "leg_b": (-10, -30)},
        {"hip": (-1, 10.5), "lean": -40, "arm_f": (-90, -20), "arm_b": (-30, 20), "leg_f": (70, -110), "leg_b": (40, -100)},
        {"hip": (-1, 6.5), "lean": -70, "arm_f": (-120, 0), "arm_b": (-80, 0), "leg_f": (90, -150), "leg_b": (80, -140)},
        {"hip": (3, 3.0), "lean": -88, "arm_f": (-95, 0), "arm_b": (-90, 0), "leg_f": (90, 0), "leg_b": (88, 0)},
        {"hip": (3, 3.0), "lean": -88, "arm_f": (-95, 0), "arm_b": (-90, 0), "leg_f": (90, 0), "leg_b": (88, 0)},
    ]
    for i, pose in enumerate(death):
        draw(pose, f"death_{i}", spear=i < 2, eye=i < 1)


def gen_boar():
    P = "Characters/Boar/"

    def draw(name, phase=0.0, gallop=0.0, crouch=0.0, tilt=0.0, eye=True, dead=0.0):
        c = frame48()
        cx, base = 22.0, 2.0
        body_y = base + 11.0 - crouch * 2.0 - dead * 7.0
        # legs (4) — gallop swings them
        legs = [(cx - 8, 0.0), (cx - 4, math.pi), (cx + 6, math.pi * 0.5), (cx + 10, math.pi * 1.5)]
        for i, (lx, off) in enumerate(legs):
            sw = math.sin(phase + off) * gallop * 38
            if dead > 0.5:
                sw = 90 - i * 10
            top = (lx, body_y - 1.5)
            foot = polar(top, 8.0 - crouch, sw)
            col = ENEMY if i % 2 else tuple(max(0, v - 8) for v in ENEMY[:3]) + (255,)
            c.line(top, foot, 3.0, col)
        pts = [(cx - 13, body_y + 1), (cx - 9, body_y + 7.5), (cx + 2, body_y + 9.5), (cx + 10, body_y + 7),
               (cx + 13, body_y + 2), (cx + 9, body_y - 3), (cx - 9, body_y - 3)]
        pts = rotate_pts(pts, (cx, body_y), tilt)
        c.poly(pts, ENEMY)
        # mane spikes
        for k in range(5):
            x = cx - 8 + k * 4
            c.poly(rotate_pts([(x - 1.5, body_y + 7.5), (x + 1.5, body_y + 8.5), (x - 1.0, body_y + 11.5)], (cx, body_y), tilt), ENEMY)
        # head + snout
        hx, hy = rotate_pts([(cx + 14, body_y + 2.0 - crouch)], (cx, body_y), tilt)[0]
        c.circle((hx, hy), 5.0, ENEMY)
        c.poly([(hx + 2, hy + 1.5), (hx + 9, hy - 0.5), (hx + 9, hy - 4.0), (hx + 2, hy - 4.5)], ENEMY)
        c.poly([(hx - 3, hy + 3), (hx - 1, hy + 8), (hx + 1, hy + 3.5)], ENEMY)  # ear
        # front armour: iron forehead + snout plate, cheek guard, red crest
        c.poly([(hx - 4.5, hy + 3.2), (hx - 0.5, hy + 6.6), (hx + 5, hy + 5.2), (hx + 10.8, hy + 1.6),
                (hx + 10.8, hy - 1.2), (hx + 3.5, hy - 0.2), (hx - 3.5, hy - 0.4)], IRON)
        c.line((hx - 3.0, hy + 3.8), (hx + 4.5, hy + 5.0), 0.8, IRON_HI)
        c.line((hx + 5, hy + 4.2), (hx + 10.2, hy + 1.6), 0.8, IRON_HI)
        c.poly([(hx + 1.0, hy - 0.6), (hx + 6.0, hy - 0.8), (hx + 5.0, hy - 5.4), (hx + 0.5, hy - 4.6)], (92, 98, 116, 255))  # cheek
        c.rect(hx + 8.2, hy - 1.0, hx + 10.8, hy + 1.6, IRON_HI)  # nose cap
        c.poly([(hx - 1, hy + 6.2), (hx + 2, hy + 6.2), (hx + 0.5, hy + 10.5)], TORII)  # crest
        for rx, ry in ((hx + 0.5, hy + 4.2), (hx + 4.0, hy + 3.4), (hx + 3.0, hy - 2.4)):
            c.circle((rx, ry), 0.5, IRON_HI)
        c.line((hx + 5.5, hy - 5.2), (hx + 8.5, hy - 1.0), 1.4, BONE)  # tusk below the plate
        c.poly([(cx + 5, body_y - 2.5), (cx + 11.5, body_y + 4.2), (cx + 13, body_y + 1), (cx + 9, body_y - 3)], (92, 98, 116, 255))  # chest plate
        if eye:
            c.rect(hx + 0.5, hy + 0.5, hx + 3.0, hy + 2.0, BOAR_EYE)
        save(rim(c.finish(), RIM_ENEMY), P + name + ".png")

    for i in range(4):
        draw(f"walk_{i}", phase=i / 4 * math.tau, gallop=0.5)
    for i in range(2):
        draw(f"windup_{i}", phase=i * math.pi, gallop=0.25, crouch=1.5, tilt=-6 - i * 3)
    for i in range(4):
        draw(f"charge_{i}", phase=i / 4 * math.tau, gallop=1.0, tilt=4)
    for i in range(2):
        draw(f"recover_{i}", phase=0, gallop=0.0, crouch=0.6 + i * 0.3, tilt=-3)
    draw("hurt_0", tilt=-12, eye=False)
    draw("hurt_1", tilt=-6, eye=False)
    for i in range(4):
        draw(f"death_{i}", dead=min(1.0, i / 2.0), tilt=-15 * min(i, 2), eye=False)


def gen_toad():
    P = "Characters/Toad/"

    def draw(name, squash=0.0, stretch=0.0, legs_out=0.0, eye=True, dead=0.0, mouth=False):
        c = frame48()
        cx = 24.0
        h = 13.0 * (1.0 - squash * 0.35 + stretch * 0.25) * (1.0 - dead * 0.55)
        w = 11.0 * (1.0 + squash * 0.25 - stretch * 0.15) * (1.0 + dead * 0.3)
        base = 2.0 + legs_out * 5.0
        # hind legs
        for side in (-1, 1):
            knee = (cx + side * (w * 0.75), base + 4.0 - legs_out * 2.0)
            foot = (cx + side * (w * 0.95 + legs_out * 2.0), 2.0)
            c.line((cx + side * w * 0.4, base + 3.0), knee, 3.4, ENEMY)
            c.line(knee, foot, 3.0, ENEMY)
        c.ellipse((cx, base + h * 0.5), w, h * 0.5, ENEMY)
        # horns
        top = base + h
        c.poly([(cx - 4, top - 1.5), (cx - 2.2, top - 1), (cx - 5, top + 3)], ENEMY)
        c.poly([(cx + 4, top - 1.5), (cx + 2.2, top - 1), (cx + 5, top + 3)], ENEMY)
        if eye:
            c.circle((cx + 3.5, top - 3.5), 1.6, TOAD_EYE)
            c.circle((cx + 7.5, top - 4.0), 1.3, TOAD_EYE)
        if mouth:
            c.line((cx + 4, base + h * 0.45), (cx + w - 0.5, base + h * 0.5), 1.0, (160, 40, 50, 255))
        save(rim(c.finish(), RIM_ENEMY), P + name + ".png")

    draw("idle_0")
    draw("idle_1", squash=0.12)
    for i in range(4):
        draw(f"walk_{i}", squash=[0.0, 0.25, 0.0, -0.1][i], stretch=[0, 0, 0.2, 0.1][i])
    draw("crouch_0", squash=0.55, mouth=True)
    draw("jump_0", stretch=1.0, legs_out=0.6)
    draw("fall_0", stretch=0.3, legs_out=0.3)
    draw("land_0", squash=0.7)
    draw("hurt_0", squash=0.3, eye=False, mouth=True)
    draw("hurt_1", squash=0.15, eye=False)
    for i in range(4):
        draw(f"death_{i}", dead=min(1.0, i / 2.5), squash=0.2 * i, eye=False)


def gen_crow():
    P = "Characters/Crow/"

    def draw(name, wing=0.0, dive=0.0, eye=True, dead=0.0):
        c = frame48()
        cx, cy = 24.0, 24.0 - dead * 18.0
        tilt = -dive * 35.0 - dead * 160.0
        body = [(cx - 8, cy + 1), (cx - 3, cy + 4), (cx + 5, cy + 3.5), (cx + 8, cy + 1), (cx + 5, cy - 2.5), (cx - 4, cy - 2.5)]
        tail = [(cx - 7, cy + 1), (cx - 15, cy + 3.5), (cx - 14, cy - 1.5)]
        head = (cx + 8.0, cy + 3.0)
        beak = [(cx + 11, cy + 4.0), (cx + 16, cy + 2.2), (cx + 11, cy + 1.8)]
        # wings: angle from horizontal
        a = math.radians(wing)
        span = 15.0 * (1.0 - dive * 0.45)
        wtip_b = (cx - 2 - span * 0.5, cy + 3 + math.sin(a) * span * 0.9)
        wtip_f = (cx + 1 - span * 0.35, cy + 2 + math.sin(a + 0.25) * span)
        wingb = [(cx - 3, cy + 2.5), (cx + 3, cy + 2.5), wtip_b, (wtip_b[0] - 4, wtip_b[1] - 1.5)]
        wingf = [(cx - 1, cy + 2.0), (cx + 5, cy + 2.0), wtip_f, (wtip_f[0] - 5, wtip_f[1] - 2.0)]
        dark = tuple(max(0, v - 8) for v in ENEMY[:3]) + (255,)
        c.poly(rotate_pts(wingb, (cx, cy), tilt), dark)
        c.poly(rotate_pts(tail, (cx, cy), tilt), ENEMY)
        c.poly(rotate_pts(body, (cx, cy), tilt), ENEMY)
        hx, hy = rotate_pts([head], (cx, cy), tilt)[0]
        c.circle((hx, hy), 3.4, ENEMY)
        c.poly(rotate_pts(beak, (cx, cy), tilt), (60, 52, 44, 255))
        c.poly(rotate_pts(wingf, (cx, cy), tilt), ENEMY)
        if eye:
            c.circle((hx + 1.0, hy + 0.8), 0.9, CROW_EYE)
        save(rim(c.finish(), RIM_ENEMY), P + name + ".png")

    for i, w in enumerate([60, 15, -40, 10]):
        draw(f"fly_{i}", wing=w)
    draw("windup_0", wing=75)
    draw("windup_1", wing=85)
    draw("swoop_0", wing=-10, dive=1.0)
    draw("swoop_1", wing=-20, dive=1.0)
    draw("hurt_0", wing=90, eye=False)
    draw("hurt_1", wing=40, eye=False)
    for i in range(4):
        draw(f"death_{i}", wing=80 - i * 30, dead=i / 3.0, eye=False)



# ---- UI ornaments (eastern pixel style) ------------------------------------------------------

PAPER = (17, 15, 27, 236)
PAPER_NOISE = (24, 21, 38, 236)
UI_RED = (176, 40, 50, 255)
UI_GOLD = (200, 160, 84, 255)
HANKO_RED = (196, 40, 48, 255)
KANJI_GLYPH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "art_src", "kanji_kage.png")


def gen_ui():
    rnd = random.Random(21)

    # 9-slice scroll panel: red outer border, gold inner hairline, gold corner studs, paper texture
    n = 48
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    px = img.load()
    for y in range(n):
        for x in range(n):
            px[x, y] = PAPER_NOISE if rnd.random() < 0.05 else PAPER
    for i in range(n):
        for (x, y) in ((i, 0), (i, n - 1), (0, i), (n - 1, i)):
            px[x, y] = UI_RED
        for (x, y) in ((i, 4), (i, n - 5), (4, i), (n - 5, i)):
            if 4 <= i <= n - 5:
                px[x, y] = UI_GOLD[:3] + (190,)
    for (x, y) in ((0, 0), (n - 1, 0), (0, n - 1), (n - 1, n - 1)):
        px[x, y] = (0, 0, 0, 0)
    for cx, cy in ((2, 2), (n - 3, 2), (2, n - 3), (n - 3, n - 3)):
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                px[cx + dx, cy + dy] = UI_GOLD
        px[cx, cy] = UI_RED
    img.save(out("UI/panel.png"))

    # Key cap plate (9-slice, 16x16): bone face, dark outline, thick darker lower edge
    k = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    kp = k.load()
    for y in range(16):
        for x in range(16):
            if y >= 14 or x in (0, 15) or y == 0:
                kp[x, y] = (22, 18, 28, 255)
            elif y >= 11:
                kp[x, y] = (122, 112, 100, 255)
            else:
                kp[x, y] = (226, 216, 192, 255) if y > 1 else (246, 238, 220, 255)
    for (x, y) in ((0, 0), (15, 0)):
        kp[x, y] = (0, 0, 0, 0)
    k.save(out("UI/keycap.png"))

    # Brush-stroke underline 192x14: heavy start, clean tapering tail (no dry-brush noise)
    w, h = 192, 14
    b = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    bp = b.load()
    for x in range(w):
        t = x / (w - 1)
        thick = 3.0 + 8.0 * math.sin(math.pi * min(1.0, t * 1.15)) ** 0.7
        if t > 0.72:
            thick *= ((1.0 - t) / 0.28) ** 1.3  # smooth taper to a point
        if x >= w - 3:
            continue  # leave the very end empty so the tip never ends in a stray pixel
        if thick < 1.4:
            continue  # the stroke simply ends where it has thinned out
        cy = 6.5 + math.sin(t * 5.0) * 0.8 - t * 1.2
        for y in range(h):
            d = y - cy
            if abs(d) <= thick / 2:
                bp[x, y] = UI_RED if d >= -thick * 0.2 else (222, 70, 72, 255)
                if d > thick * 0.28:
                    bp[x, y] = (134, 24, 36, 255)
    b.save(out("UI/brush.png"))

    # Hanko seal with the kanji for "shadow"
    size = 44
    seal = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    sp = seal.load()
    for y in range(size):
        for x in range(size):
            e = min(x, y, size - 1 - x, size - 1 - y)
            if e == 0 and (x in (0, size - 1)) and (y in (0, size - 1)):
                continue
            sp[x, y] = HANKO_RED
    # inner border line
    for i in range(3, size - 3):
        for (x, y) in ((i, 3), (i, size - 4), (3, i), (size - 4, i)):
            sp[x, y] = (236, 214, 190, 255)
    try:
        glyph = Image.open(KANJI_GLYPH).convert("L")  # rasterised 影 (Noto Serif JP Black, OFL), see Tools/art_src
        gw, gh = glyph.size
        scale = 28.0 / max(gw, gh)
        glyph = glyph.resize((max(1, round(gw * scale)), max(1, round(gh * scale))), Image.BOX)
        gx, gy = (size - glyph.width) // 2, (size - glyph.height) // 2
        gl = glyph.load()
        for y in range(glyph.height):
            for x in range(glyph.width):
                if gl[x, y] > 110:
                    sp[gx + x, gy + y] = (240, 226, 204, 255)
    except OSError as exc:  # glyph file missing: keep a plain seal
        print("hanko kanji skipped:", exc)
    for _ in range(26):  # worn ink: a few dropped pixels near the edge
        x, y = rnd.randrange(size), rnd.randrange(size)
        if min(x, y, size - 1 - x, size - 1 - y) < 3:
            sp[x, y] = (0, 0, 0, 0)
    seal.save(out("UI/hanko.png"))

    # Arrow (pointing right) with outline, and a small lantern icon
    c = Canvas(20, 20)
    c.poly([(2, 4), (11, 4), (11, 0.5), (19, 10), (11, 19.5), (11, 16), (2, 16)], (30, 24, 34, 255))
    c.poly([(3.5, 6), (12.5, 6), (12.5, 3.2), (17, 10), (12.5, 16.8), (12.5, 14), (3.5, 14)], (240, 196, 110, 255))
    save(c.finish(), "UI/arrow.png")
    c = Canvas(16, 24)
    c.line((8, 24), (8, 20), 0.8, (30, 24, 34, 255))
    c.rect(3, 19, 13, 21, (30, 24, 34, 255))
    c.ellipse((8, 11.5), 6.2, 7.5, (30, 24, 34, 255))
    c.ellipse((8, 11.5), 5.0, 6.3, (230, 76, 52, 255))
    c.ellipse((8, 11.5), 2.4, 3.6, (255, 220, 130, 255))
    c.rect(3, 3, 13, 5, (30, 24, 34, 255))
    save(c.finish(), "UI/lantern_icon.png")

    # Menu selector: small gold diamond
    c = Canvas(12, 12)
    c.poly([(6, 0), (12, 6), (6, 12), (0, 6)], (30, 24, 34, 255))
    c.poly([(6, 2), (10, 6), (6, 10), (2, 6)], UI_GOLD)
    save(c.finish(), "UI/marker.png")

    # Arrow-key glyphs for key caps (14x14, pointing right; rotated in UI)
    c = Canvas(14, 14)
    c.poly([(1, 5), (8, 5), (8, 2), (13, 7), (8, 12), (8, 9), (1, 9)], (28, 22, 34, 255))
    save(c.finish(), "UI/keyarrow.png")


# ---- World --------------------------------------------------------------------------------

def gen_tiles():
    rnd = random.Random(7)
    for variant in range(3):
        for kind in ("top", "inner"):
            img = Image.new("RGBA", (32, 32), INK)
            px = img.load()
            for y in range(32):
                for x in range(32):
                    n = rnd.random()
                    if n < 0.06:
                        px[x, y] = (20, 19, 31, 255)
                    elif n < 0.09:
                        px[x, y] = (8, 7, 14, 255)
            # stone seams
            d = ImageDraw.Draw(img)
            yseam = 10 + variant * 5
            d.line([(0, yseam), (31, yseam)], fill=(22, 22, 36, 255))
            xs = 8 + variant * 9
            d.line([(xs, 0), (xs, yseam)], fill=(22, 22, 36, 255))
            d.line([((xs + 14) % 32, yseam), ((xs + 14) % 32, 31)], fill=(22, 22, 36, 255))
            if kind == "top":
                # moonlit rim + grass tufts
                for x in range(32):
                    px[x, 0] = (88, 104, 150, 255)
                    px[x, 1] = (52, 62, 98, 255)
                    px[x, 2] = INK_RIM if rnd.random() < 0.5 else (30, 34, 56, 255)
                img2 = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
                img2.paste(img, (0, 0))
                img = img2
            img.save(out(f"World/tile_{kind}_{variant}.png"))

    # Grass tufts decoration (sits on top of tiles)
    img = Image.new("RGBA", (32, 8), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for x in range(0, 32, 3):
        h = rnd.randint(2, 7)
        d.line([(x, 7), (x + rnd.randint(-1, 1), 7 - h)], fill=(18, 20, 34, 255))
    img.save(out("World/grass.png"))


def gen_hazards():
    # Spikes (one tile)
    c = Canvas(32, 32)
    for i in range(4):
        x = 4 + i * 8
        c.poly([(x - 4, 0), (x + 4, 0), (x, 14)], METAL)
        c.poly([(x - 0.5, 1), (x + 1.2, 1), (x, 12)], METAL_HI)
    c.rect(0, 0, 32, 2.5, (60, 64, 80, 255))
    save(c.finish(), "World/spikes.png")

    # Saw blade (2x2 tiles)
    c = Canvas(64, 64)
    teeth = 14
    pts = []
    for i in range(teeth * 2):
        a = math.tau * i / (teeth * 2)
        r = 30 if i % 2 == 0 else 24
        pts.append((32 + math.cos(a) * r, 32 + math.sin(a) * r))
    c.poly(pts, METAL)
    c.circle((32, 32), 20, (110, 118, 138, 255))
    c.circle((32, 32), 9, SCARF_DARK)
    c.circle((32, 32), 4, (40, 40, 50, 255))
    for i in range(3):
        a = math.tau * i / 3
        c.line((32 + math.cos(a) * 11, 32 + math.sin(a) * 11), (32 + math.cos(a) * 18, 32 + math.sin(a) * 18), 2.0, METAL_HI)
    save(c.finish(), "World/saw.png")

    # Timed spike trap: base + 4 extension frames
    for i, ext in enumerate([0.0, 0.35, 0.75, 1.0]):
        c = Canvas(32, 32)
        h = 2 + 14 * ext
        for k in range(4):
            x = 4 + k * 8
            if ext > 0:
                c.poly([(x - 3, 4), (x + 3, 4), (x, 4 + h)], METAL)
                c.poly([(x - 0.4, 5), (x + 1, 5), (x, 3 + h)], METAL_HI)
        c.rect(0, 0, 32, 5, (52, 40, 40, 255))
        for k in range(4):
            c.rect(2 + k * 8, 3.5, 6 + k * 8, 5, (200, 70, 40, 255) if ext == 0 else (90, 50, 45, 255))
        save(c.finish(), f"World/trap_{i}.png")

    # Moving platform plank (3 tiles wide, half tile tall)
    c = Canvas(96, 16)
    c.rect(0, 3, 96, 14, WOOD)
    c.rect(0, 12, 96, 14, (120, 86, 60, 255))
    for x in (2, 32, 64, 93):
        c.rect(x, 1, x + 2, 15, WOOD_DARK)
    for x in range(10, 96, 22):
        c.rect(x, 6, x + 9, 7.2, WOOD_DARK)
    save(c.finish(), "World/platform.png")


def gen_props():
    # Stone lantern checkpoint: unlit + 3 flame frames
    for i in range(4):
        c = Canvas(32, 48)
        c.rect(12, 0, 20, 4, (60, 60, 72, 255))
        c.rect(14, 4, 18, 18, (54, 54, 66, 255))
        c.rect(9, 18, 23, 20, (64, 64, 78, 255))
        c.rect(10, 20, 22, 30, (48, 48, 60, 255))
        c.poly([(6, 30), (26, 30), (16, 38)], (64, 64, 78, 255))
        c.rect(15, 38, 17, 41, (64, 64, 78, 255))
        if i == 0:
            c.rect(13, 22, 19, 28, (20, 20, 28, 255))
        else:
            c.rect(13, 22, 19, 28, (255, 140, 50, 255))
            fl = [(14.0, 22.5), (18.0, 22.5), (16.0 + (i - 2) * 0.8, 27.5 + i * 0.3)]
            c.poly(fl, FLAME_CORE)
        save(c.finish(), f"World/lantern_{i}.png")

    # Glow (soft, additive-looking)
    size = 64
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    px = img.load()
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - size / 2 + 0.5, y - size / 2 + 0.5) / (size / 2)
            a = max(0.0, 1.0 - d) ** 2
            px[x, y] = (255, 190, 110, int(a * 200))
    img.save(out("World/glow.png"))

    # Torii gate (goal)
    c = Canvas(96, 96)
    c.rect(18, 0, 26, 70, TORII)
    c.rect(70, 0, 78, 70, TORII)
    c.rect(10, 58, 86, 64, TORII)
    c.poly([(2, 72), (94, 72), (90, 80), (6, 80)], (24, 18, 22, 255))
    c.poly([(4, 70), (92, 70), (94, 73), (2, 73)], TORII)
    c.rect(44, 64, 52, 72, TORII)
    c.rect(16, 0, 28, 4, (40, 30, 30, 255))
    c.rect(68, 0, 80, 4, (40, 30, 30, 255))
    save(c.finish(), "World/torii.png")

    # Wooden sign
    c = Canvas(32, 32)
    c.rect(14, 0, 18, 16, WOOD_DARK)
    c.rect(3, 13, 29, 27, WOOD)
    c.rect(3, 25, 29, 27, (120, 86, 60, 255))
    for y in (17, 21):
        c.rect(7, y, 25, y + 1.2, WOOD_DARK)
    save(c.finish(), "World/sign.png")

    # Hanging paper lantern (environment animation sways it)
    c = Canvas(16, 32)
    c.line((8, 32), (8, 22), 0.8, (30, 30, 40, 255))
    c.ellipse((8, 15), 6, 7.5, (220, 70, 50, 255))
    c.rect(3, 21, 13, 23, (40, 30, 30, 255))
    c.rect(3, 7, 13, 9, (40, 30, 30, 255))
    for y in (12, 15, 18):
        c.rect(2.5, y, 13.5, y + 0.6, (170, 50, 40, 255))
    save(c.finish(), "World/paper_lantern.png")

    # Particles: soft dot and a hard pixel
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = img.load()
    for y in range(16):
        for x in range(16):
            d = math.hypot(x - 7.5, y - 7.5) / 8
            a = max(0.0, 1.0 - d) ** 1.5
            px[x, y] = (255, 255, 255, int(a * 255))
    img.save(out("FX/soft_dot.png"))
    img = Image.new("RGBA", (4, 4), (255, 255, 255, 255))
    img.save(out("FX/pixel.png"))
    # Petal / leaf for ambient particles
    c = Canvas(8, 8)
    c.ellipse((4, 4), 3.5, 1.6, (255, 255, 255, 255))
    save(c.finish(), "FX/petal.png")


def gen_background():
    W, H = 320, 180
    # Sky gradient + moon
    sky = Image.new("RGBA", (W, H))
    px = sky.load()
    top, mid, bot = (10, 10, 28), (34, 22, 58), (96, 36, 52)
    for y in range(H):
        t = y / (H - 1)
        if t < 0.6:
            k = t / 0.6
            col = tuple(int(top[i] + (mid[i] - top[i]) * k) for i in range(3))
        else:
            k = (t - 0.6) / 0.4
            col = tuple(int(mid[i] + (bot[i] - mid[i]) * k) for i in range(3))
        for x in range(W):
            px[x, y] = col + (255,)
    rnd = random.Random(3)
    for _ in range(90):
        x, y = rnd.randrange(W), rnd.randrange(int(H * 0.55))
        b = rnd.randint(120, 230)
        px[x, y] = (b, b, min(255, b + 20), 255)
    moon = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    md = ImageDraw.Draw(moon)
    mx, my, mr = 228, 52, 26
    for r in range(70, mr, -2):
        a = int(26 * (1 - (r - mr) / (70 - mr)) ** 2)
        md.ellipse([mx - r, my - r, mx + r, my + r], fill=(255, 220, 200, a))
    md.ellipse([mx - mr, my - mr, mx + mr, my + mr], fill=(246, 232, 214, 255))
    md.ellipse([mx - 10, my - 12, mx - 2, my - 4], fill=(226, 210, 194, 255))
    md.ellipse([mx + 6, my + 4, mx + 14, my + 12], fill=(230, 214, 198, 255))
    sky = Image.alpha_composite(sky, moon)
    sky.save(out("Background/sky.png"))

    def ridge(name, color, base, amp, freq, seed, trees=None, height=180):
        r = random.Random(seed)
        img = Image.new("RGBA", (W, height), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        phases = [r.random() * math.tau for _ in range(3)]
        pts = []
        for x in range(0, W + 1, 2):
            t = x / W * math.tau
            y = base + amp * (0.55 * math.sin(t * freq + phases[0]) + 0.3 * math.sin(t * freq * 2 + phases[1]) +
                              0.15 * math.sin(t * freq * 5 + phases[2]))
            pts.append((x, height - y))
        d.polygon(pts + [(W, height), (0, height)], fill=color)
        if trees:
            for _ in range(trees):
                x = r.randrange(W)
                t = x / W * math.tau
                y = base + amp * (0.55 * math.sin(t * freq + phases[0]) + 0.3 * math.sin(t * freq * 2 + phases[1]) +
                                  0.15 * math.sin(t * freq * 5 + phases[2]))
                h = r.randint(18, 42)
                gy = height - y
                for k in range(4):
                    w = (4 - k) * h / 9
                    yy = gy - k * h / 4.5
                    d.polygon([(x - w, yy), (x + w, yy), (x, yy - h / 3)], fill=color)
                    # wrap-around for seamless tiling
                    for off in (-W, W):
                        d.polygon([(x + off - w, yy), (x + off + w, yy), (x + off, yy - h / 3)], fill=color)
                d.rectangle([x - 1, gy - 4, x + 1, gy + 2], fill=color)
        img.save(out(f"Background/{name}.png"))

    ridge("mountains", (40, 26, 60, 255), 70, 28, 2, 11)
    ridge("hills", (24, 16, 38, 255), 46, 16, 3, 12, trees=26)
    ridge("forest", (14, 10, 24, 255), 28, 10, 4, 13, trees=40)


def main():
    gen_player()
    gen_patrol()
    gen_boar()
    gen_toad()
    gen_crow()
    gen_tiles()
    gen_hazards()
    gen_props()
    gen_background()
    gen_ui()
    count = sum(len(f) for _, _, f in os.walk(ROOT))
    print(f"Generated art into {os.path.normpath(ROOT)} ({count} files)")


if __name__ == "__main__":
    main()
