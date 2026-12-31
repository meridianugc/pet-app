"""The cars that fill the streets: sedan, taxi, police, vans, box truck, semi and bus, on the smooth legendlib bodies.
make.py builds them; parked.py turns any model into the light one-piece copy that stands in car parks."""
import math
import legendlib as L
from legendlib import rrect as rr, circle, box, cyl, hull, slab, tube, ribbon, patch, LITE
from autorow import B, BB, M, LED, PLATE

CARS = {}

# ------------------------------------------------------------------ parts only these cars have
def police_bar(c, x):
    z = c.zr(x) + .012
    box("BarFoot", (.10, 1.06, .035), (x, 0, z + .012), "Trim", bevel=.008)
    for n, m, s in (("SirenR", "SirenRed", 1), ("SirenB", "SirenBlue", -1)):
        o = box(n, (.27, .52, .095), (x, s * .30, z + .078), m, bevel=.030); L.smooth_sharp(o, 60)
    o = box("BarMid", (.25, .10, .085), (x, 0, z + .073), "HeadHousing", bevel=.018)

def push_bar(c):
    x = c.fx + .07
    for y in (.27, -.27): tube("PushPost", [(c.fx - .12, y, .34), (x, y, .36), (x + .01, y, .70), (x - .05, y, .80)], .024, "Trim", 8)
    for z in (.44, .70): tube("PushRail", [(c.fx - .10, .52, z), (x, .40, z), (x + .01, 0, z), (x, -.40, z), (c.fx - .10, -.52, z)], .021, "Trim", 8)

def taxi_sign(c, x):
    z = c.zr(x) + .004
    box("SignFoot", (.20, .52, .025), (x, 0, z + .012), "Trim", bevel=.006)
    P = [(x + a * f, b * f2, z + h) for h, f, f2 in ((.022, 1, 1), (.15, .55, .90)) for a in (-.10, .10) for b in (-.30, .30)]
    hull("TaxiSign", P, "Sign")

def checkers(c, z, xa, xb, s=.055):
    n = int((xa - xb) / s)
    for i in range(n):
        for r in range(2):
            if (i + r) % 2: continue
            x = xa - i * s
            if any((x - s / 2 - w) ** 2 + (z + r * s - c.WR) ** 2 < (c.s["wheels"]["arch"] + .06) ** 2 for w in c.wx): continue
            patch(c, 'S', [(x, z + r * s), (x, z + (r + 1) * s), (x - s, z + (r + 1) * s), (x - s, z + r * s)], "Stripe", True, .0025, .008, .2, "Check")

def duals(c, extra=(), width=.50):
    """The second wheel of each pair, and the axles the game doesn't turn by itself."""
    keep = c.s["wheels"].get("in", 0)
    for i, wx in enumerate(extra):
        for side in (1, -1): L.wheel(c, f"AxleW_{i}_{side}", wx, side)
    c.s["wheels"]["in"] = keep

def frame(c, x0, x1, z=.62, y=.40):
    for s in (1, -1): box("Rail", (x0 - x1, .09, .20), ((x0 + x1) / 2, s * y, z), "Trim")
    n = max(2, int((x0 - x1) / 1.1))
    for i in range(n + 1): box("Cross", (.09, y * 2, .12), (x1 + (x0 - x1) * i / n, 0, z), "Trim")

def flaps(c, x, y, w=.52, z=.12, h=.52):
    for s in (1, -1): box("Flap", (.02, w, h), (x, s * y, z + h / 2), "Trim")

