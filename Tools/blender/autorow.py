"""The cars sold at Row Motors on Auto Row, built with legendlib (its docstring explains the fields).
Made-up brands are original designs; the Mustang, STI, 370Z and 720S follow the real cars."""
from legendlib import rrect as rr, circle

CARS = {}
def B(poly, m="HeadBezel", pl="F", lift=.004, **k): return ("patch", pl, poly, m, dict(dict(lift=lift, grid=.035), **k))
def BB(poly, m="HeadBezel", pl="F", lift=.004, **k): return ("patch", pl, poly, m, dict(dict(lift=lift, mirror=False, grid=.035), **k))
def M(poly, m="Carbon", dz=.03, pl="F", **k): return ("mesh_fill", pl, poly, m, dict(mirror=False, dz=dz, **k))
def LED(path, w=.014, m="HeadLens", pl="F", lift=.012, mirror=True): return ("ribbon", pl, path, w, m, dict(lift=lift, mirror=mirror))
PLATE = lambda z: BB(rr(-.24, .24, z - .065, z + .065, .012), "Trim", "R")

# ------------------------------------------------------------------ everyday cars
# Brook Wagon: an honest square-shouldered estate with roof rails and fat bumpers
CARS["bl-wagon"] = dict(cockpit=True, doors=4, rear_seats=True, paint="#B8A88E", paint_metal=.35, seat="#5A4632", seat_accent="#8A6E50", interior="#2A241E",
    top=[(2.36, .72), (2.30, .79), (1.9, .85), (1.40, .88), (.95, .92), (.2, .94), (-1.0, .95), (-2.0, .96), (-2.38, .95)],
    sh=[(2.36, .62), (1.9, .75), (1.40, .80), (.2, .84), (-1.4, .86), (-2.38, .85)],
    wid=[(2.36, .80), (2.15, .86), (1.5, .885), (.4, .885), (-1.4, .885), (-2.2, .87), (-2.38, .84)],
    bot=[(2.36, .28), (2.0, .23), (-2.0, .24), (-2.38, .36)],
    tuck=.045, low=.04, rs=.075, p=3.8, crown=.03, ff=(.015, 0, .42), rf=(.015, 0, .45), nose_r=.05, tail_r=.05, nose_bow=.09, tail_bow=.05, sharp=28,
    cab=dict(x0=.98, x1=.26, xm=-.5, x2=-2.02, x3=-2.29, z=1.46, z1=1.42, z2=1.40, hb=.80, hr=.665, bow=.09, rr=.07, glass_curve=.015, more=[(-1.4, 1.45)],
             win=dict(end=(-1.98, -2.10), pillars=[-.24, -1.10]), rail=.06, rear_side=.075, rear_in=.12),
    door=[(.84, -.22), (-.23, -1.05)], hood=(2.20, .96), trunk=None, handle_m="Chrome",
    wheels=dict(x=[1.40, -1.40], r=.325, width=.215, rim="ten", rim_color="#BFC3C8", caliper="#5A5D64", rim_size=.70),
    details=[
        BB(rr(-.80, .80, .60, .765, .02)), M(rr(-.42, .42, .615, .75, .015), "Chrome", .022), ("ribbon", "F", [(-.30, .625), (.30, .745)], .018, "Chrome", dict(mirror=False, lift=.016)),
        B(rr(.45, .69, .615, .75, .018), "HeadHousing", lift=.009), B(rr(.70, .785, .615, .75, .012), "Indicator", lift=.010), ("lamp", "F", .515, .683, .048, "HeadLens", "Chrome"), ("lamp", "F", .63, .683, .048, "HeadLens", "Chrome"),
        ("bumper", True, .46, .17), ("ribbon", "F", [(-.60, .48), (.60, .48)], .014, "Chrome", dict(mirror=False, lift=.062)), BB(rr(-.45, .45, .29, .355, .02), "Trim"), B(rr(.55, .70, .29, .35, .015), "HeadHousing"),
        ("bumper", False, .48, .17), ("tailgate", .60, .93, .70), B(rr(.715, .805, .60, .875, .015), "TailLens", "R", .010), B(rr(.720, .800, .74, .79, .006), "Indicator", "R", .015), B(rr(.720, .800, .62, .67, .006), "HeadHousing", "R", .015),
        PLATE(.72), ("text", "R", "BROOK", .50, .88, .042), ("rear_wiper", 1.03, -.1, .36), ("tailpipe", -.50, .28, .032),
        ("side_line", .585, .595, 2.2, -2.25, "Trim", .045), ("side_line", .585, .595, 2.2, -2.25, "Chrome", .010), ("window_trim",), ("roof_rails", .02, -1.95, .60, "Chrome", (-.35, -1.35)), ("mirrors", .74, "Trim"), ("antenna", -1.75),
        B(rr(1.05, 1.13, .66, .69, .01), "Indicator", "S", .008),
    ])

# Vela Hatch GT: hot hatch, red, honeycomb nose with a red pinstripe
CARS["bl-hatch"] = dict(cockpit=True, rear_seats=True, paint="#D9443A", paint_metal=.4, seat="#1A1A1D", seat_accent="#B3202A",
    top=[(2.08, .66), (2.02, .73), (1.7, .83), (1.29, .88), (.90, .93), (.2, .95), (-.9, .97), (-1.6, .99), (-2.05, .98)],
    sh=[(2.08, .56), (1.7, .71), (1.29, .77), (.2, .82), (-1.29, .87), (-2.05, .86)],
    wid=[(2.08, .76), (1.88, .84), (1.3, .885), (.4, .875), (-.6, .88), (-1.3, .895), (-1.9, .86), (-2.05, .80)],
    bot=[(2.08, .20), (1.8, .17), (-1.7, .19), (-2.05, .32)],
    tuck=.055, low=.05, rs=.13, p=2.8, crown=.04, ff=(.03, .01, .40), rf=(.035, .01, .42), nose_r=.09, tail_r=.08, nose_bow=.18, tail_bow=.10,
    cab=dict(x0=.94, x1=.18, xm=-.35, x2=-1.42, x3=-1.93, z=1.43, z1=1.395, z2=1.36, hb=.80, hr=.63, bow=.13, rr=.09, more=[(-1.0, 1.405)],
             win=dict(end=(-1.32, -1.50), pillars=[-.52]), rail=.065, rear_side=.10, rear_in=.10),
    door=(.78, -.48), hood=(1.90, .92), trunk=None, handle_z=.80,
    wheels=dict(x=[1.29, -1.29], r=.33, width=.235, rim="blade", rim_color="#2A2B30", caliper="#C41E1A", rim_size=.77),
    details=[
        BB([(-.44, .60), (.44, .60), (.44, .67), (-.44, .67)]), M(rr(-.42, .42, .605, .665, .01), "Carbon", .02, dy=.04), LED([(-.43, .598), (.43, .598)], .010, "Caliper", mirror=False),
        B([(.42, .595), (.66, .60), (.76, .69), (.66, .705), (.43, .675)]), B([(.44, .607), (.65, .612), (.74, .685), (.65, .694), (.45, .665)], "HeadHousing", lift=.009), ("lamp", "F", .61, .65, .034, "HeadLens", "Trim"), ("lamp", "F", .51, .638, .028, "HeadLens", "Trim"), LED([(.45, .604), (.65, .609), (.745, .690)], .010),
        BB([(-.62, .24), (.62, .24), (.70, .43), (-.70, .43)], "Trim"), M([(-.60, .25), (.60, .25), (.68, .42), (-.68, .42)], "Carbon", .026, dy=.05), B(circle(.585, .335, .045), "HeadBezel", lift=.016), ("lamp", "F", .585, .335, .032, "HeadLens", None), ("splitter", dict(out=.03)),
        ("text", "F", "GT", .32, .636, .045), ("ribbon", "S", [(.80, .235), (-.80, .235)], .05, "Trim", dict(lift=.012)),
        B([(.46, .74), (.79, .72), (.80, .86), (.66, .89), (.47, .86)], "HeadBezel", "R"), B([(.475, .75), (.78, .732), (.788, .852), (.655, .878), (.485, .85)], "TailLens", "R", .009), LED([(.50, .80), (.76, .79)], .022, "HeadBezel", "R", .013), B(rr(.50, .60, .755, .778, .006), "Indicator", "R", .013),
        ("tailgate", .56, .92, .66, False), ("text", "R", "GT", -.30, .82, .055), ("lamp", "R", 0, .83, .045, "Chrome", "Trim", dict(mirror=False, out=.006)), PLATE(.68), BB(rr(-.52, .52, .30, .44, .03), "Trim", "R"), ("exhaust", [.46], .33, .045), ("diffuser", dict(w=.40, fins=5)), ("rear_wiper", 1.06, -.1, .34),
        ("roof_spoiler", -1.36, .58), ("antenna", -1.15), ("mirrors", .72),
    ])

