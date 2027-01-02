using System;
using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The first thing you see of a country: what stands outside the doors of its airport. Its flags in a row, its hello in
    /// letters as tall as you, trees and flower beds, a coffee bar and a flower stand, the bus stop, the taxi rank, and
    /// people with suitcases who've just landed or are about to go.
    public abstract partial class EuroCity
    {
        /// The flag of this country as cloth.
        Material FlagCloth()
        {
            string nation = Nations.Id(Id); return PocketPet.Look.Tex("cloth flag " + nation, () =>
            {
                const int W = 96, H = 64; var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[W * H]; var of = Nations.Flag(nation); var plain = Shapes.Hex("#F4F1E8");
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) px[y * W + x] = of == null ? (Color32)plain : of((x + 0.5f) / W, 1 - (y + 0.5f) / H); t.SetPixels32(px); t.Apply(true); return t;
            }, 1, 0.1f);
        }

        /// A flag in the wind, both sides of it, from its top corner at the pole.
        static void Waving(Kit k, Material m, Vector3 top, float yaw, float w, float h, float seed)
        {
            const int N = 7; var q = Quaternion.Euler(0, yaw, 0); Vector3 V(int i, float t) { float g = i / (float)N; return top + q * new Vector3(g * w, -t * h - g * g * 0.22f, Mathf.Sin(g * 6.6f + seed) * 0.17f * g * w * 0.5f); }
            for (int i = 0; i < N; i++) { float a = i / (float)N, b = (i + 1f) / N; k.Quad(m, V(i, 1), V(i, 0), V(i + 1, 0), V(i + 1, 1), new Vector2(a, 0), new Vector2(a, 1), new Vector2(b, 1), new Vector2(b, 0)); k.Quad(m, V(i + 1, 1), V(i + 1, 0), V(i, 0), V(i, 1), new Vector2(b, 0), new Vector2(b, 1), new Vector2(a, 1), new Vector2(a, 0)); }
        }

        Material soil => M("#4A3626", 0.05f); Material oakD => M("#6E4A2E", 0.15f); static Material lamp => Shapes.Glow(Shapes.Hex("#FFE9BE")); Material band => M(AirPaint, 0.4f);
        static readonly string[] bloom = { "#D8324A", "#F2C230", "#F4F1E8", "#8A4AB0", "#F28A3A", "#E88AB0" }; Material[] Petals { get { var m = new Material[bloom.Length]; for (int i = 0; i < m.Length; i++) m[i] = M(bloom[i], 0.1f); return m; } }
        static Rect Span(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);
        /// Somebody at a spot in the world.
        void Folk(float x, float y, float z, float yaw) { var o = P(0, 0, 0); Someone(x - o.x, y - o.y, z - o.z, yaw); }

        void Bed(Kit q, Vector3 o, float sx, float sz, int seed, float deep) { var petals = Petals; int nx = Mathf.Max(1, Mathf.RoundToInt(sx / 0.42f)), nz = Mathf.Max(1, Mathf.RoundToInt(sz / 0.42f)); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float u = (i + 0.5f) / nx - 0.5f, v = (j + 0.5f) / nz - 0.5f; var p = o + new Vector3(u * sx, deep, v * sz); int n = (i * 7 + j * 3 + seed) % 11; q.Dome(green, p, 0.24f, 0.26f + n * 0.012f, 6, 3); if (n < 8) q.Dome(petals[(i / 3 + j + seed) % petals.Length], p + new Vector3(0.05f, 0.2f + n * 0.012f, 0.04f), 0.1f, 0.12f, 5, 2); } }

        /// A coffee bar on wheels: the striped roof, the machine, pastries under glass, somebody pouring and somebody waiting.
        void CoffeeBar(Abroad.Land l, Vector3 at)
        {
            var up = Vector3.up;
            float x = at.x, z = at.z; Vector3 A(float a, float h, float c) => new Vector3(a, at.y - 0.1f + h, c);  l.Solid(Span(x - 1.9f, z - 1, x + 1.9f, z + 1)); Town.EuroThing(l, at, 2.6f, 3.4f, (k, p) =>
            {
                k.Box(band, p + up * 0.75f, new Vector3(3.4f, 0.95f, 1.5f), 0, 0.5f, true, true); k.Box(oakD, p + up * 1.27f, new Vector3(3.8f, 0.08f, 1.9f), 0, 0.5f, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl(steel, p + new Vector3(a * 1.7f, 1.27f, b * 0.8f), 0.035f, 1.35f, 6, false); k.Tube(dark, p + new Vector3(a * 1.15f, 0.3f, b * 0.72f), p + new Vector3(a * 1.15f, 0.3f, b * 0.82f), 0.3f, 12); }
                for (int i = 0; i < 8; i++) { float u = -2 + i * 0.5f; var m = i % 2 == 0 ? white : band; Vector3 V(float a, float h, float c) => p + new Vector3(a, h, c); k.Quad(m, V(u, 2.6f, 1.25f), V(u, 3.05f, 0), V(u + 0.5f, 3.05f, 0), V(u + 0.5f, 2.6f, 1.25f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, V(u + 0.5f, 2.6f, -1.25f), V(u + 0.5f, 3.05f, 0), V(u, 3.05f, 0), V(u, 2.6f, -1.25f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Box(m, V(u + 0.25f, 2.5f, 1.25f), new Vector3(0.5f, 0.24f, 0.03f)); k.Box(m, V(u + 0.25f, 2.5f, -1.25f), new Vector3(0.5f, 0.24f, 0.03f)); }
            }, (k, p) =>
            {
                var o = p + new Vector3(-0.9f, 1.31f, -0.2f); k.Box(steel, o + up * 0.28f, new Vector3(0.9f, 0.5f, 0.55f), 0, 0.5f); k.Box(dark, o + new Vector3(0, 0.3f, 0.29f), new Vector3(0.7f, 0.16f, 0.03f)); foreach (float u in new[] { -0.2f, 0.2f }) { k.Tube(dark, o + new Vector3(u, 0.16f, 0.3f), o + new Vector3(u, 0.13f, 0.48f), 0.025f, 6); k.Cyl(white, o + new Vector3(u, 0, 0.38f), 0.045f, 0.08f, 8); } for (int i = 0; i < 10; i++) k.Cyl(white, o + new Vector3(-0.36f + i % 5 * 0.18f, 0.53f + i / 5 * 0.07f, 0), 0.05f, 0.07f, 8);
                for (int s = 0; s < 3; s++) { var c = p + new Vector3(0.2f + s * 0.55f, 1.31f, 0.2f); k.Dome(glass, c, 0.22f, 0.26f, 10, 4); k.Cyl(marble, c, 0.24f, 0.03f, 12); for (int i = 0; i < 5; i++) { float t = i * 1.257f; k.Dome(s == 0 ? M("#C88A3E", 0.3f) : s == 1 ? M("#8A4A22", 0.3f) : M("#E8B85A", 0.3f), c + new Vector3(Mathf.Cos(t) * 0.12f, 0.03f, Mathf.Sin(t) * 0.12f), 0.055f, 0.06f, 6, 2); } }
                k.Dome(lamp, p + up * 2.45f, 0.1f, 0.14f, 8, 3); k.Box(dark, p + new Vector3(1.2f, 0.78f, 0.77f), new Vector3(0.8f, 0.6f, 0.03f)); for (int i = 0; i < 4; i++) k.Box(white, p + new Vector3(1.1f, 0.96f - i * 0.12f, 0.79f), new Vector3(0.5f - i % 2 * 0.1f, 0.03f, 0.01f));
            }); Letters(A(x, 0.9f, z + 0.78f) + Vector3.left * 0.5f, 0, "ESPRESSO", "#FFFFFF", 1.9f, 0.34f); Folk(x, at.y, z - 1.5f, 0); Folk(x + 0.4f, at.y, z + 2, 180);
        }

        /// A stand with three steps of cut flowers in buckets.
        void FlowerStand(Abroad.Land l, Vector3 at)
        {
            var up = Vector3.up;
            var petals = Petals;
            float x = at.x, z = at.z; Vector3 A(float a, float h, float c) => new Vector3(a, at.y - 0.1f + h, c);  l.Solid(Span(x - 2, z - 0.9f, x + 2, z + 0.9f)); Town.EuroThing(l, at, 2.4f, 2.8f, (k, p) =>
            {
                for (int s = 0; s < 3; s++) k.Box(oakD, p + new Vector3(0, 0.28f + s * 0.32f, 0.6f - s * 0.5f), new Vector3(3.8f, 0.06f, 0.5f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Cyl(steel, p + new Vector3(e * 1.9f, 0, -0.75f), 0.03f, 2.6f, 6, false); k.Cyl(steel, p + new Vector3(e * 1.9f, 0, 0.8f), 0.03f, 2.2f, 6, false); for (int s = 0; s < 3; s++) k.Box(oakD, p + new Vector3(e * 1.85f, 0.14f + s * 0.16f, 0.6f - s * 0.5f), new Vector3(0.06f, 0.28f + s * 0.32f, 0.06f)); }
                for (int i = 0; i < 8; i++) { float u = -2 + i * 0.5f; Vector3 V(float a, float h, float c) => p + new Vector3(a, h, c); var m = i % 2 == 0 ? white : petals[0]; k.Quad(m, V(u, 2.15f, 1.1f), V(u, 2.62f, -0.8f), V(u + 0.5f, 2.62f, -0.8f), V(u + 0.5f, 2.15f, 1.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, V(u + 0.5f, 2.13f, 1.1f), V(u + 0.5f, 2.6f, -0.8f), V(u, 2.6f, -0.8f), V(u, 2.13f, 1.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            }, (k, p) => { for (int s = 0; s < 3; s++) for (int i = 0; i < 8; i++) { var o = p + new Vector3(-1.66f + i * 0.475f, 0.31f + s * 0.32f, 0.6f - s * 0.5f); k.Cyl(i % 3 == 0 ? steel : dark, o, 0.13f, 0.26f, 9, true, 0.5f, 0.16f); var m = petals[(i + s * 2) % petals.Length]; for (int j = 0; j < 7; j++) { float t = j * 0.9f; var c = o + new Vector3(Mathf.Cos(t) * 0.13f, 0.4f + j % 3 * 0.06f, Mathf.Sin(t) * 0.13f); k.Tube(green, o + up * 0.24f, c, 0.012f, 3); k.Dome(m, c, 0.065f, 0.08f, 6, 3); } } });
            Folk(x + 1.2f, at.y, z + 1.7f, 190);
        }

        /// A glass shelter with a bench, the sign and the timetable.
        void BusStop(Abroad.Land l, Vector3 at)
        {
            var up = Vector3.up;
            float x = at.x, z = at.z; Vector3 A(float a, float h, float c) => new Vector3(a, at.y - 0.1f + h, c);  l.Solid(Span(x - 2.6f, z - 1.05f, x + 2.6f, z - 0.9f)); l.Solid(Span(x + 3.3f, z + 0.9f, x + 3.5f, z + 1.1f)); Town.EuroThing(l, at, 3.6f, 3.2f, (k, p) =>
            {
                k.Box(glass, p + new Vector3(0, 1.3f, -0.98f), new Vector3(5, 2.1f, 0.04f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(glass, p + new Vector3(e * 2.55f, 1.3f, -0.45f), new Vector3(0.04f, 2.1f, 1), 0, 0.5f, true, true); k.Cyl(steel, p + new Vector3(e * 2.55f, 0, -0.98f), 0.05f, 2.5f, 8, false); k.Cyl(steel, p + new Vector3(e * 2.55f, 0, 0.1f), 0.05f, 2.5f, 8, false); } k.Box(band, p + new Vector3(0, 2.55f, -0.3f), new Vector3(5.6f, 0.14f, 1.9f), 0, 0.5f, true, true); k.Box(oakD, p + new Vector3(-0.6f, 0.46f, -0.68f), new Vector3(3, 0.06f, 0.4f), 0, 0.5f, true, true); foreach (float u in new[] { -1.8f, 0.6f }) k.Box(steel, p + new Vector3(u, 0.22f, -0.68f), new Vector3(0.06f, 0.44f, 0.34f));
                k.Cyl(steel, p + new Vector3(3.4f, 0, 1), 0.045f, 2.9f, 8); k.Box(band, p + new Vector3(3.4f, 2.6f, 1), new Vector3(0.7f, 0.7f, 0.06f), 0, 0.5f, true, true); k.Box(white, p + new Vector3(3.4f, 1.55f, 1), new Vector3(0.5f, 0.75f, 0.05f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(dark, p + new Vector3(3.4f, 1.82f - i * 0.1f, 1.03f), new Vector3(0.36f - i % 3 * 0.05f, 0.025f, 0.01f));
            }); Letters(A(x + 3.4f, 2.7f, z + 1.05f), 0, "BUS", "#FFFFFF", 0.6f, 0.3f); Letters(A(x + 3.4f, 2.7f, z + 0.95f), 180, "BUS", "#FFFFFF", 0.6f, 0.3f); Folk(x - 1.4f, at.y, z - 0.2f, 20); Folk(x + 1.6f, at.y, z + 0.3f, -60);
        }

        /// TAXI, lit, on a pole.
        void TaxiSign(Abroad.Land l, Vector3 at)
        {
            var up = Vector3.up;
            float x = at.x, z = at.z; Vector3 A(float a, float h, float c) => new Vector3(a, at.y - 0.1f + h, c);  l.Solid(Span(x - 0.15f, z - 0.15f, x + 0.15f, z + 0.15f)); var yellow = Shapes.Glow(Shapes.Hex("#F2C230")); Town.EuroThing(l, at, 1, 3.4f, (k, p) => { k.Cyl(steel, p, 0.06f, 2.6f, 8, false); k.Box(dark, p + up * 2.8f, new Vector3(1.7f, 0.62f, 0.24f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(yellow, p + new Vector3(0, 2.8f, e * 0.125f), new Vector3(1.58f, 0.5f, 0.01f)); });
            Letters(A(x, 2.9f, z + 0.15f), 0, "TAXI", "#22262A", 1.3f, 0.36f); Letters(A(x, 2.9f, z - 0.15f), 180, "TAXI", "#22262A", 1.3f, 0.36f);
        }

        static readonly string[] bags = { "#C8322E", "#1F3F8E", "#22262A", "#2E8E6E", "#E0A030", "#7A3A8E" };
        /// Somebody with n suitcases beside them.
        void Traveler(Abroad.Land l, Vector3 spot, float yaw, int n, int first)
        {
            var up = Vector3.up;
            Folk(spot.x, spot.y, spot.z, yaw); for (int i = 0; i < n; i++) { var turn = Quaternion.Euler(0, yaw, 0); var at = spot + turn * new Vector3(0.55f + i * 0.4f, 0, 0.1f); var m = M(bags[(first + i * 2) % bags.Length], 0.5f); float h = i == 0 ? 0.68f : 0.5f; Town.EuroThing(l, at, 0.6f, 1.1f, (k, p) => { k.Box(m, p + up * (h / 2 + 0.07f), new Vector3(0.42f, h, 0.24f), turn, Vector2.one, true, true); }, (k, p) => { for (int j = -1; j < 2; j++) k.Box(dark, p + turn * new Vector3(j * 0.12f, h / 2 + 0.07f, 0.125f), new Vector3(0.02f, h - 0.06f, 0.01f), turn, Vector2.one); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, p + turn * new Vector3(e * 0.12f, h + 0.07f, -0.06f), p + turn * new Vector3(e * 0.12f, h + 0.42f, -0.06f), 0.01f, 4); k.Tube(dark, p + turn * new Vector3(e * 0.16f - 0.02f, 0.045f, 0), p + turn * new Vector3(e * 0.16f + 0.02f, 0.045f, 0), 0.045f, 8); } k.Tube(dark, p + turn * new Vector3(-0.13f, h + 0.42f, -0.06f), p + turn * new Vector3(0.13f, h + 0.42f, -0.06f), 0.016f, 5); }); }
        }

        IEnumerator Arrivals(Abroad.Land l)
        {
            const float Strip = -992; var nation = Nations.In(Id); var flag = FlagCloth(); var band = M(AirPaint, 0.4f); var up = Vector3.up; Vector3 A(float x, float y, float z) => l.W(x, y, z); var petals = Petals;

            // The road into town leaves here too, somewhere else in every city: nothing stands on it.
            bool Free(float x, float z, float r) { for (int i = -2; i < 3; i++) { var w = A(x + r * i / 2, 0, z); if (L.OnRoad(new Vector2(w.x, w.z))) return false; } return true; }

            // ---------- The flags, six either side of the crossing: the country's, the airline's color between them ----------
            for (int i = 0; i < 12; i++)
            {
                float x = i < 6 ? -2214 + i * 7 : -2121 + (i - 6) * 7; if (!Free(x, Strip, 1.2f)) continue; var at = A(x, 0, Strip); bool own = i % 2 == 0; l.Solid(l.R(x - 0.2f, Strip - 0.2f, x + 0.2f, Strip + 0.2f)); float seed = i * 1.7f;
                Town.EuroThing(l, at, 3, 9.4f, (k, p) => { k.Cyl(stone, p, 0.3f, 0.32f, 10); k.Cyl(white, p, 0.075f, 9, 8, true, 0.5f, 0.05f); k.Dome(gold, p + up * 9, 0.11f, 0.2f, 8, 4); Waving(k, own ? flag : band, p + new Vector3(0.06f, 8.8f, 0), 0, 2.7f, 1.8f, seed); });
            }
            yield return null;

            // ---------- Hello, across the road from the doors ----------
            foreach (int e in new[] { -1, 1 })
            {
                float x = -2150 + e * 13, half = 6.4f; if (!Free(x, Strip, half + 0.6f)) continue; var at = A(x, 0, Strip); l.Solid(l.R(x - half, Strip - 1, x + half, Strip + 1)); int seed = e + 3;
                Town.EuroThing(l, at, half + 0.3f, 2.4f, (k, p) => { k.Block(band, p, new Vector3(half * 2, 1.95f, 0.5f), 0, 0.5f); k.Block(stone, p + up * 1.95f, new Vector3(half * 2 + 0.16f, 0.14f, 0.66f), 0, 0.5f); foreach (int c in new[] { -1, 1 }) k.Block(stone, p + new Vector3(c * (half - 0.15f), 0, 0), new Vector3(0.5f, 2.2f, 0.72f), 0, 0.5f); k.Block(stone, p + new Vector3(0, 0, -0.9f), new Vector3(half * 2, 0.36f, 0.16f), 0, 0.5f); k.Block(stone, p + new Vector3(0, 0, 0.9f), new Vector3(half * 2, 0.36f, 0.16f), 0, 0.5f); foreach (float z in new[] { -0.54f, 0.54f }) k.Block(soil, p + new Vector3(0, 0, z), new Vector3(half * 2, 0.3f, 0.6f), 0, 0.5f); },
                    (k, p) => { foreach (float z in new[] { -0.54f, 0.54f }) Bed(k, p + new Vector3(0, 0, z), half * 2 - 0.2f, 0.5f, seed, 0.28f); });
                Letters(at + new Vector3(0, 1.3f, -0.28f), 180, e > 0 ? Nations.PortOf(Id).Style.Name : nation.Hello, "#FFFFFF", half * 2 - 1.6f, 0.95f); Letters(at + new Vector3(0, 1.3f, 0.28f), 0, e > 0 ? nation.Hello : Nations.PortOf(Id).Style.Name, "#FFFFFF", half * 2 - 1.6f, 0.95f);
            }
            yield return null;

            // ---------- Trees and lamps down the strip, flowers round the pillars on the pavement ----------
            for (int i = 0; i < 16; i++) { float x = -2405 + i * 34; if (x > -2222 && x < -2078) continue; if (Free(x, Strip, 2)) Town.EuroTree(l, A(x, 0, Strip), StreetTree, 7.5f + i % 3); if (Free(x + 17, Strip, 1)) Town.EuroLamp(l, A(x + 17, 0, Strip), 1, 0); }
            for (float x = -2395; x < -1900; x += 31) if (Free(x, -926.5f, 2.4f)) Town.EuroTree(l, A(x, 0, -926.5f), YardTree, 5.5f + Mathf.Abs(x) % 3);
            foreach (int b in new[] { 1, 2, 4, 6, 8, 9 })
            {
                float x = -2300 + b * 30, z = -1011.6f; l.Solid(l.R(x - 1.3f, z - 1.3f, x + 1.3f, z + 1.3f)); int seed = b;
                Town.EuroThing(l, A(x, 0.1f, z), 1.6f, 1.2f, (k, p) => { k.Cyl(stone, p, 1.5f, 0.55f, 16, false); k.Cyl(soil, p, 1.34f, 0.5f, 16); k.Tube(band, p + up * 0.5f, p + up * 0.58f, 1.53f, 16); }, (k, p) => { for (int i = 0; i < 14; i++) { float t = i * Mathf.PI / 7; var c = p + new Vector3(Mathf.Cos(t), 0.5f, Mathf.Sin(t)) * 1; c.y = p.y + 0.5f; k.Dome(green, c, 0.26f, 0.36f, 6, 3); k.Dome(petals[(i / 2 + seed) % petals.Length], c + up * 0.28f, 0.13f, 0.15f, 6, 2); } });
            }
            yield return null;

            // ---------- A coffee bar on wheels and a flower stand ----------
            CoffeeBar(l, A(-2185, 0.1f, -1014.5f));
            FlowerStand(l, A(-2068, 0.1f, -1015.5f));
            yield return null;

            // ---------- The bus stop, the taxi sign, and the travelers ----------
            BusStop(l, A(-2030, 0.1f, -1009.5f));
            TaxiSign(l, A(-2089.5f, 0.1f, -1006.6f));
            int who = 0; foreach (var (x, z, yaw, n) in new[] { (-2168f, -1009.6f, 40f, 2), (-2166.6f, -1008.8f, 220, 1), (-2136, -1014.4f, 200, 1), (-2128, -1009.2f, 0, 2), (-2094, -1008.4f, 20, 2), (-2105, -1009, -30, 1), (-2198, -1009.4f, 90, 1), (-2236, -1013, 170, 2), (-2256, -1008.6f, 10, 1), (-2052, -1009, 60, 1) }) Traveler(l, A(x, 0.1f, z), yaw, n, who++);
        }
    }
}
