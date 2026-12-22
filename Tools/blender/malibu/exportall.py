"""python exportall.py <what,...>: writes the game models, the shared colour palette and the mansion's walk mask.
The palette order lives in palette.json so the parts can be exported one at a time (run 'palette' first)."""
import sys, json, struct
from manor import *; from houses import DESIGNS; from emit import *; import coast
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../Unity/PocketPetWorld/Assets/Resources"); OUTD = ROOT + "/Packs/Malibu"; os.makedirs(OUTD, exist_ok=True)
PJ = os.path.join(os.path.dirname(os.path.abspath(__file__)), "palette.json"); N = 32
MERGE = dict(Plain="Flat", Fabric="Flat", Metal="Shine", Gloss="Shine", Glow="GlowP", Lamp="LampP")
def merge(b, pal):
    q = OrderedDict()
    for m, fs in b.q.items():
        k, hx = m.split("#")
        if k in MERGE:
            i = pal.index(hx.upper()); uv = ((i % N + .5) / N, (i // N + .5) / N); q.setdefault(MERGE[k] + "#FFFFFF", []).extend((p, [uv] * len(p), s) for p, _, s in fs)
        else:                      # near-identical tints share one material: fewer draw calls, same look
            c = [int(hx[j:j + 2], 16) for j in (0, 2, 4)]
            for o in q:
                ok, oh = o.split("#")
                if ok == k and sum((c[j // 2] - int(oh[j:j + 2], 16)) ** 2 for j in (0, 2, 4)) < (34 if k in ("Wood", "WoodV", "Deck") else 22) ** 2: m = o; break
            q.setdefault(m, []).extend(fs)
    b.q = q; return b
def everything():
    for n, f in DESIGNS.items():
        for beach in (True, False): b = f(beach); yield f"{n}-{'beach' if beach else 'hill'}", [("Near", b), ("Far", far_builder(b))]
    b = B(21); house(b); driveway(b); r = B(22); rocks(r); d0, d1 = B(), B(); doors(d0, 0); doors(d1, 1); yield "manor", [("Near", b), ("Far", far(b)), ("DoorL", d0), ("DoorR", d1), ("Rocks", r)]
    for i in range(6): b = B(i); coast.bluff(b, -455 + 350 * i / 6, -455 + 350 * (i + 1) / 6); yield f"bluff{i}", [("Near", b)]
    b = B(4); coast.headland(b); yield "headland", [("Near", b)]
    for i in range(3): b = B(i); b.palm(0, 0, 0, 7.5 + i, i + 2, .5 + .3 * i); yield f"palm{i}", [("Near", b)]
def mask():
    """0.5 m cells over the point: ushort height in cm, byte flags (1 blocked, 2 front door, 4 tall wall for the camera)"""
    C = .5; X0, X1, Y0, Y1 = -48., 47., -114., 3.5; nx, ny = int((X1 - X0) / C), int((Y1 - Y0) / C); H = np.zeros((ny + 1, nx + 1)); F = np.zeros((ny, nx), np.uint8); ring_ = lambda x, y: math.hypot(x - R[0], y - R[1]) < 18.75 or math.hypot(x - 28, y + 88) < 11.7
    SAFE = inset(1.5)
    for j in range(ny + 1):
        for i in range(nx + 1): x, y = X0 + i * C, Y0 + j * C; H[j, i] = HP + .06 if ring_(x, y) else (max(0, terrain(x, y)) + .03 if inside(x, y) or y > -44 and False else 0)
    for j in range(ny):
        for i in range(nx):
            x, y = X0 + (i + .5) * C, Y0 + (j + .5) * C; g = terrain(x, y); ok = ring_(x, y) or inside(x, y, SAFE)
            if not ok: ok = y > -44 and min(math.hypot(x - q[0], y - q[1]) for q in OUT) > 5 and not inside(x, y) or inside(x, y) and g < .5 or y > 2
            if math.hypot(x - 28, y + 88) < 7.6 or not ok: F[j, i] |= 1
    b = B(21); house(b); driveway(b); r = B(22); rocks(r); d = B(); doors(d, 0); doors(d, 1)
    def stamp(b, bit, lo, hi, kinds=None):
        for m, fs in b.q.items():
            k = m.split("#")[0]
            if kinds and k not in kinds or m == SCRUB: continue
            for pts, _, _ in fs:
                p = np.array(pts, float)
                if p[:, 2].max() < 0: continue
                for t in range(1, len(p) - 1):
                    a, u, v = p[0], p[t] - p[0], p[t + 1] - p[0]; k1 = max(1, int(np.linalg.norm(u) / .2)); k2 = max(1, int(np.linalg.norm(v) / .2)); n = min(400, max(k1, k2)); s, w = np.meshgrid(np.linspace(0, 1, n + 1), np.linspace(0, 1, n + 1)); keep = s + w <= 1.0001; q = a + s[keep][:, None] * u + w[keep][:, None] * v
                    i = ((q[:, 0] - X0) / C).astype(int); j = ((q[:, 1] - Y0) / C).astype(int); on = (i >= 0) & (j >= 0) & (i < nx) & (j < ny); q, i, j = q[on], i[on], j[on]; h = q[:, 2] - H[j, i]; on = (h > lo) & (h < hi); F[j[on], i[on]] |= bit
    stamp(b, 1, .4, 1.6); stamp(r, 1, .6, 1.6); stamp(d, 2, .4, 1.6); stamp(b, 4, 1.5, 2.8, ("Stucco", "Concrete", "Stone", "WoodV", "Rock"))
    F[(F & 2) > 0] &= 0xFE
    from collections import deque
    seen = np.zeros((ny, nx), bool); st = (int((3 - Y0) / C), int((36 - X0) / C)); seen[st] = True; dq = deque([st])
    while dq:
        j, i = dq.popleft()
        for a, c in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            u, v = j + a, i + c
            if 0 <= u < ny and 0 <= v < nx and not seen[u, v] and not F[u, v] & 1: seen[u, v] = True; dq.append((u, v))
    for n, q in dict(gate=(36, -6), court=(4, -70), hall=(4, -83), living=(4, -90), terrace=(4, -108), pool=(28, -97.5), dining=(-9, -87), kitchen=pt(K, 24, 230), garage=pt(K, 25, 212), lounge=pt(K, 23.5, 300), bedroom=pt(K, 28, 318), west=(-27, -82), beach=(-47.5, 1)).items():
        c = (int((q[1] - Y0) / C), int((q[0] - X0) / C)); print("reach", n, bool(seen[c]), "flag", int(F[c]), "h", round(H[c], 2))
    with open(ROOT + "/PocketPet/manor-walk.bytes", "wb") as f: f.write(struct.pack("<ffffii", X0 - 150, Y0 - 650, C, 0, nx, ny)); f.write((H * 100).round().astype("<u2").tobytes()); f.write(F.tobytes())
    im = np.zeros((ny, nx, 3), np.uint8); im[..., 1] = np.clip(H[:-1, :-1] * 18, 0, 255); im[..., 0] = (F & 1) * 255; im[..., 2] = ((F & 2) > 0) * 255 + ((F & 4) > 0) * 120
    from PIL import Image; Image.fromarray(im[::-1]).resize((nx * 5, ny * 5), 0).save("/home/user/out/mask.png")
what = sys.argv[1].split(",")
if what == ["palette"]:
    s = []
    for _, parts in everything():
        for _, b in parts:
            for m in b.q:
                k, hx = m.split("#")
                if k in MERGE and hx.upper() not in s: s.append(hx.upper())
    assert len(s) <= N * N; json.dump(s, open(PJ, "w")); print("colours", len(s))
    from PIL import Image; im = np.zeros((N * 4, N * 4, 3), np.uint8)
    for i, h in enumerate(s): y, x = N - 1 - i // N, i % N; im[y * 4:y * 4 + 4, x * 4:x * 4 + 4] = [int(h[j:j + 2], 16) for j in (0, 2, 4)]
    Image.fromarray(im).save(ROOT + "/PocketPet/Tex/House/palette.png"); sys.exit()
if what == ["mask"]: mask(); sys.exit()
pal = json.load(open(PJ))
for name, parts in everything():
    if not any(name.startswith(w) for w in what): continue
    clear(); objs = []
    for p, b in parts:
        merge(b, pal); o = build(b, p); objs.append(o)
    export(objs, f"{OUTD}/{name}.fbx"); print(name, [(o.name, tris(o), len(o.data.materials)) for o in objs], [m.name for m in objs[0].data.materials] if len(parts) == 2 else "", os.path.getsize(f"{OUTD}/{name}.fbx") // 1024, "KB")