# Kestrel Ridge SUV: upright trail-ready family 4x4, navy with black cladding
CARS["bl-suv"] = dict(cockpit=True, doors=4, rear_seats=True, paint="#2F4F6F", paint_metal=.5, seat="#2A2B30", seat_accent="#8A6E50",
    top=[(2.30, .98), (2.25, 1.04), (1.9, 1.09), (1.42, 1.11), (.95, 1.13), (.2, 1.14), (-1.4, 1.16), (-2.31, 1.15)],
    sh=[(2.30, .88), (1.9, .98), (1.42, 1.01), (.2, 1.03), (-1.4, 1.05), (-2.31, 1.04)],
    wid=[(2.30, .84), (2.1, .905), (1.4, .925), (.4, .92), (-1.4, .925), (-2.1, .91), (-2.31, .87)],
    bot=[(2.30, .40), (1.95, .34), (-1.9, .35), (-2.31, .47)],
    tuck=.05, low=.05, rs=.085, p=3.6, crown=.03, ff=(.035, .0, .44), rf=(.035, .0, .46), nose_r=.055, tail_r=.05, nose_bow=.11, tail_bow=.05, sharp=28,
    cab=dict(x0=1.0, x1=.36, xm=-.5, x2=-2.02, x3=-2.24, z=1.76, z1=1.72, z2=1.71, hb=.84, hr=.70, bow=.09, rr=.08, glass_curve=.015, more=[(-1.4, 1.755)],
             win=dict(end=(-1.96, -2.06), pillars=[-.24, -1.12]), rail=.07, rear_side=.085, rear_in=.12),
    door=[(.86, -.22), (-.23, -1.05)], hood=(2.12, .98), trunk=None,
    wheels=dict(x=[1.42, -1.40], r=.385, width=.265, rim="split5", rim_color="#8F949C", caliper="#2A2B30", rim_size=.68),
    details=[
        BB(rr(-.80, .80, .80, .985, .035)), *[BB(rr(-.40 + i * .118, -.31 + i * .118, .825, .965, .012), "Trim", "F", .012) for i in range(7)], *[BB(rr(-.312 + i * .118, -.288 + i * .118, .82, .97, .006), "Chrome", "F", .016) for i in range(6)],
        ("lamp", "F", .60, .893, .080, "HeadLens", "Chrome", dict(out=.014, inner="HeadHousing")), B(rr(.715, .785, .82, .965, .012), "Indicator", lift=.010),
        ("bumper", True, .62, .22), BB(rr(-.78, .78, .43, .53, .03), "Trim", "F", .012), BB(rr(-.42, .42, .575, .665, .02), "HeadBezel", "F", .064), ("ribbon", "F", [(-.34, .48), (.34, .48)], .09, "Rim", dict(mirror=False, lift=.02)), ("tow_hooks", .50, .56), B(circle(.66, .63, .042), "HeadHousing", lift=.060),
        ("cladding", .56), ("steps", .88, -.88, .40), ("roof_rails", .10, -1.98, .62, "Trim", (-.30, -1.45)),
        ("bumper", False, .62, .20), BB(rr(-.76, .76, .49, .54, .02), "Trim", "R", .012), ("tailgate", .74, 1.12, .70), B(rr(.735, .845, .80, 1.075, .02), "HeadBezel", "R"), B(rr(.746, .834, .93, 1.062, .012), "TailLens", "R", .010), B(rr(.746, .834, .865, .92, .008), "Indicator", "R", .010), B(rr(.746, .834, .815, .857, .008), "HeadHousing", "R", .010),
        PLATE(.86), ("text", "R", "KESTREL", 0, 1.04, .05), ("rear_wiper", 1.22, -.1, .36), ("tailpipe", .52, .42, .04), ("window_trim", "Trim"), ("mirrors", .78, "Trim"), ("antenna", -1.75), ("vents", "S", 1.0, .86, .84, .94, 3),
    ])

# Arden Luxe: long black luxury SUV with a waterfall chrome grille and light-blade tail
CARS["bl-luxe"] = dict(cockpit=True, doors=4, rear_seats=True, paint="#1E1E24", paint_metal=.7, seat="#C9B79C", seat_accent="#8A6A4A", interior="#2A2420", accent="#8A6A4A",
    top=[(2.50, .98), (2.44, 1.05), (2.0, 1.12), (1.52, 1.14), (1.0, 1.16), (.2, 1.17), (-1.5, 1.18), (-2.48, 1.16)],
    sh=[(2.50, .86), (2.0, 1.00), (1.52, 1.03), (.2, 1.06), (-1.5, 1.07), (-2.48, 1.03)],
    wid=[(2.50, .86), (2.25, .94), (1.5, .965), (.4, .955), (-1.5, .97), (-2.25, .95), (-2.48, .90)],
    bot=[(2.50, .32), (2.1, .28), (-2.0, .29), (-2.48, .42)],
    tuck=.05, low=.05, rs=.11, p=3.1, crown=.035, ff=(.02, .005, .46), rf=(.03, .005, .50), nose_r=.07, tail_r=.07, nose_bow=.14, tail_bow=.08, sharp=32,
    cab=dict(x0=1.08, x1=.36, xm=-.5, x2=-2.0, x3=-2.36, z=1.77, z1=1.735, z2=1.69, hb=.87, hr=.71, bow=.12, rr=.09, more=[(-1.4, 1.745)],
             win=dict(end=(-1.98, -2.14), pillars=[-.24, -1.18]), rail=.065, rear_side=.10, rear_in=.12),
    door=[(.94, -.22), (-.23, -1.12)], hood=(2.32, 1.06), trunk=None, handle_m="Chrome", lip=.016,
    wheels=dict(x=[1.52, -1.50], r=.395, width=.285, rim="turbine", rim_color="#D4D7DC", caliper="#8A6A4A", rim_size=.80),
    details=[
        BB([(-.40, .56), (.40, .56), (.46, .74), (.43, 1.01), (-.43, 1.01), (-.46, .74)], "Chrome", "F", .010), BB([(-.375, .585), (.375, .585), (.43, .74), (.405, .985), (-.405, .985), (-.43, .74)], "Trim", "F", .016), *[BB(rr(-.374 + i * .044, -.352 + i * .044, .60 + abs(i - 8.5) * .004, .975, .004), "Chrome", "F", .024) for i in range(18)],
        B([(.50, .86), (.80, .88), (.84, .97), (.50, .95)]), *[B(rr(.525 + i * .072, .585 + i * .072, .875 + i * .004, .935 + i * .005, .008), "HeadLens", lift=.011) for i in range(4)], LED([(.50, .965), (.82, .985)], .010), LED([(.79, .84), (.80, .62)], .016),
        BB(rr(-.60, .60, .36, .47, .03), "Trim"), M(rr(-.60, .60, .36, .47, .03), "Chrome", .034), ("splitter", dict(out=.02, m="Chrome")),
        ("ribbon", "S", [(1.02, .40), (-1.0, .40)], .035, "Chrome", dict(lift=.014)), ("vents", "S", 1.02, .90, .70, .92, 1, "Chrome", True, dict(w=.026)), ("window_trim",), ("steps", .92, -.92, .34, "Chrome"), ("roof_rails", .05, -1.9, .63, "Chrome"),
        ("ribbon", "R", [(-.86, .985), (.86, .985)], .030, "TailLens", dict(mirror=False, lift=.012)), ("ribbon", "R", [(-.86, 1.012), (.86, 1.012)], .010, "Chrome", dict(mirror=False, lift=.012)), LED([(.84, .99), (.85, .78)], .030, "TailLens", "R"), B(rr(.70, .80, .92, .95, .008), "Indicator", "R", .010),
        ("tailgate", .62, 1.13, .76, False), ("text", "R", "ARDEN", 0, .92, .06), PLATE(.76), BB(rr(-.70, .70, .40, .52, .04), "Trim", "R"), B(rr(.44, .66, .42, .50, .025), "Chrome", "R", .02), B(rr(.455, .545, .43, .49, .02), "HeadBezel", "R", .026), B(rr(.555, .645, .43, .49, .02), "HeadBezel", "R", .026),
        ("roof_spoiler", -1.94, .62, .22), ("rear_wiper", 1.24, -.1, .36), ("mirrors", .86), ("antenna", -1.6),
    ])

