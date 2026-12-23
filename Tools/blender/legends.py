"""The Legends dealership: real cars, one spec each (see legendlib.py for what the fields mean)."""
from legendlib import rrect, circle

CARS = {}

def rr(*a, **k): return rrect(*a, **k)

# ------------------------------------------------------------------ JDM
# Toyota Supra RZ (A80, 1994): long rounded nose, triple-round tail lamps, tall hoop wing
CARS["bl-supra"] = dict(
    paint="#E2571C", paint_metal=.55, seat="#17181B", seat_accent="#3A3D45", rhd=True,
    top=[(2.26, .52), (2.18, .60), (1.85, .72), (1.30, .82), (.80, .90), (.30, .93), (-.9, .95), (-1.60, .97), (-2.05, .96), (-2.24, .88)],
    sh=[(2.26, .40), (1.8, .58), (1.27, .70), (.3, .74), (-1.27, .80), (-2.24, .74)],
    wid=[(2.26, .74), (2.05, .83), (1.6, .885), (1.0, .885), (0, .88), (-1.0, .90), (-1.8, .90), (-2.24, .80)],
    bot=[(2.26, .19), (1.9, .16), (-1.8, .17), (-2.24, .30)],
    tuck=.08, low=.05, rs=.24, p=2.3, crown=.05, ff=(.02, .03, .42), rf=(.035, .02, .45), nose_r=.13, nose_bow=.26, tail_bow=.12,
    cab=dict(x0=.88, x1=.10, xm=-.30, x2=-.75, x3=-1.85, z=1.275, z1=1.235, z2=1.225, hb=.80, hr=.56, bow=.17, more=[(-1.35, 1.10)],
             win=dict(end=(-1.02, -1.18), pillars=[-.72]), rail=.065),
    door=(.72, -.62), hood=(2.02, .86), trunk=None,
    wheels=dict(x=[1.275, -1.275], r=.325, width=.245, width2=.265, rim="star", rim_color="#C9CCD1", caliper="#2A2B30"),
    details=[
        ("patch", "F", [(.40, .505), (.72, .53), (.74, .60), (.66, .655), (.44, .625)], "HeadBezel", dict(name="HeadBezel")),
        ("patch", "F", [(.415, .515), (.71, .54), (.725, .60), (.65, .643), (.45, .615)], "HeadHousing", dict(lift=.008, name="Head")),
        ("lamp", "F", .64, .588, .042, "HeadLens", None), ("lamp", "F", .55, .578, .040, "HeadLens", None), ("lamp", "F", .465, .565, .030, "Indicator", None),
        ("patch", "F", rr(-.36, .36, .24, .37, .06), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.36, .36, .24, .37, .06), "Carbon", dict(mirror=False)),
        ("patch", "F", rr(.46, .70, .26, .37, .05), "Trim"), ("lamp", "F", .60, .315, .035, "HeadLens", None),
        ("patch", "F", rr(-.22, .22, .455, .485, .014), "Trim", dict(mirror=False)),
        ("patch", "R", [(.36, .70), (.80, .70), (.80, .845), (.38, .86)], "HeadBezel"),
        ("lamp", "R", .70, .772, .058, "TailLens", None), ("lamp", "R", .565, .775, .052, "TailLens", None), ("lamp", "R", .45, .778, .040, "Indicator", None),
        ("patch", "R", rr(-.24, .24, .50, .64, .02), "Trim", dict(mirror=False)),
        ("wing", -1.98, .27, .72, .25, "Paint", .93, 0, dict(post_m="Paint", tilt=-4)), ("text", "R", "SUPRA", 0, .80, .075),
        ("exhaust", [-.52], .27, .062), ("mirrors", .62), ("splitter", dict(out=.03)),
        ("patch", "S", [(.98, .28), (1.0, .42), (.86, .44), (.80, .30)], "HeadBezel"),
    ])

# Nissan Skyline GT-R (R34): square shoulders, big intercooler mouth, four round tail lamps, blade wing
CARS["bl-r34"] = dict(
    paint="#1B4FC4", paint_metal=.6, seat="#1A1A1D", seat_accent="#B3202A", rhd=True,
    top=[(2.30, .66), (2.24, .73), (1.9, .80), (1.33, .86), (.82, .91), (0, .94), (-1.0, .96), (-1.70, .985), (-2.12, 1.0), (-2.28, .96)],
    sh=[(2.30, .56), (1.9, .71), (1.33, .77), (0, .82), (-1.33, .86), (-2.28, .86)],
    wid=[(2.30, .80), (2.1, .87), (1.6, .895), (.7, .88), (-.7, .88), (-1.6, .90), (-2.28, .85)],
    bot=[(2.30, .20), (1.9, .18), (-1.9, .20), (-2.28, .32)],
    tuck=.045, low=.035, rs=.10, p=3.2, crown=.035, ff=(.03, .015, .42), rf=(.035, .01, .45), nose_r=.07, tail_r=.05, nose_bow=.12, tail_bow=.05, sharp=30,
    cab=dict(x0=.85, x1=.05, xm=-.35, x2=-.92, x3=-1.62, z=1.36, z1=1.33, z2=1.32, hb=.80, hr=.62, bow=.10, rr=.07,
             win=dict(end=(-1.12, -1.32), pillars=[-.70]), rail=.06),
    door=(.70, -.60), hood=(2.12, .84), trunk=(-1.66, -2.2, .68),
    wheels=dict(x=[1.33, -1.33], r=.335, width=.25, rim="split5", rim_color="#3A3C42", caliper="#C9A13B"),
    details=[
        ("patch", "F", [(.42, .575), (.76, .60), (.80, .70), (.74, .735), (.42, .685)], "HeadBezel"),
        ("patch", "F", [(.44, .588), (.75, .612), (.785, .698), (.735, .722), (.44, .675)], "HeadHousing", dict(lift=.008)),
        ("lamp", "F", .67, .658, .044, "HeadLens", "Trim"), ("lamp", "F", .54, .64, .036, "HeadLens", "Trim"), ("patch", "F", rr(.755, .80, .63, .69, .01), "Indicator", dict(lift=.012)),
        ("patch", "F", rr(-.36, .36, .615, .675, .02), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.36, .36, .615, .675, .02), "Carbon", dict(mirror=False, dz=.02)),
        ("patch", "F", [(-.52, .27), (.52, .27), (.50, .48), (-.50, .48)], "Trim", dict(mirror=False)), ("mesh_fill", "F", [(-.52, .27), (.52, .27), (.50, .48), (-.50, .48)], "Disc", dict(mirror=False, dz=.035)),
        ("patch", "F", rr(.60, .76, .29, .42, .03), "Trim"), ("splitter", dict(out=.055)),
        ("patch", "R", rr(.30, .83, .70, .90, .03), "HeadBezel"),
        ("lamp", "R", .69, .80, .078, "TailLens", "Chrome", dict(inner="Trim")), ("lamp", "R", .475, .80, .062, "TailLens", "Chrome", dict(inner="Trim")),
        ("patch", "R", rr(-.24, .24, .66, .80, .02), "Trim", dict(mirror=False)), ("text", "R", "GT-R", .0, .86, .07),
        ("wing", -2.02, .19, .80, .24, "Paint", .90, .10, dict(post_m="Paint")), ("wing", -2.04, .10, .74, .16, "Carbon", .5, 0),
        ("vents", "T", 1.50, 1.15, .18, .42, 3), ("diffuser",), ("exhaust", [-.50], .28, .065, "Titanium"), ("mirrors", .60),
        ("vents", "S", .90, .72, .40, .50, 3),
    ])

# Mazda RX-7 (FD3S): low, all curves, pop-up lamps, slim smoked tail
CARS["bl-rx7"] = dict(
    paint="#C4171C", paint_metal=.45, seat="#17181B", seat_accent="#8C1A1E", rhd=True,
    top=[(2.14, .45), (2.06, .52), (1.7, .63), (1.21, .72), (.72, .82), (.2, .86), (-.8, .88), (-1.4, .89), (-1.95, .86), (-2.13, .76)],
    sh=[(2.14, .36), (1.7, .52), (1.21, .62), (.2, .66), (-1.21, .73), (-2.13, .62)],
    wid=[(2.14, .70), (1.95, .80), (1.5, .86), (.8, .845), (0, .84), (-.8, .86), (-1.6, .87), (-2.13, .74)],
    bot=[(2.14, .18), (1.8, .15), (-1.8, .16), (-2.13, .30)],
    tuck=.10, low=.06, rs=.27, p=2.1, crown=.06, ff=(.03, .06, .40), rf=(.04, .03, .45), nose_r=.13, tail_r=.10, nose_bow=.28, tail_bow=.16, fs=.20,
    cab=dict(x0=.76, x1=.10, xm=-.25, x2=-.62, x3=-1.62, z=1.23, z1=1.20, z2=1.18, hb=.76, hr=.52, bow=.17, more=[(-1.15, 1.06)],
             win=dict(end=(-.86, -1.02), pillars=[-.62]), rail=.06, rr=.12),
    door=(.60, -.55), hood=(1.86, .74), trunk=None,
    wheels=dict(x=[1.21, -1.21], r=.315, width=.24, width2=.26, rim="five", rim_color="#C9CCD1", caliper="#2A2B30"),
    details=[
        ("ribbon", "T", [(1.88, .44), (1.90, .56), (1.86, .68), (1.62, .70), (1.60, .46), (1.88, .44)], .008, "HeadBezel"),
        ("patch", "F", rr(.46, .68, .405, .455, .02), "HeadHousing"), ("patch", "F", rr(.58, .66, .415, .445, .01), "Indicator", dict(lift=.008)),
        ("patch", "F", rr(-.42, .42, .22, .34, .055), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.42, .42, .22, .34, .055), "Carbon", dict(mirror=False)),
        ("patch", "F", rr(.50, .66, .23, .32, .04), "Trim"), ("splitter", dict(out=.04)),
        ("patch", "R", [(-.70, .60), (.70, .60), (.72, .68), (.60, .735), (-.60, .735), (-.72, .68)], "HeadBezel", dict(mirror=False)),
        ("patch", "R", circle(.60, .668, .048), "TailLens", dict(lift=.008)), ("patch", "R", rr(.36, .53, .635, .70, .03), "TailLens", dict(lift=.008)), ("patch", "R", rr(.24, .33, .635, .70, .03), "Indicator", dict(lift=.008)),
        ("patch", "R", rr(-.20, .20, .42, .54, .02), "Trim", dict(mirror=False)), ("text", "R", "RX-7", 0, .668, .055),
        ("wing", -1.92, .13, .66, .20, "Paint", .80, .0, dict(post_m="Paint", tilt=-3)), ("exhaust", [-.46], .25, .058, "Titanium"), ("mirrors", .52),
        ("vents", "S", .86, .76, .34, .54, 3), ("vents", "T", 1.35, 1.05, .16, .30, 2),
    ])

