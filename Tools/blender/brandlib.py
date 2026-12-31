"""Cars (not trucks) of every brand for Auto World, on top of legendlib and trucklib.
Low() turns a car's real measurements into a legendlib spec, the way trucklib's Rig does for trucks."""
from trucklib import *


class Low:
    """length, width, height, wheelbase, front overhang; then how high the nose, the hood at the windshield (belt line) and the
    rear deck are; ground clearance; wheel radius and tire width. cow: front axle to windshield base. rake: how long the windshield
    is from the side. xr, xt: where the roof ends and where the rear glass meets the deck, from the rear axle (+ is ahead of it)."""
    def __init__(g, length, width, height, wb, fo, nose, belt, deck, gc, r, tw, cow=.45, rake=.85, xr=.40, xt=-.35, doors=4, mid=False,
                 round=.14, rs=.15, p=2.7, crown=.04, tuck=.06, low=.05, bow=.14, tail_bow=.07, taper=.10, tail_taper=.06, waist=.02, hip=.0, tail_r=.06,
                 tumble=.20, hb=None, cbow=.13, rim="split5", rim_color="#B9BDC4", rim_size=.72, caliper="#2A2B30", tw2=None, r_dz=0, ff=(.015, .02, .44), rf=(.02, .02, .48),
                 paint="#8A8F96", metal=.55, hood_z=None, rise=.0, win=None, more=None, cab=None, sharp=36, arch=None, **extra):
        g.fx, g.rx = length / 2, -length / 2; g.w = w = width / 2; g.H = height; g.nose, g.belt, g.deck, g.gc, g.r = nose, belt, deck, gc, r
        fx, rx = g.fx, g.rx; g.ax = ax = fx - fo; g.bx = bx = ax - wb; g.B = w
        g.x0 = x0 = ax - cow; g.x1 = x1 = x0 - rake; g.x2 = x2 = bx + xr; g.x3 = x3 = bx + xt
        h = hood_z or nose + (belt - nose) * .55
        T = [(fx, nose - .10), (fx - .07, nose - .03), (fx - .30, nose + (h - nose) * .35), (ax, h), (x0 + .03, belt - .02), (x0 - .7, belt + rise * .3), (min(x3 + .35, x0 - 1.0), belt + rise), (x3, deck), (rx + .16, deck - .005), (rx, deck - .07)]
        out = [T[0]]
        for q in T[1:]:
            if out[-1][0] - q[0] > .05: out.append(q)
        if out[-1][0] != rx: out[-1] = (rx, deck - .07)
        top = out
        def drop(x): return rs * (.9 if x < ax else 1.0)
        s = g.spec = dict(cockpit=True, narrow=True, mid=mid, paint=paint, paint_metal=metal, seat="#1C1D21", seat_accent="#4A4D55", top=top, sh=[(x, z - drop(x)) for x, z in top],
            wid=[(fx, w - taper - .05), (fx - .20, w - taper * .55), (ax + .10, w - .005), (ax - .5, w - waist), (bx + .8, w - waist + hip * .3), (bx, w + hip), (rx + .35, w - tail_taper * .4), (rx, w - tail_taper - .03)],
            bot=[(fx, gc + .06), (fx - .35, gc), (rx + .4, gc + .01), (rx, gc + .14)],
            tuck=tuck, low=low, rs=rs, p=p, crown=crown, ff=ff, rf=rf, nose_r=round * .7, tail_r=tail_r, nose_bow=bow, tail_bow=tail_bow, sharp=sharp,
            cab=dict(dict(x0=x0, x1=x1, xm=(x1 + x2) / 2 + .05, x2=x2, x3=x3, z=height, z1=height - .03, z2=height - .035, hb=hb or w - .10, hr=(hb or w - .10) - tumble, bow=cbow, rr=.10, rail=.06, win=dict(end=(x2 - .16, x2 - .34), pillars=[])), **(cab or {})),
            hood=(fx - .20, x0 + .03) if not mid else (fx - .45, x0 + .06), trunk=None, lip=.010, interior_x=(x0 - .12, max(x3 + .15, bx + .05)),
            wheels=dict(x=[ax, bx], r=r, width=tw, width2=tw2 or tw, rim=rim, rim_color=rim_color, caliper=caliper, rim_size=rim_size))
        if arch: s["wheels"]["arch"] = arch
        if more: s["cab"]["more"] = more
        W = s["cab"]["win"] = dict(s["cab"]["win"], **(win or {}))
        if doors == 4:
            g.pb = x0 - 1.13; g.pc = max(g.pb - .86, W["end"][0] + .12)
            W.setdefault("pillars", []); W["pillars"] = [g.pb] + ([g.pc] if g.pc - W["end"][0] > .2 else [])
            s["door"] = [(x0 - .13, g.pb + .02), (g.pb + .01, max(g.pc, bx + .40) if bx + .40 < g.pb - .4 else g.pc)]; s["doors"] = 4; s["rear_seats"] = True
        else:
            g.pb = max(x0 - 1.36, bx + r + .12); s["door"] = (x0 - .14, g.pb)
            if not mid: W["pillars"] = [g.pb + .02] if g.pb - W["end"][0] > .25 else []
            s["rear_seats"] = not mid and x2 - bx < .75 and g.pb - bx > .55
        g.D = s["details"] = []
        for k, v in extra.items():
            if isinstance(v, dict) and isinstance(s.get(k), dict): s[k].update(v)
            else: s[k] = v

    def add(g, *items):
        for i in items:
            if isinstance(i, list): g.D.extend(i)
            elif i: g.D.append(i)
        return g
    def finish(g, seams=True):
        """The seams of the trunk lid and the rear bumper, and the diffuser tucked up under the tail."""
        for i, d in enumerate(g.D):
            if d[0] == "diffuser": k = dict(out=-.06, w=.55); k.update(d[1] if len(d) > 1 else {}); k["w"] = min(k["w"], .62); g.D[i] = ("diffuser", k)
        plates = [d for d in g.D if d[0] == "patch" and d[1] == "R" and d[3] == "Trim" and .3 < max(q[0] for q in d[2]) - min(q[0] for q in d[2]) < .5]
        if not seams or not plates or g.spec.get("mid") or any(d[0] in ("bumper_bar", "bumper") for d in g.D): return
        z = min(q[1] for q in plates[0][2]) - .03; y = g.w - .30; top = g.deck - .03
        g.D[:0] = [("ribbon", "R", [(-y - .03, top), (-y, z + .04), (-y + .05, z), (0, z), (y - .05, z), (y, z + .04), (y + .03, top)], .007, "HeadBezel", dict(mirror=False, lift=.0025)), ("ribbon", "R", [(y, z + .04), (g.w - .10, z + .05)], .007, "HeadBezel", dict(lift=.0025))]


