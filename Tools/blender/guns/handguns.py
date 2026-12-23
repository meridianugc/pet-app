"""Pistols and revolvers, built to their real overall sizes."""
from gunlib import *

def pistol(end, slide=(46, 74), sw=25, rear=-46, slide_m="Blued", frame_m="Polymer", grip=None, grip_m=None, gw=30, fw=None,
           dust=(30, None), gd=(22, 72, 0), sq=False, hammer=None, serr=6, front_serr=0, rail_x=None, barrel=None, top=0.8,
           nose=3, panels=None, mag_base="Polymer", slim_top=None, open_top=None, safety=False, tang=None, bore_r=5.2, sight="Dark", port=(18, 52)):
    z0, z1 = slide; fw = fw or sw - 1; bz = z0 + (z1 - z0) * 0.56
    grip = grip or [(24, 34), (12, -8, 8), (4, -60), (-46, -56), (-30, 0, 20), (-34, 22, 8), (-52, 36, 4), (-50, 46), (24, 46)]
    dz, dx = dust[0], dust[1] or end - 14
    # frame and grip
    prof([(-40, z0 + 1), (-40, z0 - 12), (24, z0 - 16), (gd[1] + 2, dz, 2), (dx, dz + 1, 5), (dx + 2, z0 + 1)], fw, frame_m, 0, 1)
    prof(grip, gw, grip_m or frame_m, 0, 7 if panels is None else 3, seg=3)
    if panels:
        pm, pts = panels; prof(pts, gw + 6, pm, 3, 5.5, seg=3)
    guard(gd[0], gd[1], dz + 4, gd[2], frame_m, 10, 4, sq); trigger(43, dz + 5, 24, "Park" if frame_m != "Stainless" else "Stainless")
    # slide
    if open_top:      # Beretta style: the barrel shows through the top of the slide
        a, b = open_top
        prof([(rear, z0), (end, z0), (end, z1, 4), (b, z1), (b, z1 - 11), (a, z1 - 11), (a, z1), (rear, z1, 4)], sw, slide_m, 0, 1.2)
        bar(a - 5, end + 5, bz + 3, 8, slide_m)
    else: prof([(rear, z0), (end, z0, nose), (end, z1, nose), (rear, z1, 4)], sw, slide_m, 0, 1.6, top=top)
    if serr: ribs(rear + 6, rear + 6 + serr * 4, z0 + 3, z1 - 8, sw, serr, slide_m, 1, 0.5)
    if front_serr: ribs(end - 34, end - 34 + front_serr * 4, z0 + 3, z1 - 8, sw, front_serr, slide_m, 1, 0.5)
    if not open_top:
        slot(port[0], port[1], z1 - 13, z1 - 3, sw * 0.95, "Worn", -1, 0.7); box(port[0], port[1], z1 - 6, z1 + 0.35, sw * 0.52, "Worn", 0.3)
    r = barrel or 7
    bar(end - 6, end + 1.2, bz, r, "Worn" if slide_m != "Stainless" else "Stainless"); muzzle(end + 1.2, bz, bore_r)
    # sights and controls
    prof([(rear + 5, z1 - 1), (rear + 18, z1 - 1), (rear + 15, z1 + 6), (rear + 7, z1 + 6)], 20, "Park", 0, 0.7)
    prof([(end - 14, z1 - 1), (end - 4, z1 - 1), (end - 7, z1 + 5.5), (end - 11, z1 + 5.5)], 4, "Park", 0, 0.5)
    for y in (-5.5, 5.5): pin(rear + 5, z1 + 3.4, 0.1, 0.1, "White", y); 
    box(rear + 4.4, rear + 5.2, z1 + 2, z1 + 4.6, 3, "White", 0, -6); box(rear + 4.4, rear + 5.2, z1 + 2, z1 + 4.6, 3, "White", 0, 6)
    prof([(16, z0 - 4), (48, z0 - 6), (48, z0 - 2), (30, z0 + 1), (16, z0 + 1)], 3, "Park", 1, 0.5, y=fw / 2 + 1)      # slide stop
    pin(18, z0 - 24, 3, 4.5, "Park", y=fw / 2 + 1.5); pin(44, z0 - 8, fw + 1.4, 2.2, "Park"); pin(-24, z0 - 9, fw + 1.2, 1.8, "Park")
    if safety:
        prof([(-34, z0 - 5), (-12, z0 - 4), (-10, z0), (-34, z0 + 4)], fw + 7, "Park", 1.5, 0.8); pin(-32, z0 - 1, fw + 8, 3.5, "Park")
    if hammer == "spur": strip([(-44, z0 + 2), (-54, z0 + 16), (-66, z0 + 21)], 7, 8, "Park", 6)
    if hammer == "ring": strip([(-42, z0 + 2), (-53, z0 + 12), (-55, z0 + 20)], 9, 8, "Park", 6); pin(-54, z0 + 19, 8.6, 2.4, "Dark")
    if tang: prof(tang, fw * 0.8, frame_m, 4, 2)
    if rail_x:
        for k in range(rail_x[2]): slot(rail_x[0] + k * 9, rail_x[0] + k * 9 + 4, dz + 0.5, dz + 7, fw)
        box(rail_x[0] - 4, rail_x[1], dz + 9, dz + 11, fw + 1.6, frame_m, 0.4)
    # magazine floor plate
    b = sorted([p for p in grip], key=lambda p: p[1])[:2]; b = sorted(b)
    prof([(b[0][0] - 1, b[0][1] + 1), (b[1][0] + 5, b[1][1] + 1), (b[1][0] + 5, b[1][1] - 7), (b[0][0] - 1, b[0][1] - 7)], gw - 3, mag_base, 2, 1.5)