# Honda NSX (NA1): cab-forward mid-engine wedge, full-width tail bar, black roof
CARS["bl-nsx"] = dict(mid=True,
    paint="#B9121B", paint_metal=.35, seat="#17181B", seat_accent="#3A3D45",
    top=[(2.21, .42), (2.12, .49), (1.7, .60), (1.26, .68), (.98, .74), (.3, .80), (-.8, .86), (-1.4, .91), (-2.0, .95), (-2.20, .90)],
    sh=[(2.21, .36), (1.7, .52), (1.26, .60), (.2, .70), (-1.27, .80), (-2.20, .78)],
    wid=[(2.21, .72), (2.0, .82), (1.5, .89), (.7, .88), (0, .89), (-.8, .90), (-1.6, .90), (-2.20, .82)],
    bot=[(2.21, .18), (1.8, .15), (-1.8, .16), (-2.20, .32)],
    tuck=.07, low=.05, rs=.18, p=2.5, crown=.04, ff=(.02, .035, .40), rf=(.02, .01, .45), nose_r=.09, tail_r=.06, nose_bow=.22, tail_bow=.08,
    cab=dict(x0=1.08, x1=.32, xm=-.05, x2=-.50, x3=-1.50, z=1.17, z1=1.14, z2=1.13, hb=.79, hr=.56, bow=.18,
             win=dict(end=(-.62, -.86), pillars=[]), rail=.055, rr=.08, header2=.12, rear_up=.42),
    door=(.90, -.50), hood=(1.92, 1.06), trunk=(-1.62, -2.12, .70),
    wheels=dict(x=[1.265, -1.265], r=.315, width=.23, width2=.265, rim="ten", rim_color="#C9CCD1", caliper="#2A2B30"),
    details=[
        ("ribbon", "T", [(1.96, .42), (1.94, .66), (1.62, .72), (1.60, .44), (1.96, .42)], .008, "HeadBezel"),
        ("patch", "F", rr(.40, .72, .37, .425, .02), "HeadHousing"), ("patch", "F", rr(.60, .71, .378, .417, .015), "Indicator", dict(lift=.008)),
        ("patch", "F", rr(-.55, .55, .235, .32, .035), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.55, .55, .235, .32, .035), "Carbon", dict(mirror=False)),
        ("patch", "S", [(-.60, .42), (-.62, .74), (-.80, .76), (-.98, .66), (-1.0, .44)], "HeadBezel"),
        ("patch", "R", rr(-.78, .78, .70, .85, .04), "HeadBezel", dict(mirror=False)), ("patch", "R", rr(.34, .76, .72, .83, .03), "TailLens", dict(lift=.008)), ("patch", "R", rr(-.32, .32, .745, .81, .02), "TailLens", dict(lift=.008, mirror=False)),
        ("patch", "R", rr(-.24, .24, .48, .62, .02), "Trim", dict(mirror=False)), ("text", "R", "NSX", .5, .66, .06),
        ("wing", -2.06, .13, .80, .18, "Paint", .97, 0, dict(post_m="Paint", tilt=-2)), ("exhaust", [.46, .58], .27, .042), ("mirrors", .82),
        ("roof_panel",), ("engine_cover", -.95, -1.45, .42),
    ])

# ------------------------------------------------------------------ Tuner
# Nissan Silvia Spec-R (S15): the drift coupe
CARS["bl-s15"] = dict(
    paint="#E8E6E0", paint_metal=.5, seat="#1A1A1D", seat_accent="#1F4FA8", rhd=True,
    top=[(2.22, .55), (2.15, .62), (1.8, .72), (1.26, .80), (.82, .87), (.2, .90), (-.9, .92), (-1.55, .95), (-2.0, .96), (-2.21, .89)],
    sh=[(2.22, .45), (1.8, .60), (1.26, .69), (.2, .75), (-1.26, .80), (-2.21, .76)],
    wid=[(2.22, .72), (2.02, .80), (1.5, .845), (.7, .84), (-.7, .84), (-1.6, .855), (-2.21, .78)],
    bot=[(2.22, .19), (1.8, .17), (-1.8, .19), (-2.21, .32)],
    tuck=.06, low=.045, rs=.17, p=2.6, crown=.04, ff=(.025, .02, .40), rf=(.03, .015, .45), nose_r=.10, nose_bow=.20, tail_bow=.09,
    cab=dict(x0=.84, x1=.05, xm=-.32, x2=-.82, x3=-1.55, z=1.285, z1=1.255, z2=1.245, hb=.76, hr=.57, bow=.14,
             win=dict(end=(-1.02, -1.20), pillars=[-.66]), rail=.06),
    door=(.68, -.58), hood=(2.0, .82), trunk=(-1.60, -2.12, .62),
    wheels=dict(x=[1.262, -1.262], r=.32, width=.245, rim="te37", rim_color="#8C6A3C", caliper="#C41E1A"),
    details=[
        ("patch", "F", [(.36, .52), (.62, .505), (.76, .60), (.77, .675), (.60, .635), (.40, .585)], "HeadBezel"),
        ("patch", "F", [(.385, .53), (.61, .517), (.745, .605), (.75, .660), (.60, .623), (.41, .577)], "HeadHousing", dict(lift=.008)),
        ("lamp", "F", .63, .575, .036, "HeadLens", "Trim"), ("lamp", "F", .52, .553, .030, "HeadLens", "Trim"),
        ("patch", "F", rr(-.30, .30, .50, .55, .02), "Trim", dict(mirror=False)),
        ("patch", "F", rr(-.44, .44, .24, .40, .05), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.44, .44, .24, .40, .05), "Disc", dict(mirror=False, dz=.035)),
        ("patch", "F", rr(.52, .70, .26, .37, .04), "Trim"), ("lamp", "F", .61, .315, .032, "HeadLens", None), ("splitter", dict(out=.05)),
        ("patch", "R", [(.38, .70), (.78, .70), (.79, .80), (.70, .855), (.44, .84)], "HeadBezel"), ("patch", "R", [(.52, .712), (.77, .712), (.775, .795), (.69, .842), (.54, .835)], "TailLens", dict(lift=.008)), ("patch", "R", rr(.415, .50, .715, .815, .02), "HeadHousing", dict(lift=.008)),
        ("patch", "R", rr(-.24, .24, .62, .75, .02), "Trim", dict(mirror=False)), ("text", "R", "SILVIA", 0, .82, .055),
        ("wing", -1.98, .22, .70, .24, "Carbon", .60, .13), ("diffuser",), ("exhaust", [-.46], .27, .062, "Titanium"), ("mirrors", .58),
    ])

# Mitsubishi Lancer Evolution IX: four doors, vented hood, big wing
CARS["bl-evo9"] = dict(
    paint="#C41A1E", paint_metal=.35, doors=4, rear_seats=True, seat="#1A1A1D", seat_accent="#2A2B30",
    top=[(2.24, .68), (2.18, .75), (1.8, .83), (1.31, .88), (.92, .93), (.2, .96), (-1.0, .97), (-1.55, .99), (-2.05, 1.02), (-2.22, .98)],
    sh=[(2.24, .58), (1.8, .72), (1.31, .79), (.2, .84), (-1.31, .87), (-2.22, .87)],
    wid=[(2.24, .76), (2.05, .84), (1.5, .87), (.7, .855), (-.7, .855), (-1.6, .87), (-2.22, .82)],
    bot=[(2.24, .21), (1.8, .19), (-1.8, .21), (-2.22, .34)],
    tuck=.045, low=.04, rs=.11, p=3.0, crown=.035, ff=(.045, .015, .40), rf=(.045, .01, .42), nose_r=.07, tail_r=.05, nose_bow=.13, tail_bow=.06, sharp=30,
    cab=dict(x0=.98, x1=.22, xm=-.35, x2=-1.02, x3=-1.60, z=1.45, z1=1.41, z2=1.40, hb=.785, hr=.62, bow=.10, rr=.07,
             win=dict(end=(-1.22, -1.42), pillars=[-.28, -1.02]), rail=.06),
    door=[(.84, -.26), (-.27, -1.10)], hood=(2.08, .96), trunk=(-1.64, -2.15, .66),
    wheels=dict(x=[1.312, -1.312], r=.325, width=.245, rim="bbs", rim_color="#5A5D64", caliper="#C41E1A"),
    details=[
        ("patch", "F", [(.38, .60), (.70, .62), (.79, .76), (.62, .755), (.40, .70)], "HeadBezel"), ("patch", "F", [(.40, .612), (.69, .63), (.77, .745), (.62, .742), (.42, .69)], "HeadHousing", dict(lift=.008)),
        ("lamp", "F", .64, .68, .042, "HeadLens", "Trim"), ("lamp", "F", .515, .655, .036, "HeadLens", "Trim"),
        ("patch", "F", [(-.13, .50), (.13, .50), (.34, .60), (.34, .69), (.12, .67), (-.12, .67), (-.34, .69), (-.34, .60)], "Trim", dict(mirror=False)),
        ("patch", "F", [(-.56, .25), (.56, .25), (.50, .47), (-.50, .47)], "Trim", dict(mirror=False)), ("mesh_fill", "F", [(-.56, .25), (.56, .25), (.50, .47), (-.50, .47)], "Disc", dict(mirror=False, dz=.035)),
        ("patch", "F", rr(.62, .75, .28, .42, .03), "Trim"), ("splitter", dict(out=.05)),
        ("patch", "T", rr(1.30, 1.72, -.22, .22, .04), "HeadBezel", dict(mirror=False)), ("vents", "T", 1.34, 1.70, -.20, .20, 6, "Carbon", True, dict(mirror=False)), ("vents", "T", 1.26, 1.50, .36, .50, 3),
        ("patch", "R", [(.40, .74), (.80, .72), (.82, .90), (.62, .92), (.44, .88)], "HeadBezel"), ("lamp", "R", .705, .81, .060, "TailLens", "Chrome"), ("lamp", "R", .54, .82, .046, "TailLens", "Chrome"),
        ("patch", "R", rr(-.24, .24, .70, .84, .02), "Trim", dict(mirror=False)), ("text", "R", "EVOLUTION IX", 0, .90, .045),
        ("wing", -2.0, .32, .76, .27, "Carbon", .92, .17, dict(post_m="Paint")), ("diffuser",), ("exhaust", [-.50], .28, .07, "Titanium"), ("mirrors", .72),
        ("vents", "S", .95, .78, .46, .60, 3),
    ])