# Torro Hauler: full-size regular-cab pickup with an open bed and chrome everywhere
CARS["bl-hauler"] = dict(cockpit=True, paint="#E8E4DC", paint_metal=.3, seat="#5A5D64", seat_accent="#3A3D45",
    top=[(2.72, 1.04), (2.66, 1.11), (2.2, 1.16), (1.75, 1.18), (1.2, 1.20), (.3, 1.20), (-.8, 1.20), (-2.0, 1.20), (-2.72, 1.20)],
    sh=[(2.72, .92), (2.2, 1.05), (1.75, 1.08), (.3, 1.09), (-1.6, 1.10), (-2.72, 1.10)],
    wid=[(2.72, .88), (2.5, .945), (1.7, .965), (.4, .955), (-1.6, .965), (-2.6, .95), (-2.72, .93)],
    bot=[(2.72, .46), (2.3, .40), (-2.3, .42), (-2.72, .52)],
    tuck=.045, low=.05, rs=.07, p=3.8, crown=.025, ff=(.03, .0, .46), rf=(.03, .0, .48), nose_r=.055, tail_r=.03, nose_bow=.09, tail_bow=.02, sharp=28,
    cab=dict(x0=1.22, x1=.56, xm=.10, x2=-.50, x3=-.72, z=1.86, z1=1.825, z2=1.82, hb=.865, hr=.72, bow=.09, bow2=.02, rr=.085, glass_curve=.015,
             win=dict(end=(-.44, -.50), pillars=[]), rail=.07, rear_side=.13, rear_in=.12),
    interior_x=(1.12, -.62), door=(1.08, -.52), hood=(2.52, 1.20), trunk=None, handle_m="Chrome",
    wheels=dict(x=[1.75, -1.62], r=.40, width=.27, rim="five", rim_color="#D4D7DC", caliper="#2A2B30", rim_size=.66),
    details=[
        BB(rr(-.56, .56, .74, 1.05, .05), "Chrome", "F", .010), BB(rr(-.52, .52, .775, 1.015, .035), "Trim", "F", .018), M(rr(-.52, .52, .775, 1.015, .035), "Disc", .03, dy=.05, lift=.020), ("ribbon", "F", [(-.52, .895), (.52, .895)], .05, "Chrome", dict(mirror=False, lift=.030)), ("text", "F", "TORRO", 0, .897, .040, "Trim"),
        B(rr(.60, .86, .76, 1.03, .03)), B(rr(.615, .845, .905, 1.015, .015), "HeadHousing", lift=.010), ("lamp", "F", .69, .96, .042, "HeadLens", "Chrome"), ("lamp", "F", .785, .96, .038, "HeadLens", "Chrome"), B(rr(.615, .845, .855, .893, .01), "Indicator", lift=.011), B(rr(.615, .845, .775, .842, .01), "HeadHousing", lift=.011),
        ("bumper", True, .60, .22, .055, "Chrome"), BB(rr(-.34, .34, .555, .64, .02), "Trim", "F", .072), B(rr(.56, .72, .565, .635, .015), "HeadLens", lift=.074), ("tow_hooks", .44, .475, "Trim"),
        ("truck_bed", -.84, -2.64, .80, .76), ("tailgate", .72, 1.18, .76), ("text", "R", "TORRO", 0, .92, .13, "Chrome"), B(rr(.80, .895, .80, 1.12, .02), "HeadBezel", "R"), B(rr(.810, .885, .955, 1.108, .012), "TailLens", "R", .010), B(rr(.810, .885, .89, .945, .008), "HeadHousing", "R", .010), B(rr(.810, .885, .815, .88, .008), "TailLens", "R", .010),
        ("bumper", False, .60, .18, .07, "Chrome"), BB(rr(-.20, .20, .555, .65, .01), "Trim", "R", .085), ("tailpipe", -.62, .44, .045), ("ribbon", "S", [(-.775, 1.17), (-.775, .50)], .012, "HeadBezel", dict(lift=.002)),
        ("steps", 1.02, -.62, .40, "Chrome"), ("side_line", .70, .70, 1.25, -1.15, "Chrome", .022), ("window_trim",), ("mirrors", 1.0, "Chrome", dict(out=.17)), ("text", "S", "V8", 1.16, .92, .06, "Chrome", dict(side=1)), ("text", "S", "V8", 1.16, .92, .06, "Chrome", dict(side=-1)), ("ribbon", "S", [(-2.20, .92), (-2.36, .92), (-2.36, 1.04), (-2.20, 1.04), (-2.20, .92)], .007, "HeadBezel", dict(lift=.0015)),
    ])

# Torro Trail: the same truck lifted for the dunes: bull bar, snorkel, light bar, spare in the bed
CARS["bl-trail"] = dict(cockpit=True, paint="#3E6E4C", paint_metal=.35, seat="#3A3D45", seat_accent="#8A6E50",
    top=[(2.46, 1.10), (2.40, 1.17), (2.0, 1.22), (1.58, 1.24), (1.1, 1.25), (.3, 1.25), (-.7, 1.25), (-2.0, 1.25), (-2.46, 1.25)],
    sh=[(2.46, .99), (2.0, 1.11), (1.58, 1.14), (.3, 1.15), (-1.45, 1.16), (-2.46, 1.15)],
    wid=[(2.46, .84), (2.25, .905), (1.6, .93), (.4, .92), (-1.45, .93), (-2.35, .915), (-2.46, .89)],
    bot=[(2.46, .66), (2.1, .57), (-2.0, .58), (-2.46, .70)],
    tuck=.04, low=.045, rs=.06, p=4.0, crown=.025, ff=(.03, .0, .44), rf=(.03, .0, .46), nose_r=.05, tail_r=.03, nose_bow=.08, tail_bow=.02, sharp=26,
    cab=dict(x0=1.08, x1=.52, xm=.10, x2=-.44, x3=-.62, z=1.90, z1=1.87, z2=1.865, hb=.835, hr=.71, bow=.07, bow2=.02, rr=.07, glass_curve=.012,
             win=dict(end=(-.36, -.42), pillars=[]), rail=.07, rear_side=.13, rear_in=.12),
    interior_x=(1.0, -.54), door=(.96, -.46), hood=(2.28, 1.06), trunk=None,
    wheels=dict(x=[1.58, -1.45], r=.445, width=.32, rim="te37", rim_color="#2A2B30", caliper="#B3202A", rim_size=.58, arch=.50, **{"in": -.05}), knobs=True,
    details=[
        BB(rr(-.80, .80, .90, 1.12, .03)), M(rr(-.40, .40, .915, 1.105, .02), "Trim", .03, dy=.10, lift=.012), ("text", "F", "TORRO", 0, 1.01, .085, "Badge"), ("lamp", "F", .60, 1.01, .088, "HeadLens", "Chrome", dict(out=.016, inner="HeadHousing")), B(rr(.715, .785, .93, 1.09, .012), "Indicator", lift=.010),
        ("bumper", True, .76, .20, .08), ("bull_bar", .74, 1.20, .72, .13), ("tow_hooks", .52, .69), ("ribbon", "F", [(-.36, .675), (.36, .675)], .07, "Rim", dict(mirror=False, lift=.03)),
        ("cladding", .72, "Trim", .10), ("steps", .90, -.62, .57), ("snorkel", 1.25, -.8), ("light_bar", .44, .56), ("vents", "T", 1.80, 1.35, .28, .46, 4),
        ("truck_bed", -.74, -2.38, .765, .86), ("spare", -1.02, .88), ("roll_bar", -.86, .72), ("tailgate", .84, 1.23, .72), ("text", "R", "TRAIL", 0, 1.02, .12, "Badge"), B(rr(.765, .855, .90, 1.165, .015), "HeadBezel", "R"), B(rr(.774, .846, 1.06, 1.153, .01), "TailLens", "R", .010), B(rr(.774, .846, 1.0, 1.05, .008), "Indicator", "R", .010), B(rr(.774, .846, .915, .99, .008), "HeadHousing", "R", .010),
        ("bumper", False, .76, .16, .08), ("tailpipe", -.55, .63, .045), ("ribbon", "S", [(-.68, 1.22), (-.68, .68)], .012, "HeadBezel", dict(lift=.002)), ("mirrors", .88, "Trim", dict(out=.15)), ("text", "S", "4X4", -2.18, 1.09, .09, "Badge", dict(side=1)), ("text", "S", "4X4", -2.18, 1.09, .09, "Badge", dict(side=-1)),
    ])

