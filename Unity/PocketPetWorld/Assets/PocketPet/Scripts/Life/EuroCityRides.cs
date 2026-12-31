using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Things at a fair, on a tower or in a stream that turn, swing, fall or ride, and only while somebody is near enough to see.
    public class FairRide : MonoBehaviour
    {
        public enum Kind { Spin, Swing, Drop, Surf, Bob, Rail, Roll }
        public Kind What; public float Pace = 1, Reach = 1, Near = 260; public Vector3 Way; public readonly List<Transform> Arms = new List<Transform>(); Vector3 home; float at, tilt; bool set;
        void Update()
        {
            if (!set) { set = true; home = transform.localPosition; at = home.x % 7; } var cam = Camera.main; if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > Near * Near) return; float dt = Time.deltaTime; at += dt;
            switch (What)
            {
                case Kind.Roll: transform.Rotate(Pace * dt, 0, 0, Space.Self); break;
                case Kind.Spin: transform.Rotate(0, Pace * dt, 0, Space.Self); break;
                // Two minutes: get in, faster and faster with the chairs flying out, slower, get out.
                case Kind.Swing: { float t = Mathf.Repeat(at, 60), go = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 18, t)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(44, 56, t))); tilt = Mathf.Lerp(tilt, go, dt * 2); transform.Rotate(0, Pace * tilt * dt, 0, Space.Self); foreach (var a in Arms) { var e = a.localEulerAngles; a.localRotation = Quaternion.Euler(0, e.y, 0) * Quaternion.Euler(-48 * tilt * tilt, 0, 0); } break; }
                // Slowly up, a wait that is too long, and down.
                case Kind.Drop: { float t = Mathf.Repeat(at, 26), y = t < 4 ? 0 : t < 16 ? Mathf.SmoothStep(0, 1, (t - 4) / 12) : t < 19.4f ? 1 : t < 22 ? Mathf.Max(0.12f * Mathf.Clamp01((22 - t) / 0.8f), 1 - Mathf.Pow((t - 19.4f) / 1.7f, 2)) : 0; transform.localPosition = home + Vector3.up * y * Reach; break; }
                case Kind.Surf: { float s = Mathf.Sin(at * Pace) * 0.7f + Mathf.Sin(at * Pace * 2.3f) * 0.3f, v = Mathf.Cos(at * Pace); transform.localPosition = home + new Vector3(s * Reach, Mathf.Sin(at * 3.1f) * 0.06f, Mathf.Sin(at * Pace * 1.7f) * 0.4f); transform.localRotation = Quaternion.Euler(Mathf.Sin(at * 2.3f) * 5, v * 38, -v * 20); break; }
                // Up a slope, a wait, and back down again.
                case Kind.Rail: { float t = Mathf.Repeat(at * Pace, 100), go = t < 8 ? 0 : t < 48 ? Mathf.SmoothStep(0, 1, (t - 8) / 40) : t < 56 ? 1 : t < 96 ? 1 - Mathf.SmoothStep(0, 1, (t - 56) / 40) : 0; transform.localPosition = home + Way * Reach * go; break; }
                case Kind.Bob: transform.localPosition = home + Vector3.up * Mathf.Sin(at * Pace) * Reach; break;
            }
        }
    }

    public abstract partial class EuroCity
    {
        /// A piece that moves: `draw` gets a kit whose zero is the piece's own middle.
        protected FairRide Moving(Vector3 at, FairRide.Kind what, float pace, float reach, System.Action<Kit> draw, float yaw = 0)
        { var go = new GameObject("Ride"); go.transform.SetParent(L.Tile(at), true); go.transform.position = at; go.transform.rotation = Quaternion.Euler(0, yaw, 0); var r = go.AddComponent<FairRide>(); r.What = what; r.Pace = pace; r.Reach = reach; var k = new Kit(); draw(k); k.Build(go.transform, "Ride", true, true); return r; }

        /// What a wheel you can ride (EyePlace in LifeLondon.cs) stands on, with the platform and the gate on its south side.
        protected void WheelStand(float wx, float wz, float hubY, string sign, Material post, Material foot)
        { var k = K(wx, wz); var iron2 = M("#4A4E54", 0.5f); var hub = P(wx, hubY, wz); foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) { for (int g = 0; g < 2; g++) { float w = 11 + g * 4; k.Tube(iron2, P(wx + f * w, 0, wz + e * 7), hub + new Vector3(f * 0.5f, 0, e * 4), 0.4f, 8, true, 0.26f); } for (int i = 1; i < 8; i++) { float t = i / 8f; Vector3 A(float w) => Vector3.Lerp(P(wx + f * w, 0, wz + e * 7), hub + new Vector3(f * 0.5f, 0, e * 4), t); k.Tube(iron2, A(11), A(15), 0.13f, 5, false); } B(k, foot, wx + f * 13 - 3.2f, wx + f * 13 + 3.2f, 0, 0.7f, wz + e * 7 - 1.2f, wz + e * 7 + 1.2f); Solid(wx + f * 13 - 3.2f, wz + e * 7 - 1.2f, wx + f * 13 + 3.2f, wz + e * 7 + 1.2f); } k.Tube(iron2, hub + Vector3.forward * e * 3, hub + Vector3.forward * e * 4.8f, 0.9f, 14); for (int i = 1; i < 4; i++) { float t = i / 4f, w = Mathf.Lerp(11, 0.5f, t); k.Tube(iron2, P(wx - w, hubY * t, wz + e * Mathf.Lerp(7, 4, t)), P(wx + w, hubY * t, wz + e * Mathf.Lerp(7, 4, t)), 0.16f, 5, false); } }
              B(k, wood, wx - 6, wx + 6, 0, 0.1f, wz - 4, wz + 4); foreach (float x in new[] { -6f, 6 }) { Town.EuroRailing(L, iron, P(wx + x, 0, wz - 4), P(wx + x, 0, wz + 4), 1.1f); Solid(wx + x - 0.1f, wz - 4, wx + x + 0.1f, wz + 4); } Town.EuroRailing(L, iron, P(wx - 6, 0, wz + 4), P(wx + 6, 0, wz + 4), 1.1f); Solid(wx - 6, wz + 3.9f, wx + 6, wz + 4.1f); foreach (int e in new[] { -1, 1 }) { k.Cyl(post, P(wx + e * 3.4f, 0, wz - 4.4f), 0.12f, 3.9f, 8); Solid(wx + e * 3.4f - 0.15f, wz - 4.55f, wx + e * 3.4f + 0.15f, wz - 4.25f); } B(k, post, wx - 3.6f, wx + 3.6f, 2.8f, 3.9f, wz - 4.5f, wz - 4.3f); Letters(P(wx, 3.36f, wz - 4.53f), 180, sign, "#F2EFE6", 6.6f, 0.7f); }

        /// The flying chairs: a tall painted drum under a scalloped crown, thirty-two seats on chains.
        protected void ChairSwing(float x, float z, float high, string hexA, string hexB)
        {
            var k = K(x, z); var a = M(hexA, 0.5f); var b = M(hexB, 0.4f); k.Cyl(wood, P(x, 0, z), 9, 0.4f, 28); k.Cyl(a, P(x, 0.4f, z), 2.4f, 1.4f, 16, true, 0.5f, 1.6f); k.Cyl(b, P(x, 1.8f, z), 1.1f, high - 4, 16, false); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4; k.Tube(gold, P(x + Mathf.Cos(g) * 1.15f, 1.8f, z + Mathf.Sin(g) * 1.15f), P(x + Mathf.Cos(g + 1.5f) * 1.15f, high - 2.4f, z + Mathf.Sin(g + 1.5f) * 1.15f), 0.07f, 4, false); } SolidPoly(x, z, 9, 20, 0);
            for (int i = 0; i < 24; i++) { float g = i * Mathf.PI / 12, h = g + Mathf.PI / 12; if (i == 18) continue; foreach (float y in new[] { 0.7f, 1.2f }) k.Tube(b, P(x + Mathf.Cos(g) * 8.8f, y + 0.2f, z + Mathf.Sin(g) * 8.8f), P(x + Mathf.Cos(h) * 8.8f, y + 0.2f, z + Mathf.Sin(h) * 8.8f), 0.04f, 4, false); k.Cyl(a, P(x + Mathf.Cos(g) * 8.8f, 0.4f, z + Mathf.Sin(g) * 8.8f), 0.05f, 1.1f, 5); }
            var ride = Moving(P(x, high - 3, z), FairRide.Kind.Swing, 74, 0, q =>
            {
                Vector3 C(float t, float r, float y) => new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); q.Cyl(a, Vector3.zero, 1.5f, 0.6f, 16); for (int i = 0; i < 24; i++) { float g = i * Mathf.PI / 12, h = g + Mathf.PI / 12; var m = i % 2 == 0 ? a : b; q.Face(m, C(h, 7, 0.9f), C(h, 0.4f, 3.4f), C(g, 0.4f, 3.4f), C(g, 7, 0.9f), Vector2.one); q.Face(b, C(g, 7, 0.88f), C(g, 0.4f, 0.4f), C(h, 0.4f, 0.4f), C(h, 7, 0.88f), Vector2.one); q.Face(i % 2 == 0 ? gold : a, C(h, 7, -0.1f), C(h, 7.2f, 1.2f), C(g, 7.2f, 1.2f), C(g, 7, -0.1f), Vector2.one); q.Face(i % 2 == 0 ? gold : a, C(g, 7, -0.1f), C(g, 7.2f, 1.2f), C(h, 7.2f, 1.2f), C(h, 7, -0.1f), Vector2.one); q.Box(glow, C(g, 7.24f, 1.25f), Vector3.one * 0.2f); } q.Dome(gold, new Vector3(0, 3.3f, 0), 0.5f, 0.9f, 10, 4);
            });
            var chain = M("#C9CED6", 0.8f); for (int i = 0; i < 16; i++) { float g = i * 22.5f; var arm = new GameObject("Chair").transform; arm.SetParent(ride.transform, false); arm.localPosition = Quaternion.Euler(0, g, 0) * new Vector3(0, 0.1f, 6.6f); arm.localRotation = Quaternion.Euler(0, g, 0); var c = new Kit(); float d = high - 5.4f; foreach (int e in new[] { -1, 1 }) c.Tube(chain, new Vector3(e * 0.24f, 0, 0), new Vector3(e * 0.24f, -d, 0), 0.015f, 3, false); c.Box(i % 2 == 0 ? a : b, new Vector3(0, -d, 0), new Vector3(0.5f, 0.06f, 0.44f)); c.Box(i % 2 == 0 ? a : b, new Vector3(0, -d + 0.26f, 0.2f), new Vector3(0.5f, 0.5f, 0.05f)); c.Build(arm, "Chair", false, true); ride.Arms.Add(arm); }
        }

        /// A drop tower with a ring of seats that goes up slowly and comes down at once.
        protected void DropTower(float x, float z, float high, string hexA, string hexB)
        {
            var k = K(x, z); var a = M(hexA, 0.45f); var b = M(hexB, 0.45f); k.Cyl(steel, P(x, 0, z), 7, 0.5f, 24); SolidPoly(x, z, 7, 20, 0); int n = Mathf.RoundToInt(high / 4); for (int i = 0; i < n; i++) { float y0 = 0.5f + i * high / n, y1 = 0.5f + (i + 1) * high / n; for (int c = 0; c < 4; c++) { float g = c * Mathf.PI / 2 + 0.785f, h = g + Mathf.PI / 2; Vector3 V(float t, float y) => P(x + Mathf.Cos(t) * 1.3f, y, z + Mathf.Sin(t) * 1.3f); k.Tube(i % 2 == 0 ? a : b, V(g, y0), V(g, y1), 0.16f, 6, false); k.Tube(b, V(g, y1), V(h, y1), 0.08f, 4, false); k.Tube(b, V(g, y0), V(h, y1), 0.06f, 4, false); if (i % 2 == 0) k.Box(glow, V(g, y1) + (V(g, y1) - P(x, y1, z)) * 0.14f, Vector3.one * 0.24f, 0, 1, true, true); } } k.Cyl(a, P(x, high + 0.5f, z), 2.4f, 1.6f, 16); k.Dome(gold, P(x, high + 2.1f, z), 1.2f, 1.6f, 12, 4);
            Moving(P(x, 1.6f, z), FairRide.Kind.Drop, 1, high - 5, q => { Vector3 C(float t, float r, float y) => new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); q.Ring(a, Vector3.zero, 2.3f, 0.4f, 20); q.Ring(b, Vector3.up * 1.4f, 2.3f, 0.26f, 20); for (int i = 0; i < 16; i++) { float g = i * Mathf.PI / 8; float yaw = 90 - g * Mathf.Rad2Deg; q.Box(i % 2 == 0 ? a : b, C(g, 3, 0.1f), new Vector3(0.7f, 0.14f, 0.7f), yaw, 1, true, true); q.Box(i % 2 == 0 ? a : b, C(g, 2.7f, 0.8f), new Vector3(0.7f, 1.4f, 0.16f), yaw, 1, true, true); q.Tube(gold, C(g, 2.9f, 1.4f), C(g, 3.3f, 0.5f), 0.05f, 5); } });
        }

        /// A stadium round a pitch: rows of seats you look down from, four ways in. `skin` paints one piece of the outside.
        protected void Bowl(float cx, float cz, float rx, float rz, float deep, float high, Material seat, Material wall, System.Action<Kit, Site, float, int> skin, bool pitch = true)
        {
            const int N = 40; Vector2 E(int i, float o) { float a = i * 2 * Mathf.PI / N; return new Vector2(cx + Mathf.Cos(a) * (rx + o), cz + Mathf.Sin(a) * (rz + o)); } Vector3 V(int i, float o, float y) { var e = E(i, o); return P(e.x, y, e.y); }
            for (int i = 0; i < N; i++)
            {
                var m = E(i, deep / 2); var k = K(m.x, m.y); bool gate = i % 10 == 0; const int Steps = 9; for (int s = gate ? 4 : 0; s < Steps; s++) { float o0 = s * deep / Steps, o1 = (s + 1) * deep / Steps, y0 = 1 + s * (high - 1) / Steps, y1 = 1 + (s + 1) * (high - 1) / Steps; k.Face(wall, V(i + 1, o0, y0), V(i + 1, o1, y0 + 0.2f), V(i, o1, y0 + 0.2f), V(i, o0, y0), Vector2.one * 0.5f); k.Face(wall, V(i + 1, o1, y0 + 0.2f), V(i + 1, o1, y1), V(i, o1, y1), V(i, o1, y0 + 0.2f), Vector2.one * 0.5f); Vector3 Q(float f, float o, float y) { var e = Vector2.Lerp(E(i, o), E(i + 1, o), f); return P(e.x, y, e.y); } for (int h = 0; h < 2; h++) { float f0 = h * 0.5f + 0.03f, f1 = h * 0.5f + 0.47f, back = o1 - 0.35f, front = o1 - 0.95f, sy = y0 + 0.2f + 0.45f, ty = Mathf.Min(y1 + 0.35f, sy + 0.7f); k.Face(seat, Q(f1, back, sy), Q(f1, back + 0.1f, ty), Q(f0, back + 0.1f, ty), Q(f0, back, sy), Vector2.one); k.Face(seat, Q(f1, front, sy), Q(f1, back, sy), Q(f0, back, sy), Q(f0, front, sy), Vector2.one); k.Face(seat, Q(f1, front, sy - 0.25f), Q(f1, front, sy), Q(f0, front, sy), Q(f0, front, sy - 0.25f), Vector2.one); k.Face(wall, Q(f0, back + 0.11f, sy - 0.2f), Q(f0, back + 0.11f, ty), Q(f1, back + 0.11f, ty), Q(f1, back + 0.11f, sy - 0.2f), Vector2.one); } }
                if (!gate) { k.Face(wall, V(i + 1, 0, 0), V(i + 1, 0, 1), V(i, 0, 1), V(i, 0, 0), Vector2.one * 0.5f); SolidShape(new[] { E(i, 0), E(i + 1, 0), E(i + 1, deep), E(i, deep) }, 1); } else { float y = 1 + 4 * (high - 1) / Steps; k.Face(shade, V(i, 0, y), V(i, deep, y), V(i + 1, deep, y), V(i + 1, 0, y), -Vector2.one); k.Face(shade, V(i + 1, 0, y), V(i + 1, deep, y), V(i, deep, y), V(i, 0, y), Vector2.one); k.Face(wall, V(i + 1, 4 * deep / Steps, y - 0.4f), V(i + 1, 4 * deep / Steps, y + 0.4f), V(i, 4 * deep / Steps, y + 0.4f), V(i, 4 * deep / Steps, y - 0.4f), Vector2.one); foreach (int j in new[] { i, i + 1 }) { k.Face(wall, V(j, 0, 0), V(j, 0, y), V(j, deep, y), V(j, deep, 0), Vector2.one * 0.3f); k.Face(wall, V(j, deep, 0), V(j, deep, y), V(j, 0, y), V(j, 0, 0), Vector2.one * 0.3f); } }
                { var a = E(i, deep); var b = E(i + 1, deep); skin(k, new Site(L, P(a.x, a.y), Mathf.Atan2(-(b.y - a.y), b.x - a.x) * Mathf.Rad2Deg), (b - a).magnitude, i); }
            }
            var g = K(cx, cz); { var ring = new List<Vector2>(); for (int i = 0; i < N; i++) ring.Add(E(i, 0)); Lid(g, asphalt, ring, 0.02f); } if (!pitch) return; float hx = rx * 0.68f, hz = rz * 0.66f; for (int i = 0; i < 12; i++) g.Ground(M(i % 2 == 0 ? "#4E8A3A" : "#5C9A46", 0.05f), L.R(cx - hx + i * hx / 6, cz - hz, cx - hx + (i + 1) * hx / 6, cz + hz), 0.04f, 0.2f);
            void Line(float x0, float z0, float x1, float z1) => g.Ground(white, L.R(cx + x0, cz + z0, cx + x1, cz + z1), 0.05f, 1); float lx = hx - 3, lz = hz - 2; Line(-lx, -lz, lx, -lz + 0.14f); Line(-lx, lz - 0.14f, lx, lz); Line(-0.07f, -lz, 0.07f, lz); foreach (int e in new[] { -1, 1 }) { Line(Mathf.Min(e * lx, e * (lx - 0.14f)), -lz, Mathf.Max(e * lx, e * (lx - 0.14f)), lz); float bx = lx - 14; Line(Mathf.Min(e * bx, e * (bx - 0.14f)), -15, Mathf.Max(e * bx, e * (bx - 0.14f)), 15); foreach (int f in new[] { -1, 1 }) Line(Mathf.Min(e * lx, e * bx), f * 15 - 0.07f, Mathf.Max(e * lx, e * bx), f * 15 + 0.07f); foreach (int f in new[] { -1, 1 }) { g.Tube(white, P(cx + e * lx, 0, cz + f * 3.66f), P(cx + e * lx, 2.44f, cz + f * 3.66f), 0.06f, 6); g.Tube(steel, P(cx + e * lx, 2.44f, cz + f * 3.66f), P(cx + e * (lx + 2), 0, cz + f * 3.66f), 0.03f, 4); } g.Tube(white, P(cx + e * lx, 2.44f, cz - 3.66f), P(cx + e * lx, 2.44f, cz + 3.66f), 0.06f, 6); } for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = a + Mathf.PI / 14; g.Tube(white, P(cx + Mathf.Cos(a) * 9, 0.05f, cz + Mathf.Sin(a) * 9), P(cx + Mathf.Cos(b) * 9, 0.05f, cz + Mathf.Sin(b) * 9), 0.05f, 3, false); }
        }

        /// A clock face on a tower: u, y the middle, r its radius.
        protected void Clock(Kit k, Site q, float y, float r, Material face)
        {
            k.Tube(gold, q.W(0, y, 0.1f), q.W(0, y, -0.26f), r, 30); k.Tube(face, q.W(0, y, -0.26f), q.W(0, y, -0.32f), r * 0.93f, 30); k.Tube(gold, q.W(0, y, -0.36f), q.W(0, y + r * 0.8f, -0.38f), r * 0.035f + 0.03f, 4); k.Tube(gold, q.W(0, y, -0.36f), q.W(r * 0.48f, y - r * 0.2f, -0.38f), r * 0.045f + 0.04f, 4);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(gold, q.W(Mathf.Sin(a) * r * 0.82f, y + Mathf.Cos(a) * r * 0.82f, -0.37f), new Vector3(r * 0.07f, r * 0.07f, 0.04f) + Vector3.one * 0.05f, q.Yaw, 1, true, true); }
        }

        /// A sitting lion.
        protected void Lion(Kit k, Vector3 at, float yaw, float s, Material m)
        { var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z) * s; k.Tube(m, A(0, 0.35f, -0.5f), A(0, 1.05f, 0.25f), 0.36f * s, 10, true, 0.3f * s); k.Dome(m, A(0, 0, -0.55f), 0.5f * s, 0.75f * s, 10, 4); foreach (int e in new[] { -1, 1 }) { k.Tube(m, A(e * 0.18f, 0, 0.42f), A(e * 0.16f, 1, 0.26f), 0.1f * s, 6); k.Box(m, A(e * 0.18f, 0.06f, 0.5f), new Vector3(0.2f, 0.12f, 0.32f) * s, yaw, 1, true, true); k.Dome(m, A(e * 0.16f, 1.68f, 0.3f), 0.07f * s, 0.12f * s, 5, 2); } k.Tube(m, A(0, 1, 0.12f), A(0, 1.55f, 0.3f), 0.42f * s, 10, true, 0.36f * s); k.Tube(m, A(0, 1.38f, 0.3f), A(0, 1.36f, 0.62f), 0.25f * s, 9, true, 0.15f * s); k.Tube(m, A(0, 0.1f, -0.9f), A(0.35f, 0.5f, -1.15f), 0.06f * s, 5); k.Dome(m, A(0.35f, 0.5f, -1.15f), 0.1f * s, 0.18f * s, 6, 3); }

        /// The blue and white pole with the village's trades on it, and a wreath at the top.
        protected void Maypole(float x, float z, float high)
        {
            var k = K(x, z); var blue = M("#1F6EB4", 0.4f); int n = Mathf.RoundToInt(high * 1.4f); for (int i = 0; i < n; i++) for (int j = 0; j < 8; j++) { float a = (j + i) * Mathf.PI / 4, b = a + Mathf.PI / 4, y0 = i * high / n, y1 = (i + 1) * high / n, r = 0.3f - 0.14f * i / n; Vector3 V(float t, float y) => P(x + Mathf.Cos(t) * r, y, z + Mathf.Sin(t) * r); k.Face(j % 8 < 4 ? blue : white, V(b, y0), V(b, y1), V(a, y1), V(a, y0), Vector2.one); } SolidPoly(x, z, 0.5f, 8, 0); k.Cyl(stone, P(x, 0, z), 0.9f, 0.5f, 12, true, 0.5f, 0.6f);
            string[] c = { "#C8322E", "#E8B93A", "#2F6E3E", "#8E5A34", "#1F6EB4", "#F2EFE6" }; for (int i = 0; i < 6; i++) { float y = high * (0.34f + i * 0.09f), w = 2.2f - i * 0.18f; k.Tube(wood, P(x - w, y, z), P(x + w, y, z), 0.06f, 5); foreach (int e in new[] { -1, 1 }) { k.Box(M(c[(i + (e > 0 ? 3 : 0)) % 6], 0.4f), P(x + e * w * 0.72f, y + 0.6f, z), new Vector3(0.9f, 0.9f, 0.08f), 0, 1, true, true); k.Dome(gold, P(x + e * w * 0.72f, y + 0.45f, z), 0.2f, 0.4f, 8, 3); } } k.Ring(green, P(x, high * 0.92f, z), 1, 0.22f, 18); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Tube(M(c[i], 0.2f), P(x + Mathf.Cos(a), high * 0.92f, z + Mathf.Sin(a)), P(x + Mathf.Cos(a) * 1.1f, high * 0.92f - 1.6f, z + Mathf.Sin(a) * 1.1f), 0.04f, 4); } k.Cyl(green, P(x, high, z), 0.7f, 2, 8, false, 0.5f, 0.02f);
        }
    }
}