# Honda S2000 (AP1): open roadster
CARS["bl-s2000"] = dict(
    paint="#F2C21A", paint_metal=.3, seat="#17181B", seat_accent="#B3202A", open=True, rear_seats=False,
    top=[(2.06, .56), (1.99, .63), (1.6, .73), (1.2, .79), (.62, .87), (0, .87), (-.9, .88), (-1.4, .92), (-1.9, .91), (-2.05, .84)],
    sh=[(2.06, .46), (1.6, .62), (1.2, .69), (0, .74), (-1.2, .78), (-2.05, .70)],
    wid=[(2.06, .70), (1.85, .79), (1.4, .85), (.6, .835), (-.6, .84), (-1.4, .86), (-2.05, .74)],
    bot=[(2.06, .20), (1.7, .17), (-1.7, .18), (-2.05, .32)],
    tuck=.06, low=.05, rs=.15, p=2.7, crown=.035, ff=(.02, .025, .40), rf=(.02, .02, .42), nose_r=.09, nose_bow=.20, tail_bow=.10,
    cab=dict(x0=.60, x1=.02, xm=-.25, x2=-.7, x3=-1.15, z=1.21, z1=1.20, z2=1.15, hb=.75, hr=.60, bow=.13, win=dict(end=(-.7, -.9)), rail=.05, header=.03),
    interior_x=(.46, -1.0), door=(.45, -.55), hood=(1.86, .58), trunk=(-1.25, -1.95, .60),
    wheels=dict(x=[1.20, -1.20], r=.315, width=.235, rim="ce28", rim_color="#EDEDED", caliper="#C41E1A"),
    details=[
        ("patch", "F", [(.38, .525), (.66, .54), (.73, .64), (.71, .695), (.44, .605)], "HeadBezel"), ("patch", "F", [(.40, .535), (.65, .55), (.715, .64), (.695, .68), (.45, .597)], "HeadHousing", dict(lift=.008)),
        ("lamp", "F", .61, .605, .038, "HeadLens", "Trim"), ("lamp", "F", .50, .57, .030, "HeadLens", "Trim"),
        ("patch", "F", [(-.34, .27), (.34, .27), (.42, .36), (.32, .45), (-.32, .45), (-.42, .36)], "Trim", dict(mirror=False)), ("mesh_fill", "F", [(-.34, .27), (.34, .27), (.42, .36), (.32, .45), (-.32, .45), (-.42, .36)], "Carbon", dict(mirror=False)),
        ("splitter", dict(out=.04)), ("patch", "R", [(.44, .66), (.72, .66), (.735, .76), (.60, .80), (.46, .77)], "HeadBezel"),
        ("lamp", "R", .655, .715, .042, "TailLens", None), ("lamp", "R", .545, .722, .042, "TailLens", None),
        ("patch", "R", rr(-.22, .22, .52, .65, .02), "Trim", dict(mirror=False)), ("text", "R", "S2000", 0, .74, .055), ("ducktail", -1.80, -2.02, .60, .035),
        ("exhaust", [.44], .27, .055, "Titanium"), ("mirrors", .36), ("roll_hoops", -.86), ("vents", "S", .70, .58, .52, .60, 2),
    ])

# Toyota Sprinter Trueno GT-Apex (AE86): panda two-tone hatch with pop-up lamps
CARS["bl-ae86"] = dict(
    paint="#ECEAE4", paint_metal=.1, stripe="#16171A", side_stripe=False, accent="#16171A", seat="#1A1A1D", seat_accent="#3A3D45", rhd=True,
    top=[(2.09, .60), (2.05, .68), (1.7, .76), (1.2, .82), (.72, .87), (0, .89), (-.9, .90), (-1.5, .90), (-1.95, .88), (-2.08, .82)],
    sh=[(2.09, .54), (1.7, .69), (1.2, .755), (0, .81), (-1.2, .82), (-2.08, .75)],
    wid=[(2.09, .74), (1.95, .785), (1.4, .81), (.6, .81), (-.6, .81), (-1.5, .81), (-2.08, .77)],
    bot=[(2.09, .24), (1.7, .21), (-1.7, .22), (-2.08, .34)],
    tuck=.03, low=.025, rs=.06, p=4.0, crown=.025, ff=(.012, .0, .40), rf=(.015, 0, .42), nose_r=.04, tail_r=.04, nose_bow=.05, tail_bow=.03, sharp=25,
    cab=dict(x0=.74, x1=.10, xm=-.30, x2=-.85, x3=-1.92, z=1.315, z1=1.295, z2=1.27, hb=.745, hr=.585, bow=.07, rr=.05, glass_curve=.015,
             win=dict(end=(-1.18, -1.48), pillars=[-.56, ]), rail=.055),
    door=(.62, -.50), hood=(1.92, .72), trunk=None,
    wheels=dict(x=[1.20, -1.20], r=.30, width=.215, rim="phonedial", rim_color="#C9CCD1", caliper="#2A2B30"),
    details=[
        ("two_tone", .50), ("patch", "F", rr(-.74, .74, .47, .55, .02), "Trim", dict(mirror=False)), ("patch", "F", rr(.52, .72, .485, .535, .01), "Indicator", dict(lift=.009)),
        ("patch", "T", rr(1.70, 1.92, .40, .68, .015), "StripeDark"), ("ribbon", "T", [(1.94, .38), (1.94, .70), (1.68, .70), (1.68, .38), (1.94, .38)], .008, "HeadBezel"),
        ("bumper_bar", True, .44, .16, .05, "Trim"), ("bumper_bar", False, .46, .16, .05, "Trim"), ("patch", "F", rr(-.40, .40, .27, .345, .02), "HeadBezel", dict(mirror=False)),
        ("patch", "R", rr(-.75, .75, .60, .76, .02), "HeadBezel", dict(mirror=False)), ("patch", "R", rr(.36, .74, .615, .745, .015), "TailLens", dict(lift=.008)), ("patch", "R", rr(.62, .735, .69, .74, .01), "Indicator", dict(lift=.012)),
        ("patch", "R", rr(-.20, .20, .615, .735, .01), "Trim", dict(mirror=False, lift=.008)), ("text", "R", "TRUENO", -.5, .80, .045),
        ("ducktail", -1.88, -2.07, .70, .045, "StripeDark"), ("exhaust", [-.46], .27, .045), ("mirrors", .50, "StripeDark"),
    ])

# ------------------------------------------------------------------ Muscle
# Dodge Charger R/T (1969): hidden lamps in a full-width black grille, coke-bottle hips, buttress roof
CARS["bl-charger"] = dict(
    paint="#1B1C20", paint_metal=.5, stripe="#C41A1E", side_stripe=False, seat="#1A1A1D", seat_accent="#3A3D45", rear_seats=True,
    top=[(2.62, .74), (2.56, .80), (2.1, .86), (1.5, .89), (.80, .92), (0, .92), (-.8, .93), (-1.6, .95), (-2.3, .94), (-2.60, .88)],
    sh=[(2.62, .66), (2.1, .77), (1.5, .81), (.3, .78), (-.5, .80), (-1.45, .87), (-2.60, .80)],
    wid=[(2.62, .88), (2.4, .93), (1.5, .95), (.4, .915), (-.4, .92), (-1.45, .97), (-2.2, .95), (-2.60, .90)],
    bot=[(2.62, .34), (2.2, .26), (-2.1, .26), (-2.60, .40)],
    tuck=.06, low=.08, rs=.12, p=2.8, crown=.035, ff=(.0, .01, .5), rf=(.015, .03, .55), nose_r=.05, tail_r=.05, nose_bow=.05, tail_bow=.05, sharp=32,
    cab=dict(x0=.72, x1=.08, xm=-.28, x2=-.78, x3=-1.95, z=1.345, z1=1.315, z2=1.30, hb=.80, hr=.62, bow=.12, hb2=.80,
             win=dict(end=(-1.02, -1.20), pillars=[]), rail=.06, rear_side=.15),
    door=(.56, -.72), hood=(2.42, .70), trunk=(-1.98, -2.52, .70), lip_m="Chrome", lip=.014,
    wheels=dict(x=[1.49, -1.49], r=.355, width=.25, width2=.28, rim="torq", rim_color="#C9CCD1", caliper="#2A2B30", rim_size=.62, letters=True), accent="#ECE8DE",
    details=[
        ("patch", "F", rr(-.84, .84, .53, .73, .03), "Chrome", dict(mirror=False)), ("patch", "F", rr(-.82, .82, .545, .715, .02), "Trim", dict(mirror=False, lift=.010)),
        ("vents", "F", .03, .80, .555, .705, 22, "Carbon", True, dict(w=.007)), ("patch", "F", rr(-.025, .025, .545, .715, .005), "Chrome", dict(mirror=False, lift=.016)),
        ("bumper_bar", True, .46, .11, .055), ("bumper_bar", False, .48, .12, .055), ("patch", "F", rr(.46, .66, .33, .38, .015), "Indicator"),
        ("patch", "R", rr(-.82, .82, .62, .78, .02), "HeadBezel", dict(mirror=False)), ("lamp", "R", .68, .70, .058, "TailLens", "Chrome"), ("lamp", "R", .50, .70, .058, "TailLens", "Chrome"),
        ("text", "R", "CHARGER", 0, .70, .07), ("ribbon", "T", [(-1.86, .95), (-1.86, 0)], .05, "Stripe"), ("ribbon", "T", [(-1.97, .95), (-1.97, 0)], .05, "Stripe"),
        ("ribbon", "S", [(-1.86, .74), (-1.86, .98)], .05, "Stripe"), ("ribbon", "S", [(-1.97, .74), (-1.97, .98)], .05, "Stripe"),
        ("patch", "S", [(.42, .60), (.30, .72), (.18, .72), (.30, .60)], "HeadBezel"), ("vents", "T", 1.55, 1.15, .30, .50, 2), ("exhaust", [.62], .30, .045), ("mirrors", .50, "Chrome"),
        ("lamp", "S", 0, 0, 0) if False else ("patch", "F", rr(.62, .80, .35, .40, .015), "HeadHousing"),
    ])