# ------------------------------------------------------------------ sports cars
# Solis Comet: mid-engine flat-six track car, yellow with a black centre stripe and a swan-neck wing
CARS["bl-comet"] = dict(cockpit=True, mid=True, paint="#F2C14E", paint_metal=.35, stripe="#16171B", side_stripe=False, seat="#1A1A1D", seat_accent="#F2C14E", accent="#16171B",
    top=[(2.20, .47), (2.12, .54), (1.7, .67), (1.30, .74), (1.0, .79), (.3, .83), (-.7, .89), (-1.35, .93), (-1.95, .92), (-2.20, .84)],
    sh=[(2.20, .38), (1.7, .55), (1.30, .64), (.2, .69), (-1.35, .79), (-2.20, .72)],
    wid=[(2.20, .76), (1.98, .86), (1.4, .925), (.6, .895), (-.4, .915), (-1.3, .97), (-1.9, .95), (-2.20, .86)],
    bot=[(2.20, .15), (1.8, .12), (-1.7, .13), (-2.20, .30)],
    tuck=.085, low=.055, rs=.22, p=2.3, crown=.05, ff=(.025, .085, .40), rf=(.03, .05, .46), nose_r=.11, tail_r=.08, nose_bow=.24, tail_bow=.13, fs=.19,
    cab=dict(x0=1.02, x1=.28, xm=-.05, x2=-.50, x3=-1.50, z=1.20, z1=1.175, z2=1.165, hb=.77, hr=.54, bow=.17, rr=.10,
             win=dict(end=(-.62, -.84), pillars=[]), rail=.06, header2=.12, rear_side=.14, rear_up=.10),
    door=(.84, -.46), hood=(1.86, 1.0), trunk=None, handle=False,
    wheels=dict(x=[1.30, -1.30], r=.34, width=.26, width2=.31, rim="centerlock", rim_color="#1E1F24", caliper="#C41E1A", rim_size=.78),
    details=[
        ("oval_lamp", .64, .585, .098, .088), B([(.44, .22), (.76, .24), (.74, .38), (.48, .36)], "Trim", lift=.008), ("mesh_fill", "F", [(.44, .22), (.76, .24), (.74, .38), (.48, .36)], "Carbon", dict(dz=.026)), BB(rr(-.38, .38, .20, .33, .04), "Trim"), M(rr(-.38, .38, .20, .33, .04), "Carbon", .026), LED([(.48, .40), (.75, .42)], .014), ("splitter", dict(out=.07)),
        ("vents", "T", 1.66, 1.36, .14, .40, 4), ("ribbon", "T", [(2.10, 0), (1.04, 0)], .24, "Stripe", dict(mirror=False, lift=.0035)), ("ribbon", "T", [(.26, 0), (-.48, 0)], .24, "Stripe", dict(mirror=False, lift=.0035)), LED([(2.10, .16), (1.05, .16)], .016, "Stripe", "T", .0035), LED([(.26, .16), (-.48, .16)], .016, "Stripe", "T", .0035),
        ("vents", "T", 1.42, 1.16, .60, .74, 4), B([(-.50, .46), (-.56, .74), (-.80, .78), (-.94, .66), (-.92, .48)], "HeadBezel", "S"), ("ribbon", "S", [(.86, .20), (-.88, .20)], .07, "Carbon", dict(lift=.016)), ("ribbon", "S", [(.80, .34), (-.82, .36)], .04, "Stripe", dict(lift=.003)), ("text", "S", "COMET", 0, .43, .07, "Trim", dict(side=1)), ("text", "S", "COMET", 0, .43, .07, "Trim", dict(side=-1)),
        BB([(-.76, .62), (.76, .62), (.78, .71), (-.78, .71)], "HeadBezel", "R"), LED([(-.77, .685), (.77, .685)], .026, "TailLens", "R", .012, False), LED([(.60, .645), (.755, .645)], .018, "Indicator", "R"), BB(rr(-.74, .74, .34, .50, .04), "Trim", "R"), M(rr(-.74, .74, .34, .50, .04), "Carbon", .03, "R"), ("text", "R", "SOLIS", 0, .77, .055), ("exhaust", [.075], .40, .062, "Titanium"), PLATE(.575),
        ("engine_cover", -.82, -1.40, .38), ("wing", -1.98, .30, .84, .30, "Carbon", .52, .20, dict(swan=True, post_m="Trim")), ("diffuser", dict(w=.62, fins=7)), ("mirrors", .78, "Carbon"),
    ])

# Vela Sprint: front-engine V6 coupe, blue, long hood and fastback tail
CARS["bl-sprint"] = dict(cockpit=True, paint="#2D6CDF", paint_metal=.6, seat="#1A1A1D", seat_accent="#2D6CDF", accent="#16171B",
    top=[(2.26, .56), (2.19, .63), (1.8, .75), (1.36, .82), (.80, .88), (.1, .90), (-.9, .93), (-1.5, .96), (-2.0, .95), (-2.24, .88)],
    sh=[(2.26, .45), (1.8, .62), (1.36, .71), (.2, .74), (-1.36, .83), (-2.24, .76)],
    wid=[(2.26, .77), (2.05, .87), (1.5, .925), (.6, .90), (-.5, .905), (-1.4, .945), (-2.0, .91), (-2.24, .82)],
    bot=[(2.26, .17), (1.85, .14), (-1.8, .16), (-2.24, .31)],
    tuck=.075, low=.055, rs=.17, p=2.6, crown=.045, ff=(.025, .035, .42), rf=(.035, .025, .48), nose_r=.09, tail_r=.07, nose_bow=.24, tail_bow=.12,
    cab=dict(x0=.82, x1=.04, xm=-.32, x2=-.80, x3=-1.86, z=1.275, z1=1.245, z2=1.235, hb=.80, hr=.565, bow=.17, rr=.10, more=[(-1.4, 1.09)],
             win=dict(end=(-1.02, -1.24), pillars=[]), rail=.06),
    door=(.66, -.66), hood=(2.04, .80), trunk=None, handle=False,
    wheels=dict(x=[1.36, -1.36], r=.345, width=.255, width2=.28, rim="blade", rim_color="#2A2B30", caliper="#F2C14E", rim_size=.78),
    details=[
        B([(.42, .555), (.74, .615), (.80, .70), (.72, .69), (.44, .60)]), B([(.45, .567), (.73, .622), (.775, .685), (.715, .678), (.46, .598)], "HeadHousing", lift=.008), ("lamp", "F", .665, .640, .024, "HeadLens", None), ("lamp", "F", .585, .620, .024, "HeadLens", None), LED([(.79, .70), (.73, .605), (.44, .550)], .012),
        BB([(-.50, .24), (.50, .24), (.40, .46), (-.40, .46)], "Trim"), M([(-.50, .24), (.50, .24), (.40, .46), (-.40, .46)], "Carbon", .025, dy=.045), B([(.60, .22), (.80, .26), (.78, .46), (.68, .40)], "Trim"), LED([(.62, .235), (.70, .40)], .012, "Chrome"), ("splitter", dict(out=.045)), ("text", "F", "V", 0, .52, .07),
        ("vents", "T", 1.30, 1.02, .36, .50, 3), ("ribbon", "T", [(1.95, .30), (.95, .44)], .010, "HeadBezel", dict(lift=.002)), B([(.86, .42), (.90, .66), (.76, .70), (.62, .66), (.70, .46)], "HeadBezel", "S"), LED([(.78, .44), (.66, .68)], .014, "Chrome", "S"), ("ribbon", "S", [(.84, .22), (-.84, .22)], .06, "Carbon", dict(lift=.016)),
        BB([(-.78, .70), (.78, .70), (.80, .82), (-.80, .82)], "HeadBezel", "R"), LED([(-.79, .79), (.79, .79)], .018, "TailLens", "R", .012, False), LED([(.48, .735), (.76, .735), (.785, .79)], .022, "TailLens", "R"), B(rr(.34, .46, .725, .745, .006), "Indicator", "R", .010), ("text", "R", "SPRINT", 0, .745, .050),
        BB([(-.70, .30), (.70, .30), (.62, .46), (-.62, .46)], "Trim", "R"), PLATE(.59), ("exhaust", [.40, .54], .36, .047, "Titanium"), ("diffuser", dict(w=.36, fins=5)), ("ducktail", -1.98, -2.25, .60, .045), ("mirrors", .58, "Accent"), ("roof_panel",),
    ])