def glock17():
    pistol(138, (46, 75), 25.5, top=0.96, nose=2, sq=True, gd=(22, 74, -1), rail_x=(84, 124, 1), serr=7,
           grip=[(24, 34), (14, 2, 6), (15, -12, 5), (12, -28, 5), (5, -66), (-46, -62), (-36, -22, 14), (-30, 14, 10), (-46, 38, 5), (-50, 46), (24, 46)])
    for z in (-14, -32): ribs(-18, 6, z - 5, z + 5, 30, 5, "Polymer", 0, 0.5)
def m1911():
    pistol(170, (46, 73), 23.5, -50, "Blued", "Blued", gw=24, dust=(31, 128), gd=(20, 66, 0), hammer="spur", safety=True, serr=9, barrel=8.5, bore_r=5.8, top=0.62,
           grip=[(24, 34), (17, -6, 6), (3, -66), (-41, -58), (-30, -4, 18), (-32, 18, 10), (-60, 32, 3), (-54, 44), (24, 46)],
           panels=("Wood", [(14, 24), (12, -6), (0, -58), (-34, -52), (-24, -4), (-22, 24)]), mag_base="Blued")
    bar(120, 171, 52, 5.5, "Blued")
    for x, z in ((-2, 18), (-15, -46)): pin(x, z, 30.4, 2.8, "Worn")
def m9():
    pistol(170, (46, 74), 27, -50, "Park", "Park", gw=29, dust=(29, 138), gd=(20, 74, -4), sq=True, hammer="ring", safety=True, serr=9, open_top=(22, 146), bore_r=4.8,
           grip=[(24, 34), (16, -4, 8), (4, -68), (-46, -60), (-34, -8, 20), (-33, 16, 12), (-58, 34, 4), (-54, 45), (24, 46)],
           panels=("Polymer", [(14, 24), (13, -6), (1, -60), (-40, -54), (-28, -8), (-26, 24)]), mag_base="Park")
def p226():
    pistol(148, (46, 78), 27, -46, "Park", "Park", gw=30, dust=(28, 130), gd=(20, 74, -4), sq=True, hammer="spur", serr=9, rail_x=(88, 126, 2), top=0.78,
           grip=[(24, 34), (15, -4, 8), (4, -68), (-46, -62), (-34, -10, 18), (-32, 16, 10), (-54, 36, 4), (-50, 46), (24, 46)],
           panels=("Polymer", [(15, 26), (13, -6), (2, -62), (-44, -56), (-32, -10), (-30, 22)]), mag_base="Park")
    prof([(0, 38), (18, 40), (18, 44), (0, 44)], 34, "Park", 1, 0.6)