# Shelby GT500 (1967 Mustang fastback): grey with black stripes, centre driving lamps, side scoops
CARS["bl-gt500"] = dict(
    paint="#5C6166", paint_metal=.65, stripe="#141518", side_stripe=False, accent="#ECE8DE", seat="#1A1A1D", seat_accent="#3A3D45",
    top=[(2.36, .76), (2.28, .82), (1.8, .87), (1.37, .90), (.66, .93), (0, .92), (-.9, .93), (-1.6, .96), (-2.15, .96), (-2.32, .92)],
    sh=[(2.36, .66), (1.8, .78), (1.37, .82), (.2, .80), (-1.37, .85), (-2.32, .82)],
    wid=[(2.36, .80), (2.1, .87), (1.4, .90), (.4, .885), (-.5, .89), (-1.4, .915), (-2.32, .85)],
    bot=[(2.36, .30), (2.0, .23), (-1.9, .24), (-2.32, .38)],
    tuck=.06, low=.06, rs=.10, p=2.9, crown=.04, ff=(.015, .02, .45), rf=(.03, .02, .5), nose_r=.06, tail_r=.05, nose_bow=.10, tail_bow=.05, sharp=32,
    cab=dict(x0=.62, x1=.02, xm=-.30, x2=-.70, x3=-2.0, z=1.325, z1=1.30, z2=1.285, hb=.78, hr=.60, bow=.12, more=[(-1.3, 1.18)],
             win=dict(end=(-.66, -.74), pillars=[]), rail=.06, rear_side=.09, rear_up=.12),
    door=(.48, -.70), hood=(2.2, .60), trunk=(-2.02, -2.28, .60), lip=.02,
    wheels=dict(x=[1.37, -1.37], r=.345, width=.25, width2=.285, rim="five", rim_color="#C9CCD1", caliper="#C41E1A", rim_size=.68),
    details=[
        ("patch", "F", [(-.62, .52), (.62, .52), (.70, .62), (.60, .78), (-.60, .78), (-.70, .62)], "Trim", dict(mirror=False)), ("mesh_fill", "F", [(-.62, .52), (.62, .52), (.70, .62), (.60, .78), (-.60, .78), (-.70, .62)], "Carbon", dict(mirror=False, dz=.025, dy=.05)),
        ("lamp", "F", .17, .64, .075, "HeadLens", "Chrome", dict(out=.03)), ("lamp", "F", .70, .69, .075, "HeadLens", "Chrome", dict(out=.05)),
        ("bumper_bar", True, .47, .07, .05), ("bumper_bar", False, .50, .09, .05), ("patch", "F", rr(-.42, .42, .30, .39, .03), "Trim", dict(mirror=False)),
        ("stripes", .11, .15, dict(gap=.0)), ("scoop", 1.40, .95, .26, .075, "Paint", "F"), ("scoop_side", -.92, -1.30, .70, .16), ("scoop_side", -.95, -1.28, .40, .10),
        ("patch", "R", rr(.36, .80, .66, .78, .02), "Chrome"), ("patch", "R", rr(.375, .785, .675, .765, .015), "TailLens", dict(lift=.01)), ("text", "R", "SHELBY", 0, .82, .06),
        ("ducktail", -2.10, -2.36, .86, .09), ("ribbon", "S", [(.95, .34), (-.95, .34)], .06, "Stripe"), ("ribbon", "S", [(.95, .40), (-.95, .40)], .015, "Stripe"), ("side_pipes", .70, -.85, .26),
        ("mirrors", .40),
    ])

# Chevrolet Camaro Z/28 (1969): speedlines over the wheels, cowl hood, twin stripes
CARS["bl-camaro69"] = dict(
    paint="#E0641A", paint_metal=.35, stripe="#F1EFE8", side_stripe=False, seat="#1A1A1D", seat_accent="#3A3D45",
    top=[(2.36, .72), (2.30, .79), (1.9, .85), (1.37, .89), (.70, .92), (0, .91), (-.9, .93), (-1.6, .96), (-2.15, .95), (-2.35, .89)],
    sh=[(2.36, .62), (1.9, .74), (1.37, .80), (.2, .79), (-1.37, .85), (-2.35, .80)],
    wid=[(2.36, .84), (2.15, .91), (1.4, .935), (.4, .905), (-.5, .91), (-1.4, .945), (-2.35, .87)],
    bot=[(2.36, .30), (2.0, .23), (-1.9, .24), (-2.35, .38)],
    tuck=.055, low=.07, rs=.11, p=2.9, crown=.035, ff=(.02, .015, .45), rf=(.025, .035, .55), nose_r=.06, tail_r=.05, nose_bow=.09, tail_bow=.06, sharp=32,
    cab=dict(x0=.68, x1=.05, xm=-.30, x2=-.82, x3=-1.50, z=1.315, z1=1.29, z2=1.28, hb=.80, hr=.62, bow=.12,
             win=dict(end=(-.98, -1.14), pillars=[-.62]), rail=.06),
    door=(.52, -.64), hood=(2.18, .66), trunk=(-1.55, -2.28, .70),
    wheels=dict(x=[1.37, -1.37], r=.345, width=.25, width2=.28, rim="torq", rim_color="#C9CCD1", caliper="#2A2B30", rim_size=.64, letters=True), accent="#ECE8DE",
    details=[
        ("patch", "F", rr(-.82, .82, .52, .71, .04), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.55, .55, .53, .70, .03), "Disc", dict(mirror=False, dz=.026, dy=.05)),
        ("lamp", "F", .69, .615, .082, "HeadLens", "Chrome", dict(out=.03)), ("bumper_bar", True, .45, .08, .055), ("bumper_bar", False, .50, .09, .05), ("patch", "F", rr(.52, .70, .33, .39, .02), "Indicator"),
        ("patch", "F", rr(-.42, .42, .29, .37, .02), "Trim", dict(mirror=False)), ("stripes", .15, .26, dict(gap=0)), ("scoop", 1.75, .72, .30, .05, "Paint", "R"),
        ("vents", "S", -.86, -1.0, .52, .70, 3, "HeadBezel", True), ("ribbon", "S", [(1.55, .755), (.85, .70)], .012, "HeadBezel"), ("ribbon", "S", [(-1.15, .79), (-1.95, .74)], .012, "HeadBezel"),
        ("patch", "R", rr(.40, .80, .64, .75, .02), "Chrome"), ("patch", "R", rr(.415, .53, .652, .738, .01), "TailLens", dict(lift=.01)), ("patch", "R", rr(.54, .655, .652, .738, .01), "TailLens", dict(lift=.01)), ("patch", "R", rr(.665, .785, .652, .738, .01), "TailLens", dict(lift=.01)),
        ("text", "R", "CAMARO", 0, .72, .055), ("text", "F", "Z/28", .32, .60, .06), ("ducktail", -2.10, -2.38, .84, .08), ("exhaust", [.55], .29, .045), ("mirrors", .44, "Chrome"),
    ])

# Dodge Challenger SRT Demon 170: modern widebody with the giant hood scoop
CARS["bl-demon"] = dict(
    paint="#6B2FA8", paint_metal=.6, seat="#1A1A1D", seat_accent="#B3202A", rear_seats=True,
    top=[(2.50, .84), (2.44, .90), (2.0, .97), (1.48, 1.0), (.90, 1.03), (.2, 1.03), (-.9, 1.05), (-1.6, 1.07), (-2.25, 1.06), (-2.48, 1.0)],
    sh=[(2.50, .72), (2.0, .85), (1.48, .90), (.2, .90), (-1.48, .95), (-2.48, .90)],
    wid=[(2.50, .88), (2.3, .94), (1.5, .965), (.4, .935), (-.5, .94), (-1.5, .975), (-2.48, .91)],
    bot=[(2.50, .24), (2.1, .20), (-2.0, .22), (-2.48, .36)],
    tuck=.055, low=.05, rs=.12, p=2.9, crown=.035, ff=(.05, .015, .42), rf=(.055, .03, .48), nose_r=.06, tail_r=.05, nose_bow=.10, tail_bow=.06, sharp=32,
    cab=dict(x0=.88, x1=.12, xm=-.30, x2=-.95, x3=-1.70, z=1.45, z1=1.42, z2=1.41, hb=.85, hr=.64, bow=.13,
             win=dict(end=(-1.12, -1.32), pillars=[]), rail=.065),
    door=(.72, -.72), hood=(2.32, .86), trunk=(-1.75, -2.42, .72), lip=.05, lip_out=.03,
    wheels=dict(x=[1.475, -1.475], r=.37, width=.29, width2=.33, rim="split5", rim_color="#22232A", caliper="#C41E1A", rim_size=.70),
    details=[
        ("patch", "F", rr(-.82, .82, .67, .81, .04), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.42, .42, .68, .80, .02), "Carbon", dict(mirror=False, dz=.025)),
        ("lamp", "F", .72, .74, .060, "HeadLens", "Chrome", dict(out=.016, inner="Trim")), ("lamp", "F", .55, .74, .060, "HeadHousing", "Chrome", dict(out=.016, inner="HeadBezel")),
        ("patch", "F", rr(-.62, .62, .30, .50, .05), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.62, .62, .30, .50, .05), "Disc", dict(mirror=False, dz=.035)), ("splitter", dict(out=.06)),
        ("scoop", 1.95, 1.02, .42, .085, "Paint", "F"), ("vents", "T", 1.35, 1.05, .56, .68, 3),
        ("patch", "R", rr(-.84, .84, .78, .92, .03), "HeadBezel", dict(mirror=False)), ("patch", "R", rr(.40, .82, .795, .905, .02), "TailLens", dict(lift=.008)), ("patch", "R", rr(.47, .75, .83, .87, .01), "HeadBezel", dict(lift=.013)),
        ("text", "R", "DEMON", 0, .85, .07), ("patch", "R", rr(-.24, .24, .50, .64, .02), "Trim", dict(mirror=False)), ("ducktail", -2.22, -2.50, .80, .05, "Trim"), ("diffuser",), ("exhaust", [.58], .30, .065, "Titanium"), ("mirrors", .66),
        ("vents", "S", .92, .80, .52, .62, 2),
    ])

