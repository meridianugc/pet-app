"""The four motorcycles and the sidecar.
Usage: bikes.py <name|all> <out folder> [blend]   names: sport cruiser chopper motard sidecar
Objects: Body, Fork (turns with the bars), Wheel_F, Wheel_R, HeadLamps, BrakeLights, and the parts you can swap:
Opt_<slot>_<n> (n 0 = stock) for exhaust, bars, seat, body, intake, turbo, brakes, nitro (Shocks is one object, the game colors its springs). Wheel sets are
WF_<n> / WR_<n>. The numbers in GEO are the same ones the game uses (Motorcycle.cs)."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bikelib import *
from mathutils import Vector as V, Matrix, Euler

GEO = {
    #          front hub          back hub           tire widths  steering head     rake
    "sport":   dict(f=(.72, .300), r=(-.69, .318), wf=.120, wr=.195, head=(.42, .92), rake=24),
    "cruiser": dict(f=(.88, .335), r=(-.80, .335), wf=.145, wr=.240, head=(.50, .90), rake=30),
    "chopper": dict(f=(1.12, .355), r=(-.84, .335), wf=.090, wr=.250, head=(.50, 1.00), rake=42),
    "motard":  dict(f=(.76, .300), r=(-.70, .312), wf=.120, wr=.160, head=(.43, .95), rake=26),
}
def rotY(d): return Matrix.Rotation(math.radians(d), 3, 'Y')      # tips the front down
def P3(p, y=0): return V((p[0], y, p[1]))

class Bike:
    def __init__(s, name):
        g = GEO[name]; s.n = name; s.f = P3(g["f"]); s.r = P3(g["r"]); s.wf = g["wf"]; s.wr = g["wr"]; s.H = P3(g["head"]); a = math.radians(g["rake"]); s.rake = g["rake"]
        s.up = V((-math.sin(a), 0, math.cos(a))); s.fwd = V((math.cos(a), 0, math.sin(a)))
    def fork_at(s, h, y=0, out=0):
        """A spot on the fork legs, h meters up them from the front hub."""
        return s.f + s.up * h + V((0, y, 0)) + s.fwd * out
    def turning(s, g): into(g, s.H)
    def front(s, g): into(g, s.f)
    def back(s, g): into(g, s.r)

    def tires(s, rf, rr):
        s.front("Wheel_F"); tire(s.f, s.f.z, rf, s.wf); rod(s.f - V((0, s.wf * .62, 0)), s.f + V((0, s.wf * .62, 0)), .011, "Steel")
        s.back("Wheel_R"); tire(s.r, s.r.z, rr, s.wr); rod(s.r - V((0, s.wr * .6, 0)), s.r + V((0, s.wr * .6, 0)), .013, "Steel")
        s.rf, s.rr = rf, rr
    def wheels(s, i, build):
        s.front("WF_%d" % i); build(s.f, s.rf, s.wf * .82); s.back("WR_%d" % i); build(s.r, s.rr, s.wr * .86)

    def fork(s, top, gap, r=.027, usd=True, slider="Gold", tube_m="Steel", low=.30, cross=(0, .09), clamp_m="CastDark"):
        """Two legs, the clamps they sit in, and the axle feet."""
        s.turning("Fork"); L = (V((s.H.x, 0, top)) - s.f).dot(s.up)
        for y in (gap, -gap):
            if usd:
                rod(s.fork_at(low, y), s.fork_at(L, y), r, slider, 20); rod(s.fork_at(.03, y), s.fork_at(low, y), r * .74, "Steel", 18); disc(s.fork_at(low, y), s.up, r * 1.12, .02, "Accent")
            else:
                rod(s.fork_at(-.02, y), s.fork_at(low, y), r, slider, 20, r * 1.04); rod(s.fork_at(low, y), s.fork_at(L, y), r * .76, "Chrome", 18); disc(s.fork_at(low, y), s.up, r * 1.15, .03, "Accent")
            box(s.fork_at(.0, y * .99, .0), (.07, .034, .085), "CastDark" if usd else slider, .012, rotY(-s.rake), 3); bolt(s.fork_at(0, y + math.copysign(.018, y)), (0, math.copysign(1, y), 0), .014, .008)
            disc(s.fork_at(L + .004, y), s.up, r * .82, .012, "Accent"); bolt(s.fork_at(L + .008, y), s.up, .011, .006)
        h = (s.H - s.f).dot(s.up)
        for c in cross:
            p = s.f + s.up * (h + c)
            for y in (gap, -gap): disc(p + V((0, y, 0)), s.up, r * 1.45, .034, clamp_m, 24)
            q = s.H + s.up * c; box((p + q) / 2, (.075, gap * 2, .026), clamp_m, .010, rotY(-s.rake), 3); disc(q, s.up, .026, .034, clamp_m)
        bolt(s.H + s.up * (max(cross) + .016), s.up, .016, .012, "Chrome")

def turbo(p, out=(0, 0, 1), scale=1.0, side=1, feed=None, to=None):
    """A snail you can't miss: two housings, a center, wastegate, the pipe in and the pipe out."""
    p = V(p); k = scale; ax = V((0, side, 0))
    disc(p, ax, .034 * k, .05 * k, "CastDark"); q = p + ax * .045 * k; h = p - ax * .045 * k
    tube([q + V((math.cos(a) * .046 * k, 0, math.sin(a) * .046 * k)) for a in [i * math.pi / 9 for i in range(-4, 13)]], [.012 * k, .026 * k], "Cast", 14, 2)
    disc(q, ax, .05 * k, .035 * k, "Cast"); spin(q + ax * .01 * k, ax, [(0, .034 * k), (.045 * k, .034 * k), (.055 * k, .039 * k), (.055 * k, .032 * k), (.018 * k, .028 * k)], "Cast", 28); disc(q + ax * .032 * k, ax, .031 * k, .002, "HeadBezel")
    for i in range(9): a = i * 2 * math.pi / 9; rod(q + ax * .036 * k, q + ax * .034 * k + V((math.cos(a), 0, math.sin(a))) * .029 * k, .0028 * k, "Chrome", 6)
    ball(q + ax * .04 * k, .009 * k, "Chrome")
    tube([h + V((math.cos(a) * .042 * k, 0, math.sin(a) * .042 * k)) for a in [i * math.pi / 9 for i in range(4, 21)]], [.012 * k, .024 * k], "Copper", 14, 2); disc(h, ax, .045 * k, .034 * k, "Copper")
    if feed: tube(feed + [h + V((-.04 * k, 0, -.02 * k))], .02 * k, "Copper", 14)
    if to: tube([q + V((.05 * k, 0, .03 * k))] + to, .021 * k, "Titanium", 16)
    disc(p + V((.02, 0, .075 * k)), V((1, 0, 0)), .022 * k, .035 * k, "Gold"); rod(p + V((.0, 0, .075 * k)), p + V((-.02, 0, .03 * k)), .004, "Steel")

def bottle(a, b, r=.04):
    """The blue nitrous bottle, strapped on."""
    a, b = V(a), V(b); d = (b - a).normalized(); L = (b - a).length
    spin(a, d, [(0, r * .5), (.006, r * .85), (.02, r), (L * .78, r), (L * .88, r * .75), (L * .94, r * .4), (L, r * .36)], "Blue", 28); rod(b, b + d * .03, .010, "Gold", 12); disc(b + d * .018 + V((0, .02, 0)), (0, 1, 0), .012, .014, "Gold")
    for t in (.22, .62): spin(a + d * (L * t), d, [(-.011, r + .002), (.011, r + .002)], "Chrome", 28)
    spin(a + d * (L * .42), d, [(-.03, r + .001), (.03, r + .001)], "Stripe", 28)

def light(c, r, m="HeadLens", d=(1, 0, 0), depth=.05, ring="Chrome", body="HeadHousing"):
    c = V(c); d = V(d).normalized(); spin(c, d, [(-depth, r * .35), (-depth * .7, r * .75), (-depth * .2, r), (0, r * 1.04), (.006, r * 1.04)], body, 32); spin(c, d, [(.0, r * 1.06), (.012, r * 1.06), (.014, r * .98), (.0, r * .96)], ring, 36, closed=True)
def lens(c, r, m, d=(1, 0, 0), dome=.25):
    c = V(c); d = V(d).normalized(); spin(c, d, [(r * dome * math.cos(t), r * math.sin(t)) for t in [math.pi / 2 * (1 - i / 6) for i in range(7)]], m, 28, smooth=80)
def blinker(p, side, d=1):
    p = V(p); rod(p, p + V((0, side * .05, 0)), .006, "Accent", 10); q = p + V((0, side * .062, 0)); ball(q, .02, "Accent", 14, (1.5, .8, .7)); ball(q + V((d * .008, 0, 0)), .0185, "Indicator", 14, (1.5, .8, .7))
def mirror(root, tip, side, r=.055, m="Trim", w=1.5):
    root, tip = V(root), V(tip); tube([root, root + V((0, side * .02, (tip.z - root.z) * .6)), tip], .0055, m, 10); ball(tip + V((.008, 0, 0)), r, m, 20, (.28, w, .8)); disc(tip - V((.008, 0, 0)), (1, 0, 0), r * .75, .004, "Chrome", 28)
def lever(g, side, m="Accent"):
    """Clutch or brake lever in front of a grip, its clamp, and a bar-end."""
    g = V(g); tube([g + V((.03, -side * .075, -.005)), g + V((.062, -side * .05, -.008)), g + V((.068, side * .02, -.016)), g + V((.052, side * .085, -.02))], [.0065, .0055, .005, .0065], m, 10); box(g + V((.02, -side * .082, 0)), (.05, .026, .032), m, .006)
def grip(g, side, d=(0, 1, 0), L=.125, m="Trim", ribs=6):
    g = V(g); d = V(d).normalized() * side; spin(g - d * L / 2, d, [(0, .019), (.006, .0195)] + [(.008 + (L - .016) * i / (ribs * 2), .0165 + (.0022 if i % 2 else 0)) for i in range(ribs * 2 + 1)] + [(L - .004, .0195), (L, .018)], m, 18, smooth=25); disc(g + d * (L / 2 + .012), d, .0155, .022, "Steel", 18)
def reservoir(p, m="Accent"): p = V(p); disc(p, (0, 0, 1), .019, .034, m, 18); disc(p + V((0, 0, .019)), (0, 0, 1), .0205, .006, "Trim", 18)
def peg(p, side, m="Cast", L=.085): p = V(p); rod(p, p + V((0, side * L, 0)), .0115, m, 12); [disc(p + V((0, side * (.02 + i * .012), 0)), (0, 1, 0), .0135, .005, "Trim", 12, .001) for i in range(5)]; ball(p + V((0, side * L, 0)), .012, m, 10)
def plate_tag(c, tilt=20):
    c = V(c); box(c, (.004, .178, .102), "Stripe", .004, rotY(tilt)); box(c - V((.0025, 0, 0)), (.004, .15, .05), "Accent", .001, rotY(tilt))
def kickstand(p, m="CastDark"): p = V(p); tube([p, p + V((-.16, .05, -.05)), p + V((-.24, .055, -.035))], [.013, .010], m, 10); disc(p, (0, 1, 0), .02, .03, m)

