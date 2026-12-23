"""Specs for every Pocket Life car. Body stations: (x, halfW, bottomZ, shoulderZ, topZ, crown), front first.
Cabin stations: (x, beltHalfW, beltZ, roofHalfW, roofZ)."""

CARS = {}

# Shared 4-door sedan body (police, taxi)
_SEDAN = dict(
    doors=4, head="slim", tail="bar", grille="wide", intake="small", exhaust="dual", rear_seats=True,
    body=[(2.40, .80, .28, .66, .74, 0), (2.33, .87, .24, .72, .80, .01), (2.05, .89, .23, .76, .84, .02), (1.45, .895, .23, .78, .86, .02),
          (0.85, .89, .23, .80, .88, .01), (-0.50, .89, .23, .82, .90, 0), (-1.45, .90, .23, .83, .92, 0), (-2.20, .89, .25, .84, .95, 0),
          (-2.36, .86, .30, .82, .93, 0), (-2.42, .81, .36, .77, .89, 0)],
    cabin=[(0.90, .79, .88, .77, .89), (0.20, .79, .89, .67, 1.42), (-0.85, .79, .90, .68, 1.44), (-1.45, .79, .915, .69, 1.36), (-1.95, .80, .94, .74, .985)],
    cabin_top=['g', 'b', 'b', 'g'], cabin_side=[1, 1, 2, 2],
    wheels=dict(x=[1.45, -1.45], r=0.33, track=0.79, width=0.23, rim="steel", rim_color="#C8CBD0"),
)

# Maple police cruiser: navy, white side band, light bar, push bar
CARS["bl-police"] = dict(_SEDAN, paint="#1E2A50", stripe="#F2F2F2", extras=["lightbar", "pushbar"], kit=False,
                         wheels=dict(_SEDAN["wheels"], rim="steel", rim_color="#2A2B30"))

# City taxi: yellow with a black checker band and roof sign
CARS["bl-taxi"] = dict(_SEDAN, paint="#F2C14E", stripe="#16171B", sign="#FFF6D6", extras=["taxisign"], kit=False)

# Brook cargo van (also the SWAT van when painted black)
CARS["bl-van"] = dict(
    paint="#E8E4DC", doors=2, head="square", tail="vertical", grille="wide", intake="small", exhaust="single", kit=False, rear_seats=False,
    body=[(2.55, .86, .40, .82, .92, 0), (2.48, .92, .36, .88, .98, .01), (2.20, .94, .35, .92, 1.02, .02), (1.75, .95, .35, .94, 1.04, .02),
          (1.20, .95, .35, .95, 1.05, .01), (-0.50, .95, .35, .96, 1.06, 0), (-1.70, .95, .35, .96, 1.06, 0), (-2.45, .95, .36, .96, 1.06, 0),
          (-2.53, .92, .40, .94, 1.04, 0), (-2.57, .88, .45, .90, 1.00, 0)],
    cabin=[(1.70, .90, 1.05, .88, 1.06), (0.80, .90, 1.06, .84, 2.05), (-0.20, .90, 1.06, .84, 2.12), (-1.40, .90, 1.06, .84, 2.12), (-2.50, .90, 1.06, .84, 2.12)],
    cabin_top=['g', 'b', 'b', 'b'], cabin_side=[1, 1, 0, 0], interior_x=(1.55, -0.20),
    wheels=dict(x=[1.75, -1.70], r=0.36, track=0.84, width=0.25, rim="steel", rim_color="#BFC3C8", arch=0.43),
)

# Delivery box truck: cab + tall cargo box
CARS["bl-delivery"] = dict(
    paint="#E8E4DC", accent="#F4F2EC", stripe="#2D6CDF", side_stripe=False, doors=2, head="square", tail="vertical", grille="big", intake="none",
    exhaust="single", kit=False, extras=["cargobox"], cargo_x=0.20, cargo_top=2.75,
    body=[(2.75, .90, .50, .92, 1.02, 0), (2.68, .96, .45, .98, 1.08, .01), (2.40, .98, .44, 1.02, 1.12, .02), (1.95, .99, .44, 1.04, 1.13, .02),
          (1.30, .99, .44, 1.05, 1.14, .01), (0.30, .99, .44, 1.06, 1.15, 0), (-1.70, .99, .44, 1.06, 1.15, 0), (-2.65, .99, .45, 1.06, 1.15, 0),
          (-2.72, .96, .48, 1.04, 1.13, 0), (-2.76, .92, .52, 1.00, 1.10, 0)],
    cabin=[(1.30, .94, 1.14, .92, 1.15), (0.75, .94, 1.15, .88, 2.20), (0.25, .94, 1.15, .88, 2.22)],
    cabin_top=['g', 'b'], cabin_side=[1, 1], interior_x=(1.30, 0.25),
    wheels=dict(x=[1.95, -1.75], r=0.40, track=0.86, width=0.28, rim="steel", rim_color="#BFC3C8", arch=0.47),
)

# Solis Phantom: the vault supercar, low mid-engine, black with a violet pinstripe
CARS["bl-phantom"] = dict(
    paint="#14161C", paint_metal=0.75, stripe="#7B4DFF", doors=2, head="slim", tail="bar", grille="slot", intake="big", exhaust="quad",
    extras=["wing"], wing_h=0.12, seat="#1D1E22", seat_accent="#7B4DFF",
    body=[(2.30, .80, .14, .36, .42, 0), (2.20, .92, .12, .46, .52, .02), (1.85, .97, .11, .56, .64, -.03), (1.40, 1.0, .11, .68, .78, -.10),
          (0.80, .95, .11, .62, .70, -.02), (-0.20, .94, .11, .66, .76, 0), (-1.35, 1.01, .11, .72, .84, 0), (-1.95, .99, .12, .74, .86, 0),
          (-2.20, .95, .15, .72, .84, 0), (-2.28, .88, .20, .68, .80, 0)],
    cabin=[(0.95, .72, .70, .70, .71), (0.25, .72, .73, .56, 1.10), (-0.45, .72, .75, .56, 1.11), (-1.55, .78, .82, .66, .88)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 2],
    wheels=dict(x=[1.40, -1.35], r=0.34, track=0.85, width=0.29, rim="turbine", rim_color="#C8CBD0", caliper="#7B4DFF"),
)

