"""The whole of Karsa on paper: streets, blocks, houses, landmarks, 360 by 360 metres (25 of the first street).

x runs east, z north, metres, (0,0) in the south-west corner. The first street sits unchanged at x 140..220, z 0..150.
Houses only face the four ways, so one lit model per way and kind can stand in many places (the sun never moves).
plan() gives everything; run it to draw the map: python3 city.py <picture.jpg>"""
import math, random, sys
from shapely.geometry import Polygon, LineString, Point, box
from shapely.ops import unary_union
from shapely import affinity
from houses import KINDS, WAYS, index

SIZE = 360; BAY = 3.1; DEEP = 8.0
# name, points, width
STREETS = [
    ('Tower Street', [(180, 4), (180, 150)], 15), ('Tower Street North', [(180, 150), (180, 356)], 13),
    ('Embassy Road', [(262, 4), (262, 356)], 14), ('Mill Street', [(96, 4), (96, 356)], 10), ('West Wall', [(26, 4), (26, 356)], 8), ('East Wall', [(332, 4), (332, 356)], 8),
    ('Checkpoint Road', [(4, 14), (140, 14)], 11), ('Checkpoint Road', [(220, 14), (356, 14)], 11), ('Tanner Street', [(4, 108), (140, 108)], 9), ('Hotel Street', [(220, 100), (356, 100)], 10),
    ('Square Road', [(4, 172), (356, 172)], 12), ('Market Street', [(4, 316), (356, 316)], 11), ('Station Road', [(180, 238), (356, 238)], 11),
]
ALLEYS = [([(26, 58), (172, 58)], 4.2), ([(188, 81), (262, 81)], 4.2), ([(62, 14), (62, 108)], 3.4), ([(132, 58), (132, 172)], 3.4), ([(226, 14), (226, 172)], 3.6), ([(296, 14), (296, 172)], 3.6),
          ([(26, 140), (140, 140)], 3.4), ([(226, 136), (332, 136)], 3.4), ([(58, 172), (58, 230)], 3.4), ([(136, 172), (136, 216)], 3.4), ([(220, 172), (220, 238)], 3.4), ([(300, 172), (300, 316)], 3.4),
          ([(180, 206), (262, 206)], 3.4), ([(262, 206), (332, 206)], 3.4), ([(262, 278), (332, 278)], 3.6), ([(60, 270), (60, 356)], 3.4), ([(136, 270), (136, 356)], 3.4), ([(222, 284), (222, 356)], 3.4), ([(296, 54), (332, 54)], 3.4), ([(226, 48), (262, 48)], 3.4)]
RIVER = LineString([(-10, 262), (60, 252), (128, 246), (180, 262), (236, 268), (262, 262)]).buffer(11, cap_style=2).union(LineString([(262, 262), (300, 256), (370, 262)]).buffer(11, cap_style=2))
# name, rectangle x0 z0 x1 z1, height, what it is for
PLACES = [
    ('Clock Tower Square', (150, 150, 210, 196), 0, 'open'), ('Hotel Varos', (232, 108, 254, 128), 34, 'tall'), ('Covered market', (68, 322, 128, 348), 7, 'market'), ('Hospital', (104, 180, 130, 214), 14, 'big'),
    ('Embassy', (272, 22, 324, 48), 11, 'compound'), ('School', (34, 180, 54, 226), 8, 'big'), ('Football field', (34, 64, 58, 102), 0, 'open'), ('Bus yard', (270, 284, 294, 310), 0, 'open'),
    ('Water tower', (310, 214, 324, 230), 26, 'tall'), ('Old fort', (190, 324, 214, 350), 13, 'big'), ('Radio mast', (36, 326, 50, 342), 38, 'tall'), ('Cinema', (106, 62, 126, 92), 15, 'big'), ('Power station', (306, 60, 326, 92), 12, 'big'),
]
NOW = box(160, 1, 200, 131)          # the part of today's Karsa you can walk in