def cargo(c, x0, x1, w, z0, z1, stripe=True, m="Accent", ribs=True, doors="roll", door_m="Accent", corner=.05):
    """A box body: rounded corner posts, panel seams, rub rails, marker lamps, and a roll or swing door."""
    o = box("CargoBox", (x0 - x1, w * 2, z1 - z0), ((x0 + x1) / 2, 0, (z0 + z1) / 2), m, bevel=corner); L.smooth_sharp(o, 40)
    X = (x0 + x1) / 2; LL = x0 - x1
    for s in (1, -1):
        box("RailLow", (LL - .02, .03, .11), (X, s * (w + .008), z0 + .05), "Rim", bevel=.006)
        box("RailTop", (LL - .06, .03, .07), (X, s * (w + .008), z1 - .055), "Rim", bevel=.006)
        if ribs:
            n = max(3, int(LL / (.62 if not LITE else 1.1)))
            for i in range(1, n): box("Rib", (.035, .014, z1 - z0 - .20), (x1 + LL * i / n, s * (w + .006), (z0 + z1) / 2), m)
        if stripe:
            box("Band", (LL - .30, .010, .30), (X, s * (w + .016), z0 + (z1 - z0) * .34), "Stripe")
            box("Band2", (LL - .30, .010, .06), (X, s * (w + .016), z0 + (z1 - z0) * .34 + .22), "Stripe")
        for i in range(3): box("SideLamp", (.09, .012, .035), (x0 - .15 - (LL - .3) * i / 2, s * (w + .026), z0 + .05), "Indicator" if i < 2 else "TailLens")
        box("CornerR", (.07, .05, z1 - z0 - .04), (x1 + .02, s * (w - .012), (z0 + z1) / 2), "Rim", bevel=.012)
    for y in (-.75, 0, .75):
        box("TopLampF", (.012, .10, .035), (x0 + .003, y * w, z1 - .07), "Indicator"); box("TopLampR", (.012, .10, .035), (x1 - .003, y * w, z1 - .05), "TailLens")
    H = z1 - z0 - .24; zc = (z0 + z1) / 2 - .02
    if doors == "roll":
        box("RollDoor", (.02, w * 2 - .16, H), (x1 - .004, 0, zc), door_m)
        for i in range(1, 7): box("RollSeam", (.006, w * 2 - .18, .012), (x1 - .015, 0, zc - H / 2 + H * i / 7), "HeadBezel")
        box("RollGrip", (.03, .24, .035), (x1 - .02, 0, zc - H / 2 + .12), "Chrome")
    else:
        for s in (1, -1):
            box("SwingDoor", (.025, w - .07, H + .04), (x1 - .006, s * (w / 2 - .015), zc), door_m, bevel=.008)
            for q in (.32, .68):
                cyl("LockBar", .016, H, (x1 - .034, s * w * q, zc), "Chrome", axis='Z', verts=8)
                box("LockGrip", (.03, .18, .03), (x1 - .045, s * (w * q - .07), zc - H * .22), "Chrome")
            for q in (-.36, 0, .36): box("Hinge", (.02, .12, .05), (x1 - .024, s * (w - .13), zc + H * q), "Chrome")

def tail_bar(c, x, w, z, plate=True):
    box("TailBar", (.10, w * 2, .13), (x, 0, z), "Trim", bevel=.015)
    for s in (1, -1):
        box("TailLampA", (.02, .20, .085), (x - .052, s * (w - .13), z), "TailLens"); box("TailLampB", (.02, .09, .085), (x - .052, s * (w - .30), z), "Indicator")
        box("UnderBar", (.07, .07, .30), (x + .02, s * .52, z - .20), "Trim")
    box("UnderBarX", (.09, w * 1.72, .10), (x, 0, z - .36), "Trim", bevel=.012)
    if plate: box("PlateT", (.012, .34, .16), (x - .053, 0, z), "Badge")

def stack(c, x, y, z0, z1, r=.075):
    for s in (1, -1):
        cyl("Stack", r, z1 - z0, (x, s * y, (z0 + z1) / 2), "Chrome", axis='Z', verts=16)
        cyl("StackShield", r * 1.45, (z1 - z0) * .42, (x, s * y, z0 + (z1 - z0) * .36), "Rim", axis='Z', verts=16)
        tube("StackTip", [(x, s * y, z1 - .02), (x, s * y, z1 + .06), (x - .07, s * y, z1 + .14)], r * .95, "Chrome", 14)

def tank(c, x, y, z, r, length):
    for s in (1, -1):
        o = cyl("FuelTank", r, length, (x, s * y, z), "Chrome", axis='X', verts=24); L.smooth_sharp(o, 40)
        for q in (-.30, .30): cyl("TankBand", r * 1.02, .05, (x + length * q, s * y, z), "Trim", axis='X', verts=24)
        for q in (.05, -.30): box("TankStep", (length * .7, .12, .03), (x, s * (y + r * .72), z + r * .55 + q), "Rim")

def big_mirrors(c, x, y, z, h=.42):
    for s in (1, -1):
        for q in (-.4, .4): tube("MirArm", [(x, s * (y - .06), z + h * q), (x + .06, s * (y + .20), z + h * q)], .011, "Trim", 6)
        o = box("Mirror", (.08, .19, h), (x + .05, s * (y + .24), z), "Trim", bevel=.03); L.smooth_sharp(o, 50)
        box("MirrorGlass", (.006, .15, h * .82), (x + .008, s * (y + .24), z), "Chrome")

def roof_lamps(c, x, w, n=5, m="Indicator"):
    for i in range(n):
        y = -w + 2 * w * i / (n - 1); o = box("CabLamp", (.13, .075, .045), (x, y, c.surf.hit('T', x, y)[0][0].z + .012), m, bevel=.014)

