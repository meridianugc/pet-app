using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The ski hill's machines and the mesa's plane and hangar, in full detail: the lift terminals,
    /// towers and chairs, the snowcat, the lodge deck. The runs themselves are in Mtn.cs.
    public partial class Town
    {
        /// A box with its corners cut, for painted metal: hoods, cabs, housings.
        static void Shell(Kit k, Material m, Vector3 c, Vector3 s, float cut, Quaternion rot)
        {
            Vector3 h = s / 2; Vector3 Q(float x, float y, float z) => c + rot * V(x, y, z); var ring = new[] { V(-h.x + cut, -h.y, 0), V(h.x - cut, -h.y, 0), V(h.x, -h.y + cut, 0), V(h.x, h.y - cut, 0), V(h.x - cut, h.y, 0), V(-h.x + cut, h.y, 0), V(-h.x, h.y - cut, 0), V(-h.x, -h.y + cut, 0) };
            for (int i = 0; i < 8; i++) { var a = ring[i]; var b = ring[(i + 1) % 8]; float zi = h.z, zo = h.z - cut; k.Face(m, Q(b.x, b.y, -zo), Q(b.x, b.y, zo), Q(a.x, a.y, zo), Q(a.x, a.y, -zo), Vector2.one * 0.5f); foreach (int e in new[] { -1, 1 }) { float f = 1 - cut / Mathf.Max(h.x, 0.01f), f2 = 1 - cut / Mathf.Max(h.y, 0.01f); var ai = Q(a.x * f, a.y * f2, e * zi); var bi = Q(b.x * f, b.y * f2, e * zi); var ao = Q(a.x, a.y, e * zo); var bo = Q(b.x, b.y, e * zo); var o = Q(0, 0, e * zi); if (e < 0) { k.Face(m, ao, ai, bi, bo, Vector2.one); k.Tri(m, ai, o, bi, Vector2.zero, Vector2.up, Vector2.one); } else { k.Face(m, bo, bi, ai, ao, Vector2.one); k.Tri(m, bi, o, ai, Vector2.zero, Vector2.up, Vector2.one); } } }
        }

        /// hut: how much higher the ground lies where the operator's hut stands.
        PineBlock LiftStation(Vector3 w, float gy, float back, float hut0 = 0)
        {
            var at = V(w.x, gy, w.z); float hub = w.y - gy; var steel = Pt("#8E969E", 0.65f); var dark = Pt("#2A2D33", 0.4f); var red = Pt("#C8372D", 0.5f); var glass = Pt("#33454F", 0.92f);
            return Place(at, 10, "Lift station", (k, snow, lit) =>
            {
                k.Box(PineCap, V(back * 1.5f, 0.2f, 0), V(9, 0.4f, 10)); foreach (int e in new[] { -1, 1 }) { k.Block(PineCap, V(back * 2.6f, 0.4f, e * 1.2f), V(1.2f, 0.4f, 1.1f)); k.Tube(steel, V(back * 2.6f, 0.8f, e * 1.2f), V(back * 2.2f, hub + 0.7f, e * 1.2f), 0.33f, 14); k.Tube(steel, V(back * 5.2f, 0.4f, e * 1.2f), V(back * 2.8f, hub * 0.75f, e * 1.2f), 0.16f, 9); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Cyl(dark, V(back * 2.6f + Mathf.Cos(a) * 0.45f, 0.8f, e * 1.2f + Mathf.Sin(a) * 0.42f), 0.05f, 0.07f, 6); } }
                Shell(k, steel, V(back * 1.2f, hub + 0.62f, 0), V(4.4f, 0.55f, 3.1f), 0.08f, Quaternion.identity); k.Cyl(dark, V(0, hub - 0.35f, 0), 0.3f, 0.95f, 14); k.Box(Pt("#E3AE1E", 0.5f), V(back * 1.6f, hub + 1.15f, 0), V(1.5f, 0.6f, 1.0f), 0, 0.5f); k.Tube(dark, V(back * 2.3f, hub + 1.15f, 0), V(back * 3.1f, hub + 1.15f, 0), 0.26f, 12);
                // The wheel: a grooved rim, a hub and eight spokes.
                k.Ring(dark, V(0, hub - 0.12f, 0), LiftR + 0.13f, 0.24f, 40); k.Ring(dark, V(0, hub - 0.12f, 0), LiftR - 0.12f, 0.24f, 40, 0, 360, true); for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20, q = a + Mathf.PI / 20; Vector3 P(float t, float r, float y) => V(Mathf.Cos(t) * r, hub + y, Mathf.Sin(t) * r); k.Face(steel, P(a, LiftR - 0.12f, 0.12f), P(q, LiftR - 0.12f, 0.12f), P(q, LiftR + 0.13f, 0.12f), P(a, LiftR + 0.13f, 0.12f), Vector2.one); k.Face(dark, P(q, LiftR - 0.12f, -0.12f), P(a, LiftR - 0.12f, -0.12f), P(a, LiftR + 0.13f, -0.12f), P(q, LiftR + 0.13f, -0.12f), Vector2.one); }
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Tube(red, V(Mathf.Cos(a) * 0.28f, hub, Mathf.Sin(a) * 0.28f), V(Mathf.Cos(a) * (LiftR - 0.1f), hub, Mathf.Sin(a) * (LiftR - 0.1f)), 0.075f, 7, false); }
                // The hood over it, with a long window band and a cap of snow.
                Shell(k, red, V(back * 2.4f, hub + 1.75f, 0), V(6.8f, 0.7f, 8.2f), 0.24f, Quaternion.identity); foreach (int e in new[] { -1, 1 }) { k.Box(glass, V(back * 2.4f, hub + 1.75f, e * 4.105f), V(5.2f, 0.26f, 0.02f)); k.Tube(steel, V(back * 2.4f, hub + 0.8f, e * 1.0f), V(back * 2.4f, hub + 1.5f, e * 2.4f), 0.09f, 7); }
                snow.Sheet(16, 12, (i, j) => V(back * 2.4f + Mathf.Lerp(-3.3f, 3.3f, i / 15f), hub + 2.08f + 0.34f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(i / 15f * Mathf.PI) * Mathf.Sin(j / 11f * Mathf.PI)), 0.3f) * (0.75f + 0.5f * Mathf.PerlinNoise(i * 0.3f, j * 0.3f)), Mathf.Lerp(-4.0f, 4.0f, j / 11f)), Vector3.up);
                // The loading ramp, ropes to queue in, and the lift operator's hut.
                snow.Sheet(12, 8, (i, j) => { float u = i / 11f, v = j / 7f; return V(-back * 3.5f + Mathf.Lerp(-3.8f, 3.8f, u), 0.42f * Mathf.Min(1, Mathf.Sin(u * Mathf.PI) * 2.2f) * Mathf.Min(1, Mathf.Sin(v * Mathf.PI) * 3) - 0.02f, -LiftR + Mathf.Lerp(-1.9f, 1.9f, v)); }, Vector3.up);
                var h = new Pen(k, back * 3.5f, -6.2f, 180, 0.4f + hut0); var hut = Surf.Get("siding", "#A8322A"); h.Box(hut, 0, 1.25f, 0, 2.5f, 2.5f, 2.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) h.Box(PineTrim, e * 1.25f, 1.25f, f * 1.25f, 0.14f, 2.5f, 0.14f); h.Box(PineTrim, 0, 1.62f, -1.27f, 2.0f, 1.12f, 0.06f); h.Box(LateRoom, 0, 1.62f, -1.31f, 1.84f, 0.96f, 0.02f); h.Box(PineTrim, 0, 1.62f, -1.33f, 0.05f, 0.96f, 0.03f); h.Box(PineTrim, 0, 2.58f, 0, 3.0f, 0.16f, 3.0f); snow.Heap(V(back * 3.5f, 3.03f, -6.2f), 1.42f, 0.34f, 1, 0, 14, 5, 0); h.Box(red, -0.9f, 0.55f, -1.4f, 0.3f, 0.5f, 0.2f);
                foreach (var z in new[] { -LiftR - 2.2f, -LiftR + 2.2f }) for (int i = 0; i < 4; i++) { var p = V(-back * (1.8f + i * 1.9f), 0.1f, z); k.Tube(Pt("#F28C28", 0.4f), p, p + V(0, 1.1f, 0), 0.035f, 6); if (i < 3) k.Tube(Pt("#1D3A6B"), p + V(0, 1, 0), p + V(-back * 1.9f, 1, 0), 0.018f, 5, false); }
            });
        }

        PineBlock LiftTower(Vector3 foot, float cable, int n)
        {
            var steel = Pt("#8E969E", 0.65f); var dark = Pt("#2A2D33", 0.4f);
            var b = Place(foot, 6, "Lift tower", (k, snow, lit) =>
            {
                float c = cable - foot.y, h = c + 0.75f; k.Cyl(PineCap, V(0, -0.6f, 0), 1.0f, 1.3f, 16); snow.Heap(V(0, 0.4f, 0), 1.5f, 0.5f, 1, 0, 14, 5); k.Tube(steel, V(0, 0.6f, 0), V(0, h, 0), 0.42f, 16, true, 0.3f); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; k.Cyl(dark, V(Mathf.Cos(a) * 0.58f, 0.7f, Mathf.Sin(a) * 0.58f), 0.05f, 0.09f, 6); } k.Ring(steel, V(0, 0.68f, 0), 0.68f, 0.06f, 16);
                k.Cyl(Pt("#2D6CDF", 0.4f), V(0, 0.7f, 0), 0.62f, 1.9f, 14, true, 0.5f, 0.6f); // the crash pad
                foreach (int e in new[] { -1, 1 }) k.Tube(steel, V(0.36f, 1.2f, e * 0.17f), V(0.36f, h - 0.1f, e * 0.17f), 0.02f, 5); for (float y = 1.3f; y < h; y += 0.32f) k.Tube(steel, V(0.36f, y, -0.17f), V(0.36f, y, 0.17f), 0.014f, 4, false);
                Shell(k, steel, V(0, c + 0.72f, 0), V(0.42f, 0.42f, LiftR * 2 + 2), 0.07f, Quaternion.identity); snow.Heap(V(0, c + 0.9f, 0), 0.26f, 0.13f, 1, 0, 8, 4, 0);
                foreach (int e in new[] { -1, 1 }) { float z = e * LiftR; k.Box(steel, V(0, c + 0.42f, z + e * 0.16f), V(0.18f, 0.5f, 0.12f)); k.Box(dark, V(0, c + 0.24f, z + e * 0.12f), V(3.0f, 0.16f, 0.07f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) { float x = -1.3f + i * 0.52f; k.Tube(dark, V(x, c + 0.2f, z - 0.05f), V(x, c + 0.2f, z + 0.05f), 0.2f, 14); k.Tube(Pt("#E3AE1E", 0.5f), V(x, c + 0.2f, z - 0.055f), V(x, c + 0.2f, z + 0.055f), 0.07f, 8); } k.Box(steel, V(0, c + 0.95f, z + e * 0.45f), V(3.0f, 0.05f, 0.4f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) k.Tube(steel, V(f * 1.45f, c + 0.95f, z + e * 0.6f), V(f * 1.45f, c + 1.85f, z + e * 0.6f), 0.022f, 5); k.Tube(steel, V(-1.45f, c + 1.85f, z + e * 0.6f), V(1.45f, c + 1.85f, z + e * 0.6f), 0.022f, 5); }
                k.Box(Pt("#F4F1EA", 0.3f), V(0.45f, 3.0f, 0), V(0.03f, 0.55f, 0.55f), 0, 0.5f, true, true);
            });
            Sign(foot + V(0.48f, 3.0f, 0), 90, n.ToString(), "#1E2F45", 0.5f, 0.5f, b.G); return b;
        }

        /// The chair's shape: a bent hanger, a slatted seat and back, armrests, the bar with its footrest.
        static void ChairLook(Transform c, string hex)
        {
            var k = new Kit { Chart = true }; var steel = Pt("#9AA2AA", 0.7f); var dark = Pt("#24272C", 0.4f); var pad = Pt(hex, 0.35f); float D = ChairDrop;
            k.Box(dark, V(0, -0.05f, 0), V(0.16f, 0.22f, 0.5f), 0, 0.5f, true, true); k.Tube(dark, V(-0.1f, -0.02f, 0.12f), V(0.1f, -0.02f, 0.12f), 0.07f, 8);
            var pts = new[] { V(0, -0.1f, 0), V(0, -0.5f, -0.08f), V(0, -0.95f, -0.34f), V(0, -1.5f, -0.42f), V(0, -D + 0.78f, -0.36f) }; for (int i = 0; i < 4; i++) k.Tube(steel, pts[i], pts[i + 1], 0.05f, 9);
            k.Tube(steel, V(-0.98f, -D + 0.78f, -0.36f), V(0.98f, -D + 0.78f, -0.36f), 0.035f, 8);
            for (int s = 0; s < 3; s++) { float x = (s - 1) * 0.64f; for (int i = 0; i < 4; i++) { k.Box(pad, V(x, -D + 0.02f, -0.16f + i * 0.14f), V(0.59f, 0.06f, 0.125f), 0, 0.5f, true, true); k.Box(pad, V(x, -D + 0.2f + i * 0.14f, -0.27f - i * 0.02f), V(0.59f, 0.125f, 0.05f), Quaternion.Euler(-9, 0, 0), Vector2.one, true, true); } }
            foreach (int e in new[] { -1, 1 }) { float x = e * 0.98f; k.Tube(steel, V(x, -D + 0.78f, -0.36f), V(x, -D - 0.03f, -0.24f), 0.03f, 7); k.Tube(steel, V(x, -D - 0.03f, -0.24f), V(x, -D - 0.03f, 0.36f), 0.03f, 7); k.Tube(steel, V(x, -D + 0.32f, -0.28f), V(x, -D + 0.32f, 0.28f), 0.028f, 7); k.Tube(dark, V(x, -D + 0.33f, -0.1f), V(x, -D + 0.33f, 0.26f), 0.042f, 7); k.Tube(steel, V(x, -D + 0.32f, 0.28f), V(x, -D - 0.03f, 0.36f), 0.026f, 6); k.Tube(steel, V(x * 0.96f, -D + 0.7f, -0.3f), V(x * 0.96f, -D + 0.52f, 0.5f), 0.024f, 6); }
            k.Tube(steel, V(-0.95f, -D + 0.52f, 0.5f), V(0.95f, -D + 0.52f, 0.5f), 0.028f, 7); k.Tube(steel, V(0, -D + 0.52f, 0.5f), V(0, -D - 0.42f, 0.66f), 0.024f, 6); k.Tube(steel, V(-0.75f, -D - 0.42f, 0.66f), V(0.75f, -D - 0.42f, 0.66f), 0.028f, 7);
            k.Tube(steel, V(-0.98f, -D - 0.04f, 0.1f), V(0.98f, -D - 0.04f, 0.1f), 0.03f, 6); k.Build(c, "Chair", true, true);
        }

        static void SnowcatLook(Transform c)
        {
            var k = new Kit { Chart = true }; var red = Pt("#C8372D", 0.6f); var dark = Pt("#1F2227", 0.35f); var steel = Pt("#8E969E", 0.65f); var glass = Pt("#22313A", 0.95f); var I = Quaternion.identity;
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * 1.62f; var track = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 10; track.Add(V(x, 0.62f + Mathf.Sin(a) * 0.52f, -1.75f + Mathf.Cos(a) * 0.52f)); } for (int i = 0; i <= 10; i++) { float a = -Mathf.PI / 2 + i * Mathf.PI / 10; track.Add(V(x, 0.62f + Mathf.Sin(a) * 0.52f, 1.75f + Mathf.Cos(a) * 0.52f)); }
                for (int i = 0; i < track.Count; i++) { var a = track[i]; var b = track[(i + 1) % track.Count]; var d = b - a; if (d.magnitude < 0.02f) continue; var q = Quaternion.LookRotation(d.normalized, Vector3.right); int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 0.25f)); k.Box(dark, (a + b) / 2, V(0.05f, 1.0f, d.magnitude + 0.04f), q, Vector2.one, true, true); for (int j = 0; j < n; j++) k.Box(steel, Vector3.Lerp(a, b, (j + 0.5f) / n), V(0.13f, 1.08f, 0.05f), q, Vector2.one, true, true); }
                for (int i = 0; i < 5; i++) { float z = -1.75f + i * 0.875f, r = i == 0 ? 0.42f : 0.36f; k.Tube(dark, V(x - 0.4f, 0.6f, z), V(x + 0.4f, 0.6f, z), r, 18); foreach (int f in new[] { -1, 1 }) { k.Tube(steel, V(x + f * 0.4f, 0.6f, z), V(x + f * 0.43f, 0.6f, z), r * 0.6f, 14); k.Tube(red, V(x + f * 0.43f, 0.6f, z), V(x + f * 0.46f, 0.6f, z), r * 0.25f, 8); } }
                Shell(k, red, V(x, 1.24f, 0), V(1.0f, 0.1f, 3.9f), 0.03f, I);
                k.Tube(steel, V(e * 0.7f, 0.9f, 2.0f), V(e * 0.9f, 0.75f, 3.0f), 0.09f, 8); k.Tube(Nickel, V(e * 0.35f, 1.3f, 1.9f), V(e * 0.5f, 1.05f, 2.9f), 0.05f, 8); k.Tube(dark, V(e * 0.35f, 1.3f, 1.9f), V(e * 0.42f, 1.18f, 2.4f), 0.08f, 8);
                k.Box(Shapes.Glow(Shapes.Hex("#FFF1C9")), V(e * 0.8f, 1.72f, 1.97f), V(0.34f, 0.16f, 0.03f)); k.Box(Shapes.Glow(Shapes.Hex("#FFF1C9")), V(e * 0.65f, 3.4f, 1.28f), V(0.26f, 0.14f, 0.1f)); k.Box(Pt("#A01818", 0.6f), V(e * 0.95f, 1.75f, -2.22f), V(0.2f, 0.14f, 0.03f)); k.Tube(dark, V(e * 1.15f, 2.55f, 1.3f), V(e * 1.6f, 2.6f, 1.5f), 0.025f, 5); k.Box(dark, V(e * 1.62f, 2.55f, 1.52f), V(0.2f, 0.42f, 0.07f), 0, 0.5f, true, true);
            }
            Shell(k, red, V(0, 1.6f, -0.1f), V(2.5f, 0.85f, 4.2f), 0.16f, I); Shell(k, red, V(0, 1.45f, 1.75f), V(2.3f, 0.6f, 0.5f), 0.1f, I); for (int i = 0; i < 6; i++) k.Box(dark, V(0, 1.28f + i * 0.07f, 2.01f), V(1.1f, 0.035f, 0.03f), 0, 0.5f, true, true);
            // The cab: glass all round between painted pillars.
            Shell(k, glass, V(0, 2.62f, 0.35f), V(2.15f, 1.2f, 1.9f), 0.2f, I); Shell(k, red, V(0, 3.22f, 0.35f), V(2.35f, 0.2f, 2.1f), 0.08f, I); foreach (int e in new[] { -1, 1 }) { foreach (var z in new[] { 1.2f, 0.25f, -0.55f }) k.Box(red, V(e * 1.04f, 2.6f, z), V(0.1f, 1.2f, 0.1f)); k.Box(dark, V(e * 1.1f, 2.2f, 0.45f), V(0.03f, 0.05f, 0.22f), 0, 0.5f, true, true); k.Tube(dark, V(e * 0.4f, 2.1f, 1.32f), V(e * 0.75f, 2.85f, 1.32f), 0.016f, 4); k.Box(steel, V(e * 1.2f, 1.42f, 0.5f), V(0.35f, 0.06f, 0.6f), 0, 0.5f, true, true); }
            k.Box(dark, V(0, 2.05f, -1.4f), V(2.0f, 0.5f, 1.2f)); for (int i = 0; i < 9; i++) k.Box(steel, V(-0.8f + i * 0.2f, 2.32f, -1.4f), V(0.06f, 0.04f, 1.1f)); k.Tube(steel, V(-0.8f, 2.2f, -1.0f), V(-0.8f, 3.3f, -1.0f), 0.07f, 9);
            // The blade, wings bent forward, and the tiller with its comb at the back.
            foreach (int e in new[] { -1, 0, 1 }) { var q = Quaternion.Euler(0, e * -22, 0); var o = V(e * 1.95f, 0, e == 0 ? 3.05f : 3.23f); for (int i = 0; i < 6; i++) { float t = i / 5f; k.Box(i == 0 ? steel : red, o + q * V(0, 0.18f + i * 0.2f, 0.18f - Mathf.Sin(t * Mathf.PI) * 0.16f), V(e == 0 ? 2.5f : 1.55f, 0.22f, 0.09f), q * Quaternion.Euler((0.5f - t) * -30, 0, 0), Vector2.one, true, true); } }
            foreach (int e in new[] { -1, 1 }) k.Tube(steel, V(e * 0.8f, 1.1f, -2.1f), V(e * 0.8f, 0.55f, -3.0f), 0.08f, 8); Shell(k, dark, V(0, 0.55f, -3.15f), V(4.3f, 0.5f, 0.7f), 0.12f, I); k.Box(Pt("#17191C", 0.1f), V(0, 0.28f, -3.75f), V(4.3f, 0.05f, 0.9f), Quaternion.Euler(-14, 0, 0), Vector2.one, true, true); for (int i = 0; i < 28; i++) k.Box(dark, V(-2.08f + i * 0.154f, 0.14f, -4.2f), V(0.05f, 0.1f, 0.3f), 0, 0.5f, true, true);
            k.Build(c, "Snowcat", true, true);
        }

        /// The deck in front of the ski lodge: boards, two round fires, wide chairs, racks full of skis.
        void LodgeDeck()
        {
            Place(V(-1475, 0, 344), 17, "Lodge deck", (k, snow, lit) =>
            {
                var plank = Surf.Get("timber", "#94744F", 0.8f); for (float x = -7; x < 7; x += 0.28f) k.Box(plank, V(x + 0.14f, 0.26f, 0), V(0.255f, 0.07f, 26)); foreach (int e in new[] { -1, 1 }) { k.Box(PineTrim, V(e * 7, 0.12f, 0), V(0.1f, 0.26f, 26)); k.Box(PineTrim, V(0, 0.12f, e * 13), V(14, 0.26f, 0.1f)); for (int i = 0; i < 4; i++) snow.Heap(V(-5 + i * 3.3f, 0, e * 13.9f), 1.8f, 0.5f, 0.6f, 0, 12, 5); }
                var posts = new List<Vector3>(); foreach (int e in new[] { -1, 1 }) foreach (var x in new[] { -6.6f, 0, 6.4f }) { var p = V(x, 0.28f, e * 12.6f); k.Tube(Hewn, p, p + V(0, 3.6f, 0), 0.1f, 8); snow.Heap(p + V(0, 3.58f, 0), 0.13f, 0.11f, 1, 0, 7, 3, 0); posts.Add(p + V(0, 3.45f, 0)); } for (int i = 0; i < 3; i++) Bulbs(k, posts[i], posts[i + 3], 1.1f, i);
            }, n =>
            {
                // Racks along the back, skis and poles leaned on both sides.
                string[] ski = { "#C8322E", "#2D5FB8", "#E3B62E", "#2F7A4B", "#E9ECEE", "#5B3A7A" };
                for (float z = -25; z < 29; z += 9)
                {
                    foreach (int e in new[] { -1, 1 }) { n.Tube(Hewn, V(-8, 0, z + e * 1.7f), V(-8, 1.25f, z + e * 1.7f), 0.07f, 8); n.Tube(Hewn, V(-8.45f, 0.05f, z + e * 1.7f), V(-7.55f, 0.05f, z + e * 1.7f), 0.05f, 6); }
                    n.Tube(Hewn, V(-8, 1.2f, z - 1.8f), V(-8, 1.2f, z + 1.8f), 0.055f, 8);
                    for (int i = 0; i < 9; i++)
                    {
                        int id = i * 7 + Mathf.RoundToInt(z); if ((id & 7) == 3) continue; int e = i % 2 == 0 ? -1 : 1; var q = Quaternion.Euler(0, 0, e * 13); var o = V(-8 + e * 0.3f, 0, z - 1.45f + i * 0.36f); var m = Pt(ski[(id & 1023) % 6], 0.6f);
                        foreach (var d in new[] { -0.055f, 0.055f }) { n.Box(m, o + q * V(0, 0.86f, d), V(0.025f, 1.6f, 0.085f), q, Vector2.one, true, true); n.Box(m, o + q * V(-e * 0.03f, 1.71f, d), V(0.025f, 0.16f, 0.075f), q * Quaternion.Euler(0, 0, e * 24), Vector2.one, true, true); n.Box(Pt("#1E1F22", 0.4f), o + q * V(e * 0.03f, 0.82f, d), V(0.05f, 0.26f, 0.06f), q, Vector2.one, true, true); }
                        n.Tube(Pt("#C9CED3", 0.7f), o + q * V(e * 0.04f, 0, 0.16f), o + q * V(e * 0.04f, 1.2f, 0.16f), 0.01f, 4, false);
                    }
                }
                foreach (var z in new[] { -8f, 8f })
                {
                    var pit = V(-1, 0.3f, z); FirePit(n, pit);
                    for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var q = Quaternion.Euler(0, a, 0) * V(0, 0, 3.3f); Adirondack(n, pit + q, a + 180, i % 2 == 0 ? "#B3342B" : "#2F5D8A", i % 2 == 0); }
                }
            });
        }

        static void Adirondack(Kit k, Vector3 at, float yaw, string hex, bool throwOn)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y); var m = Surf.Get("timber", hex, 1); void B(float x, float y, float z, float w, float h, float d, float tilt) => k.Box(m, p.P(x, y, z), V(w, h, d), p.Turn * Quaternion.Euler(tilt, 0, 0), Vector2.one, true, true);
            for (int i = 0; i < 5; i++) B(0, 0.36f - i * 0.03f, 0.26f - i * 0.13f, 0.6f, 0.03f, 0.115f, -13); for (int i = 0; i < 5; i++) { float h = 0.86f - Mathf.Abs(i - 2) * 0.07f; B((i - 2) * 0.125f, 0.22f + h / 2, -0.38f - h * 0.18f, 0.112f, h, 0.025f, -22); }
            foreach (int e in new[] { -1, 1 }) { B(e * 0.32f, 0.27f, 0.3f, 0.06f, 0.55f, 0.1f, 0); B(e * 0.32f, 0.2f, -0.12f, 0.04f, 0.1f, 0.95f, -13); B(e * 0.37f, 0.56f, -0.06f, 0.15f, 0.03f, 0.78f, 0); }
            if (throwOn) { var w = Sf("weave", "#E7DDC4", 2); k.Box(w, p.P(0.05f, 0.85f, -0.5f), V(0.4f, 0.55f, 0.06f), p.Turn * Quaternion.Euler(-22, 0, 0), Vector2.one, true, true); }
        }

        /// A barrel hot tub: staves, hoops, a step, a folded cover.
        void HotTub(Vector3 at, float yaw)
        {
            Place(at, 3, "Hot tub", (k, snow, lit) =>
            {
                const int N = 26; for (int i = 0; i < N; i++) { float a = i * 360f / N; var q = Quaternion.Euler(0, a, 0); k.Box(Surf.Get("timber", i % 3 == 0 ? "#8A5D3C" : "#9A6B46", 0.9f), q * V(0, 0.47f, 1.16f), V(0.27f, 0.94f, 0.07f), q, Vector2.one * 0.5f, true); } foreach (var y in new[] { 0.14f, 0.7f }) k.Ring(PineIron, V(0, y, 0), 1.215f, 0.05f, N); k.Ring(Surf.Get("timber", "#5E4630", 1), V(0, 0.8f, 0), 1.12f, 0.14f, N, 0, 360, true);
                k.Disc(Surf.Water("#4FA8B8", 0.6f), V(0, 0.84f, 0), 1.12f, N); var r = Quaternion.Euler(0, yaw, 0); for (int i = 0; i < 2; i++) k.Box(Hewn, r * V(0, 0.15f + i * 0.26f, 1.75f - i * 0.28f), V(0.9f, 0.06f, 0.3f), r, Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(Hewn, r * V(e * 0.42f, 0.2f, 1.6f), V(0.06f, 0.42f, 0.55f), r, Vector2.one * 0.5f, true, true);
                for (int i = 0; i < 6; i++) { float a = i * 1.05f + 2; snow.Heap(V(Mathf.Cos(a) * 1.7f, 0, Mathf.Sin(a) * 1.7f), 0.7f, 0.25f, 1, 0, 9, 4); }
            }, n => { n.Box(Sf("weave", "#F1ECE0", 2), V(0.9f, 0.97f, -0.7f), V(0.35f, 0.07f, 0.28f), 40); n.Cyl(Pt("#7A3B30", 0.4f), V(-0.95f, 0.94f, -0.68f), 0.04f, 0.1f, 9); });
        }

        /// The mesa's round-roofed tin hangar.
        void TinHangar(Vector3 at)
        {
            Place(at, 9, "Hangar", (k, snow, lit) =>
            {
                var tin = Surf.Get("corrugated", "#93897C"); var rust = Surf.Get("corrugated", "#8A5A40"); const int N = 20; const float R = 4.6f, L = 6; Vector3 P(int i, float x, float r = R) { float a = i * Mathf.PI / N; return V(x, Mathf.Sin(a) * r, -Mathf.Cos(a) * r); }
                for (int i = 0; i < N; i++) for (int s = 0; s < 6; s++) { float x0 = -L + s * 2, x1 = x0 + 2; k.Face((i * 5 + s * 3) % 11 == 0 ? rust : tin, P(i, x0), P(i + 1, x0), P(i + 1, x1), P(i, x1), Vector2.one * 0.5f); if (s > 0) k.Tube(tin, P(i, x0, R + 0.02f), P(i + 1, x0, R + 0.02f), 0.05f, 5, false); }
                foreach (int e in new[] { -1, 1 }) { float x = e * L; for (int i = 0; i < N; i++) { var a = P(i, x); var b = P(i + 1, x); var c = V(x, 0, a.z); var d = V(x, 0, b.z); Vector2 T(Vector3 p) => V2(p.z, p.y) / 2; if (a.y < 0.01f) { if (e > 0) k.Tri(tin, a, b, d, T(a), T(b), T(d)); else k.Tri(tin, d, b, a, T(d), T(b), T(a)); } else if (b.y < 0.01f) { if (e > 0) k.Tri(tin, c, a, b, T(c), T(a), T(b)); else k.Tri(tin, b, a, c, T(b), T(a), T(c)); } else if (e > 0) k.Quad(tin, c, a, b, d, T(c), T(a), T(b), T(d)); else k.Quad(tin, d, b, a, c, T(d), T(b), T(a), T(c)); } }
                foreach (int e in new[] { -1, 1 }) { k.Box(rust, V(L + 0.08f, 1.75f, e * 1.4f), V(0.08f, 3.5f, 2.75f)); foreach (var y in new[] { 0.3f, 1.75f, 3.2f }) k.Box(PineIron, V(L + 0.13f, y, e * 1.4f), V(0.05f, 0.1f, 2.7f)); k.Box(PineIron, V(L + 0.17f, 1.5f, e * 0.2f), V(0.05f, 0.4f, 0.05f)); } k.Box(PineIron, V(L + 0.15f, 3.62f, 0), V(0.16f, 0.14f, 6.4f));
                k.Box(PineCap, V(0, -0.45f, 0), V(12.6f, 0.9f, 9.8f)); k.Tube(PineIron, V(L + 0.05f, 4.2f, 0), V(L + 0.7f, 4.4f, 0), 0.03f, 5); k.Cyl(PineIron, V(L + 0.7f, 4.15f, 0), 0.26f, 0.22f, 12, true, 0.5f, 0.06f); lit.Disc(PineWarm, V(L + 0.7f, 4.17f, 0), 0.2f, 10);
                snow.Sheet(20, 9, (i, j) => { float a = Mathf.Lerp(58, 122, j / 8f) * Mathf.Deg2Rad, r = R + 0.02f + 0.24f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(j / 8f * Mathf.PI))) * (0.7f + 0.6f * Mathf.PerlinNoise(i * 0.4f, j * 0.4f)); return V(Mathf.Lerp(-L, L, i / 19f), Mathf.Sin(a) * r, -Mathf.Cos(a) * r); }, Vector3.up);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) snow.Heap(V(-4.5f + i * 3, 0, e * 5), 1.9f, 0.7f, 0.5f, 0, 12, 5);
            });
        }

        /// A high-wing bush plane on fat tires, nose toward local +z.
        static void BushPlaneLook(Transform t)
        {
            var k = new Kit { Chart = true }; var white = Pt("#E9E4DA", 0.6f); var red = Pt("#B3342B", 0.6f); var dark = Pt("#1F2227", 0.4f); var glass = Pt("#2B3B45", 0.95f);
            float[] z = { 3.55f, 3.3f, 2.6f, 1.9f, 0.6f, -0.6f, -2.2f, -3.7f }, w = { 0.25f, 0.44f, 0.56f, 0.62f, 0.64f, 0.58f, 0.34f, 0.1f }, lo = { 1.2f, 1.0f, 0.86f, 0.8f, 0.8f, 0.86f, 1.12f, 1.42f }, hi = { 1.55f, 1.72f, 1.82f, 1.86f, 2.2f, 2.16f, 1.9f, 1.72f }; const int N = 16;
            Vector3 P(int s, int i) { float a = i * Mathf.PI * 2 / N, c = Mathf.Cos(a), q = Mathf.Sin(a); c = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.6f); q = Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), 0.6f); return V(c * w[s], (lo[s] + hi[s]) / 2 + q * (hi[s] - lo[s]) / 2, z[s]); }
            for (int s = 0; s < z.Length - 1; s++) for (int i = 0; i < N; i++) { float y = (P(s, i).y + P(s + 1, i).y) / 2; k.Face(y < 1.38f && y > 1.05f ? red : white, P(s, i), P(s, i + 1), P(s + 1, i + 1), P(s + 1, i), Vector2.one); } for (int i = 0; i < N; i++) k.Tri(dark, P(0, i + 1), P(0, i), V(0, 1.38f, 3.56f), Vector2.zero, Vector2.up, Vector2.one);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(glass, V(e * 0.63f, 1.86f, 0.75f), V(0.03f, 0.42f, 0.85f)); k.Box(glass, V(e * 0.61f, 1.86f, -0.2f), V(0.03f, 0.4f, 0.75f)); k.Tube(dark, V(e * 0.65f, 1.65f, 0.3f), V(e * 0.65f, 1.65f, 0.42f), 0.015f, 4); k.Tube(white, V(e * 0.6f, 0.95f, 0.8f), V(e * 3.0f, 2.22f, 0.8f), 0.045f, 8); k.Tube(dark, V(e * 0.5f, 0.95f, 1.3f), V(e * 1.05f, 0.42f, 1.4f), 0.05f, 8); k.Tube(dark, V(e * 0.94f, 0.4f, 1.4f), V(e * 1.2f, 0.4f, 1.4f), 0.4f, 20); k.Tube(white, V(e * 1.2f, 0.4f, 1.4f), V(e * 1.22f, 0.4f, 1.4f), 0.17f, 12); k.Tube(white, V(e * 0.93f, 0.4f, 1.4f), V(e * 0.94f, 0.4f, 1.4f), 0.17f, 12); k.Tube(PineIron, V(e * 0.3f, 1.12f, 3.0f), V(e * 0.36f, 0.95f, 2.8f), 0.05f, 7);
                k.Box(Shapes.Glow(Shapes.Hex(e > 0 ? "#3DDC97" : "#FF4D4D")), V(e * 5.52f, 2.36f, 0.9f), V(0.06f, 0.06f, 0.14f));
            }
            // The wing and tail are real airfoil shapes: thick at the front, thin at the back.
            void Foil(Material m, Vector3 a, Vector3 b, float chord, float thick, Vector3 up, Material tip) { float[] fx = { 0.5f, 0.42f, 0.2f, -0.1f, -0.5f }, fy = { 0.08f, 0.45f, 0.6f, 0.45f, 0.05f }; Vector3 F(Vector3 o, int i, int s) => o + V(0, 0, fx[i] * chord) + up * (fy[i] * thick * s); for (int i = 0; i < 4; i++) { k.Face(m, F(a, i + 1, 1), F(a, i, 1), F(b, i, 1), F(b, i + 1, 1), Vector2.one * 0.5f); k.Face(m, F(b, i + 1, -1), F(b, i, -1), F(a, i, -1), F(a, i + 1, -1), Vector2.one * 0.5f); k.Face(tip, F(b, i, 1), F(b, i, -1), F(b, i + 1, -1), F(b, i + 1, 1), Vector2.one); k.Face(tip, F(a, i + 1, 1), F(a, i + 1, -1), F(a, i, -1), F(a, i, 1), Vector2.one); } }
            Foil(red, V(-5.5f, 2.34f, 0.8f), V(-4.4f, 2.32f, 0.8f), 1.55f, 0.2f, Vector3.up, red); Foil(white, V(-4.4f, 2.32f, 0.8f), V(4.4f, 2.32f, 0.8f), 1.55f, 0.2f, Vector3.up, white); Foil(red, V(4.4f, 2.32f, 0.8f), V(5.5f, 2.34f, 0.8f), 1.55f, 0.2f, Vector3.up, red); Foil(white, V(-1.75f, 1.66f, -3.4f), V(1.75f, 1.66f, -3.4f), 0.85f, 0.09f, Vector3.up, red); Foil(red, V(0, 2.95f, -3.6f), V(0, 1.7f, -3.35f), 0.95f, 0.09f, Vector3.right, red);
            k.Quad(glass, V(-0.5f, 1.84f, 1.72f), V(-0.46f, 2.26f, 1.12f), V(0.46f, 2.26f, 1.12f), V(0.5f, 1.84f, 1.72f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, V(0.5f, 1.84f, 1.72f), V(0.46f, 2.26f, 1.12f), V(-0.46f, 2.26f, 1.12f), V(-0.5f, 1.84f, 1.72f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            k.Tube(red, V(0, 1.38f, 3.55f), V(0, 1.38f, 3.95f), 0.17f, 12, true, 0.02f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) k.Box(i == 4 ? Pt("#E3AE1E", 0.5f) : dark, V(0, 1.38f + e * (0.18f + i * 0.17f), 3.7f), V(0.14f - i * 0.012f, 0.175f, 0.03f), Quaternion.Euler(0, e * (38 - i * 6), 0), Vector2.one, true, true);
            k.Tube(dark, V(0, 1.4f, -3.4f), V(0, 0.42f, -3.75f), 0.03f, 6); k.Tube(dark, V(-0.05f, 0.14f, -3.8f), V(0.05f, 0.14f, -3.8f), 0.14f, 12); k.Tube(dark, V(0, 0.42f, -3.75f), V(0, 0.14f, -3.8f), 0.025f, 5); k.Build(t, "Plane", true, true);
        }
    }
}
