"""The nine Malibu / Pacific Palisades designs. Street is north (y 0), ocean is south (-y).
Beach versions stand on pilings over the sand; inland versions stand on a walk-out lower level
with a pool terrace. Each returns a builder. Frontage is about 16 m, depth about 22 m."""
from houselib import *
F = 2.6            # main floor height over the street
H = 3.1            # storey

def under(b, x0, x1, ys, beach, wall, base="Stone#B7A98F", front=-7.0, frame="Metal#2A2B2E", terrace="Paver#E2DACB", pool=True):
    """what the main floor stands on"""
    if beach:
        b.room(x0 + .3, x1 - .3, front, -.02, 0, F - .3, wall, inner="Plain#55504A", floor=None, ceil=False, skip="N")
        b.pilings(x0 + .5, x1 - .5, ys + .6, front - 1.2, F - .3, max(4, int((x1 - x0) / 3.4)), 3)
        b.box("Wood#7C5C40", x0 + .05, x1 - .05, ys, front, F - .34, F - .3, skip="TNSEW")
    else:
        w = x1 - x0; n = max(3, int(w / 3.6)); g = []
        for i in range(n): u = w * (i + .5) / n; g.append(("slide", u - 1.45, u + 1.45, .05, 2.2, 2, 1))
        b.room(x0, x1, ys + 3.6, -.02, 0, F - .3, base, S=g, inner="Stucco#E8E2D6", floor="Paver#D8CFC0", frame=frame, skip="N")
        b.sofa((x0 + x1) / 2, ys + 6.6, .02, 2.4, 0, "Fabric#C9BFAE"); b.table((x0 + x1) / 2 + 3.5, ys + 6.2, .02, 2.2, 1.2, .8, "Plain#2E7D5B")
        b.box(terrace, x0 - .5, x1 + .5, ys - 7.4, ys + 3.6, -.1, .07, skip="B")
        if pool:
            b.pool(x0 + 2.4, x1 - 2.4, ys - 5.6, ys - 2.2, .1)
            for i, x in enumerate((x0 + 3, x0 + 4.3, x1 - 4.3, x1 - 3)): b.lounger(x, ys - .7, .07, 0)
            b.umbrella(x0 + 3.65, ys - .3, .07); b.umbrella(x1 - 3.65, ys - .3, .07)
        for x in (x0 - .1, x1 + .1): b.shrub(x, ys - 6.6, 0, .6); b.agave(x, ys - 5.2, .05, .6)
        for i in (0, 1): b.cyl(base, (x0 + .6 + i * (w - 1.2), ys + .4), .16, 0, F - .3, 10, cap=False)
    # floor band
def beachstairs(b, x0, x1, ys, m="Deck#A98A66", rail="Metal#C8CBCF"):
    b.stairs(x0, x1, ys, 0, F, -1, m, rail=rail)
def number(b, x, y, z, m="Metal#C9A86A"):
    for i in range(3): b.box(m, x + i * .2, x + i * .2 + .12, y, y + .03, z, z + .24)
def sconce(b, x, y, z): b.box("Metal#2A2B2E", x - .07, x + .07, y, y + .1, z, z + .36); b.box(LAMP, x - .05, x + .05, y + .02, y + .115, z + .04, z + .32)
def frontstep(b, x, w=2.4, m="Paver#D9D2C4"): b.box(m, x - w / 2, x + w / 2, -.1, 1.3, 0, .1, skip="B")
def furnish(b, x0, x1, y0, y1, z, h, c="Fabric#EDE7DA", art="Plain#2F7C93", rug="Fabric#C9BDA6"): b.living(x0, x1, y0, y1, z, h, c, art, rug)
def deckset(b, x0, x1, ys, z, c="Fabric#F3EFE6"):
    b.lounger(x0 + 1.0, ys + 1.6, z, 180 - 180, c); b.lounger(x0 + 2.2, ys + 1.6, z, 0, c); b.umbrella(x0 + 1.6, ys + 2.4, z, c, 1.25, 2.3)
    b.sofa(x1 - 2.2, ys + 2.7, z, 2, 0, "Fabric#D9D3C6"); b.firepit(x1 - 2.2, ys + 1.2, z, .42)
def glazing(w, n, lo=.05, hi=2.75, edge=.35, sub=2):
    g = (w - 2 * edge) / n; return [("slide", edge + i * g + .06, edge + (i + 1) * g - .06, lo, hi, sub, 1) for i in range(n)]

def bluff_house(beach, wall="Shingle#8E8F8A", trim="Plain#F8F6F0", door="WoodV#2F5D73", roof="Shingle#5D5F62"):
    """Bluff House: a grey-shingled Cape beach house, white trim, gables and dormers"""
    b = B(11); b.trim = trim; b.door = door; b.garage = "SidingV#F4F2EC"; W = 7.6; x0, x1 = -W, W; ys = -17; fr = "Plain#F6F4EE"
    under(b, x0, x1, ys, beach, wall, "Stone#A79F92", frame=fr)
    b.box(trim, x0 - .06, x1 + .06, ys - .06, .06, F - .3, F, skip="TB")
    # street level: double garage, entry porch
    b.wall((x1, 0), (x0, 0), 0, F - .3, wall, [("garage", 1.0, 5.9, .02, 2.15, 4), ("door", 8.4, 9.5, .1, 2.2), ("trim", 10.7, 12.3, .9, 2.0, 2, 2)], frame=fr, caps=False)
    frontstep(b, x1 - 8.95); sconce(b, x1 - 7.9, 0, 1.4); sconce(b, x1 - 10.1, 0, 1.4); number(b, x1 - 7.6, .02, 1.95)
    b.box("Shingle#5D5F62", x1 - 10.6, x1 - 7.3, 0, 1.35, 2.38, 2.46); 
    for x in (x1 - 10.4, x1 - 7.5): b.box(trim, x - .09, x + .09, 1.1, 1.28, 0, 2.38)
    # main floor
    win = [("trim", u - .65, u + .65, .85, 2.3, 2, 2) for u in (2.2, 5.0, 10.2, 13.0)]
    b.room(x0, x1, ys, 0, F, F + H, wall, S=glazing(2 * W, 4), N=win, E=[("trim", 3, 4.6, .8, 2.3, 2, 2), ("trim", 9, 10.6, .8, 2.3, 2, 2)], W=[("trim", 4, 5.6, .8, 2.3, 2, 2), ("trim", 10, 11.6, .8, 2.3, 2, 2)], frame=fr, floor="Wood#C6A57C")
    furnish(b, x0, x1, ys, ys + 7, F, H, "Fabric#E7E6E0", "Plain#6E9BB0", "Fabric#8FA9B5"); b.quad("Stucco#EFEAE0", (x0 + .2, ys + 7, F), (x1 - .2, ys + 7, F), (x1 - .2, ys + 7, F + H), (x0 + .2, ys + 7, F + H))
    # upper floor, set back, under the big gable
    z = F + H; b.box(trim, x0 - .05, x1 + .05, ys - .05, .05, z - .12, z + .06, skip="TB"); yu = ys + 3.4
    b.deck(x0, x1, ys, yu, z + .06, "Deck#B9B2A6", trim, .2); b.rail((x0 + .1, ys + .1), (x1 - .1, ys + .1), z + .06, "picket", 1.0, trim); b.rail((x0 + .1, yu), (x0 + .1, ys + .1), z + .06, "picket", 1.0, trim); b.rail((x1 - .1, ys + .1), (x1 - .1, yu), z + .06, "picket", 1.0, trim)
    b.room(x0, x1, yu, 0, z, z + 2.3, wall, S=[("slide", 1.0, 3.6, .1, 2.15, 2, 1), ("slide", 6.0, 9.2, .1, 2.15, 2, 1), ("slide", 11.6, 14.2, .1, 2.15, 2, 1)], N=[("trim", u - .65, u + .65, .45, 1.75, 2, 2) for u in (2.2, 5.0, 10.2, 13.0)], E=[("trim", 5, 6.6, .7, 2.0, 2, 2)], W=[("trim", 5, 6.6, .7, 2.0, 2, 2)], frame=fr, floor="Wood#C6A57C", ceil=False)
    b.bedroom(-2.6, 2.6, yu, yu + 5, z, 2.3, "Fabric#4F7C93")
    zr = z + 2.3; b.gable(x0, x1, yu, 0, zr, 3.4, roof, wall, "x", .5)
    # cross gable to the ocean with a round window feel, dormers to the street
    b.gable(-2.9, 2.9, yu - .5, yu + 7, zr + .1, 2.5, roof, wall, "y", .35); b.wall((-1.1, yu - .52), (1.1, yu - .52), zr + .35, zr + 1.5, wall, [("trim", .4, 1.8, .1, 1.05, 2, 1)], frame=fr, t=.1)
    for x in (-4.6, 0, 4.6):
        b.box(wall, x - .95, x + .95, -4.2, -1.2, zr + .4, zr + 1.75, skip="B"); b.gable(x - .95, x + .95, -4.2, -1.2, zr + 1.75, .7, roof, wall, "y", .2); b.wall((x + .7, -1.17), (x - .7, -1.17), zr + .55, zr + 1.7, wall, [("trim", .15, 1.25, .08, 1.0, 2, 2)], frame=fr, t=.06)
    b.box("Stone#8E857A", x1 - 2.4, x1 - 1.2, -9.4, -8.2, z, zr + 4.3); b.box("Plain#3A3A3A", x1 - 2.2, x1 - 1.4, -9.2, -8.4, zr + 4.3, zr + 4.6)
    # ocean deck
    b.deck(x0, x1, ys - 4.2, ys, F, "Deck#B9B2A6", trim); b.rail((x0 + .1, ys - 4.1), (3.8, ys - 4.1), F, "picket", 1.0, trim); b.rail((5.4, ys - 4.1), (x1 - .1, ys - 4.1), F, "picket", 1.0, trim); b.rail((x0 + .1, ys), (x0 + .1, ys - 4.1), F, "picket", 1.0, trim); b.rail((x1 - .1, ys - 4.1), (x1 - .1, ys), F, "picket", 1.0, trim)
    b.pilings(x0 + .4, x1 - .4, ys - 3.9, ys - .4, F - .3, 5, 2, "Wood#8B8478"); beachstairs(b, 3.8, 5.4, ys - 4.2, "Deck#B9B2A6", trim); deckset(b, x0 + .3, 3.4, ys - 4.2, F, "Fabric#FFFFFF" if beach else "Fabric#F3EFE6")
    b.shell(wall, x0, x1, ys, 0, 0, zr + 1.4); b.shell(roof, x0, x1, ys + 4, -1, zr + 1.4, zr + 3); b.shell("Plain#33505C", x0 + .5, x1 - .5, ys - .1, ys, F + .1, F + 2.8)
    return b