def vtwin(c, ang=22.5, bore=.062, H=.27, fins=11, m="Cast", cover="Chrome", big=1.0, air=True):
    """An air-cooled V-twin: finned cylinders, rocker boxes, pushrods, crankcase, cam cover, primary."""
    c = V(c)
    # Crankcase and gearbox.
    plate([(c.x - .13, c.z - .05, .05), (c.x - .13, c.z - .13, .05), (c.x + .13, c.z - .14, .06), (c.x + .15, c.z - .02, .06), (c.x + .08, c.z + .07, .04), (c.x - .08, c.z + .07, .04)], -.085, .085, m, .03, .012)
    plate([(c.x - .36, c.z + .03, .04), (c.x - .36, c.z - .11, .04), (c.x - .12, c.z - .12, .02), (c.x - .12, c.z + .05, .03)], -.08, .08, m, .03, .012)
    # Right: the cam cover, round with ribs. Left: the primary, a long oval.
    disc(c + V((.02, -.095, -.03)), (0, 1, 0), .088, .03, cover, 44, .010); disc(c + V((.02, -.113, -.03)), (0, 1, 0), .062, .012, "Accent", 40, .004); disc(c + V((.02, -.121, -.03)), (0, 1, 0), .05, .006, cover, 40, .003)
    for i in range(6): a = i * math.pi / 3 + .3; bolt(c + V((.02 + .074 * math.cos(a), -.11, -.03 + .074 * math.sin(a))), (0, -1, 0), .007, .005)
    plate([(c.x - .34, c.z + .02, .075), (c.x - .34, c.z - .13, .075), (c.x + .13, c.z - .14, .085), (c.x + .13, c.z + .05, .085)], .085, .135, cover, .07, .014, n=9)
    disc(c + V((-.25, .138, -.05)), (0, 1, 0), .052, .010, "Accent", 36); disc(c + V((.045, .138, -.045)), (0, 1, 0), .06, .010, "Accent", 36)
    for i in range(5): bolt(c + V((-.25 + .044 * math.cos(i * 1.2566), .143, -.05 + .044 * math.sin(i * 1.2566))), (0, 1, 0), .006, .004)
    tops = []
    for s in (1, -1):
        a = math.radians(ang * s); d = V((math.sin(a), 0, math.cos(a))); R = rotY(ang * s); b = c + d * .06
        spin(b, d, [(0, bore * .82), (H * .62, bore * .82)], "CastDark", 28)
        for i in range(fins):
            t = .012 + (H * .60) * i / (fins - 1); w = 1.0 + .10 * math.sin(math.pi * i / (fins - 1))
            box(b + d * t, (.128 * big * w, .150 * big * w, .0065), "CastDark" if i % 2 and False else "Accent", .0028, R, 1); box(b + d * t, (.1295 * big * w, .1515 * big * w, .0022), "Steel", .001, R, 1)
        h = b + d * (H * .66)
        for i in range(4): box(h + d * (.012 * i), (.135 * big, .158 * big, .007), m, .003, R, 1)
        box(h + d * .022, (.10, .12, .05), m, .01, R)
        for k, (w, l, z) in enumerate(((.120, .150, .062), (.112, .142, .080), (.095, .125, .094))): box(h + d * z, (w * big, l * big, .02), cover, .008, R, 3)
        for x, y in ((.045, .06), (-.045, .06), (.045, -.06), (-.045, -.06)): bolt(h + d * .1 + R @ V((x * .85, y * .85, 0)), d, .0075, .006, "Steel")
        tops.append((h, d, R))
        # Pushrod tubes, both on the right.
        for q in (.018, -.018): rod(c + V((.03 * s + q, -.098, .035)), h + R @ V((q * 1.2, -.092, .03)), .0085, "Chrome", 14); disc(c + V((.03 * s + q, -.098, .04)), (h - c), .012, .012, "Steel", 14)
        # Spark plug and lead.
        pl = h + R @ V((0, .088, .01)); rod(pl - V((0, .02, 0)), pl + V((0, .02, 0)), .008, "Stripe", 10); tube([pl + V((0, .02, 0)), pl + V((0, .045, .05)), h + d * .16 + V((0, .03, .02))], .0042, "Trim", 8)
    return tops

def inline4(c, w=.44, tilt=30):
    """The top of a sport four: slanted block, head, cam cover, clutch and stator covers, radiator."""
    c = V(c); R = rotY(tilt)
    plate([(c.x - .24, c.z - .10, .05), (c.x + .12, c.z - .13, .06), (c.x + .15, c.z + .02, .04), (c.x - .02, c.z + .10, .03), (c.x - .26, c.z + .08, .05)], -.15, .15, "CastDark", .04, .014)
    box(c + V((.10, 0, .13)), (.17, w * .86, .16), "CastDark", .012, R); box(c + V((.155, 0, .23)), (.18, w * .88, .06), "Accent", .016, R, 3)
    for i in range(5): box(c + V((.10, 0, .07)) + R @ V((0, 0, .022 * i)), (.178, w * .87, .006), "Cast", .002, R, 1)
    for i in range(4): disc(c + V((.165, (i - 1.5) * w * .21, .262)), R @ V((0, 0, 1)), .015, .02, "Gold", 14)
    disc(c + V((-.02, -.165, -.02)), (0, 1, 0), .085, .05, "Accent", 40, .012); disc(c + V((-.02, -.193, -.02)), (0, 1, 0), .058, .01, "Cast", 36); disc(c + V((.08, .165, -.03)), (0, 1, 0), .07, .05, "Accent", 40, .012); disc(c + V((.08, .192, -.03)), (0, 1, 0), .045, .008, "Cast", 32)
    for i in range(6): a = i * math.pi / 3; bolt(c + V((-.02 + .072 * math.cos(a), -.19, -.02 + .072 * math.sin(a))), (0, -1, 0), .006, .004); bolt(c + V((.08 + .058 * math.cos(a), .19, -.03 + .058 * math.sin(a))), (0, 1, 0), .006, .004)

def radiator(c, w, h, tilt=-18, n=16):
    c = V(c); R = rotY(tilt); box(c, (.028, w, h), "HeadBezel", .004, R)
    for i in range(n): box(c + R @ V((.012, 0, -h / 2 + h * (i + .5) / n)), (.010, w * .96, h / n * .34), "Cast", .001, R, 1)
    for s in (1, -1): box(c + V((0, s * (w / 2 + .012), 0)), (.036, .026, h * 1.02), "Cast", .008, R)

def gauge_round(p, d, r=.045, ring="Chrome"):
    p = V(p); d = V(d).normalized(); spin(p, d, [(-.045, r * .5), (-.03, r * .92), (0, r), (.006, r)], ring, 32); disc(p + d * .004, d, r * .88, .006, "HeadBezel", 32); disc(p + d * .008, d, r * .5, .002, "Gauge", 28, .0004)
    q = d.to_track_quat('Z', 'Y').to_matrix()
    for i in range(11): a = math.radians(-120 + 24 * i); rod(p + d * .0085 + q @ V((r * .62 * math.sin(a), r * .62 * math.cos(a), 0)), p + d * .0085 + q @ V((r * .8 * math.sin(a), r * .8 * math.cos(a), 0)), .0012, "Stripe", 5)
    rod(p + d * .01, p + d * .01 + q @ V((r * .5, r * .5, 0)), .0014, "Indicator", 5)

