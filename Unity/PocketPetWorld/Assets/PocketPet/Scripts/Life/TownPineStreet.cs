using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest's streets in winter: plowed banks along the curbs, lamps wound with fir, bulbs strung
    /// over Main Street, benches, planters and fire pits, and the town square with its big tree.
    public partial class Town
    {
        /// The square beside the Town Hall, open to Main Street on its north side.
        public static readonly Rect PineSquare = Rect.MinMaxRect(-1160, 263, PineAveX - 7.6f, PineMainZ - PineMainW / 2 - Sidewalk);

        /// The parts of a stretch of street: always there, near only, and lit at night.
        PineBlock StreetPart(Vector3 at, float reach, string name, Action<Kit, SnowPile, Kit> shell)
        {
            var g = new GameObject(name).transform; g.SetParent(pineRoot, false); g.position = at;
            var b = new PineBlock { G = g, At = at, Reach = reach }; pineBlocks.Add(b);
            var k = new Kit { Chart = true }; var s = new SnowPile(); var lit = new Kit(); shell(k, s, lit);
            k.Build(g, "Street", true, true); s.Build(g, PineSnow, "Snow");
            var l = lit.Build(g, "Lamplight", false, true); if (l != null) foreach (var r in l.GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
            return b;
        }

        void PineStreet()
        {
            // The streets: where they run, how wide, and the openings in their banks.
            var main = new List<(float a, float b)>(); // doors and crossings on Main Street, by side
            List<float> Doors(float x, (string name, float w)[] row) { var o = new List<float>(); foreach (var (_, w) in row) { o.Add(x + w / 2); x += w + 3; } return o; }
            var north = Doors(LodgeX + 7.6f, PineNorthWest); north.AddRange(Doors(ElkX + 7.6f, PineNorthEast)); var south = Doors(LodgeX + 7.6f, PineSouthWest); south.AddRange(Doors(ElkX + 7.6f, PineSouthEast));
            float fire = 0; { float x = ElkX + 7.6f; foreach (var (n, w) in PineNorthEast) { if (n == "Pinecrest Fire Dept.") fire = x + w / 2; x += w + 3; } }
            foreach (int side in new[] { -1, 1 })
            {
                var open = new List<(float, float)> { (ElkX - 6.5f, ElkX + 6.5f) };
                foreach (var x in side > 0 ? north : south) open.Add((x - 1.5f, x + 1.5f)); if (side > 0) open.Add((fire - 11.5f, fire + 11.5f)); else open.Add((PineSquare.center.x - 4, PineSquare.center.x + 4));
                for (float x0 = LodgeX + 7; x0 < PineAveX - 7; x0 += 41)
                {
                    float x1 = Mathf.Min(x0 + 41, PineAveX - 7), z = PineMainZ + side * PineMainW / 2; float a = x0; int s = side; var c = V((x0 + x1) / 2, 0, z);
                    var b = StreetPart(c, 21, "Main Street winter", (k, snow, lit) =>
                    {
                        Bank(snow, a - c.x, x1 - c.x, c.x, open, u => V(u, 0, -s * 0.1f), V(0, 0, s), 0.42f, 0.95f, (int)(x0 * 3) + s);
                        int i = 0;
                        for (float x = Mathf.Ceil((a - LodgeX - 14) / 16) * 16 + LodgeX + 14; x < x1; x += 16, i++)
                        {
                            if (Mathf.Abs(x - ElkX) < 9 || x > PineAveX - 10 || s < 0 && Mathf.Abs(x - PineSquare.center.x) < 5) continue;
                            PineLamp(k, V(x - c.x, 0.03f, s * 1.25f), V(0, 0, -s), (i + (int)Mathf.Abs(x)) % 6); Solids.Add(new Rect(x - 0.2f, z + s * 1.25f - 0.2f, 0.4f, 0.4f));
                            // Bulbs across to the lamps on the far side, straight and slanting.
                            if (s < 0) { float far = PineMainW + 2.5f; LampString(k, V(x - c.x, 5.5f, -1.25f), V(x - c.x, 5.5f, far - 1.25f), 0.85f, (int)x); if (x + 16 < PineAveX - 10 && !(x < ElkX + 9 && x + 16 > ElkX - 9)) { LampString(k, V(x - c.x, 5.5f, -1.25f), V(x + 16 - c.x, 5.5f, far - 1.25f), 1.0f, (int)x + 3); } }
                        }
                    });
                    b.Parts.Add(n =>
                    {
                        int i = 0;
                        for (float x = Mathf.Ceil((a - LodgeX - 14) / 16) * 16 + LodgeX + 14; x < x1; x += 16, i++)
                        {
                            if (Mathf.Abs(x - ElkX) < 9 || x > PineAveX - 10 || s < 0 && Mathf.Abs(x - PineSquare.center.x) < 5) continue;
                            // Halfway between lamps: something to use, by turns, kept clear of the doors.
                            float m = x + 4.5f; if (open.Exists(o => m > o.Item1 - 1.4f && m < o.Item2 + 1.4f) || m > x1) m = x + 3; if (open.Exists(o => m > o.Item1 - 1.2f && m < o.Item2 + 1.2f)) continue;
                            StreetThing(n, V(m - c.x, 0.03f, s * 1.25f), s > 0 ? 180 : 0, Mathf.Abs((int)(x / 16)) % 6);
                        }
                    });
                }
            }
            // The other streets: banks and a lamp now and then.
            SideStreet("Lakeshore banks", true, PineLakeZ, 9, LodgeX, -1064, new[] { (ElkX, 7f), (-1172f, 7f) }, 30);
            SideStreet("North Road banks", true, PineNorthZ, 8, LodgeX, PineAveX, new[] { (ElkX, 7f) }, 30);
            foreach (var x in new[] { LodgeX, ElkX, PineAveX }) SideStreet("Avenue banks", false, x, 8, PineLakeZ, PineNorthZ, x == ElkX ? new[] { (PineMainZ, 8f), (225f, 16f), (370f, 21.5f) } : new[] { (PineMainZ, 8f) }, 34);   // the long gap is the gas station's driveway, the next one the car dealership
            TownSquare();
        }

        void SideStreet(string name, bool along, float at, float width, float from, float to, (float x, float half)[] gaps, float every)
        {
            foreach (int side in new[] { -1, 1 })
                for (float u0 = from + 7; u0 < to - 7; u0 += 62)
                {
                    float u1 = Mathf.Min(u0 + 62, to - 7), edge = at + side * width / 2, a = u0; int s = side; float cu = (u0 + u1) / 2; var c = along ? V(cu, 0, edge) : V(edge, 0, cu); var o = along ? V(0, 0, s) : V(s, 0, 0);
                    var open = new List<(float, float)>(); foreach (var (x, h) in gaps) open.Add((x - h, x + h));
                    // A gap at every front path, a lamp every so often.
                    foreach (var p in pinePaths) if (along && Mathf.Abs(p.y - edge) < 9 && p.x > u0 - 2 && p.x < u1 + 2) open.Add((p.x - 1.1f, p.x + 1.1f));
                    foreach (var g in Basement.All)
                    {
                        // Garages whose ramp starts at this side of the street, whichever way the street runs.
                        if (g.Far || along != Mathf.Abs(Mathf.DeltaAngle(g.Yaw, 0)) % 180 < 1) continue;
                        var mouth = g.World(g.RampX, 0, 0); if (Mathf.Abs((along ? mouth.z : mouth.x) - edge) < 9) { float m = along ? mouth.x : mouth.z; open.Add((m - g.Wall - 0.8f, m + g.Wall + 0.8f)); }
                    }
                    var b = StreetPart(c, 31, name, (k, snow, lit) =>
                    {
                        Bank(snow, a - cu, u1 - cu, cu, open, u => along ? V(u, 0, -s * 0.05f) : V(-s * 0.05f, 0, u), o, 0.5f, 1.05f, (int)(u0 * 2 + at) + s);
                        if (s < 0 == along) for (float u = Mathf.Ceil(a / every) * every; u < u1; u += every) if (!open.Exists(q => u > q.Item1 - 1 && u < q.Item2 + 1)) { var p = along ? V(u - cu, 0.03f, s * 1.25f) : V(s * 1.25f, 0.03f, u - cu); PineLamp(k, p, -o, (int)Mathf.Abs(u) % 6); var w = c + p; Solids.Add(new Rect(w.x - 0.2f, w.z - 0.2f, 0.4f, 0.4f)); }
                    });
                }
        }
        /// Where front paths meet the street, so the plow's bank leaves them open.
        readonly List<Vector2> pinePaths = new List<Vector2>();

        /// The bank a plow leaves: steep and broken toward the road, soft away from it.
        static void Bank(SnowPile snow, float u0, float u1, float world, List<(float a, float b)> open, Func<float, Vector3> at, Vector3 away, float tall, float wide, int seed)
        {
            const float step = 0.55f; float start = float.NaN;
            void Run(float a, float b)
            {
                int n = Mathf.CeilToInt((b - a) / step) + 1; if (n < 3) return;
                snow.Sheet(n, 6, (i, j) =>
                {
                    float u = Mathf.Lerp(a, b, i / (n - 1f)), w = u + world, end = Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / 2f), p = Mathf.PerlinNoise(w * 0.35f, seed * 0.13f), q = Mathf.PerlinNoise(w * 1.7f, seed * 0.29f);
                    float h = tall * end * (0.45f + p * 0.8f + q * 0.25f); float[] v = { 0, 0.12f, 0.32f, 0.55f, 0.8f, 1 }, y = { 0, 0.62f, 1, 0.86f, 0.35f, 0 };
                    return at(u) + away * ((v[j] - 0.15f) * wide * (0.8f + p * 0.4f) * (0.5f + 0.5f * end)) + Vector3.up * (0.02f + h * y[j] + (j == 2 || j == 1 ? 0.06f * (q - 0.5f) : 0));
                }, Vector3.up);
            }
            for (float u = u0; u < u1 + step; u += step)
            {
                bool shut = u < u1 && !open.Exists(o => u + world > o.a && u + world < o.b);
                if (shut && float.IsNaN(start)) start = u;
                if (!shut && !float.IsNaN(start)) { Run(start, Mathf.Min(u, u1)); start = float.NaN; }
            }
        }

        /// An iron lamp with two lanterns on scrolled arms, a cap of snow on each. dress: 0 to 5, for its Christmas trim.
        void PineLamp(Kit k, Vector3 at, Vector3 toRoad, int dress = -1)
        {
            k.Beside(t => PocketPet.Pole.Stand(t, "pine" + dress, at, Quaternion.LookRotation(toRoad), 5.8f, Vector3.right, LampGlows, (post, bulb, glare) =>
            {
                var up = Vector3.up; var glass = Shapes.Glow(Shapes.Hex("#FFDCA0"));
                post.Cyl(PineIron, Vector3.zero, 0.2f, 0.18f, 10); post.Cyl(PineIron, up * 0.18f, 0.14f, 0.55f, 10, true, 0.5f, 0.09f); post.Cyl(PineIron, up * 0.73f, 0.11f, 0.05f, 10); post.Cyl(PineIron, up * 0.78f, 0.075f, 4.9f, 8, true, 0.5f, 0.05f); post.Dome(PineIron, up * 5.68f, 0.09f, 0.16f, 8, 3);
                foreach (int e in new[] { -1, 1 })
                {
                    for (int i = 0; i < 4; i++) post.Tube(PineIron, PineArm(e, i / 4f), PineArm(e, (i + 1) / 4f), 0.025f, 5, false);
                    var h = PineArm(e, 1); post.Cyl(PineIron, h - up * 0.1f, 0.18f, 0.16f, 8, true, 0.5f, 0.04f); post.Cyl(Pt("#EFE3C4", 0.6f), h - up * 0.46f, 0.09f, 0.36f, 8, true, 0.5f, 0.15f); bulb.Cyl(glass, h - up * 0.465f, 0.093f, 0.365f, 8, true, 0.5f, 0.154f); post.Cyl(PineIron, h - up * 0.52f, 0.11f, 0.06f, 8);
                }
                const float r = 5.2f; var g = V(0, 0.12f, 1.6f); glare.Quad(LampPool, g + V(-r, 0, -r), g + V(-r, 0, r), g + V(r, 0, r), g + V(r, 0, -r), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                if (dress >= 0) LampDress(post, Vector3.zero, Vector3.forward, dress);
            }, whole =>
            {
                var snow = new SnowPile(); foreach (int e in new[] { -1, 1 }) snow.Heap(PineArm(e, 1) - V(0, 0.02f, 0), 0.19f, 0.13f, 1, 0, 8, 4, 0);
                snow.Build(whole, PineSnow, "Snow");
            }));
        }

        static Vector3 PineArm(int e, float t) => V(e * 0.62f * t, 4.0f + 0.34f * Mathf.Sin(t * Mathf.PI), 0);

        /// Fir wound up the post, a bow, and a cloth banner on some.
        static void LampDress(Kit n, Vector3 c, Vector3 toRoad, int seed)
        {
            for (int i = 0; i < 38; i++)
            {
                float t = i / 38f, a = t * 5 * Mathf.PI * 2; var p = c + V(Mathf.Cos(a) * 0.1f, 1.2f + t * 2.6f, Mathf.Sin(a) * 0.1f);
                n.Box(Pt(i % 2 == 0 ? "#2A5236" : "#3B6843", 0.1f), p, V(0.17f, 0.1f, 0.09f), Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 20 + i * 23 % 30), Vector2.one, true, true); if (i % 3 == 0) n.Dome(PineWarm, p + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.07f, 0.022f, 0.025f, 5, 2);
            }
            var q = Quaternion.LookRotation(-toRoad); var red = Pt("#B3202A", 0.35f); var b = c + V(0, 3.95f, 0) + toRoad * 0.12f;
            foreach (int e in new[] { -1, 1 }) { n.Box(red, b + q * V(e * 0.16f, 0.02f, 0), V(0.3f, 0.18f, 0.05f), q * Quaternion.Euler(0, 0, e * 20), Vector2.one, true, true); n.Box(red, b + q * V(e * 0.08f, -0.3f, 0), V(0.09f, 0.42f, 0.02f), q * Quaternion.Euler(0, 0, e * 12), Vector2.one, true, true); }
            if (seed % 2 != 0) return;
            string[] c1 = { "#24457A", "#2F5D4A", "#7A2430" }; var cloth = Sf("weave", c1[seed / 2 % 3]); var o = toRoad;
            foreach (var y in new[] { 3.45f, 2.05f }) n.Tube(PineIron, c + V(0, y, 0), c + V(0, y, 0) + o * 0.72f, 0.016f, 5); var m = c + V(0, 2.75f, 0) + o * 0.42f; var bq = Quaternion.LookRotation(Vector3.Cross(o, Vector3.up));
            n.Box(cloth, m, V(0.56f, 1.36f, 0.015f), bq, Vector2.one, true, true);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var z = bq * V(0, 0, e * 0.011f); n.Tri(Pt("#F4F0E4", 0.2f), m + z + bq * V(-0.19f + i * 0.045f, -0.32f + i * 0.26f, 0), m + z + V(0, 0.02f + i * 0.26f, 0), m + z + bq * V(0.19f - i * 0.045f, -0.32f + i * 0.26f, 0), Vector2.zero, Vector2.up, Vector2.one); n.Tri(Pt("#F4F0E4", 0.2f), m + z + bq * V(0.19f - i * 0.045f, -0.32f + i * 0.26f, 0), m + z + V(0, 0.02f + i * 0.26f, 0), m + z + bq * V(-0.19f + i * 0.045f, -0.32f + i * 0.26f, 0), Vector2.zero, Vector2.up, Vector2.one); }
        }

        /// Bulbs that hang from a lamp, and come down with it.
        static void LampString(Kit k, Vector3 a, Vector3 b, float sag, int seed) => k.Beside(t => PoleString.Hang(t, a, b, own => Bulbs(own, a, b, sag, seed)));

        /// A string of warm bulbs, sagging.
        static void Bulbs(Kit k, Vector3 a, Vector3 b, float sag, int seed)
        {
            var wire = Pt("#1D1E20", 0.3f); int n = Mathf.RoundToInt((b - a).magnitude / 0.85f); var last = a;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n; var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); k.Tube(wire, last, p, 0.012f, 3, false); last = p;
                if (i < n) { k.Cyl(wire, p - V(0, 0.07f, 0), 0.025f, 0.07f, 5, false); k.Cyl(PineWarm, p - V(0, 0.12f, 0), 0.05f, 0.05f, 6, false, 0.5f, 0.03f); k.Cyl(PineWarm, p - V(0, 0.17f, 0), 0.02f, 0.05f, 6, true, 0.5f, 0.05f); }
            }
        }

        /// Street furniture, by turns: a log bench, a fir tub, a bin, a news box pair, a sled rack, a hydrant.
        static void StreetThing(Kit n, Vector3 at, float yaw, int kind)
        {
            var p = new Pen(n, at.x, at.z, yaw, at.y); var wood = Surf.Get("timber", "#8A5F3E", 0.7f);
            switch (kind)
            {
                case 0: case 3: LogBench(p); break;
                case 1: case 4: FirTub(n, at, kind); break;
                case 2: TrashCan(n, at); n.Dome(PineSnow, at + V(0, 1.02f, 0), 0.26f, 0.1f, 10, 3); break;
                default: Hydrant(n, at, 1); n.Dome(PineSnow, at + V(0, 0.74f, 0), 0.13f, 0.08f, 8, 3); break;
            }
        }

        static void LogBench(Pen p)
        {
            var bark = Surf.Get("timber", "#6B4C34", 0.7f); var seat = Surf.Get("timber", "#B58A5A", 0.6f);
            foreach (int e in new[] { -1, 1 }) { p.Tube(bark, V(e * 0.7f, 0.17f, -0.28f), V(e * 0.7f, 0.17f, 0.28f), 0.17f, 9); p.Tube(bark, V(e * 0.72f, 0.36f, 0.22f), V(e * 0.72f, 0.95f, 0.32f), 0.055f, 7); }
            p.Box(seat, 0, 0.41f, 0, 1.9f, 0.1f, 0.44f, true); p.Tube(seat, V(-0.95f, 0.72f, 0.24f), V(0.95f, 0.72f, 0.24f), 0.06f, 7); p.Tube(seat, V(-0.95f, 0.92f, 0.28f), V(0.95f, 0.92f, 0.28f), 0.06f, 7);
            p.Box(PineSnow, 0.45f, 0.48f, 0.05f, 0.8f, 0.07f, 0.3f); p.Box(PineSnow, -0.1f, 1.0f, 0.28f, 1.3f, 0.06f, 0.09f);
        }

        /// A half barrel with a small lit fir in it.
        static void FirTub(Kit n, Vector3 at, int seed)
        {
            n.Cyl(Surf.Get("timber", "#8A5F3E", 1), at, 0.3f, 0.42f, 14, true, 0.5f, 0.36f); n.Ring(PineIron, at + V(0, 0.08f, 0), 0.315f, 0.05f, 14); n.Ring(PineIron, at + V(0, 0.32f, 0), 0.352f, 0.05f, 14); n.Dome(PineSnow, at + V(0, 0.41f, 0), 0.33f, 0.08f, 12, 3);
            Fir(n, n, at + V(0, 0.42f, 0), 1.55f, 0.5f, seed, 7, 0.8f);
            for (int i = 0; i < 16; i++) { float t = i / 16f, a = i * 2.4f; n.Dome(PineWarm, at + V(Mathf.Cos(a) * 0.44f * (1 - t), 0.68f + t * 1.15f, Mathf.Sin(a) * 0.44f * (1 - t)), 0.025f, 0.03f, 5, 2); }
        }

        static readonly string[] FirGreens = { "#2C5238", "#355F42", "#274A34" };

        /// A fir made of drooping boughs in whorls, snow lying along each one.
        static void Fir(Kit green, Kit white, Vector3 at, float tall, float wide, int seed, int whorls, float snow, bool plain = false)
        {
            seed &= 0xffffff;       // small enough that adding to it below never runs over into minus
            var white1 = plain ? Pt("#F1F5FA", 0.1f) : PineSnow;
            green.Cyl(plain ? Pt("#54402F", 0.1f) : Surf.Get("timber", "#54402F", 1), at, wide * 0.09f, tall * 0.9f, 6, false, 0.5f, 0.01f);
            for (int w = 0; w < whorls; w++)
            {
                float t = w / (float)whorls, y = tall * (0.1f + 0.86f * t), r = wide * Mathf.Pow(1 - t, 0.82f) * (0.92f + 0.16f * ((w * 7 + seed) % 5) / 5f) + 0.03f, drop = r * (0.34f + 0.1f * t); int n = Mathf.Max(5, Mathf.RoundToInt(10 - t * 4)); var m = Pt(FirGreens[(w + seed) % 3], 0.08f);
                for (int b = 0; b < n; b++)
                {
                    float a = (b + (w % 2) * 0.5f + 0.18f * Mathf.Sin(b * 5.1f + w * 3 + seed)) * Mathf.PI * 2 / n, rr = r * (0.86f + 0.24f * ((b * 3 + w * 5 + seed) % 4) / 4f); var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-o.z, 0, o.x); float half = Mathf.PI * rr / n * 1.12f;
                    // The bough: a ridge out from the trunk with a skirt falling each side, narrowing to the tip.
                    Vector3 R(float u, float side, float lift) => at + o * (rr * u) + s * (side * half * (u < 0.62f ? 0.35f + u * 1.05f : (1 - u) * 2.63f)) + Vector3.up * (y - drop * u * u - Mathf.Abs(side) * rr * 0.16f + lift);
                    float[] us = { 0.04f, 0.4f, 0.68f, 1 };
                    for (int i = 0; i < 3; i++) foreach (int e in new[] { -1, 1 })
                    {
                        var p0 = R(us[i], 0, 0); var p1 = R(us[i + 1], 0, 0); var q0 = R(us[i], e, 0); var q1 = R(us[i + 1] - (i < 2 ? 0.07f : 0), e, i == 2 ? 0 : -0.03f * rr);
                        if (e > 0) green.Quad(m, q0, p0, p1, q1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else green.Quad(m, p0, q0, q1, p1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        if (i > 0 && snow > 0 && (b * 5 + w * 3 + seed) % 10 < snow * 10)
                        {
                            float k = 0.62f, l = 0.015f + rr * 0.05f; var a0 = R(us[i], 0, l); var a1 = R(Mathf.Min(us[i + 1], 0.93f), 0, l); var b0 = R(us[i], e * k, l * 0.3f); var b1 = R(Mathf.Min(us[i + 1], 0.93f), e * k, l * 0.3f);
                            if (e > 0) white.Quad(white1, b0, a0, a1, b1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else white.Quad(white1, a0, b0, b1, a1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        }
                    }
                }
            }
            white.Cyl(white1, at + V(0, tall * 0.9f, 0), wide * 0.09f, tall * 0.1f, 6, false, 0.5f, 0.005f);
        }

        // ---------- The square ----------

        void TownSquare()
        {
            var r = PineSquare; var c = V(r.center.x, 0, r.center.y); float hx = r.width / 2, hz = r.height / 2; var tree = V(0, 0, -1.5f); var bandstand = V(-16.5f, 0, -4.5f);
            var b = StreetPart(c, 28, "Town square", (k, snow, lit) =>
            {
                // Cleared stone from the street to the tree, all round it, and out to the bandstand and the cocoa cart.
                var slab = Sf("slabs", "#A29C92"); k.Ground(slab, Rect.MinMaxRect(-4, 4, 4, hz), 0.035f); k.Disc(slab, tree + V(0, 0.036f, 0), 8.6f, 40); k.Ground(slab, Rect.MinMaxRect(-14, tree.z - 1.4f, 14, tree.z + 1.4f), 0.034f); k.Disc(slab, V(17.5f, 0.035f, 0), 4.6f, 28); k.Disc(slab, V(bandstand.x, 0.034f, bandstand.z), 5.2f, 28);
                // Low stone edge and drifts round the lawn.
                foreach (int e in new[] { -1, 1 })
                {
                    k.Block(PineRubble, V(e * (hx + 4) / 2, 0, hz - 0.35f), V(hx - 4.4f, 0.55f, 0.45f)); k.Block(PineCap, V(e * (hx + 4) / 2, 0.55f, hz - 0.35f), V(hx - 4.3f, 0.08f, 0.55f)); k.Block(PineRubble, V(e * 4.4f, 0, hz - 0.35f), V(0.75f, 1.25f, 0.75f)); k.Block(PineCap, V(e * 4.4f, 1.25f, hz - 0.35f), V(0.9f, 0.1f, 0.9f)); snow.Heap(V(e * 4.4f, 1.34f, hz - 0.35f), 0.42f, 0.2f);
                    float e1 = e; snow.Sheet(26, 5, (i, j) => { float u = i / 25f, a = (j / 4f - 0.5f) * Mathf.PI; return V(e1 * Mathf.Lerp(4.9f, hx, u), 0.62f + 0.17f * Mathf.Cos(a) * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(u * Mathf.PI))) * (0.7f + 0.6f * Mathf.PerlinNoise(u * 9, e1 + 2)), hz - 0.35f + 0.29f * Mathf.Sin(a)); }, Vector3.up);
                    Solids.Add(Rect.MinMaxRect(c.x + Mathf.Min(e * 4.0f, e * hx), c.z + hz - 0.65f, c.x + Mathf.Max(e * 4.0f, e * hx), c.z + hz - 0.05f));
                    for (int i = 0; i < 7; i++) snow.Heap(V(e * (6 + i * 3.1f), 0, i % 2 * 1.4f + 8.4f), 1.5f + i % 3 * 0.5f, 0.3f + i % 2 * 0.14f, 0.6f, i * 40, 14, 5);
                }
                // The tree in a stone ring.
                k.Ring(PineRubble, tree, 2.0f, 0.62f, 32); k.Ring(PineRubble, tree, 1.6f, 0.62f, 32, 0, 360, true); k.Disc(PineCap, tree + V(0, 0.63f, 0), 2.08f, 32); snow.Heap(tree + V(0, 0.62f, 0), 1.75f, 0.32f, 1, 0, 20, 5, 0.05f); Solids.Add(new Rect(c.x + tree.x - 1.9f, c.z + tree.z - 1.9f, 3.8f, 3.8f));
                var green = new Kit(); Fir(k, k, tree + V(0, 0.7f, 0), 13.5f, 3.9f, 3, 22, 0.45f);
                string[] hue = { "#FFD79A", "#FF5F4F", "#FFD79A", "#5FCB74", "#FFD79A", "#5FA8FF", "#FFD79A", "#FFB94A" };
                for (int i = 0; i < 520; i++) { float t = Mathf.Pow(i / 520f, 0.82f), a = i * 0.285f, rr = 3.75f * Mathf.Pow(1 - t, 0.85f) + 0.05f; var p = tree + V(Mathf.Cos(a) * rr, 0.7f + 13.5f * (0.1f + 0.86f * t) - rr * 0.26f, Mathf.Sin(a) * rr); k.Dome(Shapes.Glow(Shapes.Hex(hue[i % 8])), p, 0.065f, 0.08f, 5, 2); }
                for (int i = 0; i < 90; i++) { float t = Mathf.Pow(i / 90f, 0.8f), a = i * 2.39996f, rr = 3.95f * Mathf.Pow(1 - t, 0.85f); var p = tree + V(Mathf.Cos(a) * rr, 0.62f + 13.5f * (0.08f + 0.86f * t) - rr * 0.33f, Mathf.Sin(a) * rr); var m = Pt(new[] { "#C4222C", "#D9B24A", "#E8E6E0", "#2C5DA8" }[i % 4], 0.85f); k.Dome(m, p, 0.16f, 0.16f, 9, 3); k.Cyl(m, p - V(0, 0.15f, 0), 0.05f, 0.15f, 9, true, 0.5f, 0.16f); }
                // The star.
                var top = tree + V(0, 14.75f, 0); var gold = Shapes.Glow(Shapes.Hex("#FFE08A")); foreach (int f in new[] { 0, 1 }) for (int i = 0; i < 10; i++) { Vector3 S(int j) { float a = j * Mathf.PI / 5, q = j % 2 == 0 ? 0.75f : 0.3f; return top + Quaternion.Euler(0, f * 90, 0) * V(Mathf.Sin(a) * q, Mathf.Cos(a) * q, 0); } var d = Quaternion.Euler(0, f * 90, 0) * V(0, 0, 0.16f); k.Tri(gold, top - d, S(i), S(i + 1), Vector2.zero, Vector2.up, Vector2.one); k.Tri(gold, top + d, S(i + 1), S(i), Vector2.zero, Vector2.up, Vector2.one); }
                // Bulbs out from the tree to poles round the square.
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; var p = tree + V(Mathf.Cos(a) * 9.4f, 0, Mathf.Sin(a) * 9.4f); PineLamp(k, p, (tree - p).normalized); LampString(k, p + V(0, 5.5f, 0), tree + V(0, 9.5f, 0) + (p - tree).normalized * 1.5f, 1.2f, i); Solids.Add(new Rect(c.x + p.x - 0.2f, c.z + p.z - 0.2f, 0.4f, 0.4f)); }
                Bandstand(k, snow, bandstand); Solids.Add(new Rect(c.x + bandstand.x - 3.2f, c.z + bandstand.z - 3.2f, 6.4f, 6.4f));
                CocoaHut(k, snow, V(18.5f, 0, 5.2f)); Solids.Add(new Rect(c.x + 18.5f - 1.7f, c.z + 5.2f - 1.2f, 3.4f, 2.4f));
                // Firs along the back.
                for (int i = 0; i < 9; i++) { float x = -hx + 2.5f + i * (2 * hx - 5) / 8, z = -hz + 2.2f + i % 2 * 2.4f, h = 7 + i * 5 % 4 * 1.3f; Fir(k, k, V(x, 0, z), h, h * 0.27f, i, 12, 0.7f); snow.Heap(V(x, 0, z), 1.5f, 0.3f); Solids.Add(new Rect(c.x + x - 0.5f, c.z + z - 0.5f, 1, 1)); }
            });
            b.Parts.Add(n =>
            {
                // Fire pits with log seats, benches round the tree, a sleigh, parcels.
                foreach (var at in new[] { V(17.5f, 0.035f, -1.2f), V(-7.5f, 0.035f, 9.6f) }) FirePit(n, at);
                for (int i = 0; i < 6; i++) { float a = (i * 60 + 30) * Mathf.Deg2Rad; var p = tree + V(Mathf.Cos(a) * 5.4f, 0.036f, Mathf.Sin(a) * 5.4f); LogBench(new Pen(n, p.x, p.z, -a * Mathf.Rad2Deg + 270, p.y)); }
                Sleigh(n, V(9.5f, 0.03f, 8.8f), 200); string[] wrap = { "#B3202A", "#24457A", "#2F6B4F", "#D9B24A", "#E8E2D4" };
                for (int i = 0; i < 14; i++) { float a = i * 0.449f; float s = 0.3f + i % 3 * 0.12f; var p = tree + V(Mathf.Cos(a) * 2.55f, 0.036f + s / 2, Mathf.Sin(a) * 2.55f); n.Box(Pt(wrap[i % 5], 0.4f), p, V(s * 1.2f, s, s), i * 33, 0.5f); n.Box(Pt(wrap[(i + 3) % 5], 0.5f), p, V(s * 1.22f, s * 1.02f, 0.06f), i * 33, 0.5f); n.Box(Pt(wrap[(i + 3) % 5], 0.5f), p, V(0.06f, s * 1.02f, s * 1.02f), i * 33, 0.5f); }
                SnowMan(n, V(-12, 0.02f, 8.5f), 0, 2); SnowMan(n, V(-13.6f, 0.02f, 8.9f), 25, 5); CarvedBear(n, V(6.2f, 0, 12.6f), 0, "#6B4830", 1.35f); CarvedBear(n, V(-6.2f, 0, 12.6f), 0, "#4A3324", 1.35f);
            });
            b.Signs.Add(t => { foreach (int e in new[] { -1, 1 }) Letters(t, V(e * 9, 0.32f, hz - 0.11f), e < 0 ? "TOWN SQUARE" : "PINECREST · 1889", Shapes.Hex("#2B2621"), 4, 0.34f, 180); Letters(t, V(18.5f, 2.62f, 6.75f), "HOT COCOA", Shapes.Hex("#FBF0D8"), 2.6f, 0.4f, 180); });
        }

        static void Bandstand(Kit k, SnowPile snow, Vector3 c)
        {
            var white = Surf.Get("timber", "#EFE8D8", 0.6f); var deck = Surf.Get("planks", "#8A6A4C"); const float R = 3.0f, D = 0.7f;
            Vector3 P(int i, float r, float y) { float a = (i + 0.5f) * Mathf.PI / 4; return c + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            k.Cyl(PineRubble, c, R * 1.02f, D - 0.08f, 8, false); k.Cyl(deck, c + V(0, D - 0.08f, 0), R * 1.08f, 0.08f, 8);
            for (int i = 0; i < 8; i++)
            {
                k.Tube(white, P(i, R, D), P(i, R, D + 2.7f), 0.09f, 8); k.Tube(white, P(i, R, D + 2.7f), P(i + 1, R, D + 2.7f), 0.08f, 6); var a = P(i, R, 0); var b = P(i + 1, R, 0); bool gate = i == 0;
                // Curved brackets, rails and turned balusters; one side left open for the steps.
                foreach (var (p, q) in new[] { (a, b), (b, a) }) k.Tube(white, p + V(0, D + 2.15f, 0), Vector3.Lerp(p, q, 0.24f) + V(0, D + 2.66f, 0), 0.04f, 5);
                if (!gate) { foreach (var y in new[] { 0.15f, 0.9f }) k.Tube(white, a + V(0, D + y, 0), b + V(0, D + y, 0), 0.035f, 5); for (int j = 1; j < 9; j++) { var p = Vector3.Lerp(a, b, j / 9f); k.Tube(white, p + V(0, D + 0.15f, 0), p + V(0, D + 0.9f, 0), 0.02f, 4, false); } }
                var roof = Surf.Get("shingle", "#3F5E4C"); k.Tri(roof, P(i + 1, R * 1.2f, D + 2.75f), P(i, 0.35f, D + 4.4f), P(i, R * 1.2f, D + 2.75f), V2(0, 0), V2(0.5f, 1.4f), V2(1.2f, 0)); k.Tri(white, P(i, R * 1.2f, D + 2.75f), c + V(0, D + 2.75f, 0), P(i + 1, R * 1.2f, D + 2.75f), Vector2.zero, Vector2.up, Vector2.one);
                k.Tube(white, P(i, R * 1.2f, D + 2.75f), P(i + 1, R * 1.2f, D + 2.75f), 0.07f, 5, false); Bulbs(k, P(i, R * 1.2f, D + 2.7f), P(i + 1, R * 1.2f, D + 2.7f), 0.2f, i); int ii = i;
                snow.Sheet(6, 5, (u, v) => { float t = v / 4f, w = u / 5f, r = Mathf.Lerp(R * 1.2f, 0.5f, t), h = Mathf.Lerp(D + 2.8f, D + 4.35f, t); return Vector3.Lerp(P(ii, r, h), P(ii + 1, r, h), w) + V(0, 0.2f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI / 2)), 0.7f) + 0.02f, 0); }, Vector3.up);
            }
            k.Cyl(white, c + V(0, D + 4.2f, 0), 0.45f, 0.5f, 8); k.Cyl(PineIron, c + V(0, D + 4.7f, 0), 0.55f, 0.7f, 8, false, 0.5f, 0.02f); snow.Heap(c + V(0, D + 4.75f, 0), 0.5f, 0.3f);
            var mid = (P(0, R, 0) + P(1, R, 0)) / 2; var o = (mid - c).normalized; for (int s = 0; s < 3; s++) k.Box(deck, mid + o * (0.2f + s * 0.3f) + V(0, D - 0.12f - s * 0.22f, 0), V(1.9f, 0.1f, 0.34f), Quaternion.LookRotation(o), Vector2.one * 0.5f, true, true);
        }
        static Vector2 V2(float x, float y) => new Vector2(x, y);

        /// A little log hut that sells cocoa over a counter; it faces the street.
        static void CocoaHut(Kit k, SnowPile snow, Vector3 c)
        {
            var log = Surf.Get("timber", "#8C5E3C", 0.5f); var wood = Surf.Get("timber", "#6B4830", 0.8f); var red = Sf("weave", "#B3202A"); var cream = Sf("weave", "#F1E8D4");
            for (int i = 0; i < 4; i++) { float y = 0.17f + i * 0.28f; k.Tube(log, c + V(-1.6f, y, 1.1f), c + V(1.6f, y, 1.1f), 0.15f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(log, c + V(e * 1.5f, y + 0.1f, -1.2f), c + V(e * 1.5f, y + 0.1f, 1.2f), 0.15f, 8); }
            for (int i = 0; i < 9; i++) k.Tube(log, c + V(-1.6f, 0.17f + i * 0.28f, -1.1f), c + V(1.6f, 0.17f + i * 0.28f, -1.1f), 0.15f, 8);
            k.Box(wood, c + V(0, 1.2f, 1.2f), V(3.3f, 0.08f, 0.6f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(wood, c + V(e * 1.5f, 1.1f, f * 1.1f), c + V(e * 1.5f, 2.5f, f * 1.1f), 0.09f, 8);
            k.Gable(Surf.Get("shingle", "#8B2E2A"), Surf.Get("boards", "#7A5236"), c + V(0, 2.5f, 0), 3.2f, 2.4f, 0.95f, 0, 0.35f);
            foreach (int e in new[] { -1, 1 }) { int ee = e; snow.Sheet(12, 5, (i, j) => { float u = i / 11f, t = j / 4f; return c + V(Mathf.Lerp(-1.95f, 1.95f, u), 3.5f - t * 1.2f + 0.2f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(u * Mathf.PI)), 0.3f) * (j == 4 ? 0.1f : 1), ee * t * 1.6f); }, Vector3.up); }
            for (int i = 0; i < 12; i++) { float x = -1.65f + i * 0.3f; k.Quad(i % 2 == 0 ? red : cream, c + V(x + 0.3f, 2.12f, 2.05f), c + V(x + 0.3f, 2.5f, 1.2f), c + V(x, 2.5f, 1.2f), c + V(x, 2.12f, 2.05f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            k.Box(Surf.Get("timber", "#7A2E22"), c + V(0, 2.62f, 1.48f), V(2.9f, 0.5f, 0.08f), 0, 0.5f, true, true);
            var copper = Surf.Get("brushed", "#C27A48") ?? Pt("#C27A48", 0.8f); foreach (var x in new[] { -0.9f, -0.3f }) { k.Cyl(copper, c + V(x, 1.24f, 1.0f), 0.2f, 0.45f, 14); k.Dome(copper, c + V(x, 1.69f, 1.0f), 0.2f, 0.12f, 14, 3); k.Tube(copper, c + V(x, 1.32f, 1.2f), c + V(x, 1.28f, 1.32f), 0.02f, 5); }
            for (int i = 0; i < 9; i++) { var p = c + V(0.3f + i % 5 * 0.2f, 1.24f, 1.15f + i / 5 * 0.18f); k.Cyl(Pt(i % 2 == 0 ? "#B3202A" : "#F1E8D4", 0.5f), p, 0.045f, 0.11f, 8, false, 0.5f, 0.055f); k.Dome(PineSnow, p + V(0, 0.1f, 0), 0.052f, 0.05f, 7, 2); }
            k.Box(Shapes.Glow(Shapes.Hex("#FFD79A")), c + V(0, 2.4f, 0), V(0.5f, 0.05f, 0.5f), 0, 0.5f, true, true); Bulbs(k, c + V(-1.7f, 2.5f, 1.62f), c + V(1.7f, 2.5f, 1.62f), 0.15f, 2);
        }

        static void FirePit(Kit n, Vector3 at)
        {
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; n.Box(PineRubble, at + V(Mathf.Cos(a) * 0.72f, 0.2f, Mathf.Sin(a) * 0.72f), V(0.3f, 0.4f, 0.38f), Quaternion.Euler(0, -a * Mathf.Rad2Deg, i * 37 % 9 - 4), Vector2.one * 0.5f, true, true); }
            n.Disc(Pt("#1B1716"), at + V(0, 0.12f, 0), 0.62f, 12); for (int i = 0; i < 5; i++) { float a = i * 1.257f; n.Tube(Surf.Get("timber", "#3A2A20"), at + V(Mathf.Cos(a) * 0.42f, 0.15f, Mathf.Sin(a) * 0.42f), at + V(-Mathf.Cos(a) * 0.05f, 0.55f, -Mathf.Sin(a) * 0.05f), 0.06f, 6); }
            for (int i = 0; i < 7; i++) { float a = i * 0.9f, r = i == 0 ? 0 : 0.2f; n.Cyl(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FF8A2E" : "#FFC45A")), at + V(Mathf.Cos(a) * r, 0.2f, Mathf.Sin(a) * r), 0.13f, 0.75f - r - i % 3 * 0.12f, 6, false, 0.5f, 0.01f); }
            for (int i = 0; i < 4; i++) { float a = (i * 90 + 20) * Mathf.Deg2Rad; var p = at + V(Mathf.Cos(a) * 1.9f, 0, Mathf.Sin(a) * 1.9f); var s = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.75f; n.Tube(Surf.Get("timber", "#6B4C34", 0.7f), p - s + V(0, 0.22f, 0), p + s + V(0, 0.22f, 0), 0.22f, 10); n.Box(Sf("weave", i % 2 == 0 ? "#B3202A" : "#24457A"), p + V(0, 0.445f, 0), V(0.5f, 0.02f, 0.4f), Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90, 0), Vector2.one, true, true); }
        }

        /// An old painted sleigh, for pictures.
        static void Sleigh(Kit n, Vector3 at, float yaw)
        {
            var p = new Pen(n, at.x, at.z, yaw, at.y); var red = Pt("#A81E28", 0.7f); var gold = Pt("#D9B24A", 0.8f); var seat = Sf("leather", "#5A2A1E");
            foreach (int e in new[] { -1, 1 })
            {
                p.Tube(gold, V(e * 0.6f, 0.05f, -1.4f), V(e * 0.6f, 0.05f, 1.0f), 0.035f, 6); for (int i = 0; i < 7; i++) { float a = i * 0.42f, b = a + 0.42f; p.Tube(gold, V(e * 0.6f, 0.45f - 0.4f * Mathf.Cos(a), 1.0f + 0.4f * Mathf.Sin(a)), V(e * 0.6f, 0.45f - 0.4f * Mathf.Cos(b), 1.0f + 0.4f * Mathf.Sin(b)), 0.035f, 6); }
                foreach (var z in new[] { -1.0f, 0, 0.8f }) p.Tube(gold, V(e * 0.6f, 0.05f, z), V(e * 0.52f, 0.45f, z), 0.03f, 5);
                p.Box(red, e * 0.62f, 0.72f, -0.55f, 0.05f, 0.6f, 1.2f, true); p.Box(red, e * 0.62f, 0.6f, 0.45f, 0.05f, 0.34f, 0.9f, true); p.Box(gold, e * 0.62f, 1.03f, -0.55f, 0.07f, 0.04f, 1.24f, true); p.Box(gold, e * 0.62f, 0.78f, 0.45f, 0.07f, 0.04f, 0.92f, true);
            }
            p.Box(red, 0, 0.45f, -0.1f, 1.22f, 0.06f, 2.0f, true); n.Box(red, p.P(0, 0.9f, -1.2f), V(1.28f, 1.05f, 0.06f), p.Turn * Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f, true, true); n.Box(red, p.P(0, 0.72f, 1.0f), V(1.28f, 0.6f, 0.06f), p.Turn * Quaternion.Euler(24, 0, 0), Vector2.one * 0.5f, true, true);
            p.Box(seat, 0, 0.7f, -0.8f, 1.12f, 0.18f, 0.55f, true); n.Box(seat, p.P(0, 1.02f, -1.1f), V(1.12f, 0.6f, 0.12f), p.Turn * Quaternion.Euler(-14, 0, 0), Vector2.one * 0.5f, true, true); p.Box(Sf("weave", "#2F5D4A"), 0.2f, 0.81f, -0.75f, 0.6f, 0.05f, 0.6f, true); p.Box(PineSnow, 0, 0.5f, 0.55f, 1.1f, 0.06f, 0.7f);
        }
    }
}
