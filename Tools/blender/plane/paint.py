"""Draws the Skylark's pictures: paint.png (its livery), dials.png (gauge faces, radios) and horizon.png.
    python paint.py OUT
    python paint.py OUT --twin      # only the Kestrel's livery, paint-twin.png
The places on the sheet match uv_body, uv_wing, uv_stab and uv_fin in skylark.py."""
import sys, os, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
S = 4096; WHITE, BLUE, NAVY, GOLD, SEAM = (236, 238, 240), (24, 74, 160), (14, 38, 92), (232, 177, 49), (150, 156, 164)
def font(px, bold=True):
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf' % ('-Bold' if bold else ''), '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'):
        if os.path.exists(f): return ImageFont.truetype(f, int(px))
    return ImageFont.load_default(int(px))
im = Image.new('RGB', (S, S), WHITE); d = ImageDraw.Draw(im)
REG = 'N417PL'
TWIN = '--twin' in sys.argv; EXT, NOSE, FULL = (2.4, 3.85, 11.1) if TWIN else (0, 3.0, 7.9)
if TWIN: BLUE, NAVY, GOLD, REG = (18, 34, 74), (120, 128, 142), (206, 152, 62), 'N726EG'

# ---------- the body, once per side ----------
def side(left):
    w, h = S, S // 4; a = Image.new('RGB', (w, h), WHITE); q = ImageDraw.Draw(a)
    X = lambda y: (NOSE - y) / FULL * w
    Zp = lambda z: h * (1 - (z - .6) / 1.95)
    def line(pts, c=SEAM, t=5): q.line([(X(y), Zp(z)) for y, z in pts], fill=c, width=t, joint='curve')
    def rivets(y0, z0, y1, z1, step=.045):
        n = int(math.hypot(y1 - y0, z1 - z0) / step)
        for i in range(n + 1): t = i / max(n, 1); x, z = X(y0 + (y1 - y0) * t), Zp(z0 + (z1 - z0) * t); q.ellipse((x - 3, z - 3, x + 3, z + 3), fill=(196, 200, 206))
    ys = [NOSE - .05 - i * .04 for i in range(int(FULL / .04) - 2)]
    # A blue belly that sweeps up to the tail, a thin gold line and a navy one riding on it.
    lift = lambda y: 0 if y > .9 - EXT else ((.9 - EXT - y) / 5.6) ** 1.7
    low = lambda y: 1.085 + .07 * math.cos(max(-1, min(1, (y - 1.9) / 1.1)) * math.pi / 2) + lift(y) * .62
    q.polygon([(X(y), Zp(low(y))) for y in ys] + [(X(ys[-1]), h), (X(ys[0]), h)], fill=BLUE)
    for off, th, c in ((.035, .040, GOLD), (.105, .016, NAVY)):
        q.polygon([(X(y), Zp(low(y) + off + th * (1 - lift(y) * .5))) for y in ys] + [(X(y), Zp(low(y) + off)) for y in reversed(ys)], fill=c)
    # Seams: cowl, firewall, doors, baggage door, frames down the tail.
    if TWIN: line([(2.55, .8), (2.55, 1.75)]); line([(1.55, .8), (1.55, 1.75)])
    else: line([(1.30, .7), (1.30, 1.80)]); line([(2.05, .8), (2.05, 1.72)]); line([(2.70, 1.30), (1.30, 1.36)], t=4)
    def loop(p, t=6): line(p + [p[0]], t=t)
    loop([(.72, 1.66), (.72, 1.12), (.60, .98), (-.06, .98), (-.06, 2.20), (.30, 2.20)], 7)
    if left and TWIN: loop([(-2.98, 2.18), (-3.62, 2.18), (-3.62, .92), (-2.98, .92)], 7)
    elif left: loop([(-1.02, 1.62), (-1.62, 1.62), (-1.62, 1.16), (-1.02, 1.16)], 6); q.rectangle((X(-1.30), Zp(1.60), X(-1.36), Zp(1.575)), fill=(120, 124, 130))
    for y in (-1.70 - EXT, -2.25 - EXT, -2.85 - EXT, -3.45 - EXT, -4.05 - EXT): z0 = 1.0; line([(y, z0), (y, 2.3)], t=3); rivets(y - .03, z0, y - .03, 2.2); rivets(y + .03, z0, y + .03, 2.2)
    if TWIN: rivets(1.0, 1.36, -4.2, 1.36)
    for y in (1.27, 1.33): rivets(y, .85, y, 1.78)
    for y in () if TWIN else (2.6, 2.4, 2.2, 1.9, 1.7, 1.5): x, z = X(y), Zp(1.335); q.ellipse((x - 9, z - 9, x + 9, z + 9), outline=(120, 124, 130), width=3)
    if left and not TWIN: loop([(1.95, 1.66), (1.62, 1.66), (1.62, 1.50), (1.95, 1.50)], 5)            # oil door
    # Rubber round the windows.
    cabin = [[(y, 1.62), (y - .40, 1.62), (y - .40, 2.10), (y, 2.10)] for y in (-.24 - i * .70 for i in range(5))]
    for p in [[(.68, 1.70), (-.02, 1.70), (-.02, 2.13), (.30, 2.13)], [(1.17, 1.845), (.77, 1.79), (.37, 2.17), (.25, 2.55), (1.17, 2.55)]] + cabin if TWIN else ([(.68, 1.70), (-.02, 1.70), (-.02, 2.13), (.30, 2.13)], [(-.14, 1.70), (-.92, 1.70), (-.92, 2.13), (-.14, 2.13)], [(-1.05, 1.71), (-1.58, 1.76), (-1.46, 2.06), (-1.05, 2.12)], [(1.17, 1.845), (.77, 1.79), (.37, 2.17), (.25, 2.55), (1.17, 2.55)]):
        q.line([(X(y), Zp(z)) for y, z in p + p[:2]], fill=(34, 36, 40), width=26, joint='curve')
    # The registration, big behind the door, and the name on the nose.
    def text(s, y, z, m, c, slant=.18):
        f = font(m / 1.95 * h * 1.36); bb = f.getbbox(s); t = Image.new('L', (bb[2] - bb[0] + 60, bb[3] - bb[1] + 20)); ImageDraw.Draw(t).text((30 - bb[0], 10 - bb[1]), s, font=f, fill=255)
        t = t.transform(t.size, Image.AFFINE, (1, slant, -slant * t.size[1] / 2, 0, 1, 0), Image.BICUBIC)
        if not left: t = t.transpose(Image.FLIP_LEFT_RIGHT)
        x, zz = X(y) - t.size[0] / 2, Zp(z) - t.size[1] / 2; a.paste(Image.new('RGB', t.size, c), (int(x), int(zz)), t)
    text(REG, -2.72 - EXT, 1.645, .20, BLUE if TWIN else NAVY); text('KESTREL' if TWIN else 'SKYLARK', 2.05 if TWIN else 1.02, 1.50 if TWIN else 1.545, .085, BLUE)
    if left and not TWIN: text('AVGAS 100LL', -.5, 2.235, .025, (190, 40, 30), 0)
    # A little road dust and exhaust behind the pipe.
    g = Image.new('L', (w, h)); gd = ImageDraw.Draw(g); random.seed(4)
    for i in range(0 if TWIN else 26): t = i / 26; gd.ellipse((X(1.4 - t * 2.4) - 90, Zp(.92 + t * .06) - 34 - 26 * t, X(1.4 - t * 2.4) + 90, Zp(.92 + t * .06) + 34 + 26 * t), fill=int(70 * (1 - t)))
    a.paste((40, 40, 44), (0, 0), g.filter(ImageFilter.GaussianBlur(22)))
    return a