def usp45():
    pistol(152, (46, 79), 29, -48, "Blued", "Polymer", gw=32, dust=(27, 144), gd=(20, 80, -6), sq=True, hammer="spur", serr=8, rail_x=(94, 138, 1), top=0.7, bore_r=5.8, safety=True, barrel=8,
           grip=[(24, 34), (15, -4, 8), (6, -72), (-46, -66), (-34, -10, 18), (-32, 16, 10), (-56, 36, 4), (-52, 46), (24, 46)])
    ribs(-26, 6, -50, 2, 32, 9, "Polymer", -6, 0.5)
def cz75():
    pistol(158, (50, 72), 22, -48, "Blued", "Blued", gw=25, fw=26, dust=(29, 148), gd=(18, 70, -4), hammer="ring", serr=9, top=0.72,
           grip=[(24, 34), (14, -4, 8), (3, -68), (-46, -60), (-33, -8, 20), (-30, 16, 14), (-62, 36, 4), (-54, 48), (24, 50)],
           panels=("Polymer", [(13, 26), (11, -6), (0, -60), (-40, -54), (-28, -8), (-26, 24)]), mag_base="Blued", safety=True)
def deagle():
    pistol(214, (50, 90), 32, -52, "Nickel", "Nickel", gw=33, dust=(27, 176), gd=(22, 84, -8), sq=True, hammer="spur", serr=9, top=0.45, bore_r=6.6, barrel=10, port=(14, 58),
           grip=[(26, 34), (16, -4, 8), (6, -78), (-52, -70), (-38, -10, 18), (-34, 16, 10), (-60, 38, 4), (-56, 50), (26, 50)],
           panels=("Rubber", [(17, 28), (14, -6), (4, -72), (-50, -64), (-37, -10), (-34, 24)]), mag_base="Park", safety=True)
    rail(92, 196, 88, 15, "Nickel"); box(66, 68, 50, 90, 32.6, "Dark", 0)
def hipower():
    pistol(152, (48, 73), 23, -48, "Blued", "Blued", gw=25, dust=(31, 118), gd=(18, 66, -2), hammer="ring", serr=9, top=0.6, safety=True,
           grip=[(24, 34), (14, -4, 8), (4, -64), (-44, -57), (-33, -8, 20), (-30, 16, 14), (-58, 36, 4), (-54, 47), (24, 48)],
           panels=("Wood", [(13, 25), (11, -6), (1, -57), (-39, -51), (-28, -8), (-26, 24)]), mag_base="Blued")
    bar(100, 151, 52, 5.5, "Blued")
def ppk():
    pistol(108, (40, 65), 22, -42, "Blued", "Blued", gw=24, dust=(27, 92), gd=(16, 60, 2), hammer="ring", serr=8, top=0.62, bore_r=4, barrel=6, port=(14, 38),
           grip=[(20, 28), (12, -4, 8), (6, -42), (-36, -40), (-28, -4, 16), (-28, 14, 12), (-50, 30, 4), (-46, 40), (20, 40)],
           panels=("Bakelite", [(13, 22), (11, -4), (5, -38), (-37, -36), (-29, -4), (-26, 20)]), mag_base="Bakelite")
    prof([(4, -46), (18, -50, 4), (18, -44, 3), (6, -40)], 20, "Bakelite", 2, 2)
def fiveseven():
    pistol(162, (46, 76), 27, -48, "Polymer", "Polymer", gw=31, dust=(29, 156), gd=(20, 78, -4), sq=True, serr=7, front_serr=0, rail_x=(92, 142, 3), top=0.8, bore_r=3, barrel=6,
           grip=[(26, 34), (17, -4, 8), (8, -70), (-46, -64), (-34, -10, 18), (-31, 16, 10), (-56, 36, 4), (-52, 46), (26, 46)])
    ribs(-28, 8, -52, 4, 31, 10, "Polymer", -7, 0.5)
def mp9():
    pistol(140, (46, 75), 27, -48, "Park", "Polymer", gw=31, dust=(29, 134), gd=(22, 76, -2), rail_x=(88, 126, 1), serr=0, top=0.74,
           grip=[(24, 34), (15, -2, 8), (6, -68), (-44, -62), (-36, -14, 20), (-30, 14, 12), (-52, 38, 4), (-50, 46), (24, 46)])
    for k in range(5):
        for s in (-1, 1): strip([(-40 + k*5, 49), (-43 + k*5, 57), (-38 + k*5, 68)], 2, 1, "Park", 5, 0.2, s * 13.4)
    ribs(-30, 6, -44, 0, 31, 9, "Polymer", -4, 0.5)
