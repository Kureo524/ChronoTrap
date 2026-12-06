"""Génère les sprites isométriques du jeu.

Usage : python3 Tools/Art/generate_sprites.py Assets/ChronoTrap/Resources/Sprites

Convention : tous les sprites du plateau font 128 px de large, et le centre de la case
(dessus du sol) se trouve à 44 px du bas de l'image. L'import Unity place le pivot à cet
endroit (voir SpriteImportSettings.cs).
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

SS = 4            # suréchantillonnage pour l'anticrénelage
W = 128           # largeur d'une case
TH = 64           # hauteur du losange
SLAB = 12         # épaisseur de la dalle de sol
BASE = 44         # distance pivot -> bas de l'image

OUT = sys.argv[1] if len(sys.argv) > 1 else "."

OUTLINE = (24, 22, 38, 255)


def hexc(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def shade(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (c[3],)


class Canvas:
    def __init__(self, height, width=W):
        self.w, self.h = width, height
        self.img = Image.new("RGBA", (width * SS, height * SS), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
        self.cx = width / 2
        self.cy = height - BASE  # centre de la case

    def s(self, pts):
        return [(x * SS, y * SS) for x, y in pts]

    def poly(self, pts, fill, outline=None, width=1.5):
        self.d.polygon(self.s(pts), fill=fill)
        if outline:
            self.d.line(self.s(pts + [pts[0]]), fill=outline, width=int(width * SS), joint="curve")

    def ellipse(self, cx, cy, rx, ry, fill, outline=None, width=1.5):
        box = [(cx - rx) * SS, (cy - ry) * SS, (cx + rx) * SS, (cy + ry) * SS]
        self.d.ellipse(box, fill=fill, outline=outline, width=int(width * SS) if outline else 0)

    def line(self, pts, fill, width=1.5):
        self.d.line(self.s(pts), fill=fill, width=int(width * SS), joint="curve")

    def save(self, name):
        img = self.img.resize((self.w, self.h), Image.LANCZOS)
        img.save(os.path.join(OUT, name + ".png"))


def diamond(cx, cy, w, h):
    return [(cx, cy - h / 2), (cx + w / 2, cy), (cx, cy + h / 2), (cx - w / 2, cy)]


def block(c, cx, cy, w, h, height, top, left, right, outline=OUTLINE):
    """Pavé isométrique posé sur (cx, cy), de `height` px de haut."""
    b = diamond(cx, cy, w, h)
    t = diamond(cx, cy - height, w, h)
    c.poly([b[3], b[2], t[2], t[3]], left)
    c.poly([b[2], b[1], t[1], t[2]], right)
    c.poly(t, top)
    if outline:
        c.line([b[3], b[2], b[1]], outline)
        c.line([t[3], b[3]], outline)
        c.line([t[1], b[1]], outline)
        c.line([t[2], b[2]], outline, 1)
        c.line(t + [t[0]], outline)
    return t


# ----------------------------------------------------------------- sol

FLOOR_TOP = hexc("#3d3b5a")
FLOOR_ALT = hexc("#383654")


def floor_slab(c, top):
    b = diamond(c.cx, c.cy + SLAB, W, TH)
    t = diamond(c.cx, c.cy, W, TH)
    c.poly([b[3], b[2], t[2], t[3]], shade(top, 0.72))
    c.poly([b[2], b[1], t[1], t[2]], shade(top, 0.58))
    c.poly(t, top)
    # liseré clair sur les arêtes arrière
    c.line([t[3], t[0], t[1]], shade(top, 1.25), 1)
    c.line([t[3], t[2], t[1]], shade(top, 0.8), 1)
    return t


def make_floor():
    for name, col in (("floor_a", FLOOR_TOP), ("floor_b", FLOOR_ALT)):
        c = Canvas(TH + SLAB)
        floor_slab(c, col)
        c.save(name)


def make_exit():
    c = Canvas(TH + SLAB)
    floor_slab(c, FLOOR_TOP)
    for i, a in enumerate((60, 120, 200)):
        k = 0.9 - i * 0.22
        c.poly(diamond(c.cx, c.cy, W * k, TH * k), None, hexc("#5ef2d6", a), 3 - i * 0.5)
    c.poly(diamond(c.cx, c.cy, W * 0.3, TH * 0.3), hexc("#5ef2d6", 120))
    c.save("exit")


def make_pit():
    c = Canvas(TH + SLAB)
    t = floor_slab(c, FLOOR_TOP)
    k = 0.78
    hole = diamond(c.cx, c.cy, W * k, TH * k)
    c.poly(hole, hexc("#07060c"))
    # parois intérieures visibles au fond du trou
    depth = 14
    c.poly([hole[3], hole[0], (hole[0][0], hole[0][1] + depth), (hole[3][0] + 8, hole[3][1] + depth / 2)], hexc("#1c1a2b"))
    c.poly([hole[0], hole[1], (hole[1][0] - 8, hole[1][1] + depth / 2), (hole[0][0], hole[0][1] + depth)], hexc("#141220"))
    c.line(hole + [hole[0]], OUTLINE, 1.5)
    c.save("pit")

    c = Canvas(TH + SLAB)
    floor_slab(c, FLOOR_TOP)
    inner = diamond(c.cx, c.cy, W * k, TH * k)
    c.poly(inner, hexc("#7a5434"), OUTLINE, 1.5)
    for f in (0.33, 0.66):
        c.line([(inner[3][0] + (inner[0][0] - inner[3][0]) * f, inner[3][1] + (inner[0][1] - inner[3][1]) * f),
                (inner[2][0] + (inner[1][0] - inner[2][0]) * f, inner[2][1] + (inner[1][1] - inner[2][1]) * f)],
               hexc("#5c3d24"), 1.5)
    c.save("pit_filled")


# ----------------------------------------------------------------- murs, objets

def make_wall():
    # Murs bas : un mur haut masquerait les cases situées derrière lui.
    h = 24
    c = Canvas(TH + SLAB + h)
    block(c, c.cx, c.cy + SLAB, W, TH, h + SLAB, hexc("#6d6b93"), hexc("#4c4a6c"), hexc("#3b3957"))
    c.poly(diamond(c.cx, c.cy - h, W * 0.72, TH * 0.72), hexc("#77759e"))
    b = diamond(c.cx, c.cy + SLAB, W, TH)
    y = (h + SLAB) * 0.5
    c.line([(b[3][0], b[3][1] - y), (b[2][0], b[2][1] - y)], shade(hexc("#4c4a6c"), 0.8), 1)
    c.line([(b[2][0], b[2][1] - y), (b[1][0], b[1][1] - y)], shade(hexc("#3b3957"), 0.8), 1)
    c.save("wall")


def make_crates():
    c = Canvas(TH + SLAB + 48)
    w, hh = W * 0.62, TH * 0.62
    t = block(c, c.cx, c.cy, w, hh, 40, hexc("#c48a50"), hexc("#9a6a3c"), hexc("#7d532e"))
    inner = diamond(t[0][0], t[1][1], w * 0.7, hh * 0.7)
    c.poly(inner, None, hexc("#8c5f35"), 2)
    c.line([inner[3], inner[1]], hexc("#8c5f35"), 2)
    b = diamond(c.cx, c.cy, w, hh)
    c.line([(b[3][0], b[3][1] - 20), (b[2][0], b[2][1] - 20)], hexc("#6e4826"), 1.5)
    c.line([(b[2][0], b[2][1] - 20), (b[1][0], b[1][1] - 20)], hexc("#5a3a1f"), 1.5)
    c.save("crate")

    c = Canvas(TH + SLAB + 60)
    w, hh = W * 0.78, TH * 0.78
    t = block(c, c.cx, c.cy, w, hh, 50, hexc("#8a8fa6"), hexc("#626679"), hexc("#4c4f60"))
    b = diamond(c.cx, c.cy, w, hh)
    for y in (14, 36):
        c.line([(b[3][0], b[3][1] - y), (b[2][0], b[2][1] - y)], hexc("#3d4050"), 2.5)
        c.line([(b[2][0], b[2][1] - y), (b[1][0], b[1][1] - y)], hexc("#34364a"), 2.5)
    for (x, y) in ((b[3][0] + 10, b[3][1] - 25), (b[2][0] - 10, b[2][1] - 25), (b[2][0] + 10, b[2][1] - 25), (b[1][0] - 10, b[1][1] - 25)):
        c.ellipse(x, y, 2.5, 2.5, hexc("#b9bdd0"))
    c.poly(diamond(t[0][0], t[1][1], w * 0.5, hh * 0.5), hexc("#7b8097"), hexc("#5d6176"), 2)
    c.save("heavy")


def make_plates():
    for name, h in (("plate", 6), ("plate_down", 2)):
        c = Canvas(TH + SLAB)
        block(c, c.cx, c.cy, W * 0.6, TH * 0.6, h, hexc("#f2f2f8"), hexc("#b8b8c8"), hexc("#9a9aae"), hexc("#2b2940", 200))
        c.poly(diamond(c.cx, c.cy - h, W * 0.36, TH * 0.36), hexc("#ffffff", 140))
        c.save(name)


def make_doors():
    h = 60
    c = Canvas(TH + SLAB + h)
    b = diamond(c.cx, c.cy, W * 0.9, TH * 0.9)
    t = diamond(c.cx, c.cy - h, W * 0.9, TH * 0.9)
    c.poly([b[3], b[2], t[2], t[3]], (255, 255, 255, 150))
    c.poly([b[2], b[1], t[1], t[2]], (220, 220, 235, 150))
    c.poly(t, (255, 255, 255, 190))
    for f in (0.2, 0.45, 0.7):
        y0 = h * f
        c.line([(b[3][0], b[3][1] - y0), (b[2][0], b[2][1] - y0), (b[1][0], b[1][1] - y0)], (255, 255, 255, 230), 2)
    c.line([b[3], b[2], b[1]], (255, 255, 255, 255), 2)
    c.line(t + [t[0]], (255, 255, 255, 255), 2)
    c.line([t[3], b[3]], (255, 255, 255, 255), 2)
    c.line([t[1], b[1]], (255, 255, 255, 255), 2)
    c.save("door_closed")

    c = Canvas(TH + SLAB + h)
    b = diamond(c.cx, c.cy, W * 0.9, TH * 0.9)
    for p in (b[3], b[1]):
        block(c, p[0], p[1], 14, 7, h, (255, 255, 255, 255), (210, 210, 225, 255), (175, 175, 195, 255), hexc("#2b2940", 200))
    c.line([b[3], b[2], b[1]], (255, 255, 255, 120), 2)
    c.save("door_open")


# ----------------------------------------------------------------- personnages

def shadow(c, rx=26):
    c.ellipse(c.cx, c.cy, rx, rx * 0.42, (0, 0, 0, 90))


def body(c, top_y, bottom_y, w_top, w_bottom, col):
    pts = [(c.cx - w_top / 2, top_y), (c.cx + w_top / 2, top_y), (c.cx + w_bottom / 2, bottom_y), (c.cx - w_bottom / 2, bottom_y)]
    c.poly(pts, col)
    # ombrage côté droit
    c.poly([(c.cx + w_top * 0.1, top_y), (c.cx + w_top / 2, top_y), (c.cx + w_bottom / 2, bottom_y), (c.cx + w_bottom * 0.1, bottom_y)], shade(col, 0.8))
    c.ellipse(c.cx, bottom_y, w_bottom / 2, w_bottom * 0.2, shade(col, 0.8))
    c.ellipse(c.cx, top_y, w_top / 2, w_top * 0.2, shade(col, 1.15))
    c.line(pts + [pts[0]], OUTLINE, 2)


def head(c, cy, r, col):
    c.ellipse(c.cx, cy, r, r, col, OUTLINE, 2)
    # reflet + yeux tournés vers la caméra
    c.ellipse(c.cx - r * 0.35, cy - r * 0.4, r * 0.25, r * 0.18, (255, 255, 255, 110))
    for dx in (-0.32, 0.32):
        c.ellipse(c.cx + r * dx + r * 0.1, cy + r * 0.1, r * 0.13, r * 0.2, OUTLINE)


def make_characters():
    H = 170
    # Voyageur
    c = Canvas(H)
    shadow(c)
    col = hexc("#4fd8c8")
    body(c, c.cy - 62, c.cy - 6, 30, 40, col)
    c.poly([(c.cx - 26, c.cy - 58), (c.cx - 16, c.cy - 62), (c.cx - 16, c.cy - 28), (c.cx - 26, c.cy - 26)], hexc("#8c6a4a"), OUTLINE, 1.5)
    head(c, c.cy - 80, 17, hexc("#9ff0e5"))
    c.save("walker")

    # Éclaireur : élancé, capuche et écharpe
    c = Canvas(H)
    shadow(c, 22)
    col = hexc("#f2c14e")
    body(c, c.cy - 70, c.cy - 6, 22, 32, col)
    c.poly([(c.cx - 14, c.cy - 70), (c.cx + 14, c.cy - 70), (c.cx + 22, c.cy - 64), (c.cx - 4, c.cy - 60)], hexc("#e2553f"), OUTLINE, 1.5)
    c.poly([(c.cx + 16, c.cy - 66), (c.cx + 32, c.cy - 52), (c.cx + 26, c.cy - 48), (c.cx + 12, c.cy - 60)], hexc("#e2553f"), OUTLINE, 1.5)
    head(c, c.cy - 86, 15, hexc("#ffe39a"))
    c.poly([(c.cx - 16, c.cy - 88), (c.cx, c.cy - 112), (c.cx + 16, c.cy - 88), (c.cx, c.cy - 96)], col, OUTLINE, 1.5)
    c.save("scout")

    # Colosse : large, épaulières
    c = Canvas(H)
    shadow(c, 34)
    col = hexc("#e0604f")
    body(c, c.cy - 58, c.cy - 6, 52, 46, col)
    for dx in (-28, 28):
        c.ellipse(c.cx + dx, c.cy - 54, 13, 11, shade(col, 0.85 if dx > 0 else 1.05), OUTLINE, 2)
    c.line([(c.cx - 18, c.cy - 34), (c.cx + 18, c.cy - 34)], shade(col, 0.65), 3)
    head(c, c.cy - 72, 13, hexc("#f5a092"))
    c.save("colossus")

    # Horloger : robe, chapeau, cadran sur la poitrine
    c = Canvas(H)
    shadow(c, 26)
    col = hexc("#a77cf2")
    body(c, c.cy - 60, c.cy - 4, 24, 48, col)
    c.ellipse(c.cx, c.cy - 36, 10, 10, hexc("#f4efe1"), OUTLINE, 1.5)
    c.line([(c.cx, c.cy - 36), (c.cx, c.cy - 43)], OUTLINE, 1.5)
    c.line([(c.cx, c.cy - 36), (c.cx + 5, c.cy - 34)], OUTLINE, 1.5)
    head(c, c.cy - 76, 15, hexc("#d6c2fb"))
    c.ellipse(c.cx, c.cy - 89, 20, 5, hexc("#3a2b5c"), OUTLINE, 1.5)
    c.poly([(c.cx - 12, c.cy - 90), (c.cx - 10, c.cy - 112), (c.cx + 10, c.cy - 112), (c.cx + 12, c.cy - 90)], hexc("#3a2b5c"), OUTLINE, 1.5)
    c.line([(c.cx - 11, c.cy - 96), (c.cx + 11, c.cy - 96)], hexc("#f2c14e"), 2.5)
    c.save("clockmaker")

    # Sentinelle : drone flottant à œil rouge
    c = Canvas(H)
    c.ellipse(c.cx, c.cy, 22, 9, (0, 0, 0, 80))
    cy = c.cy - 52
    c.ellipse(c.cx, cy + 22, 26, 8, None, hexc("#ff4d5e", 160), 2)
    c.ellipse(c.cx, cy, 24, 24, hexc("#2e3140"), OUTLINE, 2)
    c.ellipse(c.cx - 7, cy - 9, 9, 6, (255, 255, 255, 50))
    c.ellipse(c.cx + 4, cy + 4, 10, 10, hexc("#ff4d5e"), OUTLINE, 1.5)
    c.ellipse(c.cx + 6, cy + 2, 3.5, 3.5, hexc("#ffd0d5"))
    c.line([(c.cx, cy - 24), (c.cx, cy - 36)], OUTLINE, 2)
    c.ellipse(c.cx, cy - 38, 3.5, 3.5, hexc("#ff4d5e"))
    c.save("sentinel")


# ----------------------------------------------------------------- surlignages et icônes

def make_overlays():
    c = Canvas(TH + SLAB)
    c.poly(diamond(c.cx, c.cy, W * 0.92, TH * 0.92), (255, 255, 255, 80), (255, 255, 255, 230), 2.5)
    c.save("highlight")

    c = Canvas(TH + SLAB)
    c.poly(diamond(c.cx, c.cy, W * 0.92, TH * 0.92), (255, 255, 255, 110))
    c.save("tile_fill")

    c = Canvas(TH + SLAB)
    c.ellipse(c.cx, c.cy, 9, 4.5, (255, 255, 255, 255))
    c.save("dot")


def icon(name, draw):
    size = 64
    c = Canvas(size, size)
    c.cx, c.cy = size / 2, size / 2
    draw(c)
    c.save(name)


def arrow(c, angle, double=False):
    def rot(x, y):
        a = math.radians(angle)
        return (c.cx + x * math.cos(a) - y * math.sin(a), c.cy + x * math.sin(a) + y * math.cos(a))
    white = (255, 255, 255, 255)
    if double:
        for off in (-9, 7):
            c.line([rot(-10, 10 + off), rot(0, -8 + off), rot(10, 10 + off)], white, 5)
    else:
        c.poly([rot(0, -22), rot(18, -2), rot(7, -2), rot(7, 20), rot(-7, 20), rot(-7, -2), rot(-18, -2)], white)


def make_icons():
    # Directions écran : Nord = haut-droite, Est = bas-droite, Sud = bas-gauche, Ouest = haut-gauche.
    angles = {"n": 45, "e": 135, "s": 225, "w": 315}
    for d, a in angles.items():
        icon("icon_move_" + d, lambda c, a=a: arrow(c, a))
        icon("icon_ability_" + d, lambda c, a=a: arrow(c, a, True))

    def hourglass(c):
        white = (255, 255, 255, 255)
        c.poly([(18, 12), (46, 12), (32, 32)], white)
        c.poly([(32, 32), (46, 52), (18, 52)], white)
        c.line([(14, 10), (50, 10)], white, 3)
        c.line([(14, 54), (50, 54)], white, 3)
    icon("icon_wait", hourglass)

    def cross(c):
        white = (255, 255, 255, 255)
        c.line([(18, 18), (46, 46)], white, 6)
        c.line([(46, 18), (18, 46)], white, 6)
    icon("icon_blocked", cross)

    def eye(c):
        white = (255, 255, 255, 255)
        c.ellipse(32, 32, 24, 13, None, white, 4)
        c.ellipse(32, 32, 8, 8, white)
    icon("icon_captured", eye)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_floor()
    make_exit()
    make_pit()
    make_wall()
    make_crates()
    make_plates()
    make_doors()
    make_characters()
    make_overlays()
    make_icons()
    print("sprites générés dans", OUT)
