using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Harbor: timber sheds with shops in them, a boat yard, the quay, the docks and the boats,
    /// and Coastal Air Tours with its helicopter.
    public partial class Town
    {
        /// A round-sided body along a line: `mid` is its middle at u (0 to 1), `half` its half width and half height.
        static void Loft(Kit k, Material m, System.Func<float, Vector3> mid, System.Func<float, Vector2> half, Quaternion turn, int n = 12, int sides = 14)
        {
            Vector3 P(float u, int s) { float a = s * Mathf.PI * 2 / sides; var h = half(u); return mid(u) + turn * V(Mathf.Cos(a) * h.x, Mathf.Sin(a) * h.y, 0); }
            for (int i = 0; i < n; i++) for (int s = 0; s < sides; s++)
            {
                float u0 = i / (float)n, u1 = (i + 1) / (float)n; k.Quad(m, P(u0, s), P(u0, s + 1), P(u1, s + 1), P(u1, s), new Vector2(s, i) / 2, new Vector2(s + 1, i) / 2, new Vector2(s + 1, i + 1) / 2, new Vector2(s, i + 1) / 2);
            }
        }

        /// A boat, bow toward +z, its waterline at the pen's height. kind: 0 sailboat, 1 motor yacht, 2 fishing boat, 3 wooden runabout.
        static void Boat(Pen p, int kind, float len, string hull, int seed)
        {
            var k = p.K; var side = Pt(hull, 0.7f); var white = Pt("#F6F4EC", 0.6f); var deck = kind == 3 ? Sf("planks", "#9A5A32") : kind == 1 ? Pt("#E9E4D8", 0.4f) : Sf("planks", "#C6A577"); var steel = Pt("#C4CACF", 0.8f); var glass = Pt("#22313D", 0.85f); var o = Vector2.zero;
            float beam = Mathf.Min(1.75f, len * 0.15f), free = kind == 1 ? 1.35f : kind == 3 ? 0.7f : 0.95f; const int N = 14;
            float B(float t) => beam * (t < 0.55f ? Mathf.Lerp(kind == 0 ? 0.62f : 0.9f, 1, Mathf.Sin(t / 0.55f * Mathf.PI / 2)) : Mathf.Sqrt(Mathf.Max(0.0004f, 1 - Mathf.Pow((t - 0.55f) / 0.45f, 2.1f))));
            float S(float t) => free * (1 + 0.32f * t * t * t + (kind == 0 ? 0.08f * (1 - t) : 0)); float Z(float t, float up) => (t - 0.5f) * len + (t > 0.6f ? (t - 0.6f) * up * len * 0.14f : 0);
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, b = (i + 1) / (float)N;
                foreach (int e in new[] { -1, 1 })
                {
                    Vector3 K(float t) => p.P(e * 0.02f, -0.45f, Z(t, 0)); Vector3 C(float t) => p.P(e * B(t) * 0.78f, 0.12f, Z(t, 0.35f)); Vector3 M(float t) => p.P(e * B(t) * 0.97f, S(t) * 0.72f, Z(t, 0.8f)); Vector3 T(float t) => p.P(e * B(t), S(t), Z(t, 1));
                    void Q(Material m, Vector3 q0, Vector3 q1, Vector3 q2, Vector3 q3) { if (e > 0) k.Quad(m, q0, q1, q2, q3, o, o, o, o); else k.Quad(m, q3, q2, q1, q0, o, o, o, o); }
                    Q(Pt("#8A2F2A", 0.3f), K(a), C(a), C(b), K(b)); Q(side, C(a), M(a), M(b), C(b)); Q(kind == 3 ? side : white, M(a), T(a), T(b), M(b)); k.Tube(kind == 3 ? steel : side, T(a), T(b), 0.035f, 5);
                }
                k.Quad(deck, p.P(-B(a) * 0.97f, S(a) - 0.06f, Z(a, 1)), p.P(-B(b) * 0.97f, S(b) - 0.06f, Z(b, 1)), p.P(B(b) * 0.97f, S(b) - 0.06f, Z(b, 1)), p.P(B(a) * 0.97f, S(a) - 0.06f, Z(a, 1)), new Vector2(-B(a), Z(a, 1)) / 2, new Vector2(-B(b), Z(b, 1)) / 2, new Vector2(B(b), Z(b, 1)) / 2, new Vector2(B(a), Z(a, 1)) / 2);
            }
            // The stern.
            { float b0 = B(0), y = S(0), z = -len / 2; k.Quad(kind == 3 ? side : white, p.P(-b0, y, z), p.P(b0, y, z), p.P(b0 * 0.78f, 0.12f, z), p.P(-b0 * 0.78f, 0.12f, z), o, o, o, o); k.Tri(side, p.P(-b0 * 0.78f, 0.12f, z), p.P(b0 * 0.78f, 0.12f, z), p.P(0, -0.45f, z), o, o, o); }
            void Cabin(Material m, float z0, float z1, float w, float y0, float high, float rake, bool windows)
            {
                var c = new[] { p.P(-w, y0, z0), p.P(w, y0, z0), p.P(w, y0, z1), p.P(-w, y0, z1) }; var t = new[] { p.P(-w * 0.9f, y0 + high, z0 + rake * 0.25f), p.P(w * 0.9f, y0 + high, z0 + rake * 0.25f), p.P(w * 0.86f, y0 + high, z1 - rake), p.P(-w * 0.86f, y0 + high, z1 - rake) };
                for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; k.Quad(m, c[i], t[i], t[j], c[j], o, o, o, o); if (!windows) continue; Vector3 L(float u, float v) => Vector3.Lerp(Vector3.Lerp(c[i], c[j], u), Vector3.Lerp(t[i], t[j], u), v) + Vector3.Cross(t[i] - c[i], c[j] - c[i]).normalized * 0.02f; float u0 = i % 2 == 0 ? 0.07f : 0.06f; k.Quad(glass, L(u0, 0.4f), L(u0, 0.86f), L(1 - u0, 0.86f), L(1 - u0, 0.4f), o, o, o, o); for (int s = 1; s < 4; s++) k.Tube(m, L(s / 4f, 0.4f), L(s / 4f, 0.86f), 0.022f, 4, false); }
                k.Quad(m, t[0], t[3], t[2], t[1], o, o, o, o);
            }
            float d0 = free + 0.0f;
            if (kind == 0)
            {
                Cabin(white, -len * 0.12f, len * 0.2f, beam * 0.62f, d0, 0.5f, 0.5f, true); float mast = len * 1.25f, mz = len * 0.1f; p.Tube(steel, V(0, d0, mz), V(0, d0 + mast, mz), 0.07f, 8); p.Tube(steel, V(0, d0 + 1.25f, mz), V(0, d0 + 1.15f, -len * 0.42f), 0.05f, 7);
                Loft(k, Sf("weave", seed % 2 == 0 ? "#2F5F9A" : "#B8402E"), u => p.P(0, d0 + 1.36f - 0.06f * u, Mathf.Lerp(mz - 0.1f, -len * 0.41f, u)), u => new Vector2(0.13f, 0.2f) * (1 - u * 0.45f), p.Turn, 6, 9);
                foreach (var q in new[] { V(0, S(1), Z(0.99f, 1)), V(0, S(0), -len / 2), V(beam, d0, mz), V(-beam, d0, mz) }) p.Tube(steel, V(0, d0 + mast * 0.97f, mz), q, 0.012f, 4); foreach (int e in new[] { -1, 1 }) p.Tube(steel, V(0, d0 + mast * 0.55f, mz), V(e * beam * 0.6f, d0 + mast * 0.55f, mz), 0.025f, 5);
                Loft(k, Sf("weave", "#F2EEE2"), u => Vector3.Lerp(p.P(0, S(1) + 0.3f, Z(0.97f, 1)), p.P(0, d0 + mast * 0.9f, mz + 0.15f), u), u => new Vector2(0.09f, 0.09f) * (1.2f - u), p.Turn, 5, 8);
            }
            else if (kind == 1)
            {
                Cabin(white, -len * 0.26f, len * 0.24f, beam * 0.78f, d0, 1.35f, 1.3f, true); Cabin(white, -len * 0.18f, len * 0.08f, beam * 0.62f, d0 + 1.35f, 0.65f, 0.5f, false); Cabin(glass, len * 0.02f, len * 0.1f, beam * 0.58f, d0 + 1.9f, 0.5f, 0.35f, false);
                foreach (int e in new[] { -1, 1 }) { p.Tube(steel, V(e * beam * 0.5f, d0 + 1.9f, -len * 0.15f), V(e * beam * 0.45f, d0 + 3.1f, -len * 0.13f), 0.04f, 6); } p.K.Box(white, p.P(0, d0 + 3.15f, -len * 0.1f), V(beam * 1.2f, 0.08f, len * 0.16f), p.Turn, Vector2.one, true, true); p.K.Dome(white, p.P(0, d0 + 3.2f, -len * 0.12f), 0.26f, 0.22f, 12, 4); Bit(p, side, -beam * 0.79f, beam * 0.79f, d0 + 1.32f, d0 + 1.4f, -len * 0.26f, len * 0.13f);
            }
            else if (kind == 2)
            {
                Bit(p, white, -0.5f, 0.5f, d0 - 0.05f, d0 + 0.85f, -0.6f, 0.3f); Bit(p, glass, -0.5f, 0.5f, d0 + 0.85f, d0 + 1.35f, 0.18f, 0.24f); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -0.85f, 0.35f }) p.Tube(steel, V(e * 0.75f, d0 - 0.05f, z), V(e * 0.7f, d0 + 2.05f, z), 0.03f, 6);
                p.K.Box(Sf("weave", seed % 2 == 0 ? "#2F7F86" : "#F4F1E8"), p.P(0, d0 + 2.1f, -0.25f), V(1.75f, 0.08f, 1.7f), p.Turn, Vector2.one, true, true); for (int i = 0; i < 4; i++) p.Tube(Pt("#2B2E33"), V(-0.6f + i * 0.4f, d0 + 2.1f, -1.1f), V(-0.7f + i * 0.46f, d0 + 3.7f, -1.7f), 0.016f, 4);
                foreach (int e in len > 9 ? new[] { -1, 1 } : new[] { 0 }) { Bit(p, Pt("#1F2328", 0.6f), e * 0.42f - 0.2f, e * 0.42f + 0.2f, 0.55f, 1.35f, -len / 2 - 0.55f, -len / 2 - 0.05f); Bit(p, Pt("#1F2328", 0.6f), e * 0.42f - 0.08f, e * 0.42f + 0.08f, -0.5f, 0.55f, -len / 2 - 0.4f, -len / 2 - 0.15f); }
            }
            else
            {
                Bit(p, glass, -beam * 0.7f, beam * 0.7f, d0, d0 + 0.36f, len * 0.1f, len * 0.13f); var hide = Sf("leather", "#C9402E"); foreach (float z in new[] { -0.4f, -1.6f }) { Bit(p, hide, -beam * 0.75f, beam * 0.75f, d0 - 0.05f, d0 + 0.18f, z - 0.45f, z); Bit(p, hide, -beam * 0.75f, beam * 0.75f, d0 + 0.1f, d0 + 0.5f, z - 0.6f, z - 0.45f); }
            }
        }

        static readonly string[] HullPaint = { "#F4F1EA", "#1F3A5F", "#B8402E", "#2E7F86", "#2F5F4A", "#E9C98A" };

        void Harbor()
        {
            var area = Rect.MinMaxRect(HarborWest, -762, RiverW, -646); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(area);
            var quay = Rect.MinMaxRect(HarborWest, -680, RiverW, -646.2f); k.Ground(Sf("slabs", "#C2BAAA"), quay, 0.02f); Map.Add((quay, MapLot, 3));
            var wall = Sf("ashlar", "#A79C8A"); var cap = Sf("concrete", "#CFC8BA"); k.Box(wall, V(area.center.x, OceanY / 2 - 0.6f, -680.25f), V(area.width, -OceanY + 1.2f, 0.6f)); k.Box(cap, V(area.center.x, 0.12f, -680.1f), V(area.width, 0.24f, 0.7f)); k.Box(wall, V(HarborWest, OceanY / 2 - 0.6f, -687), V(0.5f, -OceanY + 1.2f, 14));
            var plank = Sf("planks", "#A48A68"); var beam = Sf("timber", "#6E563E"); var pile = Sf("timber", "#5E4A38"); var iron = Pt("#2B3034", 0.45f); var rng = new System.Random(31); int row = 0;
            for (float x = HarborWest + 14; x < RiverW - 8; x += 26, row++)
            {
                k.Box(plank, V(x, -0.03f, -720), V(3, 0.16f, 80)); foreach (int e in new[] { -1, 1 }) k.Box(beam, V(x + e * 1.4f, -0.22f, -720), V(0.18f, 0.26f, 80), 0, 0.5f, false, true);
                for (float z = -684; z > -761; z -= 7.5f) foreach (int e in new[] { -1, 1 }) { k.Cyl(pile, V(x + e * 1.62f, OceanY - 1.4f, z), 0.17f, -OceanY + 2.4f, 9); k.Cyl(Pt("#E9E4D8", 0.3f), V(x + e * 1.62f, 1.0f, z), 0.2f, 0.09f, 9, true, 0.5f, 0.08f); }
                float dx = x; bool rentals = Mathf.Abs(x - MarinaDockX) < 1;
                fronts.Details.Add(d =>
                {
                    for (float z = -688; z > -758; z -= 14) foreach (int e in new[] { -1, 1 })
                    {
                        // A power post, a cleat, a dock box.
                        var at = V(dx + e * 1.25f, 0.05f, z + 5.5f); d.Block(Pt("#F2F0E8", 0.4f), at, V(0.2f, 0.95f, 0.2f)); d.Box(Pt("#2F6FC0", 0.5f), at + V(0, 1.02f, 0), V(0.24f, 0.14f, 0.24f)); d.Box(iron, V(dx + e * 1.3f, 0.12f, z), V(0.08f, 0.1f, 0.36f)); d.Box(iron, V(dx + e * 1.3f, 0.18f, z), V(0.09f, 0.05f, 0.56f)); if (e > 0) { d.Block(Pt("#F2F0E8", 0.35f), V(dx + 1.15f, 0.05f, z + 3.4f), V(0.55f, 0.5f, 1.1f)); d.Box(Pt("#DAD6CA", 0.35f), V(dx + 1.15f, 0.58f, z + 3.4f), V(0.6f, 0.06f, 1.16f)); }
                    }
                    for (int i = 0; i < 3; i++) d.Ring(Pt("#D9C59A"), V(dx + 0.9f, 0.05f + i * 0.04f, -702), 0.26f - i * 0.04f, 0.045f, 14);
                });
                foreach (var side in new[] { -1, 1 })
                    for (float z = -688; z > -756; z -= 14)
                    {
                        if (rng.NextDouble() < 0.3 || rentals) continue;
                        float len = 8 + (float)rng.NextDouble() * 6; int pick = rng.Next(5); double mast = rng.NextDouble(); float bx = x + side * 5.5f;
                        Moored.Add(new Rect(bx - 2.2f, z - len / 2 - 0.8f, 4.4f, len + 1.6f));
                        int kind = mast < 0.4 ? 0 : len > 11 ? 1 : pick % 2 == 0 ? 2 : 3, seed = (int)(z * 3 + x); string paint = HullPaint[(pick + row) % 6]; float yaw = side < 0 ? 0 : 180; var spot = V(bx, OceanY, z);
                        Pen At(Kit q) { var p = PenAt(q, spot, yaw); return p; }
                        Boat(At(k), kind, len, paint, seed); fronts.Details.Add(d => { var p = At(d); foreach (float t in new[] { -0.4f, 0.35f }) d.Tube(Pt("#D9C59A"), V(dx + side * 1.3f, 0.15f, z + t * len), V(bx - side * 1.3f, OceanY + 1.0f, z + t * len * 0.9f), 0.018f, 5); BoatTrim(p, kind, len, seed); });
                    }
            }
            // Along the quay: a chain between posts, lamps, benches, crab pots, gulls.
            for (float x = HarborWest + 5; x < RiverW - 2; x += 4)
            {
                bool gate = false; for (float dock = HarborWest + 14; dock < RiverW - 8; dock += 26) gate |= Mathf.Abs(x - dock) < 2.6f; if (gate) continue;
                k.Cyl(iron, V(x, 0.24f, -679.9f), 0.13f, 0.5f, 10, true, 0.5f, 0.1f); k.Cyl(iron, V(x, 0.74f, -679.9f), 0.19f, 0.12f, 10);
            }
            for (float x = HarborWest + 3; x < RiverW - 2; x += 17) { GlobeLamp(k, lit, V(x, 0, -678.4f), 4.1f); }
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, V(0, 0, 0)); for (float x = HarborWest + 25; x < RiverW - 10; x += 26) Bench(n, x, -677.6f, 180);
                for (int i = 0; i < 9; i++) { float x = HarborWest + 60 + i % 3 * 1.05f, y = 0.03f + i / 3 * 0.46f; CrabPot(d, V(x, y, -676.6f)); }
                for (int i = 0; i < 10; i++) Gull(d, V(HarborWest + 8 + i * 15.7f, i % 3 == 0 ? 0.86f : 0.03f, i % 3 == 0 ? -679.9f : -676 - i % 4), i * 73);
            });
            // Palms in planters, an old anchor, picnic tables under umbrellas.
            for (float x = HarborWest + 27; x < 700; x += 26)
            {
                var c = V(x, 0, -664); k.Block(Sf("ashlar", "#BDB19C"), c, V(3.2f, 0.55f, 3.2f)); k.Box(Sf("concrete", "#D9D2C4"), c + Vector3.up * 0.58f, V(3.4f, 0.08f, 3.4f), 0, 0.5f, true); Palm(c + Vector3.up * 0.4f, 8.2f); Solids.Add(new Rect(x - 1.7f, -665.7f, 3.4f, 3.4f));
                int seed = (int)x; fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); for (int i = 0; i < 7; i++) { float a = i * 0.9f; Shrub(n, c.x + Mathf.Cos(a) * 1.1f, c.z + Mathf.Sin(a) * 1.1f, 0.34f, i % 2 == 0 ? "5F8A4A" : "6FA05A", i % 3 == 0 ? "#E8567A" : "#F2A23A", seed + i, 0.6f); } });
            }
            { var c = V(HarborWest + 14, 0, -663); k.Cyl(Sf("ashlar", "#BDB19C"), c, 1.5f, 0.5f, 18); k.Tube(iron, c + V(-0.6f, 0.6f, 0), c + V(0.55f, 3.3f, 0), 0.13f, 9); k.Tube(iron, c + V(0.05f, 3.0f, -0.8f), c + V(0.75f, 2.75f, 0.8f), 0.08f, 8); Hoop(k, iron, c + V(0.65f, 3.5f, 0), Vector3.forward, 0.24f, 0.05f, 0, 360, 16); Hoop(k, iron, c + V(-0.05f, 1.75f, 0), Vector3.forward, 1.15f, 0.12f, 170, 325, 16); Solids.Add(new Rect(c.x - 1.5f, c.z - 1.5f, 3, 3)); }
            fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); for (int i = 0; i < 6; i++) { float x = HarborWest + 38 + i * 13 + (i % 2) * 2; Picnic(n, x, -670.5f, i * 37, i); Parasol(n, x + 1.4f, -670.5f, 2.5f, 1.5f, i % 2 == 0 ? "#1F3A5F" : "#B8402E", "#F4F1EA"); } });
            // Paving with dark bands, a plank walk along the water, a compass rose set in the stone.
            { var band = Sf("slabs", "#8F8878"); k.Ground(Sf("planks", "#A9845C"), Rect.MinMaxRect(HarborWest, -679.7f, RiverW, -675.2f), 0.028f); k.Box(Sf("timber", "#7A5C42"), V((HarborWest + RiverW) / 2, 0.02f, -675.1f), V(RiverW - HarborWest, 0.05f, 0.18f)); for (float x = HarborWest + 4.3f; x < 722; x += 8.66f) k.Ground(band, new Rect(x, -675, 0.55f, 28.6f), 0.03f); foreach (float z in new[] { -668.4f, -659.8f, -647.6f }) k.Ground(band, new Rect(HarborWest, z, 131, 0.55f), 0.032f); }
            {
                var c = V(656, 0.036f, -655); var navy = Pt("#23415F", 0.4f); var brass = Pt("#C9A052", 0.7f); var cream = Pt("#F2EBDA", 0.35f); var o = Vector2.zero; k.Disc(Sf("terrazzo", "#E6DCC6"), c, 4.8f, 48); Vector3 D(float a, float r, float y) => c + V(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                for (int i = 0; i < 48; i++) foreach (var (r0, r1, m) in new[] { (4.45f, 4.8f, navy), (4.2f, 4.28f, brass), (3.0f, 3.08f, brass) }) { float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24; k.Quad(m, D(a, r0, 0.006f), D(a, r1, 0.006f), D(b, r1, 0.006f), D(b, r0, 0.006f), o, o, o, o); }
                for (int i = 0; i < 16; i++) { int big = i % 4 == 0 ? 2 : i % 2 == 0 ? 1 : 0; float a = i * Mathf.PI / 8, r = big == 2 ? 4.1f : big == 1 ? 2.9f : 1.9f, q = big == 2 ? 0.85f : big == 1 ? 0.7f : 0.55f, y = 0.008f + big * 0.004f; k.Tri(big == 0 ? brass : navy, D(0, 0, y), D(a, r, y), D(a + Mathf.PI / 8, q, y), o, o, o); k.Tri(cream, D(0, 0, y), D(a - Mathf.PI / 8, q, y), D(a, r, y), o, o, o); }
            }
            // Long raised flower beds along the street side.
            for (float x = HarborWest + 6; x < 716; x += 13)
            {
                if (Mathf.Abs(x - 672) < 9.5f) continue; var b = V(x, 0, -650.6f); k.Block(Sf("ashlar", "#BDB19C"), b, V(8.4f, 0.5f, 1.5f)); k.Box(Sf("concrete", "#D9D2C4"), b + V(0, 0.53f, 0), V(8.6f, 0.07f, 1.7f), 0, 0.5f, true); k.Box(Sf("dirt", "#6B4E3A"), b + V(0, 0.56f, 0), V(8.1f, 0.04f, 1.2f), 0, 0.5f, true); Solids.Add(new Rect(x - 4.3f, -651.45f, 8.6f, 1.7f)); int seed = (int)x; float mx = x;
                fronts.Details.Add(d => { var n = PenAt(d, V(0, 0, 0)); for (int i = 0; i < 9; i++) { if (i % 4 == 2) Agave(n, mx - 3.6f + i * 0.9f, -650.6f, 0.5f, i + seed, 0.56f); else Shrub(n, mx - 3.6f + i * 0.9f, -650.6f + (i % 2 - 0.5f) * 0.4f, 0.36f + i % 3 * 0.05f, i % 2 == 0 ? "5F8A4A" : "7FA65A", BoardPaints[(i + seed) % 8], seed + i, 0.55f); } });
            }
            // The working corners: fish crates, barrels, coiled rope, net piles with floats, a hand truck.
            foreach (var (hx, hz, turn) in new[] { (601f, -670.5f, 0f), (633f, -656.5f, 90f), (684f, -671.5f, 180f), (700f, -655.5f, 20f) })
            {
                var at = V(hx, 0, hz); Solids.Add(new Rect(hx - 1.9f, hz - 1.5f, 3.8f, 3.0f)); int seed = (int)hx; var w = PenAt(k, at, turn); var net = new[] { "#3F7A6C", "#2F5F8A", "#C9703A", "#6B8F3F" }[seed % 4];
                for (int i = 0; i < 3; i++) w.K.Dome(Sf("weave", net, 0.5f), w.P(-0.7f + i * 0.55f, 0.02f, 0.5f - i % 2 * 0.45f), 0.8f - i * 0.1f, 0.62f - i * 0.12f, 14, 4);
                for (int i = 0; i < 2; i++) { var b = w.P(1.3f, 0.02f, -0.6f + i * 0.85f); k.Cyl(Sf("planks", "#8A6242", 2), b, 0.36f, 0.92f, 14); foreach (float y in new[] { 0.16f, 0.72f }) k.Cyl(iron, b + Vector3.up * y, 0.375f, 0.06f, 14, false); }
                fronts.Details.Add(d =>
                {
                    var n = PenAt(d, at, turn); for (int i = 0; i < 9; i++) Orb(d, Pt(i % 3 == 0 ? "#F2C14E" : "#E8642E", 0.4f), n.P(-1.3f + i * 0.23f, 0.35f + 0.28f * Mathf.Sin(i * 1.7f), 0.75f - i % 3 * 0.55f), 0.1f, 10);
                    for (int i = 0; i < 5; i++) { float x = -1.4f + i % 3 * 0.72f, y = i / 3 * 0.34f; var box = Pt(new[] { "#3F8FBF", "#E9E4D8", "#4FA07A" }[i % 3], 0.35f); Bit(n, box, x, x + 0.64f, y + 0.02f, y + 0.07f, -1.25f, -0.8f); foreach (float z in new[] { -1.25f, -0.83f }) Bit(n, box, x, x + 0.64f, y + 0.05f, y + 0.33f, z, z + 0.03f); foreach (float g in new[] { x, x + 0.61f }) Bit(n, box, g, g + 0.03f, y + 0.05f, y + 0.33f, -1.25f, -0.8f); for (int j = 0; j < 5; j++) Orb(d, Pt("#E3EEF2", 0.7f), n.P(x + 0.1f + j * 0.11f, y + 0.24f, -1.03f + j % 2 * 0.1f), 0.075f, 6); }
                    for (int i = 0; i < 4; i++) d.Ring(Pt("#D9C59A"), n.P(0.55f, 0.03f + i * 0.045f, -0.5f), 0.3f - i * 0.02f, 0.045f, 16);
                });
            }
            // The sign over the way in.
            { var post = Sf("timber", "#7A5C42"); float cx = 672; foreach (int e in new[] { -1, 1 }) { k.Tube(post, V(cx + e * 4.6f, 0, -647.6f), V(cx + e * 4.6f, 4.6f, -647.6f), 0.2f, 9); Solids.Add(new Rect(cx + e * 4.6f - 0.2f, -647.8f, 0.4f, 0.4f)); } k.Box(Pt("#1F3A5F", 0.4f), V(cx, 4.0f, -647.6f), V(8.6f, 1.2f, 0.16f), 0, 0.5f, true, true); foreach (float y in new[] { 3.36f, 4.64f }) k.Box(Pt("#F2E6C8", 0.4f), V(cx, y, -647.6f), V(8.8f, 0.09f, 0.24f), 0, 0.5f, true, true); }
            var go = CloseFronts(fronts, k, "Harbor quay and docks"); LitAfterDark(lit, go.transform, "Harbor lamps");
            foreach (var (z, yaw) in new[] { (-647.71f, 0f), (-647.49f, 180f) }) Letters(go.transform, V(672, 4.0f, z), "PALM SHORES HARBOR", Shapes.Hex("#F6EED8"), 8.2f, 0.8f, yaw);
        }

        /// What you only see close to a boat: rail, fenders, ropes, a life ring.
        static void BoatTrim(Pen p, int kind, float len, int seed)
        {
            var steel = Pt("#C4CACF", 0.8f); float beam = Mathf.Min(1.75f, len * 0.15f), free = kind == 1 ? 1.35f : kind == 3 ? 0.7f : 0.95f;
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++) { float z = -len * 0.3f + i * len * 0.24f; p.Tube(Pt("#F2F0E8", 0.5f), V(e * (beam + 0.1f), free - 0.65f, z), V(e * (beam + 0.1f), free - 0.15f, z), 0.1f, 9); p.Tube(Pt("#D9C59A"), V(e * (beam + 0.08f), free - 0.15f, z), V(e * beam, free + 0.1f, z), 0.012f, 4); }
                if (kind < 3) { for (int i = 0; i < 4; i++) { float z = -len * 0.42f + i * len * 0.21f; p.Tube(steel, V(e * beam * 0.9f, free - 0.05f, z), V(e * beam * 0.9f, free + 0.6f, z), 0.016f, 5); } foreach (float y in new[] { 0.32f, 0.6f }) p.Tube(steel, V(e * beam * 0.9f, free + y, -len * 0.42f), V(e * beam * 0.9f, free + y, len * 0.21f), 0.014f, 5); }
            }
            for (int i = 0; i < 3; i++) p.K.Ring(Pt("#D9C59A"), p.P(0, free + i * 0.03f + 0.06f, len * 0.3f), 0.2f - i * 0.03f, 0.035f, 12); if (kind < 2) Hoop(p.K, Pt("#E8642E", 0.5f), p.P(0, free + 0.75f, -len * 0.42f), p.Turn * Vector3.right, 0.26f, 0.06f, 0, 360, 16);
        }

        static void CrabPot(Kit d, Vector3 at)
        {
            var wire = Pt("#3F5A4A", 0.4f); foreach (float y in new[] { 0f, 0.42f }) { foreach (int e in new[] { -1, 1 }) { d.Tube(wire, at + V(-0.45f, y, e * 0.35f), at + V(0.45f, y, e * 0.35f), 0.018f, 4); d.Tube(wire, at + V(e * 0.45f, y, -0.35f), at + V(e * 0.45f, y, 0.35f), 0.018f, 4); } for (int i = 1; i < 6; i++) d.Tube(wire, at + V(-0.45f + i * 0.15f, y, -0.35f), at + V(-0.45f + i * 0.15f, y, 0.35f), 0.008f, 3, false); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i <= 6; i++) { d.Tube(wire, at + V(-0.45f + i * 0.15f, 0, e * 0.35f), at + V(-0.45f + i * 0.15f, 0.42f, e * 0.35f), 0.008f, 3, false); d.Tube(wire, at + V(e * 0.45f, 0, -0.35f + i * 0.116f), at + V(e * 0.45f, 0.42f, -0.35f + i * 0.116f), 0.008f, 3, false); } d.Cyl(Pt("#E8642E", 0.4f), at + V(0.2f, 0.02f, 0.1f), 0.09f, 0.24f, 8);
        }

        static void Gull(Kit d, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); var white = Pt("#F4F3EE", 0.2f); Loft(d, white, u => at + q * V(0, 0.24f + 0.05f * Mathf.Sin(u * 3), -0.2f + u * 0.36f), u => new Vector2(0.085f, 0.09f) * Mathf.Sin(Mathf.Clamp01(u * 0.86f + 0.1f) * Mathf.PI), q, 7, 9); Blob(d, white, at + q * V(0, 0.39f, 0.17f), 0.06f, 1, 1, 8); d.Tube(Pt("#E8A02E", 0.4f), at + q * V(0, 0.385f, 0.22f), at + q * V(0, 0.37f, 0.3f), 0.017f, 5, true, 0.006f);
            foreach (int e in new[] { -1, 1 }) { d.Box(Pt("#9AA5AE", 0.2f), at + q * V(e * 0.08f, 0.27f, -0.06f), V(0.03f, 0.11f, 0.3f), q * Quaternion.Euler(6, e * -6, 0), Vector2.one, true, true); d.Tube(Pt("#E8A02E"), at + q * V(e * 0.035f, 0, 0), at + q * V(e * 0.03f, 0.18f, 0), 0.008f, 4); }
        }

        // ---------- The harbor block ----------

        /// A timber shed with its gable to the street: shops below, a sail loft above, a cupola on the ridge.
        void HarborShed(Kit k, CityFronts fronts, Rect foot, bool north, string wall, string trim, string roof, int[] units, string name, int seed)
        {
            HarborShedDoor(foot, north, name);
            var w = Sf(seed % 2 == 0 ? "boards" : "siding", wall); var t = Pt(trim, 0.35f); var s = new TowerStyle { Set = "plaster", Hex = wall, Trim = trim, Plain = w, Stone = Surf.Get("boards", trim) }; int main = north ? 1 : 0; LowStreet(k, fronts, s, foot, 1 << main, seed, units);
            const float wallTop = 6.6f; float rise = foot.width * 0.24f; var c = foot.center; for (int i = 0; i < 4; i++) { var e = new Side(foot, i); e.Wall(k, w, 0, e.Wide, ShopTall, wallTop); foreach (float x in new[] { 0.1f, e.Wide - 0.1f }) e.Box(k, t, x - 0.12f, x + 0.12f, 0, wallTop, 0.05f); }
            k.Gable(Sf("corrugated", roof), w, V(c.x, wallTop, c.y), foot.height, foot.width, rise, 90, 0.6f); Solid(foot, wallTop + rise * 0.45f, MapBlock); ShadeFoot(k, foot);
            var f = new Side(foot, main); float mid = f.Wide / 2;
            // The loft doors with their hoist, windows either side, and the name between.
            f.Box(k, t, mid - 1.25f, mid + 1.25f, 5.0f, 7.6f, 0.05f); f.Box(k, Sf("boards", trim == "#F2EEE2" ? "#2F4A5F" : "#E9E4D8"), mid - 1.1f, mid + 1.1f, 5.12f, 7.46f, 0.08f); foreach (int e in new[] { -1, 1 }) { f.Box(k, t, mid + e * 0.55f - 0.05f, mid + e * 0.55f + 0.05f, 5.12f, 7.46f, 0.11f); f.Box(k, t, mid + (e < 0 ? -1.1f : 0.03f), mid + (e < 0 ? -0.03f : 1.1f), 6.2f, 6.34f, 0.11f); }
            k.Box(Sf("timber", "#6E563E"), f.P(mid, 7.82f, 0.7f), V(0.2f, 0.22f, 1.9f), f.Turn, Vector2.one * 0.5f, true, true); k.Tube(Pt("#2B3034"), f.P(mid, 7.75f, 1.4f), f.P(mid, 6.9f, 1.4f), 0.02f, 4); k.Tube(Pt("#2B3034"), f.P(mid, 6.9f, 1.4f), f.P(mid + 0.12f, 6.7f, 1.4f), 0.035f, 5);
            foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 2; j++) { float x = mid + e * (3.0f + j * 2.6f); if (x < 1 || x > f.Wide - 1) continue; f.Box(k, t, x - 0.75f, x + 0.75f, 5.0f, 6.35f, 0.05f); f.Box(k, FarPane, x - 0.62f, x + 0.62f, 5.12f, 6.23f, 0.07f); f.Box(k, t, x - 0.03f, x + 0.03f, 5.12f, 6.23f, 0.09f); f.Box(k, t, x - 0.62f, x + 0.62f, 5.65f, 5.71f, 0.09f); }
            // Cupola and weather vane.
            float ry = wallTop + rise; var cu = V(c.x, ry - 0.7f, c.y); k.Block(Pt(trim, 0.3f), cu, V(1.5f, 1.7f, 1.5f)); for (int i = 0; i < 4; i++) for (int j = 0; j < 5; j++) { var q = Quaternion.Euler(0, i * 90, 0); k.Box(Pt("#8C9298", 0.3f), cu + V(0, 1.0f + j * 0.13f, 0) + q * V(0, 0, 0.76f), V(1.0f, 0.05f, 0.05f), q, Vector2.one); } k.Hip(Sf("corrugated", roof), cu + Vector3.up * 1.7f, 1.5f, 1.5f, 0.8f, 0, 0.25f); var vane = Pt("#B8925A", 0.7f); k.Tube(vane, cu + Vector3.up * 2.4f, cu + Vector3.up * 3.6f, 0.03f, 5); k.Tube(vane, cu + V(-0.5f, 3.4f, 0), cu + V(0.5f, 3.4f, 0), 0.025f, 5); k.Tube(vane, cu + V(0.35f, 3.4f, 0), cu + V(0.62f, 3.4f, 0), 0.1f, 6, true, 0.005f);
            // A painted board across the gable.
            if (name != null)
            {
                float by = wallTop + 1.25f + 0.35f; var at = f.P(mid, by + 0.35f, 0.17f); var turn = f.Turn; f.Box(k, Pt(trim, 0.35f), mid - 4.1f, mid + 4.1f, by - 0.15f, by + 0.85f, 0.1f); f.Box(k, Pt(units.Length > 0 ? ShopOf(units[0]).Color : "#1F3A5F", 0.4f), mid - 4, mid + 4, by - 0.06f, by + 0.76f, 0.14f);
                fronts.Details.Add(d => { var g = new GameObject("Shed name").transform; g.SetParent(fronts.Near.transform, false); g.SetPositionAndRotation(at, turn); Letters(g, Vector3.zero, name, Shapes.Hex("#F6EED8"), 7.6f, 0.7f); });
            }
        }

        void HarborYard(Rect inner, int k0)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(inner); fronts.Pick = new[] { 224, 225, 227, 228, 208, 215 }; var g = Rect.MinMaxRect(inner.xMin, inner.yMin, inner.xMax, inner.yMax);
            // Four sheds along Shore Boulevard, facing the boats.
            var sheds = new[] { ("#B8564A", "#F2EEE2", "#8E979D", new[] { 224, 228 }, "HARBOR FISH CO."), ("#DDE4E2", "#2F4A5F", "#7A4A3C", new[] { 225, 227 }, "BAIT & TACKLE"), ("#5F87A0", "#F2EEE2", "#8E979D", new[] { 228, 224 }, "THE GALLEY"), ("#E9DFC6", "#7A2E2A", "#5E6E66", new[] { 226, 227 }, "MARINA OFFICE") };
            float gap = 5, wide = (inner.width - gap * 3) / 4; var at0 = inner.yMin + 1.4f;
            for (int i = 0; i < 4; i++) { var (wall, trim, roof, units, name) = sheds[i]; HarborShed(k, fronts, new Rect(inner.xMin + i * (wide + gap), at0, wide, 18), false, wall, trim, roof, units, name, k0 * 7 + i); }
            // Alleys between them with crates, nets and barrels.
            for (int i = 1; i < 4; i++) { float x = inner.xMin + i * (wide + gap) - gap / 2; fronts.Details.Add(d => { for (int j = 0; j < 7; j++) d.Block(Sf("timber", j % 2 == 0 ? "#A98A60" : "#8E7250"), V(x + (j % 2 == 0 ? -1.4f : 1.4f), j == 4 ? 0.62f : 0.02f, at0 + 4 + j / 2 * 2.4f), V(0.9f, 0.6f, 0.7f), j * 13); for (int j = 0; j < 4; j++) { var b = V(x + (j % 2 == 0 ? 1.6f : -1.6f), 0.02f, at0 + 10 + j * 1.1f); d.Cyl(Sf("timber", "#7A5C42"), b, 0.27f, 0.45f, 12, false, 0.5f, 0.33f); d.Cyl(Sf("timber", "#7A5C42"), b + Vector3.up * 0.45f, 0.33f, 0.45f, 12, true, 0.5f, 0.27f); foreach (float y in new[] { 0.12f, 0.45f, 0.75f }) d.Ring(Pt("#3B3F44", 0.4f), b + Vector3.up * y, 0.32f, 0.05f, 12); } for (int j = 0; j < 4; j++) CrabPot(d, V(x - 1.2f + j % 2 * 1.0f, 0.02f + j / 2 * 0.44f, at0 + 15.4f)); }); }
            // The dry stack: three floors of boats on a steel rack, a boat on the travel lift, two on trailers.
            float z0 = at0 + 18 + 3; var steel = Pt("#3F6F8F", 0.45f); var concrete = Sf("concrete", "#B5AFA3"); var yard = Rect.MinMaxRect(inner.xMin + 1, z0, inner.xMax - 1, inner.yMax - 24); k.Ground(concrete, yard, 0.034f); Map.Add((yard, MapLot, 3));
            float rx = inner.xMin + 4, rz = yard.center.y; const int Slots = 9; const float Slot = 3.9f; Solid(new Rect(rx - 0.4f, rz - 5.2f, Slots * Slot + 0.8f, 10.4f), 8.6f, MapBlock);
            for (int i = 0; i <= Slots; i++) foreach (float z in new[] { -4.4f, 0, 4.4f }) k.Box(steel, V(rx + i * Slot, 4.4f, rz + z), V(0.22f, 8.8f, 0.22f)); foreach (float y in new[] { 0.5f, 3.4f, 6.3f }) foreach (float z in new[] { -4.4f, 0, 4.4f }) k.Box(steel, V(rx + Slots * Slot / 2, y, rz + z), V(Slots * Slot, 0.2f, 0.16f), 0, 0.5f, true, true); k.Box(Sf("corrugated", "#9AA5AC"), V(rx + Slots * Slot / 2, 8.95f, rz), V(Slots * Slot + 1.6f, 0.12f, 11.4f), 0, 0.5f, true, true);
            for (int i = 0; i < Slots; i++) for (int f = 0; f < 3; f++) { if ((i * 5 + f * 3 + 1) % 7 == 0) continue; var p = PenAt(k, V(rx + (i + 0.5f) * Slot, 0.98f + f * 2.9f, rz), 180); int kind = (i + f) % 3 == 0 ? 3 : 2; Boat(p, 3, kind == 2 ? 7.6f : 7.2f, HullPaint[(i * 2 + f) % 6], i); }
            float lx = rx + Slots * Slot + 14; var lift = Pt("#2F6FC0", 0.5f); foreach (int e in new[] { -1, 1 }) { foreach (float z in new[] { -4f, 4f }) { k.Box(lift, V(lx + e * 3.1f, 3.2f, rz + z), V(0.4f, 5.6f, 0.4f)); k.Tube(Pt("#1E2226", 0.3f), V(lx + e * 3.1f - 0.2f, 0.45f, rz + z), V(lx + e * 3.1f + 0.2f, 0.45f, rz + z), 0.45f, 16); } k.Box(lift, V(lx + e * 3.1f, 5.9f, rz), V(0.5f, 0.55f, 8.8f), 0, 0.5f, true, true); k.Box(lift, V(lx + e * 3.1f, 1.0f, rz), V(0.3f, 0.3f, 8), 0, 0.5f, true, true); } k.Box(lift, V(lx, 6.0f, rz + 4), V(6.4f, 0.5f, 0.45f), 0, 0.5f, true, true);
            Boat(PenAt(k, V(lx, 2.1f, rz)), 1, 11.5f, "#1F3A5F", 5); foreach (float z in new[] { -2.4f, 2.4f }) { foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#E8A02E"), V(lx + e * 3.0f, 5.7f, rz + z), V(lx + e * 1.7f, 2.2f, rz + z), 0.05f, 5); k.Tube(Pt("#E8A02E"), V(lx - 1.7f, 2.2f, rz + z), V(lx + 1.7f, 2.2f, rz + z), 0.06f, 5); } Solid(new Rect(lx - 3.4f, rz - 5.8f, 6.8f, 11.6f), 3, MapBlock);
            for (int i = 0; i < 6; i++) { float tx = lx + 11 + i * 6.4f; if (tx > yard.xMax - 3) break; var at = V(tx, 0, rz + (i % 2) * 0.8f); var p = PenAt(k, at + V(0, 1.0f, 0), i % 2 * 180); if (i % 3 == 2) Boat(p, 0, 9, HullPaint[i % 6], i); else Boat(p, 2 + i % 2, 7.5f, HullPaint[(i + 2) % 6], i); foreach (float z in new[] { -2, 0, 2 }) k.Block(Sf("timber", "#7A5C42"), at + V(0, 0.03f, z), V(0.5f, 0.55f, 0.4f)); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -1.6f, 1.6f }) k.Tube(steel, at + V(e * 1.5f, 0.03f, z), at + V(e * 0.95f, 1.35f, z), 0.045f, 6); Solids.Add(new Rect(tx - 1.6f, at.z - 4, 3.2f, 8)); }
            // Deco shops on Sunset Boulevard close the block, with the lot behind them.
            const int n = 4; float unit = (inner.width - 0.6f * (n - 1)) / n; for (int i = 0; i < n; i++) DecoHotel(k, fronts, lit, new Rect(inner.xMin + i * (unit + 0.6f), inner.yMax - 0.6f - 12, unit, 12), DecoHouses[new[] { 1, 4, 8, 3 }[i]], 1 + (i + 1) % 2, 2 | (i == 0 ? 4 : 0) | (i == n - 1 ? 8 : 0), 0, 91 + i * 3, -1);
            PalmLot(k, lit, fronts, Rect.MinMaxRect(inner.xMin + 1, inner.yMax - 23.5f, inner.xMax - 1, inner.yMax - 14.2f));
            var go = CloseFronts(fronts, k, "Harbor block"); LitAfterDark(lit, go.transform, "Harbor block lights");
        }

        // ---------- Coastal Air Tours ----------

        void AirTours()
        {
            var foot = Rect.MinMaxRect(728, -662, 752, -650); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(700, -680, 756, -648)); var wall = Sf("stucco", "#6FB7C6"); var red = Pt("#D9432E", 0.45f); var white = Pt("#FBF8F0", 0.35f); var frame = Pt("#2B3034", 0.5f);
            var look = new HouseLook { Wall = wall, Trim = frame, Sash = frame, Door = red, Up = 1 }; Pen W(Kit q, int i) => WallPen(PenAt(q, V(foot.xMin, 0, foot.yMin)), i, 0, foot.width, 0, foot.height); 
            var holes = new[] { new[] { new Hole(5, 6, 0.4f, 3.0f, 3), new Hole(12.5f, 6, 0.4f, 3.0f, 3), new Hole(20, 5, 0.4f, 3.0f, 3) }, new[] { new Hole(1.4f, 4, 1, 2.8f) }, new[] { new Hole(6, 3, 1, 2.8f), new Hole(16, 3, 1, 2.8f) }, new[] { new Hole(2.6f, 3.6f, 0.4f, 3.0f, 3) } };
            for (int i = 0; i < 4; i++) { int side = i; float wide = i % 2 == 0 ? foot.width : foot.height; Pierced(W(k, i), W(fronts.FarKit, i), null, look, wide, 0, 4.4f, 3 + i, holes[i]); fronts.Details.Add(d => Pierced(null, null, W(d, side), look, wide, 0, 4.4f, 3 + side, holes[side])); }
            Belt(k, red, foot, 3.3f, 3.75f, 0.04f); Belt(k, white, foot, 4.3f, 4.6f, 0.7f); var st = new TowerStyle { Set = "plaster", Plain = wall, Stone = Surf.Get("concrete", "#E9E4D8") }; RoofTop(k, st, foot, 4.6f, 0.4f, 3, false); Solid(foot, 5.0f, MapBlock); ShadeFoot(k, foot);
            // A checkered band round the top like a pylon race marker, portholes, pilasters, a mural of a plane over the sea.
            for (int i = 0; i < 4; i++)
            {
                var e = new Side(foot, i); int n = Mathf.RoundToInt(e.Wide / 0.4f); float cw = e.Wide / n; for (int j = 0; j < n; j++) for (int r = 0; r < 2; r++) e.Box(k, (j + r) % 2 == 0 ? red : white, j * cw, (j + 1) * cw, 3.76f + r * 0.27f, 4.03f + r * 0.27f, 0.05f, 0, false);
                foreach (float x in new[] { 0.16f, e.Wide - 0.16f }) e.Box(k, white, x - 0.2f, x + 0.2f, 0, 3.3f, 0.09f); e.Box(k, Pt("#1F3A5F", 0.4f), 0, e.Wide, 0, 0.34f, 0.07f);
            }
            {
                var e = new Side(foot, 1); float my = 2.0f; foreach (float mx in new[] { 12f, 21.4f }) { var at = e.P(mx, my, 0.02f); Vector3 O(float a, float r, float by) => at + e.Right * Mathf.Cos(a) * r + Vector3.up * Mathf.Sin(a) * r + e.Out * by; var o = Vector2.zero; const int N = 32; foreach (var (r, by, m) in new[] { (1.12f, 0f, white), (1.0f, 0.015f, Pt("#1F3A5F", 0.4f)), (0.62f, 0.03f, Pt("#F2C14E", 0.4f)) }) for (int i = 0; i < N; i++) k.Tri(m, at + e.Out * by, O((i + 1) * Mathf.PI * 2 / N, r, by), O(i * Mathf.PI * 2 / N, r, by), o, o, o); foreach (int g in new[] { -1, 1 }) { k.Tube(white, at + e.Out * 0.07f, at + e.Out * 0.07f + e.Right * g * 0.92f + Vector3.up * 0.2f, 0.12f, 6, true, 0.03f); k.Tube(white, at + e.Out * 0.07f - Vector3.up * 0.12f, at + e.Out * 0.07f + e.Right * g * 0.66f - Vector3.up * 0.02f, 0.07f, 6, true, 0.02f); } Orb(k, red, at + e.Out * 0.07f, 0.15f, 10); }
            }
            // Shade in front: planters by the door, a table under a parasol, a stand-up board with the tour, luggage on a cart.
            foreach (float z in new[] { -661.2f, -653.2f, -650.8f }) { k.Cyl(Sf("terrazzo", "#E6DCC6"), V(727.1f, 0, z), 0.42f, 0.62f, 16, true, 0.5f, 0.52f); Solids.Add(new Rect(726.6f, z - 0.5f, 1, 1)); }
            fronts.Details.Add(d =>
            {
                var n = PenAt(d, V(0, 0, 0)); int j = 0; foreach (float z in new[] { -661.2f, -653.2f, -650.8f }) { Agave(n, 727.1f, z, 0.62f, j++, 0.6f); for (int i = 0; i < 5; i++) Shrub(n, 727.1f + Mathf.Cos(i * 1.26f) * 0.34f, z + Mathf.Sin(i * 1.26f) * 0.34f, 0.16f, "6FA05A", "#F0567E", i, 0.6f); }
                foreach (float z in new[] { -665.5f, -670f }) { Picnic(n, 731 + (z + 670) * 0.6f, z, 20, (int)-z); Parasol(n, 732.4f + (z + 670) * 0.6f, z, 2.5f, 1.6f, "#D9432E", "#FBF8F0"); }
                Bit(n, Pt("#D9A24A", 0.5f), 724.6f, 726.0f, 0.32f, 0.38f, -652.6f, -651.8f); foreach (float x in new[] { 724.75f, 725.85f }) foreach (float z in new[] { -652.6f, -651.8f }) d.Tube(Pt("#23282D", 0.4f), V(x, 0.14f, z - 0.03f), V(x, 0.14f, z + 0.03f), 0.14f, 12); d.Tube(Pt("#D9A24A", 0.5f), V(726.0f, 0.36f, -652.2f), V(726.3f, 1.2f, -652.2f), 0.025f, 6);
                foreach (var (x, y, w, h, hex) in new[] { (724.7f, 0.38f, 0.62f, 0.42f, "#8A4B2E"), (725.36f, 0.38f, 0.5f, 0.6f, "#2F5F8A"), (724.76f, 0.8f, 0.5f, 0.3f, "#C94F4F") }) { Bit(n, Pt(hex, 0.45f), x, x + w, y, y + h, -652.45f, -651.95f); Bit(n, Pt("#D9B24A", 0.6f), x + 0.08f, x + 0.12f, y, y + h + 0.005f, -652.455f, -651.945f); Bit(n, Pt("#D9B24A", 0.6f), x + w - 0.12f, x + w - 0.08f, y, y + h + 0.005f, -652.455f, -651.945f); }
            });
            // A little control tower on the corner, a wind sock, fuel drums.
            var tc = V(747.5f, 4.6f, -657.5f); k.Cyl(wall, tc, 1.7f, 2.4f, 8, false); k.Cyl(FarPane, tc + Vector3.up * 2.4f, 1.75f, 1.5f, 8, false, 0.5f, 2.15f); Rim(k, white, tc, 0, 2.5f, 3.9f, 4.1f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(frame, tc + d * 1.76f + Vector3.up * 2.4f, tc + d * 2.16f + Vector3.up * 3.9f, 0.05f, 5); } k.Tube(frame, tc + Vector3.up * 4.1f, tc + Vector3.up * 7.2f, 0.05f, 6); k.Tube(red, tc + Vector3.up * 7.2f, tc + Vector3.up * 7.35f, 0.12f, 8); lit.Dome(Shapes.Glow(Shapes.Hex("#FF4A3A")), tc + Vector3.up * 7.3f, 0.18f, 0.2f, 8, 3);
            var sock = V(724, 0, -677); k.Tube(white, sock, sock + Vector3.up * 5.4f, 0.06f, 7); for (int i = 0; i < 5; i++) { float r0 = 0.34f - i * 0.045f; k.Tube(i % 2 == 0 ? Pt("#E8642E", 0.2f) : white, sock + V(-0.1f - i * 0.5f, 5.3f - i * i * 0.03f, 0), sock + V(-0.6f - i * 0.5f, 5.3f - (i + 1) * (i + 1) * 0.03f, 0), r0, 10, false, r0 - 0.045f); }
            // The pad.
            var h = HeliPad; k.Cyl(Sf("concrete", "#7C7E80"), h, 6.5f, 0.1f, 40); k.Ring(Pt("#FFD166", 0.3f), h + Vector3.up * 0.1f, 5.6f, 0.012f, 40); Rim(k, Pt("#FFD166", 0.3f), h, 5.2f, 5.6f, 0.1f, 0.112f, 40); foreach (float x in new[] { -1.2f, 1.2f }) k.Box(white, h + V(x, 0.108f, 0), V(0.5f, 0.016f, 3.4f)); k.Box(white, h + V(0, 0.108f, 0), V(2.4f, 0.016f, 0.5f));
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var p = h + V(Mathf.Cos(a) * 6.2f, 0.1f, Mathf.Sin(a) * 6.2f); k.Cyl(frame, p, 0.1f, 0.07f, 8); lit.Dome(Shapes.Glow(Shapes.Hex("#7CFFB0")), p + Vector3.up * 0.07f, 0.09f, 0.09f, 8, 3); }
            fronts.Details.Add(d => { for (int i = 0; i < 5; i++) { var at = V(745 + i % 3 * 0.75f, 0.02f, -663.2f - i / 3 * 0.75f); d.Cyl(red, at, 0.3f, 0.9f, 14); foreach (float y in new[] { 0.3f, 0.6f }) d.Ring(red, at + Vector3.up * y, 0.315f, 0.04f, 14); } var n = PenAt(d, V(0, 0, 0)); Bench(n, 727.1f, -660.5f, 90); FlagOn(d, V(728.4f, 7.6f, -650.4f), Vector3.left, "#D9432E"); d.Tube(white, V(728.4f, 4.6f, -650.4f), V(728.4f, 7.7f, -650.4f), 0.035f, 6); });
            var site = Site("air"); if (site != null) FrontDoor(site, V(foot.xMin, 0, foot.center.y - 2), 90, Shapes.Mat(Shapes.Hex("#E2463F"), 0.4f));
            foreach (float z in new[] { -659.6f, -652.4f }) k.Tube(frame, V(foot.xMin + 0.3f, 4.9f, z), V(foot.xMin + 0.3f, 6.3f, z), 0.05f, 6); k.Box(red, V(foot.xMin + 0.2f, 5.85f, foot.center.y), V(0.14f, 1.1f, 8.6f), 0, 0.5f, true, true);
            var go = CloseFronts(fronts, k, "Coastal Air Tours"); LitAfterDark(lit, go.transform, "Air tour lights"); Letters(go.transform, V(foot.xMin + 0.12f, 5.85f, foot.center.y), "COASTAL AIR TOURS", Color.white, 8.2f, 0.8f, 90);
            TourHelicopter(go.transform, h); Solids.Add(new Rect(h.x - 2.4f, h.z - 3.2f, 4.8f, 6.4f)); Pins.Add((new Vector2(h.x, h.z), Shapes.Hex("#E2463F"), "Coastal Air Tours"));
        }

        void TourHelicopter(Transform parent, Vector3 h)
        {
            var heli = new GameObject("Tour helicopter").transform; heli.SetParent(parent, false); heli.SetPositionAndRotation(h + V(0, 0.1f, 0.5f), Quaternion.Euler(0, 200, 0));
            var k = new Kit { Chart = true }; var red = Pt("#D9432E", 0.7f); var white = Pt("#F6F4EC", 0.6f); var glass = Pt("#1F3140", 0.88f); var dark = Pt("#24282D", 0.5f); var steel = Pt("#B9BEC3", 0.8f);
            // Cabin, engine, boom and fin.
            Loft(k, red, u => V(0, 1.42f + 0.1f * u, 2.1f - u * 3.6f), u => new Vector2(1.0f, 0.95f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(0.002f + u * 0.83f) * Mathf.PI)), 0.55f), Quaternion.identity, 16, 18);
            Loft(k, glass, u => V(0, 1.6f, 2.02f - u * 1.7f), u => new Vector2(0.99f, 0.86f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(0.002f + u * 0.53f) * Mathf.PI)), 0.55f) * 0.99f, Quaternion.identity, 9, 18);
            Loft(k, white, u => V(0, 0.98f, 1.9f - u * 3.3f), u => new Vector2(0.97f, 0.42f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(0.002f + u * 0.88f) * Mathf.PI)), 0.5f), Quaternion.identity, 12, 16); Loft(k, red, u => V(0, 2.32f, 0.6f - u * 2.2f), u => new Vector2(0.46f, 0.36f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(0.002f + u * 0.93f) * Mathf.PI)), 0.5f), Quaternion.identity, 9, 12);
            k.Tube(red, V(0, 1.72f, -1.2f), V(0, 2.02f, -5.6f), 0.34f, 12, true, 0.13f); k.Tube(white, V(0, 1.86f, -3.2f), V(0, 1.92f, -4.0f), 0.262f, 12, false, 0.232f); k.Box(red, V(0, 2.62f, -5.65f), V(0.09f, 1.35f, 0.62f), Quaternion.Euler(-24, 0, 0), Vector2.one, true, true); k.Box(red, V(0, 1.98f, -4.7f), V(1.9f, 0.06f, 0.4f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(white, V(e * 0.95f, 2.05f, -4.7f), V(0.05f, 0.42f, 0.46f));
            k.Tube(dark, V(0.1f, 2.4f, -5.75f), V(0.26f, 2.4f, -5.75f), 0.09f, 8); foreach (float a in new[] { 20f, 110f }) k.Box(dark, V(0.24f, 2.4f, -5.75f), V(0.03f, 1.5f, 0.12f), Quaternion.Euler(a, 0, 0), Vector2.one, true, true);
            foreach (int e in new[] { -1, 1 })
            {
                k.Tube(dark, V(e * 0.95f, 0.07f, -1.6f), V(e * 0.95f, 0.07f, 1.5f), 0.05f, 7); k.Tube(dark, V(e * 0.95f, 0.07f, 1.5f), V(e * 0.95f, 0.3f, 1.85f), 0.05f, 7); foreach (float z in new[] { -0.9f, 0.8f }) k.Tube(dark, V(e * 0.95f, 0.07f, z), V(e * 0.5f, 0.7f, z), 0.045f, 6);
                k.Tube(steel, V(e * 0.99f, 1.35f, -0.35f), V(e * 0.99f, 1.35f, -0.15f), 0.025f, 5); k.Tube(dark, V(e * 0.72f, 0.95f, 0.15f), V(e * 1.0f, 2.1f, 0.15f), 0.02f, 5); k.Tube(dark, V(e * 0.78f, 0.95f, -0.75f), V(e * 0.98f, 1.95f, -0.75f), 0.02f, 5); k.Box(FarPane, V(e * 0.985f, 1.72f, -0.32f), V(0.05f, 0.5f, 0.72f));
            }
            k.Tube(steel, V(0, 2.5f, 0), V(0, 2.92f, 0), 0.08f, 8); k.Dome(Shapes.Glow(Shapes.Hex("#FF5A48")), V(0, 0.55f, -0.4f), 0.07f, 0.07f, 8, 2); k.Build(heli, "Helicopter body");
            heliRotor = new GameObject("Rotor").transform; heliRotor.SetParent(heli, false); heliRotor.localPosition = V(0, 2.95f, 0); var r = new Kit { Chart = true }; r.Cyl(steel, V(0, -0.08f, 0), 0.2f, 0.16f, 10); for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, i * 120, 0); r.Box(dark, q * V(0, 0.02f, 2.5f), V(0.27f, 0.035f, 4.6f), q * Quaternion.Euler(0, 0, 5), Vector2.one, true, true); r.Box(Pt("#FFD166", 0.4f), q * V(0, 0.022f, 4.7f), V(0.275f, 0.038f, 0.25f), q * Quaternion.Euler(0, 0, 5), Vector2.one, true, true); } r.Build(heliRotor, "Blades");
        }
    }
}
