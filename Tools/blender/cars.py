"""Specs for every Pocket Life car. Body stations: (x, halfW, bottomZ, shoulderZ, topZ, crown), front first.
Cabin stations: (x, beltHalfW, beltZ, roofHalfW, roofZ)."""

CARS = {}

# Kaze R-Spec GT: late-90s twin-turbo coupe, silver + blue (the reference car)
CARS["bl-tuner-r"] = dict(
    paint="#B9BEC6", stripe="#1238C8", rhd=True, doors=2, head="angular", tail="round4", grille="slot", intake="big",
    exhaust="single", extras=["hoodduct"],
    body=[(2.34, 0.80, 0.25, 0.72, 0.785, 0.00), (2.29, 0.87, 0.21, 0.77, 0.825, 0.01), (2.08, 0.895, 0.20, 0.79, 0.850, 0.015),
          (1.70, 0.900, 0.20, 0.80, 0.865, 0.03), (1.33, 0.915, 0.20, 0.805, 0.875, 0.035), (0.75, 0.890, 0.20, 0.81, 0.890, 0.02),
          (-0.10, 0.885, 0.20, 0.815, 0.915, 0.01), (-0.95, 0.885, 0.20, 0.83, 0.935, 0.0), (-1.33, 0.925, 0.20, 0.84, 0.950, 0.0),
          (-1.65, 0.915, 0.20, 0.845, 0.967, 0.0), (-2.05, 0.890, 0.22, 0.85, 0.985, 0.0), (-2.24, 0.860, 0.28, 0.83, 0.960, 0.0),
          (-2.31, 0.800, 0.36, 0.76, 0.880, 0.0)],
    cabin=[(0.86, 0.79, 0.880, 0.775, 0.888), (0.02, 0.79, 0.908, 0.675, 1.36), (-0.92, 0.79, 0.932, 0.680, 1.365), (-1.62, 0.80, 0.963, 0.735, 1.005)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 2],
    wheels=dict(x=[1.33, -1.33], r=0.335, track=0.79, width=0.245, rim="split5", rim_color="#C8CBD0"),
)

# Brook Wagon: long-roof family wagon, sand beige
CARS["bl-wagon"] = dict(
    paint="#B8A88E", doors=4, head="square", tail="vertical", grille="wide", intake="small", exhaust="single", rear_seats=True,
    body=[(2.35, .80, .30, .66, .74, 0), (2.28, .86, .25, .72, .80, .01), (2.00, .88, .24, .76, .84, .02), (1.40, .885, .24, .78, .86, .02),
          (0.85, .88, .24, .80, .88, .01), (-0.50, .88, .24, .82, .90, 0), (-1.40, .885, .24, .83, .91, 0), (-2.15, .88, .26, .84, .92, 0),
          (-2.32, .85, .32, .82, .90, 0), (-2.36, .80, .38, .76, .86, 0)],
    cabin=[(0.90, .78, .88, .76, .89), (0.15, .78, .89, .66, 1.42), (-0.80, .78, .90, .67, 1.44), (-1.70, .78, .91, .67, 1.43), (-2.25, .78, .92, .66, 1.36)],
    cabin_top=['g', 'b', 'b', 'b'], cabin_side=[1, 1, 2, 3], cap_glass=True, extras=["roofrack"],
    wheels=dict(x=[1.40, -1.40], r=0.32, track=0.78, width=0.22, rim="steel", rim_color="#BFC3C8"),
)

# Vela Hatch GT: hot hatch, red
CARS["bl-hatch"] = dict(
    paint="#D9443A", doors=2, head="slim", tail="slim", grille="slot", intake="big", exhaust="center", rear_seats=True,
    body=[(2.05, .78, .27, .66, .72, 0), (1.99, .84, .23, .72, .78, .01), (1.75, .865, .22, .76, .82, .02), (1.28, .885, .22, .78, .84, .02),
          (0.75, .87, .22, .80, .87, .01), (-0.40, .87, .22, .82, .90, 0), (-1.25, .895, .22, .83, .92, 0), (-1.85, .87, .24, .84, .94, 0),
          (-2.00, .84, .30, .82, .92, 0), (-2.06, .79, .36, .76, .88, 0)],
    cabin=[(0.80, .78, .87, .76, .88), (0.00, .78, .89, .66, 1.38), (-1.20, .78, .91, .67, 1.40), (-1.95, .79, .93, .70, 1.16)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 2],
    wheels=dict(x=[1.28, -1.25], r=0.32, track=0.775, width=0.23, rim="six", rim_color="#2A2B30"),
)