# =============================================================== the sport bike
def sport():
    b = Bike("sport"); f, r, H = b.f, b.r, b.H; b.tires(.222, .222)
    b.wheels(0, lambda c, rr, w: (rim_ring(c, rr, w), cast_wheel(c, rr, w, "Rim", 5, .16, taper=(.036, .022))))
    b.wheels(1, lambda c, rr, w: (rim_ring(c, rr, w, "Rim#C9A24A"), cast_wheel(c, rr, w, "Rim#C9A24A", 5, 0, taper=(.062, .030)), cast_wheel(c, rr, w, "Rim#C9A24A", 5, .30, r0=.11, taper=(.026, .018), thick=.02)))
    b.wheels(2, lambda c, rr, w: (rim_ring(c, rr, w, "Carbon"), cast_wheel(c, rr, w, "Carbon", 7, 0, lean=.22, taper=(.05, .026)), disc(c, (0, 1, 0), .05, w * .7, "Rim#B3121B", 24)))
    b.wheels(3, lambda c, rr, w: (rim_ring(c, rr, w, "Chrome"), cast_wheel(c, rr, w, "Chrome", 10, 0, lean=.10, taper=(.028, .018), thick=.02)))
    b.fork(.99, .105, .0265, True, "Gold", low=.27, cross=(-.02, .11), clamp_m="CastDark")
    # Fork: front fender hugging the wheel, brake hoses.
    fender((f.x, f.z), .318, 42, 150, .130, "Paint", .045, tip=[.3, .9, 1, .85])
    for s in (1, -1): shell([[(f.x + .02, s * .075, f.z + .30), (f.x - .06, s * .082, f.z + .27), (f.x - .15, s * .078, f.z + .20)], [(f.x + .0, s * .092, f.z + .16), (f.x - .05, s * .094, f.z + .15), (f.x - .08, s * .09, f.z + .13)]], "Paint", .004)
    for s in (1, -1): tube([b.fork_at(.09, s * .10, -.06), b.fork_at(.3, s * .13, -.05), b.fork_at(.6, s * .10, .02)], .0045, "Trim", 8)
    # Brakes: two big discs up front.
    for i, (m, col, pet) in enumerate((("Disc", "Caliper", False), ("Disc", "Caliper#C4171C", True))):
        b.front("DF_%d" % i)
        for s in (1, -1): brake_disc(f, s * .072, .16, m, pet, "Accent" if i == 0 else "Gold")
        b.back("DR_%d" % i); brake_disc(r, -.115, .11, m, pet, holes=16)
        b.turning("Opt_brakes_%d" % i)
        for s in (1, -1): caliper(f, .16, s * .072, 152, col, .13 if i else .115)
        into("Opt_brakes_%d" % i + "b"); caliper(r, .11, -.115, 150, col, .08, .03, .04)
    # Bars: clip-ons, or a high superbike bar.
    for i in (0, 1):
        b.turning("Opt_bars_%d" % i)
        for s in (1, -1):
            if i == 0:
                p = b.fork_at((V((0, 0, .965)) - f).dot(b.up) + .30 * 0, 0); c = b.fork_at(.735, s * .105); g = V((.375, s * .325, .945)); disc(c, b.up, .036, .03, "CastDark"); rod(c + V((0, s * .02, 0)), g + (g - c).normalized() * .06, .0115, "CastDark", 14); dd = (g - c).normalized()
            else:
                g = V((.33, s * .37, 1.10)); tube([V((.40, 0, 1.03)), V((.40, s * .08, 1.035)), V((.375, s * .2, 1.09)), g + V((0, -s * .05, 0)), g + V((0, s * .06, 0))], .0135, "Gold", 14); dd = V((0, s, 0)); box((.40, s * .04, 1.02), (.04, .03, .05), "CastDark", .006)
            grip(g, s, dd * s); lever(g, s); box(g + V((.012, -s * .10, .012)), (.05, .035, .04), "Trim", .008)
            if s < 0: reservoir(g + V((.045, .12, .03)))
    b.turning("Fork"); 
    into("Body")
    # Twin-spar frame, swingarm, linkage shock.
    for s in (1, -1):
        shell([[(.40, s * .05, .90), (.18, s * .135, .82), (-.08, s * .165, .70), (-.23, s * .15, .54), (-.26, s * .13, .38)], [(.40, s * .055, .80), (.20, s * .14, .70), (.00, s * .168, .585), (-.13, s * .155, .47), (-.17, s * .135, .36)]], "CastDark", .02)
        tube([(-.20, s * .115, .40), (-.36, s * .12, .395), (-.52, s * .125, .36), (r.x, s * .125, r.z)], [.036, .038, .030, .024], "CastDark" if False else "Cast", 14, flat=1.3); box((r.x, s * .127, r.z), (.10, .02, .06), "Cast", .008); bolt((r.x, s * .137, r.z), (0, s, 0), .017, .010)
        tube([(-.24, s * .11, .60), (-.48, s * .10, .77), (-.72, s * .06, .87)], .013, "CastDark", 10)
    inline4((.02, 0, .47)); radiator((.44, 0, .60), .34, .26); radiator((.38, 0, .39), .28, .10, -10, 8)
    for i in range(4): tube([(.20, (i - 1.5) * .09, .60), (.33, (i - 1.5) * .088, .50), (.33, (i - 1.5) * .07, .32), (.20, (i - 1.5) * .045, .20), (.03, (i - 1.5) * .03 - .02, .175)], .0185, "Titanium", 14)
    box((-.05, -.02, .185), (.24, .20, .085), "Titanium", .03, None, 3)
    sprocket(r, .108, .118, teeth=43); sprocket((-.16, 0, .43), .04, .118, "Steel", 16); chain((-.16, 0, .43), .042, (r.x, 0, r.z), .110, .118, "Gold")
    # Tank: broad shoulders, cut in at the knees. Under it the seat rail.
    loft([(.335, .885, .06, .05, .05), (.27, .93, .135, .075, .07, 2.8, 2.4), (.16, .945, .165, .088, .08, 2.8, 2.6), (.04, .93, .150, .085, .08, 2.6, 2.6), (-.06, .905, .105, .062, .07), (-.13, .875, .07, .028, .05)], "Paint", 32)
    disc((.15, 0, 1.035), (0, 0, 1), .032, .012, "Accent", 28); disc((.15, 0, 1.042), (0, 0, 1), .022, .006, "Steel", 24)
    for s in (1, -1): plate([(.20, .90), (-.04, .885), (-.02, .86), (.18, .855)], s * .158, s * .166, "Trim", .02, .002)
    # Nose, screen, twin lamps, ram-air mouth.
    N = lambda s: [[(.90, s * .02, .84), (.86, s * .09, .885), (.78, s * .15, .93), (.64, s * .19, .97), (.50, s * .20, .965)], [(.92, s * .02, .77), (.87, s * .11, .79), (.78, s * .185, .81), (.64, s * .225, .83), (.47, s * .235, .83)], [(.88, s * .02, .70), (.83, s * .10, .69), (.74, s * .19, .685), (.60, s * .235, .70), (.45, s * .245, .72)]]
    for s in (1, -1):
        nose = shell(N(s), "Paint", .005)
        side = shell([[(.70, s * .20, .70), (.58, s * .238, .71), (.45, s * .247, .73), (.33, s * .235, .755)], [(.63, s * .222, .60), (.50, s * .262, .59), (.36, s * .268, .60), (.27, s * .240, .625)], [(.57, s * .205, .48), (.43, s * .258, .46), (.28, s * .262, .46), (.16, s * .235, .47)], [(.51, s * .175, .37), (.34, s * .232, .335), (.12, s * .228, .32), (-.02, s * .205, .335)], [(.45, s * .125, .27), (.24, s * .17, .22), (.02, s * .172, .205), (-.18, s * .16, .225)]], "Paint", .005)
        # The big side opening shows the engine; a blade of black runs under it, white over it.
        decal(side, [[(.52, .44), (.30, .395), (.0, .345)], [(.47, .30), (.25, .22), (-.17, .235)]], s, "Accent", .0035, nx=26, nz=8); decal([side, nose], [[(.80, .80), (.62, .775), (.40, .725)], [(.78, .765), (.60, .735), (.38, .70)]], s, "Stripe"); decal(side, [[(.60, .665), (.46, .655), (.31, .665)], [(.585, .635), (.45, .62), (.30, .64)]], s, "Stripe")
        for q in range(4): decal(side, [[(.52 - q * .012, .575 - q * .035), (.35 - q * .02, .572 - q * .035)], [(.515 - q * .012, .555 - q * .035), (.345 - q * .02, .552 - q * .035)]], s, "HeadBezel", .0025)
        shell([[(.45, s * .125, .27), (.24, s * .17, .22), (.02, s * .172, .205), (-.18, s * .16, .225)], [(.41, s * .02, .20), (.22, s * .02, .15), (.0, s * .02, .15), (-.18, s * .02, .17)]], "Accent", .005)
        shell([[(.905, s * .035, .80), (.855, s * .115, .838), (.79, s * .165, .86)], [(.905, s * .035, .765), (.857, s * .118, .783), (.795, s * .172, .80)]], "HeadBezel", .012)
        tube([(.60, s * .19, .97), (.61, s * .24, 1.02), (.60, s * .30, 1.04)], .008, "Trim", 10); ball((.605, s * .33, 1.045), .05, "Paint", 20, (.4, 1.35, .62)); disc((.588, s * .33, 1.045), (1, 0, 0), .036, .004, "Chrome", 24)
        blinker((.70, s * .205, .78), s)
    box((.895, 0, .735), (.03, .09, .05), "HeadBezel", .012)
    box((.56, 0, .985), (.02, .16, .085), "HeadBezel", .008, rotY(-25)); box((.549, 0, .987), (.004, .14, .066), "Gauge", .002, rotY(-25))
    into("HeadLamps")
    for s in (1, -1): shell([[(.912, s * .045, .793), (.868, s * .11, .822), (.812, s * .155, .845)], [(.912, s * .045, .772), (.869, s * .113, .79), (.815, s * .162, .81)]], "HeadLens", .006)
    # Screen: short, or a tall double bubble with winglets.
    for i in (0, 1):
        into("Opt_body_%d" % i); z = .10 * i
        shell([[(.60, -.185, .975), (.66, -.12, .985), (.70, 0, .985), (.66, .12, .985), (.60, .185, .975)], [(.54, -.165, 1.04 + z * .6), (.60, -.10, 1.075 + z * .8), (.62, 0, 1.085 + z), (.60, .10, 1.075 + z * .8), (.54, .165, 1.04 + z * .6)], [(.50, -.13, 1.075 + z), (.54, -.08, 1.115 + z * 1.2), (.55, 0, 1.125 + z * 1.3), (.54, .08, 1.115 + z * 1.2), (.50, .13, 1.075 + z)]], "Glass", .004)
        if i:
            for s in (1, -1):
                for k in (0, 1): shell([[(.80 - k * .05, s * (.18 + k * .03), .745 - k * .075), (.76 - k * .05, s * (.27 + k * .02), .735 - k * .075), (.74 - k * .05, s * (.33 + k * .01), .76 - k * .075)], [(.68 - k * .05, s * (.215 + k * .02), .765 - k * .075), (.66 - k * .05, s * (.28 + k * .02), .755 - k * .075), (.65 - k * .05, s * (.335 + k * .01), .785 - k * .075)]], "Carbon", .007)
                plate([(.76, .775), (.60, .80), (.58, .67), (.72, .66)], s * .335, s * .341, "Carbon", .015, .002)
    # Seat and tail.
    for i in (0, 1, 2):
        into("Opt_seat_%d" % i)
        loft([(-.08, .86, .075, .03, .04), (-.18, .865, .125, .022, .04, 3, 2), (-.30, .865, .145, .028, .04, 3, 2), (-.40, .885, .12, .035, .04, 3, 2)], "Leather" if i < 2 else "Accent", 24)
        if i == 0: loft([(-.42, .935, .09, .03, .04), (-.52, .955, .10, .03, .05, 3, 2), (-.66, .975, .075, .022, .04, 3, 2)], "Leather", 24)
        else: loft([(-.40, .92, .06, .02, .03), (-.46, .945, .115, .06, .05), (-.60, .965, .10, .062, .05), (-.80, .985, .04, .022, .03)], "Paint" if i == 1 else "Carbon", 26)
        if i == 2: plate([(-.62, 1.05), (-.84, 1.10), (-.83, 1.085), (-.63, 1.035)], -.16, .16, "Carbon", .004, .002); [plate([(-.62, 1.06), (-.86, 1.12), (-.84, 1.03), (-.66, 1.0)], s * .16, s * .166, "Carbon", .015, .001) for s in (1, -1)]
    into("Body")
    for s in (1, -1): shell([[(-.10, s * .12, .85), (-.30, s * .135, .87), (-.52, s * .11, .93), (-.82, s * .03, 1.0)], [(-.14, s * .13, .77), (-.32, s * .135, .79), (-.54, s * .10, .85), (-.80, s * .03, .955)]], "Paint", .005); blinker((-.70, s * .05, .87), s, -1)
    shell([[(-.32, -.12, .78), (-.32, .12, .78)], [(-.55, -.095, .84), (-.55, .095, .84)], [(-.80, -.03, .945), (-.80, .03, .945)]], "Accent", .005)
    tube([(-.66, 0, .89), (-.80, 0, .80), (-.86, 0, .68)], [.02, .014], "Trim", 12, flat=.5); plate_tag((-.875, 0, .66), -18)
    fender((r.x, r.z), .338, 98, 150, .19, "Carbon", .05)
    into("BrakeLights"); shell([[(-.815, -.035, .995), (-.83, 0, .998), (-.815, .035, .995)], [(-.81, -.032, .965), (-.825, 0, .963), (-.81, .032, .965)]], "TailLens", .01)
    # Pegs and rear-sets.
    into("Body")
    for s in (1, -1): plate([(-.20, .50), (-.27, .44), (-.36, .40), (-.33, .47), (-.24, .56)], s * .165, s * .175, "CastDark", .015, .003); peg((-.31, s * .175, .425), s); tube([(-.30, s * .19, .40), (-.22, s * .20, .385), (-.17, s * .205, .39)], .006, "Cast", 8); rod((-.165, s * .185, .39), (-.165, s * .225, .39), .009, "Trim")
    kickstand((-.05, .17, .22))
    for m, sp in (("CastDark", "Spring"),): into("Shocks"); shock((-.27, .0, .40), (-.22, .0, .70), .032, sp, m); disc((-.24, .06, .60), (.1, 0, 1), .02, .08, m)
    # Exhausts.
    into("Opt_exhaust_0"); tube([(-.14, -.06, .19), (-.24, -.13, .21), (-.32, -.17, .25)], .024, "Titanium", 14); loft([(-.26, .265, .045, .055, .05, 3, 3), (-.36, .29, .058, .065, .06, 3, 3), (-.47, .315, .05, .05, .055, 3, 3)], "Accent", 24, y=-.18); hollow((-.485, -.18, .322), (-1, 0, .2), .025, "Steel")
    into("Opt_exhaust_1"); tube([(-.14, -.06, .19), (-.26, -.15, .23), (-.36, -.185, .33)], .025, "Titanium", 14); d = V((-.84, -.08, .53)); p = V((-.37, -.187, .345)); spin(p, d, [(0, .028), (.02, .048), (.05, .054), (.27, .054), (.30, .05)], "Carbon", 30); spin(p, d, [(.27, .0555), (.30, .052), (.315, .036)], "Titanium", 30); hollow(p + d.normalized() * .33, d, .034, "Titanium"); spin(p, d, [(.12, .0555), (.135, .0555)], "Steel", 30)
    into("Opt_exhaust_2")
    for s in (1, -1): tube([(-.14, -.04, .19), (-.24, s * .09, .30), (-.36, s * .115, .60), (-.50, s * .075, .80)], .021, "Titanium", 14); d = V((-.95, 0, .30)); p = V((-.50, s * .075, .80)); spin(p, d, [(0, .022), (.03, .040), (.27, .044), (.30, .04)], "Titanium", 28); hollow(p + d.normalized() * .325, d, .03, "Titanium")
    into("Opt_exhaust_3"); tube([(-.14, -.06, .19), (-.25, -.15, .22), (-.33, -.20, .30)], .026, "Copper", 14); d = V((-.94, -.05, .33)); p = V((-.33, -.20, .30)); spin(p, d, [(0, .027), (.10, .034), (.34, .058), (.40, .062)], "Titanium", 30); hollow(p + d.normalized() * .405, d, .061, "Titanium", L=.08)
    # Intake: hidden airbox, or bare velocity stacks poking out by the frame.
    into("Opt_intake_0"); box((.12, 0, .80), (.22, .22, .10), "Accent", .02)
    into("Opt_intake_1"); box((.12, 0, .80), (.22, .22, .10), "Accent", .02)
    for s in (1, -1): tube([(.72, s * .12, .73), (.55, s * .18, .77), (.30, s * .17, .79), (.16, s * .12, .80)], [.036, .03], "Carbon", 16, flat=1.2); hollow((.76, s * .11, .725), (1, s * -.15, -.1), .042, "Gold")
    into("Opt_turbo_1"); turbo((.29, .20, .33), scale=1.25, side=1, feed=[V((.30, .05, .22)), V((.30, .10, .25))], to=[V((.40, .27, .42)), V((.36, .285, .60)), V((.22, .20, .76))])
    into("Opt_nitro_1"); bottle((-.02, -.235, .30), (.30, -.262, .335), .043); tube([(.33, -.265, .34), (.36, -.27, .5), (.25, -.24, .72)], .005, "Steel", 8)