def makarov():
    pistol(112, (42, 66), 23, -46, "Blued", "Blued", gw=25, dust=(28, 84), gd=(16, 62, 0), hammer="ring", serr=9, top=0.6, bore_r=4.6, barrel=7, port=(12, 40),
           grip=[(20, 28), (12, -4, 8), (4, -54), (-42, -48), (-31, -6, 18), (-30, 14, 12), (-54, 32, 4), (-50, 42), (20, 42)],
           panels=("Bakelite", [(13, 24), (11, -4), (3, -49), (-43, -44), (-32, -6), (-28, 24)]), mag_base="Blued")
    pin(-14, -10, 31.5, 4, "Worn"); prof([(-42, 56), (-22, 58), (-22, 62), (-42, 63)], 3, "Park", 1, 0.6, y=12.5)
def luger():
    prof([(24, 30), (14, -6, 6), (-8, -76), (-52, -62), (-34, 6, 16), (-48, 34, 6), (-52, 46), (24, 46)], 24, "Blued", 0, 3)
    prof([(14, 26), (8, -8), (-12, -68), (-46, -57), (-28, 8), (-24, 28)], 31, "Wood", 3, 4, seg=3)
    prof([(-56, 42), (66, 42), (72, 50), (72, 62), (62, 69, 5), (-20, 69), (-56, 60, 8)], 22, "Blued", 1, 1.5)
    prof([(20, 42), (74, 42), (74, 28, 4), (24, 26)], 20, "Blued", 1, 1.5)
    lathe([(66, 12), (72, 11), (74, 9.5), (150, 7.4), (150, 8.6), (167, 8.6), (168, 8)], 58, "Blued"); muzzle(168, 58, 4.5)
    prof([(152, 65), (164, 65), (161, 76), (157, 76)], 4, "Blued", 0, 0.5)
    prof([(-52, 66), (-46, 77, 3), (10, 74, 3), (40, 71), (40, 66)], 13, "Blued", 1, 1)             # toggle
    pin(-18, 72, 32, 10.5, "Blued"); pin(-18, 72, 34, 7, "Worn"); pin(-52, 62, 20, 5, "Blued"); pin(22, 64, 25, 4, "Worn")
    guard(18, 62, 30, -4, "Blued", 9, 3.4, r=22); trigger(40, 32, 25, "Worn")
    prof([(-46, 48), (-38, 50), (-32, 38), (-38, 34)], 27, "Worn", 1, 0.8); pin(-30, -72, 28, 7, "WoodPale")