# Kestrel Ridge SUV: navy, roof rails, black cladding
CARS["bl-suv"] = dict(
    paint="#2F4F6F", doors=4, head="square", tail="vertical", grille="big", intake="small", exhaust="dual", rear_seats=True,
    flare_mat="Trim", flare=0.04,
    body=[(2.30, .82, .45, .82, .90, 0), (2.24, .89, .40, .88, .96, .01), (2.00, .91, .39, .92, 1.00, .02), (1.42, .92, .39, .95, 1.03, .02),
          (0.85, .91, .39, .97, 1.05, .01), (-0.50, .91, .39, .99, 1.07, 0), (-1.40, .92, .39, 1.00, 1.08, 0), (-2.10, .91, .40, 1.00, 1.08, 0),
          (-2.27, .88, .44, .98, 1.06, 0), (-2.32, .84, .50, .94, 1.02, 0)],
    cabin=[(0.85, .81, 1.05, .79, 1.06), (0.20, .81, 1.06, .72, 1.70), (-0.80, .81, 1.07, .73, 1.72), (-1.70, .81, 1.08, .73, 1.71), (-2.22, .81, 1.08, .72, 1.62)],
    cabin_top=['g', 'b', 'b', 'b'], cabin_side=[1, 1, 2, 3], cap_glass=True, extras=["roofrack"],
    wheels=dict(x=[1.42, -1.40], r=0.37, track=0.80, width=0.27, rim="six", rim_color="#9EA3AA", arch=0.44),
)

# Arden Luxe: big luxury SUV, black with chrome
CARS["bl-luxe"] = dict(
    paint="#1E1E24", paint_metal=0.7, doors=4, head="slim", tail="bar", grille="big", intake="small", exhaust="quad", rear_seats=True,
    seat="#C9B79C", seat_accent="#8A6A4A", interior="#2A2420",
    body=[(2.45, .84, .45, .84, .93, 0), (2.38, .91, .40, .90, .99, .01), (2.10, .93, .39, .94, 1.03, .02), (1.50, .94, .39, .97, 1.06, .02),
          (0.90, .93, .39, .99, 1.08, .01), (-0.50, .93, .39, 1.01, 1.10, 0), (-1.50, .945, .39, 1.02, 1.11, 0), (-2.25, .93, .40, 1.02, 1.11, 0),
          (-2.42, .90, .44, 1.00, 1.09, 0), (-2.47, .86, .50, .96, 1.05, 0)],
    cabin=[(0.90, .83, 1.08, .81, 1.09), (0.20, .83, 1.09, .74, 1.74), (-0.85, .83, 1.10, .75, 1.76), (-1.85, .83, 1.11, .75, 1.75), (-2.38, .83, 1.11, .74, 1.64)],
    cabin_top=['g', 'b', 'b', 'g'], cabin_side=[1, 1, 2, 3], cap_glass=True,
    wheels=dict(x=[1.50, -1.50], r=0.38, track=0.82, width=0.28, rim="turbine", rim_color="#D4D7DC", arch=0.45),
)

# Torro Hauler: full-size pickup, white, chrome grille
CARS["bl-hauler"] = dict(
    paint="#E8E4DC", doors=2, head="square", tail="vertical", grille="big", intake="none", exhaust="single", bumper_mat="Chrome",
    body=[(2.70, .86, .50, .92, 1.00, 0), (2.64, .93, .45, .98, 1.08, .01), (2.30, .95, .44, 1.02, 1.12, .02), (1.75, .96, .44, 1.04, 1.13, .02),
          (1.05, .95, .44, 1.05, 1.14, .01), (-0.30, .95, .44, 1.06, 1.15, 0), (-1.60, .96, .44, 1.06, 1.15, 0), (-2.55, .95, .45, 1.06, 1.15, 0),
          (-2.66, .92, .48, 1.04, 1.13, 0), (-2.71, .88, .52, 1.00, 1.10, 0)],
    cabin=[(1.10, .85, 1.14, .83, 1.15), (0.45, .85, 1.15, .76, 1.86), (-0.55, .85, 1.15, .77, 1.88), (-0.75, .85, 1.15, .78, 1.80)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 0], extras=["bed"], bed=(-0.80, -2.64), interior_x=(1.10, -0.75),
    wheels=dict(x=[1.75, -1.60], r=0.39, track=0.84, width=0.28, rim="six", rim_color="#D4D7DC", arch=0.46),
)

