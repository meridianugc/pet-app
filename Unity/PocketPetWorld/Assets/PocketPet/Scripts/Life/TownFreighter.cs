using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Dolores, Sky Cargo's old four-engine freighter, parked at the north end of the cargo yard with her ramp down. She is made
    /// when you come near the yard on a night she's in, and she is the same airplane that takes off down the runway.
    public partial class Town
    {
        /// Where she stands, nose to the west, and the end of her ramp.
        public static readonly Vector3 FreighterAt = new Vector3(513, 0.05f, 1118), FreighterFoot = new Vector3(523.9f, 0.05f, 1118);
        public const float FreighterYaw = 270, FreighterGateX = 546.2f;
        /// The ground you can walk to get to her: across the taxi lane, then her corner of the apron.
        static readonly Rect FreighterPath = Rect.MinMaxRect(541, 1062, 551, 1097), FreighterApron = Rect.MinMaxRect(522, 1096, 548, 1140);

        /// Rings along her body, nose first: how far along, how high the middle is, how wide, how tall.
        static readonly (float z, float y, float w, float h)[] FreighterRings =
        {
            (15.3f, 2.25f, 0.12f, 0.12f), (14.9f, 2.3f, 0.6f, 0.55f), (14.2f, 2.42f, 1.08f, 0.98f), (13.2f, 2.62f, 1.55f, 1.45f), (12.1f, 2.82f, 1.92f, 1.86f), (10.8f, 2.95f, 2.2f, 2.2f), (9.2f, 3, 2.35f, 2.35f), (4, 3, 2.35f, 2.35f), (-1, 3, 2.35f, 2.35f), (-5.2f, 3.02f, 2.34f, 2.33f), (-7.6f, 3.35f, 2.2f, 2.08f),
            (-10.2f, 3.86f, 1.86f, 1.62f), (-12.6f, 4.34f, 1.4f, 1.16f), (-14.8f, 4.74f, 0.86f, 0.74f), (-16.6f, 5.02f, 0.32f, 0.32f),
        };
        static readonly float[] FreighterEngines = { -10.4f, -5.2f, 5.2f, 10.4f };

        /// A point on her skin: z along, a degrees round from straight up (positive to her right), and the way it faces.
        static Vector3 FreighterSkin(float z, float a, out Vector3 n, float off = 0)
        {
            int i = 0; while (i < FreighterRings.Length - 2 && FreighterRings[i + 1].z > z) i++; var p = FreighterRings[i]; var q = FreighterRings[i + 1]; float t = Mathf.InverseLerp(p.z, q.z, z), y = Mathf.Lerp(p.y, q.y, t), w = Mathf.Lerp(p.w, q.w, t), h = Mathf.Lerp(p.h, q.h, t), s = Mathf.Sin(a * Mathf.Deg2Rad), c = Mathf.Cos(a * Mathf.Deg2Rad);
            n = V(s / Mathf.Max(0.05f, w), c / Mathf.Max(0.05f, h), (p.w - q.w) / Mathf.Max(0.05f, p.z - q.z) * -1 / Mathf.Max(0.3f, w)).normalized; return V(s * w, y + c * h, z) + n * off;
        }

        /// Builds her under "on", nose along z, wheels on the ground. Children: "Prop 0" to "Prop 3" and "Ramp".
        public static IEnumerator FreighterSteps(Transform on)
        {
            var white = Pt("#EEF0EE", 0.62f); var belly = Pt("#A9AFB4", 0.55f); var purple = Pt("#5E3FA8", 0.6f); var lilac = Pt("#A58BE0", 0.55f); var dark = Pt("#1B1F24", 0.5f); var steel = Pt("#B9BFC4", 0.85f); var glass = Pt("#0F1A24", 0.96f); var tyre = Pt("#17181A", 0.2f); var seam = Pt("#C3C8CA", 0.5f); var yellow = Pt("#E9B92C", 0.4f); var red = Pt("#C8322B", 0.45f); var lamp = Shapes.Glow(Shapes.Hex("#FFF1D6")); var o = Vector2.zero;
            GameObject Done(Kit kit, string name, Transform to = null) => kit.Build(to != null ? to : on, name, true, true);

            // ---- The body: white over grey with a purple belt that sweeps up to the tail. Open underneath where the ramp hangs.
            const int Round = 32; var k = new Kit { Chart = true }; for (int i = 0; i + 1 < FreighterRings.Length; i++)
            {
                float z0 = FreighterRings[i].z, z1 = FreighterRings[i + 1].z; int cut = Mathf.Max(1, Mathf.RoundToInt((z0 - z1) / 1.3f)); for (int c = 0; c < cut; c++)
                {
                    float a = Mathf.Lerp(z0, z1, c / (float)cut), b = Mathf.Lerp(z0, z1, (c + 1f) / cut); for (int r = 0; r < Round; r++)
                    {
                        float t0 = r * 360f / Round, t1 = (r + 1) * 360f / Round, mid = Mathf.Abs(Mathf.DeltaAngle(0, (t0 + t1) / 2)), z = (a + b) / 2; if (z < -5.2f && z > -10.2f && mid > 131) continue;
                        float sweep = z < -3 ? (-3 - z) * 6.5f : 0; var m = mid > 122 ? belly : mid > 84 - sweep && mid < 101 - sweep * 0.55f ? purple : mid >= 101 - sweep * 0.55f && mid < 107 - sweep * 0.5f ? lilac : white;
                        Vector3 p0 = FreighterSkin(a, t0, out _), p1 = FreighterSkin(a, t1, out _), p2 = FreighterSkin(b, t1, out _), p3 = FreighterSkin(b, t0, out _); k.Quad(m, p0, p1, p2, p3, o, o, o, o);
                    }
                    if (a < 13 && a > -14 && c > 0) for (int r = 0; r < Round; r++) { float t = r * 360f / Round; if (a <= -5.2f && a >= -10.2f && Mathf.Abs(Mathf.DeltaAngle(0, t + 5)) > 127) continue; k.Tube(seam, FreighterSkin(a, t, out _, 0.002f), FreighterSkin(a, t + 360f / Round, out _, 0.002f), 0.006f, 4, false); }
                }
            }
            Done(k, "Body"); yield return null;

            // ---- The nose: a black tip, eight windows round the cockpit and two you look down through, wipers, her name.
            k = new Kit { Chart = true }; for (int r = 0; r < Round; r++) { float t0 = r * 360f / Round, t1 = t0 + 360f / Round; for (int c = 0; c < 3; c++) { float a = Mathf.Lerp(15.3f, 14.35f, c / 3f), b = Mathf.Lerp(15.3f, 14.35f, (c + 1) / 3f); k.Quad(dark, FreighterSkin(a, t0, out _, 0.012f), FreighterSkin(a, t1, out _, 0.012f), FreighterSkin(b, t1, out _, 0.012f), FreighterSkin(b, t0, out _, 0.012f), o, o, o, o); } }
            void Pane(float z0, float z1, float a0, float a1, float lean = 0)
            {
                foreach (var (m, off, pad) in new[] { (dark, 0.016f, 0.07f), (glass, 0.028f, 0f) }) { const int n = 4; float d = pad * 24; for (int i = 0; i < n; i++) for (int j = 0; j < 3; j++) { Vector3 S(int u, int v) { float f = u / (float)n, g = v / 3f; return FreighterSkin(Mathf.Lerp(z0 + pad, z1 - pad, g) + lean * Mathf.Abs(Mathf.Lerp(a0, a1, f)) * -0.012f, Mathf.Lerp(a0 - d, a1 + d, f), out _, off); } k.Quad(m, S(i, j), S(i + 1, j), S(i + 1, j + 1), S(i, j + 1), o, o, o, o); } }
            }
            foreach (int e in new[] { -1, 1 }) { void W(float z0, float z1, float a0, float a1) { if (e > 0) Pane(z0, z1, a0, a1); else Pane(z0, z1, -a1, -a0); } W(13.3f, 12.45f, 3, 27); W(13.15f, 12.3f, 31, 52); W(12.95f, 12.15f, 56, 72); W(12.0f, 11.3f, 50, 68); W(14.0f, 13.4f, 96, 118); k.Tube(dark, FreighterSkin(13.42f, e * 8, out _, 0.03f), FreighterSkin(12.7f, e * 20, out _, 0.05f), 0.012f, 5); }
            // The crew door on her left with its steps down, and round windows along the hold.
            for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) { var at = FreighterSkin(8 - i * 2.3f, e * 66, out var n, 0.004f); k.Tube(dark, at - n * 0.01f, at + n * 0.02f, 0.2f, 20); k.Tube(i % 3 == 1 ? lamp : glass, at + n * 0.02f, at + n * 0.028f, 0.155f, 20); }
            { var at = FreighterSkin(9.6f, -98, out var n, 0.012f); k.Box(dark, at, V(0.02f, 1.75f, 0.86f)); k.Box(white, at - V(0.012f, 0, 0), V(0.02f, 1.68f, 0.8f)); k.Box(steel, at - V(0.03f, 0.05f, -0.28f), V(0.03f, 0.05f, 0.16f)); for (int i = 0; i < 5; i++) k.Box(steel, V(-2.62f - i * 0.17f, 1.52f - i * 0.32f, 9.6f), V(0.24f, 0.04f, 0.72f)); foreach (float z in new[] { 9.24f, 9.96f }) { k.Tube(steel, V(-2.45f, 1.7f, z), V(-3.42f, 0.02f, z), 0.025f, 6); k.Tube(steel, V(-2.5f, 2.6f, z), V(-3.42f, 0.9f, z), 0.018f, 6); k.Tube(steel, V(-3.42f, 0.02f, z), V(-3.42f, 0.9f, z), 0.018f, 6); } }
            Done(k, "Nose"); foreach (int e in new[] { -1, 1 }) { Jet.Letters(on, V(e * 2.4f, 3.7f, 3.6f), e * 90, "SKY CARGO", "#5E3FA8", 6.4f, 0.9f); Jet.Letters(on, V(e * 2.24f, 2.66f, 10.9f), e * 90 - e * 11, "Dolores", "#F4F1FA", 1.6f, 0.4f); } yield return null;

            // ---- The wing across her shoulders: thick at the root, rounded in front, flaps and a pair of numbers.
            k = new Kit { Chart = true }; (Vector3 lead, Vector3 trail, float thick) Rib(float x) { float t = Mathf.Abs(x) / 20; float y = 5.3f + Mathf.Abs(x) * 0.022f; return (V(x, y, 2.75f - t * 0.7f), V(x, y - 0.05f, -1.55f + t * 1.0f), 0.62f * (1 - t * 0.62f)); }
            Vector3 Foil(float x, int s) { var (l, tr, th) = Rib(x); float[] u = { 0, 0.03f, 0.12f, 0.35f, 0.7f, 1, 0.7f, 0.35f, 0.12f, 0.03f }; float[] up = { 0, 0.42f, 0.8f, 1, 0.58f, 0, -0.3f, -0.5f, -0.45f, -0.28f }; return Vector3.Lerp(l, tr, u[s]) + V(0, up[s] * th * 0.62f, 0); }
            for (int i = 0; i < 40; i++) { float a = -20 + i, b = a + 1; for (int s = 0; s < 10; s++) { int n = (s + 1) % 10; bool tip = Mathf.Abs(a + b) / 2 > 18.8f; var m = tip ? purple : s == 0 || s == 9 ? steel : s < 5 ? white : belly; k.Quad(m, Foil(a, n), Foil(a, s), Foil(b, s), Foil(b, n), o, o, o, o); } }
            foreach (float x in new[] { -20f, 20 }) for (int s = 1; s < 9; s++) { if (x < 0) k.Tri(purple, Foil(x, 0), Foil(x, s), Foil(x, s + 1), o, o, o); else k.Tri(purple, Foil(x, 0), Foil(x, s + 1), Foil(x, s), o, o, o); }
            foreach (int e in new[] { -1, 1 }) { foreach (var (x0, x1) in new[] { (2.6f, 7.6f), (7.9f, 12.2f), (12.5f, 18.4f) }) { var a = Rib(e * x0); var b = Rib(e * x1); k.Tube(dark, Vector3.Lerp(a.lead, a.trail, 0.76f) + V(0, 0.17f, 0), Vector3.Lerp(b.lead, b.trail, 0.76f) + V(0, 0.12f, 0), 0.014f, 4); foreach (var q in new[] { a, b }) k.Tube(dark, Vector3.Lerp(q.lead, q.trail, 0.76f) + V(0, 0.15f, 0), q.trail + V(0, 0.03f, 0), 0.012f, 4); } k.Dome(Shapes.Glow(Shapes.Hex(e < 0 ? "#FF3B2E" : "#3DDC97")), Rib(e * 19.9f).lead + V(0, -0.02f, -0.3f), 0.11f, 0.2f, 12, 5); }
            // The fairing where wing meets body.
            for (int i = 0; i < 9; i++) { float z = 3.1f - i * 0.6f; k.Dome(white, V(0, 5.05f, z), 1.25f, 0.62f * Mathf.Sin(Mathf.PI * (0.14f + i / 11f)), 20, 5); } Done(k, "Wing"); yield return null;

            // ---- Four engines, each with a four-blade propeller of its own that turns.
            k = new Kit { Chart = true }; for (int n = 0; n < 4; n++)
            {
                float x = FreighterEngines[n]; var w = Rib(x); float y = w.lead.y - 0.32f, z = w.lead.z; k.Tube(white, V(x, y, z - 1.2f), V(x, y, z + 1.35f), 0.46f, 24, false, 0.5f); k.Tube(purple, V(x, y, z + 1.35f), V(x, y, z + 1.62f), 0.5f, 24, false, 0.44f); k.Tube(steel, V(x, y, z + 1.62f), V(x, y, z + 1.7f), 0.44f, 24, true, 0.34f); k.Tube(white, V(x, y, z - 1.2f), V(x, y - 0.02f, z - 3.1f), 0.46f, 24, true, 0.13f);
                k.Tube(dark, V(x, y - 0.36f, z + 1.66f), V(x, y - 0.36f, z + 0.7f), 0.2f, 16); k.Tube(dark, V(x + 0.34f, y - 0.1f, z - 0.7f), V(x + 0.48f, y - 0.16f, z - 1.35f), 0.13f, 14); for (int i = 0; i < 3; i++) k.Tube(seam, V(x, y, z + 0.9f - i * 0.8f), V(x, y, z + 0.885f - i * 0.8f), 0.495f - i * 0.008f, 24, false);
                var pr = new GameObject("Prop " + n).transform; pr.SetParent(on, false); pr.localPosition = V(x, y, z + 1.78f); pr.localRotation = Quaternion.Euler(0, 0, n * 23); var q = new Kit { Chart = true }; q.Tube(steel, V(0, 0, -0.08f), V(0, 0, 0.12f), 0.24f, 20, false, 0.22f); q.Tube(steel, V(0, 0, 0.12f), V(0, 0, 0.34f), 0.22f, 20, false, 0.13f); q.Tube(steel, V(0, 0, 0.34f), V(0, 0, 0.44f), 0.13f, 20, true, 0.02f);
                for (int b = 0; b < 4; b++) { var turn = Quaternion.Euler(0, 0, b * 90); for (int s = 0; s < 6; s++) { float r0 = 0.18f + s * 0.31f, r1 = r0 + 0.31f; Vector3 E(float r, float side) { float t = r / 2.04f, wide = 0.17f * Mathf.Sin(Mathf.PI * (0.2f + t * 0.62f)) + 0.03f, tw = Mathf.Lerp(62, 22, t) * Mathf.Deg2Rad; return turn * V(side * wide * Mathf.Cos(tw), r, side * wide * Mathf.Sin(tw)); } var m = s == 5 ? yellow : dark; q.Quad(m, E(r0, -1), E(r1, -1), E(r1, 1), E(r0, 1), o, o, o, o); q.Quad(m, E(r0, 1), E(r1, 1), E(r1, -1), E(r0, -1), o, o, o, o); } }
                Done(q, "Blades", pr);
            }
            Done(k, "Engines"); yield return null;

            // ---- The tail.
            k = new Kit { Chart = true }; void Slab(Material m, Vector3 l0, Vector3 t0, float w0, Vector3 l1, Vector3 t1, float w1, Vector3 side) { Vector3 S(Vector3 l, Vector3 t, float w, float u, float d) => Vector3.Lerp(l, t, u) + side * (w * d); float[] u = { 0, 0.05f, 0.3f, 1, 0.3f, 0.05f }, d = { 0, 0.55f, 1, 0.04f, -1, -0.55f }; bool flip = Vector3.Dot(Vector3.Cross(l1 - l0, S(l0, t0, w0, 0.3f, 1) - l0), side) < 0; for (int i = 0; i < 6; i++) { int n = (i + 1) % 6; Vector3 a = S(l0, t0, w0, u[i], d[i]), b = S(l1, t1, w1, u[i], d[i]), c = S(l1, t1, w1, u[n], d[n]), e = S(l0, t0, w0, u[n], d[n]); if (flip) k.Quad(m, e, c, b, a, o, o, o, o); else k.Quad(m, a, b, c, e, o, o, o, o); } for (int i = 1; i < 5; i++) { Vector3 a = S(l1, t1, w1, u[0], d[0]), b = S(l1, t1, w1, u[i], d[i]), c = S(l1, t1, w1, u[i + 1], d[i + 1]); if (flip) k.Tri(m, a, b, c, o, o, o); else k.Tri(m, a, c, b, o, o, o); } }
            Slab(purple, V(0, 5.1f, -9.6f), V(0, 5.0f, -16.6f), 0.24f, V(0, 6.6f, -11.7f), V(0, 6.6f, -16.8f), 0.2f, Vector3.right); Slab(purple, V(0, 6.6f, -11.7f), V(0, 6.6f, -16.8f), 0.2f, V(0, 11.4f, -14.9f), V(0, 11.4f, -17.3f), 0.1f, Vector3.right); foreach (int e in new[] { -1, 1 }) { Slab(white, V(e * 0.3f, 5.0f, -13.2f), V(e * 0.3f, 5.0f, -16.6f), 0.16f, V(e * 7.4f, 5.25f, -14.6f), V(e * 7.4f, 5.25f, -16.5f), 0.08f, Vector3.up); k.Box(lilac, V(e * 0.17f, 9.0f, -14.9f), V(0.02f, 0.4f, 2.2f)); k.Box(white, V(e * 0.2f, 8.3f, -14.9f), V(0.02f, 0.4f, 2.6f)); }
            k.Tube(dark, V(0, 5.6f, -15.35f), V(0, 11.2f, -16.45f), 0.02f, 4); k.Dome(Shapes.Glow(Shapes.Hex("#FF3B2E")), V(0, 11.4f, -16.2f), 0.1f, 0.18f, 12, 5); k.Dome(lamp, V(0, 5.0f, -16.85f), 0.09f, 0.12f, 10, 4); Done(k, "Tail"); yield return null;

            // ---- Wheels: two in a fat pod each side, two under the nose.
            k = new Kit { Chart = true }; void Wheel(float x, float z, float r, float w) { k.Tube(tyre, V(x - w / 2, r, z), V(x + w / 2, r, z), r, 28); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, V(x + e * w / 2, r, z), V(x + e * (w / 2 + 0.012f), r, z), r * 0.52f, 20); k.Tube(dark, V(x + e * w / 2, r, z), V(x + e * (w / 2 + 0.03f), r, z), r * 0.16f, 12); } }
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 12; i++) { float a = 2.9f - i * 0.5f, b = a - 0.5f; float R(float z) => 0.78f * Mathf.Sqrt(Mathf.Max(0.02f, 1 - Mathf.Pow((z + 0.1f) / 3.05f, 2) * Mathf.Abs((z + 0.1f) / 3.05f))); k.Tube(belly, V(e * 2.12f, 1.36f, a), V(e * 2.12f, 1.36f, b), R(a), 20, i == 0 || i == 11, R(b)); } Wheel(e * 2.3f, 0.75f, 0.56f, 0.42f); Wheel(e * 2.3f, -0.95f, 0.56f, 0.42f); Wheel(e * 0.24f, 10.6f, 0.4f, 0.26f); k.Box(red, V(e * 2.3f, 0.35f, -1.75f), V(0.4f, 0.24f, 0.24f)); k.Tube(lamp, V(e * 1.9f, 1.5f, 2.95f), V(e * 1.9f, 1.5f, 3.02f), 0.14f, 14); }
            k.Tube(steel, V(0, 0.4f, 10.6f), V(0, 1.2f, 10.8f), 0.09f, 12); k.Tube(steel, V(-0.2f, 0.4f, 10.6f), V(0.2f, 0.4f, 10.6f), 0.05f, 10); foreach (int e in new[] { -1, 1 }) k.Box(white, V(e * 0.5f, 0.75f, 10.7f), V(0.03f, 0.65f, 1.3f)); k.Box(steel, V(0, 0.78f, 11.4f), V(0.03f, 0.05f, 1.2f)); Done(k, "Wheels"); yield return null;

            // ---- What you see up the ramp from outside: floor, rollers, red webbing and light.
            k = new Kit { Chart = true }; var metal = Surf.Get("brushed", "#8F979C", 1) ?? steel; var quilt = Surf.Get("weave", "#7D8A7C", 1) ?? belly; k.Box(metal, V(0, 1.2f, 0.4f), V(3.1f, 0.1f, 11.2f)); foreach (float x in new[] { -0.86f, -0.3f, 0.3f, 0.86f }) { k.Box(dark, V(x, 1.258f, 0.4f), V(0.2f, 0.016f, 11.2f)); for (float z = -5; z < 5.9f; z += 0.34f) k.Tube(steel, V(x - 0.085f, 1.275f, z), V(x + 0.085f, 1.275f, z), 0.026f, 6); }
            for (int i = 0; i < 10; i++) { float a = -112 + i * 22.4f, b = a + 22.4f; Vector3 I(float t, float z) => V(Mathf.Sin(t * Mathf.Deg2Rad) * 2.2f, 3 + Mathf.Cos(t * Mathf.Deg2Rad) * 2.18f, z); k.Quad(quilt, I(a, -5.2f), I(b, -5.2f), I(b, 6), I(a, 6), V2(a, -5.2f), V2(b, -5.2f), V2(b, 6), V2(a, 6)); for (float z = -5; z < 6; z += 1.35f) k.Tube(seam, I(a, z) - V(0, 0.02f, 0), I(b, z) - V(0, 0.02f, 0), 0.04f, 5, false); } Vector2 V2(float a, float z) => new Vector2(z * 0.5f, a * 0.02f);
            k.Box(dark, V(0, 3, 6), V(4.2f, 4.2f, 0.05f)); foreach (float z in new[] { -4f, -0.6f, 2.8f }) k.Box(lamp, V(0, 5.06f, z), V(0.24f, 0.05f, 0.8f), 0, 0.5f, true, true); var net = Pt("#E6DFC8", 0.15f); var card = Pt("#C79F68", 0.1f); for (int i = 0; i < 8; i++) k.Box(card, V(-0.7f + i % 3 * 0.7f, 1.62f + i / 6 * 0.7f, -1.4f + i / 3 % 2 * 0.72f), V(0.66f, 0.66f, 0.66f)); for (int i = -3; i <= 3; i++) k.Tube(net, V(i * 0.34f, 2.75f, -1.8f), V(i * 0.36f, 1.28f, -2.0f), 0.014f, 5); for (int i = 0; i < 5; i++) k.Tube(net, V(-1.08f, 1.4f + i * 0.3f, -1.86f), V(1.08f, 1.4f + i * 0.3f, -1.86f), 0.014f, 5); Done(k, "Inside");
            var glow = new GameObject("Hold light").AddComponent<Light>(); glow.transform.SetParent(on, false); glow.transform.localPosition = V(0, 4.3f, -4.2f); glow.type = LightType.Point; glow.range = 13; glow.intensity = 2.6f; glow.color = Shapes.Hex("#FFE6BC"); glow.shadows = LightShadows.None;

            // ---- The ramp, hinged at the lip of the floor.
            var ramp = new GameObject("Ramp").transform; ramp.SetParent(on, false); ramp.localPosition = V(0, 1.24f, -5.2f); k = new Kit { Chart = true }; const float len = 5.14f; k.Box(metal, V(0, -0.05f, -len / 2), V(3.0f, 0.1f, len)); foreach (float x in new[] { -1.5f, 1.5f }) k.Box(yellow, V(x, 0.02f, -len / 2), V(0.07f, 0.12f, len)); for (float z = 0.3f; z < len; z += 0.3f) k.Box(dark, V(0, 0.006f, -z), V(2.6f, 0.014f, 0.045f)); for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? yellow : dark, V(-1.25f + i * 0.5f, 0.008f, -len + 0.1f), V(0.5f, 0.014f, 0.2f)); foreach (float x in new[] { -1.5f, 1.5f }) k.Tube(steel, V(x, 0.05f, -len * 0.7f), V(x * 1.1f, 2.4f, -0.5f), 0.03f, 6); Done(k, "Plate", ramp); ramp.localRotation = Quaternion.Euler(-13.4f, 0, 0); yield return null;
        }

        /// 1 is on the ground, 0 is shut.
        public static void FreighterRamp(Transform plane, float open) { var r = plane != null ? plane.Find("Ramp") : null; if (r != null) r.localRotation = Quaternion.Euler(Mathf.Lerp(26, -13.4f, open), 0, 0); }
        public static void FreighterProps(Transform plane, float degrees) { for (int i = 0; i < 4; i++) { var p = plane.Find("Prop " + i); if (p != null) p.Rotate(0, 0, degrees * (1 + i * 0.013f), Space.Self); } }

        /// What stands about her on the apron: cones, a power cart on its cable, a loader with a pallet on it, tie-down chocks, a light tower.
        public static void FreighterApronThings(Transform on)
        {
            var k = new Kit { Chart = true }; var at = FreighterAt; var orange = Pt("#F06A24", 0.35f); var white = Pt("#F1F1EC", 0.3f); var yellow = Pt("#E9B92C", 0.4f); var dark = Pt("#22262B", 0.4f); var steel = Pt("#A9AFB5", 0.75f); var tyre = Pt("#17181A", 0.2f); var purple = Pt("#5E3FA8", 0.5f); var lamp = Shapes.Glow(Shapes.Hex("#FFF1D6")); Vector3 A(float x, float y, float z) => V(at.x + x, 0.05f + y, at.z + z);
            foreach (var (x, z) in new[] { (17.5f, 9f), (17.5f, -9f), (4f, 21.4f), (-3f, 21.4f), (4f, -21.4f), (-3f, -21.4f), (-18f, 2.4f), (-18f, -2.4f), (12.5f, 3.4f), (12.5f, -3.4f) }) { k.Box(dark, A(x, 0.02f, z), V(0.4f, 0.04f, 0.4f)); k.Cyl(orange, A(x, 0.04f, z), 0.15f, 0.62f, 14, true, 0.5f, 0.035f); k.Tube(white, A(x, 0.3f, z), A(x, 0.42f, z), 0.103f, 14, false, 0.081f); }
            // The power cart.
            k.Box(yellow, A(-9, 0.85f, 5.6f), V(2.4f, 1.0f, 1.3f)); k.Box(dark, A(-9, 0.9f, 4.94f), V(1.4f, 0.6f, 0.02f)); for (int i = 0; i < 6; i++) k.Box(steel, A(-9.55f + i * 0.22f, 0.9f, 4.92f), V(0.03f, 0.5f, 0.02f)); foreach (float x in new[] { -9.8f, -8.2f }) foreach (float z in new[] { 5.05f, 6.15f }) k.Tube(tyre, A(x, 0.28f, z - 0.1f), A(x, 0.28f, z + 0.1f), 0.28f, 18); Vector3 last = A(-9.6f, 0.5f, 4.95f); foreach (var q in new[] { A(-10.0f, 0.05f, 4.3f), A(-10.6f, 0.05f, 3.2f), A(-10.2f, 0.05f, 2.2f), A(-10.4f, 1.5f, 1.6f) }) { k.Tube(dark, last, q, 0.035f, 8); last = q; }
            // The loader: a scissor deck with the next pallet.
            var l = A(18.6f, 0, 9.4f); k.Box(purple, l + V(0, 0.55f, 0), V(4.6f, 0.35f, 2.4f)); foreach (float x in new[] { -1.7f, 1.7f }) foreach (float z in new[] { -1.05f, 1.05f }) k.Tube(tyre, l + V(x, 0.38f, z - 0.14f), l + V(x, 0.38f, z + 0.14f), 0.38f, 20); foreach (float z in new[] { -0.85f, 0.85f }) { k.Tube(steel, l + V(-1.6f, 0.75f, z), l + V(1.6f, 1.35f, z), 0.05f, 8); k.Tube(steel, l + V(1.6f, 0.75f, z), l + V(-1.6f, 1.35f, z), 0.05f, 8); } k.Box(steel, l + V(0, 1.4f, 0), V(4.4f, 0.1f, 2.3f)); k.Box(Pt("#15171A", 0.75f), l + V(0.3f, 2.1f, 0), V(2.4f, 1.3f, 1.9f)); k.Box(white, l + V(-2.0f, 1.55f, 0.9f), V(0.7f, 1.6f, 0.6f)); k.Box(Pt("#0F1A24", 0.9f), l + V(-2.36f, 1.85f, 0.9f), V(0.02f, 0.6f, 0.5f));
            // A light tower on wheels, pointing at her ramp.
            var t = A(21, 0, -13); k.Box(yellow, t + V(0, 0.6f, 0), V(1.6f, 0.8f, 1.0f)); foreach (float z in new[] { -0.6f, 0.6f }) k.Tube(tyre, t + V(0, 0.3f, z - 0.09f), t + V(0, 0.3f, z + 0.09f), 0.3f, 18); k.Tube(steel, t + V(0, 1, 0), t + V(0, 7.2f, 0), 0.05f, 10); foreach (float z in new[] { -0.7f, 0, 0.7f }) { k.Box(dark, t + V(-0.1f, 7.2f, z), V(0.24f, 0.44f, 0.6f)); k.Box(lamp, t + V(-0.225f, 7.2f, z), V(0.02f, 0.36f, 0.52f)); }
            // A painted way across the taxi lane, from the gate in the fence to her corner.
            for (float z = 1064; z < 1100; z += 3) k.Box(white, V(FreighterGateX, 0.115f, z), V(2.2f, 0.008f, 0.6f)); foreach (float e in new[] { -1.3f, 1.3f }) k.Box(yellow, V(FreighterGateX + e, 0.113f, 1081.5f), V(0.12f, 0.008f, 36)); k.Box(yellow, V(536, 0.062f, 1105), V(20.4f, 0.008f, 0.12f)); k.Build(on, "Apron things", true, true);
            var glow = new GameObject("Light tower").AddComponent<Light>(); glow.transform.SetParent(on, false); glow.transform.position = t + V(-0.4f, 7.1f, 0); glow.transform.rotation = Quaternion.LookRotation(A(11, 0, 0) - glow.transform.position); glow.type = LightType.Spot; glow.spotAngle = 95; glow.range = 34; glow.intensity = 9; glow.color = Shapes.Hex("#FFF0D2"); glow.shadows = LightShadows.None;
        }
    }
}
