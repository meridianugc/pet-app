using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest outside the streets, in full detail: the lake shore and dock, the ice rink, the hot
    /// springs, Glamp Hollow's domes, the sawmill, the festival ice, the campground, the fire lookout
    /// and the mine. The places and how you use them are laid out in TownPinecrest*.cs.
    public partial class Town
    {
        static readonly Material PineRock = Surf.Get("concrete", "#6F6B66", 0.6f, false, 1.5f);
        static Material Hewn => Surf.Get("timber", "#7A5236", 0.7f);

        /// Builds one place from three kits: shapes, snow, and lights that are on at night.
        PineBlock Place(Vector3 at, float reach, string name, Action<Kit, SnowPile, Kit> shell, Action<Kit> near = null) { var b = StreetPart(at, reach, name, shell); if (near != null) b.Parts.Add(near); if (parcel == null) Sightline.Add(b.G.gameObject); return b; }

        /// A lump of rock: smooth-lit, uneven, sunk a little in the ground.
        static void Crag(SnowPile s, Vector3 at, float r, float h, int seed, int sides = 11, int rings = 6)
        {
            s.Sheet(sides + 1, rings, (i, j) =>
            {
                float a = (i % sides) * Mathf.PI * 2 / sides, t = j / (rings - 1f), n = 0.72f + 0.55f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.4f + seed * 3.7f, Mathf.Sin(a) * 1.4f + t * 2.1f + seed);
                float c = Mathf.Pow(Mathf.Max(0, Mathf.Cos(t * Mathf.PI / 2)), 0.55f); return at + V(Mathf.Cos(a) * r * c * n, -0.1f + h * Mathf.Pow(t, 0.8f) * (0.85f + 0.3f * n), Mathf.Sin(a) * r * c * n);
            }, Vector3.up);
        }

        /// Walls that follow a crag's own foot, slice by slice, so you stop at the rock and nowhere before it.
        void CragSolid(Vector3 at, float r, int seed, int sides = 11, int rings = 6)
        {
            var foot = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides; float Out(float t) => r * Mathf.Pow(Mathf.Max(0, Mathf.Cos(t * Mathf.PI / 2)), 0.55f) * (0.72f + 0.55f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.4f + seed * 3.7f, Mathf.Sin(a) * 1.4f + t * 2.1f + seed));
                foot[i] = new Vector2(at.x + Mathf.Cos(a) * Mathf.Lerp(Out(0), Out(1f / (rings - 1)), 0.2f), at.z + Mathf.Sin(a) * Mathf.Lerp(Out(0), Out(1f / (rings - 1)), 0.2f));
            }
            float z0 = float.MaxValue, z1 = float.MinValue; foreach (var p in foot) { z0 = Mathf.Min(z0, p.y); z1 = Mathf.Max(z1, p.y); }
            int n = Mathf.Max(1, Mathf.RoundToInt(z1 - z0)); float step = (z1 - z0) / n;
            for (int k = 0; k < n; k++)
            {
                float z = z0 + (k + 0.5f) * step, x0 = float.MaxValue, x1 = float.MinValue;
                for (int i = 0; i < sides; i++) { var p = foot[i]; var q = foot[(i + 1) % sides]; if (p.y <= z == q.y <= z) continue; float x = Mathf.Lerp(p.x, q.x, (z - p.y) / (q.y - p.y)); x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); }
                if (x1 > x0) Solids.Add(Rect.MinMaxRect(x0, z - step / 2, x1, z + step / 2));
            }
        }

        // ---------- Crystal Lake ----------

        void LakeShore(float dockEnd, float dockStart, Vector3 canoes)
        {
            var c = V(Mtn.LakeC.x, 0, Mtn.LakeC.y); var rr = Mtn.LakeR;
            Vector3 E(float a, float k, float y) => V(Mathf.Cos(a) * rr.x * k, y, Mathf.Sin(a) * rr.y * k);
            var rocks = new SnowPile();
            Place(c, 72, "Lake shore", (k, snow, lit) =>
            {
                // Ice shelves breaking up toward open water, a lip of snow over the bank, rocks here and there.
                var ice = Shapes.Mat(Shapes.Hex("#E4EFF5"), 0.75f); var thin = Shapes.Mat(Shapes.Hex("#A9C7D4"), 0.85f); const int N = 120;
                for (int i = 0; i < N; i++)
                {
                    float a0 = i * Mathf.PI * 2 / N, a1 = (i + 1) * Mathf.PI * 2 / N; float R(int q) => 0.80f + 0.1f * Mathf.PerlinNoise(q % N * 0.31f, 3.1f) - 0.03f * (q % 2); float y = Mtn.LakeY + 0.05f;
                    k.Face(ice, E(a0, R(i), y), E(a1, R(i + 1), y), E(a1, 1.0f, y), E(a0, 1.0f, y), Vector2.one * 0.5f); k.Face(thin, E(a0, R(i) - 0.035f, y - 0.02f), E(a1, R(i + 1) - 0.035f, y - 0.02f), E(a1, R(i + 1), y - 0.02f), E(a0, R(i), y - 0.02f), Vector2.one * 0.5f);
                    if (i % 5 == 0) { float a = a0 + 0.013f, q = R(i) - 0.09f; var p = E(a, q, y - 0.02f); k.Cyl(ice, p, 0.7f + i % 3 * 0.4f, 0.05f, 6); }
                }
                snow.Sheet(N + 1, 5, (i, j) => { float a = (i % N) * Mathf.PI * 2 / N, n = Mathf.PerlinNoise((i % N) * 0.4f, 7.7f), v = j / 4f; var p = E(a, 0.965f + v * 0.085f, 0); p.y = j == 0 ? Mtn.LakeY + 0.05f : (0.05f + 0.34f * n) * Mathf.Sin(v * Mathf.PI) + (j == 4 ? -0.02f : 0); return Mathf.Abs(c.x + p.x - PineDock.x) < 2.2f && p.z > 0 ? V(p.x, Mathf.Min(p.y, 0.02f), p.z) : p; }, Vector3.up);
                for (int i = 0; i < 34; i++) { float a = i * 2.39996f; var p = E(a, 0.97f + i % 4 * 0.012f, -0.25f); if (Mathf.Abs(c.x + p.x - PineDock.x) < 5 && p.z > 0) continue; float r = 0.5f + i % 5 * 0.24f; Crag(rocks, p, r, r * 0.95f, i, 9, 5); snow.Heap(p + V(0, r * 0.82f, 0), r * 0.62f, r * 0.22f, 1, 0, 9, 4); }
            });
            rocks.Build(pineBlocks[pineBlocks.Count - 1].G, PineRock, "Shore rocks");
            // The dock, its posts and rails, a rowing boat tied up, and the canoe rack.
            var m = V(PineDock.x, 0, (dockEnd + dockStart) / 2); float half = (dockStart - dockEnd) / 2;
            Place(m, half + 8, "Dock", (k, snow, lit) =>
            {
                var plank = Surf.Get("timber", "#94744F", 0.8f); for (float z = -half; z < half; z += 0.24f) k.Box(plank, V(0, 0.21f, z + 0.12f), V(2.8f, 0.07f, 0.215f), 0, 0.5f);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(PineTrim, V(s * 1.25f, 0.1f, 0), V(0.14f, 0.18f, half * 2)); int i = 0;
                    for (float z = -half + 0.3f; z < half; z += 2.6f, i++) { k.Tube(Hewn, V(s * 1.45f, -1.6f, z), V(s * 1.45f, i % 3 == 0 ? 1.25f : 0.75f, z), 0.12f, 9); snow.Heap(V(s * 1.45f, i % 3 == 0 ? 1.24f : 0.74f, z), 0.15f, 0.12f, 1, 0, 8, 4, 0); for (int r = 0; r < 3; r++) k.Ring(Sf("weave", "#C9B48A", 3), V(s * 1.45f, 0.42f + r * 0.05f, z), 0.13f, 0.045f, 9); }
                    float ss = s; snow.Sheet(30, 4, (a, b) => { float u = a / 29f, w = 0.35f + 0.35f * Mathf.PerlinNoise(u * 9, ss + 2); return V(ss * (1.4f - w * b / 3f), 0.25f + 0.1f * Mathf.Sin(b / 3f * Mathf.PI) * Mathf.Sin(u * Mathf.PI), Mathf.Lerp(-half, half, u)); }, Vector3.up);
                }
                PineLamp(k, V(1.2f, 0.22f, -half + 0.8f), V(-1, 0, 0));
            }, n =>
            {
                Canoe(n, V(-2.6f, Mtn.LakeY + 0.1f, -half + 5), 0, "#2E6B8C", false); foreach (var z in new[] { -half + 3.4f, -half + 6.4f }) n.Tube(Sf("weave", "#D8C7A0", 3), V(-1.45f, 0.5f, z), V(-2.2f, 0.15f, z), 0.014f, 5, false);
                var ring = V(1.45f, 0.75f, 0.3f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = a + Mathf.PI / 6; n.Tube(Pt(i % 3 == 0 ? "#C8322E" : "#F4F1EA", 0.5f), ring + V(0.12f, Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.3f), ring + V(0.12f, Mathf.Sin(b) * 0.3f, Mathf.Cos(b) * 0.3f), 0.055f, 7, false); }
            });
            Place(canoes, 8, "Canoe rack", (k, snow, lit) =>
            {
                foreach (var z in new[] { -1.5f, 1.5f }) { foreach (var x in new[] { -0.7f, 0.7f }) k.Tube(Hewn, V(x, 0, z), V(x, 1.9f, z), 0.08f, 8); foreach (var y in new[] { 0.45f, 1.1f, 1.75f }) k.Tube(Hewn, V(-0.9f, y, z), V(0.9f, y, z), 0.06f, 7); }
                string[] hex = { "#B3342B", "#2E6B8C", "#2F7A4B" }; for (int i = 0; i < 3; i++) Canoe(k, V(0, 0.52f + i * 0.65f, 0), 0, hex[i], true); snow.Heap(V(0, 2.2f, 0), 0.4f, 0.12f, 5, 0, 14, 4);
            });
        }

        /// A canoe, right way up or keel up.
        static void Canoe(Kit k, Vector3 at, float yaw, string hex, bool over)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y); var m = Pt(hex, 0.6f); var inn = Surf.Get("timber", "#B98E5C", 1); const int N = 12; float f = over ? -1 : 1; var rim = Pt("#D8C29A", 0.4f);
            Vector3 H(int i, float s) { float u = i / (float)N * 2 - 1, w = 0.42f * Mathf.Sqrt(Mathf.Max(0, 1 - u * u * u * u)), up = 0.36f + 0.2f * u * u * u * u; float a = s * Mathf.PI / 2; return p.P(Mathf.Sin(a) * w, f * (up - Mathf.Cos(a) * up) + (over ? 0.36f : 0), u * 2.3f); }
            for (int i = 0; i < N; i++)
            {
                for (int j = -3; j < 3; j++) { var a = H(i, j / 3f); var b = H(i + 1, j / 3f); var c = H(i + 1, (j + 1) / 3f); var d = H(i, (j + 1) / 3f); if (over) { k.Face(m, a, b, c, d, Vector2.one); k.Face(inn, d, c, b, a, Vector2.one); } else { k.Face(m, d, c, b, a, Vector2.one); k.Face(inn, a, b, c, d, Vector2.one); } }
                foreach (int e in new[] { -1, 1 }) k.Tube(rim, H(i, e), H(i + 1, e), 0.022f, 5, false);
            }
            foreach (int i in new[] { 3, 9 }) k.Tube(rim, H(i, -1), H(i, 1), 0.03f, 5, false);
        }

        // ---------- The ice rink ----------

        void RinkLook(Transform root0)
        {
            var c = RinkC; const float X = RinkHX, Z = RinkHZ; var white = Pt("#F2F0EA", 0.5f); var blue = Pt("#2D5FB8", 0.5f); var kick = Pt("#E0B330", 0.4f); var line = Pt("#C23A34", 0.5f);
            var b = Place(c, 20, "Ice rink", (k, snow, lit) =>
            {
                k.Ground(Shapes.Mat(Shapes.Hex("#DCEBF3"), 0.93f), Rect.MinMaxRect(-X, -Z, X, Z), 0.12f); void L(Material m, float x0, float x1, float z0, float z1) => k.Ground(m, Rect.MinMaxRect(x0, z0, x1, z1), 0.124f);
                L(line, -0.12f, 0.12f, -Z, Z); foreach (int e in new[] { -1, 1 }) { L(blue, e * 5.2f - 0.12f, e * 5.2f + 0.12f, -Z, Z); L(line, e * 13 - 0.04f, e * 13 + 0.04f, -Z, Z); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 12, q = a + Mathf.PI / 12; k.Quad(Pt("#A9CFE6", 0.8f), V(e * 13, 0.123f, 0), V(e * (13 - 1.6f * Mathf.Sin(a)), 0.123f, 1.6f * Mathf.Cos(a) * e), V(e * (13 - 1.6f * Mathf.Sin(q)), 0.123f, 1.6f * Mathf.Cos(q) * e), V(e * 13, 0.123f, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
                for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16, q = a + Mathf.PI / 16; Vector3 P(float t, float r) => V(Mathf.Cos(t) * r, 0.124f, Mathf.Sin(t) * r); k.Quad(blue, P(q, 2.5f), P(q, 2.62f), P(a, 2.62f), P(a, 2.5f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                // Skate marks.
                for (int i = 0; i < 40; i++) { float a = i * 2.4f, r = 1.5f + i % 9 * 0.75f; var p = V(Mathf.Cos(a) * r * 1.6f, 0.126f, Mathf.Sin(a) * r * 0.75f); k.Box(Pt("#F6FAFC", 0.5f), p, V(1.3f + i % 4 * 0.5f, 0.002f, 0.02f), i * 47); }
                void Boards(float x0, float x1, float z0, float z1) { bool along = x1 - x0 > z1 - z0; var m = V((x0 + x1) / 2, 0, (z0 + z1) / 2); float len = along ? x1 - x0 : z1 - z0, yaw = along ? 0 : 90; k.Box(white, m + V(0, 0.62f, 0), V(len, 0.86f, 0.12f), yaw, 0.5f, true, true); k.Box(kick, m + V(0, 0.16f, 0), V(len, 0.2f, 0.16f), yaw, 0.5f, true, true); k.Box(blue, m + V(0, 1.08f, 0), V(len, 0.09f, 0.22f), yaw, 0.5f, true, true); for (float u = -len / 2; u <= len / 2; u += 2) k.Box(PineIron, m + (along ? V(u, 0.55f, 0) : V(0, 0.55f, u)), V(0.06f, 1.0f, 0.2f), yaw, 0.5f, true, true); }
                Boards(-X, X, -Z, -Z); Boards(-X, -1.4f, Z, Z); Boards(1.4f, X, Z, Z); foreach (int e in new[] { -1, 1 }) Boards(e * X, e * X, -Z, Z - 4);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 12; i++) if (e < 0 || Mathf.Abs(-X + 1 + i * 2.8f) > 3.5f) snow.Heap(V(-X + 1 + i * 2.8f, 0, e * (Z + 0.9f)), 1.5f, 0.35f + i % 3 * 0.12f, 0.5f, 0, 10, 4);
                for (float x = -X + 3; x < X; x += 8) if (Mathf.Abs(x) > 1.6f) PineLamp(k, V(x, 0, Z + 1.5f), V(0, 0, -1));
                foreach (int e in new[] { -1, 1 }) { k.Tube(PineIron, V(e * X, 0, -Z), V(e * X, 5.2f, -Z), 0.07f, 8); LampString(k, V(e * X, 5.1f, -Z), V(e * 13, 5.3f, Z + 1.5f), 1, 4); LampString(k, V(e * X, 5.1f, -Z), V(-e * 11, 5.3f, Z + 1.5f), 1.4f, 5); }
            }, n =>
            {
                // Two goals, a rack of skates, a warming fire.
                foreach (int e in new[] { -1, 1 })
                {
                    var g = V(e * 13.1f, 0.12f, 0); var red = Pt("#C8322E", 0.6f); foreach (int s in new[] { -1, 1 }) { n.Tube(red, g + V(0, 0, s * 0.92f), g + V(0, 1.22f, s * 0.92f), 0.035f, 7); n.Tube(red, g + V(0, 1.22f, s * 0.92f), g + V(e * 0.9f, 0.05f, s * 0.92f), 0.025f, 5); } n.Tube(red, g + V(0, 1.22f, -0.92f), g + V(0, 1.22f, 0.92f), 0.035f, 7); n.Tube(red, g + V(e * 0.9f, 0.04f, -0.92f), g + V(e * 0.9f, 0.04f, 0.92f), 0.025f, 5);
                    var net = Pt("#E9ECEE", 0.2f); for (int i = 0; i <= 12; i++) { float z = -0.92f + i * 0.153f; n.Tube(net, g + V(0, 1.2f, z), g + V(e * 0.9f, 0.05f, z), 0.006f, 3, false); } for (int i = 1; i < 9; i++) n.Tube(net, g + V(e * 0.1f * i, 1.2f - 0.128f * i, -0.92f), g + V(e * 0.1f * i, 1.2f - 0.128f * i, 0.92f), 0.006f, 3, false);
                }
                var r = V(6, 0, Z + 2.6f); foreach (int e in new[] { -1, 1 }) n.Box(Hewn, r + V(e * 1.3f, 0.7f, 0), V(0.1f, 1.4f, 0.4f), 0, 0.5f, true, true);
                for (int row = 0; row < 3; row++) { n.Box(Hewn, r + V(0, 0.25f + row * 0.45f, 0), V(2.6f, 0.05f, 0.42f), 0, 0.5f, true, true); for (int i = 0; i < 8; i++) { var s = r + V(-1.1f + i * 0.31f, 0.28f + row * 0.45f, 0); var m = Pt(i % 3 == 0 ? "#F2EFE8" : "#1E1F22", 0.5f); n.Box(m, s + V(0, 0.18f, 0.05f), V(0.09f, 0.2f, 0.11f)); n.Box(m, s + V(0, 0.09f, -0.02f), V(0.09f, 0.09f, 0.25f)); n.Box(Nickel, s + V(0, 0.025f, -0.02f), V(0.012f, 0.05f, 0.28f), 0, 0.5f, true, true); } }
                FirePit(n, V(-14, 0.02f, Z + 5));
            });
            b.Signs.Add(t => { });
        }

        // ---------- The hot springs ----------

        void SpringsLook(Transform hs)
        {
            var rocks = new SnowPile(); var mid = (SpringPools[0] + SpringPools[1]) / 2;
            var b = Place(mid, 13, "Hot springs", (k, snow, lit) =>
            {
                for (int p = 0; p < SpringPools.Length; p++)
                {
                    var at = SpringPools[p] - mid; float r = p == 0 ? 4.2f : 3.2f; int n = Mathf.RoundToInt(r * 3.6f);
                    for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, s = 0.62f + i * 37 % 5 * 0.1f; var q = at + V(Mathf.Cos(a) * (r + 0.1f), 0, Mathf.Sin(a) * (r + 0.1f)); Crag(rocks, q, s, s * 0.95f, i + p * 40, 9, 5); if (i % 3 != 0) snow.Heap(q + V(Mathf.Cos(a) * 0.15f, s * 0.78f, Mathf.Sin(a) * 0.15f), s * 0.55f, 0.12f, 1, 0, 9, 4); }
                    for (int i = 0; i < 9; i++) { float a = i * 0.7f + p; snow.Heap(at + V(Mathf.Cos(a) * (r + 1.7f), 0, Mathf.Sin(a) * (r + 1.7f)), 1.4f, 0.4f, 0.7f, -a * Mathf.Rad2Deg + 90, 11, 4); }
                }
            }, n =>
            {
                // Lanterns on the rocks, towels on a rail, wooden buckets.
                foreach (var at in SpringPools) for (int i = 0; i < 5; i++) { float a = i * 1.257f + 0.4f; var q = at - mid + V(Mathf.Cos(a) * 5.1f, 0, Mathf.Sin(a) * 5.1f); n.Tube(PineIron, q, q + V(0, 1.1f, 0), 0.02f, 5); n.Cyl(PineWarm, q + V(0, 1.05f, 0), 0.07f, 0.18f, 6); n.Cyl(PineIron, q + V(0, 1.23f, 0), 0.11f, 0.09f, 6, true, 0.5f, 0.01f); }
                var r = SpringPools[0] - mid + V(-6.6f, 0, -1); foreach (int e in new[] { -1, 1 }) n.Tube(Hewn, r + V(0, 0, e * 1.1f), r + V(0, 1.3f, e * 1.1f), 0.05f, 7); n.Tube(Hewn, r + V(0, 1.25f, -1.2f), r + V(0, 1.25f, 1.2f), 0.04f, 7);
                for (int i = 0; i < 4; i++) n.Box(Sf("weave", new[] { "#F1ECE0", "#B3342B", "#2F5D6B", "#E0D3B4" }[i], 2), r + V(0, 0.95f, -0.8f + i * 0.52f), V(0.1f, 0.65f, 0.42f), 0, 0.5f, true, true);
                for (int i = 0; i < 2; i++) { var q = r + V(0.7f, 0, i * 0.5f); n.Cyl(Surf.Get("timber", "#B08A5C", 1), q, 0.15f, 0.28f, 12, true, 0.5f, 0.18f); n.Ring(PineIron, q + V(0, 0.18f, 0), 0.172f, 0.03f, 12); }
            });
            rocks.Build(b.G, PineRock, "Spring rocks");
        }

        // ---------- Glamp Hollow ----------

        /// A dome tent: triangles of cloth on a pole frame, a clear window to the front, a stove pipe, a deck.
        void GlampDome(Vector3 c, int seed)
        {
            const float R = 3.5f; const int S = 12; var cloth = Sf("weave", "#EDE7D8", 0.7f); var pole = Pt("#B9BEC4", 0.7f); float[] el = { 0, 24, 48, 70, 90 };
            Vector3 P(int ring, int i) { float e = el[ring] * Mathf.Deg2Rad, a = (i + (ring % 2) * 0.5f) * Mathf.PI * 2 / S - Mathf.PI / 2; return V(Mathf.Cos(a) * Mathf.Cos(e) * R, 0.3f + Mathf.Sin(e) * R, Mathf.Sin(a) * Mathf.Cos(e) * R); }
            var fire = V(0, 0.02f, -6.2f);
            Place(c, 8, "Glamp dome", (k, snow, lit) =>
            {
                k.Cyl(Surf.Get("planks", "#8A6A4C"), Vector3.zero, 4.3f, 0.3f, 24); k.Ring(PineTrim, V(0, 0, 0), 4.32f, 0.31f, 24); k.Box(Surf.Get("planks", "#8A6A4C"), V(0, 0.08f, -4.5f), V(1.8f, 0.16f, 0.7f));
                for (int r = 0; r < 4; r++) for (int i = 0; i < S; i++)
                {
                    int o = r % 2; var a = P(r, i); var b = P(r, i + 1); var t = P(r + 1, i + o); var t2 = P(r + 1, i + o + 1); bool front = (i <= 1 || i >= S - 2) && r < 2;
                    void Tri(Vector3 x, Vector3 y, Vector3 z) { var n = Vector3.Cross(y - x, z - x); if (Vector3.Dot(n, (x + y + z) / 3 - V(0, 0.3f, 0)) < 0) { var q = y; y = z; z = q; } if (front) { k.Tri(LateRoom, x * 0.97f, y * 0.97f, z * 0.97f, Vector2.zero, Vector2.up, Vector2.one); } else k.Tri(cloth, x, y, z, V2(x.x + x.z, x.y) / 2, V2(y.x + y.z, y.y) / 2, V2(z.x + z.z, z.y) / 2); }
                    Tri(a, t, b); if (r < 3) Tri(b, t, t2); k.Tube(pole, a, b, 0.03f, 5, false); k.Tube(pole, a, t, 0.03f, 5, false); k.Tube(pole, b, t, 0.03f, 5, false);
                }
                snow.Sheet(S * 2 + 1, 5, (i, j) => { float a = i * Mathf.PI / S, e = Mathf.Lerp(48 + 9 * Mathf.PerlinNoise(i % (S * 2) * 0.6f, seed), 90, j / 4f) * Mathf.Deg2Rad, r = R + (j == 0 ? 0.01f : 0.16f); return V(Mathf.Cos(a) * Mathf.Cos(e) * r, 0.3f + Mathf.Sin(e) * r, Mathf.Sin(a) * Mathf.Cos(e) * r); }, Vector3.up);
                for (int i = 0; i < 10; i++) { float a = i * 0.6f - 0.6f; if (Mathf.Sin(a) < -0.6f) continue; snow.Heap(V(Mathf.Cos(a) * 4.9f, 0, Mathf.Sin(a) * 4.9f), 1.5f, 0.42f, 0.6f, -a * Mathf.Rad2Deg + 90, 11, 4); }
                k.Tube(PineIron, V(1.6f, 2.6f, 2.0f), V(1.6f, 4.4f, 2.0f), 0.09f, 9); k.Cyl(PineIron, V(1.6f, 4.4f, 2.0f), 0.17f, 0.12f, 9, true, 0.5f, 0.03f);
            }, n =>
            {
                // The door frame, a rug, two chairs, lanterns, the fire.
                var f = new PineFace { O = V(0, 0.3f, -3.32f) }; f.Slab(n, Hewn, -0.62f, -0.5f, 0, 2.05f, -0.12f, 0.1f, true); f.Slab(n, Hewn, 0.5f, 0.62f, 0, 2.05f, -0.12f, 0.1f, true); f.Slab(n, Hewn, -0.68f, 0.68f, 2.05f, 2.2f, -0.16f, 0.1f); f.Slab(n, Surf.Get("timber", PineDoors[seed % 6]), -0.5f, 0.5f, 0, 0.95f, -0.04f, 0.02f, true); f.Slab(n, Surf.Get("timber", PineDoors[seed % 6]), -0.5f, 0.5f, 1.85f, 2.05f, -0.04f, 0.02f); f.Slab(n, LateRoom, -0.5f, 0.5f, 0.95f, 1.85f, 0, 0.02f);
                Lantern(n, V(-0.95f, 2.0f, -3.25f), Quaternion.identity, 1); n.Box(Sf("weave", "#7A3B30", 1.5f), V(0, 0.31f, -3.8f), V(1.3f, 0.02f, 0.7f)); foreach (int e in new[] { -1, 1 }) Rocker(n, V(e * 2.1f, 0.3f, -3.2f), 180 - e * 12, PineDoors[(seed + 2) % 6]);
                FirePit(n, fire); for (int i = 0; i < 20; i++) { float a = Mathf.PI * (1.08f + i * 0.0443f); n.Dome(PineWarm, V(Mathf.Cos(a) * 4.2f, 0.36f, Mathf.Sin(a) * 4.2f), 0.035f, 0.06f, 6, 2); }
            });
        }

        /// A canvas wall tent on a platform, lit from inside.
        void SafariTent(Vector3 c, int seed)
        {
            var canvas = Sf("weave", "#D9CBAA", 0.8f);
            Place(c, 6, "Canvas tent", (k, snow, lit) =>
            {
                k.Box(Surf.Get("planks", "#8A6A4C"), V(0, 0.2f, 0), V(5.4f, 0.4f, 6.6f)); var F = PineFaces(4.4f, 5.8f); foreach (var f in F) f.O += V(0, 0.4f, -2.9f);
                for (int i = 0; i < 4; i++) { var w = new PineWall("board", "#D9CBAA") { Main = canvas }; var g = new List<PineGap>(); if (i == 0) g.Add(new PineGap(-0.75f, 0.75f, 0, 2.0f)); PineWallOn(k, F[i], w, 0, 1.9f, i < 2 ? 1.5f : 0, g); }
                k.Quad(LateRoom, V(-0.8f, 0.4f, -2.6f), V(-0.8f, 2.4f, -2.6f), V(0.8f, 2.4f, -2.6f), V(0.8f, 0.4f, -2.6f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                PineGable(k, snow, new List<Action<Kit>>(), V(0, 2.3f, 0), 90, 5.8f, 4.4f, 1.5f, 0.45f, 0.7f, new PineRoof { Skin = canvas, Under = canvas, Trim = Hewn, Deep = 0.16f, Bare = 0.9f, Tails = false, Ice = false }, seed);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(Sf("weave", "#E3D8BC", 3), V(e * 2.6f, 2.2f, f * 2.7f), V(e * 3.5f, 0, f * 3.2f), 0.012f, 4, false);
            }, n =>
            {
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) n.Tube(canvas, V(e * (0.72f + i * 0.05f), 0.4f, -2.98f - i % 2 * 0.06f), V(e * (0.35f + i * 0.1f), 2.4f, -2.98f - i % 2 * 0.06f), 0.05f, 6);
                Lantern(n, V(1.3f, 1.95f, -2.95f), Quaternion.identity, 1); WoodPile(n, null, V(-1.6f, 0.4f, -3.05f), 0.9f, 0.6f, 0.35f, seed);
            });
        }

        // ---------- The sawmill ----------

        void MillLook()
        {
            var shed = V(-1300, 0, -72);
            Place(shed, 17, "Sawmill", (k, snow, lit) =>
            {
                var steel = Pt("#5F666E", 0.5f); var bark = Surf.Get("timber", "#6B4C34", 0.6f); var cut = Surf.Get("timber", "#D9B588", 0.7f); var yellow = Pt("#E3AE1E", 0.5f);
                foreach (var x in new[] { -14f, -4.7f, 4.7f, 14f }) { foreach (var z in new[] { -6f, 6f }) { k.Block(PineCap, V(x, 0, z), V(0.9f, 0.4f, 0.9f)); k.Tube(bark, V(x, 0.4f, z), V(x, 5.6f, z), 0.24f, 10); foreach (int e in new[] { -1, 1 }) if (Mathf.Abs(x + e * 1.5f) < 14.5f) k.Tube(bark, V(x, 4.2f, z), V(x + e * 1.4f, 5.55f, z), 0.11f, 7); k.Tube(bark, V(x, 4.0f, z), V(x, 5.8f, z - Mathf.Sign(z) * 1.8f), 0.11f, 7); } k.Tube(bark, V(x, 5.75f, -6.4f), V(x, 5.75f, 6.4f), 0.2f, 9); k.Tube(bark, V(x, 5.8f, 0), V(x, 7.8f, 0), 0.16f, 8); }
                foreach (var z in new[] { -6f, 6f }) k.Tube(bark, V(-14.8f, 5.6f, z), V(14.8f, 5.6f, z), 0.2f, 9); PineGable(k, snow, new List<Action<Kit>>(), V(0, 5.8f, 0), 0, 29, 12.6f, 2.5f, 1.0f, 0.8f, new PineRoof { Skin = Surf.Get("corrugated", "#8B3A2E"), Trim = Hewn, Deep = 0.34f, Bare = 0.8f, Tails = false, Ice = false }, 11);
                // The carriage, rollers, the big saw in its guard, a log going through and boards coming off.
                foreach (int e in new[] { -1, 1 }) { k.Box(steel, V(0, 1.0f, e * 0.75f), V(24, 0.22f, 0.14f), 0, 0.5f, true, true); for (float x = -11.5f; x <= 11.6f; x += 2.3f) k.Box(steel, V(x, 0.45f, e * 0.75f), V(0.14f, 0.9f, 0.14f)); } for (float x = -11.6f; x < 11.8f; x += 0.75f) if (Mathf.Abs(x - 2) > 0.8f) k.Tube(Nickel, V(x, 1.12f, -0.72f), V(x, 1.12f, 0.72f), 0.09f, 9);
                k.Tube(Pt("#D5D9DD", 0.85f), V(2, 1.7f, -0.03f), V(2, 1.7f, 0.03f), 1.15f, 36); for (int i = 0; i < 36; i++) { float a = i * Mathf.PI / 18; k.Box(Pt("#D5D9DD", 0.85f), V(2 + Mathf.Cos(a) * 1.18f, 1.7f + Mathf.Sin(a) * 1.18f, 0), V(0.12f, 0.1f, 0.06f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 25), Vector2.one, true, true); }
                for (int i = 0; i < 9; i++) { float a = (20 + i * 17.5f) * Mathf.Deg2Rad; k.Box(yellow, V(2 + Mathf.Cos(a) * 1.4f, 1.8f + Mathf.Sin(a) * 1.4f, 0), V(0.08f, 0.45f, 0.4f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), Vector2.one, true, true); } k.Box(yellow, V(2, 0.75f, 1.6f), V(1.7f, 1.4f, 1.2f), 0, 0.5f); k.Box(PineIron, V(2, 1.5f, 1.6f), V(1.2f, 0.12f, 0.8f));
                k.Tube(bark, V(-10, 1.78f, 0), V(0.6f, 1.78f, 0), 0.55f, 14); k.Tube(cut, V(-10.02f, 1.78f, 0), V(-10, 1.78f, 0), 0.53f, 14); for (int i = 0; i < 4; i++) k.Box(cut, V(7.4f, 1.26f + i * 0.09f, 0.04f * i), V(6.5f, 0.07f, 0.9f - i * 0.05f), 0, 0.5f, true, true);
                snow.Heap(V(20, -0.4f, 0), 0.1f, 0.05f); k.Cyl(Surf.Get("sand", "#D8B27A"), V(3.5f, 0, -3.6f), 2.0f, 1.3f, 16, false, 0.5f, 0.15f); k.Cyl(Surf.Get("sand", "#D8B27A"), V(5.6f, 0, -3.2f), 1.4f, 0.8f, 14, false, 0.5f, 0.1f);
                foreach (var x in new[] { -9f, 0, 9f }) { k.Tube(PineIron, V(x, 5.7f, 2.5f), V(x, 4.7f, 2.5f), 0.02f, 5); k.Cyl(PineIron, V(x, 4.45f, 2.5f), 0.42f, 0.28f, 14, false, 0.5f, 0.08f); k.Disc(PineWarm, V(x, 4.5f, 2.5f), 0.3f, 12); }
            }, n => { for (int i = 0; i < 26; i++) n.Box(Surf.Get("timber", "#D9B588"), V(-3 + i * 0.37f, 0.03f, 1.3f + i * 7 % 5 * 0.35f), V(0.5f, 0.03f, 0.09f), i * 53); });
            // Log decks, snow in the gaps between the top logs, and stacks of boards on stickers.
            for (int pile = 0; pile < 2; pile++)
                Place(V(-1322 + pile * 16, 0, -86), 7, "Log deck", (k, snow, lit) =>
                {
                    var cut = Surf.Get("timber", "#D9B588", 0.7f); var ring = Surf.Get("timber", "#B98A58", 0.7f);
                    for (int row = 0; row < 3; row++) for (int i = 0; i < 5 - row; i++) { float r = 0.5f - (i * 3 + row) % 4 * 0.035f, y = 0.5f + row * 0.87f, z = (i - (4 - row) / 2f) * 1.03f, o = (i * 5 + row * 3) % 5 * 0.12f; k.Tube(Surf.Get("timber", (i + row) % 3 == 0 ? "#5E422E" : "#73533A", 0.6f), V(-5.5f + o, y, z), V(5.3f + o, y, z), r, 12); foreach (int e in new[] { -1, 1 }) { float x = e < 0 ? -5.5f + o : 5.3f + o; k.Tube(cut, V(x, y, z), V(x + e * 0.015f, y, z), r * 0.93f, 12); k.Tube(ring, V(x, y, z), V(x + e * 0.02f, y, z), r * 0.55f, 10); k.Tube(cut, V(x, y, z), V(x + e * 0.025f, y, z), r * 0.45f, 10); } if (row == 2 || i == 0 || i == 4 - row) { float zz = z, yy = y + r; snow.Sheet(20, 5, (a, b) => { float u = a / 19f, q = (b / 4f - 0.5f) * 2; return V(Mathf.Lerp(-5.4f + o, 5.2f + o, u), yy - 0.14f * q * q + 0.14f * (1 - q * q) * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(u * Mathf.PI))) * (0.6f + Mathf.PerlinNoise(u * 7, zz)), zz + q * 0.36f); }, Vector3.up); } }
                });
            for (int i = 0; i < 4; i++)
                Place(V(-1324 + i * 9, 0, -52), 4, "Lumber stack", (k, snow, lit) =>
                {
                    var board = Surf.Get("timber", "#D8B27E", 0.8f); foreach (var x in new[] { -2.4f, 0, 2.4f }) k.Box(Hewn, V(x, 0.08f, 0), V(0.16f, 0.16f, 2.2f));
                    for (int r = 0; r < 9; r++) { for (int b = 0; b < 6; b++) k.Box(board, V((b * 7 + r * 3) % 5 * 0.03f, 0.21f + r * 0.2f, -0.9f + b * 0.36f), V(5.9f, 0.1f, 0.32f), 0, 0.5f); if (r < 8) foreach (var x in new[] { -2.4f, 0, 2.4f }) k.Box(Hewn, V(x, 0.31f + r * 0.2f, 0), V(0.07f, 0.09f, 2.2f)); }
                    snow.Sheet(16, 6, (a, b) => V(Mathf.Lerp(-3, 3, a / 15f), 1.87f + 0.22f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(a / 15f * Mathf.PI) * Mathf.Sin(b / 5f * Mathf.PI))) * (0.7f + 0.6f * Mathf.PerlinNoise(a * 0.4f, b * 0.6f)), Mathf.Lerp(-1.1f, 1.1f, b / 5f)), Vector3.up);
                });
        }

        // ---------- Festival ice ----------

        /// Four pieces carved in clear ice on snow plinths, lit from below at night, under a log arch.
        void IceArt(Transform g, Vector3 at)
        {
            var ice = Shapes.Mat(new Color(0.72f, 0.87f, 0.96f, 1), 0.92f); var k = new Kit { Chart = true }; var s = new SnowPile(); var body = new SnowPile();
            void Egg(Vector3 c, float r, float h, float kz = 1) { body.Sheet(15, 9, (i, j) => { float a = (i % 14) * Mathf.PI / 7, t = (j / 8f - 0.5f) * Mathf.PI, f = i % 2 == 0 ? 1 : 0.985f; return c + V(Mathf.Cos(a) * Mathf.Cos(t) * r * f, h / 2 * (1 + Mathf.Sin(t)), Mathf.Sin(a) * Mathf.Cos(t) * r * kz * f); }, Vector3.right); }
            for (int i = 0; i < 4; i++) { var p = V(new[] { -12f, -4f, 4f, 12f }[i], 0, 0); s.Sheet(17, 5, (a, j) => { float an = (a % 16) * Mathf.PI / 8, sq = 1 / Mathf.Max(Mathf.Abs(Mathf.Cos(an)), Mathf.Abs(Mathf.Sin(an))), r = new[] { 1.45f, 1.35f, 1.3f, 1.15f, 0 }[j] * Mathf.Min(sq, 1.25f); return p + V(Mathf.Cos(an) * r, new[] { 0, 0.3f, 0.52f, 0.6f, 0.61f }[j], Mathf.Sin(an) * r); }, Vector3.up); foreach (int e in new[] { -1, 1 }) k.Dome(Shapes.Glow(Shapes.Hex("#9FD4FF")), p + V(e * 0.9f, 0.6f, -0.9f), 0.07f, 0.05f, 8, 2); }
            // The bear.
            var b = V(-12, 0.58f, 0); Egg(b, 0.78f, 1.7f, 0.85f); Egg(b + V(0, 1.45f, 0), 0.46f, 0.85f); Egg(b + V(0, 1.72f, -0.4f), 0.2f, 0.3f); foreach (int e in new[] { -1, 1 }) { Egg(b + V(e * 0.32f, 2.12f, 0), 0.14f, 0.26f); Egg(b + V(e * 0.5f, 0, -0.45f), 0.3f, 0.5f, 1.4f); Egg(b + V(e * 0.62f, 0.85f, -0.4f), 0.2f, 0.75f); }
            // The snowflake: six arms with barbs.
            var f0 = V(-4, 2.35f, 0); for (int i = 0; i < 6; i++) { var q = Quaternion.Euler(0, 0, i * 60); k.Box(ice, f0 + q * V(0, 0.85f, 0), V(0.16f, 1.7f, 0.2f), q, Vector2.one, true, true); foreach (var (y, l) in new[] { (0.6f, 0.45f), (1.0f, 0.55f), (1.35f, 0.35f) }) foreach (int e in new[] { -1, 1 }) k.Box(ice, f0 + q * V(e * l * 0.35f, y + l * 0.35f, 0), V(0.1f, l, 0.16f), q * Quaternion.Euler(0, 0, -e * 45), Vector2.one, true, true); }
            // The castle.
            var c0 = V(4, 0.6f, 0); k.Block(ice, c0, V(1.7f, 1.3f, 1.4f)); foreach (int e in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { var t = c0 + V(e * 0.9f, 0, z * 0.7f); k.Cyl(ice, t, 0.32f, 1.9f, 12); k.Cyl(ice, t + V(0, 1.9f, 0), 0.38f, 0.14f, 12); k.Cyl(ice, t + V(0, 2.04f, 0), 0.38f, 0.75f, 12, false, 0.5f, 0.01f); } k.Cyl(ice, c0 + V(0, 1.3f, 0), 0.42f, 1.3f, 12); k.Cyl(ice, c0 + V(0, 2.6f, 0), 0.52f, 1.0f, 12, false, 0.5f, 0.01f); for (int i = 0; i < 6; i++) k.Block(ice, c0 + V(-0.62f + i * 0.25f, 1.3f, -0.62f), V(0.13f, 0.18f, 0.14f)); k.Box(Pt("#5E93B5", 0.8f), c0 + V(0, 0.4f, -0.71f), V(0.5f, 0.8f, 0.02f));
            // The swan: a curved neck and spread wing feathers.
            var w = V(12, 0.55f, 0); Egg(w, 0.95f, 0.8f, 0.6f); Vector3 N(float t) => w + V(-0.62f - 0.35f * Mathf.Sin(t * 5.2f), 0.45f + t * 1.55f, 0); for (int i = 0; i < 12; i++) k.Tube(ice, N(i / 12f), N((i + 1) / 12f), 0.13f - i * 0.004f, 9, false); Egg(N(1) + V(-0.06f, -0.08f, 0), 0.19f, 0.28f); k.Tube(ice, N(1) + V(-0.18f, 0.05f, 0), N(1) + V(-0.45f, -0.03f, 0), 0.06f, 7, true, 0.01f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 7; i++) k.Box(ice, w + V(0.1f + i * 0.15f, 0.72f + i * 0.09f, e * 0.42f), V(0.13f, 0.95f - i * 0.06f, 0.06f), Quaternion.Euler(e * 14, 0, -28 - i * 7), Vector2.one, true, true);
            // The arch of peeled logs over it all.
            foreach (int e in new[] { -1, 1 }) { k.Block(PineRubble, V(e * 17, 0, 2), V(1.1f, 1.2f, 1.1f)); s.Heap(V(e * 17, 1.18f, 2), 0.6f, 0.2f); k.Tube(Hewn, V(e * 17, 1.0f, 2), V(e * 17, 5.4f, 2), 0.24f, 11); k.Tube(Hewn, V(e * 17, 3.8f, 2), V(e * 15.2f, 5.2f, 2), 0.13f, 8); FirTub(k, V(e * 15.6f, 0, 2.2f), e + 2); }
            foreach (var y in new[] { 5.2f, 6.6f }) k.Tube(Hewn, V(-17.6f, y, 2), V(17.6f, y, 2), 0.2f, 10); for (float x = -15; x < 16; x += 3) if (Mathf.Abs(x) > 5.8f) k.Tube(Hewn, V(x - 1.5f, 5.2f, 2), V(x, 6.6f, 2), 0.09f, 7); Garland(k, V(-16.6f, 5.05f, 1.75f), V(16.6f, 5.05f, 1.75f), 9, 0.45f, 3); Bulbs(k, V(-17, 6.5f, 1.8f), V(17, 6.5f, 1.8f), 0.3f, 2);
            var o = new GameObject("Ice art").transform; o.SetParent(g, false); o.position = at; k.Build(o, "Carvings", true, true); body.Build(o, ice, "Carved ice", true); s.Build(o, PineSnow, "Snow");
        }

        // ---------- The campground ----------

        void CampSiteLook(Vector3 pad, int row, int seed)
        {
            Place(pad, 7, "Camp site", (k, snow, lit) =>
            {
                k.Disc(Surf.Get("gravel", "#A39A8C"), V(0, 0.05f, 0), 4.4f, 24); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + 0.2f; if (Mathf.Sin(a) * -row > 0.6f) continue; snow.Heap(V(Mathf.Cos(a) * 4.8f, 0, Mathf.Sin(a) * 4.8f), 1.3f, 0.34f, 0.6f, -a * Mathf.Rad2Deg + 90, 10, 4); }
                foreach (int e in new[] { -1, 1 }) { float x = -5.6f, z = e * 2.6f; k.Tube(Hewn, V(x, 0, z), V(x, 0.8f, z), 0.08f, 7); } k.Tube(Hewn, V(-5.6f, 0.65f, -3), V(-5.6f, 0.65f, 3), 0.06f, 7);
            }, n =>
            {
                var ring = V(4.5f, 0, -row * 3.2f); for (int i = 0; i < 11; i++) { float a = i * Mathf.PI * 2 / 11; n.Box(PineRubble, ring + V(Mathf.Cos(a) * 0.75f, 0.12f, Mathf.Sin(a) * 0.75f), V(0.34f, 0.3f, 0.3f), Quaternion.Euler(i * 31 % 14, -a * Mathf.Rad2Deg, i * 17 % 12), Vector2.one * 0.5f, true, true); } n.Disc(Pt("#1B1716"), ring + V(0, 0.07f, 0), 0.65f, 12);
                var t = V(-4.5f, 0, -row * 3.6f); var wood = Surf.Get("timber", "#94744F", 0.8f); for (int i = 0; i < 5; i++) n.Box(wood, t + V(-0.4f + i * 0.2f, 0.76f, 0), V(0.18f, 0.05f, 2.0f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) n.Box(wood, t + V(e * (0.78f + i * 0.17f), 0.45f, 0), V(0.15f, 0.05f, 2.0f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) n.Tube(Hewn, t + V(e * 0.65f, 0, f * 0.75f), t + V(e * 0.25f, 0.74f, f * 0.75f), 0.045f, 6); }
                foreach (int f in new[] { -1, 1 }) n.Box(wood, t + V(0, 0.42f, f * 0.75f), V(1.95f, 0.08f, 0.06f), 0, 0.5f, true, true); n.Box(PineSnow, t + V(0.1f, 0.81f, 0.3f), V(0.7f, 0.06f, 1.1f)); WoodPile(n, null, V(3.4f, 0.05f, row * 2.8f), 1.2f, 0.5f, 0.4f, seed);
            });
        }

        /// The forest tower: braced legs, stairs that zig-zag up, a glass cab you can see right through.
        void LookoutTower(Vector3 at, float h)
        {
            Place(at, 6, "Fire lookout", (k, snow, lit) =>
            {
                var beam = Surf.Get("timber", "#74563A", 0.6f); Vector3 L(int x, int z, float y) => V(x * Mathf.Lerp(2.45f, 1.95f, y / h), y, z * Mathf.Lerp(2.45f, 1.95f, y / h)); (int, int)[] c = { (-1, -1), (1, -1), (1, 1), (-1, 1) };
                for (int i = 0; i < 4; i++)
                {
                    var (x, z) = c[i]; var (u, w) = c[(i + 1) % 4]; k.Tube(beam, L(x, z, -1.2f), L(x, z, h), 0.17f, 9); k.Block(PineCap, V(x * 2.48f, -0.8f, z * 2.48f), V(0.7f, 1.0f, 0.7f));
                    for (float y = 0.3f; y < h - 1; y += 3.2f) { float t = Mathf.Min(y + 3.2f, h - 0.1f); k.Tube(beam, L(x, z, t), L(u, w, t), 0.09f, 7); k.Tube(beam, L(x, z, y), L(u, w, t), 0.07f, 6); k.Tube(beam, L(u, w, y), L(x, z, t), 0.07f, 6); }
                }
                // Four flights with rails, up the east side.
                for (int f = 0; f < 4; f++) { float y0 = f * h / 4, y1 = y0 + h / 4; int d = f % 2 == 0 ? -1 : 1; for (int s = 0; s < 12; s++) { float t = (s + 0.5f) / 12; k.Box(beam, V(3.15f, Mathf.Lerp(y0, y1, t), -d * Mathf.Lerp(-2.1f, 2.1f, t)), V(0.95f, 0.05f, 0.38f), 0, 0.5f, true, true); } foreach (int e in new[] { -1, 1 }) foreach (var up in new[] { -0.08f, 0.95f }) k.Tube(beam, V(3.15f + e * 0.5f, y0 + up, d * 2.1f), V(3.15f + e * 0.5f, y1 + up, -d * 2.1f), up < 0 ? 0.07f : 0.035f, 6); k.Box(beam, V(3.15f, y1, -d * 2.6f), V(1.1f, 0.08f, 1.0f), 0, 0.5f, true, true); }
                k.Box(Surf.Get("planks", "#8A6A4C"), V(0, h, 0), V(6.6f, 0.16f, 6.6f), 0, 0.5f, true, true); var F = PineFaces(4.4f, 4.4f); foreach (var f in F) f.O += V(0, 0, -2.2f); var board = new PineWall("siding", "#E9E2D0"); var trim = Pt("#2F4F3E", 0.4f); var near = new List<Action<Kit>>();
                for (int i = 0; i < 4; i++)
                {
                    PineWallOn(k, F[i], board, h + 0.08f, h + 1.0f, 0, new List<PineGap>()); for (int p = 0; p <= 5; p++) { float x = -2.2f + p * 0.88f; F[i].Slab(k, trim, x - 0.05f, x + 0.05f, h + 1.0f, h + 2.45f, -0.05f, 0.05f, true); } F[i].Slab(k, trim, -2.25f, 2.25f, h + 0.98f, h + 1.06f, -0.09f, 0.06f); F[i].Slab(k, trim, -2.25f, 2.25f, h + 2.4f, h + 2.55f, -0.07f, 0.06f);
                    var r = new PineFace { O = Quaternion.Euler(0, i * 90, 0) * V(0, 0, -3.2f), Q = Quaternion.Euler(0, i * 90, 0), Half = 3.25f }; if (i != 3) PineRailing(k, snow, near, r, -3.25f, 3.25f, h + 0.08f, 0, beam, beam, false, i); else { PineRailing(k, snow, near, r, -3.25f, 1.6f, h + 0.08f, 0, beam, beam, false, i); }
                }
                foreach (var p in near) p(k); k.Hip(Surf.Get("shingle", "#3F5E4C"), V(0, h + 2.55f, 0), 4.6f, 4.6f, 1.35f, 0, 0.8f); k.Tube(PineIron, V(0, h + 3.8f, 0), V(0, h + 5.2f, 0), 0.03f, 5);
                for (int e = 0; e < 4; e++) { var q = Quaternion.Euler(0, e * 90, 0); snow.Sheet(9, 5, (i, j) => { float t = j / 4f * 0.96f, w = 3.05f * (1 - t); return V(0, h + 2.55f, 0) + q * V(Mathf.Lerp(-w, w, i / 8f), 1.35f * (t * 1.35f - 0.35f) + 0.02f + 0.2f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(i / 8f * Mathf.PI))) * (j == 0 ? 0 : 1), -w); }, Vector3.up); }
                k.Cyl(beam, V(0, h + 0.08f, 0), 0.28f, 0.9f, 10); k.Cyl(Pt("#C9A24B", 0.8f), V(0, h + 0.98f, 0), 0.45f, 0.05f, 20); k.Box(beam, V(-1.7f, h + 0.45f, 1.3f), V(0.8f, 0.5f, 1.5f)); k.Box(Sf("weave", "#B3342B", 1.5f), V(-1.7f, h + 0.72f, 1.3f), V(0.82f, 0.08f, 1.5f));
            });
        }

        /// The falls: a hollow worn in the rock, half frozen, with water still running down the middle.
        void FallsLook(Transform f, float hgt)
        {
            var rocks = new SnowPile(); var ice = Shapes.Mat(Shapes.Hex("#BFDDEA"), 0.92f);
            Vector3 Wall(float u, float v)
            {
                // Up the inside, over the lip, down the back.
                float a = Mathf.Lerp(-108, 108, u) * Mathf.Deg2Rad, top = hgt * (1 - 0.34f * Mathf.Pow(Mathf.Abs(u * 2 - 1), 1.6f)) + 1.6f * Mathf.PerlinNoise(u * 9, 2) - (Mathf.Abs(a) < 0.17f ? 0.9f : 0);
                float up = v < 0.6f ? v / 0.6f : v < 0.75f ? 1 : 1 - (v - 0.75f) / 0.25f, outBy = v < 0.6f ? 0 : v < 0.75f ? (v - 0.6f) / 0.15f * 3.4f : 3.4f + (v - 0.75f) / 0.25f * 5; outBy *= 1 - Mathf.Pow(Mathf.Abs(u * 2 - 1), 3);
                float y = up * top - (v > 0.75f ? (v - 0.75f) * 8 : 0.4f), r = 7.0f + outBy + Mathf.PerlinNoise(u * 13, y * 0.35f) * 1.9f + Mathf.PerlinNoise(u * 31 + 7, y * 0.8f) * 0.8f - up * 0.9f;
                return V(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r);
            }
            var b = Place(f.position, 14, "Bridal Veil Falls rock", (k, snow, lit) =>
            {
                rocks.Sheet(46, 26, (i, j) => Wall(i / 45f, j / 25f), Vector3.up);
                foreach (int e in new[] { -1, 1 }) snow.Sheet(20, 5, (i, j) => { float u = 0.5f + e * Mathf.Lerp(0.055f, 0.49f, i / 19f); var p = Wall(u, Mathf.Lerp(0.585f, 0.82f, j / 4f)); return p + V(0, 0.05f + 0.55f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(j / 4f * Mathf.PI))) * (0.6f + Mathf.PerlinNoise(i * 0.5f, e)), 0); }, Vector3.up);
                for (int i = 0; i < 16; i++) { float a = (i * 24 - 60) * Mathf.Deg2Rad, r = 0.7f + i * 7 % 5 * 0.24f, w = 5.6f + i % 3 * 0.5f; if (Mathf.Sin(a) < -0.55f) continue; var p = V(Mathf.Cos(a) * w, 0, 0.8f + Mathf.Sin(a) * 4.6f); Crag(rocks, p, r, r, i + 200, 9, 5); snow.Heap(p + V(0, r * 0.8f, 0), r * 0.6f, r * 0.25f, 1, 0, 9, 4); }
                // The pool: dark water with a rim of ice.
                const int N = 36; var deep = Shapes.Mat(Shapes.Hex("#2C6474"), 0.95f); Vector3 E(float t, float r) => V(Mathf.Cos(t) * 5.2f * r, 0.27f, 0.4f + Mathf.Sin(t) * 4.2f * r - 1.2f * (1 - r));
                for (int i = 0; i < N; i++) { float t = i * Mathf.PI * 2 / N, q = t + Mathf.PI * 2 / N; float R(int n) => 0.72f + 0.16f * Mathf.PerlinNoise(n % N * 0.5f, 5); k.Tri(deep, V(0, 0.25f, -0.8f), E(q, 1) + V(0, -0.02f, 0), E(t, 1) + V(0, -0.02f, 0), Vector2.zero, Vector2.up, Vector2.one); k.Face(ice, E(t, R(i)), E(t, 1.06f), E(q, 1.06f), E(q, R(i + 1)), Vector2.one * 0.5f); }
                // Frozen curtains either side: columns that hang, swell and break up.
                for (int i = 0; i < 34; i++)
                {
                    int e = i % 2 == 0 ? -1 : 1; float u = 0.5f + e * (0.045f + i / 34f * 0.24f + i * 13 % 7 * 0.004f), len = (i % 5 == 0 ? 0.92f : 0.25f + i * 29 % 11 * 0.05f) * hgt * 0.8f, w = 0.2f + i * 11 % 6 * 0.05f; var top = Wall(u, 0.57f) * 0.965f; top.y = Wall(u, 0.6f).y - 0.1f; var last = top;
                    for (int n = 1; n <= 5; n++) { float t = n / 5f; var p = V(top.x * (1 - 0.03f * t), top.y - len * t, top.z * (1 - 0.05f * t)); float w0 = w * (1.15f - (t - 0.2f) * 0.9f), w1 = n == 5 ? 0.02f : w * (1.15f - t * 0.9f); k.Tube(ice, last, p, w0, 7, false, w1); last = p; }
                    if (i % 5 == 0) k.Cyl(ice, V(top.x * 0.93f, 0.1f, top.z * 0.93f), w * 2.2f, 1.1f, 8, true, 0.5f, 0.12f);
                }
            });
            b.G.rotation = f.rotation; rocks.Build(b.G, PineRock, "Cliff", true);
            // The water: strands that part and join on the way down, in front of a soft sheet.
            FallsWater = new GameObject("Falling water").transform; FallsWater.SetParent(f, false); FallsWater.localPosition = V(0, hgt / 2, -6.2f);
            var sheet = new Kit(); var foam = new Kit(); var veil = Shapes.Mat(new Color(0.80f, 0.90f, 0.96f, 0.72f), 0.85f); var white = Shapes.Mat(Shapes.Hex("#F4FAFD"), 0.6f);
            for (int n = 0; n < 12; n++) { float y1 = hgt * (0.5f - n / 12f), y0 = y1 - hgt / 12f; float W(float y) => 0.85f + (0.5f - y / hgt) * 0.75f; float Z(float y) => 0.2f + 0.75f * Mathf.Sqrt(Mathf.Max(0, 0.5f - y / hgt)); sheet.Quad(veil, V(W(y0), y0, Z(y0)), V(W(y1), y1, Z(y1)), V(-W(y1), y1, Z(y1)), V(-W(y0), y0, Z(y0)), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            for (int i = 0; i < 26; i++)
            {
                float at = Mathf.Lerp(-0.95f, 0.95f, (i * 7 % 26 + 0.5f) / 26), from = 0.5f - i * 5 % 9 * 0.06f, len = 0.3f + i * 3 % 7 * 0.09f; var last = Vector3.zero;
                for (int n = 0; n <= 7; n++) { float y = Mathf.Max(-0.49f, from - len * n / 7f); var p = V(at * (0.85f + (0.5f - y) * 0.75f) + 0.07f * Mathf.Sin(y * 17 + i), y * hgt, 0.27f + 0.75f * Mathf.Sqrt(Mathf.Max(0, 0.5f - y)) + i % 3 * 0.05f); if (n > 0 && (p - last).sqrMagnitude > 0.0001f) foam.Tube(white, last, p, 0.02f + 0.05f * Mathf.Sin((n - 0.5f) / 7f * Mathf.PI), 5, false); last = p; }
            }
            for (int i = 0; i < 14; i++) { float a = i * 0.449f; foam.Dome(white, V(Mathf.Cos(a) * (0.5f + i % 3 * 0.5f), -hgt / 2 + 0.24f, 1.0f + Mathf.Sin(a) * (0.4f + i % 2 * 0.4f)), 0.28f + i % 3 * 0.1f, 0.14f, 9, 3); }
            sheet.Build(FallsWater, "Veil", false, true); foam.Build(FallsWater, "Strands", false, true);
        }

        /// The old mine: a rock face, a timbered mouth, rails and a full ore cart.
        void MineLook(Vector3 a)
        {
            var rocks = new SnowPile();
            var b = Place(a, 24, "Silver Queen mine", (k, snow, lit) =>
            {
                // The face: a rough wall of rock bulging toward you round the opening.
                rocks.Sheet(34, 15, (i, j) =>
                {
                    float u = i / 33f, v = j / 14f, an = Mathf.Lerp(-80, 80, u) * Mathf.Deg2Rad, y = v * 9.5f, n = Mathf.PerlinNoise(u * 9, v * 5) * 2.4f + Mathf.PerlinNoise(u * 24, v * 13) * 0.9f; float z = Mathf.Sin(an) * 14, x = -14.4f + Mathf.Cos(an) * 12.8f - v * v * 7 + n; bool mouth = Mathf.Abs(z) < 2.4f && y < 4.4f; return V(mouth ? Mathf.Min(x, -1.0f) : x, y - 0.3f, z);
                }, Vector3.right);
                snow.Sheet(26, 7, (i, j) => { float u = i / 25f, v = j / 6f, an = Mathf.Lerp(-84, 84, u) * Mathf.Deg2Rad; return V(-14.4f + Mathf.Cos(an) * Mathf.Lerp(7.4f, 0, v), 8.9f + 1.8f * Mathf.Sin(v * Mathf.PI / 2) + 0.5f * Mathf.PerlinNoise(u * 6, v * 3), Mathf.Sin(an) * Mathf.Lerp(13, 0, v)); }, Vector3.up);
                for (int i = 0; i < 15; i++) { float z = (i % 2 == 0 ? 1 : -1) * (3.2f + i * 0.62f), r = 0.6f + i * 7 % 5 * 0.28f; var p = V(0.4f - i * 0.2f, 0, z); Crag(rocks, p, r, r * 1.1f, i + 60, 9, 5); snow.Heap(p + V(0, r * 0.95f, 0), r * 0.55f, 0.16f, 1, 0, 9, 4); }
                var old = Surf.Get("timber", "#5E4630", 0.7f); k.Box(Pt("#07080A", 0), V(-0.8f, 1.7f, 0), V(0.2f, 3.4f, 3.6f)); for (int s = 0; s < 3; s++) { float x = 0.35f - s * 0.55f; foreach (int e in new[] { -1, 1 }) k.Box(old, V(x, 1.7f, e * 1.85f), V(0.34f, 3.5f, 0.34f), Quaternion.Euler(e * 3, 0, 0), Vector2.one * 0.5f, true, true); k.Box(old, V(x, 3.55f, 0), V(0.38f, 0.4f, 4.7f), 0, 0.5f, true, true); }
                for (int i = 0; i < 7; i++) k.Box(old, V(-0.2f, 3.8f + i % 2 * 0.03f, -2.1f + i * 0.7f), V(1.4f, 0.12f, 0.66f), 0, 0.5f, true, true); snow.Heap(V(-0.2f, 3.84f, 0), 0.75f, 0.24f, 3.0f, 0, 14, 5);
                foreach (int s in new[] { -1, 1 }) { k.Box(PineIron, V(4, 0.11f, s * 0.55f), V(10, 0.1f, 0.06f), 0, 0.5f, true, true); k.Box(PineIron, V(4, 0.06f, s * 0.55f), V(10, 0.02f, 0.14f), 0, 0.5f, true, true); } for (float x = -0.5f; x < 8.8f; x += 0.75f) k.Box(old, V(x, 0.03f, 0), V(0.22f, 0.08f, 1.7f), ((int)(x * 7)) % 5 - 2);
                // The cart.
                var c = V(5, 0, 0); var rust = Surf.Get("corrugated", "#7A4E36", 1); foreach (int e in new[] { -1, 1 }) { foreach (var x in new[] { -0.5f, 0.5f }) { k.Tube(PineIron, c + V(x, 0.33f, e * 0.5f), c + V(x, 0.33f, e * 0.6f), 0.2f, 14); } k.Face(rust, c + V(e * -0.65f, 0.45f, e * 0.45f), c + V(e * -0.9f, 1.25f, e * 0.65f), c + V(e * 0.9f, 1.25f, e * 0.65f), c + V(e * 0.65f, 0.45f, e * 0.45f), Vector2.one); k.Face(rust, c + V(e * 0.65f, 0.45f, e * 0.45f), c + V(e * 0.9f, 1.25f, e * 0.65f), c + V(e * 0.9f, 1.25f, -e * 0.65f), c + V(e * 0.65f, 0.45f, -e * 0.45f), Vector2.one); k.Tube(PineIron, c + V(-0.9f, 1.25f, e * 0.65f), c + V(0.9f, 1.25f, e * 0.65f), 0.03f, 5); k.Tube(PineIron, c + V(e * 0.9f, 1.25f, -0.65f), c + V(e * 0.9f, 1.25f, 0.65f), 0.03f, 5); }
                k.Box(old, c + V(0, 0.42f, 0), V(1.5f, 0.1f, 0.8f), 0, 0.5f, true, true); for (int i = 0; i < 12; i++) Crag(rocks, c + V(-0.6f + i % 4 * 0.4f, 1.1f, -0.4f + i / 4 * 0.4f), 0.27f, 0.36f, i + 90, 7, 4);
            }, n => { foreach (int e in new[] { -1, 1 }) Lantern(n, V(0.55f, 2.7f, e * 1.85f), Quaternion.Euler(0, 270, 0), 1.3f); Icicles(n, V(0.5f, 3.72f, -2.3f), V(0.5f, 3.72f, 2.3f), 5, 0.7f); });
            rocks.Build(b.G, PineRock, "Rock", true);
        }
    }
}