# Solis Comet: low race car, yellow with black stripe and a big wing
CARS["bl-comet"] = dict(
    paint="#F2C14E", stripe="#16171B", doors=2, head="slim", tail="bar", grille="slot", intake="big", exhaust="quad", extras=["wing"], wing_h=0.30,
    body=[(2.25, .78, .16, .40, .46, 0), (2.15, .90, .13, .50, .56, .02), (1.80, .95, .12, .60, .70, -.03), (1.35, .98, .12, .70, .80, -.10),
          (0.70, .93, .12, .66, .76, -.02), (-0.30, .92, .12, .68, .80, 0), (-1.35, .99, .12, .72, .86, 0), (-1.95, .97, .13, .74, .88, 0),
          (-2.18, .93, .16, .72, .86, 0), (-2.24, .86, .22, .68, .82, 0)],
    cabin=[(0.75, .70, .74, .68, .75), (0.15, .70, .77, .55, 1.14), (-0.55, .70, .79, .55, 1.15), (-1.25, .72, .83, .60, .95)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 2],
    wheels=dict(x=[1.35, -1.35], r=0.33, track=0.83, width=0.28, rim="mesh", rim_color="#1E1F24", caliper="#F2C14E"),
)

# Vela Sprint: modern sports coupe, blue
CARS["bl-sprint"] = dict(
    paint="#2D6CDF", doors=2, head="slim", tail="bar", grille="slot", intake="big", exhaust="quad",
    body=[(2.28, .80, .20, .50, .56, 0), (2.20, .90, .17, .58, .64, .015), (1.90, .94, .16, .66, .75, -.02), (1.38, .96, .16, .73, .83, -.07),
          (0.80, .92, .16, .71, .81, .0), (-0.30, .91, .16, .72, .84, 0), (-1.35, .97, .16, .76, .90, 0), (-1.95, .95, .17, .78, .92, 0),
          (-2.20, .90, .22, .76, .88, 0), (-2.27, .84, .28, .72, .84, 0)],
    cabin=[(0.85, .76, .80, .74, .81), (0.10, .76, .83, .62, 1.24), (-0.65, .77, .85, .62, 1.25), (-1.75, .80, .91, .72, .96)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 2],
    wheels=dict(x=[1.38, -1.35], r=0.34, track=0.82, width=0.26, rim="turbine", rim_color="#2A2B30", caliper="#F2C14E"),
)

# Corsa Spyder: open roadster, red, roll hoops
CARS["bl-spyder"] = dict(
    paint="#C8282A", doors=2, head="slim", tail="slim", grille="wide", intake="small", exhaust="dual", open=True,
    seat="#8A3A22", seat_accent="#C9B79C", interior_x=(0.75, -0.95), extras=["hoops"],
    body=[(2.02, .76, .21, .50, .56, 0), (1.95, .84, .18, .57, .63, .015), (1.65, .87, .17, .64, .72, -.02), (1.25, .89, .17, .71, .80, -.07),
          (0.70, .86, .17, .68, .75, .0), (-0.30, .86, .17, .69, .76, 0), (-1.22, .90, .17, .71, .79, 0), (-1.80, .87, .18, .72, .80, 0),
          (-1.96, .83, .23, .70, .78, 0), (-2.02, .78, .29, .66, .74, 0)],
    cabin=[(0.75, .74, .745, .72, .75), (0.38, .74, .75, .66, 1.06)],
    cabin_top=['g'], cabin_side=[0],
    wheels=dict(x=[1.25, -1.22], r=0.32, track=0.78, width=0.24, rim="mesh", rim_color="#C8CBD0"),
)

# Hammer V8: black muscle car, hood scoop, white hood stripes
CARS["bl-v8"] = dict(
    paint="#16171B", stripe="#ECE8DE", side_stripe=False, doors=2, head="round", quad_round=True, tail="bar", grille="wide", intake="small",
    exhaust="dual", extras=["hoodscoop", "hoodstripes"],
    body=[(2.40, .84, .28, .68, .76, 0), (2.34, .90, .24, .74, .82, .01), (2.00, .92, .23, .78, .86, .03), (1.45, .93, .23, .80, .88, .04),
          (0.70, .92, .23, .82, .90, .02), (-0.40, .92, .23, .83, .92, 0), (-1.40, .955, .23, .85, .94, 0), (-2.15, .93, .24, .86, .95, 0),
          (-2.34, .90, .28, .84, .93, 0), (-2.40, .86, .34, .80, .90, 0)],
    cabin=[(0.65, .80, .90, .78, .91), (-0.15, .80, .92, .66, 1.32), (-0.95, .80, .93, .67, 1.33), (-1.70, .83, .945, .74, 1.0)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 2],
    wheels=dict(x=[1.45, -1.40], r=0.35, track=0.82, width=0.27, rim="six", rim_color="#2A2B30"),
)