# Corsa Spyder: open two-seater, red, tan leather, chrome roll hoops
CARS["bl-spyder"] = dict(cockpit=True, open=True, tub=True, rear_seats=False, paint="#C8282A", paint_metal=.45, seat="#A8683A", seat_accent="#C9B79C", interior="#3A2418", frame_m="Chrome",
    top=[(2.08, .52), (2.01, .59), (1.6, .70), (1.25, .76), (.66, .83), (0, .84), (-.8, .86), (-1.3, .90), (-1.85, .88), (-2.07, .80)],
    sh=[(2.08, .42), (1.6, .58), (1.25, .66), (0, .70), (-1.25, .77), (-2.07, .68)],
    wid=[(2.08, .70), (1.85, .81), (1.35, .885), (.5, .855), (-.4, .865), (-1.25, .905), (-1.85, .85), (-2.07, .74)],
    bot=[(2.08, .17), (1.7, .14), (-1.6, .15), (-2.07, .30)],
    tuck=.085, low=.055, rs=.21, p=2.3, crown=.05, ff=(.025, .055, .40), rf=(.03, .05, .44), nose_r=.11, tail_r=.09, nose_bow=.27, tail_bow=.16, fs=.19,
    cab=dict(x0=.64, x1=.05, xm=-.25, x2=-.7, x3=-1.10, z=1.18, z1=1.17, z2=1.12, hb=.76, hr=.60, bow=.16, win=dict(end=(-.7, -.9)), rail=.05, header=.03),
    interior_x=(.50, -.90), door=(.48, -.52), hood=(1.84, .62), trunk=(-1.22, -1.94, .60), handle_m="Chrome",
    wheels=dict(x=[1.25, -1.22], r=.325, width=.24, width2=.265, rim="ten", rim_color="#C8CBD0", caliper="#F2C14E", rim_size=.77),
    details=[
        B([(.44, .50), (.70, .53), (.755, .64), (.68, .665), (.49, .585)]), B([(.46, .512), (.69, .542), (.738, .635), (.675, .652), (.505, .578)], "HeadHousing", lift=.008), ("lamp", "F", .64, .592, .034, "HeadLens", "Chrome"), ("lamp", "F", .545, .556, .026, "HeadLens", "Chrome"), LED([(.45, .503), (.70, .533)], .010),
        BB(rr(-.42, .42, .25, .40, .07), "Trim"), M(rr(-.42, .42, .25, .40, .07), "Chrome", .034, dy=.055), LED([(-.36, .412), (.36, .412)], .010, "Chrome", mirror=False), B(rr(.54, .70, .25, .33, .035), "Trim"), ("splitter", dict(out=.03)),
        ("vents", "T", 1.18, .92, .26, .42, 3), B([(.80, .46), (.82, .62), (.62, .64), (.52, .58), (.60, .46)], "HeadBezel", "S"), LED([(.80, .54), (.55, .54)], .012, "Chrome", "S"), ("side_line", .36, .38, .80, -.76, "HeadBezel", .008), B([(-.62, .54), (-.74, .72), (-.86, .72), (-.86, .56)], "HeadBezel", "S"),
        ("lamp", "R", .595, .665, .056, "TailLens", "Chrome", dict(out=.014, inner="HeadHousing")), ("lamp", "R", .455, .672, .048, "TailLens", "Chrome", dict(out=.014, inner="HeadHousing")), ("text", "R", "CORSA", 0, .70, .058), PLATE(.55), BB(rr(-.60, .60, .29, .40, .04), "Trim", "R"), ("exhaust", [.42, .52], .32, .042), ("diffuser", dict(w=.32, fins=5)),
        ("cabin_tub", .42, -.86), ("roll_hoops", -.92), ("bubbles", -1.36, .38, .055), ("ducktail", -1.84, -2.08, .60, .035), ("mirrors", .42),
    ])

# Hammer V8: black E-body style muscle car, quad round lamps, shaker scoop, white hood stripes
_HAMMER = dict(cockpit=True, rear_seats=True, paint="#16171B", paint_metal=.5, stripe="#ECE8DE", side_stripe=False, seat="#1A1A1D", seat_accent="#ECE8DE", accent="#ECE8DE",
    top=[(2.42, .76), (2.36, .83), (1.95, .89), (1.44, .92), (.72, .94), (0, .94), (-.9, .95), (-1.5, .98), (-2.15, .97), (-2.40, .90)],
    sh=[(2.42, .66), (1.95, .79), (1.44, .83), (.2, .81), (-1.42, .88), (-2.40, .81)],
    wid=[(2.42, .87), (2.2, .93), (1.45, .955), (.4, .92), (-.5, .925), (-1.42, .965), (-2.1, .95), (-2.40, .89)],
    bot=[(2.42, .30), (2.05, .23), (-1.95, .24), (-2.40, .38)],
    tuck=.055, low=.07, rs=.11, p=2.9, crown=.035, ff=(.02, .012, .46), rf=(.03, .045, .56), nose_r=.055, tail_r=.05, nose_bow=.08, tail_bow=.05, sharp=32,
    cab=dict(x0=.68, x1=.04, xm=-.32, x2=-.84, x3=-1.60, z=1.325, z1=1.30, z2=1.29, hb=.81, hr=.62, bow=.12,
             win=dict(end=(-1.0, -1.18), pillars=[]), rail=.06, rear_side=.10),
    door=(.52, -.72), hood=(2.24, .66), trunk=(-1.66, -2.32, .72), handle_m="Chrome",
    wheels=dict(x=[1.44, -1.42], r=.355, width=.255, width2=.295, rim="torq", rim_color="#C9CCD1", caliper="#2A2B30", rim_size=.64, letters=True))
_HD = [BB(rr(-.84, .84, .55, .755, .03)), M(rr(-.40, .40, .57, .735, .015), "Disc", .022), LED([(-.40, .652), (.40, .652)], .016, "Chrome", mirror=False), ("lamp", "F", .735, .655, .075, "HeadLens", "Chrome", dict(out=.03)), ("lamp", "F", .545, .655, .075, "HeadLens", "Chrome", dict(out=.03)),
       ("bumper_bar", True, .475, .10, .055), ("bumper_bar", False, .50, .11, .055), BB(rr(-.44, .44, .30, .39, .025), "Trim"), B(rr(.54, .72, .335, .39, .02), "Indicator"), ("splitter", dict(out=.035, m="Trim")),
       ("scoop", 1.62, .92, .25, .085, "Trim", "F"), ("vents", "T", 1.98, 1.72, .44, .60, 2), LED([(2.10, .52), (2.10, .62)], .04, "Chrome", "T", .006),
       BB(rr(-.84, .84, .65, .805, .02), "HeadBezel", "R"), *[B(rr(.30 + i * .135, .42 + i * .135, .668, .787, .012), "TailLens", "R", .010) for i in range(4)], *[LED([(.36 + i * .135, .675), (.36 + i * .135, .78)], .007, "Chrome", "R", .014) for i in range(4)], ("text", "R", "HAMMER", 0, .728, .058),
       PLATE(.37), ("exhaust", [.56, .66], .30, .042), ("mirrors", .44, "Chrome", dict(kind="bullet")), ("window_trim",), ("text", "S", "V8", 1.96, .58, .07, "Chrome", dict(side=1)), ("text", "S", "V8", 1.96, .58, .07, "Chrome", dict(side=-1)), B(rr(2.16, 2.26, .60, .635, .01), "Indicator", "S", .008), ("lamp", "S", 0, 0, 0)]
