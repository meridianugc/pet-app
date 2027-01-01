using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The sights of the desert: the airpark with its two Blackbirds and the plant behind it, the plane graveyard, the poppies, the dry
    /// lake with its measured mile, the Devil's Punchbowl, the solar farm, the inn with the big arrow, the aqueduct, the windmills.
    public partial class Town
    {
        void PlanDesertSights()
        {
            const float T = West.TownY; Rect P(string n) => West.DzPlace(n); Parcel At(string name, Rect r, float up, System.Func<Town, IEnumerator> make) => Put(name, r.xMin, r.yMin, r.xMax, r.yMax, up, T, make);
            At("Blackbird Airpark", P("Blackbird Airpark"), 700, t => t.AirparkSteps(P("Blackbird Airpark"))).First = 60;
            var plant = P("Plant 42"); for (int i = 0; i < 5; i++) { int n = i; float u = plant.height / 5; At("Plant hangar " + i, Rect.MinMaxRect(plant.xMin + 6, plant.yMin + i * u, plant.xMin + 150, plant.yMin + (i + 1) * u), 1500, t => t.PlantHangarSteps(plant, n)); At("Plant apron " + i, Rect.MinMaxRect(plant.xMin + 113, plant.yMin + i * u, plant.xMax - 113, plant.yMin + (i + 1) * u), 700, t => t.PlantLifeSteps(plant, n)); }
            for (int i = 0; i < 6; i++) { float u = plant.height / 6, a = plant.yMin + i * u; bool last = i == 5; At("Plant field " + i, Rect.MinMaxRect(plant.xMin + 150, a, plant.xMax, a + u), 900, t => t.PlantFieldSteps(plant, a, a + u, last)); }
            // Airliners at the end of their lives, in rows, some already without engines or a nose.
            var yard = P("Plane graveyard"); int m = 0; for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++) { if ((row * 9 + i) % 7 == 5) continue; float x = yard.xMin + 52 + row * 100, z = yard.yMin + 56 + i * 106; int n = m++; var p = Put("Old airliner " + n, x - 24, z - 24, x + 24, z + 24, 900, T, t => t.OldPlaneSteps(n), x, z); p.Yaw = West.Yaw + (row % 2 == 0 ? 90 : -90); }
            At("Graveyard fence", yard, 420, t => t.YardSteps(yard));
            var poppy = P("Poppy reserve"); for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) { float u = poppy.width / 6, v = poppy.height / 3; var r = new Rect(poppy.xMin + i * u, poppy.yMin + j * v, u, v); int n = i * 3 + j; At("Poppies " + n, r, 260, t => t.PoppySteps(poppy, r, n)); }
            var lake = P("Dry lake"); At("Measured mile", Rect.MinMaxRect(MileX0 - 30, MileZ - 40, MileX1 + 30, MileZ + 40), 900, t => t.MileSteps()); for (int i = 0; i < 9; i++) { var r = new Rect(lake.xMin + i * lake.width / 9, lake.yMin, lake.width / 9, lake.height); int n = i; At("Dry lake " + i, r, 200, t => t.LakeCrackSteps(lake, r, n)); }
            At("Devil's Punchbowl", P("Devil's Punchbowl"), 1500, t => t.PunchbowlSteps(P("Devil's Punchbowl"))); At("Solar farm", P("Solar farm"), 900, t => t.SolarSteps(P("Solar farm"))); At("Joshua Tree Inn", P("Joshua Tree Inn"), 520, t => t.InnSteps(P("Joshua Tree Inn")));
            foreach (var (z0, z1) in new[] { (West.DzZ0, 1255f), (1345, West.DzZ1) }) for (float z = z0; z < z1 - 1; z += 135) { float a = z, b = Mathf.Min(z + 135, z1); Put("Aqueduct", West.AqueductX - 16, a, West.AqueductX + 16, b, 620, T, t => t.AqueductSteps(a, b, a == 1345, b == 1255)); }
            // Windmills in the gap over Lancaster, on the hills to the west.
            for (int i = 0; i < 22; i++) { float x = -4180 - i * 92, z = 560 + i * 37 % 190; int n = i; Put("Windmill " + i, x - 4, z - 4, x + 4, z + 4, 3000, 0, t => t.WindmillSteps(x, z, n)); }
            Put("Water tower", -3800, 1828, -3784, 1844, 1400, T, t => t.WaterTowerSteps(V(-3806, 0, 1836)));
            foreach (var (r, s, top, under, back) in new[]
            {
                (West.Pass, 30f, "405 NORTH", "VAN NUYS  ·  PALMDALE", false), (West.Pass, 440, "VENTURA BLVD", "SHERMAN OAKS", false), (West.Pass, 470, "SUNSET BLVD", "BEL AIR  ·  WESTWOOD", true), (West.Cahuenga, 60, "NORTH HOLLYWOOD", "UNIVERSE STUDIOS", false), (West.Cahuenga, 480, "HOLLYWOOD", "HIGHLAND AVE", true), (West.SunlandRoad, 40, "SUNLAND  ·  TUJUNGA", "FOOTHILL BLVD", false), (West.VerdugoRoad, 40, "MONTROSE", "LA CRESCENTA", false),
                (West.Newhall, 30, "14 NORTH", "PALMDALE  ·  LANCASTER", false), (West.Newhall, 700, "PALMDALE", "ELEVATION 2,657", false), (West.Highway, 330, "AVENUE S", "PEARBLOSSOM", false), (West.Highway, 690, "PALMDALE BLVD", "DOWNTOWN PALMDALE", false), (West.Highway, 1330, "AVENUE P", "BLACKBIRD AIRPARK  ·  PLANT 42", false), (West.Highway, 2280, "AVENUE K", "LANCASTER", false),
                (West.Highway, 2500, "AVENUE J", "THE BLVD  ·  DRY LAKE", false), (West.Highway, 2320, "14 SOUTH", "PALMDALE  ·  LOS ANGELES", true), (West.Newhall, 600, "405", "VAN NUYS  ·  LOS ANGELES", true),
            })
            {
                var road = r; float at = s; var p = r.At(at, out _); string a = top, b = under; bool turned = back; Put("Desert sign", p.x - 14, p.z - 14, p.x + 14, p.z + 14, 460, p.y, t => t.RoadBoardSteps(road, at, a, b, turned)).Hi = 1e5f;
            }
        }

        // ---------- Always there: the lake bed and the flowers, seen from everywhere ----------

        IEnumerator DesertFar(Transform holder)
        {
            // Both lie flat on the sand with a ragged edge.
            foreach (var (name, mat, y) in new[] { ("Dry lake", LakeBed, -0.045f), ("Poppy reserve", PoppyGround, -0.045f) })
            {
                var r = West.DzPlace(name); var k = new Kit(); const int N = 72; Vector3 P(int i) { float a = i * Mathf.PI * 2 / N, c = Mathf.Cos(a), s = Mathf.Sin(a), q = 1 / Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 5) + Mathf.Pow(Mathf.Abs(s), 5), 0.2f), w = 0.93f + 0.07f * Mathf.Sin(a * 9 + 1) * Mathf.Sin(a * 4); return V(r.center.x + c * q * w * r.width / 2, y, r.center.y + s * q * w * r.height / 2); }
                var m = V(r.center.x, y, r.center.y); Vector2 U(Vector3 p) => new Vector2(p.x, p.z) / 2; for (int i = 0; i < N; i++) { Vector3 a = P(i % N), b = P((i + 1) % N); k.Tri(mat, m, b, a, U(m), U(b), U(a)); } var steps = k.BuildSteps(holder, name, false, true); while (steps.MoveNext()) yield return null; k.Built.transform.localPosition = V(0, West.TownY, 0);
            }
        }
        static readonly Material LakeBed = Surf.Get("concrete", "#E9DCC0", 0.35f, true);

        // ---------- Black jets ----------

        /// A skin over rings of points, each ring a cross-section; seen from both sides.
        static void Hull(Kit k, Material m, List<Vector3[]> rings) { for (int i = 0; i + 1 < rings.Count; i++) { var a = rings[i]; var b = rings[i + 1]; for (int j = 0; j < a.Length; j++) { int e = (j + 1) % a.Length; Sheet(k, m, a[j], a[e], b[e], b[j]); } } }

        /// The Blackbird, real size: 32.7 m long, 16.9 m wide, a flat body with sharp edges, two spiked engines in the wing, twin fins that lean in. Nose to +z.
        static void Blackbird(Kit k, Vector3 at, float yaw, bool single)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var skin = Pt("#1D1F24", 0.42f); var edge = Pt("#2A2C31", 0.3f); var glass = Pt("#0C1016", 0.92f); var steel = Pt("#8D9298", 0.7f); var tire = Pt("#3E3F42", 0.2f); var red = Pt("#B3261E", 0.4f); const float Y = 2.25f;
            // The body: a rounded back, a flat belly, and the chine running out to a blade on each side.
            var body = new List<Vector3[]>(); foreach (var (z, w, h, c) in new[] { (16.3f, 0.03f, 0.03f, 0.06f), (14.6f, 0.34f, 0.3f, 0.62f), (12.4f, 0.55f, 0.55f, 1.15f), (10, 0.74f, 0.82f, 1.55f), (6.5f, 0.8f, 0.86f, 1.75f), (2, 0.82f, 0.84f, 1.8f), (-3, 0.82f, 0.82f, 1.5f), (-8, 0.76f, 0.74f, 1.1f), (-12.5f, 0.5f, 0.48f, 0.6f), (-16.2f, 0.06f, 0.08f, 0.1f) })
                body.Add(new[] { P(c, Y, z), P(w * 0.9f, Y + h * 0.55f, z), P(w * 0.45f, Y + h, z), P(-w * 0.45f, Y + h, z), P(-w * 0.9f, Y + h * 0.55f, z), P(-c, Y, z), P(-w * 0.7f, Y - h * 0.55f, z), P(w * 0.7f, Y - h * 0.55f, z) }); Hull(k, skin, body);
            // The cockpit's windows, one or two seats.
            foreach (float z in single ? new[] { 11.2f } : new[] { 11.2f, 9.3f }) foreach (int e in new[] { -1, 1 }) { Sheet(k, glass, P(e * 0.08f, Y + 0.95f, z + 0.75f), P(e * 0.08f, Y + 1.12f, z - 0.35f), P(e * 0.52f, Y + 0.7f, z - 0.35f), P(e * 0.46f, Y + 0.56f, z + 0.6f)); Sheet(k, skin, P(0, Y + 0.93f, z + 0.85f), P(0, Y + 1.16f, z - 0.4f), P(e * 0.08f, Y + 1.12f, z - 0.35f), P(e * 0.08f, Y + 0.95f, z + 0.75f)); }
            foreach (int e in new[] { -1, 1 })
            {
                // The delta wing, thin, round both sides of the engine.
                Vector3 A(float x, float z, float y) => P(e * x, Y + y, z); foreach (float s in new[] { 1f, -1 }) { float t = 0.11f * s; Sheet(k, skin, A(1.3f, 0.5f, 0), A(8.45f, -8.2f, 0), A(8.2f, -10.4f, 0), A(1, -6, t * 2)); Sheet(k, skin, A(1, -6, t * 2), A(8.2f, -10.4f, 0), A(6.5f, -11.6f, 0), A(0.7f, -12.2f, 0)); } Sheet(k, edge, A(1.6f, 1.2f, 0.015f), A(8.5f, -8.2f, 0.015f), A(8.45f, -8.7f, 0.02f), A(1.6f, 0.4f, 0.08f));
                // The engine with its spike.
                var pod = new List<Vector3[]>(); foreach (var (z, r0) in new[] { (1.2f, 0.74f), (-0.4f, 0.86f), (-4, 0.92f), (-8.5f, 0.86f), (-11.2f, 0.72f), (-11.9f, 0.6f) }) { var ring = new Vector3[14]; for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; ring[i] = P(e * 4.9f + Mathf.Cos(a) * r0, Y + Mathf.Sin(a) * r0, z); } pod.Add(ring); } Hull(k, skin, pod);
                Vector3 hub = P(e * 4.9f, Y, 0.9f), tip = P(e * 4.9f, Y, 3.1f); k.Tube(edge, hub, tip, 0.55f, 14, false, 0.02f); k.Tube(edge, P(e * 4.9f, Y, 0.6f), hub, 0.72f, 14, true); k.Tube(Pt("#5B4A3E", 0.5f), P(e * 4.9f, Y, -11.8f), P(e * 4.9f, Y, -11.2f), 0.58f, 14, true);
                // A fin on it, leaning in.
                Vector3 F(float x, float y, float z) => P(e * (4.9f - x), Y + 0.8f + y, z); foreach (float o in new[] { 0.06f, -0.06f }) Sheet(k, skin, F(o, 0, -7), F(0.62f + o * 0.4f, 2.5f, -9.3f), F(0.62f + o * 0.4f, 2.5f, -11.4f), F(o, 0, -11.9f)); Sheet(k, red, F(-0.075f, 0.5f, -8.2f), F(0.05f, 1.02f, -8.7f), F(0.05f, 1.02f, -11.2f), F(-0.075f, 0.5f, -11.4f));
                // Three wheels side by side under each wing.
                k.Tube(steel, P(e * 2.5f, 0.42f, -4.2f), P(e * 2.6f, Y, -4.2f), 0.1f, 9); for (int i = -1; i <= 1; i++) k.Tube(tire, P(e * 2.5f + i * 0.36f - 0.13f, 0.4f, -4.2f), P(e * 2.5f + i * 0.36f + 0.13f, 0.4f, -4.2f), 0.4f, 16);
            }
            k.Tube(steel, P(0, 0.35f, 7.6f), P(0, Y, 7.4f), 0.08f, 9); foreach (int e in new[] { -1, 1 }) k.Tube(tire, P(e * 0.19f - 0.09f, 0.32f, 7.6f), P(e * 0.19f + 0.09f, 0.32f, 7.6f), 0.32f, 14); foreach (int e in new[] { -1, 1 }) Sheet(k, Pt("#D8D9DB", 0.3f), P(e * 1.03f, Y + 0.48f, 3), P(e * 1.03f, Y + 0.48f, 1.2f), P(e * 0.8f, Y + 0.72f, 1.2f), P(e * 0.8f, Y + 0.72f, 3));
        }

        /// Two of them on the grassless lawn by Avenue P, with a path round them, benches, and the drone that rode on their backs.
        IEnumerator AirparkSteps(Rect r)
        {
            var k = new Kit { Chart = true }; k.Ground(Sf("gravel", "#C2AE8C"), r, 0.004f); var path = Sf("concrete", "#D3CABB"); foreach (var q in new[] { Rect.MinMaxRect(r.xMax - 9, r.yMin, r.xMax - 5, r.yMax), Rect.MinMaxRect(r.xMin + 6, r.yMin + 68, r.xMax - 9, r.yMin + 72), Rect.MinMaxRect(r.xMax - 5, r.yMin + 66, r.xMax + 2.4f, r.yMin + 74) }) k.Ground(path, q, 0.02f);
            var a = V(r.center.x - 4, 0, r.yMin + 36); var b = V(r.center.x - 4, 0, r.yMax - 48); foreach (var c in new[] { a, b }) k.Ground(Sf("asphalt", "#6B6C6E"), new Rect(c.x - 20, c.z - 12, 40, 24), 0.016f); yield return null; Blackbird(k, a, 90, false); yield return null; Blackbird(k, b, 90, true); yield return null;
            foreach (var c in new[] { a, b }) { foreach (int e in new[] { -1, 1 }) { Solids.Add(new Rect(c.x - 5.4f, c.z + e * 2.5f - 0.7f, 2.2f, 1.4f)); } foreach (float x in new[] { -21f, 21 }) for (float z = -12; z <= 12; z += 3) { k.Tube(Pt("#C9CDD0", 0.6f), c + V(x, 0, z), c + V(x, 0.8f, z), 0.03f, 7); } }
            foreach (var c in new[] { a, b }) foreach (float x in new[] { -21f, 21 }) k.Tube(Pt("#B8B0A0", 0.2f), c + V(x, 0.74f, -12), c + V(x, 0.74f, 12), 0.022f, 6);
            Sign(V(r.xMax - 2.5f, 1.7f, r.yMin + 58), 90, "BLACKBIRD AIRPARK", "#1D1F24", 7.5f, 1.1f, root); k.Block(Sf("stone", "#B79F80") ?? path, V(r.xMax - 2.9f, 0, r.yMin + 58), V(0.6f, 1.05f, 8)); Solids.Add(new Rect(r.xMax - 3.3f, r.yMin + 54, 0.8f, 8));
            var fronts = OpenFronts(r); fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 5; i++) { Bench(p, r.xMax - 10.2f, r.yMin + 16 + i * 32, 270); Agave(p, r.xMax - 3, r.yMin + 10 + i * 34, 1, i); } }); for (int i = 0; i < 5; i++) JoshuaTree(k, V(r.xMin + 5 + i % 2 * 4, 0, r.yMin + 12 + i * 33), 3.4f + i % 3, i * 7 + 2);
            var close = CloseFrontsSteps(fronts, k, null, "Airpark"); while (close.MoveNext()) yield return null;
        }

        /// One of the plant's hangars, with doors as high as a house, one of them open a crack on something black.
        IEnumerator PlantHangarSteps(Rect plant, int n)
        {
            var k = new Kit { Chart = true }; float u = plant.height / 5, z = plant.yMin + (n + 0.5f) * u, w = u - 54, d = 88, x = plant.xMin + 24, h = 21 + n % 3 * 4; var tin = Sf("corrugated", n % 2 == 0 ? "#D9D6CC" : "#C6CCD0"); var door = Sf("corrugated", "#9FB0BC", 0.7f); var dark = Pt("#15171B", 0.2f); var trim = Pt("#2F5F8A", 0.4f);
            foreach (int e in new[] { -1, 1 }) k.Block(tin, V(x + d / 2, 0, z + e * (w / 2 - 0.3f)), V(d, h, 0.6f)); k.Block(tin, V(x + 0.3f, 0, z), V(0.6f, h, w)); const int N = 12; Vector3 R(float x0, int i) { float t = -1 + i * 2f / N; return V(x0, h + 6.5f * (1 - t * t), z + t * w / 2); } for (int i = 0; i < N; i++) { Sheet(k, tin, R(x, i), R(x + d, i), R(x + d, i + 1), R(x, i + 1)); foreach (float q in new[] { x, x + d }) k.Quad(tin, V(q, h, z + (-1 + i * 2f / N) * w / 2), R(q, i), R(q, i + 1), V(q, h, z + (-1 + (i + 1) * 2f / N) * w / 2), Vector2.zero, Vector2.up * 3, new Vector2(4, 3), Vector2.right * 4); foreach (float q in new[] { x + d }) k.Quad(tin, V(q, h, z + (-1 + (i + 1) * 2f / N) * w / 2), R(q, i + 1), R(q, i), V(q, h, z + (-1 + i * 2f / N) * w / 2), Vector2.zero, Vector2.up * 3, new Vector2(4, 3), Vector2.right * 4); } yield return null;
            int leaves = 6; float leaf = w / leaves; for (int i = 0; i < leaves; i++) { float off = n == 2 && i == 3 ? 0.62f * leaf : 0; k.Block(door, V(x + d + (i % 2) * 0.35f, 0, z - w / 2 + (i + 0.5f) * leaf + off), V(0.3f, h - 0.6f, leaf - 0.15f)); } k.Block(trim, V(x + d + 0.5f, h - 0.7f, z), V(0.9f, 1.3f, w)); if (n == 2) { k.Ground(dark, Rect.MinMaxRect(x + 2, z - w / 2, x + d, z + w / 2), 0.02f); Blackbird(k, V(x + 62, 0, z + leaf * 0.35f), 90, true); }
            for (int i = 0; i < 9; i++) k.Box(Pt("#B8D0DC", 0.8f), V(x + 8 + i * 9, h * 0.72f, z - w / 2 - 0.05f), V(5, 1.6f, 0.1f), 0, 0.5f, true, true); Solids.Add(Rect.MinMaxRect(x, z - w / 2, x + d + 0.8f, z + w / 2)); Sign(V(x + d + 1.1f, h - 0.05f, z), 90, new[] { "SITE 1", "SITE 3", "SITE 10", "SITE 7", "SITE 9" }[n], "#2F5F8A", 9, 1.6f, root); k.Ground(Sf("concrete", "#C4BDB0"), Rect.MinMaxRect(x + d, z - u / 2, plant.xMin + 150, z + u / 2), 0.012f);
            var steps = k.BuildSteps(root, "Plant hangar", true, true); while (steps.MoveNext()) yield return null;
        }

        /// The apron, the long runway, and the fence with its warnings.
        IEnumerator PlantFieldSteps(Rect plant, float a, float b, bool last)
        {
            var k = new Kit { Chart = true }; float rx = plant.xMax - 62; var white = Pt("#F1EFE8", 0.2f); k.Ground(Sf("asphalt", "#5E5F63"), Rect.MinMaxRect(rx - 24, a, rx + 24, b), 0.02f); k.Ground(Sf("concrete", "#C4BDB0"), Rect.MinMaxRect(plant.xMin + 150, a, rx - 50, b), 0.012f); for (float z = Mathf.Ceil(a / 60) * 60; z < b - 30; z += 60) k.Ground(white, new Rect(rx - 0.5f, z, 1, 30), 0.03f); foreach (int e in new[] { -1, 1 }) k.Ground(white, Rect.MinMaxRect(rx + e * 22 - 0.45f, a, rx + e * 22 + 0.45f, b), 0.03f);
            if (a <= plant.yMin + 1 || last) for (int i = -4; i <= 4; i++) if (i != 0) k.Ground(white, new Rect(rx + i * 4.6f - 1.2f, last ? b - 42 : a + 12, 2.4f, 30), 0.03f); for (float z = a + 20; z < b; z += 40) foreach (int e in new[] { -1, 1 }) k.Dome(Shapes.Glow(Shapes.Hex("#FFE9B8")), V(rx + e * 23.4f, 0, z), 0.16f, 0.26f, 8, 2); yield return null;
            ChainFence(k, V(plant.xMax, 0, a), V(plant.xMax, 0, b)); if (a <= plant.yMin + 1) ChainFence(k, V(plant.xMin, 0, a), V(plant.xMax, 0, a)); if (last) ChainFence(k, V(plant.xMin, 0, b), V(plant.xMax, 0, b)); ChainFence(k, V(plant.xMin, 0, a), V(plant.xMin, 0, b)); yield return null;
            for (float z = a + 40; z < b; z += 90) foreach (int f in new[] { 1, -1 }) Sign(V(plant.xMax + f * 0.09f, 1.5f, z), f > 0 ? 90 : 270, "RESTRICTED AREA  KEEP OUT", "#B3261E", 2.4f, 0.55f, root); var steps = k.BuildSteps(root, "Plant field", false, true); while (steps.MoveNext()) yield return null;
        }

        /// Chain link on steel posts, with barbed wire on arms: what you see is what stops you.
        void ChainFence(Kit k, Vector3 a, Vector3 b, float high = 2.4f, bool barbed = true)
        {
            var steel = Pt("#A9B0B4", 0.6f); var d = b - a; float len = d.magnitude; d /= len; int n = Mathf.Max(1, Mathf.RoundToInt(len / 3)); var up = Vector3.up; var mesh = WireMesh; for (int i = 0; i <= n; i++) { var p = a + d * (len * i / n); k.Tube(steel, p, p + up * high, 0.035f, 6); if (barbed) k.Tube(steel, p + up * high, p + up * (high + 0.35f) + V(d.z, 0, -d.x) * 0.3f, 0.022f, 5); }
            k.Tube(steel, a + up * high, b + up * high, 0.025f, 5, false); k.Tube(steel, a + up * 0.1f, b + up * 0.1f, 0.018f, 5, false); if (barbed) for (int i = 1; i <= 3; i++) { var o = up * (high + 0.35f * i / 3) + V(d.z, 0, -d.x) * 0.1f * i; k.Tube(steel, a + o, b + o, 0.012f, 3, false); }
            foreach (int f in new[] { 0, 1 }) { Vector3 p = f == 0 ? a : b, q = f == 0 ? b : a; float u0 = f == 0 ? 0 : len; k.Quad(mesh, p, q, q + up * high, p + up * high, new Vector2(u0, 0) * 1.6f, new Vector2(len - u0, 0) * 1.6f, new Vector2(len - u0, high) * 1.6f, new Vector2(u0, high) * 1.6f); }
            Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.15f, Mathf.Min(a.z, b.z) - 0.15f, Mathf.Max(a.x, b.x) + 0.15f, Mathf.Max(a.z, b.z) + 0.15f));
        }

        // ---------- The plane graveyard ----------

        static readonly Jet.Livery[] OldPaint = { new Jet.Livery { Name = "PACIFIC WEST", Body = "#E9E4D8", Belly = "#CFC8B8", Tail = "#D9772E", Stripe = "#D9772E", Engine = "#D8D2C4", Text = "#7A3E1C" }, new Jet.Livery { Name = "TRANSCONTINENTAL", Body = "#EDEAE2", Belly = "#C9C5BB", Tail = "#A83A34", Stripe = "#A83A34", Engine = "#DAD6CC", Text = "#7C2A26" }, new Jet.Livery { Name = "SIERRA", Body = "#DCE2E0", Belly = "#BFC4C0", Tail = "#3E7A6B", Stripe = "#E0B23C", Engine = "#CFD4D2", Text = "#2C5A4E" }, new Jet.Livery { Name = "", Body = "#D9D3C6", Belly = "#BDB6A8", Tail = "#D9D3C6", Stripe = "#C9C2B4", Engine = "#C9C2B4", Text = "#8A8478" } };
        IEnumerator OldPlaneSteps(int n)
        {
            var plane = Airframe.ParkedSteps(root, "Old airliner", AirSpec.Medium, OldPaint[n % 4]); while (plane.MoveNext()) yield return null; var s = AirSpec.Medium; Solids.Add(Rect.MinMaxRect(-s.Half + 0.35f, s.NoseD - s.Length + 9, s.Half - 0.35f, s.NoseD - 1.5f)); foreach (int e in new[] { -1, 1 }) Solids.Add(new Rect(e * s.EngineX - 1.05f, s.Z(s.WingD + s.EngineX * 0.5f) - 1, 2.1f, 4.4f));
            // White sheets taped over the windscreen, a heap of parts by the wing.
            var k = new Kit { Chart = true }; var foil = Pt("#C9CDD0", 0.75f); var rust = Pt("#8A5A3C", 0.2f); for (int i = 0; i < 4; i++) { float a = (n * 40 + i * 90) * Mathf.Deg2Rad; var p = V(9 + Mathf.Cos(a) * 2.2f, 0, -9 + Mathf.Sin(a) * 2.2f); if (i % 2 == 0) k.Tube(foil, p + Vector3.up * 0.5f, p + V(1.1f, 0.5f, 0.6f), 0.5f, 14, true); else k.Block(rust, p, V(1.3f, 0.7f, 0.9f), n * 31 + i * 50); }
            foreach (int e in new[] { -1, 1 }) k.Block(Sf("timber", "#9A7B54"), V(e * s.GearX, 0, 1.2f), V(0.9f, 0.32f, 0.35f)); var steps = k.BuildSteps(root, "Parts", true, true); while (steps.MoveNext()) yield return null;
        }

        IEnumerator YardSteps(Rect r)
        {
            // Open towards the road: a gap in the fence where the trucks go in.
            var k = new Kit { Chart = true }; float g = r.yMin + 120; ChainFence(k, V(r.xMax, 0, r.yMin), V(r.xMax, 0, g - 9), 2, false); ChainFence(k, V(r.xMax, 0, g + 9), V(r.xMax, 0, r.yMax), 2, false); ChainFence(k, V(r.xMin, 0, r.yMin), V(r.xMin, 0, r.yMax), 2, false); yield return null; ChainFence(k, V(r.xMin, 0, r.yMin), V(r.xMax, 0, r.yMin), 2, false); ChainFence(k, V(r.xMin, 0, r.yMax), V(r.xMax, 0, r.yMax), 2, false);
            k.Ground(Sf("dirt", "#B99C72"), Rect.MinMaxRect(r.xMax - 40, g - 6, -5610 - 8, g + 6), 0.01f); Sign(V(r.xMax + 0.1f, 1.5f, g + 14), 90, "ANTELOPE AIRCRAFT SALVAGE", "#7A3E1C", 5, 0.8f, root); var steps = k.BuildSteps(root, "Yard fence", false, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- Flowers, the lake bed, rocks ----------

        /// Knee-high poppies in thousands, thick in drifts, with a dirt trail through them.
        IEnumerator PoppySteps(Rect all, Rect r, int n)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random(n * 91 + 5); float R() => (float)rng.NextDouble(); var bloom = new[] { Pt("#F07A1C", 0.15f), Pt("#F59A2A", 0.15f), Pt("#E8641A", 0.15f) }; var green = Pt("#6F8A4A", 0.08f); float Trail(float x) => all.center.y + Mathf.Sin(x * 0.021f) * 70;
            for (float x = r.xMin; x < r.xMax - 0.1f; x += 4) { float e = Mathf.Min(x + 4, r.xMax), a = Trail(x), b = Trail(e); if ((a + b) / 2 < r.yMin || (a + b) / 2 >= r.yMax) continue; k.Quad(WestShoulder, V(x, -0.02f, a - 1.3f), V(x, -0.02f, a + 1.3f), V(e, -0.02f, b + 1.3f), V(e, -0.02f, b - 1.3f), new Vector2(x, a) / 2, new Vector2(x, a + 2.6f) / 2, new Vector2(e, b + 2.6f) / 2, new Vector2(e, b) / 2); }
            for (int i = 0; i < 1500; i++)
            {
                float x = r.xMin + R() * r.width, z = r.yMin + R() * r.height, dx = (x - all.center.x) / all.width * 2, dz = (z - all.center.y) / all.height * 2; if (dx * dx * dx * dx + dz * dz * dz * dz > 0.7f || Mathf.Abs(z - Trail(x)) < 2 || Mathf.PerlinNoise(x * 0.05f + 7, z * 0.05f + 3) < 0.3f) continue; float h = 0.26f + R() * 0.2f, w = 0.13f + R() * 0.07f, t = R() * 3.14f; var c = V(x, h, z); var o = V(Mathf.Cos(t), 0, Mathf.Sin(t)) * w; var q = V(-o.z, 0, o.x); var m = bloom[i % 3];
                // A cup of four petals: seen from above and from the side.
                k.Quad(m, c - o + Vector3.up * 0.07f, c + q + Vector3.up * 0.07f, c + o + Vector3.up * 0.07f, c - q + Vector3.up * 0.07f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tri(m, c - o + Vector3.up * 0.07f, c - Vector3.up * 0.05f, c + o + Vector3.up * 0.07f, Vector2.zero, Vector2.right, Vector2.one); k.Tri(m, c + o + Vector3.up * 0.07f, c - Vector3.up * 0.05f, c - o + Vector3.up * 0.07f, Vector2.zero, Vector2.right, Vector2.one);
                if (i % 2 == 0) { k.Tri(green, V(x, -0.06f, z) - o * 1.6f, c - Vector3.up * 0.1f, V(x, -0.06f, z) + o * 1.6f, Vector2.zero, Vector2.up, Vector2.right); k.Tri(green, V(x, -0.06f, z) + o * 1.6f, c - Vector3.up * 0.1f, V(x, -0.06f, z) - o * 1.6f, Vector2.zero, Vector2.up, Vector2.right); } if (i % 120 == 119) yield return null;
            }
            if (n == 4) Sign(V(all.center.x, 1.4f, all.yMax - 3), 0, "POPPY RESERVE  STAY ON THE TRAIL", "#6B4A2E", 4.6f, 0.7f, root); var steps = k.BuildSteps(root, "Poppies", false, true); while (steps.MoveNext()) yield return null;
        }

        /// Cracks in the dried mud, near you.
        IEnumerator LakeCrackSteps(Rect all, Rect r, int n)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random(n * 7 + 1); float R() => (float)rng.NextDouble(); var crack = Pt("#A8926C", 0.05f); for (int i = 0; i < 620; i++) { float x = r.xMin + R() * r.width, z = r.yMin + R() * r.height, dx = (x - all.center.x) / all.width * 2, dz = (z - all.center.y) / all.height * 2; if (Mathf.Pow(dx, 4) + Mathf.Pow(dz, 4) > 0.6f || Mathf.Abs(z - MileZ) < 16) continue; float a = R() * 6.28f; var p = V(x, -0.03f, z); for (int j = 0; j < 3; j++) { a += R() * 1.6f - 0.8f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-d.z, 0, d.x) * (0.05f + 0.03f * R()); var q = p + d * (1.4f + R() * 2.2f); k.Quad(crack, p - s, p + s, q + s * 0.5f, q - s * 0.5f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(crack, q - s * 0.5f, q + s * 0.5f, p + s, p - s, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); p = q; } if (i % 90 == 89) yield return null; }
            var steps = k.BuildSteps(root, "Cracks", false, true); while (steps.MoveNext()) yield return null;
        }

        /// The measured mile on the lake bed, straight as a ruler: two black lines, gates at both ends, boards that count down. LifeDesert.cs times you.
        public const float MileX0 = -6040, MileX1 = -4560, MileZ = 3700;
        IEnumerator MileSteps()
        {
            var k = new Kit { Chart = true }; var line = Pt("#2E2B28", 0.1f); foreach (int e in new[] { -1, 1 }) k.Ground(line, Rect.MinMaxRect(MileX0, MileZ + e * 9 - 0.12f, MileX1, MileZ + e * 9 + 0.12f), -0.02f); var red = Pt("#C8372D", 0.4f); var white = Pt("#F4F1E8", 0.3f); var steel = Pt("#A9B0B4", 0.6f); int n = 0;
            for (float x = MileX0; x <= MileX1 + 1; x += 37, n++) foreach (int e in new[] { -1, 1 }) { var c = V(x, -0.05f, MileZ + e * 11); k.Cyl(n % 4 == 0 ? red : white, c, 0.24f, 0.62f, 12, true, 0.5f, 0.05f); } yield return null;
            foreach (float x in new[] { MileX0, MileX1 }) { foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 7; j++) k.Block(j % 2 == 0 ? red : white, V(x, j * 0.95f, MileZ + e * 13), V(0.5f, 0.95f, 0.5f)); k.Box(line, V(x, 7.4f, MileZ), V(0.4f, 1.5f, 27), 0, 0.5f, true, true); foreach (int f in new[] { 1, -1 }) Sign(V(x + f * 0.24f, 7.4f, MileZ), f > 0 ? 90 : 270, x == MileX0 ? "DRY LAKE  MEASURED MILE" : "START  ·  DRY LAKE SPEEDWAY", "#2E2B28", 16, 1.2f, root); for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) { var a = V(x, 0, MileZ + e * (17 + i * 6)); k.Tube(steel, a - Vector3.up * 0.05f, a + Vector3.up * 5, 0.05f, 7); Sheet(k, i % 2 == 0 ? red : Pt("#F2B92E", 0.3f), a + Vector3.up * 5, a + Vector3.up * 4.1f, a + V(1.6f, 4.2f, 0.4f), a + V(1.6f, 4.9f, 0.4f)); } }
            var steps = k.BuildSteps(root, "Measured mile", true, true); while (steps.MoveNext()) yield return null;
        }

        /// Slabs of pink sandstone standing on edge, tilted all one way, round a hollow you can walk into.
        IEnumerator PunchbowlSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random(77); float R() => (float)rng.NextDouble(); var rock = new[] { CragMat("C99A78"), CragMat("D3A987"), CragMat("BE8C6C") }; var c = V(r.center.x, 0, r.center.y); int slabs = 0;
            for (int i = 0; i < 90; i++)
            {
                float a = R() * 6.28f, q = 0.42f + R() * 0.56f, x = c.x + Mathf.Cos(a) * q * r.width / 2, z = c.z + Mathf.Sin(a) * q * r.height / 2; if (z < r.yMin + 90 && Mathf.Abs(x - c.x) < 22 || z < c.z + 6 && Mathf.Abs(x - c.x) < 9) continue; float w = 9 + R() * 22, h = (7 + R() * 19) * (0.5f + q * 0.7f), t = 2.2f + R() * 3; if (x < r.xMin + 8 || x > r.xMax - 8 || z - w / 2 < r.yMin + 4 || z + w / 2 > r.yMax - 4) continue;
                // A slab: ragged along its top, leaning towards the north.
                const int N = 7; float lean = h * 0.42f; var top = new float[N + 1]; for (int j = 0; j <= N; j++) top[j] = h * (0.55f + 0.45f * Mathf.Sin(j * Mathf.PI / N)) * (0.8f + 0.35f * R()); var m = rock[i % 3]; Vector3 P(int j, float up, float side) => V(x - t / 2 + side * t - up / h * lean, up - 0.4f, z - w / 2 + w * j / N);
                for (int j = 0; j < N; j++) { float g = top[j], e = top[j + 1]; foreach (float s in new[] { 0f, 1 }) { Sheet(k, m, P(j, 0, s), P(j + 1, 0, s), P(j + 1, e * 0.55f, s), P(j, g * 0.55f, s)); Sheet(k, m, P(j, g * 0.55f, s), P(j + 1, e * 0.55f, s), P(j + 1, e, 0.5f + (s - 0.5f) * 0.5f), P(j, g, 0.5f + (s - 0.5f) * 0.5f)); } Sheet(k, m, P(j, g, 0.25f), P(j + 1, e, 0.25f), P(j + 1, e, 0.75f), P(j, g, 0.75f)); } foreach (int j in new[] { 0, N }) { Sheet(k, m, P(j, 0, 0), P(j, 0, 1), P(j, top[j] * 0.55f, 1), P(j, top[j] * 0.55f, 0)); Sheet(k, m, P(j, top[j] * 0.55f, 0), P(j, top[j] * 0.55f, 1), P(j, top[j], 0.75f), P(j, top[j], 0.25f)); }
                Solids.Add(Rect.MinMaxRect(x - t / 2 - 0.9f, z - w / 2, x + t / 2, z + w / 2)); if (++slabs % 5 == 0) yield return null;
            }
            for (int i = 0; i < 70; i++) { float x = r.xMin + 6 + R() * (r.width - 12), z = r.yMin + 6 + R() * (r.height - 12), s = 0.4f + R() * R() * 2.6f; if (Mathf.Abs(x - c.x) < 6 && z < c.z) continue; Boulder(k, V(x, -0.2f, z), s, s * 0.85f, i * 13, i % 2 == 0 ? "#C99A78" : "#D3A987"); if (s > 0.8f) Solids.Add(new Rect(x - s * 0.75f, z - s * 0.75f, s * 1.5f, s * 1.5f)); if (i % 12 == 11) yield return null; }
            k.Ground(Sf("dirt", "#C4A57C"), Rect.MinMaxRect(c.x - 1.6f, r.yMin - 92, c.x + 1.6f, c.z), 0.0f); k.Disc(Sf("dirt", "#C4A57C"), V(c.x, 0.002f, c.z), 26, 30); for (int i = 0; i < 9; i++) { float a = i * 0.7f; DesertBush(k, V(c.x + Mathf.Cos(a) * 30, -0.04f, c.z + Mathf.Sin(a) * 34), 1, i * 3); } Sign(V(c.x + 4, 1.5f, r.yMin + 1), 180, "DEVIL'S PUNCHBOWL", "#6B4A2E", 4.4f, 0.8f, root); foreach (float x in new[] { 2.2f, 5.8f }) k.Tube(Sf("timber", "#6B4A2E"), V(c.x + x, 0, r.yMin + 1.1f), V(c.x + x, 2, r.yMin + 1.1f), 0.07f, 7);
            var steps = k.BuildSteps(root, "Punchbowl", true, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- The rest ----------

        IEnumerator SolarSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var glass = Pt("#1B2C4A", 0.88f); var line = Pt("#93A4B8", 0.5f); var steel = Pt("#A9B0B4", 0.6f); int n = 0; for (float x = r.xMin + 12; x < r.xMax - 8; x += 8.5f, n++) { if (Pace.Long) yield return null; for (float z = r.yMin + 10; z < r.yMax - 40; z += 46) { if (Pace.Long) yield return null; float e = z + 42; Vector3 a = V(x + 1.5f, 0.7f, z), b = V(x + 1.5f, 0.7f, e), c = V(x - 1.5f, 2.3f, e), d = V(x - 1.5f, 2.3f, z); Sheet(k, glass, a, b, c, d); for (int j = 0; j <= 14; j++) { var o = V(0.03f, 0.03f, 0); var s = V(0, 0, 0.03f); Vector3 p = Vector3.Lerp(a, b, j / 14f) + o, q = Vector3.Lerp(d, c, j / 14f) + o; Sheet(k, line, p - s, p + s, q + s, q - s); } for (int j = 0; j < 5; j++) k.Tube(steel, V(x, -0.05f, z + 4 + j * 8.5f), V(x, 1.5f, z + 4 + j * 8.5f), 0.06f, 6); Solids.Add(Rect.MinMaxRect(x - 1.4f, z, x + 1.4f, e)); } if (n % 2 == 1) yield return null; }
            ChainFence(k, V(r.xMin, 0, r.yMin), V(r.xMin, 0, r.yMax), 2, false); ChainFence(k, V(r.xMax, 0, r.yMin), V(r.xMax, 0, r.yMax), 2, false); ChainFence(k, V(r.xMin, 0, r.yMin), V(r.xMax, 0, r.yMin), 2, false); ChainFence(k, V(r.xMin, 0, r.yMax), V(r.xMax, 0, r.yMax), 2, false); var steps = k.BuildSteps(root, "Solar farm", false, true); while (steps.MoveNext()) yield return null;
        }

        /// An old motor inn by the freeway: a row of rooms, a pool, a neon arrow you see for a mile.
        IEnumerator InnSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var wall = Sf("stucco", "#F0D9B8"); var teal = Pt("#2A9AA6", 0.4f); var pink = Pt("#E5687A", 0.4f); var pave = Sf("asphalt", "#66676A"); k.Ground(pave, r, 0.004f); float x = r.xMin + 5, z0 = r.yMin + 34, len = 90; const int N = 10; float u = len / N;
            k.Block(wall, V(x + 4, 0, z0 + len / 2), V(8, 3.3f, len)); k.Block(teal, V(x + 5, 3.3f, z0 + len / 2), V(11, 0.3f, len + 1)); Solids.Add(Rect.MinMaxRect(x, z0, x + 8, z0 + len)); for (int i = 0; i < N; i++) { float z = z0 + (i + 0.5f) * u; k.Box(i % 2 == 0 ? teal : pink, V(x + 8.04f, 1.1f, z - 2), V(0.1f, 2.15f, 1), 0, 0.5f, true, true); k.Box(FarPane, V(x + 8.04f, 1.55f, z + 1.3f), V(0.1f, 1.3f, 2.4f), 0, 0.5f, true, true); k.Tube(Pt("#F4F1E8", 0.4f), V(x + 10.2f, 0, z - u / 2), V(x + 10.2f, 3.3f, z - u / 2), 0.06f, 8); lit.Box(Shapes.Glow(Shapes.Hex("#FFD79A")), V(x + 8.1f, 2.5f, z - 2), V(0.16f, 0.16f, 0.3f), 0, 0.5f, true, true); } k.Ground(Sf("concrete", "#D9CFBE"), Rect.MinMaxRect(x + 8, z0, x + 10.6f, z0 + len), 0.06f); yield return null;
            // The office with its slanting roof, and the pool.
            float ox = r.xMin + 30, oz = r.yMin + 16; k.Block(wall, V(ox, 0, oz), V(16, 3.6f, 12)); Sheet(k, teal, V(ox - 9, 3.6f, oz - 7), V(ox + 11, 6.2f, oz - 7), V(ox + 11, 6.2f, oz + 7), V(ox - 9, 3.6f, oz + 7)); Sheet(k, wall, V(ox - 8, 3.6f, oz - 6), V(ox + 8, 3.6f, oz - 6), V(ox + 8, 5.8f, oz - 6), V(ox - 8, 3.7f, oz - 6)); Sheet(k, wall, V(ox - 8, 3.6f, oz + 6), V(ox + 8, 3.6f, oz + 6), V(ox + 8, 5.8f, oz + 6), V(ox - 8, 3.7f, oz + 6)); Sheet(k, FarPane, V(ox + 8.03f, 0.4f, oz - 5), V(ox + 8.03f, 0.4f, oz + 5), V(ox + 8.03f, 5.4f, oz + 5), V(ox + 8.03f, 5.4f, oz - 5)); Solids.Add(new Rect(ox - 8, oz - 6, 16, 12)); Sign(V(ox + 8.2f, 3.1f, oz), 90, "OFFICE", "#E5687A", 4, 0.8f, root);
            var pool = new Rect(r.xMin + 44, z0 + 34, 9, 18); k.Ground(Sf("concrete", "#E9E0CF"), Rect.MinMaxRect(pool.xMin - 4, pool.yMin - 4, pool.xMax + 4, pool.yMax + 4), 0.05f); k.Ground(WestPool, pool, 0.09f); foreach (int e in new[] { 0, 1 }) { k.Block(teal, V(e == 0 ? pool.xMin : pool.xMax, 0.05f, pool.center.y), V(0.4f, 0.34f, pool.height + 0.4f)); k.Block(teal, V(pool.center.x, 0.05f, e == 0 ? pool.yMin : pool.yMax), V(pool.width, 0.34f, 0.4f)); } Solids.Add(pool);
            // The sign: a tall arrow bent towards the door, bulbs all along it.
            { float sx = r.xMax - 16, sz = r.yMin + 12; var c = V(sx, 0, sz); foreach (int e in new[] { -1, 1 }) k.Block(teal, c + V(e * 1.6f, 0, 0), V(0.5f, 13, 0.5f)); k.Block(Pt("#F2B92E", 0.4f), c + V(0, 8, 0), V(9, 3.4f, 0.7f)); k.Block(pink, c + V(0, 11.6f, 0), V(7, 1.7f, 0.6f)); foreach (int f in new[] { 1, -1 }) { Sign(c + V(0, 9.7f, f * 0.4f), f > 0 ? 0 : 180, "JOSHUA TREE INN", "#F2B92E", 8.4f, 1.6f, root); Sign(c + V(0, 12.45f, f * 0.36f), f > 0 ? 0 : 180, "POOL  ·  VACANCY", "#E5687A", 6, 0.9f, root); } var glow = Shapes.Glow(Shapes.Hex("#FF5A7A")); Vector3 was = Vector3.zero; for (int i = 0; i <= 16; i++) { float a = i / 16f * Mathf.PI * 0.85f; var q = c + V(-4.5f - Mathf.Sin(a) * 4.5f, 9.4f + Mathf.Cos(a) * 4.4f, 0); if (i > 0) lit.Tube(glow, was, q, 0.16f, 8); was = q; } k.Tube(teal, c + V(-4.5f, 13.8f, 0), c + V(-1.6f, 13, 0), 0.12f, 8); foreach (int e in new[] { -1, 1 }) lit.Tube(glow, was, was + V(e * 1.1f + 1.2f, 1.3f, 0), 0.16f, 8); }
            for (int i = 0; i < 4; i++) Palm(V(r.xMin + 40 + i % 2 * 17, 0, z0 + 30 + i / 2 * 26), 9 + i); CoastLot(k, lit, fronts, Rect.MinMaxRect(r.xMin + 18, z0 + 60, r.xMin + 40, z0 + 88)); var close = CloseFrontsSteps(fronts, k, lit, "Joshua Tree Inn"); while (close.MoveNext()) yield return null;
        }

        /// The California Aqueduct: water between concrete banks that slope up to a track on both sides.
        IEnumerator AqueductSteps(float a, float b, bool begins, bool ends)
        {
            var k = new Kit { Chart = true }; float c = West.AqueductX; var conc = Sf("concrete", "#CFC6B6"); var dirt = WestShoulder; void Along(Material m, float x0, float y0, float x1, float y1) => Sheet(k, m, V(c + x0, y0, a), V(c + x0, y0, b), V(c + x1, y1, b), V(c + x1, y1, a));
            foreach (int e in new[] { -1, 1 }) { Along(dirt, e * 15, -0.1f, e * 11.5f, 1.5f); Along(dirt, e * 11.5f, 1.5f, e * 8.5f, 1.5f); Along(conc, e * 8.5f, 1.5f, e * 5.6f, 0.02f); } k.Ground(WestPool, Rect.MinMaxRect(c - 7.6f, a, c + 7.6f, b), 0.95f); yield return null;
            foreach (var (z, on) in new[] { (a, begins), (b, ends) }) if (on) { k.Block(conc, V(c, -0.2f, z), V(24, 3.1f, 1.4f)); foreach (int i in new[] { -1, 0, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(Pt("#24282B", 0.2f), V(c + i * 4.6f, 0.95f, z + f * 0.75f), V(c + i * 4.6f, 0.95f, z + f * 0.6f), 1.5f, 20, true); Sheet(k, dirt, V(c - 15, -0.1f, z), V(c - 11.5f, 1.5f, z), V(c + 11.5f, 1.5f, z), V(c + 15, -0.1f, z)); }
            var steps = k.BuildSteps(root, "Aqueduct", false, true); while (steps.MoveNext()) yield return null;
        }

        /// A white three-bladed windmill, 95 metres to its hub, turning slowly.
        IEnumerator WindmillSteps(float x, float z, int n)
        {
            var k = new Kit { Chart = true }; var white = Pt("#EDEFF0", 0.4f); float y = West.Ground(x, z), h = 62 + n % 3 * 6; var at = V(x, y - 1.5f, z); k.Cyl(white, at, 2, h, 14, true, 0.5f, 1.1f); k.Box(white, at + V(0, h + 1, 0.8f), V(3, 3, 7.5f), 0, 0.5f, true, true); var steps = k.BuildSteps(root, "Windmill", true, true); while (steps.MoveNext()) yield return null;
            var hub = new GameObject("Blades").transform; hub.SetParent(root, false); hub.localPosition = at + V(0, h + 1, 5.2f); var b = new Kit { Chart = true }; b.Dome(white, V(0, 0, 0), 1.3f, 1.4f, 12, 4); for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, 0, i * 120); Vector3 P(float w, float up, float d) => q * V(w, up, d); foreach (float d in new[] { 0f, 0.18f }) { Sheet(b, white, P(-0.6f, 1, d), P(0.7f, 1, d), P(1.5f, 7, d), P(-0.7f, 7, d)); Sheet(b, white, P(-0.7f, 7, d), P(1.5f, 7, d), P(0.15f, 37, d), P(-0.2f, 37, d)); } } steps = b.BuildSteps(hub, "Blade", false, true); while (steps.MoveNext()) yield return null;
            float phase = n * 47; parcel.Ticks.Add(t => { if (hub != null) hub.localRotation = Quaternion.Euler(0, 0, phase - t * 62 % 360); });
        }

        static readonly Material PoppyGround = Surf.Get("grass", "#E58A34", 0.7f, true);
        IEnumerator WaterTowerSteps(Vector3 at, string town = "PALMDALE")
        {
            var k = new Kit { Chart = true }; var white = Pt("#EDE9DE", 0.4f); var steel = Pt("#C9CDD0", 0.5f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(steel, at + o * 7.4f, at + o * 6 + Vector3.up * 24, 0.3f, 9); float e = (i + 1) * Mathf.PI / 3; var p = V(Mathf.Cos(e), 0, Mathf.Sin(e)); foreach (float y in new[] { 8f, 16 }) k.Tube(steel, at + o * (7.4f - y * 0.058f) + Vector3.up * y, at + p * (7.4f - y * 0.058f) + Vector3.up * y, 0.1f, 6); } k.Tube(steel, at, at + Vector3.up * 24, 0.7f, 12); k.Cyl(white, at + Vector3.up * 23, 7.4f, 7, 32); k.Dome(white, at + Vector3.up * 30, 7.4f, 3.4f, 32, 6); k.Ring(steel, at + Vector3.up * 23, 8.3f, 0.2f, 32);
            foreach (int e in new[] { 1, -1 }) Sign(at + V(e * 7.5f, 26.6f, 0), e > 0 ? 90 : 270, town, "#1F4E79", 9, 2.4f, root); var steps = k.BuildSteps(root, "Water tower", true, true); while (steps.MoveNext()) yield return null;
        }

        /// A green board on two posts beside the freeway. back: for those who drive the other way.
        IEnumerator RoadBoardSteps(West.Road r, float s, string top, string under, bool back)
        {
            var k = new Kit { Chart = true }; var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); if (back) d = -d; var right = V(d.z, 0, -d.x); var at = right * (r.Half + r.Walk + 0.6f); at.x += p.x; at.z += p.z; float yaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg; var green = Pt("#1F6B45", 0.4f); foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#8E959A", 0.5f), at + right * e * 2 - Vector3.up * 0.3f, at + right * e * 2 + Vector3.up * 5.6f, 0.1f, 8);
            k.Box(green, at + Vector3.up * 4.3f, V(6.8f, 2.6f, 0.12f), yaw, 0.5f, true, true); Sign(at + Vector3.up * 4.85f - d * 0.08f, yaw, top, "#1F6B45", 6.2f, 1.15f, root); Sign(at + Vector3.up * 3.7f - d * 0.08f, yaw, under, "#1F6B45", 6.2f, 0.65f, root); var steps = k.BuildSteps(root, "Road board", true, true); while (steps.MoveNext()) yield return null;
        }
    }
}