# ------------------------------------------------------------------ American sports
# Dodge Viper GTS (1996): blue, white twin stripes, double-bubble roof, side pipes
CARS["bl-viper"] = dict(
    paint="#12349C", paint_metal=.6, stripe="#F1EFE8", side_stripe=False, seat="#1A1A1D", seat_accent="#3A3D45",
    top=[(2.24, .52), (2.16, .60), (1.7, .74), (1.22, .82), (.40, .87), (-.2, .87), (-.9, .89), (-1.4, .93), (-2.0, .93), (-2.22, .84)],
    sh=[(2.24, .40), (1.7, .58), (1.22, .69), (.2, .68), (-1.22, .78), (-2.22, .72)],
    wid=[(2.24, .72), (2.0, .85), (1.4, .945), (.5, .92), (-.4, .92), (-1.3, .96), (-2.22, .82)],
    bot=[(2.24, .18), (1.8, .15), (-1.8, .17), (-2.22, .32)],
    tuck=.10, low=.07, rs=.27, p=2.2, crown=.06, ff=(.02, .055, .45), rf=(.02, .03, .48), nose_r=.12, tail_r=.09, nose_bow=.30, tail_bow=.14, fs=.20,
    cab=dict(x0=.42, x1=-.12, xm=-.42, x2=-.78, x3=-1.62, z=1.205, z1=1.18, z2=1.17, hb=.80, hr=.56, bow=.17, more=[(-1.25, 1.05)],
             win=dict(end=(-.95, -1.10), pillars=[]), rail=.06, rr=.12),
    door=(.26, -.78), hood=(1.9, .40), trunk=None,
    wheels=dict(x=[1.222, -1.222], r=.335, width=.27, width2=.33, rim="star", rim_color="#EDEDED", caliper="#2A2B30"),
    details=[
        ("patch", "F", [(.44, .50), (.66, .49), (.76, .60), (.70, .70), (.54, .66)], "HeadBezel"), ("patch", "F", [(.46, .51), (.65, .502), (.742, .60), (.69, .685), (.55, .647)], "HeadHousing", dict(lift=.008)), ("lamp", "F", .62, .575, .045, "HeadLens", "Chrome"),
        ("patch", "F", rr(-.40, .40, .30, .44, .06), "Trim", dict(mirror=False)), ("ribbon", "F", [(-.40, .37), (.40, .37)], .03, "Paint", dict(mirror=False, lift=.012)), ("ribbon", "F", [(0, .30), (0, .44)], .03, "Paint", dict(mirror=False, lift=.012)),
        ("lamp", "F", .56, .30, .04, "HeadLens", "Trim"), ("stripes", .13, .20, dict(gap=0)), ("patch", "S", [(.78, .28), (.86, .62), (.60, .66), (.42, .60), (.55, .30)], "HeadBezel"), ("vents", "T", 1.35, 1.05, .30, .50, 3),
        ("patch", "R", [(.46, .66), (.74, .64), (.77, .74), (.62, .79), (.48, .77)], "TailLens"), ("patch", "R", rr(-.24, .24, .46, .59, .02), "Trim", dict(mirror=False)), ("text", "R", "VIPER GTS", 0, .72, .055),
        ("ducktail", -1.95, -2.22, .72, .06), ("side_pipes", .72, -.80, .22), ("mirrors", .18), ("bubbles", -.42, .27, .035),
    ])

# Chevrolet Corvette Z06 (C8): mid-engine, sharp intakes, quad centre exhaust
CARS["bl-c8"] = dict(mid=True,
    paint="#F2B705", paint_metal=.45, seat="#1A1A1D", seat_accent="#F2B705", accent="#16171B",
    top=[(2.31, .52), (2.24, .59), (1.8, .72), (1.36, .77), (1.05, .81), (.4, .87), (-.7, .95), (-1.4, 1.0), (-2.1, 1.02), (-2.30, .97)],
    sh=[(2.31, .42), (1.8, .60), (1.36, .69), (.3, .73), (-1.36, .85), (-2.30, .85)],
    wid=[(2.31, .80), (2.1, .90), (1.5, .955), (.6, .92), (-.4, .95), (-1.3, .985), (-2.30, .90)],
    bot=[(2.31, .16), (1.8, .13), (-1.8, .15), (-2.30, .32)],
    tuck=.07, low=.06, rs=.13, p=3.0, crown=.03, ff=(.025, .055, .40), rf=(.025, .025, .46), nose_r=.06, tail_r=.05, nose_bow=.20, tail_bow=.08, sharp=28,
    cab=dict(x0=1.12, x1=.36, xm=.0, x2=-.42, x3=-1.55, z=1.225, z1=1.20, z2=1.19, hb=.80, hr=.58, bow=.18, rr=.07,
             win=dict(end=(-.52, -.74), pillars=[]), rail=.055, header2=.14, rear_side=.16, rear_up=.10),
    door=(.95, -.46), hood=(2.02, 1.08), trunk=(-1.62, -2.22, .74), handle=False,
    wheels=dict(x=[1.36, -1.36], r=.35, width=.28, width2=.34, rim="split5", rim_color="#1E1F24", caliper="#C41E1A", rim_size=.77),
    details=[
        ("patch", "F", [(.42, .50), (.80, .60), (.88, .70), (.78, .665), (.44, .555)], "HeadBezel"), ("patch", "F", [(.46, .517), (.79, .608), (.855, .682), (.77, .650), (.48, .557)], "HeadHousing", dict(lift=.008)), ("ribbon", "F", [(.47, .550), (.78, .648)], .012, "HeadLens", dict(lift=.013)), ("lamp", "F", .70, .612, .020, "HeadLens", None), ("lamp", "F", .60, .582, .020, "HeadLens", None),
        ("patch", "F", [(-.40, .20), (.40, .20), (.44, .34), (-.44, .34)], "Trim", dict(mirror=False)), ("mesh_fill", "F", [(-.40, .20), (.40, .20), (.44, .34), (-.44, .34)], "Carbon", dict(mirror=False, dz=.028)),
        ("patch", "F", [(.52, .20), (.82, .22), (.80, .44), (.56, .36)], "Trim"), ("mesh_fill", "F", [(.52, .20), (.82, .22), (.80, .44), (.56, .36)], "Carbon", dict(dz=.028)), ("splitter", dict(out=.07)),
        ("patch", "S", [(-.40, .36), (-.52, .80), (-.74, .84), (-.96, .70), (-.98, .40)], "HeadBezel"), ("ribbon", "S", [(-.36, .30), (-.50, .82), (-.76, .88)], .03, "Accent", dict(lift=.012)),
        ("patch", "R", [(.44, .77), (.86, .75), (.89, .89), (.52, .91)], "HeadBezel"), ("ribbon", "R", [(.50, .80), (.82, .78), (.85, .865)], .022, "TailLens", dict(lift=.010)), ("ribbon", "R", [(.55, .885), (.70, .875), (.68, .82)], .020, "TailLens", dict(lift=.010)),
        ("patch", "R", rr(-.70, .70, .36, .50, .04), "Trim", dict(mirror=False)), ("exhaust", [.09, .24], .43, .055, "Titanium"), ("patch", "R", rr(-.24, .24, .62, .75, .02), "Trim", dict(mirror=False)), ("text", "R", "CORVETTE", 0, .83, .05),
        ("wing", -2.10, .20, .84, .28, "Carbon", .55, .14), ("diffuser", dict(w=.70, fins=7)), ("mirrors", .86, "Accent"), ("engine_cover", -.85, -1.45, .40), ("vents", "T", 1.75, 1.45, .30, .52, 3),
    ])

# Ford GT (2005): GT40 revival, white stripes, clamshell tail
CARS["bl-fordgt"] = dict(mid=True,
    paint="#C9151B", paint_metal=.3, stripe="#F1EFE8", side_stripe=False, seat="#1A1A1D", seat_accent="#C9CCD1",
    top=[(2.32, .46), (2.24, .55), (1.8, .69), (1.35, .75), (.98, .78), (.3, .82), (-.7, .88), (-1.4, .92), (-2.1, .90), (-2.31, .82)],
    sh=[(2.32, .38), (1.8, .56), (1.35, .65), (.2, .68), (-1.35, .78), (-2.31, .72)],
    wid=[(2.32, .76), (2.1, .88), (1.5, .955), (.6, .93), (-.4, .94), (-1.4, .975), (-2.31, .87)],
    bot=[(2.32, .17), (1.8, .14), (-1.8, .15), (-2.31, .30)],
    tuck=.09, low=.06, rs=.23, p=2.3, crown=.05, ff=(.02, .085, .42), rf=(.02, .05, .50), nose_r=.11, tail_r=.05, nose_bow=.24, tail_bow=.05, fs=.19,
    cab=dict(x0=1.06, x1=.30, xm=.0, x2=-.45, x3=-1.50, z=1.115, z1=1.09, z2=1.08, hb=.78, hr=.52, bow=.18, rr=.10,
             win=dict(end=(-.45, -.60), pillars=[]), rail=.055, header2=.14, rear_side=.16, rear_up=.10),
    door=(.88, -.42), hood=(1.7, 1.04), trunk=None, handle=False,
    wheels=dict(x=[1.355, -1.355], r=.345, width=.27, width2=.33, rim="centerlock", rim_color="#C9CCD1", caliper="#C9CCD1"),
    details=[
        ("patch", "F", [(.52, .46), (.76, .50), (.80, .66), (.70, .70), (.56, .60)], "HeadBezel"), ("patch", "F", [(.54, .475), (.75, .51), (.785, .65), (.70, .682), (.575, .59)], "HeadHousing", dict(lift=.008)), ("lamp", "F", .69, .60, .042, "HeadLens", "Chrome"), ("lamp", "F", .64, .52, .028, "HeadLens", "Chrome"),
        ("patch", "F", rr(-.42, .42, .20, .30, .035), "Trim", dict(mirror=False)), ("patch", "F", rr(.50, .72, .22, .32, .04), "Trim"), ("splitter", dict(out=.05)),
        ("patch", "T", [(1.72, .08), (1.72, .36), (1.38, .42), (1.38, .08)], "HeadBezel"), ("stripes", .14, .20, dict(gap=0)),
        ("ribbon", "S", [(.92, .30), (-.90, .30)], .09, "Stripe"), ("ribbon", "S", [(.92, .365), (-.90, .365)], .012, "Stripe"), ("text", "S", "FORD GT", .15, .30, .06, "Trim", dict(side=1)), ("text", "S", "FORD GT", .15, .30, .06, "Trim", dict(side=-1)),
        ("patch", "S", [(-.55, .50), (-.62, .72), (-.88, .76), (-.94, .56)], "HeadBezel"), ("patch", "R", rr(-.80, .80, .52, .74, .04), "HeadBezel", dict(mirror=False)), ("mesh_fill", "R", rr(-.80, .80, .52, .74, .04), "Carbon", dict(mirror=False, dz=.03)),
        ("lamp", "R", .66, .64, .070, "TailLens", "Chrome", dict(out=.018)), ("exhaust", [.09], .56, .06), ("text", "R", "FORD", 0, .78, .06), ("diffuser", dict(w=.62)), ("ducktail", -2.10, -2.32, .74, .05), ("mirrors", .80), ("engine_cover", -.80, -1.40, .40),
    ])

