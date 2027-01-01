# Draws the moving pictures of Tokyo's light walls: led.py <MPLUS1p-Black.ttf> <Assets/PocketPet folder>
# Eight strips, each 1024 x 128 and endless to the side: LifeTokyoNight.cs lets them run.
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont
F, A = sys.argv[1:3]; W, H = 1024, 128; im = Image.new("RGB", (W, H * 8)); R = random.Random(7)
def hx(s): return tuple(int(s[i:i + 2], 16) for i in (1, 3, 5))
def dots(s, back, n=4):
    # Every n pixels one lamp: a dark grid over the picture.
    a = np.asarray(s).astype(float); y, x = np.mgrid[0:H, 0:W]; m = ((x % n == n - 1) | (y % n == n - 1)); a[m] = a[m] * 0.45; return Image.fromarray(a.astype("uint8"))
def text(items, back):
    s = Image.new("RGB", (W, H), back); d = ImageDraw.Draw(s); f = ImageFont.truetype(F, 70); w = [d.textlength(t, font=f) for t, _ in items]; gap = (W - sum(w)) / len(items); x = gap / 2
    assert gap > 8, gap
    for (t, c), q in zip(items, w): d.text((x, 4), t, font=f, fill=c); x += q + gap
    return dots(s, back)
rows = []
rows.append(text([("渋谷へようこそ", "#FFB02E"), ("今夜は晴れ", "#FF5A36")], "#120804"))
rows.append(text([("TOKYO NIGHT", "#4CF0FF"), ("終電 0:12", "#FF4FB0")], "#060414"))
# Bars of an equalizer, green to red.
s = Image.new("RGB", (W, H), "#05060E"); d = ImageDraw.Draw(s)
for i in range(64):
    h = 0.3 + 0.28 * math.sin(i * math.pi * 2 / 64 * 5) + 0.3 * abs(math.sin(i * math.pi * 2 / 64 * 9 + 1)) + R.random() * 0.12
    for j in range(16):
        if j / 16 < h: t = j / 15; c = (int(40 + 215 * min(1, t * 1.8)), int(255 * min(1, 2.1 - t * 2)), int(150 * (1 - t) + 120 * max(0, t - 0.6) * 2)); d.rectangle((i * 16 + 2, H - 8 * j - 7, i * 16 + 13, H - 8 * j - 2), fill=tuple(max(0, min(255, v)) for v in c))
rows.append(s)
# Waves of pink, violet and blue light.
y, x = np.mgrid[0:H, 0:W]; u = x / W * 2 * np.pi; v = y / H
t = 0.5 + 0.5 * np.sin(u * 2 + np.sin(v * 5 + u) * 1.1 + v * 4); q = 0.5 + 0.5 * np.sin(u * 3 - v * 6)
a = np.stack([40 + 215 * t, 20 + 190 * q * (1 - t), 130 + 125 * (1 - t * 0.5)], -1); rows.append(dots(Image.fromarray(a.clip(0, 255).astype("uint8")), 0))
# A parade of little pixel monsters.
s = Image.new("RGB", (W, H), "#07061C"); d = ImageDraw.Draw(s)
for i in range(90): d.rectangle((lambda a, b: (a, b, a + 3, b + 3))(R.randrange(0, W, 4), R.randrange(0, H, 4)), fill=R.choice(["#2A2A6E", "#4A3A9E", "#1E4F8E"]))
C = ["#FF3FA0", "#4CF0FF", "#FFE24A", "#7CFF6B", "#FF8A2E", "#B78BFF", "#FF5A5A", "#4CF0B0"]
for i in range(8):
    g = [[R.random() < 0.55 for _ in range(5)] for _ in range(9)]; g[3][2] = g[3][1] = True; g[0][4] = True; x0 = i * 128 + 20
    for r in range(9):
        for c in range(9):
            on = g[r][c if c < 5 else 8 - c] or (2 <= r <= 6 and 2 <= c <= 6)
            if on: d.rectangle((x0 + c * 10, 18 + r * 10, x0 + c * 10 + 8, 26 + r * 10), fill=C[i])
    for c in (2, 6): d.rectangle((x0 + c * 10 - 2, 46, x0 + c * 10 + 10, 58), fill="#FFFFFF"); d.rectangle((x0 + c * 10 + 2, 50, x0 + c * 10 + 7, 57), fill="#101020")