def visor(c, x, w, z):
    P = [(x + dx, y, z + dz) for y in (-w, 0, w) for dx, dz in ((0, 0), (.22 - .05 * abs(y / w), -.10), (.22 - .05 * abs(y / w), -.13), (0, -.04))]
    hull("SunVisor", P, "Paint")

def sleeper(c, x0, x1, w, z0, z1):
    """The bunk behind a semi's cab with the wind deflector on top."""
    o = box("Sleeper", (x0 - x1, w * 2, z1 - z0), ((x0 + x1) / 2, 0, (z0 + z1) / 2), "Paint", bevel=.09); L.smooth_sharp(o, 50)
    for s in (1, -1):
        box("BunkWindow", (.42, .014, .34), ((x0 + x1) / 2, s * (w + .002), z0 + (z1 - z0) * .66), "Glass"); box("BunkTrim", (.48, .010, .40), ((x0 + x1) / 2, s * (w + .000), z0 + (z1 - z0) * .66), "Trim")
        box("BunkDoor", (.50, .012, .46), ((x0 + x1) / 2 - .04, s * (w + .001), z0 + .32), "HeadBezel"); box("BunkDoorIn", (.485, .016, .445), ((x0 + x1) / 2 - .04, s * (w + .001), z0 + .32), "Paint")

def fairing(c, x0, x1, w, z0, z1):
    P = [(x0, y, z0) for y in (-w * .80, w * .80)] + [(x0 - .30, y, z0 + (z1 - z0) * .55) for y in (-w * .86, w * .86)] + [(x1 + .25, y, z1) for y in (-w * .80, w * .80)] + [(x1, y, z1 - .03) for y in (-w * .88, w * .88)] + [(x1, y, z0) for y in (-w * .97, w * .97)]
    o = hull("Fairing", P, "Paint"); L.smooth_sharp(o, 50)

def fifth_wheel(c, x, z):
    cyl("Fifth", .46, .06, (x, 0, z), "Trim", axis='Z', verts=20); box("FifthRamp", (.60, .50, .05), (x - .42, 0, z - .03), "Trim", rot=(0, -.12, 0))

def rear_fenders(c, xs, y, r, w=.56):
    for s in (1, -1):
        for x in xs:
            R = []
            for i in range(8):
                a = math.radians(25 + 130 * i / 7); R.append([(x + math.cos(a) * (r + .06), s * (y - w / 2), c.WR + math.sin(a) * (r + .06)), (x + math.cos(a) * (r + .06), s * (y + w / 2), c.WR + math.sin(a) * (r + .06)), (x + math.cos(a) * (r + .085), s * (y + w / 2), c.WR + math.sin(a) * (r + .085)), (x + math.cos(a) * (r + .085), s * (y - w / 2), c.WR + math.sin(a) * (r + .085))])
            L.loft("RearFender", R, ["Trim"])

def landing_gear(c, x, y=.55, z1=1.05):
    for s in (1, -1):
        box("LegOut", (.12, .12, .55), (x, s * y, z1 - .25), "Rim"); box("LegIn", (.09, .09, .50), (x, s * y, z1 - .62), "Rim"); box("LegFoot", (.24, .24, .03), (x, s * y, z1 - .87), "Trim")
    tube("LegCross", [(x, y, z1 - .30), (x, -y, z1 - .30)], .025, "Trim", 6)

def side_skirt(c, x0, x1, w, z0, z1):
    for s in (1, -1): box("Skirt", (x0 - x1, .025, z1 - z0), ((x0 + x1) / 2, s * (w - .03), (z0 + z1) / 2), "Rim", bevel=.008)

def bus_lamps(c, z, w):
    for front, x in ((1, None), (0, None)):
        for s in (1, -1):
            h = c.surf.hit('F' if front else 'R', s * w, z)[0]
            if h:
                for q, m in ((0, "TailLens"), (.20, "Indicator")): cyl("WarnLamp", .075, .05, (h[0].x + (.02 if front else -.02), s * (w - q), z), m, axis='X', verts=16)

def roof_hatch(c, x):
    z = c.zr(x); box("Hatch", (.62, .62, .06), (x, 0, z + .02), "Accent", bevel=.02)

for f in (police_bar, push_bar, taxi_sign, checkers, duals, frame, flaps, cargo, tail_bar, stack, tank, big_mirrors, roof_lamps, visor, sleeper, fairing, fifth_wheel, rear_fenders, landing_gear, side_skirt, bus_lamps, roof_hatch):
    setattr(L, f.__name__, f)