# Shelby Cobra 427 S/C: open, big hips, side pipes, roll hoop
CARS["bl-cobra"] = dict(frame_m="Chrome",
    paint="#0F2A6B", paint_metal=.5, stripe="#F1EFE8", side_stripe=False, seat="#17181B", seat_accent="#3A3D45", open=True,
    top=[(1.96, .62), (1.90, .70), (1.5, .82), (1.14, .87), (.45, .90), (0, .88), (-.7, .88), (-1.2, .92), (-1.75, .84), (-1.95, .70)],
    sh=[(1.96, .46), (1.5, .62), (1.14, .70), (.2, .66), (-1.14, .76), (-1.95, .56)],
    wid=[(1.96, .50), (1.8, .64), (1.4, .76), (.6, .74), (-.3, .74), (-1.0, .80), (-1.6, .76), (-1.95, .54)],
    bot=[(1.96, .34), (1.6, .22), (-1.5, .22), (-1.95, .42)],
    tuck=.11, low=.10, rs=.28, p=2.0, crown=.09, ff=(.10, .05, .40), rf=(.13, .05, .42), nose_r=.16, tail_r=.15, nose_bow=.24, tail_bow=.20, fs=.22,
    cab=dict(x0=.46, x1=.18, xm=-.10, x2=-.6, x3=-1.0, z=1.20, z1=1.19, z2=1.1, hb=.62, hr=.56, bow=.06, win=dict(end=(-.7, -.9)), rail=.05, header=.02, rr=.05),
    interior_x=(.42, -.95), door=(.30, -.50), hood=(1.52, .50), trunk=(-1.08, -1.70, .40), handle=False,
    wheels=dict(x=[1.145, -1.145], r=.335, width=.24, width2=.29, rim="centerlock", rim_color="#C9CCD1", caliper="#2A2B30", rim_size=.62),
    details=[
        ("patch", "F", rr(-.33, .33, .44, .64, .10), "Chrome", dict(mirror=False)), ("patch", "F", rr(-.31, .31, .455, .625, .085), "Trim", dict(mirror=False, lift=.010)),
        ("lamp", "F", .52, .68, .080, "HeadLens", "Chrome", dict(out=.06, deep=.12)), ("lamp", "F", .54, .53, .035, "Indicator", "Chrome", dict(out=.04, deep=.08)),
        ("stripes", .13, .15, dict(gap=0)), ("scoop", 1.25, .80, .20, .07, "Paint", "F"), ("vents", "S", .72, .52, .50, .66, 4, "HeadBezel"),
        ("lamp", "R", .46, .66, .038, "TailLens", "Chrome", dict(out=.05, deep=.10)), ("lamp", "R", .46, .56, .032, "Indicator", "Chrome", dict(out=.05, deep=.10)), ("text", "R", "COBRA", 0, .70, .06),
        ("side_pipes", .80, -.80, .27, dict(r=.05)), ("roll_hoops", -.78, dict(ys=(.34,), both=False)), ("mirrors", .24, "Chrome", dict(kind="bullet")), ("patch", "R", rr(-.17, .17, .48, .60, .02), "Trim", dict(mirror=False)),
    ])

# ------------------------------------------------------------------ European
# Porsche 911 GT3 RS (992): round lamps, wide hips, light bar, swan-neck wing
CARS["bl-gt3rs"] = dict(mid=True,
    paint="#4FA83D", paint_metal=.25, seat="#1A1A1D", seat_accent="#4FA83D", accent="#16171B",
    top=[(2.28, .56), (2.20, .63), (1.8, .74), (1.23, .80), (.92, .86), (.3, .90), (-.8, .93), (-1.4, .92), (-2.0, .84), (-2.28, .72)],
    sh=[(2.28, .44), (1.8, .60), (1.23, .69), (.2, .74), (-1.23, .80), (-2.0, .72), (-2.28, .60)],
    wid=[(2.28, .74), (2.05, .86), (1.5, .91), (.7, .89), (-.3, .90), (-1.2, .945), (-1.9, .93), (-2.28, .80)],
    bot=[(2.28, .16), (1.8, .13), (-1.8, .15), (-2.28, .28)],
    tuck=.10, low=.06, rs=.26, p=2.2, crown=.06, ff=(.025, .085, .42), rf=(.04, .05, .50), nose_r=.13, tail_r=.12, nose_bow=.26, tail_bow=.16, fs=.19,
    cab=dict(x0=.96, x1=.20, xm=-.12, x2=-.62, x3=-1.85, z=1.29, z1=1.26, z2=1.24, hb=.78, hr=.56, bow=.17, rr=.12, more=[(-1.25, 1.08)],
             win=dict(end=(-.98, -1.12), pillars=[-.50]), rail=.06, rear_up=.40),
    door=(.78, -.42), hood=(1.92, .92), trunk=None,
    wheels=dict(x=[1.228, -1.228], r=.35, width=.27, width2=.33, rim="centerlock", rim_color="#16171B", caliper="#F2C14E", rim_size=.77),
    details=[
        ("oval_lamp", .64, .655, .105, .125), ("patch", "F", rr(-.52, .52, .20, .34, .05), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.52, .52, .20, .34, .05), "Carbon", dict(mirror=False)), ("patch", "F", rr(.58, .78, .22, .35, .05), "Trim"), ("ribbon", "F", [(.56, .40), (.80, .43)], .014, "HeadLens"), ("splitter", dict(out=.07)),
        ("patch", "T", [(1.72, .08), (1.70, .42), (1.36, .46), (1.36, .08)], "HeadBezel"), ("vents", "T", 1.40, 1.05, .60, .66, 1), ("vents", "S", 1.42, 1.0, .76, .82, 3), ("patch", "S", [(.86, .24), (.80, .52), (.70, .54), (.66, .26)], "HeadBezel"),
        ("patch", "S", [(-.62, .66), (-.70, .78), (-.90, .74), (-.86, .58)], "HeadBezel"), ("patch", "R", rr(-.80, .80, .655, .715, .02), "HeadBezel", dict(mirror=False)), ("patch", "R", rr(-.78, .78, .675, .698, .008), "TailLens", dict(mirror=False, lift=.010)), ("patch", "R", rr(.52, .80, .665, .706, .012), "TailLens", dict(lift=.012)),
        ("text", "R", "PORSCHE", 0, .60, .06), ("patch", "R", rr(-.24, .24, .42, .54, .02), "Trim", dict(mirror=False)), ("exhaust", [.09], .32, .058, "Titanium"), ("diffuser", dict(w=.66, fins=7)),
        ("wing", -1.98, .42, .90, .36, "Carbon", .50, .26, dict(swan=True, post_x=.12)), ("wing", -2.10, .46, .90, .14, "Carbon", 0, 0, dict(tilt=-22)), ("vents", "T", -1.62, -1.92, -.34, .34, 5, dict(vertical=True, mirror=False)),
        ("ribbon", "S", [(.70, .30), (-.80, .30)], .10, "Accent"), ("text", "S", "GT3 RS", -.1, .30, .08, "Paint", dict(side=1)), ("text", "S", "GT3 RS", -.1, .30, .08, "Paint", dict(side=-1)), ("mirrors", .70),
    ])

# BMW M3 GTR (E46): silver-blue livery look, kidney grille, power bulge
CARS["bl-m3"] = dict(
    paint="#C3C7CD", paint_metal=.6, stripe="#1F5FD6", side_stripe=False, seat="#1A1A1D", seat_accent="#1F5FD6",
    top=[(2.24, .64), (2.17, .71), (1.8, .79), (1.36, .84), (.84, .90), (.2, .93), (-.9, .95), (-1.55, .97), (-2.05, .99), (-2.24, .93)],
    sh=[(2.24, .54), (1.8, .69), (1.36, .75), (.2, .80), (-1.36, .85), (-2.24, .82)],
    wid=[(2.24, .76), (2.05, .84), (1.5, .875), (.7, .86), (-.7, .86), (-1.6, .885), (-2.24, .82)],
    bot=[(2.24, .18), (1.8, .16), (-1.8, .18), (-2.24, .32)],
    tuck=.055, low=.045, rs=.14, p=2.7, crown=.04, ff=(.05, .02, .42), rf=(.055, .02, .46), nose_r=.08, tail_r=.06, nose_bow=.15, tail_bow=.08,
    cab=dict(x0=.86, x1=.06, xm=-.34, x2=-.92, x3=-1.60, z=1.36, z1=1.33, z2=1.32, hb=.79, hr=.60, bow=.12,
             win=dict(end=(-1.12, -1.32), pillars=[-.62]), rail=.06),
    door=(.70, -.60), hood=(2.02, .84), trunk=(-1.64, -2.16, .66),
    wheels=dict(x=[1.365, -1.365], r=.34, width=.26, width2=.28, rim="bbs", rim_color="#C9A13B", caliper="#1F5FD6"),
    details=[
        ("patch", "F", [(.34, .60), (.70, .595), (.78, .66), (.76, .725), (.36, .69)], "HeadBezel"), ("patch", "F", [(.36, .612), (.69, .607), (.765, .663), (.745, .71), (.375, .678)], "HeadHousing", dict(lift=.008)), ("lamp", "F", .635, .655, .042, "HeadLens", "Chrome"), ("lamp", "F", .485, .647, .042, "HeadLens", "Chrome"),
        ("patch", "F", rr(.025, .27, .60, .69, .035), "Chrome"), ("patch", "F", rr(.04, .255, .612, .678, .026), "Trim", dict(lift=.010)), ("vents", "F", .05, .25, .615, .675, 7, "Chrome", True, dict(w=.006)),
        ("patch", "F", [(-.50, .22), (.50, .22), (.56, .42), (-.56, .42)], "Trim", dict(mirror=False)), ("mesh_fill", "F", [(-.50, .22), (.50, .22), (.56, .42), (-.56, .42)], "Carbon", dict(mirror=False)), ("patch", "F", rr(.62, .76, .25, .38, .04), "Trim"), ("splitter", dict(out=.07)),
        ("ribbon", "T", [(2.1, .36), (.9, .44)], .16, "Stripe"), ("ribbon", "S", [(1.0, .62), (-.9, .30)], .16, "Stripe"), ("ribbon", "S", [(.6, .72), (-1.0, .45)], .05, "Stripe"), ("ribbon", "S", [(-1.85, .55), (-2.15, .75)], .16, "Stripe"),
        ("patch", "S", [(.94, .50), (.93, .64), (.68, .66), (.72, .53)], "HeadBezel"), ("vents", "T", 1.55, 1.2, .14, .24, 3),
        ("patch", "R", [(.40, .73), (.80, .72), (.82, .87), (.44, .87)], "HeadBezel"), ("patch", "R", [(.42, .742), (.79, .732), (.806, .81), (.43, .81)], "TailLens", dict(lift=.008)), ("patch", "R", [(.43, .82), (.807, .82), (.81, .858), (.45, .858)], "Indicator", dict(lift=.008)),
        ("patch", "R", rr(-.24, .24, .68, .80, .02), "Trim", dict(mirror=False)), ("text", "R", "M3", .26, .90, .06), ("wing", -2.02, .28, .80, .27, "Carbon", .55, .18), ("diffuser",), ("exhaust", [.40, .52], .28, .045, "Titanium"), ("mirrors", .62),
    ])

