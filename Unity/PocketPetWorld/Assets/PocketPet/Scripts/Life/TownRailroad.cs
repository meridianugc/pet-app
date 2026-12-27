using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Maple & Western: one track along the north side of Cargo Road and the airport, between two tunnels, with a grade
    /// crossing at Cargo Road, signals over the line, a wire line beside it and a maintenance road. Built when you come near it
    /// (LifeRail.cs) and put away when you leave. The train itself is TownTrain.cs.
    public partial class Town
    {
        /// The middle of the track, its two tunnel mouths, the crossing, and how far the top of the rail is off the ground.
        public const float RailZ = 1299, RailE = 1596, RailW = -110, RailCrossX = CargoN, RailTop = 0.1f;
        /// Where the signals hang over the track, and the clearance under them (from the top of the rail).
        public static readonly float[] RailGantries = { 1420, 1180, 760, 520, 280, 40 };
        public const float RailGantryY = 5.6f;
        /// The signal box somebody could get into.
        public static readonly Vector3 RailSignalBox = new Vector3(1182.4f, 0, 1303.1f);
        /// The land you can walk and drive on: the track, and the maintenance road beside it on to the west tunnel.
        static readonly Rect RailStrip = Rect.MinMaxRect(-128, 1288.5f, 1600, 1305.6f);

        /// The gates are down at Cargo Road.
        public static bool CrossingShut;
        /// You're up on the train, and the train decides where you can step (LifeRail.cs).
        public static bool RailAboard; public static System.Func<Vector3, Vector3, bool> RailStep;
        /// What the train is standing on or rolling over right now, from its lowest x to its highest.
        public static readonly List<Vector2> RailOver = new List<Vector2>();

        public static bool OnRailBody(float x, float z, float pad = 0) { if (RailOver.Count == 0 || Mathf.Abs(z - RailZ) > 1.55f + pad) return false; foreach (var r in RailOver) if (x > r.x - pad && x < r.y + pad) return true; return false; }

        /// Before the ground is laid: opens the land, and keeps the beltway's pillars off the track.
        void PlanRail() { beltRoadAreas.Add(RailStrip); PierKeepOut.Add(Rect.MinMaxRect(RailW - 44, RailZ - 5, RailE + 40, RailZ + 5)); }

        /// A four-sided face turned to look along "want", whichever way round the corners came.
        static void Facing(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want, float uv = 0.5f)
        {
            Vector2 T(Vector3 p) => Mathf.Abs(want.y) > 0.6f ? new Vector2(p.x, p.z) * uv : Mathf.Abs(want.x) > Mathf.Abs(want.z) ? new Vector2(p.z, p.y) * uv : new Vector2(p.x, p.y) * uv;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), want) >= 0) k.Quad(m, a, b, c, d, T(a), T(b), T(c), T(d)); else k.Quad(m, d, c, b, a, T(d), T(c), T(b), T(a));
        }

        /// Everything that doesn't move, a stretch at a time.
        public static IEnumerator RailSteps(Transform on, List<Transform> arms, List<GameObject> lamps)
        {
            var ballast = Sf("gravel", "#8E8A84"); var fine = Sf("gravel", "#B5A98F"); var tie = Sf("timber", "#4A3B30"); var steel = Pt("#6F6A66", 0.6f); var shine = Pt("#C9CDD0", 0.9f); var grey = Pt("#9BA1A6", 0.5f); var dark = Pt("#1D2024", 0.4f); var white = Pt("#F1F1EC", 0.4f); var red = Pt("#C9252B", 0.45f); var pole = Sf("timber", "#6B5442"); var wire = Pt("#22242A", 0.3f); var concrete = Look.Concrete(0.4f);
            Transform Bit(string name) { var t = new GameObject(name).transform; t.SetParent(on, false); return t; }

            // ---- One stretch of track, used over and over: ballast, forty ties, two rails with their plates.
            const float Long = 24; var k = new Kit(); for (int s = 0; s < 8; s++)
            {
                float x0 = s * 3, x1 = x0 + 3; const float y = 0.045f; Facing(k, ballast, V(x0, y, -1.75f), V(x0, y, 1.75f), V(x1, y, 1.75f), V(x1, y, -1.75f), Vector3.up);
                foreach (int e in new[] { -1, 1 }) Facing(k, ballast, V(x0, y, e * 1.75f), V(x0, 0.004f, e * 2.5f), V(x1, 0.004f, e * 2.5f), V(x1, y, e * 1.75f), V(0, 1, e * 0.1f));
            }
            for (int i = 0; i < 40; i++) { float x = 0.3f + i * 0.6f, off = (i * 7 % 5 - 2) * 0.012f; k.Box(tie, V(x, 0.035f, off), V(0.23f, 0.05f, 2.55f), (i * 3 % 5 - 2) * 0.35f); foreach (int e in new[] { -1, 1 }) k.Box(steel, V(x, 0.063f, e * 0.755f), V(0.17f, 0.012f, 0.3f)); }
            foreach (int e in new[] { -1, 1 }) { k.Box(steel, V(Long / 2, 0.077f, e * 0.755f), V(Long, 0.028f, 0.07f)); k.Box(shine, V(Long / 2, 0.096f, e * 0.755f), V(Long, 0.012f, 0.068f)); k.Box(steel, V(11.9f, 0.08f, e * 0.755f), V(0.62f, 0.03f, 0.1f)); }
            var piece = k.Build(on, "Track", false, true); piece.transform.localPosition = V(RailW - 24, 0, RailZ); yield return null;
            for (float x = RailW; x < RailE + 24; x += Long) { var t = Instantiate(piece); t.name = "Track"; t.transform.localPosition = V(x, 0, RailZ); } yield return null;

            // ---- The maintenance road: gravel from the end of Cargo Road to the west tunnel, with two worn wheel tracks.
            k = new Kit(); var worn = Sf("gravel", "#9C917B"); for (float x = RailW - 14; x < 757; x += 12) { k.Ground(fine, Rect.MinMaxRect(x, 1291.2f, Mathf.Min(757, x + 12), 1296), 0.012f, 0.4f); foreach (float z in new[] { 1292.8f, 1294.5f }) k.Ground(worn, Rect.MinMaxRect(x, z - 0.26f, Mathf.Min(757, x + 12), z + 0.26f), 0.016f, 0.4f); }
            k.Build(on, "Maintenance road", false, true); yield return null;

            // ---- The wire line: poles, two crossarms, glass insulators, and four wires that sag.
            k = new Kit(); var glass = Pt("#7FC4B4", 0.95f); var spots = new List<float>(); for (float x = RailW + 6; x < RailE; x += 44) spots.Add(x + (Mathf.Abs(x - RailCrossX) < 12 ? 20 : 0));
            for (int i = 0; i < spots.Count; i++)
            {
                float x = spots[i], z = RailZ + 5.9f; k.Cyl(pole, V(x, 0, z), 0.15f, 7.8f, 9, true, 0.5f, 0.105f); foreach (float y in new[] { 7.35f, 6.75f }) { k.Box(pole, V(x + 0.14f, y, z), V(0.09f, 0.11f, 1.9f)); foreach (float o in new[] { -0.82f, -0.36f, 0.36f, 0.82f }) k.Cyl(glass, V(x + 0.14f, y + 0.055f, z + o), 0.045f, 0.11f, 7, true, 0.5f, 0.03f); } k.Box(white, V(x, 1.7f, z - 0.155f), V(0.12f, 0.2f, 0.01f));
                if (i + 1 < spots.Count) foreach (var (y, o) in new[] { (7.5f, -0.82f), (7.5f, 0.82f), (6.9f, -0.36f), (6.9f, 0.36f) }) { Vector3 a = V(x + 0.14f, y, z + o), b = V(spots[i + 1] + 0.14f, y, z + o), last = a; for (int n = 1; n <= 6; n++) { float t = n / 6f; var p = Vector3.Lerp(a, b, t) - Vector3.up * (0.62f * 4 * t * (1 - t)); k.Tube(wire, last, p, 0.011f, 3, false); last = p; } }
                if (i % 9 == 8) { k.Build(on, "Wire line", false, true); k = new Kit(); yield return null; }
            }
            k.Build(on, "Wire line", false, true); yield return null;

            // ---- Signals: a steel bridge over the track, two heads each way, a ladder up one leg, a hut at its foot.
            foreach (float x in RailGantries)
            {
                k = new Kit(); float under = RailTop + RailGantryY; foreach (int e in new[] { -1, 1 })
                {
                    float z = RailZ + e * 3.3f; k.Block(concrete, V(x, 0, z), V(0.9f, 0.22f, 0.9f)); foreach (float ox in new[] { -0.26f, 0.26f }) foreach (float oz in new[] { -0.26f, 0.26f }) k.Tube(grey, V(x + ox, 0.2f, z + oz), V(x + ox, under + 0.62f, z + oz), 0.035f, 6);
                    for (float y = 0.4f; y < under; y += 0.75f) { foreach (float o in new[] { -0.26f, 0.26f }) { k.Tube(grey, V(x - 0.26f, y, z + o), V(x + 0.26f, y + 0.75f, z + o), 0.014f, 4, false); k.Tube(grey, V(x + o, y, z - 0.26f), V(x + o, y + 0.75f, z + 0.26f), 0.014f, 4, false); } }
                }
                foreach (float ox in new[] { -0.26f, 0.26f }) foreach (float y in new[] { under + 0.04f, under + 0.6f }) k.Tube(grey, V(x + ox, y, RailZ - 3.6f), V(x + ox, y, RailZ + 3.6f), 0.035f, 6); for (int i = 0; i < 9; i++) { float z = RailZ - 3.3f + i * 0.74f; foreach (float ox in new[] { -0.26f, 0.26f }) k.Tube(grey, V(x + ox, under + (i % 2 == 0 ? 0.04f : 0.6f), z), V(x + ox, under + (i % 2 == 0 ? 0.6f : 0.04f), z + 0.74f), 0.014f, 4, false); }
                for (int i = 0; i < 16; i++) k.Tube(grey, V(x + 0.32f, 0.5f + i * 0.35f, RailZ + 3.12f), V(x + 0.32f, 0.5f + i * 0.35f, RailZ + 3.48f), 0.011f, 4, false); k.Box(Pt("#E9B92C", 0.4f), V(x, under - 0.02f, RailZ), V(0.6f, 0.05f, 4.6f));
                // The heads: three lamps in a black shield, one for each way.
                foreach (int e in new[] { -1, 1 }) { var at = V(x + e * 0.42f, under + 1.25f, RailZ + e * 0.6f); k.Box(dark, at, V(0.1f, 1.25f, 0.56f), 0, 0.5f, true, true); for (int n = 0; n < 3; n++) { var lens = at + V(e * 0.06f, 0.38f - n * 0.38f, 0); k.Tube(dark, lens, lens + V(e * 0.24f, 0, 0), 0.13f, 12, false); k.Tube(Pt(n == 0 ? "#1F4A33" : n == 1 ? "#5A4517" : "#4A1816", 0.8f), lens - V(e * 0.01f, 0, 0), lens + V(e * 0.012f, 0, 0), 0.115f, 14); } k.Tube(grey, V(x + e * 0.42f, under + 0.6f, at.z), at, 0.04f, 6); }
                k.Box(grey, V(x + 2.4f, 0.85f, RailZ + 4.1f), V(1.5f, 1.7f, 0.85f)); k.Box(dark, V(x + 2.4f, 1.72f, RailZ + 4.1f), V(1.6f, 0.05f, 0.98f)); foreach (float o in new[] { -0.37f, 0.37f }) { k.Box(Pt("#AEB4B8", 0.5f), V(x + 2.4f + o, 0.9f, RailZ + 3.665f), V(0.7f, 1.5f, 0.02f)); k.Box(dark, V(x + 2.4f + o * 0.18f, 0.95f, RailZ + 3.645f), V(0.03f, 0.16f, 0.03f)); }
                k.Box(Pt("#E9B92C", 0.4f), V(x + 2.05f, 1.4f, RailZ + 3.652f), V(0.24f, 0.2f, 0.006f)); k.Build(on, "Signal", true, true); Jet.Letters(on, V(x + 2.75f, 1.42f, RailZ + 3.64f), 180, "M&W " + Mathf.RoundToInt((RailE - x) / 160.9f + 212), "#22262B", 0.55f, 0.16f);
                // One light burning on each head: green until a train is on the line.
                foreach (int e in new[] { -1, 1 }) for (int n = 0; n < 3; n += 2) { var g = new Kit(); g.Tube(Shapes.Glow(Shapes.Hex(n == 0 ? "#4DFFA0" : "#FF3B2E")), V(e * 0.012f, 0, 0), V(e * 0.03f, 0, 0), 0.112f, 14); var o = g.Build(on, n == 0 ? "Signal green" : "Signal red", false, true); o.transform.localPosition = V(x + e * 0.48f, under + 1.63f - n * 0.38f, RailZ + e * 0.6f); lamps.Add(o); o.SetActive(n == 0); } yield return null;
            }

            // ---- The crossing at Cargo Road: planks between the rails, gates, crossbucks, bells, and paint on the road.
            k = new Kit(); var plank = Sf("timber", "#5A4B3E"); foreach (var (z0, z1) in new[] { (-2.3f, -0.84f), (-0.67f, 0.67f), (0.84f, 2.3f) }) { int n = Mathf.RoundToInt((z1 - z0) / 0.24f); for (int i = 0; i < n; i++) k.Box(plank, V(RailCrossX, 0.05f, RailZ + Mathf.Lerp(z0, z1, (i + 0.5f) / n)), V(9.4f, 0.084f, (z1 - z0) / n - 0.012f)); }
            foreach (int e in new[] { -1, 1 })
            {
                // e = -1: coming from the south, in the lane on the right.
                float z = RailZ + e * 3.7f, x = RailCrossX - e * 5.75f, face = e < 0 ? 180 : 0; k.Block(concrete, V(x, 0, z), V(0.8f, 0.16f, 0.8f)); k.Cyl(shine, V(x, 0.1f, z), 0.065f, 4.3f, 12); k.Box(shine, V(x, 1.05f, z - e * 0.02f), V(0.42f, 0.6f, 0.42f)); k.Box(dark, V(x, 1.37f, z), V(0.46f, 0.05f, 0.46f));
                foreach (int s in new[] { -1, 1 }) k.Box(white, V(x, 3.95f, z + e * 0.09f), V(1.25f, 0.23f, 0.03f), Quaternion.Euler(0, 0, s * 45), Vector2.one, true, true);
                k.Tube(dark, V(x - 0.72f, 2.85f, z), V(x + 0.72f, 2.85f, z), 0.028f, 6); foreach (int s in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) { var at = V(x + s * 0.55f, 2.85f, z + w * 0.07f); k.Tube(dark, at, at + V(0, 0, w * 0.02f), 0.3f, 20); k.Tube(dark, at, at + V(0, 0, w * 0.26f), 0.155f, 14, false); k.Tube(Pt("#5A1512", 0.8f), at, at + V(0, 0, w * 0.035f), 0.14f, 14); }
                k.Dome(Pt("#B9A15A", 0.85f), V(x, 4.4f, z), 0.17f, 0.15f, 16, 6); k.Box(white, V(x, 3.38f, z + e * 0.08f), V(0.62f, 0.26f, 0.02f));
                Jet.Letters(on, V(x, 3.95f, z + e * 0.13f), face, "RAILROAD", "#16181C", 0.86f, 0.17f); Jet.Letters(on, V(x, 3.38f, z + e * 0.1f), face, "1 TRACK", "#16181C", 0.5f, 0.15f);
                // The arm, on a pivot of its own: straight up when the line is clear.
                var pivot = Bit("Gate"); pivot.localPosition = V(x + e * 0.3f, 1.12f, z + e * 0.02f); arms.Add(pivot); var a = new Kit(); const float Reach = 5.1f; for (int i = 0; i < 10; i++) a.Box(i % 2 == 0 ? red : white, V(e * (0.3f + (i + 0.5f) * Reach / 10), 0, 0), V(Reach / 10, 0.13f - i * 0.005f, 0.045f)); a.Box(dark, V(e * -0.5f, 0, 0), V(0.85f, 0.2f, 0.12f)); a.Box(grey, V(e * -0.86f, -0.05f, 0), V(0.3f, 0.42f, 0.2f)); foreach (float r in new[] { 0.45f, 0.75f, 0.98f }) a.Tube(red, V(e * Reach * r, 0.07f, 0), V(e * Reach * r, 0.15f, 0), 0.05f, 10); a.Build(pivot, "Arm", true, true);
                foreach (int s in new[] { -1, 1 }) { var g = new Kit(); foreach (int w in new[] { -1, 1 }) { var at = V(s * 0.55f, 0, w * 0.108f); g.Tube(Shapes.Glow(Shapes.Hex("#FF2E20")), at, at + V(0, 0, w * 0.02f), 0.142f, 14); } var o = g.Build(on, s < 0 ? "Crossing left" : "Crossing right", false, true); o.transform.localPosition = V(x, 2.85f, z); o.SetActive(false); lamps.Add(o); }
                // Paint: the stop line, and R X R a little before it.
                float lane = RailCrossX - e * 2.2f; k.Ground(white, Rect.MinMaxRect(lane - 1.95f, RailZ + e * 4.9f - 0.2f, lane + 1.95f, RailZ + e * 4.9f + 0.2f), 0.026f);
            }
            // The relay house, whistle posts either way, and a mile board.
            k.Block(Pt("#C9CCC6", 0.4f), V(RailCrossX + 9.6f, 0, RailZ + 4.7f), V(2.6f, 2.5f, 1.9f)); k.Box(dark, V(RailCrossX + 9.6f, 2.56f, RailZ + 4.7f), V(2.9f, 0.1f, 2.2f)); k.Box(Pt("#8D9296", 0.5f), V(RailCrossX + 9.1f, 1.1f, RailZ + 3.74f), V(0.85f, 2.0f, 0.03f)); k.Box(dark, V(RailCrossX + 9.42f, 1.1f, RailZ + 3.71f), V(0.04f, 0.18f, 0.04f)); for (int i = 0; i < 5; i++) k.Box(dark, V(RailCrossX + 10.3f, 1.9f + i * 0.08f, RailZ + 3.74f), V(0.6f, 0.03f, 0.03f));
            foreach (int e in new[] { -1, 1 }) { float x = RailCrossX + e * 160; k.Box(white, V(x, 0.95f, RailZ + e * 2.9f), V(0.05f, 1.9f, 0.34f)); Jet.Letters(on, V(x + e * 0.03f, 1.5f, RailZ + e * 2.9f), e > 0 ? 90 : 270, "W", "#16181C", 0.3f, 0.34f); }
            k.Build(on, "Crossing", true, true); yield return null;

            // ---- The two tunnels: cut stone, an arch, wings, and a green hill over the top.
            foreach (int e in new[] { -1, 1 })
            {
                k = new Kit(); float mouth = e < 0 ? RailW : RailE; var stone = Sf("ashlar", "#9C968A"); var trim = Sf("ashlar", "#BDB6A6"); var grass = Look.Lawn(0.2f); var black = Pt("#08090A", 0); Vector3 P(float into, float y, float z) => V(mouth + e * into, y, RailZ + z); var front = V(-e, 0, 0);
                const float Half = 2.65f, Spring = 3.7f, Wide = 11, High = 8.4f; float Arch(float z) => Mathf.Abs(z) >= Half ? 0 : Spring + Mathf.Sqrt(Half * Half - z * z) * 0.98f; float Top(float z) => High - Mathf.Max(0, Mathf.Abs(z) - 5) * 1.12f;
                const int N = 44; for (int i = 0; i < N; i++) { float a = Mathf.Lerp(-Wide, Wide, i / (float)N), b = Mathf.Lerp(-Wide, Wide, (i + 1f) / N); bool hole = Mathf.Abs((a + b) / 2) < Half; float a0 = hole ? Mathf.Max(Spring, Arch(a)) : 0, b0 = hole ? Mathf.Max(Spring, Arch(b)) : 0; Facing(k, stone, P(0, a0, a), P(0, Top(a), a), P(0, Top(b), b), P(0, b0, b), front); Facing(k, trim, P(-0.35f, Top(a), a), P(0.5f, Top(a), a), P(0.5f, Top(b), b), P(-0.35f, Top(b), b), Vector3.up); Facing(k, trim, P(-0.35f, Top(a) - 0.42f, a), P(-0.35f, Top(a), a), P(-0.35f, Top(b), b), P(-0.35f, Top(b) - 0.42f, b), front); Facing(k, trim, P(-0.35f, Top(a) - 0.42f, a), P(0, Top(a) - 0.42f, a), P(0, Top(b) - 0.42f, b), P(-0.35f, Top(b) - 0.42f, b), Vector3.down); }
                // The ring of long stones round the arch, the soot above it, and the bore behind.
                for (int i = 0; i < 17; i++) { float t = Mathf.Lerp(0, Mathf.PI, (i + 0.5f) / 17); var at = P(-0.14f, Spring + Mathf.Sin(t) * (Half + 0.3f) * 0.98f, Mathf.Cos(t) * (Half + 0.3f)); k.Box(i == 8 ? concrete : trim, at, V(0.36f, i == 8 ? 0.95f : 0.74f, 0.5f), Quaternion.Euler(90 - t * Mathf.Rad2Deg, 0, 0), Vector2.one * 0.5f, true, true); } foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) k.Box(trim, P(-0.12f, 0.31f + i * 0.62f, s * (Half + 0.32f)), V(0.32f, 0.6f, i % 2 == 0 ? 0.74f : 0.56f), 0, 0.5f, true, true);
                const int M = 14; for (int i = 0; i <= M; i++) { float t0 = Mathf.PI * i / M, t1 = Mathf.PI * (i + 1) / M; if (i == M) break; Vector3 I(float into, float t) => P(into, Spring + Mathf.Sin(t) * Half * 0.98f, Mathf.Cos(t) * Half); for (int n = 0; n < 3; n++) { var m = n == 0 ? stone : black; Facing(k, m, I(n * 11, t0), I(n * 11 + 11, t0), I(n * 11 + 11, t1), I(n * 11, t1), V(0, -Mathf.Sin((t0 + t1) / 2), -Mathf.Cos((t0 + t1) / 2))); } }
                foreach (int s in new[] { -1, 1 }) for (int n = 0; n < 3; n++) Facing(k, n == 0 ? stone : black, P(n * 11, 0, s * Half), P(n * 11, Spring, s * Half), P(n * 11 + 11, Spring, s * Half), P(n * 11 + 11, 0, s * Half), V(0, 0, -s)); Facing(k, black, P(32.5f, 0, -Half), P(32.5f, 7, -Half), P(32.5f, 7, Half), P(32.5f, 0, Half), front);
                // The hill.
                float Hill(float into, float z) { float over = Mathf.Clamp01((into - 20) / 16), side = Mathf.Clamp01((Mathf.Abs(z) - 5) / 11); float h = (High - 0.35f) * (1 - over * over * (3 - 2 * over)); h *= 1 - side * side * (3 - 2 * side); return h + (Mathf.PerlinNoise((mouth + e * into) * 0.17f, z * 0.17f + 9) - 0.5f) * 0.7f * Mathf.Clamp01(h / 3) * Mathf.Clamp01(into / 3); }
                for (int i = 0; i < 14; i++) for (int j = 0; j < 16; j++) { float u0 = i * 36f / 14, u1 = (i + 1) * 36f / 14, z0 = -16 + j * 2, z1 = z0 + 2; Facing(k, grass, P(u0, Hill(u0, z0), z0), P(u0, Hill(u0, z1), z1), P(u1, Hill(u1, z1), z1), P(u1, Hill(u1, z0), z0), Vector3.up, 0.12f); }
                foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 5; j++) { float z0 = s * (Wide + j), z1 = z0 + s; float y0 = Mathf.Max(Hill(0, z0), Top(Wide) * (1 - j / 5f)), y1 = Mathf.Max(Hill(0, z1), Top(Wide) * (1 - (j + 1) / 5f)); Facing(k, stone, P(0, 0, z0), P(0, y0, z0), P(0, y1, z1), P(0, 0, z1), front); }
                k.Build(on, "Tunnel mouth", true, true); Jet.Letters(on, P(-0.02f, 7.35f, 0), e < 0 ? 90 : 270, e < 0 ? "GRANITE  No. 9" : "HARBOR  No. 8", "#3A3630", 3.6f, 0.5f); yield return null;
            }
        }
    }
}