# Hammer V8 GT: yellow muscle car, black stripes, wing
CARS["bl-v8gt"] = dict(CARS["bl-v8"], paint="#F2C14E", stripe="#16171B", extras=["hoodscoop", "hoodstripes", "wing"], wing_h=0.18,
                       wheels=dict(x=[1.45, -1.40], r=0.35, track=0.83, width=0.28, rim="split5", rim_color="#16171B", caliper="#F2C14E"))

# Torro Trail: lifted off-road pickup, forest green, off-road tires, snorkel
CARS["bl-trail"] = dict(
    paint="#3E6E4C", doors=2, head="round", tail="vertical", grille="big", intake="none", exhaust="single", flare_mat="Trim", flare=0.06,
    bumper_mat="Trim", extras=["bed", "snorkel", "roofrack"], bed=(-0.70, -2.40),
    body=[(2.45, .86, .62, .98, 1.06, 0), (2.39, .92, .58, 1.04, 1.13, .01), (2.10, .94, .57, 1.08, 1.17, .02), (1.60, .95, .57, 1.10, 1.18, .02),
          (1.00, .94, .57, 1.11, 1.19, .01), (-0.30, .94, .57, 1.12, 1.20, 0), (-1.45, .95, .57, 1.12, 1.20, 0), (-2.30, .94, .58, 1.12, 1.20, 0),
          (-2.41, .91, .61, 1.10, 1.18, 0), (-2.46, .87, .65, 1.06, 1.15, 0)],
    cabin=[(1.05, .85, 1.19, .83, 1.20), (0.40, .85, 1.20, .77, 1.88), (-0.48, .85, 1.20, .78, 1.89), (-0.65, .85, 1.20, .79, 1.82)],
    cabin_top=['g', 'b', 'g'], cabin_side=[1, 1, 0], interior_x=(1.05, -0.65),
    wheels=dict(x=[1.60, -1.45], r=0.43, track=0.86, width=0.32, rim="offroad", rim_color="#2A2B30", arch=0.50),
)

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

# Ford Mustang Dark Horse (2026, S650): Shadow Black, graphite hood stripes, blue Brembo calipers, pedestal wing
CARS["bl-mustang"] = dict(
    paint="#0E0F12", paint_metal=0.75, stripe="#2C2E33", side_stripe=False, doors=2, head="tribar", tail="tribar", grille="pony",
    intake="big", exhaust="quadwide", rear_seats=True, seat="#17181B", seat_accent="#2B5BD7", interior="#121215",
    extras=["powerdome", "extractors", "hoodstripes", "splitter", "rockers", "diffuser", "wing"], wing_h=0.17,
    body=[(2.32, .82, .22, .66, .74, 0), (2.26, .90, .19, .72, .80, .01), (2.00, .94, .18, .78, .86, .025), (1.36, .965, .18, .82, .90, .03),
          (0.85, .95, .18, .83, .93, .02), (0.20, .945, .18, .84, .95, .0), (-0.60, .96, .18, .86, .97, 0), (-1.36, .985, .18, .88, .99, 0),
          (-1.95, .965, .20, .90, 1.01, 0), (-2.30, .93, .24, .90, 1.02, 0), (-2.44, .89, .30, .86, .99, 0), (-2.49, .84, .36, .80, .94, 0)],
    cabin=[(0.80, .86, .935, .84, .94), (-0.05, .86, .955, .63, 1.37), (-0.55, .87, .965, .63, 1.385), (-1.10, .875, .98, .65, 1.30),
           (-1.70, .88, .995, .73, 1.12), (-2.18, .89, 1.012, .82, 1.03)],
    cabin_top=['g', 'b', 'b', 'g', 'g'], cabin_side=[1, 1, 1, 2, 0],
    wheels=dict(x=[1.36, -1.36], r=0.345, track=0.82, width=0.27, rim="split5", rim_color="#2A2B30", caliper="#1F5FD6", arch=0.41),
)