im.paste(side(True), (0, 0)); im.paste(side(False), (0, S // 4))

# ---------- the wings ----------
def wing(top):
    v0, v1 = (.36, .495) if top else (.22, .355); h = int((v1 - v0) * S); a = Image.new('RGB', (S, h), WHITE); q = ImageDraw.Draw(a)
    X = lambda x: (.5 + x / (14.4 if TWIN else 11.4)) * S
    Y = lambda y: h * (1 - (y + (1.2 if TWIN else .9)) / (2.3 if TWIN else 2.2)); D = 1.4 if TWIN else 0
    for e in (-1, 1):
        q.polygon([(X(e * (4.55 + D)), 0), (X(e * (4.95 + D)), h), (X(e * (5.7 + D)), h), (X(e * (5.7 + D)), 0)], fill=BLUE)
        q.polygon([(X(e * (4.40 + D)), 0), (X(e * (4.80 + D)), h), (X(e * (4.88 + D)), h), (X(e * (4.48 + D)), 0)], fill=GOLD)
        for x in (.62, 1.1, 1.6, 2.1, 2.55, 2.98, 3.4, 3.8, 4.2): 
            q.line((X(e * x), 0, X(e * x), h), fill=(206, 210, 215), width=3)
            for i in range(60): yy = i / 60 * h; q.ellipse((X(e * x) - 9, yy, X(e * x) - 4, yy + 5), fill=(200, 204, 210)); q.ellipse((X(e * x) + 4, yy, X(e * x) + 9, yy + 5), fill=(200, 204, 210))
        for i in range(150): x = X(e * (.62 + i / 150 * 4.4)); q.ellipse((x, Y(.42), x + 5, Y(.42) + 5), fill=(200, 204, 210))
        if top:
            q.rectangle((min(X(e * .56), X(e * .92)), Y(.9), max(X(e * .56), X(e * .92)), Y(-.2)), fill=(52, 55, 62))                 # walkway
            x, y = X(e * 1.45), Y(.35); q.ellipse((x - 26, y - 26, x + 26, y + 26), fill=(170, 174, 180), outline=(190, 40, 30), width=7)
    f = font(.52 / 2.2 * h * 1.36); s = REG; bb = f.getbbox(s); t = Image.new('L', (bb[2] - bb[0] + 8, bb[3] - bb[1] + 8)); ImageDraw.Draw(t).text((4 - bb[0], 4 - bb[1]), s, font=f, fill=255)
    t = t.resize((int(t.size[0] * (2200 / 11400 * S) / (h * 1.0) * 1.0), t.size[1]))
    if top: cx = X(3.0 + D)                                      # read from behind on top of the right wing, from below under the left
    else: t = t.transpose(Image.FLIP_LEFT_RIGHT); cx = X(-2.2)
    a.paste(Image.new('RGB', t.size, NAVY), (int(cx - t.size[0] / 2), int(Y(.30) - t.size[1] / 2)), t)
    im.paste(a, (0, S - int(v1 * S)))
wing(True); wing(False)

# ---------- tail ----------
def patch(u0, v0, u1, v1, draw):
    w, h = int((u1 - u0) * S), int((v1 - v0) * S); a = Image.new('RGB', (w, h), WHITE); draw(ImageDraw.Draw(a), w, h, a); im.paste(a, (int(u0 * S), S - int(v1 * S)))
def stab(q, w, h, a):
    X = lambda x: (x + 1.9) / 3.8 * w
    for e in (-1, 1):
        q.polygon([(X(e * 1.30), 0), (X(e * 1.42), h), (X(e * 1.95), h), (X(e * 1.95), 0)], fill=BLUE); q.polygon([(X(e * 1.23), 0), (X(e * 1.35), h), (X(e * 1.39), h), (X(e * 1.27), 0)], fill=GOLD)
        for x in (.3, .6, .9, 1.2): q.line((X(e * x), 0, X(e * x), h), fill=(206, 210, 215), width=3)
patch(.0, .0, .50, .20, stab)
def fin(q, w, h, a):
    Y = lambda y: (y + 4.9) / 2.0 * (.22 / .225) * w; Zz = lambda z: h * (1 - (.02 + (z - 1.5) / 1.7 * .18) / .20)
    q.rectangle((0, 0, w, h), fill=BLUE)
    q.polygon([(0, Zz(1.98)), (w, Zz(1.60)), (w, h), (0, h)], fill=WHITE)
    for o, t, c in ((.0, .05, GOLD), (.09, .016, (236, 238, 240))): q.polygon([(0, Zz(1.98 + o)), (w, Zz(1.60 + o)), (w, Zz(1.60 + o + t)), (0, Zz(1.98 + o + t))], fill=c)
    # A lark: two swept wings and a body.
    cx, cy, k = Y(-4.02), Zz(2.55), w * .13
    for pts in ([(-1.5, .55), (-.2, .10), (.95, -.62), (.35, .26), (-.3, .42)], [(-.55, .30), (.35, .95), (.62, 1.0), (.30, .22)], [(.2, .2), (.9, .05), (1.28, .12), (.9, .30), (.1, .45)]): q.polygon([(cx - x * k, cy + y * k) for x, y in pts], fill=(236, 238, 240))
patch(.515, .0, .745, .20, fin)
r = im.crop((int(.515 * S), S - int(.20 * S), int(.745 * S), S)); im.paste(r, (int(.745 * S), S - int(.20 * S)))
q = ImageDraw.Draw(im); q.rectangle((int(.975 * S), 0 + S - int(.992 * S), S, S - int(.955 * S)), fill=WHITE); q.rectangle((int(.975 * S), S - int(.955 * S), S, S - int(.92 * S)), fill=BLUE)
im.resize((2048, 2048), Image.LANCZOS).save(os.path.join(OUT, 'paint-twin.png' if TWIN else 'paint.png'))
if TWIN: sys.exit()

# ---------- gauge faces ----------
C = 768; sheet = Image.new('RGB', (C * 4, C * 4), (14, 15, 18))
def face(draw):
    a = Image.new('RGB', (C, C), (14, 15, 18)); q = ImageDraw.Draw(a); draw(q, a); return a
def pol(deg, r): t = math.radians(deg - 90); return C / 2 + math.cos(t) * r * C / 2, C / 2 + math.sin(t) * r * C / 2
def tick(q, deg, r0, r1, w, c=(240, 240, 236)): q.line((*pol(deg, r0), *pol(deg, r1)), fill=c, width=w)
def arc(q, a0, a1, r, w, c): b = C / 2 * (1 - r); q.arc((b, b, C - b, C - b), a0 - 90, a1 - 90, fill=c, width=w)
def word(q, s, x, y, px, c=(240, 240, 236)): q.text((C * x, C * y), s, font=font(px), fill=c, anchor='mm')
G, Y, R = (46, 190, 96), (240, 190, 40), (226, 60, 44)
def speed(q, a):          # 0 to 160 knots over 320 degrees; C# uses the same scale (2 degrees a knot)
    arc(q, 45 * 2, 128 * 2, .95, 34, G); arc(q, 128 * 2, 158 * 2, .95, 34, Y); tick(q, 158 * 2, .80, .97, 18, R); arc(q, 40 * 2, 85 * 2, .84, 18, (236, 236, 232))
    for k in range(0, 161, 5): tick(q, k * 2, .74 if k % 20 == 0 else .82, .95, 9 if k % 20 == 0 else 5)
    for k in range(0, 161, 20): x, y = pol(k * 2, .58); q.text((x, y), str(k), font=font(74), fill=(240, 240, 236), anchor='mm')
    word(q, 'KNOTS', .5, .30, 44)
def alt(q, a):            # a hand for hundreds of feet, a short one for thousands
    for k in range(50): tick(q, k * 7.2, .80 if k % 5 == 0 else .88, .96, 10 if k % 5 == 0 else 5)
    for k in range(10): x, y = pol(k * 36, .64); q.text((x, y), str(k), font=font(92), fill=(240, 240, 236), anchor='mm')
    word(q, 'FEET', .5, .32, 44); word(q, '100', .5, .68, 36)
def rpm(q, a):            # 0 to 30 hundred, 240 degrees starting lower left
    f = lambda k: -120 + k * 8; arc(q, f(21), f(26.5), .95, 34, G); tick(q, f(27), .80, .97, 18, R)
    for k in range(31): tick(q, f(k), .78 if k % 5 == 0 else .87, .96, 10 if k % 5 == 0 else 5)
    for k in range(0, 31, 5): x, y = pol(f(k), .60); q.text((x, y), str(k), font=font(74), fill=(240, 240, 236), anchor='mm')
    word(q, 'RPM', .5, .72, 50); word(q, 'x 100', .5, .80, 36)
def card(q, a):
    for k in range(72): tick(q, k * 5, .82 if k % 2 == 0 else .89, .96, 9 if k % 2 == 0 else 5)
    for k in range(12):
        s = {0: 'N', 3: 'E', 6: 'S', 9: 'W'}.get(k, str(k * 3)); t = Image.new('RGBA', (160, 160)); ImageDraw.Draw(t).text((80, 80), s, font=font(92 if s.isalpha() else 62), fill=(240, 240, 236), anchor='mm'); t = t.rotate(-k * 30, Image.BICUBIC); x, y = pol(k * 30, .66); a.paste(t, (int(x - 80), int(y - 80)), t)
def fuel(q, a):           # left half: fuel, right half: oil
    f = lambda k: 230 + k * 80; arc(q, f(0), f(.15), .90, 40, R)
    for k in (0, .25, .5, .75, 1): tick(q, f(k), .72, .93, 11)
    g = lambda k: 130 - k * 80; arc(q, g(.75), g(.3), .90, 40, G); arc(q, g(1), g(.85), .90, 40, R)
    for k in (0, .25, .5, .75, 1): tick(q, g(k), .72, .93, 11)
    x, y = pol(f(0), .56); word(q, 'E', x / C, y / C, 60); x, y = pol(f(1), .56); word(q, 'F', x / C, y / C, 60); word(q, 'FUEL', .30, .5, 40); word(q, 'OIL', .72, .5, 40); q.line((C / 2, C * .12, C / 2, C * .88), fill=(60, 62, 70), width=6)
def blank(q, a): q.rectangle((0, 0, C, C / 2), fill=(66, 142, 226)); q.rectangle((0, C / 2, C, C), fill=(122, 84, 58))
for i, f in enumerate((speed, blank, alt, rpm, card, fuel)): sheet.paste(face(f), (i % 3 * C, i // 3 * C))
rows = (('COM', '118.30', '121.90'), ('NAV', '112.40', '110.55'), ('XPDR', '1200', 'ALT'), ('FUEL', '38.5', 'GAL'))
for i, (n, a1, b1) in enumerate(rows):
    t = Image.new('RGB', (960, 376), (8, 12, 12)); q = ImageDraw.Draw(t); q.text((40, 40), n, font=font(56), fill=(150, 160, 160)); q.text((40, 235), a1, font=font(170), fill=(92, 246, 170), anchor='lm'); q.text((920, 235), b1, font=font(96), fill=(60, 170, 120), anchor='rm')
    top = C * 2 + int(i * .125 * .98 * C * 4); sheet.paste(t.resize((C * 2, int(.125 * .98 * C * 4) + 4)), (0, top))
q = ImageDraw.Draw(sheet)
for i, s in enumerate(('AIRSPEED', 'HORIZON', 'ALTITUDE')): y = int((1 - (.5 - .105 - i * .03)) * C * 4); q.rectangle((C * 2, y, C * 3, y + int(.025 * C * 4)), fill=(10, 11, 13)); q.text((C * 2.5, y + .0125 * C * 4), s, font=font(66), fill=(225, 225, 220), anchor='mm')
y0, y1 = int((1 - .30) * C * 4), int((1 - .26) * C * 4); q.rectangle((C * 2, y0, C * 3, y1), fill=(20, 21, 24)); [q.text((C * (2.1 + i * .2), (y0 + y1) / 2), s, font=font(84), fill=(240, 240, 232), anchor='mm') for i, s in enumerate(('33', 'N', '3', '6', 'E'))]; q.line((C * 2.5, y0, C * 2.5, y1), fill=GOLD, width=8)
sheet.resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, 'dials.png'))
# The horizon ball: 90 degrees of sky over 90 of ground, a line every 10.
h = Image.new('RGB', (1024, 2048), (58, 136, 224)); q = ImageDraw.Draw(h); q.rectangle((0, 1024, 1024, 2048), fill=(120, 82, 56)); q.rectangle((0, 1016, 1024, 1032), fill=(246, 246, 242))
for k in range(-6, 7):
    if k == 0: continue
    y = 1024 - k * 10 / 90 * 1024 * 1.0; w = 150 if k % 2 == 0 else 80; q.line((512 - w, y, 512 + w, y), fill=(246, 246, 242), width=9)
    if k % 2 == 0: [q.text((512 + e * (w + 50), y), str(abs(k) * 10), font=font(56), fill=(246, 246, 242), anchor='mm') for e in (-1, 1)]
h.resize((256, 512), Image.LANCZOS).save(os.path.join(OUT, 'horizon.png'))