# =============================================================== shared by the cruiser and the chopper
def tins(b, st, m="Paint", stripe=True):
    loft(st, m, 34)
def spool_brakes(b, yf, rf=.15, front2=False):
    for i, (col, pet) in enumerate((("Caliper#B9BBBE", False), ("Caliper#C4171C", True))):
        b.front("DF_%d" % i); ys = (yf, -yf) if front2 or i else (yf,)
        for y in ys: brake_disc(b.f, y, rf, "Disc", pet, "Chrome", holes=24)
        b.back("DR_%d" % i); brake_disc(b.r, -b.wr * .5 - .018, .14, "Disc", pet, "Chrome", holes=20)
        b.turning("Opt_brakes_%d" % i)
        for y in ys: caliper(b.f, rf, y, 140, col, .12 if i else .10)
        into("Opt_brakes_%db" % i); caliper(b.r, .14, -b.wr * .5 - .018, 130, col, .10)

def cruiser():
    b = Bike("cruiser"); f, r, H = b.f, b.r, b.H; b.tires(.232, .226)
    solid = lambda c, rr, w, m: (rim_ring(c, rr, w, m), [spin(c, (0, s, 0), [(w * .10, .04), (w * .36, .05), (w * .40, .09), (w * .30, rr * .75), (w * .34, rr - .02), (w * .30, rr - .02), (w * .26, rr * .72), (w * .06, .04)], m, 48, closed=True) for s in (1, -1)], [disc(c + V((math.cos(a) * rr * .62, 0, math.sin(a) * rr * .62)), (0, 1, 0), .012, w * .70, "Steel", 14) for a in [i * math.pi / 5 for i in range(10)]])
    b.wheels(0, lambda c, rr, w: solid(c, rr, w, "Rim#C7CAD0")); b.wheels(1, lambda c, rr, w: (rim_ring(c, rr, w, "Chrome"), wire_wheel(c, rr, w, 60)))
    b.wheels(2, lambda c, rr, w: (rim_ring(c, rr, w, "Rim"), cast_wheel(c, rr, w, "Rim", 9, 0, taper=(.03, .022)))); b.wheels(3, lambda c, rr, w: (rim_ring(c, rr, w, "Chrome"), cast_wheel(c, rr, w, "Rim", 5, .22, taper=(.04, .03)), cast_wheel(c, rr, w * 1.02, "Chrome", 5, 0, taper=(.02, .04), thick=.032)))
    b.fork(.98, .108, .036, False, "Chrome", low=.44, cross=(-.03, .09), clamp_m="Chrome")
    for s in (1, -1): b.turning("Fork"); rod(b.fork_at(.42, s * .108), b.fork_at(.66, s * .108), .042, "Chrome", 24)
    # The big nacelle round the lamp, with a visor lip.
    c = V((.655, 0, .90)); loft([(.47, .905, .08, .06, .06), (.54, .905, .115, .085, .085), (.61, .90, .125, .10, .10), (.655, .90, .118, .102, .102)], "Chrome", 32); light(c, .098); lens(c + V((.008, 0, 0)), .095, "Glass", dome=.2)
    b.turning("HeadLamps"); lens(c + V((.004, 0, 0)), .090, "HeadLens", dome=.18)
    b.turning("Fork")
    for s in (1, -1): light((.63, s * .20, .83), .048); rod((.60, s * .10, .83), (.60, s * .20, .83), .010, "Chrome"); b.turning("HeadLamps"); lens((.633, s * .20, .83), .045, "HeadLens"); b.turning("Fork"); blinker((.58, s * .205, .765), s)
    fender((f.x, f.z), .365, 5, 172, .185, "Paint", .085, 30, .006, tip=[.75, 1, 1, 1, .85]); tube([(f.x + .372 * math.cos(t), 0, f.z + .372 * math.sin(t)) for t in [math.radians(20 + i * 12) for i in range(11)]], .005, "Chrome", 8)
    for s in (1, -1): tube([(f.x + .0, s * .098, f.z + .10), (f.x - .10, s * .10, f.z + .22), (f.x - .16, s * .095, f.z + .31)], .010, "Chrome", 10)
    spool_brakes(b, .085, .15)
    bars = [((.16, .41, 1.07), [(.455, .035, 1.0), (.45, .06, 1.10), (.40, .22, 1.13), (.27, .36, 1.09)]), ((.27, .43, 1.02), [(.455, .035, 1.0), (.46, .08, 1.03), (.42, .25, 1.03), (.35, .38, 1.02)]), ((.20, .40, 1.36), [(.455, .035, 1.0), (.47, .10, 1.10), (.42, .24, 1.33), (.30, .32, 1.385)])]
    for i, (g, P) in enumerate(bars):
        b.turning("Opt_bars_%d" % i); m = "Accent" if i == 1 else "Chrome"
        for s in (1, -1):
            G = V((g[0], s * g[1], g[2])); e = (G - V((P[-1][0], s * P[-1][1], P[-1][2]))).normalized(); tube([(P[0][0], 0, P[0][2] + (.0 if i else .05))] * 0 + [(x, s * y, z) for x, y, z in P] + [tuple(G), tuple(G + e * .06)], .0145, m, 16); grip(G, s, e * s); lever(G, s, m); box(G - e * .1, (.05, .04, .045), m, .01)
            mirror(G - e * .095, G - e * .10 + V((.02, s * .04, .17)), s, .055, m)
            if s < 0: reservoir(G - e * .1 + V((.03, 0, .035)), m)
        for s in (1, -1): rod((.455, s * .035, .97), (.455, s * .035, 1.02), .017, m)
        if i == 2: rod((.445, -.13, 1.15), (.445, .13, 1.15), .009, m)
    into("Body")
    # Double cradle frame, softail rear, the V-twin.
    for s in (1, -1):
        tube([(.47, s * .02, .86), (.40, s * .07, .60), (.33, s * .10, .30), (.22, s * .11, .20), (-.20, s * .115, .195), (-.36, s * .12, .28), (-.40, s * .12, .55), (-.30, s * .08, .66)], .019, "Accent", 14)
        tube([(-.36, s * .13, .40), (-.55, s * .155, .40), (r.x, s * .160, r.z)], .024, "Accent", 14); tube([(-.40, s * .13, .58), (-.62, s * .155, .47), (r.x, s * .160, r.z)], .018, "Accent", 14); box((r.x, s * .162, r.z), (.09, .02, .06), "Chrome", .008); bolt((r.x, s * .172, r.z), (0, s, 0), .022, .014, "Chrome")
    tube([(.48, 0, .90), (.20, 0, .80), (-.10, 0, .72), (-.34, 0, .64)], .024, "Accent", 14)
    tops = vtwin((.07, 0, .40), 22.5, .064, .30, 12)
    box((.33, 0, .50), (.035, .12, .20), "HeadBezel", .008, rotY(-18)); [box((.35 + .0 * i, 0, .42 + i * .02), (.02, .115, .005), "Cast", .001, rotY(-18), 1) for i in range(9)]
    # Belt final drive on the left.
    disc((r.x, .14, r.z), (0, 1, 0), .125, .03, "Chrome", 48); disc((r.x, .157, r.z), (0, 1, 0), .085, .004, "Accent", 40); [disc((r.x + .10 * math.cos(a), .157, r.z + .10 * math.sin(a)), (0, 1, 0), .014, .004, "HeadBezel", 14) for a in [i * math.pi / 5 for i in range(10)]]
    for z0, z1 in ((.46, r.z + .118), (.31, r.z - .118)): box(((-.24 + r.x) / 2, .140, (z0 + z1) / 2), (abs(r.x + .24) + .02, .026, .010), "Trim", .002, rotY(math.degrees(math.atan2(z0 - z1, abs(r.x + .24))) * -1 * -1))
    # Fat Bob tank with the clock in the middle.
    tank = loft([(.44, .86, .05, .03, .03), (.38, .855, .115, .06, .055, 2.6, 2.8), (.24, .845, .155, .078, .075, 2.4, 2.8), (.08, .82, .150, .075, .075, 2.4, 2.8), (-.06, .785, .105, .052, .055), (-.14, .755, .05, .025, .03)], "Paint", 34)
    loft([(.36, .915, .030, .012, .02), (.24, .925, .040, .016, .02), (.06, .895, .036, .014, .02), (-.10, .81, .022, .012, .02)], "Chrome", 20); gauge_round((.21, 0, .955), (-.25, 0, 1), .052)
    for s in (1, -1): disc((.10, s * .085, .895), (0, 0, 1), .028, .012, "Chrome", 24); decal(tank, [[(.42, .885), (.26, .892), (.06, .868), (-.10, .80)], [(.41, .850), (.26, .842), (.06, .815), (-.09, .772)]], s, "Stripe"); decal(tank, [[(.40, .838), (.25, .830), (.06, .803), (-.07, .765)], [(.40, .831), (.25, .823), (.06, .796), (-.07, .759)]], s, "Stripe#C9A24A")
    fender((r.x, r.z), .372, 28, 172, .285, "Paint", .12, 30, .007, tip=[.9, 1, 1, 1, .9])
    for s in (1, -1): tube([(-.40, s * .150, .64), (-.62, s * .155, .685), (-.88, s * .15, .665), (-1.0, s * .13, .60)], .012, "Chrome", 12); blinker((-1.04, s * .11, .56), s, -1)
    box((-1.13, 0, .565), (.03, .13, .055), "Chrome", .015); plate_tag((-1.165, 0, .47), 10); rod((-1.12, 0, .50), (-1.16, 0, .49), .012, "Chrome")
    into("BrakeLights"); ball((-1.145, 0, .565), .045, "TailLens", 20, (.35, 1.3, .55)); into("Body")
    # Floorboards, shifter, stand, oil tank.
    for s in (1, -1): box((.30, s * .215, .30), (.29, .11, .014), "Chrome", .006); box((.30, s * .215, .309), (.26, .09, .008), "Trim", .003); [box((.20 + i * .04, s * .215, .3145), (.012, .085, .005), "Accent", .001, None, 1) for i in range(6)]; rod((.24, s * .11, .28), (.26, s * .20, .295), .012, "Chrome"); tube([(.36, s * .19, .33), (.46, s * .20, .38), (.50, s * .22, .40)], .009, "Chrome", 10); disc((.505, s * .225, .40), (0, 1, 0), .014, .06, "Trim")
    loft([(-.16, .57, .05, .06, .09, 3, 3), (-.26, .57, .125, .075, .11, 3, 3), (-.36, .56, .12, .07, .10, 3, 3)], "Paint", 26); kickstand((-.06, .13, .19), "Chrome")
    # Seats: two-up, solo on springs, or a king and queen with a sissy bar.
    for i in (0, 1, 2):
        into("Opt_seat_%d" % i); L = "Leather" if i != 1 else "Leather#6B4326"
        loft([(-.08, .735, .07, .03, .03), (-.18, .70, .150, .035, .045, 3, 2.4), (-.32, .685, .185, .04, .05, 3, 2.4), (-.46, .72, .165, .065, .05, 3, 2.4), (-.51, .745, .12, .05, .05)], L, 28)
        if i == 1: [coil((-.40, s * .10, .60), (-.40, s * .10, .69), .022, .004, 5, "Chrome") for s in (1, -1)]; [ball((-.14 - .37 * k / 9, s * (.10 + .085 * math.sin(math.pi * (k + 1) / 10)), .715), .006, "Chrome", 8) for s in (1, -1) for k in range(10)]
        else: loft([(-.50, .755, .11, .035, .04), (-.62, .765, .125, .038, .05, 3, 2.4), (-.80, .765, .11, .035, .06, 3, 2.4), (-.88, .75, .08, .02, .05)], L, 26)
        if i == 2:
            for s in (1, -1): tube([(-.70, s * .14, .60), (-.86, s * .13, .76), (-.92, s * .11, 1.02), (-.94, s * .05, 1.14), (-.945, 0, 1.16)], .010, "Chrome", 12)
            loft([(-.862, .93, .02, .06, .06), (-.885, .93, .11, .11, .11, 3, 3), (-.905, .93, .11, .11, .11, 3, 3), (-.915, .93, .06, .08, .08)], L, 24)
        if i != 1: [tube([(-.20 - k * .055, -.12, .741 - abs(k - 2) * .001), (-.20 - k * .055, 0, .728), (-.20 - k * .055, .12, .741)], .0035, "Trim", 6) for k in range(4)]
    # Bags or a windshield.
    into("Opt_body_1")
    for s in (1, -1): loft([(-.56, .47, .05, .10, .12, 5, 5), (-.60, .47, .075, .135, .15, 5, 5), (-.95, .47, .080, .135, .15, 5, 5), (-1.0, .47, .05, .10, .12, 5, 5)], "Leather", 28, y=s * .27); [box((x, s * .352, .52), (.03, .008, .22), "Leather#3A2618", .003) for x in (-.68, -.88)]; [box((x, s * .358, .47), (.045, .008, .05), "Chrome", .004) for x in (-.68, -.88)]; [ball((-.62 - k * .034, s * .345, .585), .0055, "Chrome", 8) for k in range(10)]
    b.turning("Opt_body_2")
    shell([[(.66, -.20, 1.0), (.70, -.10, 1.0), (.715, 0, 1.0), (.70, .10, 1.0), (.66, .20, 1.0)], [(.58, -.25, 1.22), (.62, -.12, 1.22), (.635, 0, 1.22), (.62, .12, 1.22), (.58, .25, 1.22)], [(.50, -.19, 1.43), (.53, -.10, 1.46), (.54, 0, 1.47), (.53, .10, 1.46), (.50, .19, 1.43)]], "Glass", .005)
    [tube([(.60, s * .11, .92), (.655, s * .15, 1.0), (.615, s * .17, 1.16)], .008, "Chrome", 10) for s in (1, -1)]; rod((.655, -.19, 1.06), (.655, .19, 1.06), .008, "Chrome")
    into("Shocks"); [shock((-.42, s * .165, .37), (-.36, s * .165, .62), .03, "Spring#D0D3D8", "Chrome") for s in (1, -1)]
    # Exhausts: over-under shotguns, drag pipes, two-into-one, fishtails.
    h1, h2 = (.21, -.10, .62), (-.03, -.12, .63)
    def cans(i, ends, m, rad, fish=False):
        into("Opt_exhaust_%d" % i)
        for (h, mid, a, bb) in ends:
            tube([h, (h[0] + (.06 if h[0] > .1 else -.03), -.165, h[2] - .02)] + mid + [a], rad * .72, m, 16); d = V(bb) - V(a); L = d.length
            if fish: spin(a, d, [(0, rad * .72), (.04, rad), (L * .72, rad)], m, 26); p = V(a) + d * .72; bmr = d.normalized(); [plate([(p.x, p.z + rad * .95), (bb[0] - .05, bb[2] + .085), (bb[0], bb[2] + .075), (bb[0] - .015, bb[2] - .045), (bb[0] + .02, bb[2] - .05), (p.x, p.z - rad * .95)], bb[1] - .02, bb[1] + .02, m, .008, .006)]
            else: spin(a, d, [(0, rad * .74), (.05, rad), (L - .02, rad), (L, rad * .98)], m, 28); hollow(V(bb) + d.normalized() * .002, d, rad * .92, m)
    cans(0, [(h1, [(.29, -.18, .45), (.18, -.20, .33)], (.02, -.205, .30), (-1.02, -.215, .30)), (h2, [(-.09, -.19, .50)], (-.20, -.205, .42), (-1.02, -.215, .42))], "Chrome", .046)
    cans(1, [(h1, [(.30, -.18, .50), (.20, -.21, .36)], (.05, -.215, .295), (-.86, -.235, .30)), (h2, [(-.09, -.20, .50)], (-.20, -.215, .40), (-.78, -.235, .41))], "Accent", .037)
    cans(3, [(h1, [(.29, -.18, .45), (.18, -.20, .33)], (.02, -.205, .30), (-1.16, -.215, .30)), (h2, [(-.09, -.19, .50)], (-.20, -.205, .42), (-1.10, -.215, .43))], "Chrome", .042, True)
    into("Opt_exhaust_2"); tube([h1, (.29, -.175, .55), (.24, -.20, .36), (.05, -.205, .29), (-.16, -.205, .28), (-.30, -.21, .28)], .026, "Copper", 16); tube([h2, (-.06, -.19, .56), (-.05, -.205, .40), (-.18, -.205, .29), (-.30, -.21, .28)], .026, "Copper", 16); spin((-.30, -.21, .28), (-1, -.03, .12), [(0, .036), (.10, .056), (.56, .062), (.58, .058)], "Accent", 30); hollow((-.89, -.228, .351), (-1, -.03, .12), .046, "Chrome")
    # Air cleaner on the right side, round then a cone then twin stacks.
    c = V((.075, -.165, .66)); into("Opt_intake_0"); disc(c, (0, 1, 0), .078, .05, "Chrome", 40, .012); disc(c - V((0, .027, 0)), (0, 1, 0), .05, .008, "Accent", 36); rod(c + V((0, .1, 0)), c, .03, "Cast")
    into("Opt_intake_1"); rod(c + V((0, .1, 0)), c, .03, "Cast"); spin(c + V((0, .01, 0)), (.35, -1, .1), [(0, .062), (.02, .066), (.025, .06), (.135, .042), (.145, .045), (.155, .03)], "Rim#B3121B", 32); [spin(c + V((0, .01, 0)), (.35, -1, .1), [(.03 + k * .012, .0605 - k * .0019), (.034 + k * .012, .0630 - k * .0019), (.038 + k * .012, .0600 - k * .0019)], "Rim#B3121B", 32) for k in range(8)]
    into("Opt_intake_2")
    for x in (.045, -.045): tube([c + V((x * .4, .09, -.02)), c + V((x, .03, 0)), c + V((x * 1.3, -.03, .05))], .024, "Chrome", 16); hollow(c + V((x * 1.4, -.05, .085)), V((x * 2, -.5, .85)), .034, "Chrome", L=.05)
    into("Opt_turbo_1"); turbo((.37, -.20, .36), scale=1.35, side=-1, feed=[V((.28, -.19, .46)), V((.33, -.17, .41))], to=[V((.44, -.29, .50)), V((.36, -.28, .66)), V((.18, -.22, .69)), V((.10, -.17, .67))])
    into("Opt_nitro_1"); bottle((.40, .10, .30), (.44, .105, .66), .045); tube([(.44, .105, .70), (.36, .12, .74), (.15, .10, .70)], .005, "Steel", 8)