def plan(seed=4):
    r = random.Random(seed); ground = box(0, 0, SIZE, SIZE); roads = [(n, LineString(p).buffer(w / 2, cap_style=2, join_style=2)) for n, p, w in STREETS]; lanes = [LineString(p).buffer(w / 2, cap_style=2) for p, w in ALLEYS]
    kept = [(n, box(*q), h, k) for n, q, h, k in PLACES]; open_ = unary_union([g for _, g in roads] + lanes + [RIVER.buffer(3)]); houses = []; first = box(140, 0, 220, 150)
    # today's houses, where they stand
    for s, rows in ((-1, ((21.7, 7, 4), (-.1, 6, 3), (-18.8, 5, 5), (-34.4, 6, 4), (-59, 6, 4), (-77.7, 6, 5), (-96.4, 6, 3))), (1, ((21.7, 6, 3), (3, 5, 5), (-12.6, 5, 4), (-34.6, 6, 3), (-53.3, 6, 5), (-72, 7, 4), (-93.8, 7, 5)))):
        for y, n, f in rows: x = 180 - s * 7.4; a, b = sorted((x, x - s * DEEP)); houses.append(dict(at=box(a, 24 - y, b, 24 - y + n * BAY), floors=f, way='EW'[s > 0], bays=n, now=True))
    taken = unary_union([h['at'] for h in houses] + [g for _, g, _, _ in kept])
    blocks = ground.buffer(-3).difference(open_); blocks = [b for b in (blocks.geoms if hasattr(blocks, 'geoms') else [blocks]) if b.area > 120]
    # rows of houses along every street and lane, each facing it
    rows = [(p, w, 0) for _, p, w in STREETS] + [(p, w, 1) for p, w in ALLEYS]
    for p, w, small in rows:
        (x0, z0), (x1, z1) = p; along = abs(x1 - x0) > abs(z1 - z0)
        for side in (-1, 1):
            t, end = (min(x0, x1), max(x0, x1)) if along else (min(z0, z1), max(z0, z1))
            while t < end - 4 * BAY:
                n = r.choice((4, 5, 5, 6, 6, 7)); l = n * BAY; back = r.choice((0, 0, 0, .6, 1.4)) if not small else 0; d0 = side * (w / 2 + .1 + back); d1 = d0 + side * DEEP; ok = False
                for m in (n, 5, 4):
                    l = m * BAY; a, b = sorted((d0, d1)); q = box(t, z0 + a, t + l, z0 + b) if along else box(x0 + a, t, x0 + b, t + l)
                    if ground.buffer(-3).contains(q) and not q.buffer(-.05).intersects(open_) and not q.buffer(-.05).intersects(taken): ok = True; break
                if not ok: t += .8; continue
                f = r.choice((2, 2, 3, 3)) if small else r.choice((3, 3, 4, 4, 5)); way = ('S' if side > 0 else 'N') if along else ('W' if side > 0 else 'E')
                houses.append(dict(at=q, floors=f, way=way, bays=m, now=False, inside=r.random() < .4, ruin=r.random())); taken = taken.union(q.buffer(.02)); t += l + (.05 if r.random() < .8 else r.uniform(1.6, 3.2))
    # yards behind the rows: low houses fill them, with room to squeeze between
    free = ground.buffer(-3); blocked = open_.union(taken).buffer(1.15)
    for _ in range(9000):
        way = r.choice('NESW'); m = r.choice((4, 4, 5, 6)); l = m * BAY; w, k = (l, DEEP) if way in 'NS' else (DEEP, l); x, z = r.uniform(3, SIZE - 3 - w), r.uniform(3, SIZE - 3 - k)
        if 150 < x + w / 2 < 210 and z < 134 and not (x > 201 or x + w < 159): continue
        q = box(x, z, x + w, z + k)
        if not free.contains(q) or q.intersects(blocked): continue
        houses.append(dict(at=q, floors=r.choice((1, 2, 2, 3)), way=way, bays=m, now=False, inside=r.random() < .3, ruin=r.random())); blocked = blocked.union(q.buffer(1.6))
    for h in houses:
        if h['now']: continue
        k = [i for i, q in enumerate(KINDS) if q[0] == h['bays']]; low = [i for i in k if KINDS[i][1] <= max(2, h['floors'])] or k[:1]; h['kind'] = r.choice(low); h['floors'] = KINDS[h['kind']][1]; h['inside'] = KINDS[h['kind']][2]; h['id'] = index(h['kind'], h['way'])
        x0, z0, x1, z1 = h['at'].bounds; mx, mz = (x0 + x1) / 2, (z0 + z1) / 2; h['front'] = {'E': (x1, mz), 'W': (x0, mz), 'N': (mx, z1), 'S': (mx, z0)}[h['way']]
    return dict(roads=roads, lanes=lanes, river=RIVER.intersection(ground), places=kept, houses=houses, ground=ground)