# ---------------------------------------------------------------- faces and tails
def head(poly, eyes=(), led=None, r=.034, inner=True, ring="Trim", w=.013, amber=None):
    """A shaped lamp: black bezel, bright inside, projector eyes [(y, z)] and a light line."""
    cy = sum(p[0] for p in poly) / len(poly); cz = sum(p[1] for p in poly) / len(poly)
    out = [B(poly, "HeadBezel", lift=.005)]
    if inner: out += [B([(cy + (y - cy) * .90, cz + (z - cz) * .52) for y, z in poly], "HeadHousing", lift=.010)]
    out += [("lamp", "F", y, z, r, "HeadLens", ring, dict(out=.010)) for y, z in eyes]
    if led: out += [LED(led, w, lift=.016)]
    if amber: out += [B(amber, "Indicator", lift=.014)]
    return out


def mouth(w0, z0, w1, z1, dz=.032, frame=None, m="Carbon"):
    """The middle intake: w0 wide at the bottom, w1 at the top."""
    P = [(-w0, z0), (w0, z0), (w1, z1), (-w1, z1)]; zc = (z0 + z1) / 2
    out = [BB([(y * 1.03, zc + (z - zc) * 1.12) for y, z in P], frame, "F", .005)] if frame else []
    return out + [BB(P, "Trim", "F", .010), M([(y * .97, zc + (z - zc) * .90) for y, z in P], m, dz, lift=.014)]


def side_in(y0, z0, y1, z1, blade=None):
    """Outer intakes, leaning outward."""
    d = (z1 - z0) * .25
    return [B([(y0, z0), (y1 - d, z0), (y1, z1), (y0 + d, z1)], "Trim", lift=.006)] + ([B([(y0 + (y1 - y0) * .45, z0 + .01), (y0 + (y1 - y0) * .55, z0 + .01), (y0 + (y1 - y0) * .72, z1 - .01), (y0 + (y1 - y0) * .62, z1 - .01)], blade, lift=.014)] if blade else [])


def tail(poly, led=None, w=.022, fill="TailLens", amber=None):
    cy = sum(p[0] for p in poly) / len(poly); cz = sum(p[1] for p in poly) / len(poly)
    out = [B(poly, "HeadBezel", "R", .005)]
    if fill: out += [B([(cy + (y - cy) * .92, cz + (z - cz) * .80) for y, z in poly], fill, "R", .010)]
    if led: out += [LED(led, w, "TailLens", "R", .015)]
    if amber: out += [B(amber, "Indicator", "R", .014)]
    return out


def bar(y, z, w=.020): return LED([(-y, z), (-y * .5, z), (0, z), (y * .5, z), (y, z)], w, "TailLens", "R", .014, mirror=False)
def under(w, z0, z1, m="Trim"): return BB([(-w, z0), (w, z0), (w * .92, z1), (-w * .92, z1)], m, "R", .006)
def skirt(g, z=None, w=.06, m="Trim"): return LINE([(g.ax - g.r - .10, z or g.gc + .07), (g.bx + g.r + .10, z or g.gc + .07)], w, m)
def crease(g, z0, z1, m="HeadBezel", w=.006): return ("side_line", z0, z1, g.ax - g.r - .10, g.bx + g.r + .12, m, w)
def poly(*p): return list(p)