def sea_glass(beach, wall="Stucco#F7F6F2", wood="Wood#B8875A", acc="Metal#E9EBEC"):
    """Sea Glass Villa: stacked glass boxes in white frames with cedar soffits and a roof lounge"""
    b = B(12); W = 8.0; x0, x1 = -W, W; ys = -16.5; fr = "Metal#DfE2E4".upper().replace("METAL", "Metal"); b.garage = "Gloss#B9CDD2"; b.door = "WoodV#B8875A"
    under(b, x0, x1, ys, beach, wall, "Concrete#C9C6BE", frame=fr)
    b.wall((x1, 0), (x0, 0), 0, F - .3, wall, [("garage", .8, 6.0, .02, 2.2, 1), ("win", 7.4, 8.3, .1, 2.2), ("door", 8.4, 9.8, .1, 2.2), ("win", 9.9, 10.8, .1, 2.2)], frame=fr, caps=False)
    b.box(wood, x1 - 15.4, x1 - 11.4, 0, .1, .1, F - .4); frontstep(b, x1 - 9.1, 4); b.planter(x1 - 15.4, x1 - 11.6, .2, .8, 0, .45, kind="agave"); number(b, x1 - 11.1, .02, 1.6)
    # floating frames
    def frame_(xa, xb, y0, y1, z0, z1, t=.32):
        b.box(wall, xa, xb, y0, y1, z0 - t, z0, skip="B"); b.quad(wood, (xa, y1, z0 - t), (xb, y1, z0 - t), (xb, y0, z0 - t), (xa, y0, z0 - t)); b.box(wall, xa, xb, y0, y1, z1, z1 + t, skip="B"); b.quad(wood, (xa + t, y1, z1 - .005), (xb - t, y1, z1 - .005), (xb - t, y0, z1 - .005), (xa + t, y0, z1 - .005))
        b.box(wall, xa, xa + t, y0, y1, z0, z1, skip="TB"); b.box(wall, xb - t, xb, y0, y1, z0, z1, skip="TB")
    frame_(x0, x1, ys - 2.6, .02, F, F + H - .32)
    b.room(x0 + .32, x1 - .32, ys, 0, F, F + H - .32, wall, S=glazing(2 * W - .64, 5, .03, 2.72, .05, 1), N=[("win", 1.0, 5.4, 1.5, 2.4, 3, 1), ("win", 7.0, 9.2, .1, 2.6, 2, 1), ("win", 10.6, 14.6, 1.5, 2.4, 3, 1)], frame=fr, floor="Marble#EDE9E1", skip="EW")
    furnish(b, x0 + .4, x1 - .4, ys, ys + 7, F, H - .4, "Fabric#F4F2EC", "Plain#2D9AA5", "Fabric#A9CDD0"); b.quad("Wood#D3B48C", (x0 + .3, ys + 7, F), (x1 - .3, ys + 7, F), (x1 - .3, ys + 7, F + H - .33), (x0 + .3, ys + 7, F + H - .33))
    z = F + H; xa, xb = x0 + 3.2, x1 + .5; frame_(xa, xb, ys - .8, -.8, z + .32, z + H)
    b.room(xa + .32, xb - .32, ys + 1.8, -1.0, z + .32, z + H, wall, S=glazing(xb - xa - .64, 4, .03, 2.7, .05, 1), N=[("win", .8, 5.4, .3, 2.5, 3, 1), ("win", 7.6, 11.6, 1.4, 2.4, 3, 1)], frame=fr, floor="Wood#C6A57C", skip="EW")
    b.bedroom(xa + 2, xa + 7.6, ys + 1.8, ys + 7.2, z + .32, H - .4, "Fabric#7FB3B8"); b.quad("Stucco#EFEAE0", (xa + .3, ys + 7.4, z + .3), (xb - .3, ys + 7.4, z + .3), (xb - .3, ys + 7.4, z + H), (xa + .3, ys + 7.4, z + H))
    b.rail((xa + .4, ys - .7), (xb - .4, ys - .7), z + .32); b.lounger(xa + 2, ys + .4, z + .32); b.lounger(xa + 3.2, ys + .4, z + .32)
    # low roof terrace beside the upper box
    b.box("Deck#C9B08C", x0 + .1, xa, ys - 2.4, -.1, z - .02, z + .02); b.rail((x0 + .12, ys - 2.4), (xa, ys - 2.4), z); b.rail((x0 + .12, -.1), (x0 + .12, ys - 2.4), z); b.planter(x0 + .3, x0 + .8, -14, -6, z, .5, "Stucco#F1EFEA"); b.firepit(x0 + 1.9, ys - .4, z + .02, .45); b.sofa(x0 + 1.7, ys + 1.9, z + .02, 1.8, 0, "Fabric#EDE7DA")
    # roof deck with a glass stair box
    zt = z + H + .32; b.box("Paver#D8D2C6", xa + .4, xb - .4, ys - .5, -1.2, zt - .01, zt + .02); b.rail((xa + .4, ys - .4), (xb - .4, ys - .4), zt); b.rail((xb - .4, ys - .4), (xb - .4, -7), zt); b.rail((xa + .4, -7), (xa + .4, ys - .4), zt)
    b.room(xa + 7.6, xb - 1, -5.2, -1.6, zt, zt + 2.4, wall, S=[("slide", .3, 3.9, .05, 2.2, 2, 1)], frame=fr, floor=None); b.flat(xa + 7.6, xb - 1, -5.2, -1.6, zt + 2.4, wall, .5, .2, wood)
    b.sofa(xa + 3, -9.4, zt, 2.4, 0, "Fabric#D9D3C6"); b.firepit(xa + 3, -11.2, zt); b.umbrella(xa + 8.5, -12, zt)
    # deck
    b.deck(x0, x1, ys - 5.6, ys, F, "Deck#C2A47E", wood); b.rail((x0 + .1, ys - 5.5), (x1 - 2.1, ys - 5.5), F); b.rail((x0 + .1, ys), (x0 + .1, ys - 5.5), F); b.rail((x1 - .1, ys - 5.5), (x1 - .1, ys), F)
    b.pilings(x0 + .5, x1 - .5, ys - 5.1, ys - .6, F - .3, 5, 2, "Concrete#C4C0B7", .42, False); beachstairs(b, x1 - 2, x1 - .4, ys - 5.6, "Deck#C2A47E"); deckset(b, x0 + .4, x1 - 2.4, ys - 5.6, F)
    b.shell(wall, x0, x1, ys - 2, 0, 0, z + .2); b.shell(wall, xa, xb, ys, -1, z + .2, z + H + .5); b.shell("Plain#4C7E90", x0 + .4, x1 - .4, ys - 2.1, ys - 2, F + .1, F + 2.6); b.shell("Plain#4C7E90", xa + .4, xb - .4, ys - .1, ys, z + .4, z + H - .1)
    return b