def outside(seed=9):
    "houses past the city wall, only to look at"
    r = random.Random(seed); out = []; taken = box(-7, -7, SIZE + 7, SIZE + 7)
    for _ in range(2600):
        way = r.choice('NESW'); k = r.randrange(len(KINDS)); m = KINDS[k][0]; l = m * BAY; w, d = (l, DEEP) if way in 'NS' else (DEEP, l); x, z = r.uniform(-75, SIZE + 75 - w), r.uniform(-75, SIZE + 75 - d); q = box(x, z, x + w, z + d)
        if q.intersects(taken) or q.buffer(3).intersects(RIVER): continue
        taken = taken.union(q.buffer(r.choice((.3, 2, 5)))); x0, z0, x1, z1 = q.bounds
        if q.intersects(box(134, -80, 226, 0)): continue          # where the base stands (base.py)
        out.append((index(k, way), *{'E': (x1, (z0 + z1) / 2), 'W': (x0, (z0 + z1) / 2), 'N': ((x0 + x1) / 2, z1), 'S': ((x0 + x1) / 2, z0)}[way]))
    return out

def export(out, houses_, *solids):
    "city.txt for the game: H house number, middle of its front, plaster; O the same outside the wall; S what stops you; R streets; P landmarks"
    c = plan(); r = random.Random(3); lib = {}; rows = []
    for t in open(houses_):
        w = t.split(); n = [float(v) for v in w[5:]] if len(w) > 5 else []; lib[int(w[0])] = [float(v) for v in w[7:]]
    for h in c['houses']:
        if h['now']: continue
        x, z = h['front']; rows.append('H %d %.2f %.2f %d' % (h['id'], x, z, r.randrange(5)))
        q = lib[h['id']]; rows += ['S %.2f %.2f %.2f %.2f' % (x + q[i], x + q[i + 1], z + q[i + 2], z + q[i + 3]) for i in range(0, len(q), 4)]
    rows += ['O %d %.2f %.2f %d' % (i, x, z, r.randrange(5)) for i, x, z in outside()]
    for f in solids: rows += ['S ' + t.strip() for t in open(f) if t.strip()]
    for _, g in c['roads']: rows.append('R %.2f %.2f %.2f %.2f' % (g.bounds[0], g.bounds[2], g.bounds[1], g.bounds[3]))
    for g in c['lanes']: rows.append('L %.2f %.2f %.2f %.2f' % (g.bounds[0], g.bounds[2], g.bounds[1], g.bounds[3]))
    for n, q, h, k in PLACES: rows.append('P %g %g %g %g %s' % (q[0], q[2], q[1], q[3], n))
    open(out, 'w').write('\n'.join(rows) + '\n'); print({k: sum(t[0] == k for t in rows) for k in 'HOSRLP'})

def bridges(c): return [(n, g.intersection(RIVER.buffer(2))) for n, g in c['roads'] if g.intersects(RIVER) and n != 'West Wall' and n != 'East Wall'] 

