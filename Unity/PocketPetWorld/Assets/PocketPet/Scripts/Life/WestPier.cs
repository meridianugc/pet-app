using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Santa Monica Pier: the bridge down from Ocean Avenue under its arch, the long deck on its forest of piles,
    /// the coaster and the big wheel over the water, and the stands along the way. Shore metres (West.cs).
    public partial class Town
    {
        const float PierBridgeEnd = West.PierFoot, CoasterOffX = 327, CoasterOffZ = -664;

        IEnumerator WestPierBridgeSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var road = Sf("concrete", "#A9A49A"); var side = Sf("concrete", "#C9C3B6"); var steel = Pt("#2F6C86", 0.5f); var white = Pt("#F6F4EC", 0.4f); var r = West.PierRamp; const float H = 6;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                Vector3 a = r[i], b = r[i + 1], mid = (a + b) / 2; float len = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 4)); bool ground = i == 0;
                k.Quad(road, V(-H, b.y + 0.05f, b.z), V(-H, a.y + 0.05f, a.z), V(H, a.y + 0.05f, a.z), V(H, b.y + 0.05f, b.z), Uv2(-H, b.z), Uv2(-H, a.z), Uv2(H, a.z), Uv2(H, b.z));
                if (!ground) k.Quad(side, V(H, b.y - 0.9f, b.z), V(H, a.y - 0.9f, a.z), V(-H, a.y - 0.9f, a.z), V(-H, b.y - 0.9f, b.z), Uv2(H, b.z), Uv2(H, a.z), Uv2(-H, a.z), Uv2(-H, b.z));
                foreach (int e in new[] { -1, 1 })
                {
                    if (ground) continue; float x = e * H; Vector3 a0 = V(x, a.y - 0.95f, a.z), a1 = V(x, a.y + 0.35f, a.z), b0 = V(x, b.y - 0.95f, b.z), b1 = V(x, b.y + 0.35f, b.z); if (e > 0) k.Face(side, a0, a1, b1, b0, Vector2.one / 2); else k.Face(side, b0, b1, a1, a0, Vector2.one / 2);
                    Vector3 w0 = V(x - e * 0.3f, a.y + 0.35f, a.z), w1 = V(x - e * 0.3f, b.y + 0.35f, b.z); if (e > 0) { k.Face(side, a1, w0, w1, b1, Vector2.one / 2); k.Face(side, V(w0.x, a.y, a.z), V(w1.x, b.y, b.z), w1, w0, Vector2.one / 2); } else { k.Face(side, b1, w1, w0, a1, Vector2.one / 2); k.Face(side, V(w1.x, b.y, b.z), V(w0.x, a.y, a.z), w0, w1, Vector2.one / 2); }
                    foreach (float y in new[] { 0.75f, 1.15f }) k.Tube(steel, V(x - e * 0.15f, a.y + y, a.z), V(x - e * 0.15f, b.y + y, b.z), 0.035f, 6, false);
                    for (int j = 0; j < n; j++) { var p = Vector3.Lerp(a, b, j / (float)n); k.Tube(steel, V(x - e * 0.15f, p.y + 0.3f, p.z), V(x - e * 0.15f, p.y + 1.17f, p.z), 0.04f, 6); }
                }
                yield return null;
            }
            // Bents either side of the highway.
            foreach (float z in new[] { 15.2f, -15.6f, -26 }) { float y = 0; for (int i = 0; i + 1 < r.Length; i++) if (z <= r[i].z && z >= r[i + 1].z) y = Mathf.Lerp(r[i].y, r[i + 1].y, (r[i].z - z) / (r[i].z - r[i + 1].z)); k.Block(side, V(0, y - 1.6f, z), V(H * 2 - 0.6f, 0.75f, 1.1f)); foreach (int e in new[] { -1, 1 }) k.Cyl(side, V(e * 4.2f, -0.2f, z), 0.5f, y - 1.4f, 14); }
            // The arch at the top: a blue sign with a white rim and neon, the way in since the forties.
            {
                float y = West.TownY, z = 53.4f; foreach (int e in new[] { -1, 1 }) { k.Box(steel, V(e * 6.7f, y + 2.8f, z), V(0.45f, 5.6f, 0.45f)); Solids.Add(new Rect(e * 6.7f - 0.3f, z - 0.3f, 0.6f, 0.6f)); }
                const int N = 24; Vector3 A(int i, float r0) { float t = Mathf.Lerp(-1, 1, i / (float)N); return V(t * 6.9f, y + 5.2f + r0 + (1 - t * t) * 1.5f, z); } var blue = Pt("#1F5FA8", 0.5f); var red = Shapes.Glow(Shapes.Hex("#FF6A4D"));
                for (int i = 0; i < N; i++)
                {
                    foreach (int e in new[] { -1, 1 }) { var o = V(0, 0, e * 0.16f); Vector3 a = A(i, 0) + o, b = A(i, 2.1f) + o, c = A(i + 1, 2.1f) + o, d = A(i + 1, 0) + o; if (e < 0) k.Quad(blue, a, b, c, d, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(blue, d, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (float q in new[] { 0.12f, 1.98f }) { k.Tube(white, A(i, q) + o, A(i + 1, q) + o, 0.045f, 6, false); lit.Tube(red, A(i, q + (q < 1 ? 0.14f : -0.14f)) + o * 1.3f, A(i + 1, q + (q < 1 ? 0.14f : -0.14f)) + o * 1.3f, 0.028f, 6, false); } }
                    k.Tube(white, A(i, 2.1f), A(i + 1, 2.1f), 0.17f, 6, false); k.Tube(white, A(i, 0), A(i + 1, 0), 0.17f, 6, false);
                }
                var g = root; Letters(g, V(0, y + 7.6f, z + 0.22f), "SANTA MONICA", Shapes.Hex("#FBF8F0"), 7.4f, 0.72f, 180); Letters(g, V(0, y + 6.75f, z + 0.22f), "SPORT FISHING  *  CAFES", Shapes.Hex("#FBF8F0"), 7, 0.45f, 180); Letters(g, V(0, y + 7.6f, z - 0.22f), "SANTA MONICA", Shapes.Hex("#FBF8F0"), 7.4f, 0.72f, 0); Letters(g, V(0, y + 6.75f, z - 0.22f), "SEE YOU SOON", Shapes.Hex("#FBF8F0"), 5, 0.45f, 0);
            }
            var steps = k.BuildSteps(root, "Pier bridge", true, true); while (steps.MoveNext()) yield return null; LitAfterDark(lit, root, "Arch neon");
        }

        static Vector2 Uv2(float x, float z) => new Vector2(x, z) / 2;

        IEnumerator WestPierSteps()
        {
            var deck = Sf("planks", "#8C7A64", 0.8f); var beam = Sf("timber", "#6E5A45"); var pile = Sf("timber", "#5E4C3B"); var rail = Sf("timber", "#B79A72"); var white = Pt("#F1EDE2", 0.3f); float y = West.PierY; var k = new Kit { Chart = true }; int n = 0;
            foreach (var r in West.PierDecks)
            {
                for (float z = r.yMin; z < r.yMax - 0.01f; z += 20) { float z1 = Mathf.Min(z + 20, r.yMax); k.Quad(deck, V(r.xMin, y + 0.03f, z), V(r.xMin, y + 0.03f, z1), V(r.xMax, y + 0.03f, z1), V(r.xMax, y + 0.03f, z), Uv2(r.xMin, z), Uv2(r.xMin, z1), Uv2(r.xMax, z1), Uv2(r.xMax, z)); }
                k.Box(beam, V(r.center.x, y - 0.26f, r.center.y), V(r.width, 0.5f, r.height), 0, 0.5f, false, true);
                for (float z = r.yMin + 2; z < r.yMax - 1; z += 7.5f)
                {
                    if (Mathf.Abs(z + 47.5f) < 3.2f) continue;      // the bike path goes under here
                    k.Box(beam, V(r.center.x, y - 0.75f, z), V(r.width - 0.4f, 0.45f, 0.4f), 0, 0.5f, false, true); int m = Mathf.Max(2, Mathf.RoundToInt(r.width / 7.4f)); Vector3 last = default;
                    for (int j = 0; j <= m; j++)
                    {
                        float x = Mathf.Lerp(r.xMin + 0.7f, r.xMax - 0.7f, j / (float)m), foot = West.Ground(x, z) - 0.6f; k.Tube(pile, V(x, foot, z), V(x, y - 0.9f, z), 0.21f, 7, false, 0.18f);
                        if (j > 0 && (j + n) % 2 == 0) k.Tube(beam, V(last.x, Mathf.Max(foot, West.SeaY) + 0.9f, z), V(x, y - 1.2f, z), 0.07f, 5, false); last = V(x, 0, z);
                    }
                    if (++n % 5 == 0) yield return null; if (n % 20 == 0) { var s = k.BuildSteps(root, "Pier", true, true); while (s.MoveNext()) yield return null; k = new Kit { Chart = true }; }
                }
            }
            foreach (var (a, b) in West.PierRails())
            {
                float len = (b - a).magnitude; var d = (b - a) / len; int m = Mathf.Max(1, Mathf.RoundToInt(len / 2.4f)); Vector3 P(float s, float h) => V(a.x + d.x * s, y + h, a.y + d.y * s);
                for (int j = 0; j <= m; j++) k.Box(white, P(len * j / m, 0.58f), V(0.13f, 1.16f, 0.13f)); float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                k.Box(rail, P(len / 2, 1.18f), V(0.24f, 0.07f, len + 0.2f), yaw, 0.5f, true, true); foreach (float h in new[] { 0.35f, 0.65f, 0.93f }) k.Box(white, P(len / 2, h), V(0.05f, 0.09f, len), yaw, 0.5f, true, true); yield return null;
            }
            for (float z = -48; z > West.PierTip; z -= 22) foreach (int e in new[] { -1, 1 }) GlobeLamp(k, V(e * 10.3f, y + 0.03f, z), 4.2f);
            var steps = k.BuildSteps(root, "Pier", true, true); while (steps.MoveNext()) yield return null;
        }

        IEnumerator WestCoasterSteps() { int s = Solids.Count; var steps = CoasterSteps(root, true); while (steps.MoveNext()) yield return null; while (Solids.Count > s) Solids.RemoveAt(Solids.Count - 1); Solids.Add(new Rect(CoasterStop.x - 1.4f, CoasterStop.z - 8, 4.2f, 12)); yield return null;var ride = new WestRide { Name = "Pacific Plunge", Rail = CoasterTrack.Rail, Gap = 2.5f, Gate = V(CoasterStop.x + 3.9f, 0, CoasterStop.z), Exit = V(CoasterStop.x + 6.4f, 0, CoasterStop.z + 3) }; var cars = RideTrain(ride, RideCar.Steel, 3, "#E2463F", "#C9CCD2"); while (cars.MoveNext()) yield return null; var k = new Kit { Chart = true }; var lit = new Kit(); RideGate(k, lit, ride.Gate, 90, "PACIFIC PLUNGE", "#E2463F"); k.Build(root, "Ride gate", true, true); yield return null; lit.Build(root, "Bulbs", false, true); OpenRide(ride); }

        /// The Pacific Wheel: nine storeys of white steel, twenty bright gondolas, lights that chase round it at night.
        IEnumerator WestWheelSteps()
        {
            const float R = 13, HubY = 15.2f; var white = Pt("#F6F4EE", 0.45f); var steel = Pt("#DDE1E4", 0.55f); var hub = V(West.WheelX, HubY, West.WheelZ); var k = new Kit { Chart = true };
            foreach (int e in new[] { -1, 1 }) { foreach (int g in new[] { -1, 1 }) { k.Tube(white, V(hub.x + e * 3.1f, 0, hub.z + g * 7.2f), hub + V(e * 1.9f, 0, 0), 0.32f, 10, false, 0.22f); k.Tube(white, V(hub.x + e * 2.7f, HubY * 0.36f, hub.z + g * 4.6f), V(hub.x + e * 2.7f, HubY * 0.36f, hub.z), 0.12f, 8, false); } k.Box(Sf("concrete", "#B9B3A6"), V(hub.x + e * 3.1f, 0.25f, hub.z), V(1.6f, 0.5f, 16)); }
            k.Tube(steel, hub - V(2.4f, 0, 0), hub + V(2.4f, 0, 0), 0.55f, 16); if (Pace.Long) yield return null; k.Box(Sf("boards", "#2F7F86"), V(hub.x - 6.4f, 1.3f, hub.z + 5), V(2.4f, 2.6f, 2.4f)); k.Hip(Sf("corrugated", "#D8433B"), V(hub.x - 6.4f, 2.6f, hub.z + 5), 2.6f, 2.6f, 0.9f, 0, 0.3f); Solids.Add(new Rect(hub.x - 4, hub.z - 8, 8, 16)); Solids.Add(new Rect(hub.x - 7.7f, hub.z + 3.7f, 2.6f, 2.6f));
            var legs = k.BuildSteps(root, "Wheel legs", true, true); while (legs.MoveNext()) yield return null;
            var turn = new GameObject("Pacific Wheel").transform; if (Pace.Long) yield return null; turn.SetParent(root, false); turn.localPosition = hub; const int N = 20; k = new Kit { Chart = true }; var lit = new Kit(); Vector3 P(float i, float r, float x) { float a = i * Mathf.PI * 2 / N; return V(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            string[] lights = { "#FF5B6E", "#FFD166", "#4BE3C1", "#5AA9FF" };
            for (int i = 0; i < N; i++)
            {
                foreach (int e in new[] { -1, 1 })
                {
                    if (Pace.Long) yield return null; float x = e * 1.25f; for (int j = 0; j < 3; j++) { k.Tube(white, P(i + j / 3f, R, x), P(i + (j + 1) / 3f, R, x), 0.11f, 7, false); if (Pace.Long) yield return null; k.Tube(white, P(i + j / 3f, R * 0.8f, x), P(i + (j + 1) / 3f, R * 0.8f, x), 0.07f, 6, false); }
                    k.Tube(steel, V(x * 1.4f, 0, 0), P(i, R, x), 0.05f, 6, false); k.Tube(white, P(i, R, x), P(i + 0.5f, R * 0.8f, x), 0.04f, 5, false); k.Tube(white, P(i + 0.5f, R * 0.8f, x), P(i + 1, R, x), 0.04f, 5, false);
                    for (int j = 1; j < 9; j++) lit.Dome(Shapes.Glow(Shapes.Hex(lights[(i + j) % 4])), P(i, R * j / 8.6f, x * 1.12f), 0.09f, 0.09f, 6, 2); if (Pace.Long) yield return null; for (int j = 0; j < 4; j++) lit.Dome(Shapes.Glow(Shapes.Hex(lights[i % 4])), P(i + j / 4f, R + 0.12f, x), 0.1f, 0.1f, 6, 2);
                }
                k.Tube(steel, P(i, R, -1.3f), P(i, R, 1.3f), 0.07f, 7);
            }
            k.Build(turn, "Rim", true, true); LitAfterDark(lit, turn, "Wheel lights"); yield return null;
            string[] paint = { "#E2463F", "#F2B91D", "#2FA3A8", "#3A6FC4", "#E27299" }; if (Pace.Long) yield return null; var cars = new List<Transform>();
            for (int i = 0; i < N; i++)
            {
                var c = new GameObject("Gondola").transform; c.SetParent(turn, false); c.localPosition = P(i, R, 0); var g = new Kit { Chart = true }; var m = Pt(paint[i % 5], 0.5f); g.Cyl(m, V(0, -2.05f, 0), 0.72f, 0.75f, 14, false, 0.5f, 0.95f); g.Disc(Pt("#4A4E54"), V(0, -2.0f, 0), 0.75f, 14); g.Cyl(white, V(0, -1.32f, 0), 0.97f, 0.06f, 14, true, 0.5f, 0.97f); if (Pace.Long) yield return null;
                for (int j = 0; j < 4; j++) { float a = j * Mathf.PI / 2 + 0.785f; g.Tube(white, V(Mathf.Cos(a) * 0.9f, -1.3f, Mathf.Sin(a) * 0.9f), V(Mathf.Cos(a) * 0.8f, -0.28f, Mathf.Sin(a) * 0.8f), 0.03f, 6, false); } g.Cyl(m, V(0, -0.3f, 0), 1.1f, 0.42f, 14, false, 0.5f, 0.12f); g.Cyl(white, V(0, -1.75f, 0), 0.5f, 0.2f, 12); g.Build(c, "Gondola", true, true); cars.Add(c); if (i % 4 == 3) yield return null;
            }
            parcel.Ticks.Add(t => { turn.localRotation = Quaternion.Euler(t * 5 % 360, 0, 0); foreach (var c in cars) c.rotation = root == null ? c.rotation : Quaternion.Euler(0, West.Yaw, 0); });
        }

        IEnumerator WestStandSteps()
        {
            var k = new Kit { Chart = true }; int count = PierBooths.Length;
            for (int i = 0; i < 14; i++)
            {
                bool west = i % 2 == 0; float z = -58 - i * 17.5f, x = west ? -8.9f : 8.9f, yaw = west ? 90 : 270; if (z < -300 || z > -98 || !west && z < -160 && z > -240 && i % 4 == 1) continue; var p = new Pen(k, x, z, yaw); int kind = i % count; if (kind == 2) kind = 5 % count; PierBooth(p, kind); var (name, hex, _) = PierBooths[kind];
                Sign(p.P(0, 3.42f, 0.98f), yaw, name, hex, 2.9f, 0.56f, root); Solids.Add(new Rect(x - 1.1f, z - 1.7f, 2.2f, 3.4f)); yield return null; if (i % 3 == 2) { var part = k.BuildSteps(root, "Pier stands", true, true); while (part.MoveNext()) yield return null; k = new Kit { Chart = true }; }
            }
            var pen = PenAt(k, Vector3.zero); for (float z = -52; z > -300; z -= 17.5f) foreach (int e in new[] { -1, 1 }) Bench(pen, e * 5.6f, z, e > 0 ? 270 : 90); yield return null;
            for (int i = 0; i < 26; i++) Gull(k, V(-10.8f + i * 7 % 22, i % 3 == 0 ? 0.03f : 1.2f, -300 + i * 9.3f), i * 67); yield return null;
            var steps = k.BuildSteps(root, "Pier stands", true, true); while (steps.MoveNext()) yield return null;
        }

        /// Life on the pier: the cafe at the end, its tables under umbrellas, the swing ride, lights across the deck,
        /// planters, spyglasses, and fishing rods leaning on the rail.
        IEnumerator WestPierLifeSteps()
        {
            var k = new Kit { Chart = true }; var wall = Sf("siding", "#E9E4D6"); var teal = Pt("#2F7F86", 0.45f); var white = Pt("#F6F4EE", 0.4f); var dark = Pt("#2B2E33", 0.45f); var wood = Sf("timber", "#A5835A");
            // The cafe: windows all the way round, a serving counter toward the land, an awning over it.
            const float X0 = -38, X1 = -15, Z0 = -305, Z1 = -293; float mx = (X0 + X1) / 2, mz = (Z0 + Z1) / 2; k.Block(Sf("concrete", "#A9A49A"), V(mx, 0, mz), V(X1 - X0 + 0.3f, 0.35f, Z1 - Z0 + 0.3f)); k.Block(wall, V(mx, 0.35f, mz), V(X1 - X0, 3.9f, Z1 - Z0)); k.Hip(Sf("shingle", "#5E6A6C"), V(mx, 4.25f, mz), X1 - X0 + 1.6f, Z1 - Z0 + 1.6f, 3.2f, 0, 0.5f);
            Solids.Add(Rect.MinMaxRect(X0, Z0, X1, Z1)); foreach (float x in new[] { X0, X1 }) foreach (float z in new[] { Z0, Z1 }) k.Block(white, V(x, 0.3f, z), V(0.3f, 3.95f, 0.3f)); k.Block(white, V(mx, 4.05f, mz), V(X1 - X0 + 0.5f, 0.24f, Z1 - Z0 + 0.5f));
            void Window(Vector3 c, float yaw, float w)
            {
                var p = new Pen(k, c.x, c.z, yaw); p.Box(FarPane, 0, 2.1f, 0.03f, w, 1.7f, 0.05f); p.Box(white, 0, 3.02f, 0.06f, w + 0.36f, 0.18f, 0.14f, true); p.Box(white, 0, 1.18f, 0.08f, w + 0.36f, 0.12f, 0.2f, true); foreach (int e in new[] { -1, 1 }) p.Box(white, e * (w / 2 + 0.08f), 2.1f, 0.06f, 0.16f, 1.9f, 0.12f); p.Box(white, 0, 2.1f, 0.07f, 0.07f, 1.7f, 0.07f); p.Box(white, 0, 2.45f, 0.07f, w, 0.07f, 0.07f, true);
                foreach (int e in new[] { -1, 1 }) p.Box(teal, e * (w / 2 + 0.42f), 2.1f, 0.05f, 0.44f, 1.9f, 0.07f); p.Box(wood, 0, 0.92f, 0.2f, w, 0.26f, 0.32f, true); for (int i = 0; i < 6; i++) p.Ball(Pt(i % 3 == 0 ? "#E0577A" : i % 3 == 1 ? "#F2C23E" : "#5E8B45", 0.2f), -w / 2 + 0.2f + i * (w - 0.4f) / 5, 1.02f, 0.2f, 0.13f, 7);
            }
            for (int i = 0; i < 4; i++) { Window(V(X0 + 2.9f + i * 5.75f, 0, Z0), 180, 2.3f); } foreach (float z in new[] { Z0 + 3, Z1 - 3 }) { Window(V(X0, 0, z), 270, 2.3f); Window(V(X1, 0, z), 90, 2.3f); } Window(V(X0 + 2.6f, 0, Z1), 0, 2.3f); Window(V(X1 - 2.6f, 0, Z1), 0, 2.3f); yield return null;
            {
                var p = new Pen(k, mx, Z1); p.Box(Pt("#2A2521", 0.2f), 0, 2.05f, 0.02f, 11, 1.9f, 0.05f); p.Box(wood, 0, 1.05f, 0.28f, 11.4f, 0.1f, 0.62f, true); p.Box(white, 0, 3.1f, 0.05f, 11.4f, 0.18f, 0.16f, true); for (int i = 0; i < 5; i++) p.Box(white, -5.5f + i * 2.75f, 2.05f, 0.06f, 0.12f, 1.95f, 0.12f);
                for (int i = 0; i < 24; i++) { float x = -5.75f + i * 0.5f; var m = i % 2 == 0 ? teal : white; k.Quad(m, p.P(x, 3.35f, 0.08f), p.P(x + 0.5f, 3.35f, 0.08f), p.P(x + 0.5f, 2.75f, 1.75f), p.P(x, 2.75f, 1.75f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, p.P(x, 2.75f, 1.75f), p.P(x + 0.5f, 2.75f, 1.75f), p.P(x + 0.5f, 3.35f, 0.08f), p.P(x, 3.35f, 0.08f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); p.Box(m, x + 0.25f, 2.62f, 1.75f, 0.5f, 0.28f, 0.03f, true); }
                string[] cup = { "#D8433B", "#F2B91D", "#FBF8F0", "#2FA3A8" }; for (int i = 0; i < 18; i++) p.Cyl(Pt(cup[i % 4], 0.4f), -5.2f + i * 0.6f, 1.1f, 0.2f + i % 3 * 0.1f, 0.045f + i % 2 * 0.02f, 0.13f + i % 3 * 0.05f, 9); for (int i = 0; i < 7; i++) { float x = -4.8f + i * 1.6f; p.Cyl(Pt("#C9CDD0", 0.7f), x, 0, 1.1f, 0.03f, 0.74f, 8); p.Cyl(Pt("#C9CDD0", 0.7f), x, 0, 1.1f, 0.2f, 0.03f, 12); p.Cyl(Pt("#D8433B", 0.45f), x, 0.74f, 1.1f, 0.19f, 0.07f, 14); }
                Sign(p.P(0, 3.75f, 0.2f), 0, "END OF THE PIER CAFE", "#1F5FA8", 9, 0.7f, root);
            }
            yield return null; string[] cloth = { "#D8433B", "#F2B91D", "#2FA3A8", "#FBF3E2" };
            for (int i = 0; i < 10; i++) { float x = -37 + i % 5 * 5.4f, z = -286.5f + i / 5 * 5.6f; BayTable(k, V(x, 0.04f, z), i * 37, i % 3 == 2 ? null : cloth[i % 4]); Solids.Add(new Rect(x - 0.5f, z - 0.5f, 1, 1)); if (i % 3 == 2) yield return null; }
            for (int i = 0; i < 6; i++) { var p = PenAt(k, V(-39.4f + i * 4.6f, 0.03f, -277.4f)); k.Block(wood, p.P(0, 0, 0), V(2.4f, 0.62f, 0.62f)); for (int j = 0; j < 4; j++) Shrub(PenAt(k, p.P(0, 0.45f, 0)), -0.85f + j * 0.57f, 0, 0.34f, j % 2 == 0 ? "6F8F4A" : "5B8B45", j % 2 == 0 ? "#E07FA0" : "#F0B03C", i * 5 + j); Solids.Add(new Rect(p.At.x - 1.2f, p.At.z - 0.3f, 2.4f, 0.6f)); }
            // Lights strung across the deck from lamp to lamp, all the way out.
            for (int i = 0; i < 11; i++) { float z = -48 - i * 22; var hung = new Kit(); LampString(hung, V(-10.3f, 4.3f, z), V(10.3f, 4.3f, z - 22), 0.7f, i); LampString(hung, V(10.3f, 4.3f, z), V(-10.3f, 4.3f, z - 22), 0.7f, i + 20); hung.Build(root, "Lights"); yield return null; }
            { var part = k.BuildSteps(root, "Pier cafe", true, true); while (part.MoveNext()) yield return null; k = new Kit { Chart = true }; }
            for (int i = 0; i < 9; i++) { float z = -70 - i * 24; Picnic(PenAt(k, V(0, 0.03f, z)), 0, 0, i * 9 - 30, i); Solids.Add(new Rect(-0.9f, z - 0.9f, 1.8f, 1.8f)); if (i % 3 == 2) yield return null; }
            // Spyglasses and fishing rods along the rail, a bucket by each.
            for (int i = 0; i < 6; i++) { float x = -36 + i * 14.4f; var p = PenAt(k, V(x, 0.03f, -310.8f), 180); p.Cyl(teal, 0, 0, 0, 0.16f, 1.15f, 12, 0.09f); k.Box(teal, p.P(0, 1.38f, 0), V(0.3f, 0.34f, 0.56f)); foreach (int e in new[] { -1, 1 }) p.Tube(dark, V(e * 0.08f, 1.42f, 0.2f), V(e * 0.08f, 1.46f, 0.44f), 0.06f, 8); }
            for (int i = 0; i < 16; i++) { int e = i % 2 == 0 ? -1 : 1; float x = i < 8 ? e * 41.4f : -33 + (i - 8) * 9.7f, z = i < 8 ? -272 - i * 4.6f : -311.4f; Vector3 out_ = i < 8 ? V(e, 0, 0) : V(0, 0, -1), at = V(x, 0.03f, z); var tip = at + out_ * 2.2f + V(0, 2.9f, 0); k.Tube(dark, at - out_ * 0.3f, tip, 0.022f, 5, false, 0.006f); k.Tube(Pt("#DDE6EA", 0.6f), tip, tip + out_ * 1.2f + V(0, -9.4f, 0), 0.004f, 3, false); k.Cyl(Pt(i % 3 == 0 ? "#D8433B" : "#E8E4DA", 0.4f), at - out_ * 0.75f + V(0.3f, 0, 0.3f), 0.15f, 0.3f, 12, true, 0.5f, 0.18f); }
            yield return null;
            // The swing ride at the other corner of the head: a painted crown, and sixteen seats that fly out over the water.
            var hub = V(27, 0, -287); Solids.Add(new Rect(hub.x - 1.8f, hub.z - 1.8f, 3.6f, 3.6f)); string[] paint = { "#E2463F", "#F2B91D", "#2FA3A8", "#FBF3E2" }; k.Cyl(Sf("boards", "#B98B5A"), hub, 7.2f, 0.12f, 40); k.Cyl(Pt("#E2463F", 0.45f), hub + V(0, 0.1f, 0), 1.7f, 1.1f, 24, true, 0.5f, 1.45f); k.Cyl(white, hub + V(0, 1.2f, 0), 0.75f, 7.2f, 20);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Tube(Pt(paint[i % 4], 0.5f), hub + V(Mathf.Cos(a) * 0.8f, 1.3f, Mathf.Sin(a) * 0.8f), hub + V(Mathf.Cos(a + 1.6f) * 0.78f, 8.2f, Mathf.Sin(a + 1.6f) * 0.78f), 0.08f, 6, false); }
            for (int i = 0; i < 30; i++) { float a = i * Mathf.PI / 15; if (i % 15 == 4) continue; k.Tube(white, hub + V(Mathf.Cos(a) * 10.2f, 0, Mathf.Sin(a) * 10.2f), hub + V(Mathf.Cos(a) * 10.2f, 1.05f, Mathf.Sin(a) * 10.2f), 0.04f, 7); float b = a + Mathf.PI / 15; if (i % 15 != 3) k.Tube(teal, hub + V(Mathf.Cos(a) * 10.2f, 1.05f, Mathf.Sin(a) * 10.2f), hub + V(Mathf.Cos(b) * 10.2f, 1.05f, Mathf.Sin(b) * 10.2f), 0.035f, 7, false); }
            var steps = k.BuildSteps(root, "Pier life", true, true); while (steps.MoveNext()) yield return null;
            var turn = new GameObject("Swing ride").transform; turn.SetParent(root, false); turn.localPosition = hub + V(0, 8.4f, 0); var c = new Kit { Chart = true }; var lit = new Kit(); const int N = 16;
            for (int i = 0; i < N * 2; i++) { float a = i * Mathf.PI / N, b = a + Mathf.PI / N; var m = Pt(paint[i % 4], 0.5f); Vector3 P(float t, float r, float y) => V(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); c.Quad(m, P(a, 0.3f, 2.3f), P(b, 0.3f, 2.3f), P(b, 5.4f, 0.7f), P(a, 5.4f, 0.7f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); c.Quad(white, P(a, 5.4f, 0), P(b, 5.4f, 0), P(b, 0.6f, 0.2f), P(a, 0.6f, 0.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); c.Quad(m, P(a, 5.4f, 0.75f), P(b, 5.4f, 0.75f), P(b, 5.4f, -0.1f), P(a, 5.4f, -0.1f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); lit.Dome(Shapes.Glow(Shapes.Hex(paint[i % 4])), P(a, 5.46f, 0.3f), 0.1f, 0.1f, 6, 2); }
            c.Dome(Pt("#F2B91D", 0.6f), V(0, 2.2f, 0), 0.45f, 0.8f, 12, 4); c.Build(turn, "Crown", true, true); LitAfterDark(lit, turn, "Crown lights"); yield return null;
            var seats = new List<Transform>();
            for (int i = 0; i < N; i++) { float a = i * 360f / N; var arm = new GameObject("Seat").transform; arm.SetParent(turn, false); arm.localPosition = Quaternion.Euler(0, a, 0) * V(5, 0, 0); arm.localRotation = Quaternion.Euler(0, a, 0); var g = new Kit { Chart = true }; var m = Pt(paint[i % 3], 0.5f); foreach (int e in new[] { -1, 1 }) g.Tube(dark, V(0, 0, e * 0.1f), V(0, -5.4f, e * 0.27f), 0.014f, 4, false); g.Box(m, V(0, -6.05f, 0), V(0.46f, 0.07f, 0.54f), 0, 0.5f, true, true); g.Box(m, V(0, -5.75f, 0.0f) + V(0, 0, 0.27f), V(0.46f, 0.6f, 0.05f), 0, 0.5f, true, true); g.Box(white, V(0.22f, -5.72f, 0), V(0.04f, 0.05f, 0.54f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) g.Tube(dark, V(0, -5.4f, e * 0.27f), V(0, -6.02f, e * 0.27f), 0.018f, 5, false); g.Build(arm, "Seat", true, true); seats.Add(arm); if (i % 5 == 4) yield return null; }
            // Forty seconds of ride, then a rest: it winds up, flies, and settles again.
            parcel.Ticks.Add(t => { float u = t % 60, fast = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / 12)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 42) / 10))); turn.Rotate(0, fast * 62 * Time.deltaTime, 0, Space.Self); for (int i = 0; i < seats.Count; i++) { var e = seats[i].localEulerAngles; seats[i].localRotation = Quaternion.Euler(0, e.y, fast * 33); } });
        }

        IEnumerator WestFootbridgeSteps()
        {
            var k = new Kit { Chart = true }; var slab = Sf("concrete", "#CFC8BA"); var steel = Pt("#3F6E62", 0.5f); var r = West.FootBridge; const float H = West.BridgeHalf;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                Vector3 a = r[i], b = r[i + 1], d = b - a; float len = d.magnitude; var rot = Quaternion.LookRotation(d); k.Box(slab, (a + b) / 2 - V(0, 0.17f, 0), V(H * 2, 0.4f, len + 0.1f), rot, Vector2.one / 2, true, true); bool stairs = d.y / len < -0.2f; int n = Mathf.RoundToInt(len / (stairs ? 0.55f : 2.2f));
                if (stairs) for (int j = 0; j < n; j++) { var p = Vector3.Lerp(a, b, (j + 0.5f) / n); k.Box(slab, V(-300, p.y + 0.02f, p.z), V(H * 2 - 0.2f, 0.14f, 0.36f)); }
                foreach (int e in new[] { -1, 1 }) { foreach (float y in new[] { 0.5f, 0.8f, 1.1f }) k.Tube(steel, a + V(e * (H - 0.1f), y, 0), b + V(e * (H - 0.1f), y, 0), 0.03f, 6, false); int m = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f)); for (int j = 0; j <= m; j++) { var p = Vector3.Lerp(a, b, j / (float)m); k.Tube(steel, p + V(e * (H - 0.1f), 0, 0), p + V(e * (H - 0.1f), 1.12f, 0), 0.035f, 6); } }
            }
            foreach (float z in new[] { 14.2f, -15.2f }) k.Cyl(slab, V(-300, -0.2f, z), 0.55f, 7.6f, 14); var steps = k.BuildSteps(root, "Footbridge", true, true); while (steps.MoveNext()) yield return null;
        }
    }
}
