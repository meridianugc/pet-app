using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Makes the land east of Los Angeles: the rolling ground, the open range with its oaks, wildflowers, hay and cattle, the bridges,
    /// and what stands along the streets of Fort Worth and Dallas. The towns' blocks are built by the makers of Los Angeles.
    public partial class Town
    {
        static readonly Material TxGrass = Surf.Get("grass", "#A3A65A", 1, true), TxGreen = Surf.Get("grass", "#86984C", 0.7f, true), TxStraw = Surf.Get("grass", "#BDB06A", 0.6f, true), TxEarth = Surf.Get("dirt", "#A9764E", 0.6f, true), TxRock = Surf.Get("dirt", "#9A8468", 0.4f, true);
        static readonly Material TxWater = Surf.Water("#4C7F86", 0.12f);

        static Material TxLand(Vector3 c, Vector3 n)
        {
            var high = c.x < -2250 ? MtLand(c, n) : null; if (high != null) return high; if (c.z > 7630 && c.z < 7770 && c.y < West.TownY - 5 && c.x > -2600) return TxEarth; if (n.y < 0.8f) return TxRock; if (n.y < 0.9f) return TxEarth; if (c.y > 330) return TxRock;
            float a = Mathf.PerlinNoise(c.x * 0.0035f + 60, c.z * 0.0035f + 20); return a > 0.6f ? TxGreen : a < 0.36f ? TxStraw : TxGrass;
        }

        /// The net you walk on (West.East), a square kilometre at a time, and the hills beyond it.
        IEnumerator EastLandSteps(Transform holder)
        {
            int all = Mathf.RoundToInt((West.NetX1 - West.NetX0) / West.Net), deep = Mathf.RoundToInt((West.NetZ1 - West.TxFrom) / West.Net); const int U = 29;
            for (int i0 = 0; i0 < all; i0 += U) for (int j0 = 0; j0 < deep; j0 += U)
                {
                    int w = Mathf.Min(U, all - i0) + 1, h = Mathf.Min(U, deep - j0) + 1; var p = new Vector3[w, h];
                    for (int i = 0; i < w; i++) { for (int j = 0; j < h; j++) p[i, j] = V(West.NetX0 + (i0 + i) * West.Net, West.NetY(i0 + i, j0 + j) - 0.06f, West.TxFrom + (j0 + j) * West.Net); if (Pace.Long) yield return null; }
                    var skin = new LandSkin(); var lay = skin.AddSteps(p, (i, j, c, n) => TxLand(c, n)); while (lay.MoveNext()) yield return null; lay = skin.BuildSteps(holder, "Texas " + i0 + " " + j0); while (lay.MoveNext()) yield return null; skin.Built.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; yield return null;
                }
            // Beyond the net: wide squares that reach in under its edge.
            foreach (var (x0, x1, z0, z1, nx, nz) in new[] { (-9620f, West.NetX0 + 160, West.TxFrom, West.NetZ1 + 2200, 18, 42), (West.NetX1 - 160, 3925, West.TxFrom, West.NetZ1 + 2200, 16, 42), (West.NetX0, West.NetX1, West.NetZ1 - 160, West.NetZ1 + 2200, 44, 14) })
            {
                var p = new Vector3[nx + 1, nz + 1]; for (int i = 0; i <= nx; i++) { for (int j = 0; j <= nz; j++) { float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz); p[i, j] = V(x, West.East(x, z) - (x > West.NetX0 - 1 && x < West.NetX1 + 1 && z < West.NetZ1 + 1 ? 14 : 0.06f), z); if (Pace.Long) yield return null; } }
                var skin = new LandSkin(); var lay = skin.AddSteps(p, (i, j, c, n) => TxLand(c, n)); while (lay.MoveNext()) yield return null; lay = skin.BuildSteps(holder, "Far hills"); while (lay.MoveNext()) yield return null; skin.Built.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var k = new Kit(); k.Ground(TxWater, Rect.MinMaxRect(West.TxX0 - 130, 7640, West.TxX1 + 420, 7760), West.TrinityY, 0.1f); var lake = West.TxPlace("Lake Worth"); k.Ground(TxWater, lake, West.LakeY, 0.1f); MtWaterOn(k); var steps = k.BuildSteps(holder, "Trinity and lake", false, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- Oaks ----------

        static readonly Material FarOakLeaf = Pt("#5C6F3C", 0.05f), FarOakLeaf2 = Pt("#6A7A42", 0.05f), OakBark = Surf.Get("bark", "#6B5B4A", 1) ?? Pt("#6B5B4A", 0.1f);
        static void FarOak(Kit k, West.Joshua o) { float h = o.High; k.Tube(FarBark, o.At - Vector3.up * 0.4f, o.At + Vector3.up * h * 0.5f, 0.26f, 4, false); var leaf = o.Seed % 2 == 0 ? FarOakLeaf : FarOakLeaf2; for (int i = 0; i < 3; i++) { float a = o.Seed + i * 2.1f; k.Dome(leaf, o.At + V(Mathf.Cos(a) * h * 0.3f, h * (0.3f + 0.08f * i), Mathf.Sin(a) * h * 0.3f), h * 0.42f, h * 0.55f, 7, 3); } }

        /// A live oak: a short thick trunk, heavy limbs that reach out level, a crown wider than it's tall.
        void LiveOak(Kit k, Vector3 at, float high, int seed)
        {
            var rng = new System.Random(seed); float R() => (float)rng.NextDouble(); var fork = at + V(R() * 0.5f - 0.25f, high * 0.27f, R() * 0.5f - 0.25f); k.Tube(OakBark, at - Vector3.up * 0.3f, fork, 0.2f + high * 0.03f, 9, false, 0.16f + high * 0.02f);
            int n = 5; float turn = R() * 6; for (int i = 0; i < n; i++) { float a = turn + i * 6.28f / n; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var elbow = fork + o * high * 0.26f + Vector3.up * high * 0.14f; k.Tube(OakBark, fork, elbow, 0.12f + high * 0.012f, 6, false, 0.09f); k.Tube(OakBark, elbow, elbow + o * high * 0.24f + Vector3.up * high * 0.12f, 0.09f, 5, false, 0.03f); }
            var crown = new GameObject("Oak").transform; crown.SetParent(root, false); crown.localPosition = at + Vector3.up * high * 0.02f; crown.localRotation = Quaternion.Euler(0, seed * 53 % 360, 0); Trees.Grow(crown, Trees.Kind.Oak, V(high * 1.35f, high, high * 1.35f), seed); Solids.Add(new Rect(at.x - 0.5f, at.z - 0.5f, 1, 1));
        }

        // ---------- The range ----------

        /// A square of open range: oaks, knee-high grass, bluebonnets in the ditches, a stock tank, bales of hay, a few cattle.
        IEnumerator RangeSteps(West.Cell c)
        {
            var k = new Kit { Chart = true }; var small = new Kit { Chart = true }; var rng = new System.Random(c.N * 31 + 7); float R() => (float)rng.NextDouble(); float Y(float x, float z) => West.East(x, z) - West.TownY; foreach (var o in West.OaksOf(c)) { LiveOak(k, o.At, o.High, o.Seed); yield return null; }
            foreach (var o in West.BrushOf(c)) { if (o.High > 2) Mesquite(k, o.At, o.High, o.Seed); else Brush(small, o.At, o.High, o.Seed); if (Pace.Long) yield return null; if (Pace.Long) yield return null; }
            for (int i = 0; i < 420; i++) { if (Pace.Long) yield return null; float x = c.R.xMin + R() * c.R.width, z = c.R.yMin + R() * c.R.height; if (!West.OnFarm(c, x, z, 0) && West.TxOpen(x, z, 0.6f)) RangeTuft(small, V(x, Y(x, z) - 0.05f, z), 0.4f + R() * 0.5f, rng.Next(1000)); if (i % 12 == 11) yield return null; }
            // Drifts of bluebonnets and red paintbrush.
            if (c.N % 2 == 0) { var blue = Pt("#4A56B8", 0.1f); if (Pace.Long) yield return null; var pale = Pt("#7E86D8", 0.1f); var red = Pt("#D2503A", 0.1f); var stem = Pt("#6E8448", 0.05f); for (int p = 0; p < 5; p++) { float cx = c.R.xMin + 20 + R() * (c.R.width - 40), cz = c.R.yMin + 20 + R() * (c.R.height - 40); for (int i = 0; i < 190; i++) { if (Pace.Long) yield return null; float a = R() * 6.28f, q = Mathf.Sqrt(R()) * 13, x = cx + Mathf.Cos(a) * q * 1.5f, z = cz + Mathf.Sin(a) * q; if (West.OnFarm(c, x, z, 0) || !West.TxOpen(x, z, 0.5f)) continue; if (Pace.Long) yield return null; float h = 0.17f + R() * 0.12f; var at = V(x, Y(x, z) - 0.06f, z); var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.034f; var m = i % 9 == 0 ? red : i % 4 == 0 ? pale : blue; small.Tri(stem, at - o * 0.4f, at + Vector3.up * h * 0.6f, at + o * 0.4f, Vector2.zero, Vector2.up, Vector2.right); small.Tri(m, at + Vector3.up * h * 0.45f - o, at + Vector3.up * h * 1.5f, at + Vector3.up * h * 0.45f + o, Vector2.zero, Vector2.up, Vector2.right); if (Pace.Long) yield return null; small.Tri(m, at + Vector3.up * h * 0.45f + o, at + Vector3.up * h * 1.5f, at + Vector3.up * h * 0.45f - o, Vector2.right, Vector2.up, Vector2.zero); } yield return null; } }
            int kind = West.FarmOf(c, out _) >= 0 ? -1 : c.N % 7; if (kind == 1 || kind == 4) for (int i = 0; i < 6; i++) { if (Pace.Long) yield return null; float x = c.R.xMin + 22 + i % 3 * 46 + R() * 8, z = c.R.yMin + 40 + i / 3 * 70 + R() * 8; if (Pace.Long) yield return null; if (West.TxOpen(x, z, 3)) { HayRoll(k, V(x, Y(x, z), z), R() * 180); Solids.Add(new Rect(x - 0.8f, z - 0.8f, 1.6f, 1.6f)); } }
            if (kind == 2 || kind == 3 || kind == 5) for (int i = 0; i < 13; i++) { float x = c.R.center.x + (R() - 0.5f) * 90, z = c.R.center.y + (R() - 0.5f) * 90; if (West.TxOpen(x, z, 4)) { Cow(k, V(x, Y(x, z), z), R() * 360, rng.Next(1000), i % 3 != 0); Solids.Add(new Rect(x - 0.6f, z - 0.6f, 1.2f, 1.2f)); } yield return null; }
            if (kind == 6 && West.TxOpen(c.R.center.x, c.R.center.y, 8)) StockWindmill(k, V(c.R.center.x, Y(c.R.center.x, c.R.center.y), c.R.center.y), c.N); if (Pace.Long) yield return null;
            yield return null; var farm = FarmSteps(k, small, c); while (farm.MoveNext()) yield return null;
            var steps = k.BuildSteps(root, "Range", true, true); while (steps.MoveNext()) yield return null; steps = small.BuildSteps(root, "Grass", false, true); while (steps.MoveNext()) yield return null;
        }

        /// A low bush, cedar, sumac or agarita: leaves all the way to the ground.
        static void Brush(Kit k, Vector3 at, float h, int seed)
        {
            var rng = new System.Random(seed); float R() => (float)rng.NextDouble(); string[,] hue = { { "#5F7346", "#6E8450", "#4E6238" }, { "#7C8C4E", "#8E9C5A", "#66763E" }, { "#93884A", "#A2965A", "#7A6E3A" }, { "#6C7F5A", "#7E9068", "#586A48" } }; int s = seed % 4; var twig = Pt("#6B5B4A", 0.1f);
            for (int i = 0; i < 6; i++) { float a = i * 1.05f + R(); k.Tube(twig, at, at + V(Mathf.Cos(a) * h * 0.4f, h * (0.5f + R() * 0.3f), Mathf.Sin(a) * h * 0.4f), 0.018f, 3, false, 0.006f); }
            for (int i = 0; i < 46; i++) { float a = R() * 6.28f, u = Mathf.Sqrt(R()), up = (1 - u * u * 0.75f) * (0.12f + 0.88f * Mathf.Sqrt(R())); LeafBit(k, Pt(hue[s, i % 3], 0.1f), at + V(Mathf.Cos(a) * u * h * 0.62f, up * h, Mathf.Sin(a) * u * h * 0.62f), h * (0.09f + R() * 0.07f), R() * 90 - 45, a * -57.3f + 90 + R() * 80 - 40, R() * 360); }
        }
        /// One leaf, or a sprig of them seen from a few steps away: a slim diamond with two faces.
        static void LeafBit(Kit k, Material m, Vector3 c, float size, float lean, float turn, float roll)
        {
            var q = Quaternion.Euler(lean, turn, roll); Vector3 u = q * V(size, 0, 0), v = q * V(0, size * 0.55f, 0); var o = Vector2.zero; k.Quad(m, c - u, c + v, c + u, c - v, o, o, o, o); k.Quad(m, c - v, c + u, c + v, c - u, o, o, o, o);
        }
        /// A wild sunflower by the fence.
        static void Sunflower(Kit k, Vector3 at, float h, int seed)
        {
            var stem = Pt("#6E8448", 0.05f); var top = at + V(seed % 5 * 0.03f - 0.06f, h, 0.04f); k.Tube(stem, at, top, 0.018f, 4, false, 0.012f); for (int i = 0; i < 3; i++) { var c = i == 0 ? top : Vector3.Lerp(at, top, 0.55f + i * 0.13f) + V(i == 1 ? 0.16f : -0.15f, 0.12f, 0.03f); k.Cyl(Pt("#F2B21C", 0.15f), c, 0.1f, 0.02f, 9, true); k.Cyl(Pt("#4A3020", 0.1f), c + Vector3.up * 0.012f, 0.045f, 0.02f, 7, true); }
        }

        static void RangeTuft(Kit k, Vector3 at, float h, int seed)
        {
            var m = LeafMat(seed % 3 == 0 ? "C9BC7A" : seed % 3 == 1 ? "A9A85E" : "8E9A55"); for (int i = 0; i < 7; i++) { float a = i * 0.9f + seed; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-o.z, 0, o.x) * h * 0.09f; Vector3 b = at + o * h * 0.08f, t = at + o * h * 0.42f + Vector3.up * h * (0.8f + 0.2f * (i % 2)); k.Tri(m, b - s, t, b + s, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, b + s, t, b - s, Vector2.right, Vector2.up, Vector2.zero); }
        }
        static void HayRoll(Kit k, Vector3 at, float yaw) { var hay = Surf.Get("weave", "#CDAE62", 1.5f); var o = Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.75f; var c = at + Vector3.up * 0.82f; k.Tube(hay, c - o, c + o, 0.88f, 18); foreach (float u in new[] { -0.5f, 0, 0.5f }) k.Tube(Pt("#9A8048", 0.1f), c + o * (u - 0.03f), c + o * (u + 0.03f), 0.9f, 18, false); }

        /// A longhorn or a black angus, nose along +z. Built from rounded parts; the horns reach nearly two metres on the big ones.
        static void Cow(Kit k, Vector3 at, float yaw, int seed, bool grazing, bool horns = true)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); string[] coats = { "#8A4B2C", "#B9764A", "#E3D6C2", "#5A3526", "#2A2422", "#C99A6C" }; var coat = Pt(coats[seed % 6], 0.2f); var patch = Pt(coats[(seed + 2) % 6], 0.2f); var hoof = Pt("#2B2420", 0.3f); var horn = Pt("#E7DDC6", 0.5f); var pink = Pt("#B98A7C", 0.25f);
            k.Tube(coat, P(0, 1.02f, -0.92f), P(0, 1.05f, -0.2f), 0.36f, 12, true, 0.42f); k.Tube(coat, P(0, 1.05f, -0.2f), P(0, 1.06f, 0.62f), 0.42f, 12, true, 0.37f); k.Dome(patch, P(0, 1.14f, -0.35f), 0.4f, 0.31f, 12, 4); k.Dome(coat, P(0, 1.22f, 0.45f), 0.26f, 0.24f, 10, 3);
            foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -0.8f, 0.52f }) { k.Tube(coat, P(e * 0.21f, 1, z), P(e * 0.2f, 0.52f, z + (z < 0 ? -0.07f : 0.03f)), 0.14f, 8, false, 0.08f); k.Tube(seed % 2 == 0 ? patch : coat, P(e * 0.2f, 0.52f, z + (z < 0 ? -0.07f : 0.03f)), P(e * 0.2f, 0.1f, z), 0.075f, 7, false, 0.06f); k.Cyl(hoof, P(e * 0.2f, 0, z), 0.085f, 0.11f, 8); }
            Vector3 neck = P(0, 1.14f, 0.6f), poll = grazing ? P(0, 0.66f, 1.12f) : P(0, 1.42f, 1.04f), nose = grazing ? P(0, 0.16f, 1.34f) : P(0, 1.2f, 1.46f); k.Tube(coat, neck, poll, 0.27f, 10, true, 0.17f); k.Tube(coat, poll, Vector3.Lerp(poll, nose, 0.7f), 0.17f, 10, true, 0.115f); k.Tube(pink, Vector3.Lerp(poll, nose, 0.7f), nose, 0.115f, 9, true, 0.09f);
            var up = grazing ? q * V(0, 0.55f, 0.8f).normalized : q * V(0, 1, 0.1f); foreach (int e in new[] { -1, 1 }) { var side = q * V(e, 0, 0); k.Tube(coat, poll + side * 0.14f, poll + side * 0.36f - up * 0.06f, 0.055f, 6, true, 0.02f); k.Dome(hoof, Vector3.Lerp(poll, nose, 0.35f) + side * 0.125f, 0.028f, 0.03f, 6, 2); if (horns && seed % 6 != 4) { Vector3 a = poll + up * 0.13f + side * 0.08f, b = a + side * 0.46f + up * 0.05f, c = b + side * 0.32f + up * 0.24f; k.Tube(horn, a, b, 0.05f, 7, false, 0.036f); k.Tube(horn, b, c, 0.036f, 6, true, 0.007f); } }
            k.Tube(coat, P(0, 1.2f, -0.98f), P(0.03f, 0.62f, -1.1f), 0.03f, 5, false); k.Dome(hoof, P(0.03f, 0.44f, -1.1f), 0.055f, 0.2f, 6, 3);
        }

        /// The kind that pumps water for cattle: a steel lattice, a wheel of tin blades that turns, a round tank below.
        void StockWindmill(Kit k, Vector3 at, int seed)
        {
            var steel = Pt("#9AA0A2", 0.5f); const float H = 9.5f; for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + Mathf.PI / 4, b = a + Mathf.PI / 2; Vector3 A(float ang, float y) => at + V(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * Mathf.Lerp(1.35f, 0.15f, y / H) + Vector3.up * y; k.Tube(steel, A(a, -0.4f), A(a, H), 0.045f, 5, false); for (float y = 0; y < H - 1; y += 2) { k.Tube(steel, A(a, y), A(b, y + 2), 0.02f, 4, false); k.Tube(steel, A(a, y + 2), A(b, y + 2), 0.02f, 4, false); } }
            var tank = at + V(3.6f, 0, 0.5f); tank.y = West.Ground(tank.x, tank.z) - parcel.At.y; k.Cyl(Sf("corrugated", "#A9B0B4"), tank - Vector3.up * 0.3f, 1.9f, 0.95f, 24, false); k.Disc(WestPool, tank + Vector3.up * 0.5f, 1.85f, 24); k.Ring(steel, tank + Vector3.up * 0.6f, 1.9f, 0.05f, 24); Solids.Add(new Rect(tank.x - 1.6f, tank.z - 1.6f, 3.2f, 3.2f)); Solids.Add(new Rect(at.x - 0.9f, at.z - 0.9f, 1.8f, 1.8f));
            var head = new GameObject("Mill").transform; head.SetParent(root, false); head.localPosition = at + Vector3.up * (H + 0.3f); head.localRotation = Quaternion.Euler(0, seed * 40, 0); var tail = new Kit { Chart = true }; tail.Tube(steel, V(0, 0, 0.35f), V(0, 0, -2), 0.04f, 5); Sheet(tail, Pt("#B5382E", 0.3f), V(0, -0.35f, -1.4f), V(0, 0.35f, -1.4f), V(0, 0.55f, -2.4f), V(0, -0.55f, -2.4f)); tail.Build(head, "Tail", false, true);
            var wheel = new GameObject("Wheel").transform; wheel.SetParent(head, false); wheel.localPosition = V(0, 0, 0.4f); var w = new Kit { Chart = true }; for (int i = 0; i < 18; i++) { var t = Quaternion.Euler(0, 0, i * 20); Sheet(w, steel, t * V(-0.07f, 0.45f, 0.05f), t * V(0.07f, 0.45f, -0.05f), t * V(0.19f, 1.5f, -0.1f), t * V(-0.17f, 1.5f, 0.1f)); } w.Build(wheel, "Blades", false, true);
            float speed = 60 + seed % 5 * 14; parcel.Ticks.Add(t => { if (wheel != null) wheel.localRotation = Quaternion.Euler(0, 0, -t * speed % 360); });
        }

        /// Cedar posts and four strands of barbed wire along the country roads, with a wide opening in every piece and at every place.
        IEnumerator RanchFenceSteps(West.Road r, float s0, float s1)
        {
            var k = new Kit { Chart = true }; var cedar = Surf.Get("timber", "#8A7660", 0.7f); var wire = Pt("#8E9396", 0.5f); float lat = r.Half + r.Walk + 7; foreach (int e in new[] { -1, 1 })
            {
                Vector3 last = Vector3.zero, first = Vector3.zero; bool on = false; void Shut() { if (on && (last - first).sqrMagnitude > 1) Solids.Add(Rect.MinMaxRect(Mathf.Min(first.x, last.x) - 0.12f, Mathf.Min(first.z, last.z) - 0.12f, Mathf.Max(first.x, last.x) + 0.12f, Mathf.Max(first.z, last.z) + 0.12f)); } for (float s = s0; s <= s1 + 0.1f; s += 5) { var p = r.At(s, out _); var d = r.Dir(s); d.y = 0; d.Normalize(); var at = p + V(d.z, 0, -d.x) * lat * e; at.y = West.East(at.x, at.z) - West.TownY; bool ok = West.TxOpen(at.x, at.z, 2) && !West.TxGate(at.x, at.z) && Mathf.Abs(s - s0 - 75) > 9; if (!ok) Shut(); if (ok && !on) first = at; if (ok) { float lean = Mathf.Sin(s * 3.7f + e) * 0.05f; k.Tube(cedar, at - Vector3.up * 0.4f, at + V(lean, 1.35f, -lean), 0.055f, 5, true); if (on) foreach (float y in new[] { 0.35f, 0.65f, 0.95f, 1.22f }) k.Tube(wire, last + Vector3.up * y, at + Vector3.up * y, 0.009f, 3, false); int w = Mathf.RoundToInt(s * 3) + e * 7; for (int i = 0; i < 4; i++) { float a = i * 1.27f + Mathf.Sin(w * 1.7f + i) * 0.5f, b = Mathf.Sin(w * 2.3f + i * 4) * 0.8f; var q = at - d * a + V(d.z, 0, -d.x) * b; q.y = West.East(q.x, q.z) - West.TownY - 0.04f; RangeTuft(k, q, 0.45f + 0.18f * (1 + Mathf.Sin(w + i * 2)), Mathf.Abs(w * 5 + i)); } if (Mathf.Abs(w) % 9 < 3) for (int i = 0; i < 3; i++) { var q = at - d * (0.7f + i * 0.9f) + V(d.z, 0, -d.x) * (0.4f - i * 0.3f) * e; q.y = West.East(q.x, q.z) - West.TownY - 0.04f; Sunflower(k, q, 1.1f + i * 0.17f, Mathf.Abs(w) + i); } else if (Mathf.Abs(w) % 9 == 5) Brush(k, at - Vector3.up * 0.05f, 1 + Mathf.Abs(w) % 7 * 0.09f, Mathf.Abs(w)); if (Pace.Long) yield return null; } on = ok; last = at; } Shut(); yield return null;
            }
            var steps = k.BuildSteps(root, "Barbed wire", false, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- In town ----------

        /// The sidewalks of Fort Worth, Dallas and Cedar Gap: oaks and lamps, benches, meters where it's busy.
        IEnumerator TexasSidewalks(Kit k, CityFronts fronts, West.Cell c)
        {
            var r = c.R; int step = 0; bool gap = c.R.xMax < -1200; var benches = new List<(Vector3 at, float turn)>(); var posts = new List<Vector3>(); var gaps = new List<(Vector3 at, float turn)>(); bool cows = gap || r.center.x < -500 && r.center.y > 6560 && r.center.y < 6960, music = r.center.y > 8830 && r.center.x > -375; foreach (int side in new[] { 0, 1, 2, 3 })
            {
                float walk = side == 0 ? c.X0 : side == 1 ? c.X1 : side == 2 ? c.Z0 : c.Z1; if (walk < 2) continue; bool alongZ = side < 2; float at = side == 0 ? r.xMin - walk + 0.85f : side == 1 ? r.xMax + walk - 0.85f : side == 2 ? r.yMin - walk + 0.85f : r.yMax + walk - 0.85f, a = alongZ ? r.yMin : r.xMin, b = alongZ ? r.yMax : r.xMax; var over = alongZ ? V(side == 0 ? -1 : 1, 0, 0) : V(0, 0, side == 2 ? -1 : 1);
                for (float q = a + 7; q < b - 4; q += 13, step++) { if (Pace.Long) yield return null; var p = alongZ ? V(at, 0.1f, q) : V(q, 0.1f, at); if (West.AtGas(p.x, p.z, 0.3f)) continue; if (step % 3 == 0) RoadLamp(k, p, over, c.Kind == West.Lot.Tall ? 9 : 7.8f); else if (!gap) StreetTree(p, c.N * 5 + step); if (c.Busy && step % 4 == 2) benches.Add((p + (alongZ ? V(0, 0.02f, 4) : V(4, 0.02f, 0)), alongZ ? side == 0 ? 90 : 270 : side == 2 ? 0 : 180)); if (c.Busy && alongZ) posts.Add(p + V(0, 0.02f, 6)); if (q + 9.4f < b - 5 && (c.Busy || step % 2 == 0)) gaps.Add((p + (alongZ ? V(0, 0.02f, 9.4f) : V(9.4f, 0.02f, 0)), alongZ ? side == 0 ? 90 : 270 : side == 2 ? 0 : 180)); if (c.Busy && (cows || music) && !gap && q + 13 < b - 4) { var e = alongZ ? V(0, 0, 13) : V(13, 0, 0); if (!West.AtGas(p.x + e.x / 2, p.z + e.z / 2, 7)) BulbLine(k, fronts.Glow, p + Vector3.up * 4.1f, p + e + Vector3.up * 4.1f, 8); } }
            }
            CurbLife(fronts, gaps, cows ? CowCurb : music ? MusicCurb : CityCurb, c.N, c.Busy);
            fronts.Details.Add(d => { var steel = Pt("#6E767B", 0.6f); var head = Pt("#30363B", 0.5f); foreach (var q in posts) { if (West.AtGas(q.x, q.z)) continue; d.Cyl(steel, q, 0.03f, 1.05f, 7); d.Box(head, q + V(0, 1.2f, 0), V(0.17f, 0.32f, 0.13f), 0, 0.5f, true, true); d.Dome(head, q + V(0, 1.35f, 0), 0.085f, 0.08f, 8, 2); } foreach (var (q, turn) in benches) { if (West.AtGas(q.x, q.z, 1)) continue; var p = PenAt(d, V(0, q.y, 0)); Bench(p, q.x, q.z, turn); Bin(d, q + Quaternion.Euler(0, turn, 0) * V(1.7f, 0, 0)); } });
        }

        // ---------- Bridges ----------

        /// A concrete bridge under a road that runs inland: deck, beams, piers down to the water, a wall and rail on both sides.
        void TxBridge(Kit k, float x, float half, float inner, float z0, float z1, float piers, float bed)
        {
            var conc = Sf("concrete", "#CFC8BA"); var steel = Pt("#A9B0B4", 0.6f); foreach (int e in new[] { -1, 1 })
            {
                k.Ground(conc, Rect.MinMaxRect(e < 0 ? x - half : x + inner, z0, e < 0 ? x - inner : x + half, z1), -0.02f); k.Box(conc, V(x + e * half, 0.15f, (z0 + z1) / 2), V(0.55f, 1.7f, z1 - z0), 0, 0.5f, true, true); for (float z = z0 + 1.5f; z < z1; z += 3) k.Tube(steel, V(x + e * half, 1, z), V(x + e * half, 1.45f, z), 0.035f, 5, false); k.Tube(steel, V(x + e * half, 1.45f, z0), V(x + e * half, 1.45f, z1), 0.05f, 7);
                k.Box(conc, V(x + e * half * 0.55f, -1.15f, (z0 + z1) / 2), V(1, 1.4f, z1 - z0), 0, 0.5f, true, true);
            }
            k.Box(conc, V(x, -0.55f, (z0 + z1) / 2), V(half * 2, 0.5f, z1 - z0), 0, 0.5f, false, true); int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / piers)); for (int i = 1; i < n; i++) { float z = Mathf.Lerp(z0, z1, i / (float)n); k.Box(conc, V(x, -2.3f, z), V(half * 1.7f, 0.9f, 1.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 0, 1 }) k.Cyl(conc, V(x + e * half * 0.6f, bed, z), 0.6f, -bed - 2, 14); }
        }
        /// Three pairs of white arches along the bridge, leaning out, its deck hung from them on rods; their feet go down into the river's bed.
        void ViaductArches(Kit k)
        {
            var white = Sf("concrete", "#F1EEE6"); var rod = Pt("#D9DEE0", 0.6f); const int N = 16; float z0 = West.BridgeZ0 + 2, span = (West.BridgeZ1 - West.BridgeZ0 - 4) / 3; foreach (int e in new[] { -1, 1 }) for (int a = 0; a < 3; a++)
            {
                float high = a == 1 ? 13.5f : 10.5f; Vector3 P(float t) { float y = -2.2f + Mathf.Sin(t * Mathf.PI) * (high + 2.2f); return V(e * (West.BridgeSide + 0.75f + Mathf.Max(0, y) * 0.17f), y, z0 + (a + t) * span); }
                for (int i = 0; i < N; i++) { Vector3 p = P(i / (float)N), q = P((i + 1) / (float)N), d = (q - p).normalized, up = Vector3.Cross(d, Vector3.right * e).normalized; if (up.y < 0) up = -up; var o = Vector3.right * 0.45f; float h0 = 0.62f - 0.22f * Mathf.Sin(i * Mathf.PI / N), h1 = 0.62f - 0.22f * Mathf.Sin((i + 1) * Mathf.PI / N); Sheet(k, white, p - o + up * h0, q - o + up * h1, q + o + up * h1, p + o + up * h0); Sheet(k, white, p - o - up * h0, q - o - up * h1, q + o - up * h1, p + o - up * h0); foreach (int f in new[] { -1, 1 }) Sheet(k, white, p + o * f - up * h0, q + o * f - up * h1, q + o * f + up * h1, p + o * f + up * h0); }
                for (int i = 2; i < N - 1; i++) { var p = P(i / (float)N); if (p.y > 1.4f) k.Tube(rod, p, V(e * (West.BridgeSide + 0.3f), 0.1f, p.z), 0.045f, 5, false); }
                foreach (float t in new[] { 0f, 1 }) { var p = P(t); k.Tube(white, p, V(p.x + e * 0.6f, -7.4f, p.z), 0.75f, 9, false); }
            }
        }
        IEnumerator RiverBridgeSteps() { var k = new Kit { Chart = true }; TxBridge(k, 0, West.BridgeSide, West.PassHalf + 1, West.BridgeZ0, West.BridgeZ1, 25, -7); foreach (float z in new[] { 3806f, 3844, 3882 }) foreach (int e in new[] { -1, 1 }) RoadLamp(k, V(e * West.BridgeSide, 0.9f, z), V(-e, 0, 0), 8.4f); ViaductArches(k); yield return null; var steps = k.BuildSteps(root, "River bridge", true, true); while (steps.MoveNext()) yield return null; }
        IEnumerator TrinityLowSteps() { var k = new Kit { Chart = true }; TxBridge(k, -1300, 9.4f, 8.4f, 7596, 7804, 26, -8); var steps = k.BuildSteps(root, "Trinity bridge", true, true); while (steps.MoveNext()) yield return null; }

        /// The white arch over the Trinity: a steel hoop as high as a tower that stands astride the road, its cables running out to the deck on both sides.
        IEnumerator ArchBridgeSteps()
        {
            var k = new Kit { Chart = true }; var white = Pt("#F1F2F0", 0.55f); TxBridge(k, 0, West.BridgeSide, West.PassHalf + 1, 7596, 7804, 34, -8); yield return null; const int N = 44; const float H = 104, W = 27; var top = new Vector3[N + 1]; for (int i = 0; i <= N; i++) { float u = i / (float)N * 2 - 1; top[i] = V(u * W, -8 + (H + 8) * (1 - Mathf.Pow(Mathf.Abs(u), 2.5f)), 7700); }
            for (int i = 0; i < N; i++) { float r = Mathf.Lerp(1.9f, 1.25f, 1 - Mathf.Abs(i * 2f / N - 1)); k.Tube(white, top[i], top[i + 1], r, 14, true); } yield return null;
            // Fifty-eight cables, each from its own place on the arch: they cross as they go, which makes the twisted sheet everyone photographs.
            for (int i = 0; i < 29; i++) foreach (int f in new[] { -1, 1 }) { float u = Mathf.Lerp(0.12f, 0.88f, i / 28f); int j = Mathf.RoundToInt(u * N); float out_ = 14 + i * 3; k.Tube(white, top[j], V((u < 0.5f ? 1 : -1) * West.BridgeSide, 0.9f, 7700 + f * out_), 0.075f, 5, false); }
            foreach (int e in new[] { -1, 1 }) { k.Cyl(Sf("concrete", "#D6D0C4"), V(e * W, -9, 7700), 4, 5.5f, 20); for (float z = 7608; z < 7800; z += 32) RoadLamp(k, V(e * West.BridgeSide, 0.9f, z), V(-e, 0, 0), 8.4f); } var steps = k.BuildSteps(root, "Arch bridge", true, true); while (steps.MoveNext()) yield return null;
        }
    }
}