# Mercedes-Benz 300 SL Gullwing (1955)
CARS["bl-300sl"] = dict(
    paint="#BFC3C8", paint_metal=.75, seat="#7A1E1E", seat_accent="#8F2A2A",
    top=[(2.24, .66), (2.17, .74), (1.75, .85), (1.2, .92), (.45, .95), (-.2, .92), (-.9, .92), (-1.4, .90), (-2.0, .76), (-2.26, .60)],
    sh=[(2.24, .48), (1.75, .64), (1.2, .72), (.2, .72), (-1.2, .78), (-2.0, .60), (-2.26, .48)],
    wid=[(2.24, .64), (2.0, .77), (1.5, .85), (.6, .84), (-.4, .84), (-1.2, .87), (-1.9, .78), (-2.26, .58)],
    bot=[(2.24, .30), (1.9, .22), (-1.8, .22), (-2.26, .38)],
    tuck=.12, low=.08, rs=.30, p=2.1, crown=.08, ff=(.03, .06, .48), rf=(.04, .05, .50), nose_r=.15, tail_r=.18, nose_bow=.22, tail_bow=.22, fs=.20,
    cab=dict(x0=.42, x1=-.06, xm=-.38, x2=-.78, x3=-1.48, z=1.29, z1=1.25, z2=1.23, hb=.70, hr=.54, bow=.13, rr=.12,
             win=dict(end=(-.62, -.74), pillars=[]), rail=.07),
    door=(.26, -.68), hood=(1.9, .42), trunk=(-1.54, -2.1, .42), handle=False,
    wheels=dict(x=[1.20, -1.20], r=.335, width=.20, rim="phonedial", rim_color="#D6D8DC", caliper="#2A2B30", rim_size=.62),
    details=[
        ("patch", "F", rr(-.50, .50, .44, .64, .10), "Chrome", dict(mirror=False)), ("patch", "F", rr(-.48, .48, .455, .625, .085), "Trim", dict(mirror=False, lift=.010)), ("ribbon", "F", [(-.46, .54), (.46, .54)], .025, "Chrome", dict(mirror=False, lift=.03)), ("star_badge", .54, .085),
        ("lamp", "F", .63, .715, .085, "HeadLens", "Chrome", dict(out=.05, deep=.12)), ("lamp", "F", .63, .56, .032, "Indicator", "Chrome", dict(out=.05, deep=.08)), ("bumper_bar", True, .36, .07, .06), ("bumper_bar", False, .42, .07, .06),
        ("vents", "S", .92, .56, .52, .64, 3, "Chrome"), ("patch", "S", rr(.54, .94, .50, .66, .03), "HeadBezel", dict(lift=.002)), ("eyebrow", 1.20), ("eyebrow", -1.20), ("ribbon", "T", [(1.6, .26), (.7, .30)], .05, "Paint", dict(lift=.018)),
        ("lamp", "R", .52, .60, .045, "TailLens", "Chrome", dict(out=.04, deep=.10)), ("patch", "R", rr(-.20, .20, .46, .57, .02), "Trim", dict(mirror=False)), ("text", "R", "300 SL", 0, .66, .055), ("exhaust", [-.40], .28, .035), ("mirrors", .22, "Chrome", dict(kind="bullet")),
        ("ribbon", "T", [(-.05, .06), (-.85, .06)], .008, "HeadBezel"),
    ])

# Audi Sport quattro S1 (1985 rally): boxy flares, giant wing, white with red/black bands
CARS["bl-quattro"] = dict(
    paint="#ECEAE4", paint_metal=.1, stripe="#C9151B", side_stripe=False, accent="#F2C14E", seat="#1A1A1D", seat_accent="#C9151B",
    top=[(2.12, .70), (2.06, .78), (1.7, .85), (1.16, .90), (.74, .94), (.1, .96), (-.9, .98), (-1.4, 1.0), (-1.85, 1.0), (-2.05, .96)],
    sh=[(2.12, .62), (1.7, .78), (1.16, .83), (.1, .87), (-1.1, .90), (-2.05, .87)],
    wid=[(2.12, .82), (1.95, .87), (1.4, .89), (.6, .86), (-.5, .86), (-1.3, .89), (-2.05, .86)],
    bot=[(2.12, .24), (1.7, .22), (-1.7, .24), (-2.05, .36)],
    tuck=.03, low=.02, rs=.06, p=4.0, crown=.025, ff=(.075, 0, .36), rf=(.075, 0, .36), nose_r=.04, tail_r=.04, nose_bow=.04, tail_bow=.03, sharp=25,
    cab=dict(x0=.78, x1=.14, xm=-.30, x2=-.88, x3=-1.48, z=1.36, z1=1.33, z2=1.32, hb=.78, hr=.62, bow=.07, rr=.05, glass_curve=.012,
             win=dict(end=(-1.02, -1.26), pillars=[-.52]), rail=.055),
    door=(.64, -.46), hood=(1.94, .76), trunk=(-1.52, -1.98, .68), lip=.05, lip_out=.02,
    wheels=dict(x=[1.13, -1.10], r=.33, width=.27, rim="bbs", rim_color="#EDEDED", caliper="#C41E1A", rim_size=.70),
    details=[
        ("patch", "F", rr(-.80, .80, .60, .755, .02), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.44, .44, .61, .745, .02), "Carbon", dict(mirror=False, dz=.022)), ("patch", "F", rr(.47, .62, .615, .74, .015), "HeadHousing", dict(lift=.009)), ("patch", "F", rr(.64, .79, .615, .74, .015), "HeadHousing", dict(lift=.009)), ("lamp", "F", .545, .678, .045, "HeadLens", None, dict(out=.014)), ("lamp", "F", .715, .678, .045, "HeadLens", None, dict(out=.014)), ("rings_badge", .678),
        ("patch", "F", rr(-.66, .66, .30, .48, .02), "Trim", dict(mirror=False)), ("mesh_fill", "F", rr(-.66, .66, .30, .48, .02), "Disc", dict(mirror=False, dz=.035)), ("splitter", dict(out=.12)), ("rally_lamps", .60),
        ("ribbon", "S", [(1.0, .50), (-.62, .50)], .10, "Stripe"), ("ribbon", "S", [(1.0, .41), (-.62, .41)], .05, "Accent"), ("ribbon", "S", [(1.0, .36), (-.62, .36)], .03, "Trim"), ("patch", "T", [(1.9, 0), (1.9, .30), (.85, .62), (.85, 0)], "Stripe"), ("vents", "T", 1.60, 1.10, .18, .40, 4),
        ("patch", "R", rr(-.80, .80, .72, .86, .02), "HeadBezel", dict(mirror=False)), ("patch", "R", rr(.36, .79, .735, .845, .015), "TailLens", dict(lift=.008)), ("text", "R", "quattro", 0, .79, .075), ("patch", "R", rr(-.55, .55, .45, .62, .02), "Trim", dict(mirror=False)), ("mesh_fill", "R", rr(-.55, .55, .45, .62, .02), "Carbon", dict(mirror=False)),
        ("wing", -1.92, .34, .86, .34, "Paint", .92, .30, dict(post_m="Paint")), ("wing", -1.80, .20, .84, .22, "Trim", 0, 0), ("exhaust", [-.44], .30, .055, "Titanium"), ("mirrors", .56),
    ])

# ------------------------------------------------------------------ Exotic
# Ferrari F40: wedge nose, NACA ducts, louvred rear window, integrated wing
CARS["bl-f40"] = dict(mid=True,
    paint="#C8101A", paint_metal=.2, seat="#B3202A", seat_accent="#8F1A20",
    top=[(2.18, .40), (2.10, .48), (1.7, .60), (1.22, .70), (.92, .76), (.3, .82), (-.7, .90), (-1.3, .93), (-2.0, .94), (-2.18, .90)],
    sh=[(2.18, .32), (1.7, .50), (1.22, .61), (.2, .70), (-1.22, .81), (-2.18, .78)],
    wid=[(2.18, .82), (2.0, .90), (1.5, .95), (.6, .93), (-.4, .96), (-1.3, .985), (-2.18, .93)],
    bot=[(2.18, .16), (1.8, .13), (-1.8, .15), (-2.18, .30)],
    tuck=.05, low=.05, rs=.12, p=3.0, crown=.03, ff=(.0, .045, .40), rf=(.0, .02, .45), nose_r=.07, tail_r=.04, nose_bow=.16, tail_bow=.03, sharp=30,
    cab=dict(x0=1.0, x1=.28, xm=-.05, x2=-.48, x3=-1.80, z=1.125, z1=1.10, z2=1.09, hb=.80, hr=.56, bow=.16, rr=.07, more=[(-1.15, 1.00)],
             win=dict(end=(-.62, -.80), pillars=[-.30]), rail=.055, rear_side=.10, rear_up=.12),
    door=(.82, -.40), hood=(1.86, .96), trunk=None, handle=False,
    wheels=dict(x=[1.225, -1.225], r=.33, width=.27, width2=.33, rim="star", rim_color="#C9CCD1", caliper="#2A2B30"),
    details=[
        ("ribbon", "T", [(1.80, .46), (1.78, .74), (1.52, .78), (1.52, .48), (1.80, .46)], .008, "HeadBezel"), ("patch", "F", rr(.42, .80, .335, .405, .02), "HeadHousing"), ("patch", "F", rr(.66, .79, .345, .395, .015), "Indicator", dict(lift=.008)), ("lamp", "F", .52, .37, .026, "HeadLens", None),
        ("patch", "F", rr(-.34, .34, .19, .29, .02), "Trim", dict(mirror=False)), ("patch", "F", rr(.42, .74, .19, .29, .02), "Trim"), ("splitter", dict(out=.05)),
        ("naca", 1.42, .30), ("naca_side", .10, .46), ("patch", "S", [(-.66, .40), (-.72, .66), (-.92, .66), (-.98, .40)], "HeadBezel"), ("vents", "S", -1.52, -1.86, .58, .74, 4), ("ribbon", "S", [(1.6, .385), (-2.05, .385)], .014, "HeadBezel"),
        ("patch", "R", rr(-.90, .90, .54, .78, .02), "HeadBezel", dict(mirror=False)), ("mesh_fill", "R", rr(-.90, .90, .54, .78, .02), "Carbon", dict(mirror=False, dz=.028)), ("lamp", "R", .75, .665, .065, "TailLens", "Trim", dict(out=.018)), ("lamp", "R", .57, .665, .065, "TailLens", "Trim", dict(out=.018)),
        ("exhaust", [0, .10], .40, .042), ("patch", "R", rr(-.24, .24, .60, .72, .01), "Trim", dict(mirror=False, lift=.012)), ("text", "R", "F40", 0, .82, .06), ("louvers", -.72, -1.62, .50),
        ("wing", -2.02, .30, .955, .30, "Paint", .965, 0, dict(post_m="Paint", tilt=-2)), ("side_fins", -1.86, -2.16, .30), ("diffuser", dict(w=.7, fins=5)), ("mirrors", .74),
    ])