rows.append(s)
# Goldfish in blue water.
a = np.stack([10 + 20 * q, 60 + 90 * q * v[::-1], 150 + 90 * t * 0.6], -1); s = Image.fromarray(a.clip(0, 255).astype("uint8")); d = ImageDraw.Draw(s)
for i in range(7):
    cx, cy, k, c = 70 + i * 146, 40 + (i * 37) % 52, 1 + (i % 3) * 0.25, ["#FF5A1E", "#FFFFFF", "#FF2E4E", "#FFB02E"][i % 4]
    d.ellipse((cx - 30 * k, cy - 13 * k, cx + 26 * k, cy + 13 * k), fill=c); d.polygon([(cx - 24 * k, cy), (cx - 56 * k, cy - 19 * k), (cx - 46 * k, cy), (cx - 56 * k, cy + 19 * k)], fill=c); d.polygon([(cx - 6 * k, cy - 10 * k), (cx - 20 * k, cy - 24 * k), (cx + 8 * k, cy - 10 * k)], fill=c)
    if c == "#FFFFFF": d.ellipse((cx - 12, cy - 10, cx + 8, cy + 4), fill="#FF3A1E")
    d.ellipse((cx + 15 * k, cy - 5 * k, cx + 20 * k, cy), fill="#101010")
for i in range(26): r = R.randrange(2, 6); px, py = R.randrange(8, W - 8), R.randrange(8, H - 8); d.ellipse((px - r, py - r, px + r, py + r), outline="#BFF0FF", width=1)
rows.append(s)
# Arrows that run.
s = Image.new("RGB", (W, H), "#14030E"); d = ImageDraw.Draw(s)
for i in range(-1, 16): c = ["#FF2E88", "#FF6A3A", "#FFD21F", "#FF6A3A"][i % 4]; X = i * 64; d.polygon([(X, 0), (X + 30, 0), (X + 94, 64), (X + 30, 128), (X, 128), (X + 64, 64)], fill=c)
d.polygon([(-64 + 0, 0), (-64 + 30, 0), (-64 + 94, 64), (-64 + 30, 128), (-64, 128), (0, 64)], fill="#FF6A3A"); rows.append(s)
# The mountain at sunrise, clouds drifting by.
a = np.zeros((H, W, 3)); a[..., 0] = 255 - 60 * (1 - v); a[..., 1] = 70 + 130 * v; a[..., 2] = 150 - 60 * v; s = Image.fromarray(a.astype("uint8")); d = ImageDraw.Draw(s)
for m in range(2):
    X = 256 + m * 512; d.ellipse((X + 70, 12, X + 130, 72), fill="#FFF1B0"); d.polygon([(X - 190, 128), (X - 40, 30), (X + 30, 30), (X + 180, 128)], fill="#3A3A8E"); d.polygon([(X - 78, 55), (X - 40, 30), (X + 30, 30), (X + 66, 54), (X + 40, 50), (X + 20, 60), (X - 4, 49), (X - 30, 62), (X - 50, 50)], fill="#FFFFFF")
for i in range(10): X, Y = 50 + i * 100, 76 + (i * 29) % 40; [d.rounded_rectangle((X - w, Y + o, X + w, Y + o + 7), 4, fill="#FFE3EC") for w, o in ((34, 0), (20, -7))]
rows.append(s)
for i, r in enumerate(rows): im.paste(r, (0, i * H))
im.save(A + "/Resources/PocketPet/Tex/led.png"); im.save("/tmp/led/led.png")