def draw(c, out, S=5):
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    import numpy as np
    M = 34; N = (SIZE + 2 * M) * S; r = random.Random(1); X = lambda p: [((x + M) * S, N - (z + M) * S) for x, z in p]
    im = Image.new('RGB', (N, N), '#C9B18A'); d = ImageDraw.Draw(im)
    def fill(g, col, line=None, w=1):
        for q in (g.geoms if hasattr(g, 'geoms') else [g]):
            if q.geom_type == 'Polygon' and not q.is_empty: d.polygon(X(q.exterior.coords), fill=col, outline=line, width=w)
    fill(c['ground'], '#B99F78'); 
    for g in c['lanes']: fill(g, '#CDB88F')
    fill(c['river'].buffer(2.4).intersection(c['ground']), '#8E7552'); fill(c['river'], '#A98E66'); fill(RIVER.buffer(-6).intersection(c['ground']), '#97A08A')
    for _, g in c['roads']: fill(g, '#8F887B')
    for n, g in bridges(c): fill(g, '#B9B2A3', '#6E675A', 3)
    for n, g, h, k in c['places']:
        if k == 'open': fill(g, {'Football field': '#A8A26C', 'Clock Tower Square': '#CBBFA6'}.get(n, '#9C907B'))
    sh = Image.new('L', im.size, 0); e = ImageDraw.Draw(sh); solid = [(h['at'], h['floors'] * 3.2) for h in c['houses']] + [(g, h) for _, g, h, k in c['places'] if h and k != 'compound'] + [(box(177.4, 173.4, 182.6, 178.6), 27)]
    for g, h in solid:
        k = min(h, 30) * .55; hull = unary_union([affinity.translate(g, -k * .75 * q / 8, -k * .66 * q / 8) for q in range(9)]).convex_hull; e.polygon(X(hull.exterior.coords), fill=120)
    im.paste(Image.new('RGB', im.size, '#2B2218'), (0, 0), sh.filter(ImageFilter.GaussianBlur(1.5))); d = ImageDraw.Draw(im)
    tone = ('#D9C6A0', '#CDB48A', '#D8CDB6', '#C6A47A', '#BFB098')
    for h in c['houses']:
        g = h['at']; col = r.choice(tone) if not h['now'] else '#E8B45A'; fill(g, col, '#5B4B36', 2); q = g.buffer(-.7); fill(q, tuple(int(int(col[i:i + 2], 16) * .93) for i in (1, 3, 5)))
        x0, z0, x1, z1 = g.bounds
        for _ in range(2): a, b = r.uniform(x0 + 1.4, x1 - 2.4), r.uniform(z0 + 1.4, z1 - 2.4); fill(box(a, b, a + r.uniform(.8, 1.8), b + r.uniform(.8, 1.6)), r.choice(('#8C8674', '#6F6553', '#A8A08C')), '#4E4434', 1)
    for n, g, h, k in c['places']:
        if h: fill(g, '#C9774F' if k != 'compound' else '#C8C3B2', '#4A2F20', 4); fill(g.buffer(-1.2), '#D98E63' if k != 'compound' else '#B7B8A0')
        if k == 'compound': x0, z0, x1, z1 = g.bounds; fill(box(x0 + 16, z0 + 6, x1 - 12, z1 - 6), '#D98E63', '#4A2F20', 3)
    fill(box(177.4, 173.4, 182.6, 178.6), '#D98E63', '#4A2F20', 4)
    a = np.asarray(im).astype(float); a += np.random.default_rng(2).normal(0, 5, a.shape[:2])[..., None]; im = Image.fromarray(a.clip(0, 255).astype('u1')); d = ImageDraw.Draw(im)
    x = X(NOW.exterior.coords); d.line(x, fill='#F6D24A', width=9)
    F = lambda s, b=True: ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans' + ('-Bold' if b else '') + '.ttf', s)
    def label(t, at, s, anchor='mm', fg='white'): p = X([at])[0]; d.text(p, t, font=F(s), fill=fg, anchor=anchor, stroke_width=5, stroke_fill='#231A10')
    for n, g, h, k in c['places']: x0, z0, x1, z1 = g.bounds; label(n, ((x0 + x1) / 2, (z0 + z1) / 2 if n != 'Clock Tower Square' else z0 + 8), 30)
    label('Dry riverbed', (152, 253), 30, fg='#DDE8D0')
    label("Today's street", (180, -6), 38, fg='#F6D24A'); label('Karsa, about 25 times bigger', (0, SIZE + 20), 62, 'lm'); label('360 by 360 meters. Yellow is what you can walk in now.', (0, SIZE + 7), 32, 'lm')
    p = X([(296, -16), (346, -16)]); d.line(p, fill='white', width=9); label('50 meters', (321, -23), 30)
    im.resize((N * 3 // 4,) * 2, Image.LANCZOS).save(out, quality=90)

if __name__ == '__main__' and sys.argv[1] == 'export': export(*sys.argv[2:])
elif __name__ == '__main__':
    c = plan(); H = c['houses']; print(len(H), 'houses', sum(h.get('inside', False) for h in H), 'to walk into; built', round(sum(h['at'].area for h in H) / SIZE ** 2, 2), 'kinds', len({(h['bays'], h['floors'], h['way']) for h in H}), 'bridges', len(bridges(c)), 'times', round(SIZE ** 2 / NOW.area, 1))
    draw(c, sys.argv[1])