# ------------------------------------------------------------------ Maple sedan: the four-door everybody drives
_SEDAN = dict(cockpit=True, kit=False, doors=4, rear_seats=True, paint="#8E959E", paint_metal=.55, seat="#3A3B40", seat_accent="#55575E",
    top=[(2.42, .70), (2.35, .77), (1.95, .86), (1.42, .91), (.98, .955), (.2, .975), (-1.0, .99), (-1.7, 1.03), (-2.2, 1.035), (-2.42, .99)],
    sh=[(2.42, .58), (1.95, .75), (1.42, .81), (.2, .86), (-1.4, .90), (-2.42, .86)],
    wid=[(2.42, .80), (2.2, .88), (1.5, .92), (.4, .915), (-1.4, .92), (-2.15, .895), (-2.42, .83)],
    bot=[(2.42, .24), (2.05, .19), (-2.0, .20), (-2.42, .36)],
    tuck=.06, low=.05, rs=.12, p=2.9, crown=.04, ff=(.022, .008, .44), rf=(.026, .008, .46), nose_r=.075, tail_r=.07, nose_bow=.20, tail_bow=.11, sharp=34,
    cab=dict(x0=1.06, x1=.24, xm=-.36, x2=-1.10, x3=-1.92, z=1.455, z1=1.42, z2=1.405, hb=.82, hr=.635, bow=.14, rr=.09, more=[(-1.55, 1.24)],
             win=dict(end=(-1.42, -1.66), pillars=[-.28, -1.20]), rail=.055, rear_side=.085),
    door=[(.92, -.24), (-.27, -1.12)], hood=(2.24, 1.04), trunk=(-1.96, -2.36, .70), handle_m="Chrome",
    wheels=dict(x=[1.42, -1.40], r=.335, width=.225, rim="ten", rim_color="#BFC3C8", caliper="#5A5D64", rim_size=.74))
_FACE = [
    BB([(-.46, .56), (.46, .56), (.50, .70), (-.50, .70)]), M([(-.44, .57), (.44, .57), (.48, .69), (-.48, .69)], "Chrome", .030), LED([(-.51, .708), (.51, .708)], .014, "Chrome", mirror=False),
    B([(.53, .60), (.74, .62), (.82, .74), (.76, .765), (.54, .72)]), B([(.545, .612), (.735, .632), (.80, .737), (.752, .752), (.555, .710)], "HeadHousing", lift=.009), ("lamp", "F", .625, .668, .036, "HeadLens", "Trim"), ("lamp", "F", .715, .690, .032, "HeadLens", "Trim"), LED([(.545, .604), (.74, .625), (.805, .735)], .012),
    BB([(-.60, .30), (.60, .30), (.66, .43), (-.66, .43)], "Trim"), M([(-.58, .31), (.58, .31), (.64, .42), (-.64, .42)], "Carbon", .030), B(rr(.70, .78, .33, .40, .015), "HeadLens", lift=.010), ("splitter", dict(out=.018, m="Trim"))]
_TAIL = [
    B([(.40, .76), (.76, .74), (.80, .90), (.60, .915), (.41, .89)], "HeadBezel", "R"), B([(.415, .772), (.75, .753), (.787, .89), (.60, .902), (.425, .878)], "TailLens", "R", .009), B(rr(.45, .60, .800, .832, .006), "HeadHousing", "R", .013), B(rr(.62, .73, .795, .827, .006), "Indicator", "R", .013),
    LED([(-.38, .885), (.38, .885)], .018, "Chrome", "R", .010, False), PLATE(.76), BB(rr(-.58, .58, .36, .47, .03), "Trim", "R"), B(rr(.62, .74, .42, .46, .01), "TailLens", "R", .010), ("tailpipe", .52, .32, .035), ("tailpipe", -.52, .32, .035)]
CARS["bl-sedan"] = dict(_SEDAN, details=_FACE + _TAIL + [("text", "R", "MAPLE", .24, .94, .040), ("window_trim",), ("mirrors", .84), ("antenna", -1.05), ("side_line", .36, .38, 1.0, -.95, "Chrome", .014)])

