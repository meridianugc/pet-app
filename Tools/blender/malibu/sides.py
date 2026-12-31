"""The two long sides of every house. Out west the houses stand on corners and round bends, where a side is the first thing
you see of them, so each gets what a real one has: more windows, slats and shutters, a side door with its lamp, downpipes,
vents, meters and a hose. Only materials the house already uses, so it costs no more draw calls."""
from houselib import *
F = 2.6; H = 3.1; GLOSS = "Gloss#35525E"; STEEL = "Metal#C8CBCF"; DARK = "Metal#2A2B2E"

class Side:
    """one side of the house: sg 1 east, -1 west, at x; y runs along it (0 at the street, minus toward the garden), z is up"""
    def __init__(s, b, sg, x, fr=DARK, trim=None): s.b, s.sg, s.x, s.fr, s.trim = b, sg, x, fr, trim
    def at(s, x): return Side(s.b, s.sg, x, s.fr, s.trim)
    def box(s, m, y0, y1, z0, z1, d=.05, d0=-.02): s.b.box(m, s.x + s.sg * d0, s.x + s.sg * d, y0, y1, z0, z1, skip="W" if s.sg > 0 else "E")
    def win(s, y0, y1, z0, z1, nx=2, ny=1, far=True):
        f = .06; s.box(GLOSS, y0 + f, y1 - f, z0 + f, z1 - f, .02)
        for a, c, d, e in ((y0, y1, z0, z0 + f), (y0, y1, z1 - f, z1), (y0, y0 + f, z0 + f, z1 - f), (y1 - f, y1, z0 + f, z1 - f)): s.box(s.fr, a, c, d, e, .055)
        for i in range(1, nx): y = y0 + (y1 - y0) * i / nx; s.box(s.fr, y - .025, y + .025, z0 + f, z1 - f, .045)
        for i in range(1, ny): z = z0 + (z1 - z0) * i / ny; s.box(s.fr, y0 + f, y1 - f, z - .025, z + .025, .045)
        if s.trim:
            w = .11
            for a, c in ((y0 - w, y0), (y1, y1 + w)): s.box(s.trim, a, c, z0, z1, .06)
            s.box(s.trim, y0 - w * 1.4, y1 + w * 1.4, z1, z1 + w * 1.3, .08); s.box(s.trim, y0 - w * 1.4, y1 + w * 1.4, z0 - .08, z0, .12)
        else: s.box(s.fr, y0 - .05, y1 + .05, z0 - .05, z0, .12)
        if far and (y1 - y0) * (z1 - z0) > 1.4: s.b.shell("Plain#3C5A66", *sorted((s.x, s.x + s.sg * .06)), y0, y1, z0, z1)
    def shutters(s, y0, y1, z0, z1, m, w=.42):
        for a in (y0 - w - .1, y1 + .1):
            s.box(m, a, a + w, z0, z1, .06)
            for k in range(1, 6): z = z0 + (z1 - z0) * k / 6; s.box(m, a + .04, a + w - .04, z - .02, z + .02, .085)
    def slats(s, y0, y1, z0, z1, m, step=.2, w=.09, d=.1):
        for i in range(int((y1 - y0) / step) + 1): y = y0 + i * step; s.box(m, y, y + w, z0, z1, d)
        for z in (z0 + .25, z1 - .3): s.box(m, y0, y1, z, z + .07, d * .5)
    def boards(s, y0, y1, z0, z1, m, step=.24, h=.1, d=.09):
        for i in range(int((z1 - z0) / step) + 1): z = z0 + i * step; s.box(m, y0, y1, z, z + h, d)
    def pipe(s, y, z1, m=STEEL):
        s.box(m, y - .05, y + .05, .12, z1, .12, .03); s.box(m, y - .05, y + .05, .04, .16, .26, .03)
        for i in range(1, int(z1 / 1.9) + 1): s.box(m, y - .08, y + .08, i * 1.9, i * 1.9 + .05, .13)
        s.box(m, y - .13, y + .13, z1 - .02, z1 + .22, .18)
    def vent(s, y, z, m, w=.5, h=.4):
        s.box(m, y - w / 2, y + w / 2, z, z + h, .04)
        for i in range(4): s.box(DARK, y - w / 2 + .05, y + w / 2 - .05, z + .05 + i * (h - .1) / 4, z + .08 + i * (h - .1) / 4, .055)
    def lamp(s, y, z): s.box(DARK, y - .08, y + .08, z, z + .38, .1); s.box(LAMP, y - .055, y + .055, z + .05, z + .32, .125)
    def door(s, y, m, w=1.0):
        s.box(m, y - w / 2, y + w / 2, .1, 2.1, .03); s.box(s.fr, y - w / 2 - .09, y - w / 2, .08, 2.19, .07); s.box(s.fr, y + w / 2, y + w / 2 + .09, .08, 2.19, .07); s.box(s.fr, y - w / 2, y + w / 2, 2.1, 2.19, .07)
        s.box(GLOSS, y - w / 2 + .18, y + w / 2 - .18, 1.15, 1.9, .045); s.box("Metal#C9A86A", y + w / 2 - .16, y + w / 2 - .1, 1.0, 1.14, .1); s.box("Plain#D9D3C6", y - w / 2 - .15, y + w / 2 + .15, 0, .1, .3)
    def meters(s, y):
        s.box("Metal#B9BDC2", y - .2, y + .2, 1.05, 1.75, .13); s.box("Plain#F2EFE6", y - .1, y + .1, 1.45, 1.65, .16); s.box("Metal#B9BDC2", y - .035, y + .035, 0, 1.05, .07); s.box("Metal#55595F", y + .35, y + .65, .55, 1.0, .12); s.box("Metal#55595F", y + .47, y + .53, 0, .55, .07)
    def hose(s, y):
        s.box(STEEL, y - .03, y + .03, .55, .8, .1); s.box("Plain#5C8F3F", y - .28, y + .28, .62, .68, .16); s.box("Plain#5C8F3F", y - .28, y + .28, .24, .3, .16); s.box("Plain#5C8F3F", y - .28, y - .22, .3, .62, .16); s.box("Plain#5C8F3F", y + .22, y + .28, .3, .62, .16)
    def vine(s, y0, y1, z0, z1, bloom="#C8327E"):
        n = int((y1 - y0) * (z1 - z0) * 1.1) + 3; r_ = s.b.r
        for i in range(n):
            y, z = r_.uniform(y0, y1), z0 + (z1 - z0) * r_.random() ** 1.4; r = r_.uniform(.26, .46); s.b.blob("Leaf#4F7B3B", (s.x + s.sg * .1, y, z), r * .8, i, 0, .2, .9); s.b.leaves((s.x + s.sg * .14, y, z), r, 20, "Plain" + bloom, .16, .95, .7)
    def ground(s, back, door, flip=0):
        """the lower level: a door to the bins, two high windows, meters, pipes, a hose; back is where its wall ends"""
        L = -back; at = [-(L * k) for k in ((.16, .36, .56, .78) if not flip else (.78, .56, .36, .16))]
        s.win(at[0] - .7, at[0] + .7, 1.25, 1.95, 2, 1, False); s.door(at[1], door); s.lamp(at[1] - .85, 1.6); s.win(at[3] - .7, at[3] + .7, 1.25, 1.95, 2, 1, False) if L > 9 else None; s.meters(at[2] - (0 if L > 9 else .3)); s.hose((at[2] + at[3]) / 2)