def revolver(end, bz=66, cyl=(18, 58, 21.5), frame_m="Blued", grip_m="Wood", grip=None, barrel_r=8.5, lug=None, rib=None, rod_side=None, bore=4.6, sa=False, sight_h=8, gw=33, gz=-4):
    c0, c1, cr = cyl; cz = bz - cr * 0.62; m = frame_m
    # frame: a top strap, a front post and the lock housing around the cylinder window
    prof([(-34, cz - 24), (6, cz - 34, 6), (c1 + 12, cz - 27, 6), (c1 + 14, bz + 9), (-6, bz + 12, 4), (-24, bz + 6, 8), (-42, cz + 6, 8)] , 13, m, 0, 1.4)
    prof([(-36, cz - 22), (4, cz - 32, 6), (c0 - 1, cz - 24), (c0 - 1, bz + 6), (-6, bz + 9, 4), (-26, bz + 2, 9), (-42, cz + 4, 8)], 18, m, 0, 2.5)
    lathe([(c0, cr - 1.2), (c0 + 1.2, cr), (c1 - 8, cr), (c1, cr - 2.2)], cz, m, v=36)
    for k in range(6):      # flutes and chambers
        a = math.radians(60 * k + 30); y, z = cr * math.cos(a), cz + cr * math.sin(a)
        rod((c0 + 15, y * 1.015, cz + (z - cz) * 1.015), (c1 - 1, y * 1.0, cz + (z - cz) * 1.0), 3.6, "Dark")
        a = math.radians(60 * k); rod((c1 - 0.5, cr * .62 * math.cos(a), cz + cr * .62 * math.sin(a)), (c1 + 0.3, cr * .62 * math.cos(a), cz + cr * .62 * math.sin(a)), 4.6, "Dark")
    lathe([(c1 + 2, barrel_r), (c1 + 14, barrel_r + 1.5), (c1 + 20, barrel_r), (end, barrel_r * 0.96)], bz, m); muzzle(end, bz, bore)
    if lug: prof([(c1 + 12, bz - 4), (lug, bz - 4), (lug, bz - 14, 5), (lug - 8, bz - 21, 5), (c1 + 12, bz - 22)], 15, m, 0, 3.5, seg=3); bar(c1 + 10, (lug if lug < end - 20 else end - 45), bz - 15, 3.5, "Worn")
    if rib:
        box(c1 + 10, end - 1, bz + barrel_r + 1, bz + barrel_r + 5, 8, m, 0.8); box(c1 + 10, end - 1, bz + barrel_r - 3, bz + barrel_r + 2, 5, m, 0.3)
        if rib > 1:
            n = rib
            for k in range(n): slot(c1 + 22 + k * (end - c1 - 40) / n, c1 + 22 + (k + 0.55) * (end - c1 - 40) / n, bz + barrel_r - 1.6, bz + barrel_r + 1.6, 6.4)
    if rod_side: lathe([(c1 + 12, 5), (end - 30, 5), (end - 28, 4)], bz - barrel_r - 5, m, y=-6); pin(end - 34, bz - barrel_r - 5, 12, 3.6, "Worn", y=-10)
    zt = bz + barrel_r + (4 if rib else 0)
    prof([(end - 26, zt - 1), (end - 3, zt - 1), (end - 5, zt + sight_h), (end - 11, zt + sight_h)], 3.2, m, 0, 0.5)
    if not sa: prof([(-14, bz + 9), (14, bz + 10), (12, bz + 13), (-4, bz + 13), (-6, bz + 18), (-12, bz + 18)], 13, "Park", 0, 0.6)
    # hammer, trigger, guard, grip
    if sa: strip([(-26, bz - 8), (-34, bz + 10), (-52, bz + 20), (-60, bz + 16)], 7, 8, "Worn", 9)
    else: strip([(-24, bz - 10), (-34, bz + 6), (-50, bz + 11)], 8, 8, "Worn", 8)
    guard(4, 56, cz - 26, cz - 60 if not sa else cz - 56, m, 9, 3.6, r=22); trigger(30, cz - 26, 28, "Worn")
    prof(grip or [(6, 26, 6), (4, 6, 10), (12, -18, 14), (10, -66, 6), (-34, -72, 8), (-34, -40, 20), (-28, -6, 24), (-42, 22, 10), (-38, 34)], gw, grip_m, 0, 9, seg=4)
    pin(-4 if not sa else -8, -14, gw + 1, 3, "Worn")
    pin(-6, cz - 6, 19, 2.4, "Worn"); pin(-20, cz - 14, 19, 2.4, "Worn")
    if not sa: prof([(-10, cz + 6), (6, cz + 6), (6, cz + 12), (-10, cz + 14)], 4, "Worn", 2, 1, y=10.5)

def python357(): revolver(222, lug=221, rib=3, frame_m="Blued")
def model29(): revolver(236, bz=68, cyl=(18, 62, 22.5), lug=150, rib=1, frame_m="Nickel", grip_m="WoodRed", bore=5.6, barrel_r=9)
def saa():
    revolver(200, bz=64, cyl=(16, 56, 21.5), frame_m="Worn", grip_m="WoodPale", rod_side=True, sa=True, barrel_r=8, bore=5.8, sight_h=6, gw=30,
             grip=[(4, 26, 4), (-4, 4, 10), (2, -20, 14), (14, -58, 6), (-20, -68, 8), (-32, -30, 20), (-26, 0, 20), (-36, 24, 8), (-34, 34)])
def model10(): revolver(152, bz=64, cyl=(18, 56, 20), lug=None, frame_m="Blued", grip_m="Wood", barrel_r=8, gw=30)