def sunset_point(beach, conc="Concrete#B9B5AC", wood="WoodV#9C623A", dark="Metal#232427"):
    """Sunset Point: board-formed concrete, a cantilevered cedar box and a tilted roof"""
    b = B(13); W = 8.2; x0, x1 = -W, W; ys = -17; b.garage = "WoodV#5E4633"; b.door = "WoodV#C07B3E"
    under(b, x0, x1, ys, beach, conc, conc)
    b.wall((x1, 0), (x0, 0), 0, F - .3, conc, [("garage", .7, 6.3, .02, 2.2, 1), ("door", 8.1, 9.6, .1, 2.25), ("win", 9.7, 10.4, .1, 2.25)], caps=False)
    frontstep(b, x1 - 8.8, 3.2); number(b, x1 - 7.7, .02, 1.7, "Metal#D6D2C8"); b.planter(x0 + .3, x0 + 5.2, .15, .85, 0, .6, conc)
    b.box(conc, x0, x1, ys, .02, F - .3, F, skip="B")
    b.room(x0, x1, ys, 0, F, F + H, conc, S=glazing(2 * W, 4, .03, 2.8, .3, 1), N=[("win", 9.4, 15.6, 2.0, 2.7, 4, 1)], E=[("win", 1, 5.4, .05, 2.8, 2, 1)], W=[("win", 11, 15.6, .05, 2.8, 2, 1)], floor="Concrete#CFCBC2")
    furnish(b, x0, x1, ys, ys + 7.4, F, H, "Fabric#6F6A62", "Plain#C2542F", "Fabric#B08D6A"); b.quad(wood, (x0 + .2, ys + 7.4, F), (x1 - .2, ys + 7.4, F), (x1 - .2, ys + 7.4, F + H), (x0 + .2, ys + 7.4, F + H))
    z = F + H; b.box(conc, x0 - .4, x1 + .4, ys - 2.4, .3, z - .02, z + .26); b.quad(wood.replace("WoodV", "Wood"), (x0, ys, z - .03), (x1, ys, z - .03), (x1, ys - 2.3, z - .03), (x0, ys - 2.3, z - .03))
    # the cedar box flies out over the garage and the deck
    xa, xb = -1.6, x1 + .6; z2 = z + .26
    b.room(xa, xb, ys - 1.8, 1.5, z2, z2 + 2.95, wood, S=[("slide", .3, 4.9, .04, 2.75, 2, 1), ("slide", 5.0, xb - xa - .3, .04, 2.75, 2, 1)], N=[("win", .8, 5.8, .5, 2.4, 3, 1), ("win", 7.0, 9.4, .5, 2.4, 1, 1)], E=[("win", 8, 9, .2, 2.7, 1, 1), ("win", 10, 11, .2, 2.7, 1, 1), ("win", 12, 13, .2, 2.7, 1, 1)], W=[("win", 9, 12, 1.4, 2.4, 2, 1)], floor="Wood#A97B4F")
    b.quad(wood.replace("WoodV", "Wood"), (xa, 1.5, z2), (xb, 1.5, z2), (xb, ys - 1.8, z2), (xa, ys - 1.8, z2))
    for i in range(9): x = xa + 7.0 + i * .28; b.box(dark, x, x + .06, 1.52, 1.66, z2 + .4, z2 + 2.5)
    b.bedroom(xa + 1.5, xb - 1.5, ys - 1.8, ys + 4.2, z2, 2.95, "Fabric#A5533A"); b.quad("Stucco#E8E1D4", (xa + .2, ys + 4.6, z2), (xb - .2, ys + 4.6, z2), (xb - .2, ys + 4.6, z2 + 2.95), (xa + .2, ys + 4.6, z2 + 2.95))
    zt = z2 + 2.95; b.slope(dark, (xa - .8, ys - 3.4, zt + 1.0), (xb + .8, ys - 3.4, zt + 1.0), (xb + .8, 2.4, zt + .05), (xa - .8, 2.4, zt + .05), .2, dark)
    b.wall((xa, ys - 1.8), (xb, ys - 1.8), zt, zt + .74, wood, [("win", .3, xb - xa - .3, .08, .68, 5, 1)], t=.1)
    b.face(wood, [(xa, 1.5, zt), (xa, ys - 1.8, zt), (xa, ys - 1.8, zt + .74)]); b.face(wood, [(xb, ys - 1.8, zt), (xb, 1.5, zt), (xb, ys - 1.8, zt + .74)])
    # roof garden on the concrete box
    b.box("Leaf#6F8C4A", x0 + .2, xa - .3, -12, -1.5, z2, z2 + .16); b.rail((x0 - .3, ys - 2.3), (xa, ys - 2.3), z2, "cable", 1.05, dark); b.rail((x0 - .3, .2), (x0 - .3, ys - 2.3), z2, "cable", 1.05, dark)
    for i in range(6): b.grasses(x0 + .8 + (i % 2) * 2.6, -3 - i * 1.5, z2 + .14, .5)
    b.sofa(x0 + 2.4, ys + 2.6, z2, 2.2, 0, "Fabric#C9BBA4"); b.firepit(x0 + 2.4, ys + .4, z2, .6, conc)
    b.box(conc, x0 + 1.0, x0 + 2.4, -8, -7, z2, zt + 1.6)
    b.deck(x0, x1, ys - 5, ys, F, "Deck#8F6B49", conc); b.rail((x0 + 2.2, ys - 4.9), (x1 - .1, ys - 4.9), F, "cable", 1.05, dark); b.rail((x0 + .1, ys), (x0 + .1, ys - 4.9), F, "cable", 1.05, dark); b.rail((x1 - .1, ys - 4.9), (x1 - .1, ys), F, "cable", 1.05, dark)
    b.pilings(x0 + .5, x1 - .5, ys - 4.5, ys - .6, F - .3, 4, 2, "Concrete#AFABA2", .5, False); beachstairs(b, x0 + .4, x0 + 2.0, ys - 5, "Deck#8F6B49", dark); deckset(b, x0 + 2.4, x1 - .5, ys - 5, F, "Fabric#D9B48A")
    b.shell(conc, x0, x1, ys, 0, 0, z2); b.shell(wood, xa, xb, ys - 1.8, 1.5, z2, zt + .5); b.shell("Plain#2F4A55", x0 + .4, x1 - .4, ys - .1, ys, F + .1, F + 2.8); b.shell("Plain#2F4A55", xa + .3, xb - .3, ys - 1.9, ys - 1.8, z2 + .1, z2 + 2.7)
    return b

def arc(cx, cy, r, a0, a1, n): return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
def curvewall(b, pts, z0, z1, m, sill=.05, head=2.8, frame="Metal#2A2B2E", glass=True, t=.2, every=1, inner="Stucco#EFEAE0"):
    """a smooth curved wall; if glass, a ribbon window runs all the way along it"""
    u = 0; acc = [0]
    for i in range(len(pts) - 1): acc.append(acc[-1] + math.dist(pts[i], pts[i + 1]))
    def norm(i):
        a = pts[max(0, i - 1)]; c = pts[min(len(pts) - 1, i + 1)]; dx, dy = c[0] - a[0], c[1] - a[1]; L = math.hypot(dx, dy); return dy / L, -dx / L
    N = [norm(i) for i in range(len(pts))]
    def strip(mat, za, zb, d, out=True):
        for i in range(len(pts) - 1):
            p = [(pts[i][0] + N[i][0] * d, pts[i][1] + N[i][1] * d, za), (pts[i + 1][0] + N[i + 1][0] * d, pts[i + 1][1] + N[i + 1][1] * d, za), (pts[i + 1][0] + N[i + 1][0] * d, pts[i + 1][1] + N[i + 1][1] * d, zb), (pts[i][0] + N[i][0] * d, pts[i][1] + N[i][1] * d, zb)]
            q = [(acc[i], za), (acc[i + 1], za), (acc[i + 1], zb), (acc[i], zb)]
            b.face(mat, p if out else p[::-1], q if out else q[::-1], True)
    def ring(mat, z, d0, d1, up=True):
        for i in range(len(pts) - 1):
            p = [(pts[i][0] + N[i][0] * d1, pts[i][1] + N[i][1] * d1, z), (pts[i + 1][0] + N[i + 1][0] * d1, pts[i + 1][1] + N[i + 1][1] * d1, z), (pts[i + 1][0] + N[i + 1][0] * d0, pts[i + 1][1] + N[i + 1][1] * d0, z), (pts[i][0] + N[i][0] * d0, pts[i][1] + N[i][1] * d0, z)]
            b.face(mat, p if up else p[::-1])
    b._strip, b._ring = strip, ring
    if not glass: strip(m, z0, z1, 0); strip(inner, z0, z1, -t, False); ring(m, z1, -t, 0); return
    if sill > .06: strip(m, z0, z0 + sill, 0); strip(inner, z0, z0 + sill, -t, False); ring(m, z0 + sill, -t, 0)
    strip(m, z0 + head, z1, 0); strip(inner, z0 + head, z1, -t, False); ring(m, z1, -t, 0); ring(m, z0 + head, -t, 0, False)
    strip(GLASS, z0 + sill, z0 + head, -t / 2)
    for za, zb in ((z0 + sill, z0 + sill + .06), (z0 + head - .06, z0 + head)): strip(frame, za, zb, -t * .3); ring(frame, zb, -t * .7, -t * .3); ring(frame, za, -t * .7, -t * .3, False)
    for i in range(0, len(pts), every): b.bar(frame, (pts[i][0] - N[i][0] * t / 2, pts[i][1] - N[i][1] * t / 2, z0 + sill), (pts[i][0] - N[i][0] * t / 2, pts[i][1] - N[i][1] * t / 2, z0 + head), .055)