def dress(b, name, beach):
    W, ys = dict(bluff=(7.6, -17), seaglass=(8, -16.5), sunset=(8.2, -17), overlook=(8.2, -16), casa=(8.4, -16.5), barn=(7.8, -17), mid=(8.6, -15.5), cottage=(6.9, -15), pacific=(8.8, -17))[name]
    fr = dict(bluff="Plain#F6F4EE", cottage="Plain#FBFAF6", seaglass="Metal#DFE2E4", casa="Wood#4A2E1D", barn="Metal#18191B", mid="Metal#3A2F27", pacific="Metal#4A3F35", overlook="Metal#3B3F44").get(name, DARK)
    trim = dict(bluff="Plain#F8F6F0", cottage="Plain#FBFAF6").get(name); z = F + H
    for sg in (1, -1):
        s = Side(b, sg, sg * W, fr, trim); w = sg > 0
        s.at(sg * (W - (.3 if beach else 0))).ground(-7 if beach else ys + 3.6, b.door, not w)
        if name == "bluff":
            s.win(-3.4, -2.1, F + .8, F + 2.3, 2, 2); s.win(-12.4, -11.1, z + .7, z + 2, 2, 2); s.win(-3.4, -2.1, z + .7, z + 2, 2, 2)
            for y in (-7.45, -6.15): s.win(y - .55, y + .55, z + 2.75, z + 3.95, 2, 2)
            s.vent(-6.8, z + 4.45, trim, .6, .5); s.pipe(-.25, z + 2.1, "Plain#F8F6F0"); s.pipe(-13.3, z + 2.1, "Plain#F8F6F0"); s.box(trim, -13.6, 0, z + 2.24, z + 2.4, .05)
        elif name == "seaglass":
            c = "Wood#B8875A"; s.win(-15.6, -11.2, F + .3, F + 2.5, 3, 1); s.slats(-10.4, -7.4, F + .05, F + 2.75, c); s.win(-6.4, -5.5, F + .15, F + 2.65, 1, 1); s.win(-4.4, -1.2, F + 1.6, F + 2.4, 3, 1)
            u = s.at(8.5 if w else -4.8); u.win(-15.4, -12.2, z + .6, z + 2.75, 2, 1); u.slats(-11.4, -7.4, z + .35, z + 3.05, c); u.win(-6.4, -3.2, z + 1.5, z + 2.5, 3, 1)
            t = s.at(7.5 if w else 2.8); zt = z + H + .32; t.win(-4.7, -2.1, zt + .4, zt + 2.05, 2, 1); s.pipe(-.3, F - .1, "Metal#DFE2E4")
        elif name == "sunset":
            s.win(-10.2, -9.3, F + .1, F + 2.75, 1, 1) if w else None; s.win(-8.4, -2.2, F + 1.95, F + 2.7, 5, 1); s.slats(-8.4, -2.2, F + .1, F + 1.7, "WoodV#9C623A", .3, .14) if w else s.boards(-8.4, -5.6, F + .1, F + 1.6, "WoodV#9C623A")
            if not w: s.win(-4.6, -2.2, F + .3, F + 1.7, 2, 1)
            for y in range(-15, 0, 3):       # the holes the formwork leaves in poured walls
                for q in (.55, 1.75): s.box("Metal#55595F", y - .035, y + .035, F + q, F + q + .07, .004)
            for y in (-11.2, -.4): s.box("Metal#55595F", y - .012, y + .012, .1, z - .05, .004)
            u = s.at(8.8 if w else -1.6); z2 = z + .26
            if w: u.win(-3.6, -.6, z2 + 1.2, z2 + 2.3, 2, 1); u.win(-16.4, -13.2, z2 + .2, z2 + 2.6, 2, 1)
            else: u.win(-4.4, -1.4, z2 + .9, z2 + 2.4, 2, 1); u.win(-15.6, -12.4, z2 + .9, z2 + 2.5, 2, 1)
        elif name == "overlook":
            band = "Stucco#E4DCCB"
            for k, (yb, x) in enumerate(((-8.6, sg * 8.2), (-5.8, sg * 8.2), (-2.2, 8.2 if w else -5.4))):
                u = s.at(x); q = F + k * H
                if k < 2: u.win(yb + .35, yb + 1.55, q + .8, q + 2.3, 1, 1) if not w else None
                if k == 0: u.win(-4.6, -3.7, q + .2, q + 2.5, 1, 1); u.win(-1.7, -.6, q + .8, q + 2.3, 1, 1) if w else None
                if k == 1: u.win(-1.7, -.6, q + .8, q + 2.3, 1, 1) if w else None
                for zz in (q - .36, q + 2.62): u.box(band, yb - .2, 0, zz, zz + .1, .05)
            if not beach: s.vine(*((-8.6, -7.8) if w else (-12.2, -11)), .1, 2.4 if not w else 3.4, "#F2A7C0")
        elif name == "casa":
            sh = "Wood#4A2E1D"; E = ((-12.5, -11.3), (-6.5, -5.3)) if w else ((-5.2, -4),)
            for y0, y1 in E: s.shutters(y0, y1, F + .8, F + 2.3, sh)
            s.win(-2.7, -1.5, F + .8, F + 2.3, 2, 3) if w else s.win(-10.4, -9.2, F + .8, F + 2.3, 2, 3); s.shutters(*((-2.7, -1.5) if w else (-10.4, -9.2)), F + .8, F + 2.3, sh)
            if w:
                for y0, y1 in ((-11.5, -10.3), (-6.5, -5.3)): s.shutters(y0, y1, z + .7, z + 2.2, sh)
                s.win(-2.9, -1.7, z + .7, z + 2.2, 2, 3); s.shutters(-2.9, -1.7, z + .7, z + 2.2, sh); s.win(-15.2, -14.2, z + .7, z + 2.2, 2, 3)
            else: s.win(-14.4, -13.4, F + .8, F + 2.3, 2, 3)
            s.box("Stone#C9B08A", ys, 0, F - .22, F - .06, .07); s.pipe(-8.6, z - .1 if not w else z + 2.8, "Metal#8C5A3C"); s.lamp(-13.2, F + 1.6 if w else 1.5) if not beach else None
            for i in range(3): s.box("Metal#1E1D1C", -8.0 + i * .3, -7.86 + i * .3, z - .5, z - .36, .03)
            s.vine(ys + .3, ys + 1.4, F if beach else .2, F + 2.7); s.vine(-.9, -.2, .1, 2.2)
        elif name == "barn":
            for y0, y1, a, c, n, m in ((-3.4, -2, F + .5, F + 2.2, 1, 1), (-3.4, -2, F + 3.2, F + 4.7, 1, 1), (-15.4, -12.4, F + .5, F + 2.4, 3, 1), (-7.6, -6.2, F + 3.2, F + 4.7, 1, 1) if w else (-10.6, -9.2, F + 3.2, F + 4.7, 1, 1)): s.win(y0, y1, a, c, n, m)
            for y in (-5, -11.7): s.lamp(y, F + 1.9)
            y = -17.0
            while y < 0: s.box("SidingV#2E3134", y, y + .05, F, F + 5.15, .035); y += .62      # battens over the boards' joints
            s.pipe(-.2, F + 5, "Metal#18191B"); s.pipe(-11.95, F + 5, "Metal#18191B"); s.slats(-7.9, -5.6, F + .1, F + 2.3, "Wood#C49A6C") if w else None
        elif name == "mid":
            ox = "Wood#A56A3E"; s.win(-10.2 if w else -9.4, -1.0, F + 2.95, F + 3.7, 6, 1); s.win(-3.4, -1.2, F + .7, F + 2.4, 2, 1)
            s.slats(-9.6 if w else -8.8, -4.6 if w else -5.6, F + .1, F + 2.6, ox, .34, .12)
            for y in (-15.4, -11.6 if w else -10.4, -4.2 if w else -4.9, -.1): s.box(ox, y - .07, y + .07, F, F + 4, .13)
            s.lamp(-3.95, F + 1.5)
        elif name == "cottage":
            zz = F + 2.8; s.win(-2.4, -1.2, F + .7, F + 2.2, 2, 2)
            for y in (-8.4, -6.6): s.win(y - .6, y + .6, zz + .5, zz + 1.9, 2, 2)
            s.win(-12.0, -11.1, zz + .3, zz + 1.1, 2, 1, False); s.win(-3.9, -3.0, zz + .3, zz + 1.1, 2, 1, False); s.vent(-7.5, zz + 2.75, trim, .6, .55); s.box(trim, -15, 0, zz - .1, zz + .06, .05); s.pipe(-.2, zz - .2, "Plain#FBFAF6")
            for y in (-15, -.16): s.box(trim, y, y + .16, 0, zz - .1, .04)
            if not beach:
                for i in range(5): s.box(trim, -11.2 + i * .3, -11.15 + i * .3, .1, 2.2, .1); s.box(trim, -11.3, -9.9, .4 + i * .42, .44 + i * .42, .1)
                s.vine(-11.2, -10, .1, 2.4, "#E0704F")
        else:
            wd = "Wood#A8764A"; s.win(-10.2, -7.2, F + 1.85, F + 2.65, 3, 1) if w else s.win(-9.6, -6.4, F + .7, F + 2.6, 2, 1); s.slats(-10.2, -7.2, F + .1, F + 1.65, wd, .24, .12) if w else None
            s.win(-5.6, -4.7, F + .1, F + 2.8, 1, 1); s.slats(-3.8, -.8, F + .1, F + 2.8, wd, .24, .12); s.box("Stone#C2AF92", ys + 2.6, 0, F - .1, F + .02, .06); s.lamp(-4.25, F + 1.6)
            u = s.at(5.4 if w else -7.8); z2 = z + .34; u.win(-4.4, -2.0, z2 + .5, z2 + 2.4, 2, 1); (u.win(-8.2, -7.0, z2 + .5, z2 + 2.4, 1, 1) if not w else None)
    return b