# Lamborghini Countach LP5000 QV: the poster wedge
CARS["bl-countach"] = dict(mid=True,
    paint="#F1F0EC", paint_metal=.1, seat="#B3202A", seat_accent="#8F1A20",
    top=[(2.07, .36), (2.02, .43), (1.6, .56), (1.22, .68), (1.02, .74), (.3, .84), (-.6, .94), (-1.2, .96), (-1.9, .92), (-2.07, .86)],
    sh=[(2.07, .31), (1.6, .48), (1.22, .59), (.2, .68), (-1.2, .80), (-2.07, .74)],
    wid=[(2.07, .84), (1.9, .90), (1.3, .93), (.6, .92), (-.4, .945), (-1.2, .97), (-2.07, .88)],
    bot=[(2.07, .17), (1.7, .14), (-1.7, .16), (-2.07, .34)],
    tuck=.10, low=.03, rs=.05, p=5.0, crown=.02, belly=.42, ff=(.05, .015, .36), rf=(.06, .0, .38), nose_r=.03, tail_r=.04, nose_bow=.08, tail_bow=.03, sharp=22,
    cab=dict(x0=1.10, x1=.18, xm=-.08, x2=-.42, x3=-1.55, z=1.075, z1=1.06, z2=1.05, hb=.76, hr=.48, bow=.08, rr=.04, glass_curve=.0,
             win=dict(end=(-.50, -.72), pillars=[-.18]), rail=.05, rear_side=.22, rear_up=.50, header2=.03),
    door=(.92, -.40), hood=(1.80, 1.06), trunk=None, handle=False, lip=.05, lip_out=.03,
    wheels=dict(x=[1.225, -1.225], r=.325, width=.27, width2=.36, rim="phonedial", rim_color="#C9A13B", caliper="#2A2B30"),
    details=[
        ("patch", "F", rr(-.80, .80, .325, .385, .01), "Trim", dict(mirror=False)), ("patch", "F", rr(.50, .79, .333, .378, .01), "Indicator", dict(lift=.008)), ("patch", "F", rr(.30, .48, .333, .378, .01), "HeadHousing", dict(lift=.008)),
        ("ribbon", "T", [(1.76, .40), (1.74, .70), (1.50, .72), (1.50, .40), (1.76, .40)], .008, "HeadBezel"), ("patch", "F", rr(-.50, .50, .19, .27, .02), "Trim", dict(mirror=False)), ("splitter", dict(out=.09)),
        ("naca_side", -.05, .56, dict(L=.95, h=.20)), ("scoop_side", -.62, -1.02, .86, .15, dict(out=.10, m="HeadBezel")), ("patch", "S", [(-.60, .42), (-.62, .54), (-.90, .56), (-.92, .42)], "HeadBezel"),
        ("patch", "R", [(-.80, .62), (.80, .62), (.72, .80), (-.72, .80)], "HeadBezel", dict(mirror=False)), ("patch", "R", [(.40, .66), (.77, .66), (.72, .765), (.42, .765)], "TailLens", dict(lift=.008)), ("patch", "R", [(.62, .72), (.745, .72), (.72, .765), (.60, .765)], "Indicator", dict(lift=.012)),
        ("patch", "R", rr(-.24, .24, .645, .775, .01), "Trim", dict(mirror=False, lift=.008)), ("text", "R", "COUNTACH", 0, .56, .055), ("exhaust", [.34, .46], .33, .045), ("wing", -1.98, .30, .98, .34, "Paint", .62, .10, dict(post_m="Paint", tilt=-3)), ("vents", "T", -.85, -1.45, .28, .62, 6, dict(vertical=True)), ("mirrors", .78, "Trim"), ("diffuser", dict(w=.6)),
    ])

# Lamborghini Aventador SVJ
CARS["bl-svj"] = dict(mid=True,
    paint="#7DBE1E", paint_metal=.5, seat="#1A1A1D", seat_accent="#7DBE1E", accent="#16171B",
    top=[(2.46, .42), (2.38, .50), (1.9, .65), (1.40, .74), (1.12, .79), (.3, .87), (-.7, .97), (-1.4, 1.0), (-2.2, .95), (-2.45, .86)],
    sh=[(2.46, .34), (1.9, .53), (1.40, .63), (.2, .70), (-1.35, .84), (-2.45, .74)],
    wid=[(2.46, .84), (2.2, .95), (1.5, 1.0), (.6, .96), (-.4, .985), (-1.3, 1.02), (-2.45, .93)],
    bot=[(2.46, .15), (2.0, .12), (-1.9, .14), (-2.45, .34)],
    tuck=.09, low=.05, rs=.07, p=4.2, crown=.025, belly=.42, ff=(.02, .05, .40), rf=(.02, .02, .44), nose_r=.04, tail_r=.05, nose_bow=.30, tail_bow=.08, sharp=22,
    cab=dict(x0=1.20, x1=.30, xm=.0, x2=-.36, x3=-1.60, z=1.135, z1=1.115, z2=1.11, hb=.80, hr=.52, bow=.18, rr=.05, glass_curve=.02,
             win=dict(end=(-.40, -.66), pillars=[]), rail=.05, rear_side=.20, rear_up=.12, header2=.12),
    door=(1.0, -.38), hood=(2.0, 1.16), trunk=None, handle=False,
    wheels=dict(x=[1.35, -1.35], r=.355, width=.28, width2=.37, rim="blade", rim_color="#1E1F24", caliper="#F2C14E", rim_size=.78),
    details=[
        ("patch", "F", [(.52, .43), (.88, .52), (.92, .62), (.80, .575), (.54, .49)], "HeadBezel"), ("ribbon", "F", [(.57, .452), (.72, .49), (.70, .535), (.84, .575)], .014, "HeadLens", dict(lift=.010)), ("lamp", "F", .80, .535, .022, "HeadLens", None),
        ("patch", "F", [(.10, .18), (.46, .18), (.88, .40), (.80, .42), (.38, .33), (.10, .30)], "Trim"), ("ribbon", "F", [(.44, .19), (.66, .40)], .022, "Accent", dict(lift=.02)), ("splitter", dict(out=.08)), ("patch", "T", [(1.9, .10), (1.86, .40), (1.45, .52), (1.45, .30)], "HeadBezel"),
        ("patch", "S", [(-.18, .30), (-.40, .78), (-.86, .84), (-.98, .60), (-.96, .30)], "HeadBezel"), ("ribbon", "S", [(.80, .26), (-.10, .34), (-.36, .80)], .035, "Accent", dict(lift=.012)), ("ribbon", "S", [(.90, .20), (-.96, .20)], .06, "Accent"),
        ("patch", "R", [(-.88, .52), (.88, .52), (.84, .78), (-.84, .78)], "HeadBezel", dict(mirror=False)), ("mesh_fill", "R", [(-.88, .52), (.88, .52), (.84, .78), (-.84, .78)], "Carbon", dict(mirror=False, dz=.035)),
        ("ribbon", "R", [(.40, .70), (.52, .76), (.56, .69), (.68, .75), (.72, .68), (.84, .74)], .022, "TailLens", dict(lift=.014)), ("exhaust", [.11], .62, .065, "Titanium"), ("text", "R", "SVJ", .0, .81, .05), ("patch", "R", rr(-.24, .24, .38, .50, .01), "Trim", dict(mirror=False)),
        ("wing", -2.24, .30, .92, .36, "Carbon", .30, .20, dict(post_x=.10)), ("diffuser", dict(w=.80, fins=8)), ("mirrors", .86, "Accent"), ("vents", "T", -.70, -1.45, .10, .44, 5, dict(vertical=True, w=.03)),
    ])

# Bugatti Chiron: horseshoe grille, C-line, two-tone, centre spine
CARS["bl-chiron"] = dict(mid=True,
    paint="#1E5FD0", paint_metal=.6, stripe="#0E1B3A", side_stripe=False, accent="#0E1530", seat="#7A4A2A", seat_accent="#8F5A34",
    top=[(2.27, .60), (2.20, .68), (1.8, .78), (1.36, .83), (1.02, .87), (.3, .92), (-.7, .97), (-1.4, .98), (-2.05, .93), (-2.27, .84)],
    sh=[(2.27, .46), (1.8, .63), (1.36, .71), (.2, .74), (-1.35, .84), (-2.27, .72)],
    wid=[(2.27, .82), (2.05, .93), (1.5, .99), (.6, .955), (-.4, .97), (-1.3, 1.01), (-2.27, .90)],
    bot=[(2.27, .16), (1.8, .13), (-1.8, .15), (-2.27, .30)],
    tuck=.09, low=.05, rs=.24, p=2.3, crown=.05, ff=(.02, .06, .44), rf=(.02, .03, .50), nose_r=.10, tail_r=.07, nose_bow=.24, tail_bow=.12, fs=.20,
    cab=dict(x0=1.10, x1=.34, xm=.0, x2=-.42, x3=-1.62, z=1.21, z1=1.18, z2=1.17, hb=.81, hr=.55, bow=.20, rr=.11,
             win=dict(end=(-.36, -.52), pillars=[]), rail=.06, rear_side=.24, rear_up=.35, header2=.16),
    door=(.92, -.40), hood=(1.95, 1.06), trunk=None, handle=False,
    wheels=dict(x=[1.355, -1.355], r=.36, width=.30, width2=.37, rim="turbine", rim_color="#C9CCD1", caliper="#1E5FD0", rim_size=.77),
    details=[
        ("horseshoe", .27, .22, .68), ("patch", "F", [(.50, .585), (.90, .61), (.90, .685), (.52, .645)], "HeadBezel"), *[("patch", "F", rr(.525 + i * .09, .595 + i * .09, .600 + i * .006, .640 + i * .008, .008), "HeadLens", dict(lift=.009)) for i in range(4)],
        ("patch", "F", [(.36, .22), (.84, .24), (.80, .44), (.42, .46)], "Trim"), ("mesh_fill", "F", [(.36, .22), (.84, .24), (.80, .44), (.42, .46)], "Carbon", dict(dz=.03)), ("splitter", dict(out=.05)), ("cline",), ("rear_half", -.30), ("spine",),
        ("patch", "R", [(-.84, .56), (.84, .56), (.86, .74), (-.86, .74)], "HeadBezel", dict(mirror=False)), ("mesh_fill", "R", [(-.84, .56), (.84, .56), (.86, .70), (-.86, .70)], "Carbon", dict(mirror=False, dz=.03)), ("ribbon", "R", [(-.86, .755), (.86, .755)], .018, "TailLens", dict(mirror=False, lift=.010)),
        ("exhaust", [.12, .24], .36, .05, "Titanium"), ("text", "R", "BUGATTI", 0, .66, .06), ("diffuser", dict(w=.72, fins=7)), ("wing", -2.02, .16, .82, .30, "Paint", .45, 0), ("mirrors", .84),
    ])
