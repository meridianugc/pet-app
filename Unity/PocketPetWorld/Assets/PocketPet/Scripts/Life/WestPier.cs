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
            var deck = Sf("planks", "#A98A62"); var beam = Sf("timber", "#6E5A45"); var pile = Sf("timber", "#5E4C3B"); var rail = Sf("timber", "#B79A72"); var white = Pt("#F1EDE2", 0.3f); float y = West.PierY; var k = new Kit { Chart = true }; int n = 0;
            foreach (var r in West.PierDecks)
            {
                for (float z = r.yMin; z < r.yMax - 0.01f; z += 20) { float z1 = Mathf.Min(z + 20, r.yMax); k.Quad(deck, V(r.xMin, y + 0.03f, z), V(r.xMin, y + 0.03f, z1), V(r.xMax, y + 0.03f, z1), V(r.xMax, y + 0.03f, z), Uv2(r.xMin, z), Uv2(r.xMin, z1), Uv2(r.xMax, z1), Uv2(r.xMax, z)); }
                k.Box(beam, V(r.center.x, y - 0.26f, r.center.y), V(r.width, 0.5f, r.height), 0, 0.5f, false, true);
                for (float z = r.yMin + 2; z < r.yMax - 1; z += 7.5f)
                {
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

        IEnumerator WestCoasterSteps() { int s = Solids.Count; Coaster(root); while (Solids.Count > s) Solids.RemoveAt(Solids.Count - 1); Solids.Add(new Rect(CoasterStop.x - 1.4f, CoasterStop.z - 8, 4.2f, 12)); yield return null; }

        /// The Pacific Wheel: nine storeys of white steel, twenty bright gondolas, lights that chase round it at night.
        IEnumerator WestWheelSteps()
        {
            const float R = 13, HubY = 15.2f; var white = Pt("#F6F4EE", 0.45f); var steel = Pt("#DDE1E4", 0.55f); var hub = V(West.WheelX, HubY, West.WheelZ); var k = new Kit { Chart = true };
            foreach (int e in new[] { -1, 1 }) { foreach (int g in new[] { -1, 1 }) { k.Tube(white, V(hub.x + e * 3.1f, 0, hub.z + g * 7.2f), hub + V(e * 1.9f, 0, 0), 0.32f, 10, false, 0.22f); k.Tube(white, V(hub.x + e * 2.7f, HubY * 0.36f, hub.z + g * 4.6f), V(hub.x + e * 2.7f, HubY * 0.36f, hub.z), 0.12f, 8, false); } k.Box(Sf("concrete", "#B9B3A6"), V(hub.x + e * 3.1f, 0.25f, hub.z), V(1.6f, 0.5f, 16)); }
            k.Tube(steel, hub - V(2.4f, 0, 0), hub + V(2.4f, 0, 0), 0.55f, 16); k.Box(Sf("boards", "#2F7F86"), V(hub.x - 6.4f, 1.3f, hub.z + 5), V(2.4f, 2.6f, 2.4f)); k.Hip(Sf("corrugated", "#D8433B"), V(hub.x - 6.4f, 2.6f, hub.z + 5), 2.6f, 2.6f, 0.9f, 0, 0.3f); Solids.Add(new Rect(hub.x - 4, hub.z - 8, 8, 16)); Solids.Add(new Rect(hub.x - 7.7f, hub.z + 3.7f, 2.6f, 2.6f));
            var legs = k.BuildSteps(root, "Wheel legs", true, true); while (legs.MoveNext()) yield return null;
            var turn = new GameObject("Pacific Wheel").transform; turn.SetParent(root, false); turn.localPosition = hub; const int N = 20; k = new Kit { Chart = true }; var lit = new Kit(); Vector3 P(float i, float r, float x) { float a = i * Mathf.PI * 2 / N; return V(x, Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            string[] lights = { "#FF5B6E", "#FFD166", "#4BE3C1", "#5AA9FF" };
            for (int i = 0; i < N; i++)
            {
                foreach (int e in new[] { -1, 1 })
                {
                    float x = e * 1.25f; for (int j = 0; j < 3; j++) { k.Tube(white, P(i + j / 3f, R, x), P(i + (j + 1) / 3f, R, x), 0.11f, 7, false); k.Tube(white, P(i + j / 3f, R * 0.8f, x), P(i + (j + 1) / 3f, R * 0.8f, x), 0.07f, 6, false); }
                    k.Tube(steel, V(x * 1.4f, 0, 0), P(i, R, x), 0.05f, 6, false); k.Tube(white, P(i, R, x), P(i + 0.5f, R * 0.8f, x), 0.04f, 5, false); k.Tube(white, P(i + 0.5f, R * 0.8f, x), P(i + 1, R, x), 0.04f, 5, false);
                    for (int j = 1; j < 9; j++) lit.Dome(Shapes.Glow(Shapes.Hex(lights[(i + j) % 4])), P(i, R * j / 8.6f, x * 1.12f), 0.09f, 0.09f, 6, 2); for (int j = 0; j < 4; j++) lit.Dome(Shapes.Glow(Shapes.Hex(lights[i % 4])), P(i + j / 4f, R + 0.12f, x), 0.1f, 0.1f, 6, 2);
                }
                k.Tube(steel, P(i, R, -1.3f), P(i, R, 1.3f), 0.07f, 7);
            }
            k.Build(turn, "Rim", true, true); LitAfterDark(lit, turn, "Wheel lights"); yield return null;
            string[] paint = { "#E2463F", "#F2B91D", "#2FA3A8", "#3A6FC4", "#E27299" }; var cars = new List<Transform>();
            for (int i = 0; i < N; i++)
            {
                var c = new GameObject("Gondola").transform; c.SetParent(turn, false); c.localPosition = P(i, R, 0); var g = new Kit { Chart = true }; var m = Pt(paint[i % 5], 0.5f); g.Cyl(m, V(0, -2.05f, 0), 0.72f, 0.75f, 14, false, 0.5f, 0.95f); g.Disc(Pt("#4A4E54"), V(0, -2.0f, 0), 0.75f, 14); g.Cyl(white, V(0, -1.32f, 0), 0.97f, 0.06f, 14, true, 0.5f, 0.97f);
                for (int j = 0; j < 4; j++) { float a = j * Mathf.PI / 2 + 0.785f; g.Tube(white, V(Mathf.Cos(a) * 0.9f, -1.3f, Mathf.Sin(a) * 0.9f), V(Mathf.Cos(a) * 0.8f, -0.28f, Mathf.Sin(a) * 0.8f), 0.03f, 6, false); } g.Cyl(m, V(0, -0.3f, 0), 1.1f, 0.42f, 14, false, 0.5f, 0.12f); g.Cyl(white, V(0, -1.75f, 0), 0.5f, 0.2f, 12); g.Build(c, "Gondola", true, true); cars.Add(c); if (i % 4 == 3) yield return null;
            }
            parcel.Ticks.Add(t => { turn.localRotation = Quaternion.Euler(t * 5 % 360, 0, 0); foreach (var c in cars) c.rotation = root == null ? c.rotation : Quaternion.Euler(0, West.Yaw, 0); });
        }

        IEnumerator WestStandSteps()
        {
            var k = new Kit { Chart = true }; int count = PierBooths.Length;
            for (int i = 0; i < 14; i++)
            {
                bool west = i % 2 == 0; float z = -58 - i * 17.5f, x = west ? -8.9f : 8.9f, yaw = west ? 90 : 270; if (z < -300 || !west && z < -160 && z > -240 && i % 4 == 1) continue; var p = new Pen(k, x, z, yaw); int kind = i % count; if (kind == 2) kind = 5 % count; PierBooth(p, kind); var (name, hex, _) = PierBooths[kind];
                Sign(p.P(0, 3.42f, 0.98f), yaw, name, hex, 2.9f, 0.56f, root); Solids.Add(new Rect(x - 1.1f, z - 1.7f, 2.2f, 3.4f)); if (i % 3 == 2) yield return null;
            }
            var pen = PenAt(k, Vector3.zero); for (float z = -52; z > -300; z -= 17.5f) foreach (int e in new[] { -1, 1 }) Bench(pen, e * 5.6f, z, e > 0 ? 270 : 90);
            for (int i = 0; i < 26; i++) Gull(k, V(-10.8f + i * 7 % 22, i % 3 == 0 ? 0.03f : 1.2f, -300 + i * 9.3f), i * 67); 
            // The head of the pier: the bait shop and the cafe at the end of Route 66's world.
            var wall = Sf("siding", "#E9E4D6"); var teal = Pt("#2F7F86", 0.45f); k.Block(wall, V(-22, 0, -294), V(22, 4.2f, 13)); k.Hip(Sf("shingle", "#5E6A6C"), V(-22, 4.2f, -294), 23, 14, 3.4f, 0, 0.7f); foreach (float x in new[] { -30, -26, -22, -18, -14f }) { k.Box(FarPane, V(x, 1.9f, -287.45f), V(2.9f, 1.9f, 0.06f)); k.Box(teal, V(x, 2.95f, -287.4f), V(3.2f, 0.16f, 0.14f), 0, 0.5f, true, true); k.Box(teal, V(x, 0.88f, -287.4f), V(3.2f, 0.12f, 0.14f), 0, 0.5f, true, true); } Solids.Add(new Rect(-33, -300.5f, 22, 13)); Sign(V(-22, 3.65f, -287.3f), 180, "END OF THE PIER CAFE", "#1F5FA8", 9, 0.8f, root);
            var steps = k.BuildSteps(root, "Pier stands", true, true); while (steps.MoveNext()) yield return null;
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