# Subaru WRX STI (2019, VA): World Rally Blue, gold BBS-style wheels, hood scoop, tall wing, quad tips
CARS["bl-sti"] = dict(
    paint="#1F4FA8", paint_metal=0.7, doors=4, head="angular", tail="slim", grille="wide", intake="big", exhaust="quad", rear_seats=True,
    seat="#1A1A1D", seat_accent="#B3202A", extras=["hoodscoop", "fendervent", "wing"], wing_h=0.30,
    body=[(2.25, .80, .27, .66, .74, 0), (2.19, .87, .23, .72, .80, .01), (1.95, .895, .22, .76, .85, .02), (1.33, .90, .22, .79, .88, .03),
          (0.80, .895, .22, .81, .90, .01), (-0.50, .895, .22, .83, .92, 0), (-1.33, .905, .22, .84, .94, 0), (-2.05, .89, .24, .85, .97, 0),
          (-2.25, .86, .29, .83, .95, 0), (-2.33, .81, .35, .78, .91, 0)],
    cabin=[(0.85, .80, .90, .78, .91), (0.18, .80, .91, .66, 1.45), (-0.85, .80, .925, .67, 1.47), (-1.40, .80, .94, .68, 1.40), (-1.90, .81, .965, .74, 1.0)],
    cabin_top=['g', 'b', 'b', 'g'], cabin_side=[1, 1, 2, 2],
    wheels=dict(x=[1.33, -1.32], r=0.335, track=0.80, width=0.25, rim="split5", rim_color="#C9A13B", caliper="#C8CBD0"),
)

# Nissan 370Z: Pearl White, short hatch coupe, gunmetal wheels, red calipers
CARS["bl-370z"] = dict(
    paint="#E9E7E1", paint_metal=0.5, doors=2, head="angular", tail="vertical", grille="wide", intake="big", exhaust="dual",
    seat="#1A1A1D", seat_accent="#B3202A", extras=["fendervent"],
    body=[(2.12, .80, .24, .62, .70, 0), (2.05, .89, .20, .69, .77, .01), (1.80, .92, .19, .74, .84, .03), (1.275, .935, .19, .78, .88, .04),
          (0.75, .915, .19, .78, .87, .01), (-0.30, .91, .19, .80, .89, 0), (-1.275, .95, .19, .83, .93, 0), (-1.80, .93, .21, .85, .95, 0),
          (-2.05, .89, .26, .84, .93, 0), (-2.13, .83, .33, .78, .89, 0)],
    cabin=[(0.70, .80, .87, .78, .88), (0.02, .80, .89, .63, 1.31), (-0.60, .80, .90, .63, 1.32), (-1.30, .82, .925, .68, 1.15), (-1.95, .84, .95, .78, .97)],
    cabin_top=['g', 'b', 'g', 'g'], cabin_side=[1, 1, 2, 0],
    wheels=dict(x=[1.275, -1.275], r=0.335, track=0.81, width=0.26, rim="split5", rim_color="#3A3C42", caliper="#C0262B"),
)

# McLaren 720S: Azores orange, mid-engine teardrop canopy, eye-socket headlights, flying buttresses, airbrake
CARS["bl-720s"] = dict(
    paint="#F06A1A", paint_metal=0.65, stripe="#16171B", side_stripe=False, doors=2, head="slim", tail="slim", grille="slot", intake="big",
    exhaust="center", seat="#1A1A1D", seat_accent="#F06A1A", extras=["eyesockets", "airbrake", "buttress", "diffuser", "splitter"],
    body=[(2.28, .80, .14, .34, .40, 0), (2.18, .92, .12, .44, .50, .02), (1.85, .97, .11, .60, .70, -.06), (1.335, 1.0, .11, .70, .80, -.12),
          (0.80, .95, .11, .62, .70, -.03), (-0.20, .94, .11, .66, .76, 0), (-1.335, 1.0, .11, .74, .86, 0), (-1.95, .98, .12, .74, .86, 0),
          (-2.18, .94, .15, .72, .84, 0), (-2.26, .87, .20, .68, .80, 0)],
    cabin=[(1.05, .72, .66, .70, .67), (0.30, .74, .72, .55, 1.19), (-0.40, .74, .74, .55, 1.20), (-1.05, .76, .79, .50, 1.02), (-1.55, .74, .82, .40, .88)],
    cabin_top=['g', 'b', 'b', 'g'], cabin_side=[1, 1, 2, 0],
    wheels=dict(x=[1.335, -1.335], r=0.345, track=0.86, width=0.29, rim="turbine", rim_color="#2A2B30", caliper="#F06A1A", arch=0.39),
)