# Police cruiser: the same body in navy and white with a light bar, push bar, spotlights and steel wheels
CARS["bl-police"] = dict(_SEDAN, paint="#1E2A50", accent="#1E2A50", stripe="#F2F2F2", handle_m="Trim", side_stripe=False,
    wheels=dict(_SEDAN["wheels"], rim="five", rim_color="#2A2B30", rim_size=.70),
    details=_FACE + _TAIL + [
        ("patch", "S", [(.915, .87), (-1.115, .885), (-1.115, .34), (.895, .34)], "Stripe", dict(lift=.009, grid=.05, depth=.02)),
        *[("ribbon", "S", [(a, .87), (a + .012, .60), (a, .35)], .008, "HeadBezel", dict(lift=.012)) for a in (-.255,)], ("text", "S", "POLICE", .33, .60, .20, "Accent", dict(side=1, lift=.013)), ("text", "S", "POLICE", .33, .60, .20, "Accent", dict(side=-1, lift=.013)),
        ("text", "R", "POLICE", 0, .965, .055, "Stripe"), ("ribbon", "S", [(2.02, .60), (1.90, .60)], .05, "Stripe", dict(lift=.002)),
        ("police_bar", -.30), ("push_bar",), ("mirrors", .84, "Trim"), ("antenna", -1.05), ("lamp", "S", 0, 0, 0)])
CARS["bl-police"]["details"].pop()

# City taxi: yellow, checker band, lit roof sign
CARS["bl-taxi"] = dict(_SEDAN, paint="#F2B83A", paint_metal=.2, stripe="#16171B", sign="#FFF6D6", side_stripe=False, handle_m="Trim",
    wheels=dict(_SEDAN["wheels"], rim="five", rim_color="#9EA2A8", rim_size=.68),
    details=_FACE + _TAIL + [("checkers", .60, 1.96, -1.98), ("text", "S", "TAXI", -.72, .42, .13, "Stripe", dict(side=1)), ("text", "S", "TAXI", -.72, .42, .13, "Stripe", dict(side=-1)), ("taxi_sign", -.38), ("window_trim", "Trim"), ("mirrors", .84), ("antenna", -1.05)])

# Brook cargo van: high roof, sliding door, twin rear doors
CARS["bl-van"] = dict(cockpit=True, kit=False, rear_seats=False, paint="#E8E4DC", paint_metal=.1, seat="#3A3D45", seat_accent="#55575E", side_stripe=False,
    top=[(2.72, .94), (2.65, 1.02), (2.35, 1.12), (1.95, 1.19), (1.6, 1.24), (.6, 1.27), (-1.5, 1.27), (-2.72, 1.27)],
    sh=[(2.72, .80), (2.3, .98), (1.8, 1.05), (.4, 1.12), (-1.6, 1.13), (-2.72, 1.13)],
    wid=[(2.72, .86), (2.5, .95), (1.9, .985), (.4, .995), (-1.6, .995), (-2.5, .99), (-2.72, .96)],
    bot=[(2.72, .34), (2.3, .29), (-2.3, .32), (-2.72, .42)],
    tuck=.02, low=.04, rs=.045, p=4.0, crown=.025, ff=(.012, 0, .44), rf=(.008, 0, .46), nose_r=.08, tail_r=.03, nose_bow=.17, tail_bow=.015, sharp=30,
    cab=dict(x0=1.98, x1=1.05, xm=-.40, x2=-2.55, x3=-2.70, z=2.36, z1=2.24, z2=2.34, hb=.965, hr=.845, bow=.13, bow2=.012, rr=.12, glass_curve=.03, more=[(.55, 2.33), (-1.6, 2.36)], sink=.03,
             win=dict(end=(.36, .36), pillars=[], a=.15), rail=.34, rear_side=.16, rear_in=.12, rear_up=.0, header2=.02, no_rear=True),
    interior_x=(1.80, .30), door=[(1.70, .34)], hood=(2.52, 1.98), hood_w=.74, trunk=None,
    wheels=dict(x=[1.78, -1.68], r=.355, width=.235, rim="five", rim_color="#A9ADB3", caliper="#5A5D64", rim_size=.66),
    details=[
        BB([(-.58, .78), (.58, .78), (.54, .96), (-.54, .96)], "Trim"), M([(-.56, .79), (.56, .79), (.52, .95), (-.52, .95)], "HeadBezel", .036), ("ribbon", "F", [(-.55, .872), (.55, .872)], .022, "Chrome", dict(mirror=False, lift=.016)),
        B([(.60, .77), (.84, .80), (.88, 1.05), (.80, 1.08), (.62, .96)]), B([(.612, .785), (.828, .812), (.865, 1.04), (.80, 1.062), (.632, .95)], "HeadHousing", lift=.009), ("lamp", "F", .74, .885, .052, "HeadLens", "Trim"), B([(.73, .97), (.85, 1.0), (.862, 1.035), (.80, 1.05)], "Indicator", lift=.012),
        ("bumper", True, .53, .28, .04), BB(rr(-.50, .50, .43, .53, .03), "HeadBezel", "F", .060), B(rr(.62, .74, .46, .52, .02), "HeadLens", lift=.060),
        ("ribbon", "S", [(.30, 1.28), (.30, 2.16), (.26, 2.20), (-.78, 2.20), (-.82, 2.16), (-.82, .48), (-.78, .44), (.26, .44), (.30, .48), (.30, 1.28)], .010, "HeadBezel", dict(lift=.0015)), ("ribbon", "S", [(-.84, 1.36), (-2.40, 1.36)], .040, "Trim", dict(lift=.004)), ("ribbon", "S", [(.20, 1.16), (.08, 1.16)], .026, "Trim", dict(lift=.012)),
        ("side_line", .62, .62, 2.25, -2.62, "Trim", .10),
        ("ribbon", "R", [(0, .60), (0, 2.22)], .012, "HeadBezel", dict(mirror=False, lift=.002)), ("ribbon", "R", [(.80, 2.16), (.86, 1.4), (.86, .62), (0, .60)], .010, "HeadBezel", dict(lift=.002)),
        B(rr(.10, .72, 1.42, 2.04, .05), "Trim", "R", .004), B(rr(.115, .705, 1.435, 2.025, .045), "Glass", "R", .009), B(rr(.885, .955, 1.02, 1.52, .015), "HeadBezel", "R"), B(rr(.890, .950, 1.27, 1.51, .012), "TailLens", "R", .010), B(rr(.890, .950, 1.16, 1.26, .008), "Indicator", "R", .010), B(rr(.890, .950, 1.03, 1.15, .008), "HeadHousing", "R", .010),
        ("bumper", False, .50, .20, .06), BB(rr(-.24, .24, .80, .93, .012), "Trim", "R"), ("ribbon", "R", [(-.05, 1.10), (-.05, 1.28)], .035, "Trim", dict(mirror=False, lift=.014)),
        *[("ribbon", "R", [(.84, z), (.84, z + .10)], .035, "Trim", dict(lift=.010)) for z in (.78, 1.36, 1.98)],
        ("big_mirrors", 1.58, .98, 1.44, .30), ("antenna", .7), ("tailpipe", -.6, .36, .035)])