def overlook(beach, wall="Stucco#F6F2E9", band="Stucco#E4DCCB", acc="Metal#3B3F44"):
    """The Overlook: three white terraced decks with rounded corners and a glass stair tower"""
    b = B(14); W = 8.2; x0, x1 = -W, W; ys = -16; b.garage = "SidingV#D9D3C7"; b.door = "WoodV#3F5E6B"; R = 4.2
    under(b, x0, x1, ys, beach, wall, wall)
    b.wall((x1, 0), (x0, 0), 0, F - .3, wall, [("garage", .8, 6.2, .02, 2.2, 1), ("door", 7.6, 8.9, .1, 2.2), ("win", 9, 9.7, .1, 2.2)], caps=False); frontstep(b, x1 - 8.3, 3); number(b, x1 - 7.3, .02, 1.7, acc); sconce(b, x1 - 7.0, 0, 1.3)
    def outline(yb, xa, xb, r, over=0):
        return [(xa - over, 0 + over * .3), *arc(xa + r, yb + r, r + over, 180, 270, 9), *arc(xb - r, yb + r, r + over, 270, 360, 9), (xb + over, 0 + over * .3)]
    zs = [F, F + H, F + 2 * H]
    for k, (yb, xa, xb) in enumerate(((ys, x0, x1), (ys + 2.8, x0, x1), (ys + 6.4, x0 + 2.8, x1))):
        z = zs[k]; o = outline(yb, xa, xb, R); d = outline(yb - 3.0 if k else yb - 4.6, xa - (.0 if k else 0), xb, R + (.4 if k else 1.2)); top = "Deck#C7B79B" if k == 0 else "Paver#DDD5C6"
        b.poly(wall, d, z - .34, z, top, True); s0 = 1; nn = len(d)
        for i in range(1, nn - 2):          # solid curved parapet with a steel rail on top
            pass
        curvewall(b, d[1:-1], z, z + .55, wall, glass=False, t=.16, inner=wall)
        for i in range(1, nn - 2): b.bar("Metal#C8CBCF", (*d[i], z + .95), (*d[i + 1], z + .95), .05)
        for i in range(1, nn - 1, 3): b.bar("Metal#C8CBCF", (*d[i], z + .5), (*d[i], z + .95), .045)
        curvewall(b, [(xa, yb + R + 3.2)] + o[1:-1] + [(xb, yb + R + 3.2)], z, z + H - .34, wall, .05, 2.45, acc, every=2)
        b.wall((xa, 0), (xa, yb + R + 3.2), z, z + H - .34, wall, [("win", 2, 3.2, .8, 2.3)] if k < 2 else [], frame=acc, caps=False); b.wall((xb, yb + R + 3.2), (xb, 0), z, z + H - .34, wall, [("win", 2, 3.2, .8, 2.3)], frame=acc, caps=False)
        L = xb - xa; b.wall((xb, 0), (xa, 0), z, z + H - .34, wall, [("win", .9, L * .42, 1.2, 2.3, 4, 1), ("win", L * .72, L - .9, 1.2, 2.3, 2, 1)], frame=acc, caps=False)
        b.quad("Wood#C6A57C", (xa, yb + R, z + .015), (xb, yb + R, z + .015), (xb, -.1, z + .015), (xa, -.1, z + .015)); b.face("Wood#C6A57C", [(p[0], p[1], z + .015) for p in o[1:-1]])
        b.quad("Stucco#EFEAE0", (xa, yb + 8, z), (xb, yb + 8, z), (xb, yb + 8, z + H), (xa, yb + 8, z + H))
        if k == 0: furnish(b, xa + 1.5, xb - 1.5, yb + .3, yb + 8, z, H - .3, "Fabric#F1EADB", "Plain#D08B4A", "Fabric#D9C7A6")
        else: b.bedroom((xa + xb) / 2 - 2.6, (xa + xb) / 2 + 2.6, yb + .4, yb + 6.2, z, H - .3, "Fabric#C98F5C" if k == 1 else "Fabric#6C8F88")
        for i in range(3): b.box("Glow#FFE1B0", (xa + xb) / 2 - 3 + 3 * i - .06, (xa + xb) / 2 - 3 + 3 * i + .06, yb - 1.4, yb - 1.28, z + H - .36, z + H - .335) if k < 2 else None
    zt = F + 3 * H - .34; o = outline(ys + 6.4 - 1.5, x0 + 2.8, x1, R + .6, .5); b.poly(wall, o, zt, zt + .34, "Sand#CFCABF", True)
    # stair tower to the street, all glass
    b.room(-2.2, 1.0, -2.6, 1.0, F, zt + 1.9, wall, N=[("win", .3, 2.9, .3, zt + 1.6 - F, 2, 6)], E=[("win", .4, 3.2, .3, zt + 1.6 - F, 2, 6)], W=[("win", .4, 3.2, .3, zt + 1.6 - F, 2, 6)], frame=acc, floor=None); b.flat(-2.2, 1.0, -2.6, 1.0, zt + 1.9, wall, .35, .24)
    for i in range(16): b.box("Wood#A97B4F", -1.9 + (i % 8) * .33, -1.55 + (i % 8) * .33, -1.6 + (i // 8) * 1.3, -.5 + (i // 8) * 1.3, F + .5 + i * .36, F + .58 + i * .36)
    b.box(LAMP, -.75, -.45, -.95, -.65, F + 3, F + 6)
    b.box(wall, x0 + .5, x0 + 1.0, 1.0, 1.0 + .01, 0, .01)
    # roof lounge
    for x in (x0 + 4, x1 - 2): 
        for y in (-8.6, -4.6): b.box("Wood#9C6B42", x - .08, x + .08, y - .08, y + .08, zt + .34, zt + 2.7)
    for i in range(14): x = x0 + 3.6 + i * ((x1 - x0 - 5.2) / 13); b.box("Wood#9C6B42", x - .04, x + .04, -9.2, -4.0, zt + 2.7, zt + 2.86)
    b.sofa((x0 + x1) / 2 + 1, -6, zt + .34, 2.8, 0, "Fabric#E7DFCF"); b.firepit((x0 + x1) / 2 + 1, -8.2, zt + .34)
    b.lounger(x0 + 1.6, ys - 1.8, F); b.lounger(x0 + 2.9, ys - 2.2, F); b.umbrella(x0 + 2.3, ys - 1.3, F); b.sofa(x1 - 3, ys - 1.4, F, 2, 0, "Fabric#D9D3C6"); b.lounger(x1 - 2.2, ys + 1.2, zs[1]); b.lounger(x0 + 5, ys + 4.8, zs[2])
    b.pilings(x0 + 2, x1 - 2, ys - 3.4, ys - .6, F - .3, 4, 2, "Concrete#CFC9BC", .5, False); beachstairs(b, -.8, .8, ys - 4.9, "Deck#C7B79B")
    b.shell(wall, x0, x1, ys, 0, 0, F + H); b.shell(wall, x0, x1, ys + 2.8, 0, F + H, F + 2 * H); b.shell(wall, x0 + 2.8, x1, ys + 6, 0, F + 2 * H, zt + .4)
    for k in range(3): b.shell("Plain#3C5A66", x0 + 1 + (2.8 if k == 2 else 0), x1 - 1, ys + (0, 2.8, 6)[k] - .1, ys + (0, 2.8, 6)[k], zs[k] + .2, zs[k] + 2.4)
    return b

def casa_marea(beach, wall="Stucco#F7EFDF", roof="Tile#B9603C", wood="Wood#5C3B26"):
    """Casa Marea: Spanish colonial with clay tile roofs, arches, a round tower and bougainvillea"""
    b = B(15); b.wallm = wall; b.garage = "WoodV#6B4329"; b.door = "WoodV#4A2E1D"; iron = "Metal#1E1D1C"; W = 8.4; x0, x1 = -W, W; ys = -16.5; fr = "Wood#4A2E1D"
    under(b, x0, x1, ys, beach, wall, wall, frame=fr, terrace="Tile#C9835F".replace("Tile", "Paver"))
    b.wall((x1, 0), (x0, 0), 0, F - .3, wall, [("garage", .8, 3.5, .02, 2.15, 1), ("garage", 3.9, 6.6, .02, 2.15, 1), ("door", 8.6, 10.0, .1, 2.2), ("win", 12.4, 13.6, .9, 2.0, 2, 2)], frame=fr, caps=False)
    b.box("Stone#C9B08A", x1 - 10.4, x1 - 10.0, -.01, .12, .1, 2.35); b.box("Stone#C9B08A", x1 - 8.6, x1 - 8.2, -.01, .12, .1, 2.35); b.box("Stone#C9B08A", x1 - 10.5, x1 - 8.1, -.01, .16, 2.2, 2.45); frontstep(b, x1 - 9.3, 2.6, "Paver#C98B66"); sconce(b, x1 - 7.6, 0, 1.35); sconce(b, x1 - 11, 0, 1.35)
    for i in range(5): b.box(iron, x1 - 12.4 - i * .3 - .012, x1 - 12.4 - i * .3 + .012, .08, .11, .8, 2.1)
    b.box(wall, x0, x1, ys, 0, F - .3, F, skip="TB")
    b.room(x0, x1, ys, 0, F, F + H, wall, S=[("win", .8, 3.4, .1, 2.4, 2, 2), ("slide", 4.6, 7.6, .05, 2.5, 2, 1), ("slide", 9.2, 12.2, .05, 2.5, 2, 1), ("win", 13.4, 16.0, .1, 2.4, 2, 2)], N=[("win", 1.4, 2.6, .8, 2.3, 2, 3), ("win", 4.2, 5.4, .8, 2.3, 2, 3), ("win", 12.6, 13.8, .8, 2.3, 2, 3)], E=[("win", 4, 5.2, .8, 2.3, 2, 3), ("win", 10, 11.2, .8, 2.3, 2, 3)], W=[("win", 4, 5.2, .8, 2.3, 2, 3)], frame=fr, floor="Paver#C98B66")
    furnish(b, x0, x1, ys, ys + 7, F, H, "Fabric#E9D9BC", "Plain#A8442F", "Fabric#A84F3A"); b.quad("Stucco#F1E4CC", (x0 + .2, ys + 7, F), (x1 - .2, ys + 7, F), (x1 - .2, ys + 7, F + H), (x0 + .2, ys + 7, F + H))
    # arcade over the ocean deck
    ya = ys - 3.4; n = 5; w = 2 * W / n
    b.wall((x0, ya), (x1, ya), F, F + H, wall, [("arch", i * w + .3, (i + 1) * w - .3, 0, 2.7) for i in range(n)], inner=wall, t=.34)
    b.wall((x0, ys), (x0, ya), F, F + H, wall, [("arch", .5, 2.9, 0, 2.7)], inner=wall, t=.34); b.wall((x1, ya), (x1, ys), F, F + H, wall, [("arch", .5, 2.9, 0, 2.7)], inner=wall, t=.34)
    b.quad("Paver#C98B66", (x0, ya, F + .01), (x1, ya, F + .01), (x1, ys, F + .01), (x0, ys, F + .01)); b.quad(wood, (x0, ys, F + H - .02), (x1, ys, F + H - .02), (x1, ya, F + H - .02), (x0, ya, F + H - .02))
    for i in range(12): x = x0 + .7 + i * (2 * W - 1.4) / 11; b.box(wood, x - .07, x + .07, ya + .4, ys, F + H - .24, F + H - .03)
    for i in range(n): b.pendant(x0 + (i + .5) * w, ya + 1.7, F + H - .2, .35, .13)
    z = F + H; b.box("Paver#C98B66", x0, x1, ya, ys, z, z + .06); b.rail((x0 + .15, ya + .15), (x1 - .15, ya + .15), z + .06, "iron", 1.0, iron); b.rail((x0 + .15, ys + 2), (x0 + .15, ya + .15), z + .06, "iron", 1.0, iron); b.rail((x1 - .15, ya + .15), (x1 - .15, ys), z + .06, "iron", 1.0, iron)
    # upper floor: main hip roof plus a lower wing
    xa, xb = x0 + 3.6, x1; b.room(xa, xb, ys, -.6, z, z + H, wall, S=[("slide", 1.0, 3.4, .06, 2.4, 2, 1), ("slide", 5.2, 7.6, .06, 2.4, 2, 1), ("slide", 9.4, 11.8, .06, 2.4, 2, 1)], N=[("win", 1.6, 2.8, .7, 2.2, 2, 3), ("win", 5.4, 7.6, .1, 2.3, 2, 2), ("win", 10, 11.2, .7, 2.2, 2, 3)], E=[("win", 5, 6.2, .7, 2.2, 2, 3), ("win", 10, 11.2, .7, 2.2, 2, 3)], W=[("win", 4, 5.2, .7, 2.2, 2, 3)], frame=fr, floor="Wood#8B5A38")
    b.bedroom(xa + 3.6, xa + 9.4, ys, ys + 5.6, z, H, "Fabric#B5563C"); b.quad("Stucco#F1E4CC", (xa + .2, ys + 6, z), (xb - .2, ys + 6, z), (xb - .2, ys + 6, z + H), (xa + .2, ys + 6, z + H)); b.hip(xa, xb, ys, -.6, z + H, 2.4, roof)
    # little balcony to the street
    xc = xb - 6.5; b.box(wall, xc - 1.6, xc + 1.6, -.6, .6, z - .1, z + .08); b.rail((xc + 1.5, .5), (xc - 1.5, .5), z + .08, "iron", 1.0, iron); b.rail((xc - 1.5, .5), (xc - 1.5, -.6), z + .08, "iron", 1.0, iron); b.rail((xc + 1.5, -.6), (xc + 1.5, .5), z + .08, "iron", 1.0, iron)
    # round tower on the west corner
    tc = (x0 + 2.0, -3.0); r = 2.5; P = arc(*tc, r, 0, 360, 24); curvewall(b, P, z - .2, z + 3.6, wall, glass=False); 
    for a in (60, 100, 140, 210, 260):
        th = math.radians(a); c = (tc[0] + (r + .02) * math.cos(th), tc[1] + (r + .02) * math.sin(th)); b.cbox(fr, (*c, z + 1.7), (.86, .12, 1.7), a - 90); b.cbox("Gloss#35525E", (*c, z + 1.7), (.7, .18, 1.54), a - 90)
    N = 24; b.cyl(roof, tc, r + .5, z + 3.6, z + 5.6, N, .02, False); b.cyl(wood, tc, r + .5, z + 3.42, z + 3.6, N, bottom=True, cap=False); b.cyl(iron, tc, .04, z + 5.5, z + 6.5, 5)
    b.hip(x0 + .1, xa, ys, -5.8, z + .02, 1.3, roof, .3)
    b.box(wall, x1 - 2.2, x1 - 1.1, -9, -8, z + H, z + H + 3.1); b.box(roof, x1 - 2.35, x1 - .95, -9.15, -7.85, z + H + 3.1, z + H + 3.25)
    b.bougain(x1 - 8, x1 - 6.8, .18, .4, 2.8); b.bougain(x0 + .2, x0 + 2.6, ya - .1, F + 1.6, F + 3.1); b.bougain(x1 - 1.2, x1 - .1, .16, 1.2, 4.6); b.planter(x0 + .4, x0 + 3.6, .15, .7, 0, .4, "Paver#C98B66")
    # deck
    b.deck(x0, x1, ya - 2.4, ya, F, "Paver#C98B66", wall); 
    for sx, ex in ((x0 + .1, -1.0), (1.0, x1 - .1)): b.rail((sx, ya - 2.3), (ex, ya - 2.3), F, "iron", 1.0, iron)
    b.rail((x0 + .1, ya), (x0 + .1, ya - 2.3), F, "iron", 1.0, iron); b.rail((x1 - .1, ya - 2.3), (x1 - .1, ya), F, "iron", 1.0, iron); beachstairs(b, -.9, .9, ya - 2.4, "Paver#C98B66", iron)
    b.lounger(x0 + 1.4, ya - 1.2, F, 0, "Fabric#E9D9BC"); b.lounger(x0 + 2.7, ya - 1.2, F, 0, "Fabric#E9D9BC"); b.umbrella(x1 - 2.6, ya - 1.2, F, "Fabric#D88A4E", 1.2)
    for x in (x0 + .5, x1 - .5, -1.6, 1.6): b.cyl("Paver#B9653F", (x, ya - .7), .24, F, F + .5, 10, .3); b.shrub(x, ya - .7, F + .35, .34, "#5E8A45", "#C8327E")
    b.pilings(x0 + .5, x1 - .5, ya - 1.8, ys - .6, F - .3, 5, 3, "Concrete#D9CFB9", .5, False)
    b.shell(wall, x0, x1, ys - 3, 0, 0, z); b.shell(wall, xa, xb, ys, -.6, z, z + H); b.shell(roof, xa - .5, xb + .5, ys - .5, 0, z + H, z + H + 1.2); b.shell(wall, x0, x0 + 4.4, -5.4, -.6, z, z + 3.6); b.shell(roof, x0 + .4, x0 + 3.6, -4.6, -1.4, z + 3.6, z + 5)
    return b

def modern_barn(beach, wall="SidingV#2E3134", roof="Metal#3A3D40", wood="Wood#C49A6C"):
    """twin gabled barns joined by glass"""
    b = B(16); b.trim = wall; b.garage = "Wood#C49A6C"; b.door = "WoodV#C49A6C"; W = 7.8; x0, x1 = -W, W; ys = -17; fr = "Metal#18191B"; under(b, x0, x1, ys, beach, wall, "Concrete#A9A69F", frame=fr)
    b.wall((x1, 0), (x0, 0), 0, F - .3, "Concrete#B4B0A7", [("garage", .8, 6.0, .02, 2.2, 1), ("door", 7.2, 8.4, .1, 2.2), ("win", 10, 14.6, 1.2, 2.0, 4, 1)], frame=fr, caps=False); frontstep(b, x1 - 7.8, 2.4); number(b, x1 - 6.9, .02, 1.6); b.box(wood, x0, x1, ys, .02, F - .3, F, skip="TB")
    for xa, xb, y0, y1, s in ((x0, -1.2, ys, -.4, 0), (1.2, x1, ys - 1.2, .4, 1)):
        w = xb - xa; b.room(xa, xb, y0, y1, F, F + 5.2, wall, S=[("slide", .4, w - .4, .05, 2.7, 3, 1), ("win", .4, w - .4, 2.95, 5.1, 3, 1)], N=[("win", 1, w - 1, .4, 2.4, 3, 1), ("win", 1.6, w - 1.6, 3.1, 4.9, 2, 1)], E=[("win", 3, 4.4, 3.2, 4.7, 1, 1), ("win", 8, 9.4, .5, 4.7, 1, 2)], W=[("win", 6, 7.4, .5, 4.7, 1, 2), ("win", 12, 13.4, 3.2, 4.7, 1, 1)], frame=fr, floor="Wood#CDB08A", ceil=False)
        b.gable(xa, xb, y0, y1, F + 5.2, 2.9, roof, wall, "y", .35, "Metal#18191B")
        gm = "Gloss#4A6B78"; xm = (xa + xb) / 2
        for y, sg in ((y0 - .03, 1), (y1 + .03, -1)): p = [(xa + 1.2, y, F + 5.35), (xb - 1.2, y, F + 5.35), (xm, y, F + 5.35 + 1.9)]; b.face(gm, p if sg > 0 else p[::-1]); [b.bar(fr, p[i], p[(i + 1) % 3], .08) for i in range(3)]; b.bar(fr, (xm, y, F + 5.35), (xm, y, F + 7.25), .07)
        b.quad("Wood#CDB08A", (xa, y0 + 2.2, F + 2.85), (xb, y0 + 2.2, F + 2.85), (xb, y1, F + 2.85), (xa, y1, F + 2.85)); b.quad("Stucco#F2EEE6", (xb, y0 + 2.2, F + 2.7), (xa, y0 + 2.2, F + 2.7), (xa, y1, F + 2.7), (xb, y1, F + 2.7))
        b.box(wood, xa + .2, xb - .2, y0 + 2.15, y0 + 2.25, F + 2.7, F + 2.86); b.rail((xa + .2, y0 + 2.2), (xb - .2, y0 + 2.2), F + 2.86); b.quad("Stucco#EFEAE0", (xa + .2, y0 + 7.5, F), (xb - .2, y0 + 7.5, F), (xb - .2, y0 + 7.5, F + 5.2), (xa + .2, y0 + 7.5, F + 5.2))
        if s: b.dining((xa + xb) / 2, y0 + 3, F + .02, 2.6, 1); b.pendant(xm - .6, y0 + 3, F + 2.7, .7, .2); b.pendant(xm + .6, y0 + 3, F + 2.7, .7, .2); b.box("Marble#F0EDE6", xa + 1, xb - 1, y0 + 5.6, y0 + 6.5, F, F + .95)
        else: furnish(b, xa, xb, y0, y0 + 7.5, F, 2.8, "Fabric#C9C3B8", "Plain#D9A441")
        b.bed(xm, y0 + 5.2, F + 2.87, 0, th="Fabric#3D4A52")
    b.room(-1.2, 1.2, ys + 3, -3, F, F + 2.9, wall, S=[("slide", .1, 2.3, .05, 2.7, 1, 1)], N=[("win", .1, 2.3, .05, 2.7, 1, 1)], frame=fr, floor="Wood#CDB08A", skip="EW"); b.flat(-1.1, 1.1, ys + 3, -3, F + 2.9, "Metal#3A3D40", .1, .18)
    b.box("Metal#2A2B2E", x1 - 2, x1 - 1.4, -8, -7.4, F + 5, F + 9.2)
    b.deck(x0, x1, ys - 5, ys, F, "Deck#B99872", wood); b.rail((x0 + .1, ys - 4.9), (x1 - 2, ys - 4.9), F, "cable", 1.05, fr); b.rail((x0 + .1, ys), (x0 + .1, ys - 4.9), F, "cable", 1.05, fr); b.rail((x1 - .1, ys - 4.9), (x1 - .1, ys - 1.2), F, "cable", 1.05, fr)
    b.pilings(x0 + .5, x1 - .5, ys - 4.5, ys - .6, F - .3, 5, 2, "Wood#5B4A3A"); beachstairs(b, x1 - 1.9, x1 - .4, ys - 5, "Deck#B99872", fr); deckset(b, x0 + .3, x1 - 2.6, ys - 5, F, "Fabric#E9E4DA")
    b.shell(wall, x0, -1.2, ys, 0, 0, F + 6.2); b.shell(wall, 1.2, x1, ys - 1, 0, 0, F + 6.2); b.shell(roof, x0 + 1.4, -2.6, ys, 0, F + 6.2, F + 7.6); b.shell(roof, 2.6, x1 - 1.4, ys, 0, F + 6.2, F + 7.6); b.shell("Plain#3C5A66", x0 + .5, -1.7, ys - .1, ys, F + .2, F + 5); b.shell("Plain#3C5A66", 1.7, x1 - .5, ys - 1.1, ys - 1, F + .2, F + 5)
    return b

def midcentury(beach, wall="Stucco#EFE6D2", acc="Stucco#D9713F", wood="Wood#A56A3E"):
    """a butterfly-roofed mid-century house: post and beam, breeze blocks, a pop of colour"""
    b = B(17); b.garage = "SidingV#D9713F" if acc == "Stucco#D9713F" else "SidingV" + acc[acc.index("#"):]; b.door = "WoodV" + acc[acc.index("#"):]; W = 8.6; x0, x1 = -W, W; ys = -15.5; fr = "Metal#3A2F27"; under(b, x0, x1, ys, beach, wall, "Stone#B79C7A", frame=fr)
    b.wall((x1, 0), (x0, 0), 0, F - .3, "Stone#B79C7A", [("garage", .8, 6.2, .02, 2.2, 1), ("door", 7.6, 8.8, .1, 2.2), ("win", 8.9, 10.0, .1, 2.2)], frame=fr, caps=False); frontstep(b, x1 - 8.6, 3)
    for i in range(9):          # breeze block screen
        for j in range(5): x, z = x0 + .8 + i * .55, .2 + j * .42; [b.box(wall, x + a, x + c, .25, .42, z + d, z + e) for a, c, d, e in ((0, .55, 0, .07), (0, .07, .07, .42), (.24, .31, .07, .42), (.07, .55, .2, .27))]
    b.box(wall, x0 + .7, x0 + 5.85, .22, .45, 2.3, 2.42); b.box(wood, x0, x1, ys, .02, F - .3, F, skip="TB")
    hE, hW, hM = 4.3, 4.6, 3.0; xm = 1.2
    def top(x): return hM + (hW - hM) * max(0, (xm - x) / (xm - x0)) + (hE - hM) * max(0, (x - xm) / (x1 - xm))
    n = 8; w = (x1 - x0) / n
    for i in range(n):          # post and beam glass wall up to the butterfly roof
        xa, xb = x0 + i * w, x0 + (i + 1) * w; za, zb = top(xa), top(xb)
        for y, sg in ((ys, 1), (0, -1)):
            solid = sg < 0 and i in (0, 1, 5, 6, 7)
            lo = 0 if not solid else 0
            m = wall if solid else GLASS; p = [(xa, y, F), (xb, y, F), (xb, y, F + zb - .2), (xa, y, F + za - .2)]
            b.face(m, p if sg > 0 else p[::-1]); 
            if solid: b.quad("Stucco#EFEAE0", *([(q[0], q[1] - .15, q[2]) for q in p]))
            if not solid: b.bar(fr, (xa, y, F + 2.35), (xb, y, F + 2.35), .07); b.bar(fr, (xa, y, F + .05), (xb, y, F + .05), .08)
            b.bar(wood, (xa, y, F), (xa, y, F + za - .15), .13); b.bar(wood, (xa, y - sg * 0, F + za - .28), (xb, y, F + zb - .28), .12, .24)
        if i in (1, 5): b.bar(fr, ((xa + xb) / 2, ys, F), ((xa + xb) / 2, ys, F + 2.35), .06)
        b.bar(wood, (xa, ys - 2.6, F + za - .32), (xa, 1.2, F + za - .32), .12, .28)
    b.bar(wood, (x1, ys, F), (x1, ys, F + hE - .15), .13); b.bar(wood, (x1, 0, F), (x1, 0, F + hE - .15), .13)
    b.wall((x1, ys), (x1, 0), F, F + hE - .2, "Stone#B79C7A", [("win", 1, 4, .05, 2.6, 2, 1)], frame=fr, caps=False); b.wall((x0, 0), (x0, ys), F, F + hW - .2, acc, [("win", 11.5, 14.5, .05, 2.6, 2, 1)], frame=fr, caps=False)
    rf = "Sand#D9D2C4"; b.slope(rf, (x0 - 1.4, 1.6, F + hW + .28), (x0 - 1.4, ys - 3.2, F + hW + .28), (xm, ys - 3.2, F + hM - .02), (xm, 1.6, F + hM - .02), .2, "Plain#F4F0E6"); b.slope(rf, (x1 + 1.2, ys - 3.2, F + hE + .22), (x1 + 1.2, 1.6, F + hE + .22), (xm, 1.6, F + hM - .02), (xm, ys - 3.2, F + hM - .02), .2, "Plain#F4F0E6")
    b.quad("Wood#B98F62", (x0, ys, F + .02), (x1, ys, F + .02), (x1, 0, F + .02), (x0, 0, F + .02)); b.quad(wood, (x0 + .2, ys + 7, F), (x1 - .2, ys + 7, F), (x1 - .2, ys + 7, F + 3), (x0 + .2, ys + 7, F + 3)); furnish(b, x0, x1, ys, ys + 7, F, 3, "Fabric#3F8C8C", "Plain#E3B23C", "Fabric#E0A25A")
    b.box("Stone#A58B6B", x1 - 3.6, x1 - 1.8, -8, -6.6, F, F + 6.2); b.cyl("Plain#D9713F", (x0 + 6.3, ys + 5.6), .1, F + 1.4, F + 4, 8); b.cyl("Plain#D9713F", (x0 + 6.3, ys + 5.6), .62, F + .5, F + 1.4, 14, .1)
    b.deck(x0, x1, ys - 5, ys, F, "Deck#B28A60", wood); b.rail((x0 + 2.0, ys - 4.9), (x1 - .1, ys - 4.9), F, "cable", 1.0, fr); b.rail((x0 + .1, ys), (x0 + .1, ys - 4.9), F, "cable", 1.0, fr); b.rail((x1 - .1, ys - 4.9), (x1 - .1, ys), F, "cable", 1.0, fr)
    b.pilings(x0 + .5, x1 - .5, ys - 4.5, ys - .6, F - .3, 5, 2); beachstairs(b, x0 + .3, x0 + 1.9, ys - 5, "Deck#B28A60", fr); deckset(b, x0 + 2.3, x1 - .4, ys - 5, F, "Fabric#E7A24A")
    b.shell(wall, x0, x1, ys, 0, 0, F + 3.2); b.shell(rf, x0 - 1.2, xm - 4, ys - 2.6, 1.2, F + 3.7, F + 4.3); b.shell(rf, xm + 4, x1 + 1, ys - 2.6, 1.2, F + 3.5, F + 4.1); b.shell("Plain#4A6B72", x0 + .4, x1 - .4, ys - .1, ys, F + .1, F + 3)
    return b

def cottage(beach, wall="Siding#A9CBD1", roof="Shingle#8C8478", trim="Plain#FBFAF6", door="WoodV#E0704F"):
    """a painted clapboard surf cottage with a wraparound porch"""
    b = B(18); b.trim = trim; b.door = door; b.garage = "SidingV#FBFAF6"; W = 6.9; x0, x1 = -W, W; ys = -15; fr = "Plain#FBFAF6"; under(b, x0, x1, ys, beach, wall, "Stone#B9B0A2", frame=fr)
    b.wall((x1, 0), (x0, 0), 0, F - .3, wall, [("garage", .8, 5.2, .02, 2.15, 4), ("door", 6.8, 7.9, .1, 2.2), ("trim", 9.8, 11.8, .9, 2.0, 3, 2)], frame=fr, caps=False); frontstep(b, x1 - 7.35, 2.2); sconce(b, x1 - 6.4, 0, 1.4); b.box(trim, x0 - .05, x1 + .05, ys - .05, .05, F - .3, F, skip="TB")
    b.room(x0, x1, ys, 0, F, F + 2.8, wall, S=[("trim", .8, 2.6, .5, 2.2, 2, 2), ("slide", 4.0, 9.8, .05, 2.3, 4, 1), ("trim", 11.2, 13.0, .5, 2.2, 2, 2)], N=[("trim", 1.2, 2.6, .7, 2.2, 2, 2), ("trim", 4.6, 6, .7, 2.2, 2, 2), ("trim", 10.4, 11.8, .7, 2.2, 2, 2)], E=[("trim", 3, 4.4, .7, 2.2, 2, 2), ("trim", 9, 10.4, .7, 2.2, 2, 2)], W=[("trim", 4, 5.4, .7, 2.2, 2, 2), ("trim", 10, 11.4, .7, 2.2, 2, 2)], frame=fr, floor="Wood#D9BF98", ceil=False)
    furnish(b, x0, x1, ys, ys + 6.5, F, 2.8, "Fabric#FFFFFF", "Plain#E0704F", "Fabric#7FB3C0"); b.quad("Stucco#F6F3EB", (x0 + .2, ys + 6.5, F), (x1 - .2, ys + 6.5, F), (x1 - .2, ys + 6.5, F + 2.8), (x0 + .2, ys + 6.5, F + 2.8))
    z = F + 2.8; b.gable(x0, x1, ys, 0, z, 4.4, roof, wall, "x", .5, trim)
    for y0, y1, sg in ((ys - .1, ys + 5.4, 1), (-5.4, .1, -1)):
        b.box(wall, -2.4, 2.4, y0, y1, z - .1, z + 2.6, skip="BS" if sg > 0 else "BN"); b.gable(-2.4, 2.4, y0, y1, z + 2.6, 1.9, roof, wall, "y", .4, trim)
        ops = [("trim", .7, 2.0, .7, 2.2, 2, 2), ("trim", 2.8, 4.1, .7, 2.2, 2, 2)]
        if sg > 0: b.wall((-2.4, y0 - .02), (2.4, y0 - .02), z, z + 2.5, wall, ops, frame=fr, t=.1)
        else: b.wall((2.4, y1 + .02), (-2.4, y1 + .02), z, z + 2.5, wall, ops, frame=fr, t=.1)
    b.box("Paver#A4593F", x0 + 1.4, x0 + 2.5, -8, -7, z, z + 5.6)
    yd = ys - 4.4; b.deck(x0, x1, yd, ys, F, "Deck#C9C2B4", trim)
    for i in range(6): x = x0 + .2 + i * (2 * W - .4) / 5; b.box(trim, x - .08, x + .08, ys - 3.0, ys - 2.84, F, F + 2.4)
    b.slope(roof, (x0 - .3, ys - 3.3, F + 2.4), (x1 + .3, ys - 3.3, F + 2.4), (x1 + .3, ys + .05, F + 3.0), (x0 - .3, ys + .05, F + 3.0), .1, trim); b.box(trim, x0, x1, ys - 3.02, ys - 2.82, F + 2.2, F + 2.4)
    b.rail((x0 + .1, yd + .1), (-.9, yd + .1), F, "picket", .95, trim); b.rail((.9, yd + .1), (x1 - .1, yd + .1), F, "picket", .95, trim); b.rail((x0 + .1, ys), (x0 + .1, yd + .1), F, "picket", .95, trim); b.rail((x1 - .1, yd + .1), (x1 - .1, ys), F, "picket", .95, trim); beachstairs(b, -.8, .8, yd, "Deck#C9C2B4", trim)
    for i, c in enumerate(("#F2C84B", "#E0704F", "#3F9AA8")): b.cbox("Gloss" + c, (x0 + .7 + i * .62, ys - .35, F + 1.15), (.5, .07, 2.2), 0, -8)
    b.chair(2.6, ys - 1.3, F, 0, "Fabric#E0704F"); b.chair(4.0, ys - 1.3, F, 0, "Fabric#E0704F"); b.table(3.3, ys - 1.4, F, .5, .5, .5); b.bar("Fabric#F3EFE6", (x1 - .5, ys - .4, F + 1.2), (x1 - 2.2, ys - 2.7, F + 1.0), .7, .05)
    b.pilings(x0 + .4, x1 - .4, yd + .5, ys - .5, F - .3, 4, 2, "Wood#8F8678"); 
    for x in (x0 + .7, -1.2, 1.0, x1 - .6): b.shrub(x, .55, 0, .42, "#6E9A58", "#F2A7C0")
    b.shell(wall, x0, x1, ys, 0, 0, z + .8); b.shell(roof, x0, x1, ys + 2.6, -2.6, z + .8, z + 3.2); b.shell(wall, -2.4, 2.4, ys, 0, z, z + 3.4); b.shell("Plain#4A6B72", x0 + 2, x1 - 2, ys - .1, ys, F + .1, F + 2.3)
    return b

def pacific_modern(beach, wall="Stucco#EDE4D3", stone="Stone#C2AF92", wood="Wood#A8764A"):
    """warm Palisades modern: limestone piers, deep flat roofs, tall sliders"""
    b = B(19); b.garage = "Wood#A8764A"; b.door = "WoodV#A8764A"; W = 8.8; x0, x1 = -W, W; ys = -17; fr = "Metal#4A3F35"; under(b, x0, x1, ys, beach, wall, stone, frame=fr)
    b.wall((x1, 0), (x0, 0), 0, F - .3, stone, [("garage", .8, 6.6, .02, 2.25, 1), ("win", 8.0, 8.7, .1, 2.25), ("door", 8.8, 10.4, .1, 2.25), ("win", 10.5, 11.2, .1, 2.25)], frame=fr, caps=False); frontstep(b, x1 - 9.6, 4); b.flat(x1 - 11.8, x1 - 7.4, -.4, 1.5, F - .28, wood, 0, .24, wood); b.planter(x0 + .3, x0 + 5, .15, .9, 0, .5, stone); number(b, x1 - 7.6, .02, 1.5, "Metal#C9A86A")
    b.box(wall, x0, x1, ys, .02, F - .3, F, skip="TB")
    b.room(x0, x1, ys, 0, F, F + H, wall, S=glazing(2 * W, 4, .03, 2.8, .9, 2), N=[("win", 1.2, 6.2, 1.9, 2.6, 4, 1), ("win", 11.4, 16.2, .5, 2.6, 3, 1)], E=[("win", 2, 4.5, .05, 2.8, 1, 1)], W=[("win", 12, 14.5, .05, 2.8, 1, 1)], frame=fr, floor="Wood#C6A57C"); furnish(b, x0 + .5, x1 - .5, ys, ys + 7.4, F, H, "Fabric#EFE7D8", "Plain#5E7F6B", "Fabric#B9A98A"); b.quad(wood, (x0 + .2, ys + 7.4, F), (x1 - .2, ys + 7.4, F), (x1 - .2, ys + 7.4, F + H), (x0 + .2, ys + 7.4, F + H))
    z = F + H
    for x in (x0 + .3, -.45, x1 - 1.2): b.box(stone, x, x + .9, ys - 2.6, ys + .3, F - 2.6 if not beach else F - .3, z, skip="T")
    b.flat(x0, x1, ys - 2.8, 0, z, wall, .5, .34, wood); xa, xb = x0 + 1.0, x1 - 3.4; z2 = z + .34
    b.room(xa, xb, ys + 2.4, -1.2, z2, z2 + 2.9, wood, S=glazing(xb - xa, 3, .03, 2.65, .4, 2), N=[("win", 1, 5.4, .4, 2.5, 3, 1), ("win", 7.4, 11.8, 1.6, 2.5, 3, 1)], E=[("win", 1, 4, .05, 2.65, 2, 1)], W=[("win", 8, 11, 1.4, 2.4, 2, 1)], frame=fr, floor="Wood#C6A57C"); b.bedroom((xa + xb) / 2 - 3, (xa + xb) / 2 + 3, ys + 2.4, ys + 8, z2, 2.9, "Fabric#8B9A7A"); b.quad("Stucco#EFE6D6", (xa + .2, ys + 8.2, z2), (xb - .2, ys + 8.2, z2), (xb - .2, ys + 8.2, z2 + 2.9), (xa + .2, ys + 8.2, z2 + 2.9))
    b.box(stone, xb - .4, xb + 1.0, -8, -5.4, z2, z2 + 4.4); b.flat(xa, xb, ys + 1.0, -1.2, z2 + 2.9, wall, 1.1, .3, wood)
    b.rail((x0 - .3, ys - 3.1), (x1 + .3, ys - 3.1), z2, "glass"); b.rail((x1 + .3, ys - 3.1), (x1 + .3, -.4), z2, "glass"); b.lounger(xa + 3, ys + .2, z2); b.lounger(xa + 4.2, ys + .2, z2); b.sofa(x1 - 1.6, ys + 3, z2, 2, 0); b.firepit(x1 - 1.6, ys + .8, z2); b.planter(x0 - .2, x0 + .3, -14, -3, z2, .45, wall)
    b.deck(x0, x1, ys - 5.6, ys, F, "Deck#B99872", wall); b.rail((x0 + .1, ys - 5.5), (x1 - 2.1, ys - 5.5), F); b.rail((x0 + .1, ys - 2.6), (x0 + .1, ys - 5.5), F); b.rail((x1 - .1, ys - 5.5), (x1 - .1, ys - 2.6), F); b.pilings(x0 + .5, x1 - .5, ys - 5.1, ys - .6, F - .3, 5, 2, "Concrete#C9C0AF", .45, False); beachstairs(b, x1 - 2, x1 - .3, ys - 5.6, "Deck#B99872"); deckset(b, x0 + 1.2, x1 - 2.6, ys - 5.6, F)
    b.shell(stone, x0, x1, ys, 0, 0, F); b.shell(wall, x0, x1, ys, 0, F, z2); b.shell(wood, xa, xb, ys + 2.4, -1.2, z2, z2 + 2.9); b.shell(wall, xa - 1, xb + 1, ys + 1, -.2, z2 + 2.9, z2 + 3.2); b.shell("Plain#4A6470", x0 + 1, x1 - 1, ys - .1, ys, F + .1, F + 2.8); b.shell("Plain#4A6470", xa + .4, xb - .4, ys + 2.3, ys + 2.4, z2 + .1, z2 + 2.6)
    return b

PLAIN = dict(bluff=bluff_house, seaglass=sea_glass, sunset=sunset_point, overlook=overlook, casa=casa_marea, barn=modern_barn, mid=midcentury, cottage=cottage, pacific=pacific_modern)
from sides import dress
DESIGNS = {n: (lambda beach, n=n, f=f: dress(f(beach), n, beach)) for n, f in PLAIN.items()}