def chopper():
    b = Bike("chopper"); f, r, H = b.f, b.r, b.H; b.tires(.292, .226)
    b.wheels(0, lambda c, rr, w: (rim_ring(c, rr, w, "Chrome"), wire_wheel(c, rr, w, 60, wide=.05))); b.wheels(1, lambda c, rr, w: (rim_ring(c, rr, w, "Chrome"), cast_wheel(c, rr, w, "Chrome", 6, 0, lean=.5, taper=(.055, .03))))
    b.wheels(2, lambda c, rr, w: (rim_ring(c, rr, w, "Chrome"), [spin(c, (0, s, 0), [(.012, .03), (.030, .05), (.022, rr - .03), (.012, rr - .03)], "Rim", 48) for s in (1, -1)], cast_wheel(c, rr, w * 1.0, "Chrome", 4, 0, taper=(.03, .05), thick=.034))); b.wheels(3, lambda c, rr, w: (rim_ring(c, rr, w, "Rim#C9A24A"), cast_wheel(c, rr, w, "Rim#C9A24A", 3, .18, taper=(.05, .03))))
    b.fork(1.10, .095, .032, False, "Chrome", low=.40, cross=(-.05, .11), clamp_m="Chrome")
    c = V((.72, 0, .97)); rod((.62, 0, 1.0), c - V((.05, 0, 0)), .014, "Chrome"); light(c, .066, depth=.12, body="Chrome"); lens(c + V((.008, 0, 0)), .063, "Glass"); b.turning("HeadLamps"); lens(c + V((.004, 0, 0)), .060, "HeadLens"); b.turning("Fork")
    spool_brakes(b, .068, .145)
    bars = [((.17, .37, 1.33), [(.44, .035, 1.13), (.46, .11, 1.18), (.42, .27, 1.36), (.31, .33, 1.375)]), ((.22, .42, 1.18), [(.44, .035, 1.13), (.45, .10, 1.17), (.40, .25, 1.21), (.30, .37, 1.19)]), ((.16, .36, 1.52), [(.44, .035, 1.13), (.47, .13, 1.20), (.44, .30, 1.52), (.32, .33, 1.555)])]
    for i, (g, P) in enumerate(bars):
        b.turning("Opt_bars_%d" % i); m = "Chrome"
        for s in (1, -1):
            G = V((g[0], s * g[1], g[2])); e = (G - V((P[-1][0], s * P[-1][1], P[-1][2]))).normalized(); tube([(x, s * y, z) for x, y, z in P] + [tuple(G), tuple(G + e * .06)], .0145, m, 16); grip(G, s, e * s, m="Leather"); lever(G, s, m)
            mirror(G - e * .08, G - e * .09 + V((.02, s * .05, .14)), s, .045, m, 1.2); rod((.44, s * .035, 1.08), (.44, s * .035, 1.15), .018, m)
        rod((.44, -.04, 1.13), (.44, .04, 1.13), .0145, m)
    into("Body")
    for s in (1, -1):      # rigid frame: one long swoop from the neck to the back axle
        tube([(.48, s * .02, .92), (.42, s * .06, .66), (.36, s * .09, .34), (.24, s * .11, .20), (-.20, s * .115, .185), (-.50, s * .155, .25), (r.x, s * .175, r.z)], .019, "Paint", 14); tube([(-.10, s * .035, .70), (-.36, s * .10, .55), (-.60, s * .165, .43), (r.x, s * .175, r.z)], .018, "Paint", 14); box((r.x, s * .178, r.z), (.10, .022, .065), "Chrome", .01); bolt((r.x, s * .189, r.z), (0, s, 0), .024, .016, "Chrome")
    tube([(.50, 0, .98), (.30, 0, .93), (.04, 0, .80), (-.14, 0, .68)], .026, "Paint", 14); spin(H - b.up * .09, b.up, [(0, .036), (.005, .04), (.165, .04), (.17, .036)], "Paint", 26); tube([(-.14, 0, .68), (-.30, 0, .52), (-.34, 0, .20)], .019, "Paint", 14)
    vtwin((.08, 0, .385), 22.5, .066, .30, 12, "Cast", "Chrome", 1.02)
    # Peanut tank with flames laid over it.
    tank = loft([(.44, .985, .03, .03, .025), (.38, .985, .085, .055, .05), (.26, .955, .125, .068, .07, 2.3, 2.5), (.10, .885, .112, .062, .068, 2.3, 2.5), (-.03, .80, .055, .034, .04), (-.09, .76, .015, .012, .015)], "Paint", 32); disc((.27, 0, 1.028), (-.38, 0, 1), .03, .016, "Chrome", 24); ball((.268, 0, 1.038), .02, "Chrome", 16, (1, 1, .5))
    for s in (1, -1):
        for x, z, L, m in ((.41, .985, .16, "Stripe#E2571C"), (.405, .985, .25, "Stripe#E2571C"), (.40, .955, .30, "Stripe#E2571C"), (.39, .925, .20, "Stripe#E2571C")):
            sl = -.36 if z < .98 else -.24
            for grow, mm, li in ((.011, "Stripe#8A1F0C", .0012), (.007, m, .0018), (.0, "Stripe#F2B21B", .0024)):
                decal(tank, [[(x + .02, z + .016 + grow), (x - L * .35, z + .010 + grow - L * .10), (x - L * .7, z + L * sl * .6 + .012 + grow * .6), (x - L - grow, z + L * sl)], [(x + .02, z - .016 - grow), (x - L * .35, z - .016 - grow - L * .12), (x - L * .7, z + L * sl * .72 - .006 - grow * .6), (x - L - grow, z + L * sl - .002)]], s, mm, li, nx=22, nz=4)
    fender((r.x, r.z), .362, 62, 178, .275, "Paint", .10, 26, .006, tip=[.9, 1, 1, .95]); [tube([(r.x + .01, s * .182, r.z + .03), (r.x - .02, s * .170, r.z + .22), (r.x - .03, s * .142, r.z + .30)], .009, "Chrome", 10) for s in (1, -1)]
    disc((r.x - .335, 0, r.z + .17), (-.9, 0, .4), .038, .03, "Chrome", 28); plate_tag((r.x - .02, .235, r.z - .02), 0) if False else box((r.x - .06, .215, r.z + .10), (.17, .006, .10), "Stripe", .003); rod((r.x, .18, r.z), (r.x - .04, .21, r.z + .07), .008, "Chrome")
    into("BrakeLights"); lens((r.x - .348, 0, r.z + .176), .033, "TailLens", (-.9, 0, .4), .35); into("Body")
    disc((-.23, 0, .47), (0, 1, 0), .085, .22, "Chrome", 36, .012); [disc((-.23, s * .112, .47), (0, 1, 0), .05, .008, "Accent", 30) for s in (1, -1)]; disc((-.23, .06, .56), (0, 0, 1), .018, .02, "Chrome", 16)
    chain((-.26, 0, .34), .05, (r.x, 0, r.z), .10, .165, "Steel"); sprocket(r, .098, .165, "Chrome", 40); sprocket((-.26, 0, .34), .048, .165, "Steel", 20)
    for s in (1, -1): tube([(.33, s * .09, .28), (.46, s * .13, .30), (.55, s * .15, .32)], .012, "Chrome", 12); peg((.555, s * .15, .325), s, "Chrome", .11); tube([(.56, s * .16, .34), (.63, s * .17, .39)], .008, "Chrome", 10); disc((.635, s * .19, .395), (0, 1, 0), .012, .06, "Trim")
    kickstand((.02, .13, .18), "Chrome")
    for i in (0, 1, 2):
        into("Opt_seat_%d" % i); L = ("Leather", "Leather#6B4326", "Leather")[i]
        loft([(-.10, .705, .05, .02, .02), (-.20, .665, .115, .026, .03, 3, 2.4), (-.33, .635, .155, .03, .035, 3, 2.4), (-.44, .655, .145, .05, .035, 3, 2.4), (-.48, .675, .10, .045, .035)], L, 26); [coil((-.38, s * .08, .55), (-.38, s * .08, .62), .02, .004, 4, "Chrome") for s in (1, -1)]
        [tube([(-.20 - k * .06, -.10, .692 - k * .012), (-.20 - k * .06, 0, .686 - k * .012), (-.20 - k * .06, .10, .692 - k * .012)], .003, "Trim", 6) for k in range(4)]
        if i == 2:
            loft([(-.52, .735, .07, .02, .03), (-.62, .755, .085, .024, .03, 3, 2.4), (-.82, .765, .08, .022, .03, 3, 2.4), (-.88, .755, .05, .015, .02)], L, 24)
            for s in (1, -1): tube([(-.84, s * .16, .60), (-.90, s * .14, .80), (-1.0, s * .10, 1.18), (-1.03, s * .05, 1.34), (-1.05, 0, 1.44)], .010, "Chrome", 12)
            loft([(-.945, .98, .02, .10, .10), (-.96, .98, .085, .16, .14, 3, 3), (-.98, .98, .085, .16, .14, 3, 3), (-.995, .98, .05, .1, .1)], L, 24)
    into("Opt_body_1"); [loft([(-.62, .50, .03, .06, .08, 4, 4), (-.66, .50, .05, .09, .11, 4, 4), (-.88, .50, .05, .09, .11, 4, 4), (-.92, .50, .03, .06, .08, 4, 4)], "Leather#6B4326", 24, y=s * .235) for s in (1, -1)]; [box((-.77, s * .288, .50), (.04, .008, .06), "Chrome", .004) for s in (1, -1)]; [tube([(-.64 - k * .05, s * .285, .40), (-.645 - k * .05, s * .29, .33)], .003, "Leather#6B4326", 6) for s in (1, -1) for k in range(6)]
    b.turning("Opt_body_2"); fender((f.x, f.z), .375, 62, 150, .115, "Paint", .045, 18); [rod(b.fork_at(.30, s * .09), (f.x - .10, s * .055, f.z + .355), .007, "Chrome") for s in (1, -1)]
    for sp in ("Spring#D0D3D8",):      # a springer brace in front of the fork
        b.turning("Shocks")
        for s in (1, -1): coil(b.fork_at(.72, s * .035, .062), b.fork_at(.88, s * .035, .062), .021, .0045, 6, sp); rod(b.fork_at(.70, s * .035, .062), b.fork_at(.90, s * .035, .062), .008, "Chrome")
        [rod(b.fork_at(.06, s * .06, .05), b.fork_at(.72, s * .045, .062), .011, "Chrome", 14) for s in (1, -1)]; box(b.fork_at(.70, 0, .062), (.03, .12, .02), "Chrome", .005, rotY(-b.rake))
    h1, h2 = (.22, -.10, .60), (-.02, -.12, .61)
    into("Opt_exhaust_0")      # long drag pipes, slashed at the end
    for h, P, z in ((h1, [(.30, -.19, .50), (.22, -.22, .33), (.05, -.225, .265)], .27), (h2, [(-.06, -.20, .50), (-.16, -.225, .39)], .37)): tube([h] + P + [(-.40, -.23, z), (-.92 if z < .3 else -.80, -.235, z + .01)], .031, "Chrome", 20); hollow((-.93 if z < .3 else -.81, -.235, z + .01), (-1, 0, .35), .033, "Chrome")
    into("Opt_exhaust_1")      # upswept fishtails
    for h, P, z in ((h1, [(.30, -.19, .50), (.22, -.22, .33), (.05, -.225, .265), (-.35, -.23, .27)], .0), (h2, [(-.06, -.20, .50), (-.16, -.225, .38), (-.35, -.23, .36)], .10)): tube([h] + P + [(-.62, -.24, .36 + z), (-.95, -.245, .66 + z)], .028, "Chrome", 18); plate([(-.92, .665 + z), (-1.08, .86 + z), (-1.10, .80 + z), (-.98, .63 + z)], -.262, -.228, "Chrome", .006, .006)
    into("Opt_exhaust_2")      # wrapped shorties
    for h, P, e in ((h1, [(.31, -.19, .50), (.27, -.22, .36)], (.12, -.235, .24)), (h2, [(-.05, -.20, .50), (-.08, -.22, .38)], (-.20, -.235, .27))):
        L = smooth([V(h)] + [V(q) for q in P] + [V(e)], 14); tube(L, .027, "Leather#8A7A5E", 16, curve=False); [disc(L[k], L[min(k + 1, len(L) - 1)] - L[k - 1], .0295, .006, "Leather#6E6048", 14, .002) for k in range(2, len(L) - 1, 2)]; d = V(e) - V(P[-1]); hollow(V(e) + d.normalized() * .03, d, .029, "Accent")
    into("Opt_exhaust_3")
    for h, P, z in ((h1, [(.30, -.19, .50), (.22, -.22, .33), (.05, -.225, .265)], .27), (h2, [(-.06, -.20, .50), (-.16, -.225, .39)], .37)): tube([h] + P + [(-.30, -.228, z)], .027, "Chrome", 18); spin((-.28, -.228, z), (-1, -.01, 0), [(0, .028), (.06, .046), (.52, .056), (.60, .040), (.61, .040)], "Chrome", 28); hollow((-.905, -.235, z), (-1, 0, 0), .036, "Chrome")
    c = V((.085, -.165, .65)); into("Opt_intake_0"); rod(c + V((0, .1, 0)), c, .03, "Cast"); plate([(c.x + .10, c.z), (c.x + .03, c.z + .055), (c.x - .10, c.z + .03), (c.x - .10, c.z - .03), (c.x + .03, c.z - .055)], c.y - .03, c.y + .02, "Chrome", .04, .012); disc(c - V((0, .031, 0)), (0, 1, 0), .022, .006, "Accent")
    into("Opt_intake_1"); rod(c + V((0, .1, 0)), c, .03, "Cast"); disc(c, (0, 1, 0), .072, .018, "Chrome", 40); plate([(c.x - .02, c.z + .07), (c.x + .02, c.z + .07), (c.x + .02, c.z + .02), (c.x + .07, c.z + .02), (c.x + .07, c.z - .02), (c.x + .02, c.z - .02), (c.x + .02, c.z - .075), (c.x - .02, c.z - .075), (c.x - .02, c.z - .02), (c.x - .07, c.z - .02), (c.x - .07, c.z + .02), (c.x - .02, c.z + .02)], c.y - .032, c.y - .008, "Chrome", .006, .004)
    into("Opt_intake_2")
    for x in (.045, -.045): tube([c + V((x * .4, .09, -.02)), c + V((x, .03, 0)), c + V((x * 1.3, -.03, .05))], .024, "Chrome", 16); hollow(c + V((x * 1.4, -.05, .10)), V((x * 2, -.5, .85)), .036, "Chrome", L=.06)
    into("Opt_turbo_1"); turbo((.40, -.20, .40), scale=1.35, side=-1, feed=[V((.28, -.19, .46)), V((.35, -.17, .43))], to=[V((.46, -.29, .55)), V((.36, -.28, .68)), V((.18, -.22, .68)), V((.11, -.17, .66))])
    into("Opt_nitro_1"); bottle((-.30, .20, .27), (-.02, .20, .27), .045); tube([(.02, .20, .27), (.16, .16, .40), (.10, .10, .62)], .005, "Steel", 8)

