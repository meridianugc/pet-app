using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Winter as people live it: skiers coming down beside every lift, the lift line behind its ropes, snow guns, trail signs, the ski school
    /// with its moving carpet and a snowcat; and round the mountain homes woodpiles, hot tubs, snowmen, sleds and a car on the drive.
    public partial class Town
    {
        /// The runs people ski: across from the lift (metres, + is to the right of the way up), from its foot to its top.
        void PlanSnowLife()
        {
            const float T = West.TownY; for (int i = 0; i < West.Lifts.Length; i++)
            {
                int n = i; var (_, a, b, _) = West.Lifts[i]; var d = (b - a).normalized; var s = new Vector2(d.y, -d.x); Rect Round(Vector2 p, Vector2 q, float pad) => Rect.MinMaxRect(Mathf.Min(p.x, q.x) - pad, Mathf.Min(p.y, q.y) - pad, Mathf.Max(p.x, q.x) + pad, Mathf.Max(p.y, q.y) + pad);
                var foot = Round(a - d * 2 - s * 34, a + d * 34 + s * 34, 0); Put("Lift line " + i, foot.xMin, foot.yMin, foot.xMax, foot.yMax, 330, T, t => t.LiftLineSteps(n)); float len = (b - a).magnitude; for (float at = 40; at < len - 30; at += 150) { float from = at, to = Mathf.Min(at + 150, len - 20); var box = Round(a + d * from, a + d * to, 40); Put("Beside the lift " + i, box.xMin, box.yMin, box.xMax, box.yMax, 330, T, t => t.RunSideSteps(n, from, to)).Hi = 1e5f; }
                var run = Round(a, b, 62); Put("Skiers " + i, run.xMin, run.yMin, run.xMax, run.yMax, 420, T, t => t.SkierSteps(n)).Hi = 1e5f;
            }
        }
        static float SnowY(float x, float z) => West.East(x, z) - West.TownY;
        /// The frame of a lift: f metres up from its foot, s to the right.
        static (System.Func<float, float, Vector3> at, float yaw, float len) LiftFrame(int n)
        {
            var (_, a, b, _) = West.Lifts[n]; var d = (b - a).normalized; return ((f, s) => { float x = a.x + d.x * f + d.y * s, z = a.y + d.y * f - d.x * s; return V(x, SnowY(x, z), z); }, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, (b - a).magnitude);
        }
        /// Can something stand here without being in the way of a run, a lift, a road or a building?
        static bool SlopeFree(Vector3 p, float r) => !West.OnRun(p.x, p.z, -r) && !West.NearLift(p.x, p.z, 3 + r) && West.RoadAt(p.x, p.z, 2 + r) == null && !West.AtStop(p.x, p.z, r);

        IEnumerator LiftLineSteps(int n)
        {
            var (P, yaw, len) = LiftFrame(n); var name = West.Lifts[n].name; var q = Quaternion.Euler(0, yaw, 0); var k = new Kit { Chart = true }; var snow = new SnowPile(); var steel = Pt("#8E959A", 0.5f); var log = Hewn; var orange = Pt("#F28C28", 0.3f); var blue = Pt("#1F4E8A", 0.35f); int side = n % 2 == 0 ? 1 : -1; bool Solid(Vector3 p, float h) { Solids.Add(new Rect(p.x - h, p.z - h, h * 2, h * 2)); return true; }
            void Box(Material m, Vector3 at, float up, Vector3 size, float turn = 0) => k.Box(m, at + Vector3.up * up, size, yaw + turn, 0.5f, true, true); if (Pace.Long) yield return null; if (Pace.Long) yield return null;
            // Ropes on both sides of the way in, hung with banners; thin poles bend, so they stop nobody.
            foreach (int e in new[] { -1, 1 }) for (int row = 0; row < 3; row++) for (int i = 0; i < 6; i++) { Vector3 a = P(3 + i * 2.4f, e * (8 + row * 1.7f)), b = P(3 + (i + 1) * 2.4f, e * (8 + row * 1.7f)); k.Tube(orange, a, a + Vector3.up * 1.1f, 0.025f, 5); if (i < 5) { k.Tube(blue, a + Vector3.up * 1, b + Vector3.up * 1, 0.012f, 4, false); if (Pace.Long) yield return null; if (Pace.Long) yield return null; if (row == 0) Sheet(k, i % 2 == 0 ? blue : Pt("#F4F2EA", 0.2f), a + Vector3.up * 0.3f, b + Vector3.up * 0.3f, b + Vector3.up * 0.95f, a + Vector3.up * 0.95f); } if (Pace.Long) yield return null; } yield return null;
            yield return null;
            // The big map of the mountain, painted on boards under a snowy little roof.
            { var m = P(16, side * 17); if (SlopeFree(m, 2) || true) { foreach (int e in new[] { -1, 1 }) k.Tube(log, m + q * V(e * 2.6f, -0.3f, 0), m + q * V(e * 2.6f, 3.4f, 0), 0.14f, 8); Box(Pt("#2E4A3A", 0.2f), m, 1.9f, V(5, 2.4f, 0.14f)); foreach (int f in new[] { -1, 1 }) { Box(Pt("#BFD8E8", 0.2f), m + q * V(0, 0, f * 0.08f), 1.9f, V(4.7f, 2.1f, 0.03f)); for (int i = 0; i < 4; i++) { var o = m + q * V(-1.7f + i * 1.1f, 0.95f, f * 0.105f); float h = 1.1f + i * 7 % 3 * 0.35f; Vector3 l = o - q * V(0.75f, 0, 0), r = o + q * V(0.75f, 0, 0), t = o + Vector3.up * h; k.Tri(Pt("#F6F8FA", 0.2f), l, t, r, Vector2.zero, Vector2.up, Vector2.right); k.Tri(Pt("#F6F8FA", 0.2f), r, t, l, Vector2.right, Vector2.up, Vector2.zero); k.Tube(Pt(new[] { "#2E9E5B", "#2D6CDF", "#1D1F22", "#2D6CDF" }[i], 0.3f), t - Vector3.up * 0.15f + q * V(0, 0, f * 0.01f), o + q * V(0.25f, 0.05f, f * 0.01f), 0.025f, 4, false); } } k.Box(PineSnow, m + Vector3.up * 3.5f, V(6, 0.28f, 1), yaw, 0.5f, true, true); Sign(m + q * V(0, 3.18f, -0.12f), yaw + 180, name, "#1F4E8A", 4.8f, 0.36f, root); Solids.Add(TurnedRect(m, q, 2.8f, 0.3f)); } }
            yield return null;
            // Skis on racks, a cocoa hut with its hatch up, a pit with a fire.
            for (int i = 0; i < 3; i++) { var p = P(24, side * (12 + i * 5)); if (Pace.Long) yield return null; if (Pace.Long) yield return null; var g = new GameObject("Ski rack").transform; g.SetParent(root, false); g.localPosition = p; g.localRotation = q; var m = new Kit { Chart = true }; SkiRack(m, -1.6f, 1.6f, i * 3 + n); m.Build(g, "Skis", true, true); Solids.Add(TurnedRect(p - q * V(0, 0, 0.55f), q, 1.6f, 0.3f)); yield return null; }
            { var h = P(12, -side * 20); Box(Surf.Get("timber", "#8C5E3C", 0.7f), h, 1.3f, V(3.6f, 2.8f, 2.8f)); if (Pace.Long) yield return null; Box(Pt("#2A2019", 0.2f), h + q * V(0, 0, -1.41f), 1.75f, V(2.4f, 1, 0.05f)); if (Pace.Long) yield return null; Box(log, h + q * V(0, 0, -1.65f), 1.18f, V(2.8f, 0.08f, 0.5f)); Box(Pt("#B3342B", 0.3f), h + q * V(0, 0, -1.85f), 2.5f, V(2.6f, 0.08f, 0.95f)); foreach (int e in new[] { -1, 1 }) Sheet(k, PineSnow, h + q * V(e * 2.2f, 2.75f, -1.8f), h + q * V(e * 2.2f, 2.75f, 1.8f), h + q * V(0, 3.9f, 1.8f), h + q * V(0, 3.9f, -1.8f)); if (Pace.Long) yield return null; foreach (int f in new[] { -1, 1 }) { Vector3 a = h + q * V(-1.8f, 2.7f, f * 1.4f), b = h + q * V(1.8f, 2.7f, f * 1.4f), t = h + q * V(0, 3.75f, f * 1.4f); if (Pace.Long) yield return null; var m = Surf.Get("timber", "#8C5E3C", 0.7f); k.Tri(m, a, t, b, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, b, t, a, Vector2.right, Vector2.up, Vector2.zero); } Sign(h + q * V(0, 2.98f, -1.5f), yaw + 180, "COCOA  ·  WAFFLES", "#B3342B", 2.3f, 0.4f, root); if (Pace.Long) yield return null; for (int i = 0; i < 6; i++) { var c = h + q * V(-1 + i * 0.4f, 1.22f, -1.65f); k.Cyl(Pt(i % 2 == 0 ? "#B3342B" : "#F4F2EA", 0.4f), c, 0.045f, 0.12f, 8); } Solids.Add(TurnedRect(h, q, 1.8f, 1.9f)); if (Pace.Long) yield return null; SeatAt(h + q * V(0.4f, 0, -2.5f), yaw, Rest.Stand); SeatAt(h + q * V(-0.9f, 0, -3.2f), yaw + 30, Rest.Stand); } yield return null;
            yield return null;
            { var f = P(18, -side * 28); FirePit(k, f); if (Pace.Long) yield return null; Solid(f, 0.9f); for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var c = f + Quaternion.Euler(0, a, 0) * V(0, 0, 3); Adirondack(k, c, a + 180, new[] { "#B3342B", "#2F5D8A", "#D9A441", "#3E6B4F" }[i], i % 2 == 1); if (Pace.Long) yield return null; if (i % 2 == 0) SeatAt(c, a + 180, Rest.Chair); } } yield return null;
            yield return null;
            // The ski school on the gentle ground: a black carpet that carries the little ones up, cones, hoops and a snowman.
            if (n % 2 == 1 || n == 0)
            {
                Vector3 a = P(5, side * 30), b = P(32, side * 30); if (Pace.Long) yield return null; k.Box(Pt("#1B1D20", 0.2f), (a + b) / 2 + Vector3.up * 0.05f, V(0.9f, 0.08f, (b - a).magnitude), Quaternion.LookRotation(b - a), Vector2.one * 0.5f, true, true); if (Pace.Long) yield return null; foreach (int e in new[] { -1, 1 }) k.Box(blue, (a + b) / 2 + q * V(e * 0.55f, 0.1f, 0), V(0.18f, 0.2f, (b - a).magnitude), Quaternion.LookRotation(b - a), Vector2.one * 0.5f, true, true); for (int i = 0; i < 8; i++) { var c = P(8 + i * 3, side * (25.6f + i % 2 * 2)); if (Pace.Long) yield return null; k.Cyl(orange, c, 0.17f, 0.6f, 9, true, 0.5f, 0.03f); } for (int i = 0; i < 3; i++) { var c = P(11 + i * 7, side * 22.6f); for (int j = 0; j < 9; j++) { float u = j * Mathf.PI / 9, v = u + Mathf.PI / 9; if (Pace.Long) yield return null; k.Tube(Pt(new[] { "#E2463F", "#F2C230", "#2D6CDF" }[i], 0.4f), c + q * V(Mathf.Cos(u) * 0.8f, Mathf.Sin(u) * 1.5f, 0), c + q * V(Mathf.Cos(v) * 0.8f, Mathf.Sin(v) * 1.5f, 0), 0.04f, 5, false); } } SnowFolk(k, P(30, side * 24.5f), yaw + 180, n); if (Pace.Long) yield return null; for (int i = 0; i < 4; i++) SeatAt(P(9 + i * 5, side * (24 + i % 2 * 2.4f)), yaw + 150 + i * 40, Rest.Stand);
            }
            yield return null;
            // The cat that grooms the runs at night, waiting by the trees.
            { var g = new GameObject("Snowcat").transform; g.SetParent(root, false); var c = P(27, -side * 13); g.localPosition = c; g.localRotation = Quaternion.Euler(0, yaw + 200, 0); yield return null; SnowcatLook(g); yield return null; Solids.Add(new Rect(c.x - 2.4f, c.z - 2.4f, 4.8f, 4.8f)); } for (int i = 0; i < 9; i++) snow.Heap(P(2 + i * 4 % 30, (i % 2 == 0 ? 1 : -1) * (33 - i % 3)), 1.6f, 0.45f, 0.8f, i * 41); if (Pace.Long) yield return null; if (Pace.Long) yield return null; for (int i = 0; i < 5; i++) SeatAt(P(1 + i * 2.1f, (i % 2 == 0 ? 9 : -9) + i * 0.3f), yaw + 180, Rest.Stand);
            yield return null;
            snow.Build(root, PineSnow, "Snow"); yield return null; var up = Steps(k, root, "Lift line"); while (up.MoveNext()) yield return null;
        }
        /// The box round a piece hx by hz metres either way, turned by q.
        static Rect TurnedRect(Vector3 c, Quaternion q, float hx, float hz) { var u = q * V(hx, 0, 0); var v = q * V(0, 0, hz); float x = Mathf.Abs(u.x) + Mathf.Abs(v.x), z = Mathf.Abs(u.z) + Mathf.Abs(v.z); return new Rect(c.x - x, c.z - z, x * 2, z * 2); }

        /// Up beside the lift: snow guns on their masts blowing, padded poles, signs that name the runs, rope along the edge.
        IEnumerator RunSideSteps(int n, float from, float to)
        {
            var (P, yaw, len) = LiftFrame(n); var q = Quaternion.Euler(0, yaw, 0); var k = new Kit { Chart = true }; var snow = new SnowPile(); var steel = Pt("#D7DBDD", 0.5f); var yellow = Pt("#F2C230", 0.35f); string[] runs = { "VERTIGO", "MOONSHINE", "BUFFALO PASS", "SUNDOWN", "WHY NOT", "SHADOWS", "FOUR O'CLOCK", "DUKE'S", "SPRINGMEIER", "CRESCENDO" }; int m = 0;
            for (float f = from + 14; f < to; f += 38, m++)
            {
                int e = (m + n) % 2 == 0 ? 1 : -1; float s = 0; for (float t = 12; t < 40 && s == 0; t += 3) if (SlopeFree(P(f, e * t), 0.8f)) s = e * t; if (s == 0) { yield return null; continue; }
                var p = P(f, s); if (m % 2 == 0) { k.Cyl(steel, p - Vector3.up * 0.4f, 0.13f, 4.2f, 9); var c = p + Vector3.up * 4; var o = q * Quaternion.Euler(-28, 180 - e * 38, 0) * Vector3.forward; k.Tube(yellow, c - o * 0.7f, c + o * 0.7f, 0.5f, 18); k.Tube(Pt("#23272B", 0.3f), c + o * 0.71f, c + o * 0.72f, 0.42f, 16); k.Tube(steel, c - o * 0.85f, c - o * 0.7f, 0.3f, 14); for (int i = 0; i < 4; i++) { float d = 3 + i * 2.6f; var w = c + o * d - Vector3.up * d * d * 0.035f; w.y = Mathf.Max(w.y, p.y + 0.6f); } var fall = P(f - 9, s - e * 6); if (SlopeFree(fall, 1)) snow.Heap(fall - Vector3.up * 0.2f, 3.4f, 1.3f, 0.8f, m * 60); k.Tube(Pt("#2D6CDF", 0.3f), p + V(0, 0.05f, 0), P(f + 7, s + e * 1.5f) + V(0, 0.05f, 0), 0.05f, 6); Solids.Add(new Rect(p.x - 0.25f, p.z - 0.25f, 0.5f, 0.5f)); }
                else { int r = (n * 3 + (int)(f / 38)) % runs.Length, hard = (r + n) % 3; k.Tube(Hewn, p - Vector3.up * 0.4f, p + Vector3.up * 2.7f, 0.1f, 8); var board = p + Vector3.up * 2.3f - q * V(0, 0, 0.12f); k.Box(Pt("#2E4A3A", 0.2f), board, V(2.6f, 0.52f, 0.06f), yaw, 0.5f, true, true); k.Box(PineSnow, board + Vector3.up * 0.31f, V(2.7f, 0.1f, 0.16f), yaw, 0.5f, true, true); foreach (int side in new[] { 0, 180 }) Sign(board + q * V(0, 0, side == 0 ? 0.045f : -0.045f), yaw + side, runs[r], "#2E4A3A", 1.9f, 0.4f, root); var mark = Pt(new[] { "#2E9E5B", "#2D6CDF", "#17191C" }[hard], 0.3f); var at = p + Vector3.up * 1.65f - q * V(0, 0, 0.13f); if (hard == 0) k.Tube(mark, at - q * V(0, 0, 0.03f), at + q * V(0, 0, 0.03f), 0.26f, 18); else k.Box(mark, at, V(0.44f, 0.44f, 0.06f), q * Quaternion.Euler(0, 0, hard == 2 ? 45 : 0), Vector2.one * 0.5f, true, true); Solids.Add(new Rect(p.x - 0.14f, p.z - 0.14f, 0.28f, 0.28f)); }
                yield return null;
            }
            // Orange discs on thin poles along the edge of the nearest run.
            for (float f = from; f < to; f += 12) foreach (int e in new[] { -1, 1 }) { for (float t = 9; t < 60; t += 2) { var a = P(f, e * t); var b = P(f, e * (t + 2)); if (West.OnRun(a.x, a.z) == West.OnRun(b.x, b.z)) continue; k.Tube(Pt("#F28C28", 0.3f), a - Vector3.up * 0.2f, a + Vector3.up * 1.5f, 0.02f, 5); k.Tube(Pt("#F28C28", 0.3f), a + V(0, 1.45f, 0) - q * V(0, 0, 0.02f), a + V(0, 1.45f, 0) + q * V(0, 0, 0.02f), 0.16f, 12); break; } if (Pace.Long) yield return null; }
            snow.Build(root, PineSnow, "Made snow"); yield return null; var up = Steps(k, root, "Run side"); while (up.MoveNext()) yield return null;
        }

        /// Where a run lies at f metres up from the lift's foot: how far to the side of the lift its middle is.
        static float RunSide(int n, float f, int which)
        {
            var (_, a, b, _) = West.Lifts[n]; var d = (b - a).normalized; float x = a.x + d.x * f, z = a.y + d.y * f; if (z < 6000) return -(West.HowelsenZ + (which % 2 == 0 ? -30 : 25) - z) * d.x; if (z < 6900) { float mid = West.WernerZ - 16 * Mathf.Sin(x * 0.013f), best = 1e3f; foreach (float o in which % 2 == 0 ? new[] { 0f } : new[] { -92f, 92 }) if (Mathf.Abs(mid + o - z) < Mathf.Abs(best)) best = mid + o - z; return -best * d.x; }
            float at = Mathf.Repeat(x + 4320 + 14 * Mathf.Sin(z * 0.012f) + 62, 124) - 62; float to = -at; if (which % 2 == 1) to += at > 0 ? 124 : -124; if (Mathf.Abs(to) > 90) to = -at; return to * d.y;
        }

        /// People on skis and boards, each with their own turns, who come down, stop for breath now and then, and start again at the top.
        IEnumerator SkierSteps(int n)
        {
            var (P, yaw, len) = LiftFrame(n); int many = Mathf.Clamp(Mathf.RoundToInt(len / 55), 5, 9); string[] coat = { "#E2463F", "#2D6CDF", "#F2C230", "#2E9E5B", "#F28C28", "#8A4FB0", "#26A6A0", "#E8EAED", "#D8457A" }, legs = { "#23272B", "#3A4048", "#1F3350", "#5A4632" };
            for (int i = 0; i < many; i++)
            {
                var g = new GameObject("Skier").transform; g.SetParent(root, false); bool board = i % 3 == 2; var k = new Kit(); SkierLook(k, Pt(coat[(i * 4 + n) % 9], 0.25f), Pt(legs[(i + n) % 4], 0.2f), Pt(coat[(i * 5 + n + 3) % 9], 0.5f), board); k.Build(g, "Skier", true, true); int which = i; float speed = 8.5f + i * 3 % 5 * 1.1f, start = i * 97.3f % 1000, wide = 6 + i % 3 * 3, wave = 26 + i % 4 * 5; float way = len - 30, trip = way / speed + 9;
                parcel.Ticks.Add(t =>
                {
                    if (g == null) return; float u = (t + start) % trip, run = Mathf.Max(0, Mathf.Min(u, trip - 4) - 3) * speed; float f = len - 16 - Mathf.Min(run, way); float swing = Mathf.Min(1, run / 20) * Mathf.Min(1, Mathf.Max(0, way - run) / 25); Vector3 At(float q) => P(q, RunSide(n, q, which) + Mathf.Sin(q / wave * 6.283f + which) * wide * swing);
                    var p = At(f); var ahead = At(Mathf.Max(4, f - 1.2f)); var d = ahead - p; if (d.sqrMagnitude < 0.01f) return; float lean = -Mathf.Cos(f / wave * 6.283f + which) * 0; lean = Mathf.Sin(f / wave * 6.283f + which) * 17 * swing * (run < way ? 1 : 0); g.localPosition = p; g.localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, board ? 62 : 0, 0) * Quaternion.Euler(0, 0, board ? 0 : -lean); if (board) g.localRotation *= Quaternion.Euler(-lean * 0.7f, 0, 0);
                }); yield return null;
            }
        }
        /// Somebody in ski clothes, knees bent, hands forward, looking along +z.
        static void SkierLook(Kit k, Material coat, Material legs, Material hat, bool board)
        {
            var dark = Pt("#1D2024", 0.4f); var skin = Pt("#D9A586", 0.2f); foreach (int e in new[] { -1, 1 })
            {
                float x = e * 0.13f, z = board ? 0 : e * 0.05f; Vector3 foot = board ? V(e * 0.27f, 0.1f, 0) : V(x * 1.15f, 0.08f, z), knee = board ? V(e * 0.25f, 0.5f, 0.16f) : V(x * 1.1f, 0.5f, z + 0.2f), hip = V(x * 0.8f, 0.86f, -0.1f); k.Tube(legs, foot + V(0, 0.1f, 0), knee, 0.085f, 9, true, 0.1f); k.Tube(legs, knee, hip, 0.1f, 9, true, 0.125f); k.Dome(legs, knee, 0.1f, 0.09f, 9, 3); k.Box(dark, foot + V(0, 0.1f, 0.03f), V(0.12f, 0.22f, 0.3f), board ? 10 * e : 0, 0.5f, true, true);
                if (!board) { k.Box(hat, V(x * 1.15f, 0.025f, z + 0.05f), V(0.085f, 0.03f, 1.66f), 0, 0.5f, true, true); k.Tube(hat, V(x * 1.15f, 0.03f, z + 0.87f), V(x * 1.15f, 0.12f, z + 1), 0.035f, 5); }
                Vector3 sh = V(e * 0.2f, 1.36f, 0.06f), el = V(e * 0.36f, 1.12f, 0.12f), hand = board ? V(e * 0.52f, 1.05f, 0.2f) : V(e * 0.36f, 1.04f, 0.42f); k.Tube(coat, sh, el, 0.075f, 8, true, 0.065f); k.Tube(coat, el, hand, 0.065f, 8, true, 0.05f); k.Dome(coat, sh, 0.09f, 0.08f, 8, 3); k.Dome(dark, hand - V(0, 0.05f, 0), 0.06f, 0.11f, 8, 3); if (!board) { k.Tube(dark, hand + V(0, 0.06f, 0), V(e * 0.48f, 0.28f, -0.32f), 0.011f, 4, false); k.Cyl(dark, V(e * 0.47f, 0.34f, -0.29f), 0.05f, 0.01f, 7); }
            }
            if (board) { k.Box(hat, V(0, 0.025f, 0), V(1.35f, 0.03f, 0.27f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Cyl(hat, V(e * 0.67f, 0.01f, 0), 0.135f, 0.03f, 12); }
            k.Tube(coat, V(0, 0.82f, -0.1f), V(0, 1.12f, -0.02f), 0.17f, 12, true, 0.185f); k.Tube(coat, V(0, 1.12f, -0.02f), V(0, 1.42f, 0.08f), 0.185f, 12, true, 0.15f); k.Tube(coat, V(0, 1.42f, 0.08f), V(0, 1.5f, 0.1f), 0.12f, 10, true, 0.08f); k.Tube(skin, V(0, 1.46f, 0.1f), V(0, 1.56f, 0.12f), 0.06f, 8);
            k.Dome(skin, V(0, 1.62f, 0.13f), 0.095f, 0.1f, 12, 4); k.Dome(skin, V(0, 1.62f, 0.13f), 0.095f, -0.09f, 12, 4); k.Dome(hat, V(0, 1.63f, 0.11f), 0.122f, 0.145f, 14, 5); k.Tube(dark, V(-0.07f, 1.63f, 0.2f), V(0.07f, 1.63f, 0.2f), 0.045f, 8);
        }
        /// Three balls of snow, coal, a carrot, a scarf and somebody's hat.
        static void SnowFolk(Kit k, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); var coal = Pt("#17181B", 0.35f); var scarf = Pt(new[] { "#C2322B", "#2C6E9B", "#2F7D4B", "#D9A62E" }[seed & 3], 0.15f); foreach (var (y, r) in new[] { (0.4f, 0.48f), (1.02f, 0.34f), (1.5f, 0.235f) }) { k.Dome(PineSnow, at + Vector3.up * y, r, r * 0.92f, 16, 5); k.Dome(PineSnow, at + Vector3.up * y, r, -r * 0.85f, 16, 5); } foreach (int e in new[] { -1, 1 }) { k.Dome(coal, at + q * V(e * 0.08f, 1.55f, 0.21f), 0.028f, 0.03f, 6, 2); k.Tube(OakBark, at + q * V(e * 0.28f, 1.1f, 0), at + q * V(e * 0.78f, 1.38f, 0.08f), 0.017f, 5, true, 0.011f); } k.Tube(Pt("#E9782A", 0.35f), at + q * V(0, 1.49f, 0.21f), at + q * V(0.01f, 1.47f, 0.42f), 0.034f, 8, true, 0.006f); for (int i = 0; i < 3; i++) k.Dome(coal, at + q * V(0, 0.92f + i * 0.11f, 0.335f), 0.022f, 0.022f, 6, 2); k.Ring(scarf, at + Vector3.up * 1.27f, 0.225f, 0.09f, 16); k.Cyl(coal, at + Vector3.up * 1.7f, 0.25f, 0.022f, 16); k.Cyl(coal, at + Vector3.up * 1.72f, 0.165f, 0.24f, 16);
        }

        /// What this family has in the snow round the house. The frame is the home's own: the street lies along +z, the house from z -3 back.
        void HomeWinter(Kit k, Kit lit, SnowPile snow, West.Home h)
        {
            int n = h.N, e = n % 2 == 0 ? -1 : 1; float front = h.Gap; var wood = Surf.Get("timber", "#7A5A3E", 0.7f); void Solid(float x, float z, float hx, float hz) => Solids.Add(new Rect(x - hx, z - hz, hx * 2, hz * 2)); string[] hue = { "#8E1F24", "#23426B", "#2F4A3C", "#E9E8E4", "#C9A45C", "#5C6369" };
            // A car on the drive at two homes in three, a trodden path to the door, the mailbox by the street.
            if (n % 3 != 1 && front > 6.5f) { float z = front - 3.4f; ParkedCars.Put(new[] { "bl-suv", "bl-hauler", "bl-wagon", "bl-suv" }[n % 4], V(e * 9.4f, 0.04f, z), n % 2 == 0 ? 180 : 0, hue[n % 6]); Solid(e * 9.4f, z, 0.95f, 2.4f); }
            for (float z = -1.4f; z < front; z += 0.9f) k.Box(Sf("slabs", "#A9A7A2"), V(0.12f * Mathf.Sin(z * 2.1f), 0.03f, z), V(1.25f, 0.05f, 0.76f), 5 * Mathf.Sin(z * 3), 0.5f, true, true); { var p = V(e * 2.2f, 0, front - 0.7f); k.Block(wood, p, V(0.1f, 1.1f, 0.1f)); k.Box(Pt(hue[(n + 2) % 6], 0.4f), p + Vector3.up * 1.22f, V(0.2f, 0.24f, 0.46f), 0, 0.5f, true, true); k.Box(PineSnow, p + Vector3.up * 1.38f, V(0.24f, 0.09f, 0.5f), 0, 0.5f, true, true); Solid(p.x, p.z, 0.1f, 0.1f); }
            // A low rail fence along the street with bulbs on it.
            foreach (int f in new[] { -1, 1 }) { float x0 = f * 2.9f, x1 = f * (f == e ? 7.2f : 10.6f); for (int i = 0; i <= 3; i++) { float x = Mathf.Lerp(x0, x1, i / 3f); k.Block(wood, V(x, 0, front - 0.6f), V(0.13f, 1.05f, 0.13f)); snow.Heap(V(x, 1.03f, front - 0.6f), 0.13f, 0.1f, 1, 0, 6, 2, 0); } foreach (float y in new[] { 0.45f, 0.85f }) k.Box(wood, V((x0 + x1) / 2, y, front - 0.6f), V(Mathf.Abs(x1 - x0), 0.1f, 0.05f), 0, 0.5f, true, true); Solid((x0 + x1) / 2, front - 0.6f, Mathf.Abs(x1 - x0) / 2, 0.08f); for (int i = 0; i < 12; i++) lit.Dome(Shapes.Glow(Shapes.Hex(new[] { "#FFD58A", "#FF6A5A", "#7FD0FF", "#8AE08A" }[i % 4])), V(Mathf.Lerp(x0, x1, (i + 0.5f) / 12), 0.92f - i % 2 * 0.05f, front - 0.52f), 0.035f, 0.05f, 5, 2); }
            // Wood for the stove against the side of the house, under its own cap of snow.
            { float x = -e * 8, z = -7.4f; for (int r = 0; r < 5; r++) for (int i = 0; i < 9 - r % 2; i++) k.Tube(OakBark, V(x - 0.24f, 0.13f + r * 0.23f, z - 1.05f + (i + r % 2 * 0.5f) * 0.26f), V(x + 0.24f, 0.13f + r * 0.23f, z - 1.05f + (i + r % 2 * 0.5f) * 0.26f), 0.125f, 7); snow.Heap(V(x, 1.16f, z), 1.15f, 0.2f, 0.4f, 90, 12, 3); Solid(x, z, 0.3f, 1.3f); }
            float px = -e * 5.4f, pz = Mathf.Max(1.8f, front * 0.48f); switch (n % 5)
            {
                case 0: SnowFolk(k, V(px, 0, pz), 20 * e, n); Solid(px, pz, 0.45f, 0.45f); for (int i = 0; i < 5; i++) snow.Heap(V(px - 1 + i * 0.55f, 0, pz + 1.3f), 0.2f, 0.2f, 1, 0, 7, 2, 0); break;
                case 1: // a sled and two tubes the children left, a snow fort
                    foreach (int f in new[] { -1, 1 }) { k.Tube(Pt("#B3342B", 0.4f), V(px + f * 0.22f, 0.08f, pz - 0.6f), V(px + f * 0.22f, 0.08f, pz + 0.5f), 0.02f, 5); k.Tube(Pt("#B3342B", 0.4f), V(px + f * 0.22f, 0.08f, pz + 0.5f), V(px + f * 0.2f, 0.3f, pz + 0.7f), 0.02f, 5); } for (int i = 0; i < 4; i++) k.Box(wood, V(px - 0.2f + i * 0.133f, 0.24f, pz), V(0.1f, 0.03f, 1.15f), 0, 0.5f, true, true); k.Ring(Pt("#2D6CDF", 0.6f), V(px + 1.5f, 0.2f, pz + 0.4f), 0.42f, 0.2f, 18); for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) { float a = -0.9f + (i + r % 2 * 0.5f) * 0.42f; k.Box(PineSnow, V(px + Mathf.Sin(a) * 1.7f, 0.17f + r * 0.32f, pz - 0.4f - Mathf.Cos(a) * 1.7f), V(0.66f, 0.31f, 0.34f), -a * Mathf.Rad2Deg, 0.5f, true, true); } break;
                case 2: // a snowmobile under half a cover
                    k.Box(Pt("#C8372D", 0.6f), V(px, 0.55f, pz + 0.5f), V(0.8f, 0.45f, 1.1f), 0, 0.5f, true, true); k.Box(Pt("#1D2024", 0.3f), V(px, 0.72f, pz - 0.6f), V(0.42f, 0.24f, 1.3f), 0, 0.5f, true, true); k.Box(Pt("#1D2024", 0.3f), V(px, 0.2f, pz - 0.5f), V(0.45f, 0.36f, 1.5f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) { k.Box(Pt("#F2C230", 0.4f), V(px + f * 0.5f, 0.06f, pz + 0.9f), V(0.14f, 0.04f, 1.1f), 0, 0.5f, true, true); k.Tube(Pt("#8E959A", 0.5f), V(px + f * 0.5f, 0.08f, pz + 0.8f), V(px + f * 0.3f, 0.45f, pz + 0.6f), 0.03f, 5); k.Tube(Pt("#1D2024"), V(px, 1.05f, pz + 0.2f), V(px + f * 0.36f, 1.1f, pz + 0.05f), 0.025f, 5); } Sheet(k, Pt("#38505C", 0.85f), V(px - 0.32f, 0.78f, pz + 0.75f), V(px + 0.32f, 0.78f, pz + 0.75f), V(px + 0.26f, 1.15f, pz + 0.42f), V(px - 0.26f, 1.15f, pz + 0.42f)); Solid(px, pz, 0.55f, 1.4f); break;
                case 3: // a fir hung with lights
                    Fir(k, k, V(px, 0, pz), 4.6f, 1.5f, n, 9, 0.5f); for (int i = 0; i < 44; i++) { float t = i / 44f, a = i * 0.9f, r = 1.3f * (1 - t) + 0.12f; lit.Dome(Shapes.Glow(Shapes.Hex(new[] { "#FFD58A", "#FF6A5A", "#7FD0FF", "#8AE08A" }[i % 4])), V(px + Mathf.Cos(a) * r, 0.7f + t * 3.6f, pz + Mathf.Sin(a) * r), 0.045f, 0.06f, 5, 2); } Solid(px, pz, 0.35f, 0.35f); break;
                default: // skis and boards stood up in a drift, a shovel, two chairs round a kettle of coals
                    snow.Heap(V(px, 0, pz), 1.3f, 0.5f, 1, n * 20); for (int i = 0; i < 6; i++) k.Box(Pt(hue[(i / 2 + n) % 6], 0.6f), V(px - 0.55f + i / 2 * 0.5f + i % 2 * 0.1f, 1.05f, pz), V(0.085f, 1.75f, 0.02f), Quaternion.Euler(-5, i / 2 * 12 - 10, 0), Vector2.one * 0.5f, true, true); k.Tube(wood, V(px + 1.1f, 0.3f, pz), V(px + 1.2f, 1.5f, pz - 0.1f), 0.018f, 5); k.Box(Pt("#B3342B", 0.4f), V(px + 1.09f, 0.32f, pz), V(0.42f, 0.45f, 0.04f), 0, 0.5f, true, true); break;
            }
        }
    }
}