_HD.pop()
CARS["bl-v8"] = dict(_HAMMER, details=_HD + [("ribbon", "T", [(2.28, .40), (.76, .40)], .10, "Stripe", dict(lift=.0035)), ("ribbon", "T", [(2.28, .485), (.76, .485)], .018, "Stripe", dict(lift=.0035)), ("ducktail", -2.12, -2.42, .84, .055), ("side_line", .30, .30, .92, -.90, "Chrome", .022)])
# Hammer V8 GT: the wild one, yellow with black hockey stripes, louvres, pedestal wing and side pipes
CARS["bl-v8gt"] = dict(_HAMMER, paint="#F2C14E", stripe="#16171B", seat_accent="#F2C14E",
    wheels=dict(_HAMMER["wheels"], rim="five", rim_color="#2A2B30", caliper="#C41E1A", rim_size=.72, letters=False),
    details=_HD + [("stripes", .17, .22), ("ribbon", "S", [(1.98, .73), (.9, .72), (-.7, .74), (-1.5, .85), (-2.25, .84)], .055, "Stripe", dict(lift=.004)), ("ribbon", "S", [(1.98, .685), (.9, .675), (-.7, .695), (-1.05, .74)], .014, "Stripe", dict(lift=.004)),
                   ("wing", -2.14, .17, .82, .24, "Paint", .78, .12, dict(post_m="Paint")), ("side_pipes", .82, -.86, .25), ("rear_louvres", 6)])

# Kaze R-Spec GT: the silver and blue late-90s twin-turbo coupe, no badges
CARS["bl-tuner-r"] = dict(cockpit=True, rhd=True, paint="#B9BEC6", paint_metal=.75, stripe="#1238C8", side_stripe=False, seat="#1A1A1D", seat_accent="#1238C8",
    top=[(2.32, .67), (2.26, .74), (1.9, .81), (1.33, .865), (.82, .915), (0, .94), (-1.0, .96), (-1.70, .985), (-2.12, 1.0), (-2.30, .96)],
    sh=[(2.32, .57), (1.9, .715), (1.33, .775), (0, .82), (-1.33, .86), (-2.30, .86)],
    wid=[(2.32, .82), (2.1, .885), (1.6, .905), (.7, .885), (-.7, .885), (-1.6, .91), (-2.30, .86)],
    bot=[(2.32, .17), (1.9, .15), (-1.9, .17), (-2.30, .29)],
    tuck=.045, low=.035, rs=.10, p=3.2, crown=.035, ff=(.04, .018, .42), rf=(.045, .012, .45), nose_r=.07, tail_r=.05, nose_bow=.13, tail_bow=.05, sharp=30,
    cab=dict(x0=.85, x1=.05, xm=-.35, x2=-.92, x3=-1.62, z=1.355, z1=1.325, z2=1.315, hb=.80, hr=.62, bow=.10, rr=.07,
             win=dict(end=(-1.12, -1.32), pillars=[-.70]), rail=.06),
    door=(.70, -.60), hood=(2.14, .84), trunk=(-1.66, -2.22, .68),
    wheels=dict(x=[1.33, -1.33], r=.34, width=.26, width2=.275, rim="rpf1", rim_color="#D4D7DC", caliper="#1238C8", rim_size=.78),
    details=[
        B([(.42, .585), (.76, .61), (.81, .71), (.75, .745), (.42, .695)]), B([(.44, .598), (.75, .622), (.795, .708), (.745, .732), (.44, .685)], "HeadHousing", lift=.008), ("lamp", "F", .675, .668, .046, "HeadLens", "Trim"), ("lamp", "F", .545, .650, .038, "HeadLens", "Trim"), B(rr(.762, .808, .64, .70, .01), "Indicator", lift=.012),
        BB(rr(-.36, .36, .625, .685, .02), "Trim"), M(rr(-.36, .36, .625, .685, .02), "Carbon", .02),
        BB([(-.56, .24), (.56, .24), (.53, .49), (-.53, .49)], "Trim"), M([(-.56, .24), (.56, .24), (.53, .49), (-.53, .49)], "Disc", .030), LED([(-.40, .46), (-.40, .26)], .05, "Disc", mirror=False, lift=.014), LED([(.40, .46), (.40, .26)], .05, "Disc", mirror=False, lift=.014), B([(.62, .25), (.79, .28), (.78, .46), (.64, .44)], "Trim"), ("lamp", "F", .71, .40, .034, "HeadLens", "Trim"), ("splitter", dict(out=.065)),
        ("vents", "T", 1.62, 1.16, .16, .44, 5), ("ribbon", "T", [(2.20, .24), (.90, .24)], .20, "Stripe", dict(lift=.0035)), ("ribbon", "T", [(.02, .24), (-.90, .24)], .20, "Stripe", dict(lift=.0035)), ("ribbon", "T", [(-1.66, .24), (-2.24, .24)], .20, "Stripe", dict(lift=.0035)),
        B([(2.02, .50), (1.76, .50), (1.72, .64), (1.96, .64)], "Stripe", "S", .0035), B([(.91, .50), (.30, .44), (-.90, .40), (-.90, .56), (-.2, .62), (.88, .66)], "Stripe", "S", .0035), B([(-1.78, .52), (-2.20, .56), (-2.20, .72), (-1.80, .70)], "Stripe", "S", .0035), ("ribbon", "S", [(.88, .705), (.4, .70), (-.9, .65)], .016, "Stripe", dict(lift=.0035)),
        ("ribbon", "S", [(.88, .215), (-.88, .215)], .075, "Paint", dict(lift=.030, depth=.05)), ("vents", "S", .90, .74, .72, .78, 3),
        B(rr(.30, .81, .70, .89, .03), "HeadBezel", "R"), ("lamp", "R", .69, .80, .080, "TailLens", "Chrome", dict(inner="HeadHousing")), ("lamp", "R", .47, .80, .064, "TailLens", "Chrome", dict(inner="HeadHousing")), PLATE(.73),
        BB(rr(-.64, .64, .30, .42, .03), "Trim", "R"), ("ducktail", -1.98, -2.31, .80, .045), ("diffuser", dict(w=.62, fins=8)), ("tailpipe", -.50, .28, .078, "Titanium"), ("mirrors", .60, "Carbon"),
    ])