def motard():
    b = Bike("motard"); f, r, H = b.f, b.r, b.H; b.tires(.222, .222)
    b.wheels(0, lambda c, rr, w: (rim_ring(c, rr, w, "Rim"), wire_wheel(c, rr, w, 36, "Rim#2F6FD8"))); b.wheels(1, lambda c, rr, w: (rim_ring(c, rr, w, "Rim#C9A24A"), wire_wheel(c, rr, w, 36, "Rim#B3121B", r=.0026)))
    b.wheels(2, lambda c, rr, w: (rim_ring(c, rr, w, "Rim"), cast_wheel(c, rr, w, "Rim", 6, .10, taper=(.028, .02)))); b.wheels(3, lambda c, rr, w: (rim_ring(c, rr, w, "Rim#E8E6E0"), cast_wheel(c, rr, w, "Rim#E8E6E0", 5, 0, taper=(.045, .03))))
    b.fork(1.06, .10, .029, True, "Gold", low=.30, cross=(-.03, .10), clamp_m="CastDark")
    # High fender, number-plate lamp, fork guards.
    b.turning("Fork"); shell([[(.98, -.03, .765), (.86, -.07, .80), (.70, -.082, .815), (.54, -.07, .80), (.44, -.05, .775)], [(1.0, 0, .775), (.86, 0, .825), (.70, 0, .84), (.54, 0, .825), (.44, 0, .795)], [(.98, .03, .765), (.86, .07, .80), (.70, .082, .815), (.54, .07, .80), (.44, .05, .775)]], "Paint", .006)
    shell([[(.56, -.105, 1.10), (.60, 0, 1.115), (.56, .105, 1.10)], [(.585, -.13, 1.0), (.63, 0, 1.01), (.585, .13, 1.0)], [(.60, -.09, .88), (.63, 0, .87), (.60, .09, .88)]], "Paint", .006); shell([[(.60, -.075, 1.03), (.636, 0, 1.04), (.60, .075, 1.03)], [(.612, -.075, .93), (.645, 0, .93), (.612, .075, .93)]], "HeadBezel", .008)
    for s in (1, -1): shell([[(b.fork_at(.05, s * .125, .03)), (b.fork_at(.30, s * .135, .03))], [(b.fork_at(.05, s * .128, -.02)), (b.fork_at(.30, s * .137, -.03))]], "Paint", .004); blinker((.55, s * .11, .95), s)
    b.turning("HeadLamps"); [lens((.634, 0, z), .036, "HeadLens", dome=.45) for z in (.948, 1.018)]
    for i, (col, pet) in enumerate((("Caliper#1B1C20", False), ("Caliper#C4171C", True))):
        b.front("DF_%d" % i); brake_disc(f, .078, .16, "Disc", pet, "Gold" if i else "Accent"); b.back("DR_%d" % i); brake_disc(r, -.10, .11, "Disc", pet, holes=16); b.turning("Opt_brakes_%d" % i); caliper(f, .16, .078, 152, col, .13); into("Opt_brakes_%db" % i); caliper(r, .11, -.10, 150, col, .08, .03, .04)
    for i, (g, m) in enumerate((((.36, .385, 1.13), "Accent"), ((.42, .38, 1.06), "Gold"), ((.33, .39, 1.22), "Chrome"))):
        b.turning("Opt_bars_%d" % i)
        for s in (1, -1):
            G = V((g[0], s * g[1], g[2])); tube([(.42, 0, 1.075), (.42, s * .08, 1.075), (.40, s * .20, g[2] - .005), G + V((.01, -s * .06, .0)), G + V((0, s * .06, 0))], .0135, m, 14); grip(G, s); lever(G, s); box((.42, s * .04, 1.05), (.04, .03, .05), "CastDark", .006)
            shell([[G + V((.03, s * .085, .045)), G + V((.10, 0, .05)), G + V((.09, -s * .10, .04))], [G + V((.03, s * .085, -.03)), G + V((.105, 0, -.035)), G + V((.09, -s * .10, -.03))]], "Paint" if i != 1 else "Accent", .006); mirror(G - V((0, s * .095, 0)), G + V((-.01, s * .05, .17)), s, .045)
        rod((.415, -.13, g[2] - .02), (.415, .13, g[2] - .02), .010, m); tube([(.412, -.07, g[2] - .02), (.412, .07, g[2] - .02)], .021, "Paint", 14, curve=False)
        box((.45, 0, 1.12), (.02, .09, .055), "HeadBezel", .006, rotY(-30)); box((.44, 0, 1.123), (.004, .075, .04), "Gauge", .001, rotY(-30))
    into("Body")
    for s in (1, -1):
        shell([[(.42, s * .03, .93), (.24, s * .075, .88), (.02, s * .10, .74), (-.14, s * .10, .56), (-.18, s * .10, .38)], [(.42, s * .035, .84), (.24, s * .08, .79), (.07, s * .105, .66), (-.06, s * .105, .50), (-.10, s * .105, .37)]], "CastDark", .018)
        tube([(.42, s * .02, .84), (.38, s * .06, .60), (.32, s * .08, .36), (.18, s * .09, .26), (-.12, s * .10, .28), (-.17, s * .10, .40)], .016, "CastDark", 12); tube([(-.10, s * .09, .72), (-.40, s * .09, .84), (-.66, s * .05, .90)], .012, "CastDark", 10); tube([(-.14, s * .09, .60), (-.40, s * .085, .81)], .010, "CastDark", 10)
        tube([(-.14, s * .095, .40), (-.36, s * .10, .385), (-.54, s * .105, .35), (r.x, s * .107, r.z)], [.034, .034, .028, .022], "Cast", 14, flat=1.3); box((r.x, s * .108, r.z), (.10, .02, .055), "Accent", .008); bolt((r.x, s * .118, r.z), (0, s, 0), .016, .010, "Gold")
    # The single: tall barrel, twin-cam head, clutch cover.
    c = V((.10, 0, .42)); plate([(c.x - .20, c.z + .06, .04), (c.x - .22, c.z - .07, .05), (c.x + .06, c.z - .11, .05), (c.x + .15, c.z - .03, .05), (c.x + .12, c.z + .08, .04)], -.075, .075, "Cast", .04, .012); R = rotY(12); box(c + V((.09, 0, .15)), (.125, .125, .15), "CastDark", .012, R); [box(c + V((.075, 0, .09)) + R @ V((0, 0, .018 * i)), (.137, .137, .005), "Cast", .001, R, 1) for i in range(6)]; box(c + V((.115, 0, .255)), (.15, .15, .07), "Cast", .014, R); box(c + V((.125, 0, .305)), (.13, .14, .04), "Rim#B3121B", .014, R, 3); [bolt(c + V((.125, 0, .325)) + R @ V((x, y, 0)), R @ V((0, 0, 1)), .008) for x in (.045, -.045) for y in (.05, -.05)]
    disc(c + V((-.05, -.095, 0)), (0, 1, 0), .075, .045, "Accent", 40, .010); disc(c + V((-.05, -.12, 0)), (0, 1, 0), .052, .008, "Cast", 32); disc(c + V((.05, .09, -.02)), (0, 1, 0), .06, .04, "Accent", 36, .010); [bolt(c + V((-.05 + .064 * math.cos(k * 1.047), -.118, .064 * math.sin(k * 1.047))), (0, -1, 0), .006) for k in range(6)]
    for s in (1, -1): radiator((.35, s * .088, .74), .07, .20, -8, 12)
    sprocket(r, .108, .095, "Gold", 46); sprocket((-.12, 0, .42), .036, .095, "Steel", 14); chain((-.12, 0, .42), .038, (r.x, 0, r.z), .110, .095, "Gold")
    # Slim tank, shrouds, side panels, rear fender.
    loft([(.36, .97, .05, .02, .04), (.28, .985, .085, .035, .08, 3, 2.4), (.12, .965, .09, .03, .09, 3, 2.4), (.0, .935, .07, .02, .06)], "Paint", 26); disc((.24, 0, 1.025), (0, 0, 1), .028, .016, "Accent", 22)
    for s in (1, -1):
        sh = shell([[(.52, s * .15, .88), (.40, s * .165, .93), (.22, s * .125, .965), (.02, s * .09, .94)], [(.50, s * .17, .76), (.38, s * .175, .80), (.20, s * .14, .85), (.02, s * .10, .85)], [(.40, s * .155, .62), (.32, s * .155, .67), (.18, s * .135, .74), (.04, s * .105, .77)]], "Paint", .005); decal(sh, [[(.50, .87), (.34, .90), (.14, .915)], [(.49, .83), (.34, .865), (.15, .895)]], s, "Stripe"); decal(sh, [[(.48, .80), (.34, .83), (.18, .845)], [(.42, .66), (.33, .71), (.20, .78)]], s, "Accent")
        shell([[(-.10, s * .105, .84), (-.30, s * .125, .85), (-.52, s * .10, .88), (-.72, s * .05, .92)], [(-.10, s * .11, .70), (-.28, s * .13, .70), (-.46, s * .11, .78), (-.66, s * .055, .88)]], "Paint", .005); shell([[(-.16, s * .131, .80), (-.40, s * .127, .82)], [(-.16, s * .133, .755), (-.36, s * .131, .765)]], "Accent", .004); blinker((-.62, s * .06, .86), s, -1)
        peg((-.11, s * .11, .40), s, "Cast", .09); tube([(-.06, s * .115, .38), (.04, s * .125, .375)], .007, "Cast", 8)
    shell([[(-.45, -.09, .87), (-.62, -.075, .92), (-.90, -.045, .985)], [(-.45, 0, .885), (-.62, 0, .94), (-.92, 0, 1.0)], [(-.45, .09, .87), (-.62, .075, .92), (-.90, .045, .985)]], "Paint", .006); box((-.905, 0, .965), (.03, .08, .03), "Trim", .008); tube([(-.80, 0, .93), (-.88, 0, .84), (-.90, 0, .74)], [.016, .010], "Trim", 10, flat=.5); plate_tag((-.915, 0, .73), -10)
    into("BrakeLights"); box((-.922, 0, .965), (.012, .07, .022), "TailLens", .005); into("Body"); kickstand((-.04, .11, .27))
    for i in (0, 1, 2):
        into("Opt_seat_%d" % i); L = ("Leather", "Leather#B3121B", "Leather")[i]; loft([(.10, .985, .055, .015, .03, 3, 2.4), (-.04, .955, .075, .022, .04, 3, 2.4), (-.24, .945, .11, .026, .05, 3.4, 2.4), (-.44, .965, .105, .024, .05, 3.4, 2.4), (-.62, .985, .075, .02, .045, 3, 2.4), (-.70, .985, .04, .010, .03)], L, 26)
        if i == 1: [tube([(-.10 - k * .06, -.09, .972 + (k > 3) * .006), (-.10 - k * .06, 0, .980 + (k > 3) * .008), (-.10 - k * .06, .09, .972 + (k > 3) * .006)], .004, "Trim", 6) for k in range(8)]
        if i == 2: loft([(-.40, .99, .06, .03, .03), (-.50, 1.01, .095, .06, .04), (-.66, 1.03, .08, .055, .04), (-.78, 1.02, .03, .02, .03)], "Paint", 24)
    into("Opt_body_1"); [shell([[(.36, s * .10, .30), (.10, s * .135, .27), (-.14, s * .12, .30)], [(.38, s * .02, .22), (.10, s * .02, .20), (-.12, s * .02, .235)]], "Carbon", .006) for s in (1, -1)]; [plate([(-.02, .60), (-.16, .62), (-.20, .42), (-.10, .42)], s * .112, s * .118, "Carbon", .02, .002) for s in (1, -1)]
    for m, sp in (("CastDark", "Spring#E8E6E0"),): into("Shocks"); shock((-.20, 0, .38), (-.12, 0, .76), .034, sp, m, turns=8); disc((-.12, .05, .74), (1, 0, .2), .02, .08, m)
    hd = (.24, 0, .66)
    def head(m): tube([hd, (.36, -.03, .62), (.37, -.09, .48), (.24, -.13, .42), (.04, -.13, .50), (-.12, -.125, .62), (-.24, -.13, .70)], .021, m, 16)
    into("Opt_exhaust_0"); head("Steel"); spin((-.24, -.13, .70), (-1, -.05, .42), [(0, .022), (.04, .05), (.30, .056), (.36, .042)], "Cast", 28); hollow((-.575, -.147, .841), (-1, -.05, .42), .028, "Accent")
    into("Opt_exhaust_1"); head("Titanium"); spin((-.24, -.13, .70), (-1, -.05, .42), [(0, .024), (.03, .056), (.34, .06), (.36, .058)], "Titanium", 6, smooth=20); hollow((-.585, -.147, .845), (-1, -.05, .42), .036, "Carbon", L=.03); spin((-.24, -.13, .70), (-1, -.05, .42), [(.34, .062), (.375, .05)], "Carbon", 6, smooth=20)
    into("Opt_exhaust_2"); tube([hd, (.38, -.03, .60), (.36, -.06, .34), (.20, -.09, .22), (-.02, -.12, .225), (-.16, -.14, .24)], .023, "Copper", 16); loft([(-.14, .245, .04, .045, .04, 3, 3), (-.24, .26, .055, .055, .05, 3, 3), (-.40, .28, .05, .045, .045, 3, 3)], "Accent", 24, y=-.15); hollow((-.415, -.15, .283), (-1, 0, .15), .026, "Titanium")
    into("Opt_exhaust_3"); head("Copper"); [(spin((-.24, y, z), (-1, 0, .42), [(0, .018), (.03, .036), (.36, .04), (.38, .036)], "Titanium", 24), hollow((-.605, y, z + .153), (-1, 0, .42), .026, "Titanium")) for y, z in ((-.13, .72),)]; tube([(-.12, -.125, .62), (-.20, 0, .68), (-.24, .13, .72)], .019, "Copper", 14); spin((-.24, .13, .72), (-1, 0, .42), [(0, .018), (.03, .036), (.36, .04), (.38, .036)], "Titanium", 24); hollow((-.605, .13, .873), (-1, 0, .42), .026, "Titanium")
    into("Opt_intake_1"); tube([(.0, .06, .66), (-.04, .12, .70), (-.06, .15, .74)], .025, "Titanium", 14); spin((-.06, .15, .74), (-.3, .6, .7), [(0, .04), (.01, .048), (.09, .034), (.095, .02)], "Rim#B3121B", 28)
    into("Opt_turbo_1"); turbo((.36, .155, .46), scale=1.2, side=1, feed=[V((.36, .02, .56)), V((.37, .08, .50))], to=[V((.44, .235, .58)), V((.30, .22, .70)), V((.06, .14, .70))])
    into("Opt_nitro_1"); bottle((-.36, .165, .60), (-.12, .165, .56), .04); tube([(-.08, .165, .555), (.04, .15, .60), (.10, .08, .66)], .005, "Steel", 8)

