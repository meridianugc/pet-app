using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Silver Bay's landmarks: the bank, Lumen's glass tower, the television station, the arena,
    /// the kart track, the freight hall, the building site and the storage yard.
    public partial class Town
    {
        /// A ring of wall round an oval (between straight and round, like a stadium): e is how boxy it is.
        static Vector3 BayOval(BayLot b, float cz, float a, float rx, float rz, float y, float e = 0.72f)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a); return b.W(rx * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e), y, cz + rz * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e));
        }
        static void BayBand(BayLot b, Material m, float cz, float rx0, float rz0, float y0, float rx1, float rz1, float y1, int n, bool smoothUp = false)
        {
            float u = 0; var k = b.K;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2 / n - Mathf.PI / 2, a1 = (i + 1) * Mathf.PI * 2 / n - Mathf.PI / 2; var p0 = BayOval(b, cz, a0, rx0, rz0, y0); var p1 = BayOval(b, cz, a1, rx0, rz0, y0); var q0 = BayOval(b, cz, a0, rx1, rz1, y1); var q1 = BayOval(b, cz, a1, rx1, rz1, y1);
                float l = (p1 - p0).magnitude, h = (q0 - p0).magnitude; k.Quad(m, p0, q0, q1, p1, new Vector2(u, 0) / 2, new Vector2(u, h) / 2, new Vector2(u + l, h) / 2, new Vector2(u + l, 0) / 2); u += l;
            }
        }

        // ---------- Maple Trust Bank ----------

        /// A stone bank with a temple front, and the tower that steps back as it climbs to a copper roof.
        void BayBank(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 9) { F = OpenBay(BayHalfBlock(inner, north)) }; var k = b.K; var p = b.Pen(k); const float half = 17, deep = 22, hall = 11; var foot = b.R(-half, half, 0, deep);
            var st = Tailored(2, "#D8CDB6", "#EFE8D8", "#B9CBC8", 3.7f); var stone = Sf("ashlar", "#E3DAC6"); var trim = Sf("ashlar", "#F2ECDD"); var bronze = Pt("#6B5232", 0.7f); var green = Pt("#4E8573", 0.35f);
            for (int i = 0; i < 4; i++)
            {
                var e = b.Side(foot, i); e.Wall(k, stone, 0, e.Wide, 0, hall); e.Box(k, trim, -0.1f, e.Wide + 0.1f, 0, 1.0f, 0.2f); e.Box(k, trim, 0, e.Wide, hall - 1.4f, hall - 1.1f, 0.15f);
                if (i != 1) { int n = i == 0 ? 5 : 4; float step = e.Wide / n; for (int q = 0; q < n; q++) { float x = step * (q + 0.5f); e.Wall(k, HallGlass, x - 1.5f, x + 1.5f, 1.2f, 8.2f, 0.06f, q * 9 + i * 27); foreach (int d in new[] { -1, 1 }) e.Box(k, trim, x + d * 1.65f - 0.18f, x + d * 1.65f + 0.18f, 1.0f, 8.5f, 0.22f); e.Box(k, trim, x - 2.0f, x + 2.0f, 8.2f, 8.75f, 0.3f); e.Box(k, trim, x - 0.35f, x + 0.35f, 8.0f, 9.2f, 0.4f); } }
                else b.F.Details.Add(d => AlleyParts(d, e, seed));
            }
            Belt(k, trim, foot, hall - 0.5f, hall, 0.35f); Belt(k, trim, foot, hall, hall + 0.35f, 0.6f);
            // Steps, six columns with capitals, and the pediment over them.
            for (int i = 0; i < 5; i++) p.Box(Sf("slabs", "#D5CCB9"), 0, 0.09f + i * 0.18f, -3.0f + i * 0.2f, 22 - i * 0.5f, 0.18f, 6.0f - i * 0.4f);
            for (int i = 0; i < 6; i++) { float x = -9 + i * 3.6f; p.Box(trim, x, 1.1f, -3.6f, 1.5f, 0.4f, 1.5f); p.Cyl(trim, x, 1.3f, -3.6f, 0.66f, 0.25f, 20, 0.58f); p.Cyl(trim, x, 1.5f, -3.6f, 0.56f, 6.9f, 20, 0.46f); for (int f = 0; f < 12; f++) { float a = f * Mathf.PI / 6; k.Tube(stone, p.P(x + Mathf.Cos(a) * 0.55f, 1.6f, -3.6f + Mathf.Sin(a) * 0.55f), p.P(x + Mathf.Cos(a) * 0.46f, 8.3f, -3.6f + Mathf.Sin(a) * 0.46f), 0.045f, 4, false); } p.Cyl(trim, x, 8.35f, -3.6f, 0.48f, 0.4f, 20, 0.78f); p.Box(trim, x, 8.9f, -3.6f, 1.6f, 0.3f, 1.6f, true); }
            p.Box(trim, 0, 9.55f, -2.0f, 20.6f, 1.0f, 4.8f, true); p.Box(trim, 0, 10.15f, -2.1f, 21.6f, 0.25f, 5.4f, true); k.Gable(green, stone, b.W(0, 10.27f, -2.0f), 5.0f, 21, 3.2f, b.Yaw + 90, 0.45f); p.Tube(bronze, V(0, 11.5f, -4.52f), V(0, 11.5f, -4.68f), 0.95f, 24); p.Tube(Pt("#EFE3C0"), V(0, 11.5f, -4.68f), V(0, 11.5f, -4.72f), 0.8f, 24);
            for (int i = 0; i < 11; i++) { float a = (i - 5) * 0.3f + Mathf.PI / 2; k.Tube(bronze, p.P(0, 11.2f, -4.74f), p.P(Mathf.Cos(a) * 0.6f, 11.2f + Mathf.Sin(a) * 0.75f, -4.74f), 0.05f, 5, true, 0.12f); }
            BayName(b, 0, 9.57f, -4.43f, "MAPLE TRUST BANK", "#5A4426", 15, 0.85f);
            // Bronze doors between the middle columns, lamps either side, two stone lions of a sort.
            p.Box(bronze, 0, 3.4f, -0.14f, 4.2f, 5.0f, 0.3f); foreach (int e in new[] { -1, 1 }) { p.Box(Pt("#8A6E45", 0.75f), e * 0.95f, 3.1f, -0.32f, 1.7f, 4.2f, 0.08f); for (int r = 0; r < 4; r++) p.Box(bronze, e * 0.95f, 1.6f + r * 1.02f, -0.38f, 1.4f, 0.8f, 0.05f, true); p.Tube(Pt("#E0B53A", 0.9f), V(e * 0.22f, 2.2f, -0.5f), V(e * 0.22f, 3.4f, -0.5f), 0.04f, 7); BayUrn(b.Pen(k, e * 12.4f, -4.8f), trim, seed + e); }
            // The tower: three stages, each smaller, with stone at the shoulders.
            var r0 = b.R(-13.5f, 13.5f, 2.5f, 20.5f); Shaft(k, st, r0, hall + 0.3f, 15, seed); float y = hall + 0.3f + 15 * 3.7f; Belt(k, st.Stone, r0, y, y + 1.1f, 0.35f);
            var r1 = Inset(r0, 2.4f); Shaft(k, st, r1, y + 1.1f, 9, seed + 3); foreach (int ex in new[] { 0, 1 }) foreach (int ez in new[] { 0, 1 }) { var c = V(ex == 0 ? r0.xMin + 1.2f : r0.xMax - 1.2f, y + 1.1f, ez == 0 ? r0.yMin + 1.2f : r0.yMax - 1.2f); k.Block(st.Stone, c, V(1.8f, 2.2f, 1.8f)); k.Hip(green, c + Vector3.up * 2.2f, 1.8f, 1.8f, 1.6f, 0, 0.1f); }
            float y1 = y + 1.1f + 9 * 3.7f; Belt(k, st.Stone, r1, y1, y1 + 0.9f, 0.3f); var r2 = Inset(r1, 2.2f); Shaft(k, st, r2, y1 + 0.9f, 4, seed + 5); float y2 = y1 + 0.9f + 4 * 3.7f; Belt(k, st.Stone, r2, y2, y2 + 1.2f, 0.7f);
            k.Hip(green, V(r2.center.x, y2 + 1.2f, r2.center.y), r2.width, r2.height, 11, 0, 0.7f); var tip = V(r2.center.x, y2 + 11.5f, r2.center.y); k.Cyl(Pt("#E0B53A", 0.9f), tip, 0.7f, 0.8f, 12, true, 0.5f, 0.3f); k.Tube(Pt("#E0B53A", 0.9f), tip, tip + Vector3.up * 8, 0.16f, 7, true, 0.03f); k.Dome(Shapes.Glow(Shapes.Hex("#FF3B30")), tip + Vector3.up * 8, 0.2f, 0.25f, 7, 2);
            for (int i = 0; i < 4; i++) { var e = b.Side(r2, i); for (int q = 0; q < 3; q++) { var c = e.P(e.Wide * (q + 0.5f) / 3, y2 + 1.2f, 0.1f); k.Block(st.Stone, c, V(1.5f, 1.8f, 1.5f)); k.Hip(green, c + Vector3.up * 1.8f, 1.5f, 1.5f, 1, 0, 0.1f); } }
            ShadeFoot(k, foot); Roofs.Add((r0, y)); BayFile(foot, hall); BayDoor(s, b, 0, -0.3f, foot); s.Stand = b.W(0, 0, -7.6f); BayForecourt(b, half, seed, "#D5CCB9"); CloseFronts(b.F, k, s.Name); TowersOn(inner, seed + 31, 5, 1.9f);
        }
        /// The street half of a block; two towers stand on the other half.
        static Rect BayHalfBlock(Rect r, bool north) => new Rect(r.x, north ? r.center.y : r.y, r.width, r.height / 2);

        static void BayUrn(Pen p, Material m, int seed)
        {
            p.Box(m, 0, 0.5f, 0, 1.3f, 1.0f, 1.3f); p.Cyl(m, 0, 1.0f, 0, 0.22f, 0.3f, 14, 0.3f); p.Cyl(m, 0, 1.3f, 0, 0.35f, 0.7f, 18, 0.75f); BayShrub(p.K, p.P(0, 1.95f, 0), 0.6f, seed * 3);
        }

        /// The open ground beside a tower's front: paving, trees in stone beds, benches.
        void BayForecourt(BayLot b, float half, int seed, string stone)
        {
            var g = new Kit(); g.Ground(Sf("slabs", stone), b.R(b.X0 + 0.5f, b.X1 - 0.5f, -8.5f, 22), 0.03f); g.Build(root, "Forecourt", false, true);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float x = e * (half + 7.5f), z = -4 + i * 9; if (x < b.X0 + 2 || x > b.X1 - 2) continue; var at = b.W(x, 0, z); Plant(at + Vector3.up * 0.4f, 3.6f, 7.5f, seed + i + e); Solids.Add(new Rect(at.x - 1.5f, at.z - 1.5f, 3, 3)); }
            b.F.Details.Add(k =>
            {
                var bed = Sf("ashlar", stone); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float x = e * (half + 7.5f), z = -4 + i * 9; var q = b.Pen(k, x, z); q.Box(bed, 0, 0.24f, 0, 3, 0.48f, 3); q.Box(Pt("#4A3A2C"), 0, 0.49f, 0, 2.4f, 0.03f, 2.4f); for (int n = 0; n < 4; n++) BayShrub(k, q.P((n % 2 - 0.5f) * 1.5f, 0.48f, (n / 2 - 0.5f) * 1.5f), 0.36f, seed + n + i * 5); q.Box(Sf("timber", "#8A6142"), -e * 1.75f, 0.45f, 0, 0.5f, 0.07f, 2.6f, true); foreach (int f in new[] { -1, 1 }) q.Box(Pt("#2B2E33"), -e * 1.75f, 0.21f, f * 1.0f, 0.4f, 0.42f, 0.08f); }
                for (float x = b.X0 + 2; x < b.X1 - 1.5f; x += 2.4f) if (Mathf.Abs(x) > 3 && b.W(x, 0, -8.2f) is var post && !Basement.Driveway(post.x, post.z, 0.3f)) { k.Cyl(Pt("#8E9296", 0.6f), b.W(x, 0, -8.2f), 0.09f, 0.95f, 10); k.Cyl(Shapes.Glow(Shapes.Hex("#FFF1D0")), b.W(x, 0.82f, -8.2f), 0.093f, 0.05f, 10); }
            });
        }

        // ---------- Lumen Labs ----------

        void BayLumen(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 8) { F = OpenBay(BayHalfBlock(inner, north)) }; var k = b.K; var p = b.Pen(k); const float half = 17, deep = 21; var foot = b.R(-half, half, 0, deep); var st = Tailored(4, "#3E3A72", "#8C86D8", "#A9B4F0", 3.9f); var white = Pt("#F1F1F6", 0.5f); var violet = Shapes.Glow(Shapes.Hex("#8E7BFF")); var steel = Nickel;
            for (int i = 0; i < 4; i++) { var e = b.Side(foot, i); if (i == 1) { e.Wall(k, st.Plain, 0, e.Wide, 0, 7.4f); b.F.Details.Add(d => AlleyParts(d, e, seed)); } else { e.Wall(k, HallGlass, 0, e.Wide, 0.2f, 7.2f, 0, i * 33); e.Box(k, white, 0, e.Wide, 0, 0.25f, 0.12f); for (float x = 0; x <= e.Wide + 0.01f; x += e.Wide / 6) e.Box(k, steel, x - 0.14f, x + 0.14f, 0, 7.2f, 0.45f); } }
            // A white canopy that folds up over the door, the light strip under it.
            Belt(k, white, foot, 7.2f, 7.9f, 0.7f); Belt(k, violet, foot, 7.02f, 7.1f, 0.6f); p.Box(white, 0, 4.1f, -2.2f, 9, 0.3f, 4.6f, true); p.Box(violet, 0, 3.93f, -2.2f, 8.4f, 0.03f, 4.0f, true); foreach (int e in new[] { -1, 1 }) p.Tube(steel, V(e * 4, 0, -4.1f), V(e * 4, 4, -4.1f), 0.1f, 10); BayRevolve(p, "#3E3A72");
            // The tower: two slabs side by side, one taller, with a garden cut into the middle of each.
            void Stage(Rect r, int lower, int upper, int sd)
            {
                Shaft(k, st, r, 7.9f, lower, sd); float y = 7.9f + lower * 3.9f; Belt(k, white, r, y, y + 0.35f, 0.5f); var core = Inset(r, 2.2f); for (int i = 0; i < 4; i++) { var e = new Side(core, i); e.Wall(k, HallGlass, 0, e.Wide, y + 0.35f, y + 7.2f, 0, i * 27); }
                foreach (int ex in new[] { 0, 1 }) foreach (int ez in new[] { 0, 1 }) k.Cyl(steel, V(ex == 0 ? r.xMin + 0.6f : r.xMax - 0.6f, y, ez == 0 ? r.yMin + 0.6f : r.yMax - 0.6f), 0.35f, 7.5f, 12); for (int i = 0; i < 6; i++) BayShrub(k, V(Mathf.Lerp(r.xMin + 1, r.xMax - 1, i / 5f), y + 0.35f, i % 2 == 0 ? r.yMin + 1 : r.yMax - 1), 0.9f, sd + i);
                y += 7.2f; Belt(k, white, r, y, y + 0.35f, 0.5f); Belt(k, violet, r, y - 0.1f, y, 0.4f); Shaft(k, st, r, y + 0.35f, upper, sd + 2); float t = y + 0.35f + upper * 3.9f; RoofTop(k, st, r, t, 1.2f, sd, true);
                for (int i = 0; i < 4; i++) { var e = new Side(r, i); e.Box(k, violet, 0.05f, 0.2f, 8.3f, t + 1, 0.12f); } Roofs.Add((r, t));
            }
            Stage(b.R(-half + 0.5f, 1.5f, 1, deep - 1), 9, 15, seed); Stage(b.R(2.2f, half - 0.5f, 3, deep - 1), 6, 9, seed + 7); float top = 7.9f + 24 * 3.9f + 7.55f;
            // The mark on the roof: a ring of light.
            for (int i = 0; i < 36; i++) { float a = i * Mathf.PI / 18, c = a + Mathf.PI / 18; k.Tube(violet, p.P(-7.5f + Mathf.Cos(a) * 3.6f, top + 5 + Mathf.Sin(a) * 3.6f, 1.6f), p.P(-7.5f + Mathf.Cos(c) * 3.6f, top + 5 + Mathf.Sin(c) * 3.6f, 1.6f), 0.28f, 8, false); } p.Tube(steel, V(-9, top, 2.4f), V(-9, top + 2, 1.6f), 0.12f); p.Tube(steel, V(-6, top, 2.4f), V(-6, top + 2, 1.6f), 0.12f); k.Tube(violet, p.P(-7.5f, top + 3.4f, 1.6f), p.P(-7.5f, top + 6.6f, 1.6f), 0.28f, 8);
            // Out front: a dark pool with a sphere of glass and light.
            var ball = b.W(11.5f, 0, -4.6f); k.Cyl(Pt("#1C1E26", 0.8f), ball, 2.6f, 0.35f, 32); k.Disc(Pt("#2B3A55", 0.97f), ball + Vector3.up * 0.36f, 2.45f, 32); for (int m = 0; m < 6; m++) for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, c = a + Mathf.PI / 12, t = m * Mathf.PI / 6; Vector3 O(float q) => ball + V(Mathf.Cos(q) * Mathf.Cos(t) * 1.7f, 2.1f + Mathf.Sin(q) * 1.7f, Mathf.Cos(q) * Mathf.Sin(t) * 1.7f); k.Tube(m % 2 == 0 ? violet : steel, O(a), O(c), 0.05f, 5, false); } Solids.Add(new Rect(ball.x - 2.6f, ball.z - 2.6f, 5.2f, 5.2f));
            BayName(b, 0, 4.12f, -4.53f, "LUMEN LABS", "#5B5BD6", 6, 0.26f); BayName(b, -9, 5.6f, -0.5f, "LUMEN", "#4A3FC0", 7, 1.5f);
            ShadeFoot(k, foot); BayFile(foot, 8); BayDoor(s, b, 0, 0, foot); BayForecourt(b, half, seed, "#C9CCD6"); CloseFronts(b.F, k, s.Name); TowersOn(inner, seed + 31, 5, 1.8f);
        }

        static void BayRevolve(Pen p, string hex)
        {
            var m = Pt(hex, 0.6f); var k = p.K; k.Cyl(m, p.P(0, 2.7f, -0.3f), 1.45f, 0.35f, 28); k.Cyl(Sf("slabs", "#8B857B"), p.P(0, 0, -0.3f), 1.5f, 0.06f, 28); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.4f; var e = V(Mathf.Cos(a) * 1.3f, 0, -0.3f + Mathf.Sin(a) * 1.3f); p.Tube(m, V(e.x, 0.05f, e.z), V(e.x, 2.7f, e.z), 0.04f, 6); k.Tube(m, p.P(0, 0.12f, -0.3f), p.P(e.x, 0.12f, e.z), 0.05f, 5); k.Tube(m, p.P(0, 1.1f, -0.3f), p.P(e.x, 1.1f, e.z), 0.03f, 5); } p.Tube(m, V(0, 0, -0.3f), V(0, 2.7f, -0.3f), 0.06f, 8); foreach (int e in new[] { -1, 1 }) p.K.Ring(Pt("#7F98A6", 0.95f), p.P(0, 0.06f, -0.3f), 1.42f, 2.64f, 8, (e < 0 ? 180 : 0) - 50 - p.Turn.eulerAngles.y, (e < 0 ? 180 : 0) + 50 - p.Turn.eulerAngles.y);
        }

        // ---------- Channel 9 News ----------

        void BayNews(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 7) { F = OpenBay(BayHalfBlock(inner, north)) }; var k = b.K; var p = b.Pen(k); const float half = 20, deep = 21, high = 11; var foot = b.R(-half, half, 0, deep); var blue = Pt("#1F5FBF", 0.6f); var st = Tailored(7, "#C9CED6", "#DDE1E6", "#B4C8DC", 3.8f); var panel = Sf("brushed", "#C5CAD1"); Material neon(string h) => Shapes.Glow(Shapes.Hex(h)); var steel = Nickel;
            for (int i = 0; i < 4; i++) { var e = b.Side(foot, i); e.Wall(k, panel, 0, e.Wide, 0, high); for (float y = 2.2f; y < high; y += 2.2f) e.Box(k, Pt("#8D949D", 0.5f), 0, e.Wide, y - 0.02f, y + 0.02f, 0.01f, 0.02f, false); e.Box(k, blue, -0.05f, e.Wide + 0.05f, 0, 0.6f, 0.08f); e.Box(k, blue, -0.1f, e.Wide + 0.1f, high - 0.7f, high + 0.5f, 0.35f); e.Box(k, neon("#8FC4FF"), 0, e.Wide, high - 0.86f, high - 0.76f, 0.2f); if (i == 1) b.F.Details.Add(d => AlleyParts(d, e, seed)); if (i > 1) for (int q = 0; q < 2; q++) e.Wall(k, HallGlass, 2 + q * 9.5f, 9.5f + q * 9.5f, 1.2f, 8.2f, 0.05f, q * 9 + i * 18); }
            // The street studio behind its window on the left: desk, cameras, screens, lights.
            var f0 = b.Side(foot, 0); f0.Box(k, blue, 1.4f, 14.6f, 0.6f, 0.9f, 0.3f); f0.Box(k, blue, 1.4f, 14.6f, 4.6f, 5.0f, 0.3f); foreach (float x in new[] { 1.4f, 14.3f }) f0.Box(k, blue, x, x + 0.3f, 0.6f, 5.0f, 0.3f); f0.Wall(k, ShopWall, 1.7f, 14.3f, 0.9f, 4.6f, 0.02f, 45);
            b.F.Details.Add(d =>
            {
                var q = b.Pen(d, -12, 0); var dark = Pt("#14161A", 0.4f); q.Box(Pt("#0E1420", 0.3f), 0, 2.75f, -0.06f, 12.5f, 3.6f, 0.02f); for (int i = 0; i < 5; i++) { q.Box(neon(new[] { "#2B6FD6", "#D6452B", "#2B6FD6", "#1E9E8E", "#2B6FD6" }[i]), -4.6f + i * 2.3f, 3.3f, -0.09f, 2.1f, 1.3f, 0.02f, true); q.Box(neon("#DCEBFF"), -4.6f + i * 2.3f, 3.0f + i % 3 * 0.2f, -0.11f, 1.5f, 0.12f, 0.01f, true); }
                q.Box(blue, 0, 1.45f, -0.2f, 4.6f, 0.9f, 0.2f); q.Box(neon("#8FC4FF"), 0, 1.55f, -0.31f, 4.0f, 0.06f, 0.01f, true); q.Box(Pt("#F2F4F7"), 0, 1.93f, -0.22f, 5.0f, 0.08f, 0.3f, true); foreach (int e in new[] { -1, 1 }) { q.K.Dome(Pt(e < 0 ? "#8A5A3A" : "#D9A982"), q.P(e * 0.9f, 2.5f, -0.12f), 0.16f, 0.24f, 10, 4); q.K.Dome(Pt(e < 0 ? "#1C1410" : "#6B3F22"), q.P(e * 0.9f, 2.56f, -0.09f), 0.18f, 0.24f, 10, 3); q.Box(Pt(e < 0 ? "#22304A" : "#8E2A3A"), e * 0.9f, 2.2f, -0.12f, 0.56f, 0.5f, 0.14f); } for (int i = 0; i < 6; i++) { q.Box(dark, -5 + i * 2, 4.35f, -0.16f, 0.34f, 0.3f, 0.14f); q.Box(neon("#FFF4DA"), -5 + i * 2, 4.33f, -0.24f, 0.26f, 0.2f, 0.01f, true); }
                d.Box(Pane, b.W(-12, 2.75f, -0.34f), V(12.6f, 3.7f, 0.01f), b.Yaw);
            });
            // The wall of light over the door, with the station's number.
            p.Box(Pt("#14161A", 0.4f), 5.5f, 7.4f, -0.3f, 17, 5.6f, 0.6f, true); p.Box(neon("#1B4FAE"), 5.5f, 7.4f, -0.62f, 16.4f, 5.0f, 0.02f, true); for (int i = 0; i < 9; i++) p.Box(neon(i % 2 == 0 ? "#2B6FD6" : "#3E88F0"), -1.9f + i * 1.85f, 7.4f, -0.64f, 0.7f, 5.0f, 0.01f, true); p.Box(neon("#D6282B"), 5.5f, 5.4f, -0.66f, 16.4f, 0.9f, 0.01f, true);
            BayName(b, 0.8f, 7.9f, -0.68f, "9", "#FFFFFF", 4, 3.6f); BayName(b, 7.8f, 8.1f, -0.68f, "CHANNEL 9 NEWS", "#FFFFFF", 9.5f, 1.4f); BayName(b, 5.5f, 5.4f, -0.68f, "LIVE   Silver Bay morning show at 7   Sunny, 74 degrees on the water", "#FFFFFF", 15.6f, 0.56f);
            f0.Wall(k, HallGlass, half + 1, half + 12, 0.1f, 4.2f, 0.06f, 9); p.Box(blue, 6.5f, 4.35f, -1.6f, 11.6f, 0.35f, 3.6f, true); BayRevolve(b.Pen(k, 6.5f, 0), "#1F5FBF"); RoofTop(k, st, foot, high, 0.9f, seed, false);
            // Offices behind, ten floors, and on top dishes and the mast.
            var tw = b.R(-13, 9, 7, deep - 1); Shaft(k, st, tw, high, 11, seed); float top = high + 11 * 3.8f; RoofTop(k, st, tw, top, 1.1f, seed, true); Roofs.Add((tw, top)); var e1 = b.Side(tw, 0); e1.Box(k, blue, e1.Wide - 3.4f, e1.Wide - 0.3f, high, top + 3, 0.7f); foreach (float q in new[] { 0f, 1f, 2f }) e1.Box(k, neon("#8FC4FF"), e1.Wide - 3.42f + q * 1.52f, e1.Wide - 3.32f + q * 1.52f, high + 1, top + 2.5f, 0.76f);
            for (int i = 0; i < 3; i++) BayDish(b.Pen(k, -9 + i * 5.6f, 11 + i % 2 * 4, i * 25 - 20, top + 0.1f), 2.0f - i * 0.25f); BayDish(b.Pen(k, 15, 5, 30, high), 2.4f); BayDish(b.Pen(k, 15, 13, -10, high), 1.8f);
            BayMast(k, b.W(4, top, 12), 34, 1.5f, "#D6402F");
            BayName(b, half - 13 - 2.6f, top - 4, 6.2f, "9", "#FFFFFF", 3, 4.4f);
            // Trucks at the curb.
            b.F.Details.Add(d => { BayVan(b.W(-25, 0.03f, 6), b.Yaw + 180, "#F1F3F6"); var q = b.Pen(d, -25, 7.2f); q.Tube(steel, V(0, 2.3f, 0), V(0, 7.5f, 0), 0.07f, 8); d.Dome(Pt("#EDEFF2"), q.P(0, 7.4f, 0), 0.7f, 0.3f, 16, 3); BayVan(b.W(-25, 0.03f, 13.5f), b.Yaw + 180, "#F1F3F6"); BayDish(b.Pen(d, -25, 14.2f, 40, 2.33f), 0.9f); });
            ShadeFoot(k, foot); BayFile(foot, high); BayDoor(s, b, 6.5f, 0, foot); BayForecourt(b, half, seed, "#C4C9D0"); CloseFronts(b.F, k, s.Name); TowersOn(inner, seed + 31, 5, 1.7f);
        }

        static void BayDish(Pen p, float r)
        {
            var white = Pt("#E6E9EC", 0.4f); var steel = Pt("#7C8288", 0.6f); var k = p.K; p.Cyl(steel, 0, 0, 0, r * 0.12f, r * 0.9f, 10); p.Box(steel, 0, r * 0.05f, 0, r * 0.7f, r * 0.1f, r * 0.7f); var c = p.P(0, r * 1.15f, 0); var axis = p.Turn * V(0, 0.62f, -0.78f); var side = p.Turn * Vector3.right; var up = Vector3.Cross(axis, side);
            Vector3 At(int ring, int i) { float t = ring / 4f, a = i * Mathf.PI / 12; return c + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r * t + axis * r * 0.32f * t * t; }
            for (int g = 0; g < 4; g++) for (int i = 0; i < 24; i++) { var a = At(g, i); var b = At(g + 1, i); var d = At(g + 1, i + 1); var e = At(g, i + 1); k.Quad(white, a, b, d, e, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(steel, e, d, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            for (int i = 0; i < 3; i++) k.Tube(steel, At(4, i * 8 + 2), c + axis * r * 0.95f, r * 0.02f, 5); k.Tube(steel, c + axis * r * 0.85f, c + axis * r * 1.05f, r * 0.09f, 8);
        }

        /// A lattice mast, painted in bands, red lamps on it.
        static void BayMast(Kit k, Vector3 at, float high, float wide, string hex)
        {
            var red = Pt(hex, 0.4f); var white = Pt("#F1EFEA", 0.4f); int n = Mathf.RoundToInt(high / 2); Vector3 C(int i, float y) { float w = Mathf.Lerp(wide, wide * 0.25f, y / high); return at + V((i == 0 || i == 3 ? -1 : 1) * w, y, (i < 2 ? -1 : 1) * w); }
            for (int s = 0; s < n; s++) { float y0 = high * s / n, y1 = high * (s + 1) / n; var m = s / 3 % 2 == 0 ? red : white; for (int i = 0; i < 4; i++) { k.Tube(m, C(i, y0), C(i, y1), 0.075f, 5, false); k.Tube(m, C(i, y1), C((i + 1) % 4, y1), 0.04f, 4, false); if (s % 2 == 0) k.Tube(m, C(i, y0), C((i + 1) % 4, y1), 0.04f, 4, false); else k.Tube(m, C((i + 1) % 4, y0), C(i, y1), 0.04f, 4, false); } }
            var lamp = Shapes.Glow(Shapes.Hex("#FF3B30")); k.Tube(white, at + Vector3.up * high, at + Vector3.up * (high + 5), 0.07f, 6); k.Dome(lamp, at + Vector3.up * (high + 5), 0.22f, 0.3f, 7, 2); foreach (float t in new[] { 0.35f, 0.7f }) for (int i = 0; i < 4; i += 2) k.Dome(lamp, C(i, high * t), 0.16f, 0.2f, 6, 2);
            for (int i = 0; i < 3; i++) { float y = high * (0.75f + i * 0.08f); k.Tube(white, at + V(-0.9f, y, 0), at + V(-0.9f, y + 1.6f, 0), 0.12f, 6); k.Tube(white, at + V(0.9f, y, 0), at + V(0.9f, y + 1.6f, 0), 0.12f, 6); }
        }

        // ---------- Hawks Arena ----------

        /// A bowl of glass and red metal under a shallow roof, screens as tall as a house over the doors.
        void BayArena(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 9) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); float rx = inner.width / 2 - 3, rz = (b.Deep - 2) / 2, cz = rz; const int n = 56; var red = Pt("#B8152C", 0.55f); var dark = Pt("#1B1D22", 0.5f); var white = Pt("#EDEDEF", 0.5f); var steel = Nickel; Material neon(string h) => Shapes.Glow(Shapes.Hex(h));
            BayBand(b, Sf("concrete", "#9C9A96"), cz, rx, rz, 0, rx, rz, 0.8f, n); BayBand(b, HallGlass, cz, rx, rz, 0.8f, rx, rz, 7.8f, n); BayBand(b, white, cz, rx + 0.1f, rz + 0.1f, 7.8f, rx + 1.2f, rz + 1.2f, 8.4f, n); BayBand(b, neon("#FF3348"), cz, rx + 1.2f, rz + 1.2f, 8.4f, rx + 1.2f, rz + 1.2f, 8.75f, n); BayBand(b, red, cz, rx + 1.2f, rz + 1.2f, 8.75f, rx + 2.2f, rz + 2.2f, 15.6f, n); BayBand(b, white, cz, rx + 2.2f, rz + 2.2f, 15.6f, rx + 2.2f, rz + 2.2f, 16.6f, n); BayBand(b, Sf("corrugated", "#C9CDD2", 2), cz, rx + 2.2f, rz + 2.2f, 16.6f, rx * 0.72f, rz * 0.72f, 20.4f, n); BayBand(b, white, cz, rx * 0.72f, rz * 0.72f, 20.4f, rx * 0.72f, rz * 0.72f, 21.2f, n); BayBand(b, Sf("corrugated", "#B9BEC4", 2), cz, rx * 0.72f, rz * 0.72f, 21.2f, 0.4f, 0.4f, 24, n);
            for (int i = 0; i < n * 2; i++)
            {
                // Fins on the red skin, columns round the glass, trusses on the roof.
                float a = i * Mathf.PI / n; var lo = BayOval(b, cz, a, rx + 1.3f, rz + 1.3f, 8.8f); var hi = BayOval(b, cz, a, rx + 2.35f, rz + 2.35f, 15.6f); k.Tube(i % 4 == 0 ? white : red, lo, hi, 0.12f, 4, false); if (i % 4 == 0) k.Tube(white, BayOval(b, cz, a, rx + 0.35f, rz + 0.35f, 0), BayOval(b, cz, a, rx + 1.0f, rz + 1.0f, 8.0f), 0.28f, 8);
                if (i % 8 == 0) { var q0 = BayOval(b, cz, a, rx + 2.2f, rz + 2.2f, 16.8f); var q1 = BayOval(b, cz, a, rx * 0.72f, rz * 0.72f, 21.4f); var q2 = b.W(0, 24.5f, cz); k.Tube(white, q0, q1, 0.2f, 6); k.Tube(white, q1, q2, 0.2f, 6); }
            }
            for (int i = 0; i < 10; i++) { float a = i * 2.4f, d = 6 + i * 1.3f; k.Box(steel, b.W(Mathf.Cos(a) * d, 22.6f, cz + Mathf.Sin(a) * d * 0.6f), V(2, 1.2f, 1.4f), a * 50); }
            // The front: a glass box with the doors, three screens above.
            p.Box(dark, 0, 11.6f, -1.6f, 25, 7.6f, 1.4f, true); foreach (var (x, w, h) in new[] { (0f, 11.6f, "#C8102E"), (-9.2f, 5.6f, "#1D2B4A"), (9.2f, 5.6f, "#1D2B4A") }) { p.Box(neon(h), x, 11.6f, -2.32f, w, 6.8f, 0.02f, true); for (int i = 0; i < 3; i++) p.Box(neon(h == "#C8102E" ? "#E8304A" : "#2F4678"), x, 9.2f + i * 2.4f, -2.34f, w, 0.5f, 0.01f, true); }
            // A hawk in flight on the middle screen.
            var hawk = neon("#FFFFFF"); foreach (int e in new[] { -1, 1 }) { for (int f = 0; f < 5; f++) k.Tri(hawk, p.P(0, 12.4f, -2.37f), p.P(e * (2.0f + f * 0.62f), 14.6f - f * 0.75f, -2.37f), p.P(e * (1.6f + f * 0.4f), 13.2f - f * 0.62f, -2.37f), Vector2.zero, Vector2.up, Vector2.right); for (int f = 0; f < 5; f++) k.Tri(hawk, p.P(0, 12.4f, -2.37f), p.P(e * (1.6f + f * 0.4f), 13.2f - f * 0.62f, -2.37f), p.P(e * (2.0f + f * 0.62f), 14.6f - f * 0.75f, -2.37f), Vector2.zero, Vector2.up, Vector2.right); } k.Tri(hawk, p.P(-0.5f, 12.6f, -2.38f), p.P(0, 13.9f, -2.38f), p.P(0.5f, 12.6f, -2.38f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(hawk, p.P(-0.5f, 12.6f, -2.38f), p.P(0.5f, 12.6f, -2.38f), p.P(0, 11.0f, -2.38f), Vector2.zero, Vector2.up, Vector2.right);
            BayName(b, 0, 10.0f, -2.4f, "HAWKS", "#FFFFFF", 10, 1.9f); BayName(b, -9.2f, 11.8f, -2.4f, "TONIGHT 7:30", "#FFFFFF", 5, 1.2f); BayName(b, 9.2f, 11.8f, -2.4f, "SOLD OUT", "#FFD23E", 5, 1.2f); p.Box(white, 0, 5.2f, -2.6f, 24, 0.5f, 5.4f, true); p.Box(red, 0, 6.6f, -5.0f, 20, 2.2f, 0.35f, true); BayName(b, 0, 6.6f, -5.2f, "HAWKS ARENA", "#FFFFFF", 18, 1.7f); foreach (int e in new[] { -1, 1 }) foreach (float x in new[] { 5f, 11f }) p.Tube(white, V(e * x, 0, -4.8f), V(e * x, 5, -4.8f), 0.22f, 12);
            for (int i = 0; i < 6; i++) { float x = -7.5f + i * 3; p.Box(dark, x, 1.35f, 0.0f, 2.3f, 2.7f, 0.5f); foreach (int e in new[] { -1, 1 }) p.Box(Pt("#A9BCC6", 0.95f), x + e * 0.54f, 1.35f, -0.28f, 0.96f, 2.4f, 0.03f); foreach (int e in new[] { -1, 1 }) p.Box(steel, x + e * 0.14f, 1.2f, -0.34f, 0.04f, 0.9f, 0.04f); }
            var foot = b.R(-rx, rx, 0, rz * 2); for (float v = -rz; v < rz - 0.1f; v += rz / 20) { float across = rx * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(v + rz / 40) / rz, 2 / 0.72f)), 0.36f); if (across > 0.5f) Solids.Add(b.R(-across, across, cz + v, cz + v + rz / 20)); } Roofs.Add((b.R(-rx * 0.9f, rx * 0.9f, rz * 0.25f, rz * 1.75f), 20)); Map.Add((foot, Shapes.Hex(s.Color), 3)); BayDoor(s, b, 0, -0.3f, foot); ShadeFoot(k, b.R(-rx * 0.8f, rx * 0.8f, 0, rz * 2));
            var g = new Kit(); g.Ground(Sf("slabs", "#BDBBB8"), b.R(b.X0 + 0.5f, b.X1 - 0.5f, -8.6f, 6), 0.03f); g.Build(root, "Arena plaza", false, true);
            b.F.Details.Add(d =>
            {
                var q = b.Pen(d); foreach (int e in new[] { -1, 1 }) { // Ticket windows, banners, a ball on a plinth.
                    q.Box(red, e * 18, 1.5f, -4.4f, 5, 3.0f, 2.4f); q.Box(white, e * 18, 3.1f, -4.6f, 5.6f, 0.25f, 3.2f, true); for (int i = 0; i < 3; i++) { q.Box(Pt("#20292F", 0.9f), e * 18 - 1.5f + i * 1.5f, 1.7f, -5.62f, 1.1f, 1.1f, 0.04f, true); q.Box(steel, e * 18 - 1.5f + i * 1.5f, 1.1f, -5.75f, 1.2f, 0.06f, 0.3f, true); }
                    for (int i = 0; i < 3; i++) { float x = e * (13.5f + i * 5.5f); q.Tube(Pt("#2B2E33"), V(x, 0, -7.6f), V(x, 6, -7.6f), 0.07f, 8); q.Box(Sf("weave", i % 2 == 0 ? "#B8152C" : "#1D2B4A"), x + 0.65f, 4.6f, -7.6f, 1.1f, 2.4f, 0.03f, true); } var ball = q.P(e * 8.5f, 0, -7.0f); d.Cyl(dark, ball, 0.8f, 0.9f, 20); d.Dome(Pt("#C8642A", 0.4f), ball + Vector3.up * 1.7f, 0.8f, 0.8f, 20, 6); d.Dome(Pt("#C8642A", 0.4f), ball + Vector3.up * 1.7f, 0.8f, -0.8f, 20, 6); for (int h = 0; h < 3; h++) for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, c = a + Mathf.PI / 10, t = h * Mathf.PI / 3; Vector3 O(float w) => ball + Vector3.up * 1.7f + V(Mathf.Cos(w) * Mathf.Cos(t), Mathf.Sin(w), Mathf.Cos(w) * Mathf.Sin(t)) * 0.806f; d.Tube(dark, O(a), O(c), 0.018f, 4, false); } }
                for (float x = -7; x < 7.1f; x += 1.75f) { q.Cyl(steel, x, 0, -4.4f, 0.04f, 1.0f, 8); if (x < 6.9f) q.Tube(Sf("weave", "#B8152C"), V(x, 0.93f, -4.4f), V(x + 1.75f, 0.93f, -4.4f), 0.025f, 4); } for (float x = b.X0 + 2; x < b.X1 - 1; x += 2.2f) d.Cyl(steel, b.W(x, 0, -8.4f), 0.09f, 0.9f, 10);
            });
            BayName(b, -18, 2.75f, -5.66f, "TICKETS", "#FFFFFF", 3.6f, 0.4f); BayName(b, 18, 2.75f, -5.66f, "TEAM SHOP", "#FFFFFF", 3.6f, 0.4f); CloseFronts(b.F, k, s.Name);
        }

        // ---------- Thunder Alley ----------

        static readonly Vector2[] BayTrack = { new(-0.55f, 0.1f), new(-0.1f, 0.07f), new(0.45f, 0.1f), new(0.86f, 0.16f), new(0.9f, 0.42f), new(0.6f, 0.5f), new(0.28f, 0.42f), new(0.02f, 0.5f), new(0.12f, 0.7f), new(0.5f, 0.74f), new(0.86f, 0.8f), new(0.7f, 0.95f), new(0.1f, 0.94f), new(-0.5f, 0.95f), new(-0.86f, 0.86f), new(-0.8f, 0.66f), new(-0.42f, 0.66f), new(-0.34f, 0.46f), new(-0.62f, 0.36f), new(-0.9f, 0.28f) };

        void BayKarts(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 2.5f) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); float hw = inner.width / 2 - 3.5f, z0 = 13, dz = b.Deep - 2.5f - z0; Material neon(string h) => Shapes.Glow(Shapes.Hex(h)); var red = Pt("#D6361E", 0.4f); var white = Pt("#F1EFEA", 0.4f); var dark = Pt("#1B1D20", 0.4f); var steel = Nickel;
            Vector3 On(float t, float y = 0) { int c = BayTrack.Length; float f = Mathf.Repeat(t, 1) * c; int i = (int)f; f -= i; var a = BayTrack[(i + c - 1) % c]; var d = BayTrack[i % c]; var e = BayTrack[(i + 1) % c]; var g0 = BayTrack[(i + 2) % c]; var v = 0.5f * (2 * d + (e - a) * f + (2 * a - 5 * d + 4 * e - g0) * f * f + (3 * d - a - 3 * e + g0) * f * f * f); return b.W(v.x * hw, y, z0 + v.y * dz); }
            Vector3 Out(float t) { var d = On(t + 0.002f) - On(t - 0.002f); d.y = 0; d.Normalize(); return V(d.z, 0, -d.x); }
            var ground = new Kit(); ground.Ground(Look.Lawn(0.5f), b.R(b.X0 + 1.5f, b.X1 - 1.5f, z0 - 1.5f, z0 + dz + 1.5f), 0.028f); ground.Ground(Look.Asphalt(), b.R(b.X0 + 1.5f, b.X1 - 1.5f, -1.5f, z0 - 1.5f), 0.03f); const int n = 220; const float w = 2.7f; float u = 0; var asphalt = Look.Asphalt();
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n; var a = On(t0, 0.045f); var c = On(t1, 0.045f); var o0 = Out(t0); var o1 = Out(t1); float l = (c - a).magnitude; ground.Quad(asphalt, a - o0 * w, c - o1 * w, c + o1 * w, a + o0 * w, new Vector2(0, u) / 2, new Vector2(0, u + l) / 2, new Vector2(w * 2, u + l) / 2, new Vector2(w * 2, u) / 2); u += l;
                foreach (int e in new[] { -1, 1 }) { var q0 = a + o0 * w * e; var q1 = c + o1 * w * e; var r0 = q0 + o0 * 0.4f * e + Vector3.up * 0.03f; var r1 = q1 + o1 * 0.4f * e + Vector3.up * 0.03f; var m = i % 2 == 0 ? red : white; if (e < 0) ground.Quad(m, r0, r1, q1, q0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else ground.Quad(m, q0, q1, r1, r0, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            }
            ground.Build(root, "Kart track", false, true); Map.Add((b.R(b.X0 + 2, b.X1 - 2, z0, z0 + dz), Shapes.Hex("#5B6478"), 2));
            // The pit house: a low building with three open garages, a box for the timekeepers, checkers all along.
            const float half = 15, deep = 9, high = 4.6f; var foot = b.R(-half, half, 0, deep); var wall = Sf("corrugated", "#2A2D33", 1.5f);
            for (int i = 0; i < 4; i++) { var e = b.Side(foot, i); e.Wall(k, wall, 0, e.Wide, 0, high); e.Box(k, red, -0.1f, e.Wide + 0.1f, high - 0.9f, high + 0.3f, 0.3f); for (int q = 0; q * 0.5f < e.Wide; q++) for (int r = 0; r < 2; r++) if ((q + r) % 2 == 0) e.Box(k, white, q * 0.5f, Mathf.Min(e.Wide, q * 0.5f + 0.5f), high - 0.6f + r * 0.3f, high - 0.3f + r * 0.3f, 0.32f, -0.3f, false); }
            RoofTop(k, new TowerStyle { Set = "concrete", Hex = "#8D8F92", Trim = "#C9CDD2", Plain = Sf("concrete", "#8D8F92"), Stone = Sf("concrete", "#C9CDD2") }, foot, high + 0.25f, 0.5f, seed, false); var box = b.Pen(k, 7.5f, 4.5f, 0, high + 0.3f); box.Box(wall, 0, 0.5f, 0, 10, 1.0f, 6); box.Box(Pt("#2A3B44", 0.92f), 0, 1.75f, 0, 9.8f, 1.5f, 5.8f); foreach (float x in new[] { -4.9f, -2.4f, 0, 2.4f, 4.9f }) foreach (int e in new[] { -1, 1 }) box.Box(white, x, 1.75f, e * 2.92f, 0.12f, 1.5f, 0.12f); box.Box(red, 0, 2.7f, 0, 11, 0.35f, 7.4f, true);
            BayShop(b, new MainShop { Name = "Thunder Alley", Color = "#1B1D20", Kind = "parts", Frame = "#1B1D20" }, 0, 4.4f, 0, seed); k.Box(red, b.W(0, 3.5f, -0.1f), V(9, 0.62f, 0.3f), b.Yaw); BayName(b, 0, 3.52f, -0.27f, "TICKETS AND HELMETS", "#FFFFFF", 7, 0.42f);
            for (int i = 0; i < 2; i++) { float x = i == 0 ? -10 : 10; p.Box(dark, x, 1.6f, -0.02f, 7, 3.2f, 0.1f); for (int l = 0; l < 6; l++) p.Box(Pt("#C9CDD2", 0.5f), x, 0.3f + l * 0.5f, -0.09f, 6.6f, 0.44f, 0.05f, true); }
            // The name, burning, on a frame over the roof.
            foreach (float x in new[] { -9f, -3f }) p.Tube(steel, V(x, high, 2), V(x, high + 5, 2), 0.1f, 8); p.Box(dark, -6, high + 3.6f, 1.9f, 11, 2.8f, 0.3f, true); BayName(b, -6, high + 3.6f, 1.72f, "THUNDER ALLEY", "#FF5A1F", 10, 1.8f); foreach (float y in new[] { 2.15f, 5.05f }) p.Box(neon("#FF6A1E"), -6, high + y, 1.75f, 11, 0.1f, 0.1f, true); foreach (var (x0, y0, x1, y1) in new[] { (-11.9f, 6.2f, -13.0f, 4.0f), (-13.0f, 4.0f, -12.0f, 4.1f), (-12.0f, 4.1f, -13.2f, 1.6f) }) k.Tube(neon("#FFD23E"), p.P(x0, high + y0, 1.7f), p.P(x1, high + y1, 1.7f), 0.17f, 6);
            // Start gantry over the front straight.
            var g0 = On(0.045f); var dirn = Quaternion.LookRotation(-Out(0.045f)); foreach (int e in new[] { -1, 1 }) k.Tube(steel, g0 + Out(0.045f) * 3.4f * e, g0 + Out(0.045f) * 3.4f * e + Vector3.up * 4.4f, 0.12f, 8); k.Box(dark, g0 + Vector3.up * 4.4f, V(0.4f, 0.9f, 7.2f), dirn, Vector2.one, true, true); for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) k.Dome(neon(i < 3 ? "#FF2B20" : "#3DDC5A"), g0 + Vector3.up * 4.35f + dirn * V(e * 0.21f, 0, -2 + i), 0.16f, 0.16f, 9, 3);
            for (int i = 0; i < 12; i++) for (int r = 0; r < 2; r++) k.Box((i + r) % 2 == 0 ? white : dark, g0 + Vector3.up * 0.052f + Out(0.045f) * (-2.5f + i * 0.45f) + dirn * V((r - 0.5f) * 0.45f, 0, 0), V(0.45f, 0.006f, 0.45f), dirn, Vector2.one);
            // A small grandstand on the grass inside the track, facing the start, and four towers of lights.
            var gs = b.Pen(k, 3, 21.5f); Solids.Add(b.R(-1.5f, 7.5f, 19.9f, 23.1f)); for (int r = 0; r < 4; r++) { const float x = 0; gs.Box(Pt("#8D9399", 0.5f), x, 0.3f + r * 0.4f, r * 0.8f - 1.2f, 9, 0.08f, 0.8f, true); for (int i = 0; i < 14; i++) gs.Box(r % 2 == 0 ? red : white, x - 4.2f + i * 0.64f, 0.62f + r * 0.4f, r * 0.8f - 1.1f, 0.46f, 0.08f, 0.4f, true); foreach (int e in new[] { -1, 0, 1 }) gs.Box(steel, x + e * 4.3f, 0.15f + r * 0.2f, r * 0.8f - 1.2f, 0.08f, 0.3f + r * 0.4f, 0.08f); }
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { 0, 1 }) { var at = b.W(ex * (inner.width / 2 - 1.6f), 0, z0 - 1 + ez * (dz + 0.5f)); k.Tube(steel, at, at + Vector3.up * 11, 0.16f, 8, true, 0.09f); var face = Quaternion.LookRotation(b.W(0, 0, z0 + dz / 2) - at); k.Box(dark, at + Vector3.up * 11, V(2.4f, 1.3f, 0.2f), face * Quaternion.Euler(25, 0, 0), Vector2.one, true, true); for (int i = 0; i < 6; i++) k.Box(neon("#FFF6DC"), at + Vector3.up * 11 + face * Quaternion.Euler(25, 0, 0) * V((i % 3 - 1) * 0.76f, (i / 3 - 0.5f) * 0.6f, 0.11f), V(0.62f, 0.48f, 0.03f), face * Quaternion.Euler(25, 0, 0), Vector2.one, true, true); Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f)); }
            b.F.Details.Add(d =>
            {
                // Tires stacked on the outside of the corners, karts on the grid and in the pit.
                for (int i = 0; i < 150; i++) { float t = i / 150f; var bend = Vector3.Angle(On(t + 0.012f) - On(t), On(t) - On(t - 0.012f)); if (bend < 9) continue; var o = Out(t); foreach (int e in new[] { -1, 1 }) { var at = On(t) + o * (w + 1.0f) * e; if (Vector3.Dot((On(t + 0.02f) + On(t - 0.02f)) / 2 - On(t), o * e) > 0) continue; for (int y = 0; y < 2; y++) BayWheel(d, at + Vector3.up * (0.15f + y * 0.28f), Vector3.up, 0.34f, 0.27f, "#17181A"); if (i % 3 == 0) BayWheel(d, at + Vector3.up * 0.71f, Vector3.up, 0.34f, 0.27f, i % 2 == 0 ? "#D6361E" : "#F1EFEA"); } }
                string[] paint = { "#D6361E", "#2D6CDF", "#F2B705", "#35A853", "#F1EFEA", "#FF6A1E" }; for (int i = 0; i < 6; i++) { float t = 0.035f - i * 0.011f; var o = Out(t); BayKart(d, On(t, 0.05f) + o * (i % 2 == 0 ? 1.1f : -1.1f), Quaternion.LookRotation(On(t + 0.004f) - On(t)).eulerAngles.y, paint[i], i + 1); } for (int i = 0; i < 4; i++) BayKart(d, b.W(6 + i * 2.0f, 0.035f, -1.0f + 11.2f), b.Yaw + 180, paint[(i + 2) % 6], i + 7);
                BayFence(d, b.W(b.X0 + 1.2f, 0, z0 - 1.4f), b.W(-3, 0, z0 - 1.4f), 1.2f, "#C9CDD2", 0.3f); BayFence(d, b.W(3, 0, z0 - 1.4f), b.W(b.X1 - 1.2f, 0, z0 - 1.4f), 1.2f, "#C9CDD2", 0.3f); BayWire(d, b.W(b.X0 + 0.8f, 0, z0), b.W(b.X0 + 0.8f, 0, z0 + dz + 1.6f), 2.6f); BayWire(d, b.W(b.X1 - 0.8f, 0, z0), b.W(b.X1 - 0.8f, 0, z0 + dz + 1.6f), 2.6f); BayWire(d, b.W(b.X0 + 0.8f, 0, z0 + dz + 1.6f), b.W(b.X1 - 0.8f, 0, z0 + dz + 1.6f), 2.6f);
                for (int i = 0; i < 5; i++) BayTable(d, b.W(17.5f + i % 2 * 3.2f, 0.03f, 1 + i * 2.1f), i * 30, i % 2 == 0 ? "#D6361E" : null, "#26282B");
            });
            ShadeFoot(k, foot); BayFile(foot, high + 1); BayDoor(s, b, 0, 0, foot); CloseFronts(b.F, k, s.Name);
        }

        static void BayKart(Kit k, Vector3 at, float yaw, string hex, int number)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y); var m = Pt(hex, 0.7f); var dark = Pt("#1B1D20", 0.4f); var steel = Pt("#8D9399", 0.6f); p.Box(dark, 0, 0.1f, 0, 0.75f, 0.04f, 1.5f, true); foreach (int e in new[] { -1, 1 }) { p.Box(m, e * 0.52f, 0.2f, 0, 0.26f, 0.2f, 0.8f, true); p.Tube(steel, V(e * 0.36f, 0.14f, -0.7f), V(e * 0.36f, 0.14f, 0.75f), 0.02f, 5); BayWheel(k, p.P(e * 0.55f, 0.13f, 0.62f), p.Turn * Vector3.right, 0.13f, 0.15f); BayWheel(k, p.P(e * 0.56f, 0.14f, -0.62f), p.Turn * Vector3.right, 0.14f, 0.21f); }
            k.Tube(m, p.P(-0.45f, 0.2f, 0.92f), p.P(0.45f, 0.2f, 0.92f), 0.11f, 9); p.Box(m, 0, 0.38f, 0.62f, 0.36f, 0.3f, 0.07f); p.Box(Pt("#F1EFEA"), 0, 0.4f, 0.66f, 0.24f, 0.2f, 0.01f); p.Box(dark, 0, 0.24f, -0.2f, 0.44f, 0.14f, 0.42f); p.Box(dark, 0, 0.46f, -0.42f, 0.44f, 0.42f, 0.07f); p.Tube(dark, V(0, 0.2f, 0.5f), V(0, 0.5f, 0.24f), 0.018f, 5); k.Tube(dark, p.P(0, 0.5f, 0.24f), p.P(0, 0.515f, 0.225f), 0.15f, 14); p.Box(steel, 0.32f, 0.3f, -0.45f, 0.24f, 0.26f, 0.3f); p.Tube(steel, V(0.4f, 0.24f, -0.6f), V(0.2f, 0.24f, -0.85f), 0.045f, 6); p.Box(dark, 0, 0.2f, -0.82f, 1.1f, 0.1f, 0.06f, true);
        }

        // ---------- Brightline Logistics ----------

        void BayFreight(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 19) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); float half = inner.width / 2 - 3, deep = b.Deep - 3; const float high = 12; var foot = b.R(-half, half, 0, deep); var white = Sf("corrugated", "#DCDDD9", 1); var orange = Pt("#E0702B", 0.5f); var dark = Pt("#26282B", 0.4f); var conc = Sf("concrete", "#A9A59B"); Material neon(string h) => Shapes.Glow(Shapes.Hex(h)); var steel = Nickel;
            for (int i = 0; i < 4; i++) { var e = b.Side(foot, i); e.Wall(k, white, 0, e.Wide, 1.3f, high); e.Box(k, conc, 0, e.Wide, 0, 1.3f, 0.12f); e.Box(k, orange, -0.1f, e.Wide + 0.1f, high - 1.2f, high + 0.4f, 0.25f); for (float x = 0.2f; x < e.Wide; x += 5.8f) e.Box(k, Pt("#B9BCBA", 0.3f), x, x + 0.18f, 1.3f, high - 1.2f, 0.14f); if (i > 0) { b.F.Details.Add(d => AlleyParts(d, e, seed)); for (float x = 4; x < e.Wide - 5; x += 5.8f) e.Box(k, Pt("#7F98A6", 0.9f), x, x + 3.6f, 9.0f, 10.2f, 0.03f); } }
            // Offices in the left corner: two floors of glass with orange fins.
            var office = b.R(-half - 0.6f, -half + 13, -2.2f, 9); for (int i = 0; i < 4; i++) { if (i == 1) continue; var e = b.Side(office, i); e.Wall(k, HallGlass, 0.2f, e.Wide - 0.2f, 0.4f, 7.4f, 0, i * 36); e.Box(k, conc, 0, e.Wide, 0, 0.4f, 0.1f); e.Box(k, orange, -0.2f, e.Wide + 0.2f, 7.4f, 8.6f, 0.4f); foreach (float x in new[] { 0.15f, e.Wide - 0.15f }) e.Box(k, dark, x - 0.15f, x + 0.15f, 0, 7.4f, 0.2f); for (float x = 1.6f; x < e.Wide - 1; x += 1.5f) if (i != 0 || Mathf.Abs(x - 6.6f) > 2) e.Box(k, orange, x - 0.04f, x + 0.04f, 0.4f, 7.4f, 0.5f); } k.Ground(Sf("gravel", "#8B867C"), office, 8.5f); float ox = -half + 6.2f; p.Box(orange, ox, 3.1f, -3.6f, 4.4f, 0.3f, 3, true); foreach (int e in new[] { -1, 1 }) { p.Tube(dark, V(ox + e * 1.9f, 0, -4.7f), V(ox + e * 1.9f, 3, -4.7f), 0.07f, 8); p.Box(Pt("#2A3B44", 0.92f), ox + e * 0.6f, 1.3f, -2.3f, 1.1f, 2.5f, 0.06f); p.Box(steel, ox + e * 0.15f, 1.2f, -2.42f, 0.04f, 0.9f, 0.05f); }
            BayName(b, ox, 8.0f, -2.64f, "BRIGHTLINE", "#FFFFFF", 11, 0.95f); p.Box(orange, 12, 9.0f, -0.12f, 24, 2.0f, 0.16f, true); BayName(b, 12, 9.0f, -0.24f, "BRIGHTLINE LOGISTICS", "#FFFFFF", 22, 1.6f);
            // Docks: numbered doors with cushions, bumpers, a lamp and a light that says who may leave.
            int docks = Mathf.FloorToInt((half * 2 - 17) / 5.6f); for (int i = 0; i < docks; i++)
            {
                float x = -half + 17.5f + i * 5.6f; bool open = i % 3 == 1; p.Box(dark, x, 3.1f, -0.3f, 3.6f, 0.6f, 0.6f, true); foreach (int e in new[] { -1, 1 }) { p.Box(dark, x + e * 1.6f, 2.1f, -0.3f, 0.45f, 3.4f, 0.6f); p.Box(Pt("#E2A51E"), x + e * 1.6f, 1.1f, -0.62f, 0.2f, 2.2f, 0.02f); p.Box(dark, x + e * 1.0f, 1.05f, -0.24f, 0.3f, 0.5f, 0.3f); p.Cyl(Pt("#E2A51E"), x + e * 2.2f, 0, -1.1f, 0.12f, 1.1f, 8); }
                if (open) p.Box(Pt("#14161A"), x, 2.05f, -0.06f, 2.7f, 2.4f, 0.1f); else for (int l = 0; l < 5; l++) p.Box(Pt("#C9CDD0", 0.5f), x, 1.1f + l * 0.47f, -0.12f, 2.7f, 0.43f, 0.08f, true); p.Box(neon(open ? "#3DDC5A" : "#FF3B30"), x + 2.1f, 2.6f, -0.2f, 0.2f, 0.26f, 0.12f, true); p.Tube(dark, V(x, 4.6f, 0), V(x, 4.75f, -0.7f), 0.04f, 5); p.Cyl(dark, x, 4.5f, -0.75f, 0.24f, 0.2f, 12, 0.08f); p.Box(orange, x, 3.85f, -0.16f, 0.9f, 0.7f, 0.05f, true); int no = i + 1; BayName(b, x, 3.85f, -0.2f, no.ToString(), "#FFFFFF", 0.8f, 0.6f);
            }
            RoofTop(k, new TowerStyle { Set = "corrugated", Hex = "#C9CBC8", Trim = "#E0702B", Plain = white, Stone = orange }, foot, high + 0.3f, 0.6f, seed, true); ShadeFoot(k, foot); BayFile(foot, high + 0.6f); Solids.Add(office); BayDoor(s, b, ox, -2.2f, foot);
            var g = new Kit(); g.Ground(Sf("concrete", "#9A968C"), b.R(b.X0 + 0.5f, b.X1 - 0.5f, -18.5f, 0), 0.03f); g.Build(root, "Truck yard", false, true); for (int i = 0; i < docks; i++) if (i % 3 != 1) { float x = -half + 17.5f + i * 5.6f; Solids.Add(b.R(x - 1.3f, x + 1.3f, i % 2 == 0 ? -14.4f : -10, -0.8f)); }
            for (int i = 0; i < docks; i += 2) if (i % 3 != 1) BaySemi(null, b.W(-half + 17.5f + i * 5.6f, 0.03f, -0.7f), b.Yaw + 180, "#E0702B");
            b.F.Details.Add(d => { for (int i = 1; i < docks; i += 2) if (i % 3 != 1) BaySemi(d, b.W(-half + 17.5f + i * 5.6f, 0.03f, -0.7f), b.Yaw + 180, "#2D5FA8", false); });
            b.F.Details.Add(d =>
            {
                var q = b.Pen(d); for (int i = 0; i < docks; i++) { float x = -half + 17.5f + i * 5.6f; foreach (int e in new[] { -1, 1 }) q.Box(Yellow, x + e * 1.9f, 0.036f, -7, 0.12f, 0.008f, 12); if (i % 3 == 1) { BayForklift(d, b.W(x, 0.03f, -4.6f), b.Yaw + 10, "#C9A57A"); BayPallet(d, b.W(x + 1.0f, 0.03f, -8.6f), 12, "#C9A57A", 3); BayPallet(d, b.W(x - 0.6f, 0.03f, -8.9f), -6, "#D9D2C2", 2); } }
                // The gate: booth, arms, fence.
                q.Box(Pt("#EDE9DF"), -half + 9.5f, 0.55f, -15.5f, 2.2f, 1.1f, 2.2f); q.Box(Pt("#2A3B44", 0.92f), -half + 9.5f, 1.65f, -15.5f, 2.1f, 1.1f, 2.1f); q.Box(orange, -half + 9.5f, 2.35f, -15.5f, 2.8f, 0.25f, 2.8f, true); q.Box(dark, -half + 11.6f, 0.5f, -17.4f, 0.3f, 1.0f, 0.3f); for (int i = 0; i < 8; i++) q.Box(Pt(i % 2 == 0 ? "#D6361E" : "#F1EFEA"), -half + 12.2f + i * 0.7f, 0.95f, -17.4f, 0.7f, 0.12f, 0.08f, true); BayWire(d, b.W(b.X0 + 0.8f, 0, -18), b.W(-half + 8, 0, -18), 2.4f); BayWire(d, b.W(-half + 26, 0, -18), b.W(b.X1 - 0.8f, 0, -18), 2.4f); BayWire(d, b.W(b.X1 - 0.8f, 0, -18), b.W(b.X1 - 0.8f, 0, 0), 2.4f); BayWire(d, b.W(b.X0 + 0.8f, 0, -18), b.W(b.X0 + 0.8f, 0, -2), 2.4f);
                for (int i = 0; i < 4; i++) BayCar(b.W(-half + 1.4f + i * 2.8f, 0.03f, -10.5f), b.Yaw + (i % 2 == 0 ? 0 : 180), seed + i * 3); BayYardLamp(d, b, -half + 13.8f, -11, orange); BayHedge(d, b.W(-half, 0, -5.4f), b.W(ox - 2.6f, 0, -5.4f), 0.7f, 0.6f, seed); BayHedge(d, b.W(ox + 2.6f, 0, -5.4f), b.W(-half + 12.6f, 0, -5.4f), 0.7f, 0.6f, seed + 3);
            });
            CloseFronts(b.F, k, s.Name);
        }
        static void BayYardLamp(Kit d, BayLot b, float x, float z, Material flag) { BayLamp(d, b.W(x, 0, z), b.Yaw + 90, true, flag); }

        // ---------- Keystone Construction ----------

        /// The yard with a building going up in it: bare frame, scaffolding, the crane over all of it.
        void BaySite(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 6) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); var yellow = Pt("#F2A900", 0.45f); var conc = Sf("concrete", "#ABA79D"); var rust = Pt("#8A4B2E", 0.25f); var steel = Pt("#8D9399", 0.55f); var ply = Sf("timber", "#C9A06A"); var dark = Pt("#26282B", 0.4f); Material neon(string h) => Shapes.Glow(Shapes.Hex(h));
            var g = new Kit(); g.Ground(Look.Dirt(0.4f), b.R(b.X0 + 1, b.X1 - 1, -4.5f, b.Deep - 1), 0.03f); g.Build(root, "Building site", false, true);
            // The frame: six slabs on columns, the top one still in its boards, starter bars sticking up.
            const float fx0 = 4, fx1 = 30, fz0 = 22, fz1 = 42, fh = 3.7f; for (int f = 0; f <= 5; f++)
            {
                float y = f * fh; p.Box(f == 5 ? ply : conc, (fx0 + fx1) / 2, y + (f == 0 ? 0.1f : 0), (fz0 + fz1) / 2, fx1 - fx0, 0.32f, fz1 - fz0, true);
                for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) { float x = fx0 + 1 + i * (fx1 - fx0 - 2) / 4, z = fz0 + 1 + j * (fz1 - fz0 - 2) / 3; if (f < 5) p.Box(conc, x, y + fh / 2, z, 0.6f, fh, 0.6f); else for (int r = 0; r < 4; r++) p.Tube(rust, V(x + (r % 2 - 0.5f) * 0.4f, y, z + (r / 2 - 0.5f) * 0.4f), V(x + (r % 2 - 0.5f) * 0.4f, y + 1.3f, z + (r / 2 - 0.5f) * 0.4f), 0.02f, 4); }
                if (f == 4) for (int i = 0; i < 9; i++) for (int j = 0; j < 6; j++) p.Tube(steel, V(fx0 + 2 + i * 2.7f, y, fz0 + 2 + j * 3.2f), V(fx0 + 2 + i * 2.7f, y + fh, fz0 + 2 + j * 3.2f), 0.035f, 4);
                if (f > 0) { foreach (float z in new[] { fz0 + 0.1f, fz1 - 0.1f }) foreach (float h in new[] { 0.6f, 1.1f }) p.Tube(Pt("#E8622A"), V(fx0, y + h, z), V(fx1, y + h, z), 0.025f, 4); foreach (float x in new[] { fx0 + 0.1f, fx1 - 0.1f }) p.Tube(Pt("#E8622A"), V(x, y + 1.1f, fz0), V(x, y + 1.1f, fz1), 0.025f, 4); }
                if (f < 3) p.Box(Sf("concrete", "#C5C1B6", 2), fx1 - 6, y + fh / 2, fz1 - 3.4f, 5, fh, 0.25f);
            }
            for (int f = 0; f < 3; f++) for (int i = 0; i < 4; i++) if ((f + i) % 3 != 2) { p.Box(Pt("#7F98A6", 0.92f), fx0 + 4 + i * 6, f * fh + 2, fz0 + 0.5f, 5.2f, 3.0f, 0.06f); p.Box(dark, fx0 + 4 + i * 6, f * fh + 0.5f, fz0 + 0.46f, 5.4f, 0.1f, 0.12f, true); }
            // Scaffolding up the left side, with nets.
            for (int i = 0; i < 8; i++) foreach (float x in new[] { fx0 - 0.4f, fx0 - 1.7f }) p.Tube(steel, V(x, 0, fz0 + i * 2.8f), V(x, 20, fz0 + i * 2.8f), 0.035f, 5); for (int f = 1; f < 10; f++) { p.Box(ply, fx0 - 1.05f, f * 2, (fz0 + fz1) / 2, 1.2f, 0.06f, fz1 - fz0 - 0.4f, true); p.Tube(steel, V(fx0 - 1.7f, f * 2 + 1, fz0), V(fx0 - 1.7f, f * 2 + 1, fz1 - 0.4f), 0.03f, 4); if (f % 2 == 0) p.Tube(steel, V(fx0 - 1.7f, f * 2 - 2, fz0 + f), V(fx0 - 1.7f, f * 2 + 2, fz0 + f + 5), 0.03f, 4); } p.Box(Sf("weave", "#2F7F5A"), fx0 - 1.78f, 12, (fz0 + fz1) / 2 + 3, 0.02f, 8, 13);
            Solid(b.R(fx0 - 1.6f, fx1, fz0, fz1), 19, MapBlock);
            BayCrane(b, p, -4.5f, 32, 38, yellow);
            // The office: two stacked cabins with an outside stair, facing the street.
            for (int f = 0; f < 2; f++) { var q = b.Pen(k, -18, 3.4f, 0, f * 3.1f); q.Box(Sf("corrugated", f == 0 ? "#E9E4DA" : "#F2A900", 2), 0, 1.6f, 0, 16, 2.9f, 5.6f); foreach (float x in new[] { -7.95f, 7.95f }) foreach (int e in new[] { -1, 1 }) q.Box(dark, x, 1.6f, e * 2.78f, 0.16f, 3.0f, 0.16f); q.Box(dark, 0, 3.08f, 0, 16.2f, 0.12f, 5.8f, true); for (int i = 0; i < 4; i++) { float x = -6 + i * 3.6f + (f == 0 && i > 1 ? 1.2f : 0); q.Box(Pt("#F1EFEA"), x, 1.8f, -2.83f, 1.9f, 1.3f, 0.06f); q.Box(Pt("#2A3B44", 0.92f), x, 1.8f, -2.87f, 1.7f, 1.1f, 0.03f); q.Box(neon("#FFE9BE"), x, 2.1f, -2.89f, 1.2f, 0.06f, 0.01f, true); } }
            p.Box(yellow, -18, 1.25f, 0.55f, 1.3f, 2.3f, 0.1f); p.Box(dark, -18, 2.6f, 0.0f, 2.2f, 0.1f, 1.4f, true); for (int i = 0; i < 12; i++) p.Box(steel, -9.6f, 0.26f + i * 0.26f, 6.5f - i * 0.32f, 1.1f, 0.05f, 0.3f, true); p.Box(steel, -9.5f, 3.2f, 1.6f, 1.2f, 0.06f, 2.6f, true); foreach (float x in new[] { -10.1f, -8.95f }) { p.Tube(steel, V(x, 1.1f, 6.6f), V(x, 4.2f, 2.8f), 0.03f, 5); p.Tube(steel, V(x, 0, 6.6f), V(x, 1.1f, 6.6f), 0.03f, 5); }
            p.Box(yellow, -18, 7.3f, 0.7f, 13, 1.6f, 0.2f, true); BayName(b, -18, 7.3f, 0.57f, "KEYSTONE CONSTRUCTION", "#1B1D20", 12.4f, 1.0f); var foot = b.R(-26, -10, 0.6f, 6.2f); BayFile(foot, 6.4f); BayDoor(s, b, -18, 0.6f, foot);
            // Boards along the street with the picture of what's coming.
            for (float x = b.X0 + 2; x < b.X1 - 2; x += 2.44f) { if (x > -21 && x < -14.8f || x > 6 && x < 15 || PastDriveways(b.W(x, 0, -4.2f), b.W(x + 2.4f, 0, -4.2f)) is var open && (open.Count != 1 || (open[0].b - open[0].a).magnitude < 2.3f)) continue; p.Box(Pt("#1F4E79", 0.3f), x + 1.2f, 1.25f, -4.2f, 2.4f, 2.4f, 0.06f); p.Box(yellow, x + 1.2f, 2.35f, -4.24f, 2.4f, 0.2f, 0.02f); p.Box(ply, x + 0.1f, 1.2f, -4.0f, 0.1f, 2.3f, 0.12f); } var bill = b.Pen(k, 24, -4.35f); bill.Box(Pt("#F1EFEA"), 0, 3.0f, 0.05f, 9, 3.6f, 0.12f, true); bill.Box(neon("#8EC5E8"), 0, 3.3f, -0.03f, 8.6f, 2.6f, 0.02f, true); for (int i = 0; i < 6; i++) bill.Box(Pt(i % 2 == 0 ? "#6E8FA6" : "#C9D6DE"), -3 + i * 1.2f, 2.0f + (i * 5 % 4) * 0.3f + 0.5f, -0.05f, 1.0f, 1.0f + (i * 5 % 4) * 0.6f, 0.01f, true); BayName(b, 24, 1.62f, -4.43f, "BAY CENTER TWO  opening next spring", "#1B1D20", 8.4f, 0.5f); BayWire(k, b.W(6.2f, 0, -4.2f), b.W(8.4f, 0, -6.0f), 2.3f); BayWire(k, b.W(15, 0, -4.2f), b.W(12.8f, 0, -6.0f), 2.3f);
            b.F.Details.Add(d =>
            {
                var q = b.Pen(d); BayDigger(b.Pen(d, -9, 16, 50), true); BayDumper(b.Pen(d, -21, 17, 100)); BayDigger(b.Pen(d, -26, 34, -40), false);
                for (int i = 0; i < 9; i++) { int row = i < 4 ? 0 : i < 7 ? 1 : 2; int c = i < 4 ? i : i < 7 ? i - 4 : i - 7; float x = -30 + c * 1.1f + row * 0.55f, y = 0.55f + row * 0.95f; d.Tube(conc, q.P(x, y, 21), q.P(x, y, 25), 0.54f, 16, false); d.Tube(Pt("#2A2826"), q.P(x, y, 21.02f), q.P(x, y, 21.03f), 0.42f, 16); d.Tube(Pt("#2A2826"), q.P(x, y, 24.98f), q.P(x, y, 24.97f), 0.42f, 16); }
                for (int i = 0; i < 14; i++) q.Tube(rust, V(-20 + i % 7 * 0.16f, 0.2f + i / 7 * 0.14f, 22), V(-20 + i % 7 * 0.16f, 0.2f + i / 7 * 0.14f, 31), 0.05f, 5); for (int y = 0; y < 5; y++) for (int i = 0; i < 5; i++) q.Box(ply, -15 + i * 0.32f, 0.2f + y * 0.16f, 26, 0.28f, 0.12f, 6); for (int i = 0; i < 3; i++) BayPallet(d, b.W(-14 + i * 1.6f, 0.03f, 20.4f), i * 7, "#A9A294", 2);
                for (int i = 0; i < 3; i++) { var t = b.Pen(d, b.X0 + 3 + i * 1.5f, 8); t.Box(Pt("#2D6CDF", 0.4f), 0, 1.15f, 0, 1.15f, 2.2f, 1.15f); t.Box(Pt("#F1EFEA"), 0, 2.32f, 0, 1.22f, 0.16f, 1.22f); t.Box(Pt("#2459B8"), 0, 1.1f, -0.6f, 0.85f, 1.9f, 0.04f); } d.Dome(Sf("sand", "#C9B083"), q.P(-27, 0, 44), 4.5f, 2.6f, 16, 5); d.Dome(Sf("gravel", "#8B867C"), q.P(-17, 0, 45), 3.6f, 2.1f, 16, 5); d.Dome(Look.Dirt(0.5f), q.P(-6, 0, 50), 5, 2.4f, 16, 5);
                { var m = b.Pen(d, -1.5f, 14, -30); m.Box(dark, 0, 0.5f, 0, 0.9f, 0.1f, 1.6f, true); d.Tube(yellow, m.P(0, 1.1f, -0.3f), m.P(0, 1.45f, 0.5f), 0.55f, 14, true, 0.32f); foreach (int e in new[] { -1, 1 }) BayWheel(d, m.P(e * 0.55f, 0.32f, -0.3f), m.Turn * Vector3.right, 0.32f, 0.14f); } for (int i = 0; i < 8; i++) { var c = q.P(5 + i * 1.5f, 0.03f, -2 + i % 2); if (Basement.Driveway(c.x, c.z, 0.5f)) continue; d.Cyl(Pt("#E8622A", 0.4f), c, 0.16f, 0.7f, 10, true, 0.5f, 0.03f); d.Box(Pt("#E8622A"), c + Vector3.up * 0.02f, V(0.42f, 0.04f, 0.42f)); d.Cyl(Pt("#F1EFEA"), c + Vector3.up * 0.32f, 0.105f, 0.14f, 10, false, 0.5f, 0.08f); }
                foreach (float x in new[] { b.X0 + 0.9f, b.X1 - 0.9f }) BayWire(d, b.W(x, 0, -4.2f), b.W(x, 0, b.Deep - 1), 2.3f); BayWire(d, b.W(b.X0 + 0.9f, 0, b.Deep - 1), b.W(b.X1 - 0.9f, 0, b.Deep - 1), 2.3f);
            });
            ShadeFoot(k, foot); CloseFronts(b.F, k, s.Name);
        }

        void BayCrane(BayLot b, Pen p, float x, float z, float high, Material m)
        {
            var k = p.K; const float w = 0.95f; Vector3 C(int i, float y) => p.P(x + (i == 0 || i == 3 ? -w : w), y, z + (i < 2 ? -w : w)); p.Box(Sf("concrete", "#A9A59B"), x, 0.5f, z, 5, 1.0f, 5); int n = Mathf.RoundToInt(high / 2); var steel = Pt("#26282B", 0.4f);
            for (int s = 0; s < n; s++) { float y0 = 1 + s * 2, y1 = y0 + 2; for (int i = 0; i < 4; i++) { k.Tube(m, C(i, y0), C(i, y1), 0.12f, 5, false); k.Tube(m, C(i, y1), C((i + 1) % 4, y1), 0.055f, 4, false); if ((s + i) % 2 == 0) k.Tube(m, C(i, y0), C((i + 1) % 4, y1), 0.055f, 4, false); else k.Tube(m, C((i + 1) % 4, y0), C(i, y1), 0.055f, 4, false); } }
            float t = 1 + n * 2; k.Cyl(steel, p.P(x, t, z), 1.3f, 0.8f, 18); p.Box(Pt("#F1EFEA", 0.5f), x + 1.9f, t + 1.8f, z - 0.9f, 1.6f, 2.0f, 1.9f, true); p.Box(Pt("#2A3B44", 0.92f), x + 1.9f, t + 2.0f, z - 1.87f, 1.4f, 1.3f, 0.04f, true); p.Box(Pt("#2A3B44", 0.92f), x + 2.72f, t + 2.0f, z - 0.9f, 0.04f, 1.2f, 1.6f, true);
            // The arm: a three-cornered truss, one end long with the trolley, the other short with weights.
            var arm = Quaternion.Euler(0, 24, 0); Vector3 J(float along, float side, float up) => p.P(x, t + 1.0f + up, z) + p.Turn * (arm * V(along, 0, side)); for (int i = -6; i < 17; i++) { float a0 = i * 2, a1 = a0 + 2; foreach (int e in new[] { -1, 1 }) { k.Tube(m, J(a0, e * 0.7f, 0), J(a1, e * 0.7f, 0), 0.09f, 5, false); k.Tube(m, J(a0, e * 0.7f, 0), J(a0 + 1, 0, 1.4f), 0.05f, 4, false); k.Tube(m, J(a0 + 1, 0, 1.4f), J(a1, e * 0.7f, 0), 0.05f, 4, false); } k.Tube(m, J(a0 - 1, 0, 1.4f), J(a0 + 1, 0, 1.4f), 0.09f, 5, false); k.Tube(m, J(a0, -0.7f, 0), J(a0, 0.7f, 0), 0.05f, 4, false); }
            for (int e = -1; e < 2; e += 2) k.Tube(m, J(e * 0.9f, 0, 0), J(0, 0, 7), 0.14f, 6, false); foreach (float a in new[] { 24f, 14f, -11f }) k.Tube(steel, J(0, 0, 7), J(a, 0, 1.4f), 0.05f, 4, false); for (int i = 0; i < 3; i++) k.Box(Sf("concrete", "#8D897F"), J(-11 + i * 0.8f, 0, -0.9f), V(0.7f, 2.2f, 1.6f), p.Turn * arm, Vector2.one * 0.5f, true, true); k.Box(steel, J(17, 0, -0.25f), V(1.6f, 0.3f, 1.5f), p.Turn * arm, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(steel, J(17 + e * 0.3f, 0, -0.3f), J(17 + e * 0.1f, 0, -13), 0.02f, 4, false); var hook = J(17, 0, -13.3f); k.Box(m, hook, V(0.6f, 0.8f, 0.35f), p.Turn * arm, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(steel, hook, hook + p.Turn * arm * V(e * 2, -2.4f, 0), 0.02f, 4, false); for (int i = 0; i < 4; i++) k.Box(Pt("#8A4B2E", 0.3f), hook + V(0, -2.6f - i * 0.22f, 0), V(5, 0.18f, 0.24f), p.Turn * arm, Vector2.one, true, true);
            k.Dome(Shapes.Glow(Shapes.Hex("#FF3B30")), J(0, 0, 7), 0.22f, 0.3f, 7, 2); k.Dome(Shapes.Glow(Shapes.Hex("#FF3B30")), J(33.5f, 0, 1.3f), 0.18f, 0.24f, 7, 2); var at = p.P(x, 0, z); Solids.Add(new Rect(at.x - 2.5f, at.z - 2.5f, 5, 5));
        }

        static void BayDigger(Pen p, bool big)
        {
            var k = p.K; var m = Pt("#F2A900", 0.5f); var dark = Pt("#26282B", 0.35f); float s = big ? 1 : 0.7f; Vector3 P(float x, float y, float z) => p.P(x * s, y * s, z * s); void B(Material q, float x, float y, float z, float a, float b, float c) => p.Box(q, x * s, y * s, z * s, a * s, b * s, c * s, true);
            foreach (int e in new[] { -1, 1 }) { B(dark, e * 1.1f, 0.45f, 0, 0.6f, 0.86f, 3.2f); foreach (int f in new[] { -1, 1 }) k.Tube(dark, P(e * 0.8f, 0.45f, f * 1.6f), P(e * 1.4f, 0.45f, f * 1.6f), 0.43f * s, 14); for (int i = 0; i < 4; i++) k.Tube(Pt("#6B6F74", 0.4f), P(e * 1.4f, 0.4f, -1.2f + i * 0.8f), P(e * 1.44f, 0.4f, -1.2f + i * 0.8f), 0.24f * s, 10); } k.Cyl(dark, P(0, 0.75f, 0), 0.9f * s, 0.35f * s, 16); B(m, 0, 1.65f, -0.7f, 2.5f, 1.1f, 2.4f); B(dark, 0, 1.6f, -1.95f, 2.4f, 0.8f, 0.25f); B(Pt("#2A3B44", 0.9f), -0.7f, 2.2f, 0.75f, 1.05f, 1.7f, 1.4f); B(m, -0.7f, 3.1f, 0.75f, 1.15f, 0.12f, 1.5f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) B(m, -0.7f + e * 0.52f, 2.2f, 0.75f + f * 0.7f, 0.08f, 1.75f, 0.08f);
            var a0 = P(0.35f, 1.5f, 0.4f); var a1 = P(0.35f, 4.3f, 2.8f); var a2 = P(0.35f, 3.3f, 5.0f); var a3 = P(0.35f, 1.2f, 5.6f); k.Tube(m, a0, a1, 0.2f * s, 4, true, 0.26f * s); k.Tube(m, a1, a2, 0.26f * s, 4, true, 0.18f * s); k.Tube(m, a2, a3, 0.22f * s, 4, true, 0.14f * s); k.Tube(Pt("#C9CDD0", 0.8f), P(0.35f, 1.6f, 1.2f), P(0.35f, 3.4f, 2.5f), 0.07f * s, 7); k.Tube(Pt("#C9CDD0", 0.8f), P(0.35f, 4.6f, 3.0f), P(0.35f, 3.9f, 4.9f), 0.06f * s, 7); B(dark, 0.35f, 0.75f, 5.3f, 0.95f, 0.9f, 0.7f); for (int i = 0; i < 4; i++) k.Tube(Pt("#8D9399"), P(0 + i * 0.24f, 0.35f, 5.0f), P(0 + i * 0.24f, 0.2f, 4.7f), 0.05f * s, 4);
        }

        static void BayDumper(Pen p)
        {
            var k = p.K; var m = Pt("#F2A900", 0.5f); var dark = Pt("#26282B", 0.35f); p.Box(dark, 0, 0.85f, 0, 1.0f, 0.3f, 6.4f, true); p.Box(m, 0, 1.7f, 2.4f, 2.3f, 1.5f, 1.5f, true); p.Box(Pt("#2A3B44", 0.9f), 0, 2.1f, 2.42f, 2.34f, 0.7f, 1.2f); p.Box(m, 0, 2.55f, 2.4f, 2.4f, 0.2f, 1.6f, true); p.Box(m, 0, 1.25f, 3.4f, 2.2f, 0.7f, 0.7f, true); p.Box(dark, 0, 1.2f, 3.77f, 1.4f, 0.5f, 0.04f);
            foreach (int e in new[] { -1, 1 }) { k.Quad(m, p.P(e * 1.2f, 1.2f, e > 0 ? -3.2f : 1.4f), p.P(e * 1.4f, 2.6f, e > 0 ? -3.4f : 1.6f), p.P(e * 1.4f, 2.6f, e > 0 ? 1.6f : -3.4f), p.P(e * 1.2f, 1.2f, e > 0 ? 1.4f : -3.2f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); p.Box(Pt("#EDF2F5", 0.8f), e * 0.85f, 1.2f, 3.77f, 0.3f, 0.22f, 0.04f); foreach (float z in new[] { 2.5f, -1.0f, -2.3f }) BayWheel(k, p.P(e * 1.0f, 0.55f, z), p.Turn * Vector3.right, 0.55f, 0.45f, "#F2A900"); for (int i = 0; i < 4; i++) p.Box(m, e * 1.33f, 1.9f, -2.6f + i * 1.2f, 0.1f, 1.4f, 0.14f); } p.Box(m, 0, 1.25f, -0.9f, 2.4f, 0.12f, 4.6f, true); p.Box(m, 0, 1.95f, 1.45f, 2.7f, 1.4f, 0.12f); k.Dome(Look.Dirt(0.5f), p.P(0, 2.1f, -0.9f), 1.25f, 0.9f, 12, 4);
        }

        // ---------- Lockbox Self-Storage ----------

        void BayStorage(BizSite s, Rect inner, bool north, int seed)
        {
            var b = new BayLot(inner, north, 4) { F = OpenBay(inner) }; var k = b.K; var p = b.Pen(k); var orange = Pt("#F26B1D", 0.45f); var cream = Sf("stucco", "#E6E0D2"); var dark = Pt("#2A2D33", 0.4f); var tin = Sf("corrugated", "#F26B1D", 2); Material neon(string h) => Shapes.Glow(Shapes.Hex(h)); var steel = Nickel;
            var g = new Kit(); g.Ground(Look.Asphalt(), b.R(b.X0 + 1, b.X1 - 1, -3.4f, b.Deep - 1), 0.03f); g.Build(root, "Storage yard", false, true);
            // The office in the left corner, with a tower that has a lit door on top: the sign.
            float ox = b.X0 + 9.5f; var foot = b.R(ox - 7, ox + 7, 0, 9); var st = new TowerStyle { Set = "stucco", Hex = "#E6E0D2", Trim = "#F26B1D", Plain = cream, Stone = orange }; for (int i = 0; i < 4; i++) { var e = b.Side(foot, i); e.Wall(k, cream, 0, e.Wide, 0, 5.4f); e.Box(k, dark, 0, e.Wide, 0, 0.5f, 0.06f); e.Box(k, orange, -0.1f, e.Wide + 0.1f, 4.5f, 5.2f, 0.2f); } RoofTop(k, st, foot, 5.4f, 0.6f, seed, true); BayShop(b, new MainShop { Name = "Lockbox", Color = "#F26B1D", Kind = "desk", Frame = "#2A2D33" }, ox, 5.4f, 0, seed); k.Box(orange, b.W(ox, 3.55f, -0.1f), V(11, 0.7f, 0.3f), b.Yaw); BayName(b, ox, 3.56f, -0.27f, "OFFICE  boxes, locks and tape", "#FFFFFF", 9, 0.44f);
            var tw = b.R(ox + 3.4f, ox + 9.4f, 1.5f, 7.5f); for (int i = 0; i < 4; i++) { var e = b.Side(tw, i); e.Wall(k, cream, 0, e.Wide, 0, 13); e.Box(k, orange, -0.15f, e.Wide + 0.15f, 12.6f, 13.6f, 0.3f); for (int f = 0; f < 3; f++) { float y = 2.2f + f * 3.5f; e.Box(k, dark, 0.8f, e.Wide - 0.8f, y - 0.15f, y + 2.75f, 0.06f); for (int l = 0; l < 6; l++) e.Box(k, orange, 1.0f, e.Wide - 1.0f, y + l * 0.44f, y + l * 0.44f + 0.4f, 0.12f); e.Box(k, neon("#FFE3B0"), 1.0f, e.Wide - 1.0f, y + 2.66f, y + 2.72f, 0.2f); } } k.Hip(tin, b.W(ox + 6.4f, 13.6f, 4.5f), 6, 6, 1.8f, b.Yaw, 0.5f); BayFile(tw, 15); BayFile(foot, 6); BayDoor(s, b, ox, 0, foot);
            p.Box(orange, ox - 2.4f, 7.6f, 0.4f, 9, 2.2f, 0.3f, true); foreach (int e in new[] { -1, 1 }) p.Tube(steel, V(ox - 2.4f + e * 3, 5.4f, 0.5f), V(ox - 2.4f + e * 3, 7, 0.5f), 0.08f); BayName(b, ox - 2.4f, 7.6f, 0.22f, "LOCKBOX", "#FFFFFF", 8.4f, 1.8f);
            // Long rows of units with roll-up doors, numbers and lamps.
            var units = new List<Rect>(); float ux0 = b.X0 + 5, ux1 = b.X1 - 5; for (int r = 0; r < 4; r++) { float z = 14.5f + r * 11; if (z + 5 > b.Deep - 1) break; units.Add(b.R(ux0, ux1, z, z + 5)); }
            if (ox + 16 < b.X1 - 5) units.Add(b.R(ox + 18, b.X1 - 5, 1, 7)); foreach (var u in units) { foreach (int i in new[] { 0, 1, 2, 3 }) { var e = b.Side(u, i); e.Wall(k, cream, 0, e.Wide, 0, 3.4f); e.Box(k, orange, -0.1f, e.Wide + 0.1f, 2.95f, 3.45f, 0.14f); if (i > 1) continue; for (float x = 0.5f; x + 2.8f < e.Wide; x += 3.2f) { e.Box(k, tin, x, x + 2.7f, 0.02f, 2.6f, 0.03f, 0.02f); e.Box(k, dark, x + 1.25f, x + 1.45f, 0.25f, 0.4f, 0.08f); e.Box(k, dark, x + 2.72f, x + 2.86f, 0, 2.7f, 0.1f); } } k.Ground(Sf("corrugated", "#C9CDD0", 1), Inset(u, -0.12f), 3.46f); BayFile(u, 3.5f); ShadeFoot(k, u); } ShadeFoot(k, foot);
            b.F.Details.Add(d =>
            {
                var lamp = neon("#FFF1D0"); int no = 100; foreach (var u in units) foreach (int i in new[] { 0, 1 }) { var e = b.Side(u, i); for (float x = 0.5f; x + 2.8f < e.Wide; x += 3.2f, no++) { d.Box(Pt("#F1EFEA"), e.P(x + 1.35f, 2.78f, 0.05f), V(0.5f, 0.24f, 0.02f), e.Turn, Vector2.one, true, true); if (no % 3 == 0) { d.Box(dark, e.P(x + 2.8f, 3.05f, 0.24f), V(0.3f, 0.12f, 0.26f), e.Turn, Vector2.one, true, true); d.Box(lamp, e.P(x + 2.8f, 2.98f, 0.26f), V(0.22f, 0.02f, 0.18f), e.Turn, Vector2.one, true, true); } } }
                BayFence(d, b.W(b.X0 + 1, 0, -3), b.W(ox - 5, 0, -3), 2.2f); BayFence(d, b.W(ox + 5, 0, -3), b.W(ox + 10.4f, 0, -3), 2.2f); BayFence(d, b.W(ox + 17, 0, -3), b.W(b.X1 - 1, 0, -3), 2.2f); BayFence(d, b.W(b.X0 + 1, 0, -3), b.W(b.X0 + 1, 0, b.Deep - 1), 2.2f, "#2A2E33", 0.32f); BayFence(d, b.W(b.X1 - 1, 0, -3), b.W(b.X1 - 1, 0, b.Deep - 1), 2.2f, "#2A2E33", 0.32f);
                // The gate, half slid open, its keypad, a removal van at an open unit.
                var q = b.Pen(d); BayFence(d, b.W(ox + 13.8f, 0, -2.7f), b.W(ox + 17, 0, -2.7f), 2.0f, "#F26B1D"); q.Cyl(dark, ox + 11.2f, 0, -3.8f, 0.05f, 1.1f, 6); q.Box(dark, ox + 11.2f, 1.25f, -3.8f, 0.28f, 0.4f, 0.16f); q.Box(neon("#7DE0A6"), ox + 11.2f, 1.33f, -3.89f, 0.18f, 0.12f, 0.01f, true); BayVan(b.W(ox + 13, 0.03f, 11.4f), b.Yaw + 90, "#F1EFEA"); for (int i = 0; i < 5; i++) q.Box(Sf("concrete", "#C9A57A", 2), ox + 18 + i % 3 * 0.7f, 0.25f + i / 3 * 0.45f, 11.6f + i % 2 * 0.3f, 0.6f, 0.45f, 0.5f); BayTable(d, b.W(ox - 5.2f, 0.03f, -1.7f), 20, null); BayHedge(d, b.W(b.X0 + 1.6f, 0, -2.3f), b.W(ox - 2, 0, -2.3f), 0.7f, 0.5f, seed); for (int i = 0; i < 2; i++) BayCar(b.W(ox + 13.4f + i * 0.4f, 0.03f, 2.5f + i * 5.4f - 1), b.Yaw + (i == 0 ? 0 : 4), seed + i);
            });
            CloseFronts(b.F, k, s.Name);
        }
    }
}