# ------------------------------------------------------------------ real cars
# Ford Mustang Dark Horse (S650, 2026)
CARS["bl-mustang"] = dict(cockpit=True, rear_seats=True, paint="#0E0F12", paint_metal=.75, stripe="#3A3D44", side_stripe=False, seat="#17181B", seat_accent="#2B5BD7", interior="#121215", accent="#16171B",
    top=[(2.30, .80), (2.24, .865), (1.85, .935), (1.36, .965), (.86, .985), (.1, .985), (-.9, 1.01), (-1.6, 1.05), (-2.25, 1.055), (-2.50, 1.0)],
    sh=[(2.30, .68), (1.85, .82), (1.36, .87), (.2, .865), (-1.36, .93), (-2.50, .90)],
    wid=[(2.30, .84), (2.08, .915), (1.4, .945), (.4, .915), (-.5, .92), (-1.36, .96), (-2.1, .94), (-2.50, .87)],
    bot=[(2.30, .19), (1.9, .16), (-1.9, .18), (-2.50, .33)],
    tuck=.06, low=.055, rs=.12, p=2.9, crown=.035, ff=(.03, .02, .44), rf=(.04, .045, .54), nose_r=.07, tail_r=.05, nose_bow=.16, tail_bow=.09, sharp=32,
    cab=dict(x0=.84, x1=.08, xm=-.32, x2=-.86, x3=-1.96, z=1.395, z1=1.365, z2=1.355, hb=.83, hr=.615, bow=.14, rr=.09, more=[(-1.45, 1.22)],
             win=dict(end=(-1.04, -1.20), pillars=[-.80]), rail=.062),
    door=(.68, -.74), hood=(2.10, .82), trunk=(-2.00, -2.42, .70),
    wheels=dict(x=[1.36, -1.36], r=.35, width=.265, width2=.285, rim="split5", rim_color="#2A2B30", caliper="#1F5FD6", rim_size=.77),
    details=[
        BB([(-.84, .625), (.84, .625), (.82, .775), (.50, .80), (-.50, .80), (-.82, .775)]), M([(-.48, .635), (.48, .635), (.44, .785), (-.44, .785)], "Carbon", .024, dy=.045), B([(.50, .665), (.80, .665), (.80, .76), (.52, .775)], "HeadHousing", lift=.009), *[LED([(.545 + i * .085, .680), (.565 + i * .085, .755)], .026, lift=.016) for i in range(3)], B([(.22, .66), (.30, .66), (.34, .76), (.25, .76)], "HeadBezel", lift=.018),
        ("pony",  .71, .11), BB([(-.74, .25), (.74, .25), (.66, .50), (-.66, .50)], "Trim"), M([(-.74, .25), (.74, .25), (.66, .50), (-.66, .50)], "Carbon", .03), B([(.62, .30), (.82, .34), (.82, .56), (.72, .54)], "HeadBezel", lift=.010), ("splitter", dict(out=.07)),
        ("vents", "T", 1.62, 1.30, .22, .44, 4), B([(1.70, .18), (1.70, .46), (1.24, .50), (1.24, .20)], "HeadBezel", "T", .0025), ("ribbon", "T", [(2.16, 0), (.90, 0)], .30, "Stripe", dict(mirror=False, lift=.0035)), ("ribbon", "T", [(.04, 0), (-.84, 0)], .30, "Stripe", dict(mirror=False, lift=.0035)), ("ribbon", "T", [(-2.0, 0), (-2.46, 0)], .30, "Stripe", dict(mirror=False, lift=.0035)),
        ("ribbon", "S", [(.88, .22), (-.86, .22)], .09, "Trim", dict(lift=.022, depth=.05)), ("side_line", .74, .84, .90, -1.0, "HeadBezel", .008), B([(-.98, .62), (-1.0, .70), (-.80, .72), (-.74, .66)], "HeadBezel", "S"), ("text", "S", "DARK HORSE", .82, .60, .030, "Chrome", dict(side=1)), ("text", "S", "DARK HORSE", .82, .60, .030, "Chrome", dict(side=-1)),
        BB([(-.83, .73), (.83, .73), (.82, .885), (-.82, .885)], "HeadBezel", "R"), *[LED([(.50 + i * .125, .765), (.520 + i * .125, .875)], .052, "TailLens", "R") for i in range(3)], ("text", "R", "MUSTANG", 0, .83, .065), PLATE(.60), BB(rr(-.74, .74, .31, .45, .03), "Trim", "R"), ("exhaust", [.46, .60], .31, .055, "Titanium"), ("diffuser", dict(w=.38, fins=6)),
        ("wing", -2.26, .15, .80, .26, "Carbon", .72, .09, dict(post_m="Trim")), ("mirrors", .64, "Trim"), ("antenna", -.72),
    ])

# Subaru WRX STI (VA, 2019): World Rally Blue, gold wheels, hood scoop, high wing
CARS["bl-sti"] = dict(cockpit=True, doors=4, rear_seats=True, paint="#1F4FA8", paint_metal=.65, seat="#1A1A1D", seat_accent="#B3202A",
    top=[(2.23, .71), (2.17, .78), (1.8, .88), (1.33, .93), (.98, .97), (.2, 1.0), (-1.0, 1.02), (-1.6, 1.05), (-2.10, 1.06), (-2.33, 1.0)],
    sh=[(2.23, .60), (1.8, .76), (1.33, .82), (.2, .87), (-1.33, .92), (-2.33, .89)],
    wid=[(2.23, .77), (2.03, .85), (1.4, .885), (.5, .87), (-.7, .87), (-1.33, .89), (-2.1, .87), (-2.33, .81)],
    bot=[(2.23, .20), (1.85, .18), (-1.85, .20), (-2.33, .33)],
    tuck=.05, low=.045, rs=.12, p=2.9, crown=.035, ff=(.04, .018, .40), rf=(.04, .012, .42), nose_r=.075, tail_r=.06, nose_bow=.16, tail_bow=.08, sharp=32,
    cab=dict(x0=1.02, x1=.24, xm=-.32, x2=-1.02, x3=-1.68, z=1.475, z1=1.44, z2=1.42, hb=.80, hr=.625, bow=.12, rr=.085,
             win=dict(end=(-1.26, -1.46), pillars=[-.26, -1.05]), rail=.06),
    door=[(.88, -.24), (-.25, -1.08)], hood=(2.05, 1.0), trunk=(-1.72, -2.24, .66),
    wheels=dict(x=[1.325, -1.325], r=.335, width=.25, rim="ten", rim_color="#C9A13B", caliper="#D8C21E", rim_size=.77),
    details=[
        BB([(-.32, .585), (.32, .585), (.40, .66), (.34, .74), (-.34, .74), (-.40, .66)]), M([(-.32, .585), (.32, .585), (.40, .66), (.34, .74), (-.34, .74), (-.40, .66)], "Disc", .025, dy=.05), LED([(-.40, .665), (.40, .665)], .020, "HeadBezel", mirror=False, lift=.016), LED([(-.34, .575), (.34, .575)], .008, "Caliper", mirror=False), ("text", "F", "STI", .24, .70, .038, "Caliper"), ("stars", "F", .665, .055),
        B([(.40, .60), (.70, .625), (.80, .76), (.70, .785), (.44, .735)]), B([(.425, .612), (.69, .637), (.78, .752), (.695, .771), (.455, .725)], "HeadHousing", lift=.008), ("lamp", "F", .665, .70, .040, "HeadLens", "Trim"), ("lamp", "F", .54, .672, .034, "HeadLens", "Trim"), LED([(.735, .668), (.60, .640), (.60, .74), (.74, .762)], .010),
        BB([(-.46, .24), (.46, .24), (.42, .45), (-.42, .45)], "Trim"), M([(-.46, .24), (.46, .24), (.42, .45), (-.42, .45)], "Carbon", .028, dy=.055), B([(.54, .26), (.77, .30), (.75, .50), (.58, .46)], "HeadBezel"), ("lamp", "F", .665, .375, .042, "HeadLens", "Trim"), ("splitter", dict(out=.045)),
        ("scoop", 1.52, .98, .27, .10, "Paint", "F"), ("vents", "S", .94, .80, .56, .72, 3), B([(.96, .52), (.98, .74), (.80, .76), (.78, .54)], "HeadBezel", "S", .002), ("ribbon", "S", [(.86, .215), (-.86, .215)], .07, "Trim", dict(lift=.024, depth=.04)),
        B([(.40, .78), (.80, .76), (.82, .90), (.64, .95), (.42, .93)], "HeadBezel", "R"), LED([(.79, .775), (.46, .79), (.46, .91), (.64, .935), (.80, .895)], .026, "TailLens", "R"), B(rr(.52, .74, .83, .875, .01), "HeadHousing", "R", .010), ("stars", "R", .93, .050), ("text", "R", "WRX", .37, .84, .050), ("text", "R", "STI", -.37, .84, .050, "Caliper"), PLATE(.77),
        BB(rr(-.66, .66, .32, .44, .03), "Trim", "R"), ("exhaust", [.38, .50], .32, .050), ("diffuser", dict(w=.30, fins=5)), ("wing", -2.06, .30, .76, .25, "Paint", .92, .14, dict(post_m="Paint", tilt=-5)), ("mirrors", .78, "Trim"), ("antenna", -.92),
    ])