def sidecar():
    """Mochi's chair. Its own ground wheel, hub at x 0, y -0.62 from the tub's middle. The game bolts it on the right."""
    into("Body")
    hull = [(.88, .46, .02, .02, .02), (.80, .46, .10, .10, .08), (.60, .455, .195, .17, .14), (.30, .45, .245, .215, .19, 2.6, 2.6), (.0, .45, .255, .235, .20, 2.8, 2.6), (-.30, .46, .245, .24, .20, 2.8, 2.6), (-.55, .50, .20, .20, .20), (-.72, .56, .12, .12, .16), (-.80, .60, .03, .03, .05)]
    o = loft(hull, "Paint", 40, 6)
    import bmesh as B
    me = o.data; bm = B.new(); bm.from_mesh(me)      # cut the cockpit open, then line it
    kill = [fc for fc in bm.faces if fc.calc_center_median().z > .60 and -.36 < fc.calc_center_median().x < .22]
    B.ops.delete(bm, geom=kill, context='FACES'); edge = [e for e in bm.edges if e.is_boundary and e.verts[0].co.z > .55]; loop = {v for e in edge for v in e.verts}; bm.to_mesh(me)
    cx = sum(v.co.x for v in loop) / len(loop); rim = sorted([v.co.copy() for v in loop], key=lambda p: math.atan2(p.y / .24, (p.x - cx) / .30)); bm.free()
    s = o.modifiers.new("S", 'SOLIDIFY'); s.thickness = .008; s.offset = -1
    tube(rim[::2], .014, "Leather#6B4326", 12, 3, closed=True)
    loft([(.18, .42, .14, .02, .10), (.05, .40, .20, .03, .12, 3, 3), (-.20, .42, .205, .05, .12, 3, 3), (-.31, .50, .19, .10, .16, 3, 3)], "Leather#6B4326", 24); shell([[(-.28, -.19, .50), (-.29, 0, .50), (-.28, .19, .50)], [(-.36, -.18, .68), (-.375, 0, .69), (-.36, .18, .68)], [(-.40, -.13, .76), (-.41, 0, .78), (-.40, .13, .76)]], "Leather#6B4326", .04)
    for t in (-.12, 0, .12): tube([(-.255, t, .52), (-.335, t, .69), (-.375, t * .8, .76)], .004, "Trim", 6)
    shell([[(.24, -.21, .655), (.31, -.11, .685), (.33, 0, .69), (.31, .11, .685), (.24, .21, .655)], [(.18, -.20, .78), (.24, -.10, .83), (.255, 0, .84), (.24, .10, .83), (.18, .20, .78)]], "Glass", .005); tube([(.18, -.20, .78), (.24, -.10, .83), (.255, 0, .84), (.24, .10, .83), (.18, .20, .78)], .006, "Chrome", 8)
    for sd in (1, -1): decal(o, [[(.82, .50), (.40, .535), (-.10, .54), (-.70, .60)], [(.80, .48), (.40, .495), (-.10, .50), (-.70, .575)]], sd, "Stripe", nx=30); decal(o, [[(.80, .47), (.40, .483), (-.10, .488), (-.68, .562)], [(.80, .464), (.40, .475), (-.10, .480), (-.68, .555)]], sd, "Stripe#C9A24A", nx=30)
    light((.80, 0, .60), .055, body="Chrome", depth=.10); lens((.806, 0, .60), .052, "Glass"); rod((.74, 0, .52), (.76, 0, .58), .012, "Chrome"); tube([(.93, -.16, .34), (.97, 0, .345), (.93, .16, .34)], .013, "Chrome", 12); [tube([(.60, s2 * .15, .34), (.93, s2 * .16, .34)], .011, "Chrome", 10) for s2 in (1, -1)]
    into("HeadLamps"); lens((.803, 0, .60), .050, "HeadLens"); into("Body")
    # Chassis, struts to the bike (bike is on +y), a spare wheel on the tail, mudguard.
    for s2 in (.17, -.20): tube([(.70, s2, .27), (.0, s2, .235), (-.62, s2, .27)], .017, "Accent", 12)
    for x in (.42, -.42): rod((x, -.36, .245), (x, .62, .255), .015, "Accent", 12)
    for x, z in ((.40, .62), (-.30, .60)): tube([(x, .17, .28), (x * .9, .42, .45), (x * .8, .64, z)], .012, "Chrome", 12)
    W = V((-.12, -.40, .285)); rod((W.x, -.20, .25), W, .016, "Accent")
    fender((W.x, W.z), .312, 12, 168, .150, "Paint", .05); bpy.context.view_layer.update()
    for o2 in GROUPS["Body"][-1:]: o2.matrix_world = Matrix.Translation((0, W.y, 0))
    tube([(W.x + .20, W.y, W.z + .245), (W.x, W.y + .02, W.z + .33), (W.x - .20, W.y, W.z + .245)], .006, "Chrome", 8); rod((W.x, W.y + .085, W.z + .20), (W.x, -.24, .42), .010, "Chrome"); blinker((W.x + .25, W.y - .02, W.z + .20), -1)
    sp = V((-.76, 0, .60)); 
    with moved(Matrix.Translation(sp) @ Matrix.Rotation(math.radians(68), 4, 'Y') @ Matrix.Rotation(math.radians(90), 4, 'X')): tire((0, 0, 0), .235, .165, .09); rim_ring((0, 0, 0), .165, .075, "Chrome"); wire_wheel((0, 0, 0), .165, .075, 24)
    into("BrakeLights"); ball((-.66, -.20, .52), .028, "TailLens", 16, (.6, 1, 1)); ball((W.x - .315, W.y, W.z + .03), .026, "TailLens", 16, (.6, 1, 1))
    into("Wheel_S", W); tire(W, W.z, .20, .11); rim_ring(W, .20, .092, "Chrome"); wire_wheel(W, .20, .092, 40)
    # Goggles wait on the dash and there's a blanket folded behind the seat.
    into("Body"); box((-.52, 0, .735), (.17, .30, .06), "Leather#A33A2A", .02); [box((-.52, y, .737), (.174, .03, .064), "Leather#E9E2CF", .02) for y in (-.09, .09)]

BUILD = dict(sport=sport, cruiser=cruiser, chopper=chopper, motard=motard, sidecar=sidecar)
if __name__ == "__main__":
    which, out = sys.argv[1], sys.argv[2]
    for n in (BUILD if which == "all" else [which]):
        reset(); BUILD[n]()
        finish(None if len(sys.argv) > 3 else os.path.join(out, "bl-moto-%s.fbx" % n), os.path.join(out, n + ".blend") if len(sys.argv) > 3 else None); print("DONE", n)