# Box truck: the hauler's cab in front of a real cargo box on a frame
CARS["bl-delivery"] = dict(cockpit=True, kit=False, paint="#E8E4DC", paint_metal=.1, stripe="#2D6CDF", accent="#F4F2EC", side_stripe=False, seat="#3A3D45", seat_accent="#55575E",
    top=[(3.05, 1.02), (2.98, 1.11), (2.6, 1.22), (2.2, 1.28), (1.7, 1.33), (1.0, 1.35), (.62, 1.35), (.50, .86), (.3, .80), (-1.5, .80), (-3.15, .80)],
    sh=[(3.05, .88), (2.6, 1.08), (2.2, 1.14), (.62, 1.20), (.50, .76), (-3.15, .72)],
    wid=[(3.05, .90), (2.8, .98), (2.1, 1.01), (.64, 1.01), (.52, .60), (.3, .46), (-3.15, .46)],
    bot=[(3.05, .46), (2.6, .42), (.62, .46), (.4, .54), (-3.15, .54)],
    tuck=.03, low=.04, rs=.06, p=3.8, crown=.03, ff=(.03, 0, .46), rf=(0, 0, .01), nose_r=.06, tail_r=.02, nose_bow=.12, tail_bow=.0, sharp=28, lip=.022,
    cab=dict(x0=1.78, x1=1.20, xm=.90, x2=.72, x3=.60, z=2.12, z1=2.08, z2=2.11, hb=.955, hr=.83, bow=.10, bow2=.01, rr=.10, glass_curve=.015, sink=.03,
             win=dict(end=(.84, .84), pillars=[]), rail=.09, no_rear=True),
    interior_x=(1.66, .66), door=(1.56, .78), hood=(2.84, 1.76), trunk=None,
    wheels=dict(x=[2.15, -1.95], r=.415, width=.25, width2=.46, rim="five", rim_color="#C9CCD1", caliper="#2A2B30", rim_size=.62, **{"in": 0}),
    details=[
        BB(rr(-.56, .56, .70, 1.00, .04), "Trim"), M(rr(-.54, .54, .72, .98, .03), "Rim", .05, dy=None), BB(rr(-.60, .60, 1.005, 1.045, .015), "Chrome", "F", .010),
        B(rr(.62, .88, .74, 1.00, .03)), B(rr(.635, .865, .755, .985, .02), "HeadHousing", lift=.009), ("lamp", "F", .75, .895, .062, "HeadLens", "Chrome"), B(rr(.64, .86, .762, .815, .01), "Indicator", lift=.012),
        ("bumper", True, .57, .22, .055, "Rim"), B(rr(.50, .64, .54, .60, .015), "HeadLens", lift=.07), ("big_mirrors", 1.52, 1.00, 1.56, .36), ("steps", 1.45, .75, .47),
        ("roof_lamps", 1.12, .52, 3), ("frame", .4, -3.15, .68, .42), ("cargo", .52, -3.28, 1.13, .96, 3.05), ("flaps", -2.50, .86), ("tail_bar", -3.28, 1.02, .84), ("tank", .05, .84, .60, .20, .62), ("tailpipe", -.40, .52, .04)])

