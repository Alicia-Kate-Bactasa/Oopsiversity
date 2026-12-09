"""Generates assets/sprites/students/s1..s12_idle.png (96x32, 3 idle frames, faceless, varied hair).
Run: python3 art_sources/make_students.py   (needs Pillow)"""
from PIL import Image
import os

OUT = "assets/sprites/students"
os.makedirs(OUT, exist_ok=True)

def is_hair(p):
    r, g, b = p[:3]; return r <= 165 and r > g > b and r - b >= 35
def is_navy(p):
    r, g, b = p[:3]; return b > r + 25 and r < 45 and g < 45
def is_skin(p):
    r, g, b = p[:3]; return r >= 185 and r > g > b and g >= 110 and r - b >= 45 and not is_hair(p)
def clamp(c): return max(0, min(255, int(c)))
def mul(c, k): return tuple(clamp(x * k) for x in c) + (255,)

BASE_SKIN = (255, 217, 184)

# name, base, style, hair rgb, bottoms rgb, skin multiplier
V = [
    ("s1", "dango", "bob",     (28, 22, 24),  (22, 28, 68), (1.0, 1.0, 1.0)),
    ("s2", "dango", "long",    (75, 48, 30),  (30, 30, 38), (0.93, 0.84, 0.74)),
    ("s3", "ishie", "pigtails", (205, 160, 70), (22, 28, 68), (1.0, 0.97, 0.95)),
    ("s4", "dango", "buns",    (24, 20, 26),  (60, 28, 40), (0.86, 0.72, 0.58)),
    ("s5", "dango", "buzz",    (150, 60, 30), (30, 30, 38), (0.95, 0.88, 0.8)),
    ("s6", "dango", "bangs",   (180, 130, 80), (22, 28, 68), (1.0, 1.0, 1.0)),
    ("s7", "dango", "afro",    (35, 26, 22),  (40, 50, 60), (0.8, 0.64, 0.5)),
    ("s8", "ishie", "pigtails", (40, 30, 28), (22, 28, 68), (0.9, 0.78, 0.66)),
    ("s9", "dango", "ponytail", (110, 70, 40), (30, 30, 38), (1.0, 0.95, 0.9)),
    ("s10", "dango", "longbangs", (22, 18, 20), (22, 28, 68), (0.97, 0.9, 0.82)),
    ("s11", "dango", "curly",  (95, 55, 30),  (60, 28, 40), (0.84, 0.68, 0.54)),
    ("s12", "dango", "bob",    (215, 185, 110), (40, 50, 60), (1.0, 1.0, 1.0)),
]

