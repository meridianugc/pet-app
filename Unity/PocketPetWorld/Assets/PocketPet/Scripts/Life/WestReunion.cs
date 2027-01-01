using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The ball over Dallas: a glass lobby at its foot, a glass elevator up one of its shafts, and the deck inside the ball to walk
    /// right round. All of it stands where you see it; nothing is a room somewhere else. The ride is LifeReunion.cs.
    public static partial class West
    {
        public const float BallX = -64, BallZ = 7936, BallFloor = 146.8f;                  // metres over the street
        public const float LiftX = BallX + 5.5f, LiftZ = BallZ + 9.5f, LiftHalf = 1.5f;   // the shaft that's an elevator; its doors face -z
        public static Abroad.Deck BallLift;
        public static Rect LiftHole => new Rect(LiftX - LiftHalf, LiftZ - LiftHalf, LiftHalf * 2, LiftHalf * 2);

        static void PlanBall(Abroad.Land l)
        {
            const float T = TownY, F = TownY + BallFloor, H = LiftHalf; BallLift = Deck("Reunion Tower elevator", H, 0, new[] { new Vector3(LiftX - H, T + 0.05f, LiftZ), new Vector3(LiftX + H, T + 0.05f, LiftZ) }); l.Decks.Add(BallLift);
            void Floor(float x0, float z0, float x1, float z1) => l.Decks.Add(Deck("Reunion Tower", (z1 - z0) / 2 + 0.01f, 0, new[] { new Vector3(x0, F, (z0 + z1) / 2), new Vector3(x1, F, (z0 + z1) / 2) }));
            const float R = 16.4f; Floor(BallX - R, BallZ - R, LiftX - H, BallZ + R); Floor(LiftX + H, BallZ - R, BallX + R, BallZ + R); Floor(LiftX - H, BallZ - R, LiftX + H, LiftZ - H); Floor(LiftX - H, LiftZ + H, LiftX + H, BallZ + R);
            void Wall(float x0, float z0, float x1, float z1, float from, float to) => l.Solid(W(Rect.MinMaxRect(x0, z0, x1, z1)), from, to);
            void Round(float r, float thick, float gap, float from, float to) { for (int i = 0; i < 90; i++) { float a = i * 4 * Mathf.Deg2Rad, b = a + 4 * Mathf.Deg2Rad; if (gap > 0 && (i * 4 + 4 > 360 - gap || i * 4 < gap)) continue; float x0 = Mathf.Cos(a) * r, x1 = Mathf.Cos(b) * r, z0 = Mathf.Sin(a) * r, z1 = Mathf.Sin(b) * r, t = thick / 2; Wall(BallX + Mathf.Min(x0, x1) - t, BallZ + Mathf.Min(z0, z1) - t, BallX + Mathf.Max(x0, x1) + t, BallZ + Mathf.Max(z0, z1) + t, from, to); } }
            void Post(float x, float z, float r, float from, float to) { const int N = 10; for (int i = 0; i < N; i++) { float z0 = -r + i * 2 * r / N, z1 = z0 + 2 * r / N, m = Mathf.Min(Mathf.Abs(z0), Mathf.Abs(z1)), w = Mathf.Sqrt(Mathf.Max(0, r * r - m * m)) * 0.97f; Wall(x - w, z + z0, x + w, z + z1, from, to); } }
            // The lobby's glass with its two doorways, the core all the way up, the two closed shafts, the glass of the ball.
            Round(14, 0.24f, 8, T - 2, T + 6); foreach (int e in new[] { -1, 1 }) Wall(BallX + 13.7f, BallZ + (e < 0 ? -2.3f : 1.75f), BallX + 14.1f, BallZ + (e < 0 ? -1.75f : 2.3f), T - 2, T + 6); Wall(BallX + 13.8f, BallZ - 0.08f, BallX + 14, BallZ + 0.08f, T - 2, T + 6);
            Post(BallX, BallZ, 4.66f, T - 2, F + 4); foreach (float a in new[] { 180f, 300f }) Post(BallX + Mathf.Cos(a * Mathf.Deg2Rad) * 11, BallZ + Mathf.Sin(a * Mathf.Deg2Rad) * 11, 2.7f, T - 2, T + 8); Round(15.75f, 0.5f, 0, F - 1.5f, F + 4);
            // The elevator's shaft: three sides of glass; the fourth is open only where it stops.
            const float G = 0.16f; Wall(LiftX - H - G, LiftZ - H - G, LiftX - H, LiftZ + H + G, T - 2, F + 4); Wall(LiftX + H, LiftZ - H - G, LiftX + H + G, LiftZ + H + G, T - 2, F + 4); Wall(LiftX - H, LiftZ + H, LiftX + H, LiftZ + H + G, T - 2, F + 4);
            foreach (int e in new[] { -1, 1 }) Wall(e < 0 ? LiftX - H : LiftX + 0.85f, LiftZ - H - G, e < 0 ? LiftX - 0.85f : LiftX + H, LiftZ - H, T - 2, F + 4); Wall(LiftX - 0.85f, LiftZ - H - G, LiftX + 0.85f, LiftZ - H, T + 3.2f, F - 1.2f);
        }
    }

    public partial class Town
    {
        /// A round floor or ceiling with the elevator's hole left out of it. up: the side you see it from.
        static void HoleDisc(Kit k, Material m, Vector3 c, float r, bool up, bool hole = true)
        {
            var h = West.LiftHole; var xs = new List<float>(); for (int i = 0; i <= 32; i++) xs.Add(c.x - Mathf.Cos(i * Mathf.PI / 32) * r); if (hole) { xs.Add(h.xMin); xs.Add(h.xMax); xs.Sort(); }
            void Piece(float x0, float x1, float a0, float a1, float b0, float b1) { Vector3 p = V(x0, c.y, a0), q = V(x0, c.y, b0), s = V(x1, c.y, b1), t = V(x1, c.y, a1); Vector2 U(Vector3 v) => new Vector2(v.x, v.z) * 0.5f; if (up) k.Quad(m, p, q, s, t, U(p), U(q), U(s), U(t)); else k.Quad(m, t, s, q, p, U(t), U(s), U(q), U(p)); }
            for (int i = 0; i + 1 < xs.Count; i++)
            {
                float x0 = xs[i], x1 = xs[i + 1]; if (x1 - x0 < 1e-4f) continue; float W(float x) => Mathf.Sqrt(Mathf.Max(0, r * r - (x - c.x) * (x - c.x))); float w0 = W(x0), w1 = W(x1), mid = (x0 + x1) / 2;
                if (hole && mid > h.xMin && mid < h.xMax) { Piece(x0, x1, c.z - w0, c.z - w1, h.yMin, h.yMin); Piece(x0, x1, h.yMax, h.yMax, c.z + w0, c.z + w1); } else Piece(x0, x1, c.z - w0, c.z - w1, c.z + w0, c.z + w1);
            }
        }

        static void RoundGlass(Kit k, Material frame, Vector3 c, float r, float h, float a0, float a1, int n)
        {
            k.Ring(GarageGlass, c, r, h, n, a0, a1); k.Ring(GarageGlass, c, r - 0.03f, h, n, a0, a1, true); Vector3 P(int i) { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; return c + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
            for (int i = 0; i <= n; i++) { k.Cyl(frame, P(i), 0.055f, h, 6, false); if (i < n) foreach (float y in new[] { 0.06f, h - 0.06f }) k.Tube(frame, P(i) + Vector3.up * y, P(i + 1) + Vector3.up * y, 0.06f, 5, false); }
        }

        /// The ball: 171 metres up on round shafts and a core, a cage of steel triangles with a light at every joint. You can see into
        /// the lobby and the deck, and the elevator goes up between them in the open air.
        IEnumerator TxReunionSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); var c = V(West.BallX, 0, West.BallZ); var conc = Sf("concrete", "#D5CFC2"); var steel = Pt("#C9CDD0", 0.65f); var dark = Pt("#3A4146", 0.5f); var glass = Pt("#38505C", 0.85f); k.Ground(Sf("slabs", "#CFC7B8"), r, 0.02f); const float Y = 146, R = 18, F = West.BallFloor;
            k.Cyl(conc, c, 4.6f, Y - 6, 28, false); for (int i = 0; i < 3; i++)
            {
                float a = (i * 120 + 60) * Mathf.Deg2Rad; if (Pace.Long) yield return null; var o = c + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 11; if (i > 0) k.Cyl(conc, o, 2.7f, Y - 5, 22, false);
                float len = i > 0 ? 11 : 8.2f; foreach (float y in new[] { 28f, 62, 96, 126 }) k.Box(conc, c + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * len / 2 + Vector3.up * y, V(len, 1.4f, 1.6f), -a * Mathf.Rad2Deg, 0.5f, true, true); yield return null;
            }
            // The elevator's shaft: four thin posts and a frame every ten metres, glass where you walk past it.
            {
                const float H = West.LiftHalf + 0.08f; var l = V(West.LiftX, 0, West.LiftZ); Vector3 C(int i, float y) => l + V(i == 0 || i == 3 ? -H : H, y, i < 2 ? -H : H);
                for (int i = 0; i < 4; i++) { k.Box(steel, (C(i, 0) + C(i, Y + 4.4f)) / 2, V(0.16f, Y + 4.4f, 0.16f)); for (float y = 10; y < Y - 8; y += 10) k.Tube(steel, C(i, y), C((i + 1) % 4, y), 0.06f, 5, false); k.Tube(steel, C(i, 6.2f), C((i + 1) % 4, 6.2f), 0.09f, 6, false); }
                foreach (var (y, h) in new[] { (0.05f, 5.1f), (F, 3.58f) })
                {
                    for (int i = 1; i < 4; i++) Sheet(k, GarageGlass, C(i, y), C((i + 1) % 4, y), C((i + 1) % 4, y + h), C(i, y + h)); foreach (int e in new[] { -1, 1 }) k.Box(steel, l + V(e * 1.18f, y + 1.25f, -H), V(0.66f, 2.5f, 0.14f), 0, 0.5f, true, true); k.Box(steel, l + V(0, y + 2.72f, -H), V(3.1f, 0.44f, 0.16f), 0, 0.5f, true, true); Sheet(k, GarageGlass, C(0, y + 2.94f), C(1, y + 2.94f), C(1, y + h), C(0, y + h));
                    lit.Box(Shapes.Glow(Shapes.Hex("#FFC46B")), l + V(0, y + 2.72f, -H - 0.1f), V(0.5f, 0.12f, 0.03f), 0, 0.5f, true, true);
                }
            }
            yield return null;
            // The lobby: glass all round, stone underfoot, the ceiling full of little lamps.
            RoundGlass(k, dark, c + V(0, 0.02f, 0), 14, 5.2f, 9, 351, 38); if (Pace.Long) yield return null; HoleDisc(k, Sf("ashlar", "#DDD5C6"), c + V(0, 0.045f, 0), 14, true, false); HoleDisc(k, Pt("#EFE9DD", 0.2f), c + V(0, 5.15f, 0), 14, false); k.Cyl(conc, c + Vector3.up * 5.2f, 15.2f, 1, 40, false); HoleDisc(k, conc, c + Vector3.up * 6.2f, 15.2f, true); HoleDisc(k, conc, c + Vector3.up * 5.2f, 15.2f, false); k.Cyl(Sf("timber", "#8A5E3C"), c, 4.66f, 5.15f, 32, false);
            foreach (int e in new[] { -1, 1 }) { k.Box(dark, c + V(13.9f, 2.6f, e * 2.02f), V(0.36f, 5.2f, 0.52f), 0, 0.5f, true, true); } k.Box(dark, c + V(13.9f, 1.42f, 0), V(0.16f, 2.84f, 0.14f), 0, 0.5f, true, true); if (Pace.Long) yield return null; k.Box(dark, c + V(13.9f, 2.95f, 0), V(0.3f, 0.24f, 3.8f), 0, 0.5f, true, true); Sheet(k, GarageGlass, c + V(13.9f, 3.05f, -1.8f), c + V(13.9f, 3.05f, 1.8f), c + V(13.9f, 5.2f, 1.8f), c + V(13.9f, 5.2f, -1.8f)); k.Box(Sf("weave", "#39424C"), c + V(12.4f, 0.055f, 0), V(2.4f, 0.02f, 3.4f));
            // The leaves of the doors stand open, folded back against the glass.
            foreach (int e in new[] { -1, 1 }) { Sheet(k, GarageGlass, c + V(13.7f, 0.08f, e * 1.78f), c + V(12.2f, 0.08f, e * 1.9f), c + V(12.2f, 2.8f, e * 1.9f), c + V(13.7f, 2.8f, e * 1.78f)); if (Pace.Long) yield return null; k.Tube(steel, c + V(12.35f, 0.7f, e * 1.83f), c + V(12.35f, 1.7f, e * 1.83f), 0.025f, 6); Solids.Add(Rect.MinMaxRect(c.x + 12.15f, c.z + e * 1.84f - 0.07f, c.x + 13.75f, c.z + e * 1.84f + 0.07f)); }
            yield return null;
            // The ball's floors. The two below the deck are closed; the deck is clear glass from knee to ceiling.
            foreach (var (y, rad, h) in new[] { (Y - 9, 13.4f, 3.4f), (Y - 4.6f, 16, 3.6f) }) { k.Cyl(conc, c + Vector3.up * y, rad + 0.5f, 0.8f, 40, false); if (Pace.Long) yield return null; HoleDisc(k, conc, c + Vector3.up * y, rad + 0.5f, false); k.Cyl(glass, c + Vector3.up * (y + 0.8f), rad, h, 40, false); }
            k.Cyl(conc, c + Vector3.up * Y, 16.9f, 0.8f, 40, false); HoleDisc(k, conc, c + Vector3.up * Y, 16.9f, false); HoleDisc(k, Sf("weave", "#39485A"), c + Vector3.up * F, 16.9f, true); RoundGlass(k, steel, c + Vector3.up * F, 16.4f, 3.6f, 0, 360, 36); k.Cyl(conc, c + Vector3.up * (Y + 4.4f), 16.7f, 0.8f, 40); if (Pace.Long) yield return null; HoleDisc(k, Pt("#E9E4DA", 0.2f), c + Vector3.up * (Y + 4.38f), 16.7f, false, false); k.Cyl(Sf("timber", "#7A4F32"), c + Vector3.up * (Y - 6), 4.66f, 10.4f, 32, false); yield return null;
            var on = new Kit(); var lamp = Shapes.Glow(Shapes.Hex("#FFE7BE")); foreach (var (rad, n) in new[] { (12.6f, 18), (8, 10) }) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var q = c + V(Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad); if (Pace.Long) yield return null; if (West.LiftHole.Contains(new Vector2(q.x, q.z))) continue; on.Dome(lamp, q + Vector3.up * (Y + 4.37f), 0.17f, -0.07f, 10, 2); on.Dome(lamp, q + Vector3.up * 5.14f, 0.2f, -0.08f, 10, 2); } on.Build(root, "Lobby and deck lamps", false, true);
            // The cage, open at the bottom.
            const int U = 18, L = 9; Vector3 G(int i, int j) { float t = Mathf.Lerp(-0.98f, 1.5f, j / (float)L), a = (i + (j % 2) * 0.5f) * Mathf.PI * 2 / U; return c + V(Mathf.Cos(a) * Mathf.Cos(t) * R, Y + Mathf.Sin(t) * R, Mathf.Sin(a) * Mathf.Cos(t) * R); }
            var glow = Shapes.Glow(Shapes.Hex("#FFF0C8")); if (Pace.Long) yield return null; for (int j = 0; j <= L; j++) { for (int i = 0; i < U; i++) { k.Tube(steel, G(i, j), G(i + 1, j), 0.13f, 5, false); if (j < L) { int s = j % 2; k.Tube(steel, G(i, j), G(i + s, j + 1), 0.13f, 5, false); k.Tube(steel, G(i, j), G(i + s - 1, j + 1), 0.13f, 5, false); } var q = G(i, j); lit.Box(glow, q + (q - c - Vector3.up * Y).normalized * 0.25f, V(0.55f, 0.55f, 0.55f), 0, 0.5f, true, true); } if (j % 2 == 1) yield return null; }
            Sign(c + V(15.3f, 5.72f, 0), 90, "REUNION TOWER", "#2B4E6B", 6.4f, 0.8f, root); if (Pace.Long) yield return null; Sign(V(West.LiftX, 3.35f, West.LiftZ - 1.72f), 180, "UP TO THE BALL", "#2B4E6B", 2.6f, 0.42f, root); for (int i = 0; i < 6; i++) { StreetTree(V(r.xMin + 6, 0, r.yMin + 12 + i * 18), i); GlobeLamp(k, V(r.xMax - 5, 0, r.yMin + 10 + i * 20), 4.4f); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 5; i++) { Bench(p, r.xMax - 7, r.yMin + 20 + i * 19, 270); Shrub(p, r.xMin + 9, r.yMin + 21 + i * 18, 0.6f, "4C7D3A", "#F2C23A", i); } }); if (Pace.Long) yield return null;
            // In the lobby: the ticket desk, a model of the tower, ropes to the elevator, plants, somewhere to sit.
            {
                var desk = c + V(9.6f, 0, -4.8f); k.Block(Sf("timber", "#8A5E3C"), desk, V(3.2f, 1, 0.7f)); k.Box(Pt("#EDE8DC", 0.5f), desk + V(0, 1.03f, 0), V(3.4f, 0.06f, 0.9f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(dark, desk + V(e * 0.8f, 1.3f, -0.05f), V(0.5f, 0.34f, 0.04f), 180, 0.5f, true, true); SeatAt(desk + V(e * 0.8f, 0.045f, -0.8f), 0, Rest.Stand); } Sign(desk + V(0, 0.55f, 0.37f), 0, "WELCOME", "#2B4E6B", 1.5f, 0.3f, root); SeatAt(desk + V(0.8f, 0.045f, 0.95f), 180, Rest.Stand); Solids.Add(new Rect(desk.x - 1.7f, desk.z - 0.45f, 3.4f, 0.9f));
                var m = c + V(-5.5f, 0, -8.6f); k.Cyl(Pt("#E9E4DA", 0.4f), m, 1, 0.8f, 24); k.Cyl(steel, m + V(0, 0.8f, 0), 0.07f, 1.5f, 10, false); for (int i = 0; i < 3; i++) { float a = (i * 120 + 60) * Mathf.Deg2Rad; k.Cyl(steel, m + V(Mathf.Cos(a) * 0.17f, 0.8f, Mathf.Sin(a) * 0.17f), 0.04f, 1.5f, 8, false); } k.Dome(steel, m + V(0, 2.35f, 0), 0.28f, 0.28f, 14, 5); k.Dome(steel, m + V(0, 2.35f, 0), 0.28f, -0.24f, 14, 5); SolidRound(new Vector2(m.x, m.z), 0.97f, 0.97f); SeatAt(m + V(0.9f, 0.045f, 1.4f), 215, Rest.Stand); SeatAt(m + V(-0.3f, 0.045f, 1.7f), 175, Rest.Stand);
                foreach (int e in new[] { -1, 1 }) Ropes(k, V(West.LiftX + e * 1.25f, 0.04f, West.LiftZ - 4.1f), V(West.LiftX + e * 1.25f, 0.04f, West.LiftZ - 2.1f)); foreach (var (x, z) in new[] { (11.3f, 4.6f), (-7.5f, 10.2f), (-9.6f, 6.4f) }) Pots(fronts, c + V(x, 0.03f, z), (int)(x * 7 + 99)); var b = c + V(-3.5f, 0.04f, 11.4f); fronts.Details.Add(d => { var p = PenAt(d, Vector3.up * 0.04f); Bench(p, b.x, b.z, 180); }); Solids.Add(new Rect(b.x - 0.9f, b.z - 0.35f, 1.8f, 0.7f)); Talkers(c + V(-4, 0.045f, 8), 3, 40); Talkers(c + V(8.6f, 0.045f, 1.6f), 2, 110);
            }
            var done = Done(k, lit, fronts, "Reunion Tower"); if (Pace.Long) yield return null; while (done.MoveNext()) yield return null;
        }

        /// What you find up in the ball: a rail to lean on, telescopes, names of what you're looking at, benches, a bar with its back to the core.
        IEnumerator TxBallSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(West.TxPlace("Reunion Tower")); var c = V(West.BallX, West.BallFloor, West.BallZ); var steel = Pt("#C9CDD0", 0.7f); var dark = Pt("#23282D", 0.5f); var blue = Pt("#1F4E79", 0.5f); var wood = Sf("timber", "#8A5E3C"); Vector3 At(float deg, float r, float y = 0) => c + V(Mathf.Cos(deg * Mathf.Deg2Rad) * r, y, Mathf.Sin(deg * Mathf.Deg2Rad) * r); if (Pace.Long) yield return null; float Out(float deg) => 90 - deg;
            for (int i = 0; i < 60; i++) { float a = i * 6; k.Tube(steel, At(a, 15.55f, 1.08f), At(a + 6, 15.55f, 1.08f), 0.045f, 7, false); foreach (float y in new[] { 0.35f, 0.72f }) k.Tube(steel, At(a, 15.55f, y), At(a + 6, 15.55f, y), 0.018f, 5, false); if (i % 2 == 0) k.Cyl(steel, At(a, 15.55f), 0.035f, 1.08f, 6, false); if (Pace.Long) yield return null; }
            foreach (var (a, text) in new[] { (0f, "EAST TEXAS"), (88, "STATE FAIR OF TEXAS"), (107, "DOWNTOWN DALLAS"), (126, "UPTOWN"), (144, "THE HIGH FIVE"), (185, "RANCH COUNTRY"), (246, "LONE STAR STADIUM"), (263, "FORT WORTH"), (285, "TRINITY RIVER") }) { var q = At(a, 15.5f, 1.3f); if (Pace.Long) yield return null; k.Box(dark, q + (At(a, 1) - c) * 0.03f, V(2.3f, 0.34f, 0.04f), Out(a), 0.5f, true, true); Sign(q, Out(a) + 180, text, "#1F4E79", 2.2f, 0.26f, root); }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 + 22; if (Mathf.Abs(a - 60) < 14) continue; var q = At(a, 14.6f); var o = (At(a, 1) - c).normalized; k.Cyl(dark, q, 0.2f, 0.06f, 14); k.Cyl(steel, q, 0.055f, 1.25f, 10, false); k.Box(blue, q + Vector3.up * 1.36f, V(0.3f, 0.26f, 0.42f), Out(a), 0.5f, true, true); if (Pace.Long) yield return null; foreach (int e in new[] { -1, 1 }) { var side = V(-o.z, 0, o.x) * e * 0.08f; k.Tube(blue, q + side + Vector3.up * 1.4f - o * 0.3f, q + side + Vector3.up * 1.4f + o * 0.45f, 0.07f, 10, true, 0.085f); } Solids.Add(new Rect(q.x - 0.22f, q.z - 0.22f, 0.44f, 0.44f)); if (i % 3 == 0) SeatAt(q - o * 0.62f, Out(a), Rest.Stand); if (Pace.Long) yield return null;
            }
            foreach (float a in new[] { 5f, 130, 215, 320 }) { var q = At(a, 10.6f); if (Pace.Long) yield return null; float yaw = Out(a); k.Box(wood, q + Vector3.up * 0.44f, V(2.2f, 0.08f, 0.5f), yaw, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(dark, q + Quaternion.Euler(0, yaw, 0) * V(e * 0.85f, 0.2f, 0), V(0.08f, 0.4f, 0.42f), yaw, 0.5f, true, true); bool flat = Mathf.Abs(Mathf.Sin(a * Mathf.Deg2Rad)) > 0.7f; SolidRound(new Vector2(q.x, q.z), flat ? 1.1f : 0.5f, flat ? 0.5f : 1.1f); SeatAt(q + Quaternion.Euler(0, yaw, 0) * V(0.45f, 0.48f, 0.05f), yaw, Rest.Chair); }
            yield return null;
            // The bar: a bent counter round the back of the core, bottles lit from behind, stools.
            var glow = Shapes.Glow(Shapes.Hex("#FFB765")); if (Pace.Long) yield return null; string[] hue = { "#3E7A4E", "#A8432F", "#D9A441", "#2F5A8C", "#E9E4DA" }; for (int i = 0; i < 6; i++) { float a = 153 + i * 10.8f; var q = At(a, 7.1f); k.Box(wood, q + Vector3.up * 0.52f, V(1.42f, 1.04f, 0.55f), Out(a), 0.5f, true, true); k.Box(Pt("#EDE8DC", 0.6f), q + Vector3.up * 1.07f, V(1.5f, 0.06f, 0.75f), Out(a), 0.5f, true, true); Solids.Add(new Rect(q.x - 0.5f, q.z - 0.72f, 1, 1.44f)); var s = At(a, 8.15f); k.Cyl(steel, s, 0.04f, 0.68f, 8, false); if (Pace.Long) yield return null; k.Cyl(blue, s + Vector3.up * 0.68f, 0.2f, 0.07f, 14); if (Pace.Long) yield return null; }
            for (int i = 0; i < 2; i++) { lit.Ring(glow, c + Vector3.up * (1.35f + i * 0.5f), 4.71f, 0.05f, 12, 156, 204); for (int j = 0; j < 16; j++) { var q = At(157 + j * 3, 4.83f, 1.42f + i * 0.5f); k.Cyl(Pt(hue[(i + j * 3) % 5], 0.8f), q, 0.045f, 0.22f, 8); k.Cyl(Pt(hue[(i + j * 3) % 5], 0.8f), q + Vector3.up * 0.22f, 0.018f, 0.09f, 6); } } k.Ring(dark, c + Vector3.up * 2.5f, 4.72f, 0.5f, 12, 156, 204); if (Pace.Long) yield return null;
            Sign(At(180, 4.8f, 2.75f), 270, "SKY BAR", "#1F4E79", 2.4f, 0.4f, root); SeatAt(At(172, 5.9f), 270, Rest.Stand); SeatAt(At(190, 5.9f), 270, Rest.Stand); foreach (float a in new[] { 153.5f, 175, 197 }) SeatAt(At(a, 8.15f, 0.74f), Out(a) + 180, Rest.Chair);
            // A picture wall on the street side, and everybody else who came up today.
            string[] shots = { "#2B4E6B", "#B5782F", "#7A2E22", "#2F5A45" }; if (Pace.Long) yield return null; for (int i = 0; i < 4; i++) { float a = -66 + i * 30; if (a > 10) a += 76; k.Box(Pt("#EDE8DC", 0.3f), At(a, 4.72f, 1.75f), V(1.9f, 1.3f, 0.06f), Out(a), 0.5f, true, true); k.Box(Pt(shots[i], 0.4f), At(a, 4.76f, 1.75f), V(1.7f, 1.1f, 0.06f), Out(a), 0.5f, true, true); for (int j = 0; j < 5; j++) k.Box(Pt("#F0C98A", 0.4f), At(a, 4.8f, 1.38f + j % 3 * 0.1f) + Quaternion.Euler(0, Out(a), 0) * V(-0.6f + j * 0.3f, 0, 0), V(0.18f, 0.35f + j % 3 * 0.2f, 0.03f), Out(a), 0.5f, true, true); }
            foreach (float a in new[] { 12f, 16, 82, 104, 108, 150, 200, 232, 262, 266, 292, 334 }) SeatAt(At(a, 14.75f), Out(a) + (a % 8 == 0 ? 24 : -8), Rest.Stand); if (Pace.Long) yield return null; Talkers(At(20, 7.4f), 4, 60); Talkers(At(262, 9), 3, 10); Talkers(At(300, 12), 2, 200); foreach (float a in new[] { 110f, 246, 345 }) Pots(fronts, At(a, 6.2f), (int)a);
            var done = DoneInside(k, lit, fronts, "Reunion deck"); while (done.MoveNext()) yield return null;
        }

        /// The cab: clear on three sides, so the city drops away round you. Made by itself, for it's the one thing here that moves.
        public static Transform BallCab(Transform parent, out Transform left, out Transform right)
        {
            var cab = new GameObject("Reunion Tower elevator").transform; cab.SetParent(parent, false); cab.rotation = Quaternion.Euler(0, West.Yaw, 0); const float H = West.LiftHalf - 0.05f; var k = new Kit { Chart = true }; var lit = new Kit(); var steel = Pt("#C9CDD0", 0.7f); var dark = Pt("#2C3238", 0.5f); var wood = Sf("timber", "#8A5E3C");
            k.Box(Sf("weave", "#39485A"), V(0, -0.04f, 0), V(H * 2, 0.08f, H * 2), 0, 0.5f, true, true); k.Box(steel, V(0, 2.68f, 0), V(H * 2, 0.1f, H * 2), 0, 0.5f, true, true); foreach (int x in new[] { -1, 1 }) { foreach (int z in new[] { -1, 1 }) k.Box(steel, V(x * (H - 0.04f), 1.32f, z * (H - 0.04f)), V(0.08f, 2.64f, 0.08f), 0, 0.5f, true, true); Sheet(k, GarageGlass, V(x * H, 0, -H), V(x * H, 0, H), V(x * H, 2.64f, H), V(x * H, 2.64f, -H)); k.Box(wood, V(x * (H - 0.03f), 0.16f, 0), V(0.05f, 0.32f, H * 2 - 0.16f), 0, 0.5f, true, true); k.Tube(steel, V(x * (H - 0.1f), 0.95f, -H + 0.25f), V(x * (H - 0.1f), 0.95f, H - 0.2f), 0.025f, 7); k.Box(steel, V(x * 1.16f, 1.32f, -H + 0.04f), V(0.56f, 2.64f, 0.08f), 0, 0.5f, true, true); }
            Sheet(k, GarageGlass, V(-H, 0, H), V(H, 0, H), V(H, 2.64f, H), V(-H, 2.64f, H)); k.Box(wood, V(0, 0.16f, H - 0.03f), V(H * 2 - 0.16f, 0.32f, 0.05f), 0, 0.5f, true, true); k.Tube(steel, V(-H + 0.2f, 0.95f, H - 0.1f), V(H - 0.2f, 0.95f, H - 0.1f), 0.025f, 7); k.Box(steel, V(0, 2.56f, -H + 0.04f), V(1.8f, 0.16f, 0.08f), 0, 0.5f, true, true); k.Box(dark, V(1.16f, 1.35f, -H + 0.1f), V(0.24f, 0.6f, 0.03f), 0, 0.5f, true, true); for (int i = 0; i < 2; i++) lit.Box(Shapes.Glow(Shapes.Hex(i == 0 ? "#FFC46B" : "#F4F1EA")), V(1.16f, 1.25f + i * 0.2f, -H + 0.12f), V(0.09f, 0.09f, 0.02f), 0, 0.5f, true, true);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) lit.Dome(Shapes.Glow(Shapes.Hex("#FFE7BE")), V(x * 0.7f, 2.625f, z * 0.7f), 0.12f, -0.05f, 10, 2); k.Build(cab, "Cab", true, true); lit.Build(cab, "Cab lamps", false, true);
            Transform Leaf(int e) { var t = new GameObject("Door").transform; t.SetParent(cab, false); var d = new Kit { Chart = true }; d.Box(steel, V(0, 0.1f, 0), V(0.86f, 0.2f, 0.05f), 0, 0.5f, true, true); d.Box(steel, V(0, 2.4f, 0), V(0.86f, 0.16f, 0.05f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) d.Box(steel, V(s * 0.39f, 1.25f, 0), V(0.08f, 2.2f, 0.05f), 0, 0.5f, true, true); Sheet(d, GarageGlass, V(-0.4f, 0.2f, 0), V(0.4f, 0.2f, 0), V(0.4f, 2.32f, 0), V(-0.4f, 2.32f, 0)); d.Build(t, "Leaf", false, true); t.localPosition = V(e * 0.43f, 0, -H + 0.12f); return t; }
            left = Leaf(-1); right = Leaf(1); return cab;
        }
    }
}