# Highway tractor, and the same tractor with its trailer (bl-semi)
_RIG = dict(cockpit=True, kit=False, paint="#B3202A", paint_metal=.4, stripe="#F2F2F2", accent="#EDEBE5", side_stripe=False, seat="#3A3D45", seat_accent="#55575E",
    top=[(3.90, 1.30), (3.82, 1.42), (3.3, 1.62), (2.8, 1.70), (2.2, 1.76), (1.4, 1.78), (.62, 1.78), (.50, .96), (.3, .88), (-3.0, .88)],
    sh=[(3.90, 1.10), (3.3, 1.44), (2.8, 1.52), (.62, 1.60), (.50, .84), (-3.0, .80)],
    wid=[(3.90, .82), (3.6, .98), (2.9, 1.06), (2.2, 1.10), (.64, 1.10), (.52, .62), (.3, .46), (-3.0, .46)],
    bot=[(3.90, .62), (3.3, .58), (.62, .62), (.4, .60), (-3.0, .60)],
    tuck=.05, low=.05, rs=.16, p=2.9, crown=.05, ff=(.10, 0, .52), rf=(0, 0, .01), nose_r=.09, tail_r=.02, nose_bow=.22, tail_bow=.0, sharp=32,
    cab=dict(x0=2.10, x1=1.62, xm=1.25, x2=.80, x3=.62, z=2.72, z1=2.66, z2=2.70, hb=1.05, hr=.92, bow=.14, bow2=.01, rr=.11, glass_curve=.015, sink=.03,
             win=dict(end=(1.0, 1.0), pillars=[]), rail=.11, no_rear=True),
    interior_x=(1.94, .74), door=(1.86, .94), hood=(3.66, 2.12), trunk=None, handle_m="Chrome",
    wheels=dict(x=[2.95, -1.35], r=.51, width=.28, width2=.56, rim="ten", rim_color="#D4D7DC", caliper="#2A2B30", rim_size=.56, **{"in": 0}))
_TRACTOR = [
    BB([(-.50, .80), (.50, .80), (.46, 1.42), (-.46, 1.42)], "Chrome", "F", .010), BB([(-.46, .84), (.46, .84), (.42, 1.38), (-.42, 1.38)], "Trim", "F", .016), M([(-.46, .84), (.46, .84), (.42, 1.38), (-.42, 1.38)], "Chrome", .062, lift=.022), ("ribbon", "F", [(0, .84), (0, 1.38)], .03, "Chrome", dict(mirror=False, lift=.026)),
    B([(.55, .93), (.75, .93), (.77, 1.12), (.56, 1.13)]), B([(.562, .944), (.738, .944), (.757, 1.107), (.573, 1.116)], "HeadHousing", lift=.009), ("lamp", "F", .665, 1.055, .046, "HeadLens", "Chrome"), B([(.57, .95), (.735, .95), (.74, .985), (.573, .985)], "Indicator", lift=.012),
    ("bumper", True, .74, .30, .07, "Chrome"), B(rr(.42, .60, .70, .78, .02), "HeadLens", lift=.085),
    ("roof_lamps", 1.58, .66, 5), ("visor", 1.78, .84, 2.66), ("sleeper", .74, -.28, 1.12, .96, 2.86), ("fairing", 1.28, -.26, 1.10, 2.72, 3.50), ("big_mirrors", 1.90, 1.12, 2.06, .52),
    ("steps", 1.80, .98, .56, "Chrome"), ("tank", .22, .90, .66, .29, 1.25), ("stack", -.42, .98, 1.0, 3.30), ("frame", .4, -3.0, .74, .42), ("duals", (-2.50,)), ("fifth_wheel", -1.95, 1.06)]