def build(base, style, hair, bot, sk):
    im = Image.open(f"assets/sprites/characters/{base}_idle.png").convert("RGBA")
    out = im.copy(); px = out.load()
    H, Hd, Hl = mul(hair, 1.0), mul(hair, 0.62), mul(hair, 1.3)
    skin = tuple(clamp(BASE_SKIN[c] * sk[c]) for c in range(3)) + (255,)
    for y in range(32):
        for x in range(96):
            p = px[x, y]
            if p[3] == 0: continue
            if is_hair(p):
                lum = sum(p[:3]) / 3 / 100.0
                px[x, y] = tuple(clamp(hair[c] * lum / 0.9) for c in range(3)) + (255,)
            elif is_navy(p):
                k = p[2] / 68.0
                px[x, y] = tuple(clamp(bot[c] * (0.85 + 0.15 * k)) for c in range(3)) + (255,)
            elif is_skin(p):
                px[x, y] = tuple(clamp(p[c] * sk[c]) for c in range(3)) + (255,)
    for f in range(3):
        ox = f * 32
        top = min(y for y in range(32) for x in range(32) if px[ox + x, y][3] > 0)
        def put(x, ry, col):
            if 0 <= x < 32 and 0 <= top + ry < 32:
                px[ox + x, top + ry] = col
        def clear(x, ry):
            if 0 <= x < 32 and 0 <= top + ry < 32:
                px[ox + x, top + ry] = (0, 0, 0, 0)
        def rect(x0, y0, x1, y1, col):
            for yy in range(y0, y1 + 1):
                for xx in range(x0, x1 + 1):
                    put(xx, yy, col)
        # faceless: eyes, mouth, cheeks -> skin
        for ry in range(6, 12):
            for x in range(11, 22):
                q = px[ox + x, top + ry]
                if q[3] and not is_hair(q) and not is_navy(q):
                    if (q[0] < 100) or (q[0] > 190 and q[1] < 175 and q[2] < 175):
                        px[ox + x, top + ry] = skin
        if style == "long":
            rect(8, 8, 10, 16, Hd); rect(22, 8, 24, 16, Hd); rect(9, 9, 9, 15, H); rect(23, 9, 23, 15, H)
        elif style == "longbangs":
            rect(8, 8, 10, 17, H); rect(22, 8, 24, 17, H); rect(8, 12, 8, 17, Hd); rect(24, 12, 24, 17, Hd)
            rect(11, 5, 21, 7, H); rect(12, 8, 13, 8, H); rect(19, 8, 20, 8, H)
        elif style == "bangs":
            rect(11, 5, 21, 7, H); rect(11, 8, 12, 8, Hd); rect(20, 8, 21, 8, Hd); rect(14, 5, 16, 5, Hl)
        elif style == "buns":
            rect(7, 1, 10, 4, H); rect(22, 1, 25, 4, H); put(8, 1, Hl); put(23, 1, Hl); rect(8, 5, 9, 5, Hd); rect(23, 5, 24, 5, Hd)
        elif style == "buzz":
            for ry in range(7, 13):
                for x in list(range(8, 11)) + list(range(22, 25)):
                    q = px[ox + x, top + ry]
                    if q[3] and is_hair(px[ox + x, top + ry][:3] + (255,)) or (q[3] and q[:3] == H[:3]):
                        px[ox + x, top + ry] = skin if 8 < x < 24 and ry >= 9 else (0, 0, 0, 0)
            for ry in range(5, 8):
                for x in range(11, 22):
                    if px[ox + x, top + ry][3] == 0 or ry >= 6:
                        pass
        elif style == "afro":
            rect(6, 3, 8, 9, H); rect(24, 3, 26, 9, H); rect(9, 0, 23, 1, H); rect(7, 2, 25, 2, H); rect(8, 1, 8, 1, H); rect(24, 1, 24, 1, H)
            put(12, 1, Hl); put(18, 1, Hl); put(21, 3, Hl); put(10, 4, Hl)
        elif style == "ponytail":
            rect(23, 5, 26, 7, H); rect(25, 8, 27, 13, H); rect(26, 14, 27, 17, Hd); put(25, 5, Hl); put(26, 9, Hl)
            put(23, 5, (225, 90, 110, 255))
        elif style == "curly":
            for (x, ry) in [(8, 3), (7, 5), (8, 7), (24, 3), (25, 5), (24, 7), (10, 1), (13, 0), (17, 0), (21, 1), (7, 9), (25, 9)]:
                rect(x - 1, ry, x + 1, ry + 1, H)
            put(13, 0, Hl); put(21, 1, Hl); put(7, 5, Hl)
        # bob and pigtails: base silhouette is already distinct
    return out

def main():
    sheet = Image.new("RGBA", (len(V) * 70, 70), (90, 130, 90, 255))
    for i, (n, base, style, hair, bot, sk) in enumerate(V):
        img = build(base, style, hair, bot, sk)
        img.save(f"{OUT}/{n}_idle.png")
        sheet.alpha_composite(img.crop((0, 0, 32, 32)).resize((64, 64), Image.NEAREST), (i * 70 + 3, 3))
    sheet.save(os.environ.get("PREVIEW", "/tmp/students_preview.png"))

main()