# Nissan 370Z (Z34): boomerang lamps, wide hips, short wheelbase
CARS["bl-370z"] = dict(cockpit=True, paint="#E9E7E1", paint_metal=.5, seat="#1A1A1D", seat_accent="#B3202A",
    top=[(2.10, .62), (2.03, .69), (1.7, .80), (1.275, .87), (.80, .92), (.1, .94), (-.8, .96), (-1.3, .985), (-1.85, .98), (-2.13, .90)],
    sh=[(2.10, .50), (1.7, .67), (1.275, .75), (.2, .79), (-1.275, .87), (-2.13, .78)],
    wid=[(2.10, .74), (1.88, .86), (1.35, .905), (.5, .875), (-.4, .885), (-1.275, .945), (-1.8, .915), (-2.13, .80)],
    bot=[(2.10, .18), (1.75, .15), (-1.7, .17), (-2.13, .31)],
    tuck=.075, low=.055, rs=.18, p=2.5, crown=.045, ff=(.03, .035, .40), rf=(.045, .035, .46), nose_r=.10, tail_r=.08, nose_bow=.24, tail_bow=.14,
    cab=dict(x0=.82, x1=.06, xm=-.26, x2=-.66, x3=-1.86, z=1.315, z1=1.285, z2=1.275, hb=.80, hr=.575, bow=.16, rr=.10, more=[(-1.3, 1.14)],
             win=dict(end=(-.86, -1.12), pillars=[-.62]), rail=.06),
    door=(.66, -.60), hood=(1.88, .80), trunk=None, handle_m="Chrome",
    wheels=dict(x=[1.275, -1.275], r=.34, width=.255, width2=.285, rim="rpf1", rim_color="#3A3C42", caliper="#C0262B", rim_size=.78),
    details=[
        B([(.52, .54), (.70, .56), (.68, .64), (.80, .76), (.74, .79), (.60, .70), (.50, .63)]), B([(.54, .553), (.68, .572), (.665, .645), (.775, .757), (.737, .773), (.61, .69), (.52, .622)], "HeadHousing", lift=.008), ("lamp", "F", .612, .606, .036, "HeadLens", "Chrome"), LED([(.66, .67), (.745, .755)], .016), B(rr(.54, .58, .57, .60, .006), "Indicator", lift=.012),
        BB([(-.50, .24), (.50, .24), (.42, .49), (-.42, .49)], "Trim"), M([(-.50, .24), (.50, .24), (.42, .49), (-.42, .49)], "Carbon", .030), LED([(.68, .27), (.70, .44)], .024, lift=.014), B([(.64, .24), (.74, .26), (.75, .46), (.66, .44)], "HeadBezel"), ("splitter", dict(out=.035)),
        ("circle_badge", "F", .60, .050, "Z"), ("circle_badge", "S", (.90, .70), .038, "Z"), ("ribbon", "T", [(1.80, .34), (.92, .42)], .010, "HeadBezel", dict(lift=.002)), ("ribbon", "S", [(.82, .22), (-.80, .22)], .06, "Paint", dict(lift=.022, depth=.04)),
        B([(.56, .70), (.80, .72), (.80, .84), (.66, .89), (.58, .82)], "HeadBezel", "R"), B([(.575, .712), (.788, .732), (.788, .832), (.665, .875), (.592, .812)], "TailLens", "R", .009), LED([(.62, .74), (.76, .75), (.76, .82)], .014, "HeadHousing", "R", .014), ("circle_badge", "R", .82, .045, "Z"), ("text", "R", "370Z", .32, .70, .05), PLATE(.56),
        BB(rr(-.56, .56, .29, .42, .03), "Trim", "R"), BB([(-.055, .335), (.055, .335), (0, .405)], "TailLens", "R", .012), ("exhaust", [.42], .30, .060), ("diffuser", dict(w=.34, fins=5)), ("ducktail", -1.88, -2.14, .56, .045), ("mirrors", .60), ("antenna", -.55),
    ])

# McLaren 720S: teardrop canopy, eye-socket lamps, high centre exhausts, active wing
CARS["bl-720s"] = dict(cockpit=True, mid=True, paint="#F06A1A", paint_metal=.65, stripe="#16171B", side_stripe=False, seat="#1A1A1D", seat_accent="#F06A1A", accent="#16171B",
    top=[(2.38, .42), (2.30, .49), (1.85, .62), (1.335, .69), (1.10, .72), (.3, .78), (-.7, .86), (-1.35, .91), (-1.95, .92), (-2.16, .86)],
    sh=[(2.38, .33), (1.85, .50), (1.335, .59), (.2, .63), (-1.335, .77), (-2.16, .74)],
    wid=[(2.38, .78), (2.12, .90), (1.4, .955), (.6, .915), (-.3, .93), (-1.3, .985), (-1.9, .96), (-2.16, .88)],
    bot=[(2.38, .14), (1.95, .11), (-1.7, .12), (-2.16, .32)],
    tuck=.10, low=.06, rs=.24, p=2.2, crown=.05, ff=(.025, .10, .42), rf=(.03, .06, .48), nose_r=.10, tail_r=.07, nose_bow=.32, tail_bow=.12, fs=.19,
    cab=dict(x0=1.16, x1=.36, xm=.02, x2=-.40, x3=-1.62, z=1.196, z1=1.165, z2=1.165, hb=.76, hr=.50, bow=.22, rr=.12, more=[(-1.05, 1.06)],
             win=dict(end=(-.66, -.92), pillars=[]), rail=.055, header2=.12, rear_side=.13, rear_up=.16),
    door=(.98, -.46), hood=(2.06, 1.14), trunk=None, handle=False,
    wheels=dict(x=[1.335, -1.335], r=.35, width=.26, width2=.32, rim="ten", rim_color="#2A2B30", caliper="#F06A1A", rim_size=.79),
    details=[
        B([(.50, .40), (.66, .37), (.84, .47), (.86, .60), (.76, .64), (.62, .55)]), LED([(.60, .47), (.72, .50), (.82, .575)], .018), ("lamp", "F", .73, .535, .024, "HeadLens", None), ("lamp", "F", .665, .505, .020, "HeadLens", None),
        B([(.16, .17), (.74, .20), (.80, .30), (.40, .30), (.16, .26)], "Trim"), ("mesh_fill", "F", [(.16, .17), (.74, .20), (.80, .30), (.40, .30), (.16, .26)], "Carbon", dict(dz=.024)), ("splitter", dict(out=.055)), ("ribbon", "T", [(2.10, .10), (1.70, .20), (1.24, .46)], .010, "HeadBezel", dict(lift=.002)), B([(1.98, .10), (1.90, .30), (1.62, .36), (1.70, .12)], "HeadBezel", "T"),
        B([(.92, .30), (.60, .28), (-.30, .34), (-.66, .54), (-.90, .60), (-.92, .40), (-.40, .24), (.70, .20)], "Carbon", "S", .010), B([(-.28, .70), (-.60, .80), (-.86, .80), (-.84, .66), (-.50, .62)], "HeadBezel", "S"), LED([(.94, .60), (.1, .60), (-.44, .70)], .012, "HeadBezel", "S", .003),
        BB([(-.84, .46), (.84, .46), (.86, .74), (.60, .79), (-.60, .79), (-.86, .74)], "HeadBezel", "R"), M([(-.80, .47), (.80, .47), (.82, .73), (.58, .78), (-.58, .78), (-.82, .73)], "Carbon", .032, "R", dy=.10), LED([(.46, .775), (.74, .745), (.87, .67), (.86, .60)], .018, "TailLens", "R", .016), LED([(.62, .72), (.74, .70)], .012, "Indicator", "R", .018),
        ("exhaust", [.17], .665, .072, "Titanium"), ("text", "R", "McLAREN", 0, .835, .045), BB(rr(-.24, .24, .40, .52, .01), "Trim", "R", .016), ("diffuser", dict(w=.74, fins=9)), ("wing", -1.98, .035, .70, .26, "Paint", .40, 0, dict(tilt=-2)), ("engine_cover", -.78, -1.30, .30), ("mirrors", .94, "Carbon"), ("roof_panel",),
    ])