CARS["bl-tractor"] = dict(_RIG, details=_TRACTOR + [("rear_fenders", (-1.35, -2.50), .88, .51), ("tail_bar", -3.02, .60, .78), ("flaps", -3.04, .82)])
CARS["bl-semi"] = dict(_RIG, wheels=dict(_RIG["wheels"]), details=_TRACTOR + [("cargo", -.72, -9.70, 1.27, 1.16, 4.02, True, "Accent", True, "swing"), ("side_skirt", -4.5, -6.5, 1.22, .55, 1.15), ("landing_gear", -4.0), ("frame", -6.3, -9.65, 1.02, .52), ("duals", (-7.45, -8.65)), ("flaps", -9.30, .82), ("tail_bar", -9.71, 1.16, 1.02)])

# Bus: a conventional school-bus body, painted for whoever runs it
CARS["bl-bus"] = dict(cockpit=True, kit=False, rear_seats=True, paint="#E9A71E", paint_metal=.1, stripe="#16171B", accent="#F2F0EA", side_stripe=False, seat="#3E4A3A", seat_accent="#3E4A3A",
    top=[(4.85, 1.24), (4.78, 1.34), (4.3, 1.47), (3.9, 1.52), (3.4, 1.56), (2.5, 1.58), (-2.5, 1.58), (-4.85, 1.58)],
    sh=[(4.85, 1.08), (4.3, 1.33), (3.4, 1.42), (-4.85, 1.45)],
    wid=[(4.85, .86), (4.5, 1.0), (3.9, 1.06), (3.35, 1.14), (3.0, 1.20), (-4.4, 1.20), (-4.85, 1.16)],
    bot=[(4.85, .62), (4.3, .56), (3.0, .55), (-4.3, .55), (-4.85, .66)],
    tuck=.02, low=.02, rs=.05, p=4.0, crown=.03, ff=(.06, 0, .50), rf=(0, 0, .01), nose_r=.07, tail_r=.03, nose_bow=.14, tail_bow=.02, sharp=30,
    cab=dict(x0=3.52, x1=2.98, xm=.4, x2=-4.60, x3=-4.82, z=2.94, z1=2.86, z2=2.92, hb=1.17, hr=1.06, bow=.10, bow2=.015, rr=.20, glass_curve=.015, more=[(2.3, 2.93), (-3.0, 2.94)], sink=.03,
             win=dict(end=(-4.42, -4.42), pillars=[2.36, 1.62, .88, .14, -.60, -1.34, -2.08, -2.82, -3.56], pw=.09, lift=.10), rail=.42, rear_side=.20, rear_in=.10, header2=.30),
    interior_x=(3.36, -4.6), door=None, hood=(4.62, 3.54), trunk=None,
    wheels=dict(x=[3.72, -2.85], r=.47, width=.27, width2=.54, rim="five", rim_color="#D8D9DB", caliper="#2A2B30", rim_size=.56),
    details=[
        BB(rr(-.50, .50, .84, 1.24, .04), "Trim"), M(rr(-.48, .48, .86, 1.22, .03), "HeadBezel", .05), B(rr(.56, .80, .92, 1.14, .03)), ("lamp", "F", .68, 1.03, .080, "HeadLens", "Chrome"), B(rr(.58, .78, .84, .90, .012), "Indicator", lift=.010),
        ("bumper", True, .70, .24, .06, "Trim"), ("bumper", False, .74, .24, .06, "Trim"), *[("side_line", z, z, 3.15, -4.75, "Stripe", .045) for z in (.80, 1.12, 1.44)],
        ("ribbon", "S", [(3.22, 2.30), (3.22, .66), (2.46, .66), (2.46, 2.30)], .012, "HeadBezel", dict(lift=.002)),
        *[("ribbon", "S", [(3.1, z), (-4.7, z)], .016, "Stripe", dict(lift=.004)) for z in (2.60,)], ("bus_lamps", 2.66, .92), ("roof_hatch", 1.4), ("roof_hatch", -2.6), ("big_mirrors", 3.32, 1.16, 1.98, .40),
        ("ribbon", "R", [(.42, 1.62), (.42, .92), (-.42, .92), (-.42, 1.62)], .012, "HeadBezel", dict(mirror=False, lift=.002)), B(rr(.10, .84, 1.86, 2.52, .06), "Trim", "R", .004), B(rr(.12, .82, 1.88, 2.50, .05), "Glass", "R", .010), B(rr(.70, .92, 1.14, 1.36, .02), "HeadBezel", "R"), B(rr(.715, .905, 1.155, 1.345, .02), "TailLens", "R", .010), B(rr(.94, 1.08, 1.14, 1.36, .02), "Indicator", "R", .008), BB(rr(-.24, .24, 1.0, 1.12, .01), "Trim", "R"), ("tailpipe", -.8, .60, .05)])
