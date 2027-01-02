using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The rest of the island: the rock castle at Imerovigli, Oia's churches, mills and ruin, the volcano across the water, Pyrgos on its hill, the
    /// black beach at Kamari, vines tied into baskets, and a lighthouse at the end of the road.
    public partial class Santorini
    {
        void OuterRoads()
        {
            Graded(Road("Fira - Airport", Town.WayCountry, 9, true, Smooth(3, 97, -344.2f, 97, -400, 116, -470, 150, -560, 190, -700, 212, -860, 212, -996)), 0, 0);
            { var w = Road("Fira - Kamari", Town.WayCountry, 8, true, Smooth(3, 104.2f, -70, 170, -70, 260, -96, 350, -150, 450, -170, 560, -190, 644, -190)); Graded(w, s => Beach * Ease(Mathf.Clamp01((s - 60) / (w.Len - 80)))); }
            Graded(Road("Fira - Oia", Town.WayCountry, 8, true, Smooth(3, -297, 368.2f, -297, 410, -286, 470, -290, 560, -284, 650, -290, 716)), 0, 0);
            { var w = pyrWay = Road("Pyrgos", Town.WayCountry, 7, true, Smooth(3, 104.2f, 280, 160, 280, 230, 296, 330, 330, 384, 400, 396, 490, 360, 570, 290, 604, 214, 580, 178, 520, 190, 456, 222, 430)); Graded(w, s => Up1(s, w.Len, 30, 10, 26)); }
            Graded(Road("The wine road", Town.WayGravel, 5, true, Smooth(2, 156.4f, -560, 190, -560, 216, -548, 232, -524)), 0, 0);
            Graded(Road("Akrotiri", Town.WayGravel, 5, true, Smooth(3, 207.8f, -880, 120, -872, -60, -850, -220, -858, -340, -846, -362, -846)), 0, 0);
            Paint("#8E9660", 236, -540, 380, -430, 1);
        }
        Abroad.Way pyrWay;
        void OuterSights()
        {
            L.Spots.Add(("Skaros rock", P(-464, -16, 300), -90)); Sight("Ammoudi harbor", -476, 640, 90); Sight("The volcano", -688, -110, -90); Sight("The crater", -752, -96, -90); Sight("Pyrgos", 280, 480, 0); Sight("Kamari black beach", 740, -180, 90); Sight("The winery", 240, -500, 90); Sight("Akrotiri lighthouse", -366, -838, -90); Sight("The mills of Oia", -371, 690, 0);
        }

        IEnumerator Outer()
        {
            yield return Skaros(); yield return Oia(); yield return Volcano(); yield return Pyrgos(); yield return Kamari(); yield return Winery(); Lighthouse(); yield return null; yield return Country();
            Beyond("Thirasia", 1900, 84, (x, z) => { float r = Rough(x * 1.4f + 90, z * 1.4f); if (x < -1000) { float d = new Vector2((x + 1720) / 260, (z - 260) / 560).magnitude; if (d < 1) return Low - 3 + (52 + 26 * r) * Soft(1, 0.8f, d); return Low - 3; } if (z < -1400) { float d = new Vector2((x - 100) / 900, (z + 1500) / 420).magnitude; return d < 1 ? Mathf.Lerp(Low - 3, 14 + 26 * r, Soft(1, 0.5f, d)) : Low - 3; } return Low - 3; }, (x, z, y, sl) => y < Low + 0.4f ? water : x < -150 && z > 780 ? (y < -20 ? lava : ashD) : sl > 0.45f ? Rough(x * 6, z * 6) > 0 ? rock : ashD : straw);
        }

        IEnumerator Skaros()
        {
            // A plug of lava with a castle on it, until the castle fell in the sea; a ridge of the same leads out to it.
            const float X = -478, Z = 300; Crag(X, Z, 11, 11, -16, 15, 3); foreach (int e in new[] { -1, 1 }) for (float x = -466; x < -400; x += 4) { var kr = K(x, Z + e * 4); float Top(float q) => q > -410 ? -0.4f : q < -432 ? -16.4f : Mathf.Lerp(-16.4f, -0.4f, (q + 432) / 22); Vector3 V(float q, int j) { float t = j / 10f, y0 = Top(q); return P(q, Mathf.Lerp(y0, Low - 2, t), Z + e * (1.4f + 15 * Mathf.Pow(t, 1.2f) + (Mathf.Sin(q * 0.4f + t * 5 + e) + 0.8f * Mathf.Sin(q * 0.9f - t * 8)) * Soft(0, 0.2f, t))); } for (int j = 0; j < 10; j++) { var m = Band(x * 1.3f, 6 + j * 4.4f); if (e < 0) kr.Face(m, V(x, j + 1), V(x, j), V(x + 4, j), V(x + 4, j + 1), Vector2.one * 0.12f); else kr.Face(m, V(x + 4, j + 1), V(x + 4, j), V(x, j), V(x, j + 1), Vector2.one * 0.12f); } } yield return null;
            var top = new List<Vector2>(); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; top.Add(new Vector2(X + Mathf.Cos(a) * 11, Z + Mathf.Sin(a) * 11)); } var k = K(X, Z); Lid(k, ashG, top, -16); Outline(k, rock, top.ToArray(), Low, -16); for (int i = 0; i < 14; i++) { if (i is 0 or 13) continue; var a = top[i]; var b = top[(i + 1) % 14]; var m = (a + b) / 2; float len = (b - a).magnitude, yaw = -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg; k.Box(stone, P(m.x, -15.4f + i % 3 * 0.2f, m.y), new Vector3(len + 0.1f, 1.6f + i % 3 * 0.4f, 0.6f), yaw, 0.4f, true, true); SolidShape(new[] { a, b, b * 0.95f + new Vector2(X, Z) * 0.05f, a * 0.95f + new Vector2(X, Z) * 0.05f }, 0.5f); }
            { var d = new Abroad.Deck { Name = "Skaros", Half = 11, Fill = true, Shape = top.ConvertAll(q => new Vector2(OX + q.x, OZ + q.y)) }; d.P.Add(P(X - 11, -16, Z)); d.P.Add(P(X + 11, -16, Z)); L.Decks.Add(d.Close()); }
            Steps("Skaros path", 1.5f, ashG, 5, -398.6f, 0, Z, -410, 0, Z, -432, -16, Z, -467.4f, -16, Z); foreach (var (x, z, h) in new[] { (-484f, 304f, 3.2f), (-480, 292, 1.8f), (-474, 306, 1.4f) }) { k.Box(stone, P(x, -16 + h / 2, z), new Vector3(3.4f, h, 0.8f), x * 7 % 60, 0.4f, true, true); SolidPoly(x, z, 1.2f, 8, 0); } Someone(-486, -15.97f, 298, 270); yield return null;
        }

        /// Oia: three blue domes everybody has seen before they get here, four mills, and a ruin with the best seats for the sunset.
        IEnumerator Oia()
        {
            foreach (var (x, z, w, d, h, n) in new[] { (-383.4f, 508f, 3.6f, 9f, 4f, 3), (-383.4f, 530, 2.8f, 7, 3.4f, 1), (-383.4f, 574, 4.4f, 11, 4.8f, 3) }) Chapel(x, 0, z, 90, w, d, h, true, n); yield return null;
            { var s = At(-383.4f, 204, 90); Chapel(-383.4f, 0, 204, 90, 3.8f, 10, 4.4f, true, 3); } foreach (var (x, z, yaw) in new[] { (-371f, 700f, 200f), (-371, 676, 260), (-340, 722, 170), (-378, 408, 270) }) Mill(x, 0, z, yaw); yield return null;
            // The castle: what an earthquake left, with steps up to the last floor that's still there.
            const float X = -378, Z = 762; K(X, Z).Ground(flag, L.R(-399, 738, -356, 788), 0.018f, 0.4f); var k = K(X, Z); B(k, stone, X - 12, X + 12, -0.5f, 4, Z - 8, Z + 14); Solid(X - 12, Z - 8, X + 12, Z + 14); var deck = High(X - 12, Z - 8, X + 12, Z + 14, 4, 0); Rooftops.Flights(new List<Vector3> { P(X + 14.4f, 0, Z - 7), P(X + 14.4f, 4, Z + 1), P(X + 11, 4, Z + 1) }, null, deck, L.Tile(P(X, 0, Z)).gameObject);
            for (int j = 0; j < 20; j++) { float t = (j + 0.5f) / 20; B(k, stone, X + 13.1f, X + 15.7f, -0.3f, 4 * (j + 1) / 20f, Z - 7 + j * 0.4f, Z - 6.58f + j * 0.4f, false); } B(k, stone, X + 12, X + 15.7f, -0.3f, 4, Z + 1, Z + 2.6f); Solid(X + 13.1f, Z - 6.4f, X + 15.7f, Z + 2.6f);
            { int i = 0; foreach (var (x0, z0, x1, z1) in new[] { (X - 12f, Z - 8f, X + 12f, Z - 7.4f), (X - 12, Z - 7.4f, X - 11.4f, Z + 14), (X - 11.4f, Z + 13.4f, X + 12, Z + 14), (X + 11.4f, Z + 3.4f, X + 12, Z + 13.4f), (X + 11.4f, Z - 7.4f, X + 12, Z - 0.6f) }) { bool ew = x1 - x0 > z1 - z0; float len = ew ? x1 - x0 : z1 - z0; int n = Mathf.RoundToInt(len / 2); for (int j = 0; j < n; j++, i++) { float a = j * len / n, b = (j + 1) * len / n, h = 1 + (i * 7 % 5) * 0.12f + (x0 > X ? i * 3 % 4 * 0.7f : 0); B(k, stone, ew ? x0 + a : x0, ew ? x0 + b : x1, 4, 4 + h, ew ? z0 : z0 + a, ew ? z1 : z0 + b); } Rooftops.Block(deck, OX + (x0 + x1) / 2, OZ + (z0 + z1) / 2, x1 - x0, z1 - z0); } }
            { B(k, stone, X + 2, X + 9, 4, 9.4f, Z + 6, Z + 11); Rooftops.Block(deck, OX + X + 5.5f, OZ + Z + 8.5f, 7.6f, 5.6f); var s = SiteAt(X + 5.5f, 4, Z + 6, 0); Opening(k, s, 0, 2, 1.4f, 2.2f, true, pale, dark, 0.3f); Greek(k, P(X + 5.5f, 13.4f, Z + 8.5f), 260, 2); k.Cyl(steel, P(X + 5.5f, 9.4f, Z + 8.5f), 0.05f, 4.2f, 6); } built.Add(Rect.MinMaxRect(-400, 736, -356, 792)); foreach (var (x, z) in new[] { (X - 10f, Z - 4f), (X - 10.4f, Z), (X - 9.8f, Z + 5), (X - 10.4f, Z + 9), (X - 6, Z - 6) }) Someone(x, 4.02f, z, 270); yield return null;
        }

        // ---------- Nea Kameni ----------

        IEnumerator Volcano()
        {
            var r = new System.Random(12); bool Isl(float x, float z) { foreach (var q in Isle) if (q.Contains(new Vector2(x, z))) return true; return false; } for (float x = Vol.xMin; x < Vol.xMax; x += 8) for (float z = Vol.yMin; z < Vol.yMax; z += 8) { if (!Isl(x + 4, z + 4)) continue; foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { if (Isl(x + 4 + dx * 8, z + 4 + dz * 8)) continue; float ex = x + 4 + dx * 4, ez = z + 4 + dz * 4; if (dx > 0 && ex > Vol.xMax - 1 && z > -135 && z < -105) continue; for (int i = 0; i < 2; i++) { float o = i * 4 - 2; K(ex, ez).Dome((int)(ex + ez + i) % 4 == 0 ? lavaR : lava, P(ex + (dx == 0 ? o : 0), Low - 1.6f, ez + (dx == 0 ? 0 : o)), 2.9f + (float)r.NextDouble(), 3.4f + (float)r.NextDouble() * 1.4f, 8, 3); } if (dx != 0) Solid(ex - 0.8f, z, ex + 0.8f, z + 8); else Solid(x, ez - 0.8f, x + 8, ez + 0.8f); } } yield return null;
            Raise = Quay; try { Kerb(Vol.xMax, -136, Vol.xMax, -104); } finally { Raise = 0; } K(-690, -120).Ground(flag, L.R(-697, -136, -680, -104), Quay + 0.02f, 0.4f);
            // Blocks of lava the size of vans, and a path of posts round and up to the crater.
            for (int i = 0; i < 90; i++) { float a = (float)r.NextDouble() * Mathf.PI * 2, d = 46 + (float)r.NextDouble() * 62, x = VX + Mathf.Cos(a) * d, z = VZ + Mathf.Sin(a) * d * 1.02f, rr = 0.7f + (float)r.NextDouble() * 1.5f; if (OnPath(x, z, 4 + rr) || x > -704 && z < -98 && z > -142 || x < Vol.xMin + 5 || x > Vol.xMax - 5 || z < Vol.yMin + 5 || z > Vol.yMax - 5) continue; K(x, z).Box(i % 3 == 0 ? lavaR : lava, G(x, z) + Vector3.up * rr * 0.35f, new Vector3(rr * 1.7f, rr * 1.5f, rr * 1.4f), Quaternion.Euler(i * 31 % 40 - 20, i * 57, i * 17 % 30 - 15), Vector2.one * 0.3f, true, true); SolidPoly(x, z, rr * 0.7f, 7, 0); if (i % 30 == 29) yield return null; }
            { Vector2 last = Path(0); for (int i = 0; i <= 60; i++) { var p = Path(i / 60f); var dir = (Path(i / 60f + 0.01f) - Path(i / 60f - 0.01f)).normalized; var o = new Vector2(dir.y, -dir.x) * 2.2f; foreach (int e in new[] { -1, 1 }) { var a = p + o * e; var k = K(a.x, a.y); k.Dome(e < 0 ? ashG : pumice, G(a.x, a.y) - Vector3.up * 0.06f, 0.34f, 0.4f, 7, 3); } last = p; } }
            foreach (var (x, z) in Vents0) { var k = K(x, z); k.Disc(sulfur, G(x, z) + Vector3.up * 0.05f, 0.9f, 10); for (int i = 0; i < 7; i++) { float a = i * 0.9f; k.Dome(i % 2 == 0 ? sulfur : ashG, G(x + Mathf.Cos(a) * 0.9f, z + Mathf.Sin(a) * 0.9f) - Vector3.up * 0.1f, 0.4f, 0.4f, 6, 3); } }
            { var s = At(-694, -140, 0); var k = K(-694, -140); s.Box(k, oak, -1.6f, 1.6f, 1, 2.2f, 0, 0.1f); foreach (int e in new[] { -1, 1 }) s.Box(k, oak, e * 1.4f - 0.07f, e * 1.4f + 0.07f, 0, 1, 0, 0.1f); s.Solid(-1.6f, 1.6f, -0.1f, 0.2f); On(s, 0, 1.8f, -0.02f, "ΝΕΑ ΚΑΜΕΝΗ 1950", "#F4F1E8", 2.6f, 0.3f); On(s, 0, 1.35f, -0.02f, "ACTIVE", "#F2C230", 1.4f, 0.26f); } Someone(-760, Quay + Cone(-760, -96) + 0.02f, -96, 270); Someone(-690, Quay + 0.03f, -128, 90); yield return null;
        }
        /// From the landing, once and a half round and up onto the crater's rim.
        static Vector2 Path(float t) { t = Mathf.Clamp(t, -0.02f, 1.02f); float a = Mathf.Lerp(-0.22f, -Mathf.PI * 2.0f, Mathf.Max(0, t - 0.08f) / 0.92f), d = t < 0.08f ? Mathf.Lerp(104, 88, t / 0.08f) : Mathf.Lerp(88, 36, (t - 0.08f) / 0.92f); return new Vector2(VX + Mathf.Cos(a) * d, VZ + Mathf.Sin(a) * d); }
        static bool OnPath(float x, float z, float near) { for (int i = 0; i <= 80; i++) if ((Path(i / 80f) - new Vector2(x, z)).sqrMagnitude < near * near) return true; return false; }
        static readonly (float x, float z)[] Vents0 = { (-790, -92), (-802, -104), (-798, -84), (-783, -103), (-762, -84), (-808, -92) };
        /// Where the ground steams (world).
        public static readonly List<(Vector3 at, float size)> Vents = new List<(Vector3, float)>();

        // ---------- Pyrgos ----------

        IEnumerator Pyrgos()
        {
            const float X = 280, Z = 500; for (float x = 252; x < 307; x += 28) K(x + 14, Z).Ground(flag, L.R(x, 472, x + 28, 528), Pyr + 0.014f, 0.4f); Chapel(X, Pyr, 502, 0, 4.6f, 13, 5, true, 3); built.Add(Rect.MinMaxRect(250, 470, 310, 530)); { var d = Mass(256, 508, 268, 524, Pyr, 5, whiteA, blueA, 1, 15, 4.4f, true, true); Ladder(268.02f, 516, 90, 5, d, 1.6f, Pyr); var e = Mass(292, 508, 304, 524, Pyr, 8, stone, whiteA, 2, 15, 4.4f, true, true); Ladder(291.98f, 516, -90, 8, e, 1.6f, Pyr); } Raise = Pyr; try { Cafes(262, 482, 298, 482, 4, "#2B6FB4"); } finally { Raise = 0; } Trees(Town.EuroPlant.Cypress, 9, 256, 502, 304, 502); Lamps(258, 476, 302, 476, 3); Benches(270, 474, 290, 474, 2, 0); Someone(284, Pyr + 0.03f, 490, 180); for (int i = 0; i < 3; i++) Cat(262 + i * 12, Pyr + 0.03f, 494, i * 90, i); yield return null;
            // Rings of cubes down the hill, doors to the outside.
            int n = 0; for (int ring = 0; ring < 3; ring++) { float rr = 46 + ring * 17; int c = Mathf.RoundToInt(rr * 0.42f); for (int i = 0; i < c; i++) { n++; float a = (i + ring * 0.4f) * 2 * Mathf.PI / c, x = X + Mathf.Cos(a) * rr, z = Z + Mathf.Sin(a) * rr, w = 3.8f + n % 3 * 0.4f, d = 3.8f + n % 4 * 0.35f; if (NearWay(x, z, 9.5f) || Built(x, z)) continue; float g = Mathf.Repeat(a * Mathf.Rad2Deg + 45, 360); int door = g < 90 ? 1 : g < 180 ? 2 : g < 270 ? 3 : 0; Cube(x, z, w, d, 3.4f + n % 3 * 0.8f, door, 1300 + n, n % 7 == 0 ? cream : null); if (n % 5 == 0) yield return null; } }
        }

        // ---------- Kamari ----------

        public static readonly Vector3 BeachBar = S3(722, Beach, -300);
        IEnumerator Kamari()
        {
            const float A = -400, B1 = 40; float y0 = Beach; string[] cloth = { "#F4F1E8", "#2B6FB4", "#F2C230", "#D98E7A" }; { var d = new Abroad.Deck { Name = "Kamari", Beach = true, Half = (B1 - A) / 2 }; d.P.Add(P(799, y0, (A + B1) / 2)); d.P.Add(P(809, Low + 0.5f, (A + B1) / 2)); d.P.Add(P(816.6f, Low - 0.26f, (A + B1) / 2)); L.Decks.Add(d.Close()); }
            for (float z = A; z < B1 - 0.1f; z += 20) { float e = Mathf.Min(B1, z + 20), m = (z + e) / 2; K(676, m).Ground(asph, L.R(656, z, 664, e), y0 + 0.02f, 0.25f); K(690, m).Ground(flag, L.R(664, z, 720, e), y0 + 0.016f, 0.4f); K(760, m).Ground(sand, L.R(720, z, 800, e), y0 + 0.014f, 0.2f); var k = K(806, m); B(k, whiteA, 719.8f, 720.2f, y0, y0 + 0.2f, z, e); k.Face(sand, P(800, y0, z), P(800, y0, e), P(809, Low + 0.5f, e), P(809, Low + 0.5f, z), Vector2.one * 0.2f); k.Face(wet, P(809, Low + 0.5f, z), P(809, Low + 0.5f, e), P(824, Low - 1, e), P(824, Low - 1, z), Vector2.one * 0.2f); k.Face(white, P(813.4f, Low + 0.12f, z), P(813.4f, Low + 0.12f, e), P(814.4f, Low + 0.02f, e), P(814.4f, Low + 0.02f, z), Vector2.one); }
            for (float z = A; z < B1 - 0.1f; z += 4) { float e = z + 4, y = Low + 0.05f, x = 815.6f; var k = K(x, z + 2); k.Cyl(white, P(x, y - 0.6f, z), 0.07f, 1.6f, 6); k.Cyl(blueA, P(x, y + 0.7f, z), 0.075f, 0.16f, 6); foreach (float h in new[] { 0.35f, 0.85f }) k.Tube(cream, P(x, y + h, z), P(x, y + h, e), 0.03f, 4, false); Solid(x - 0.15f, z, x + 0.15f, e); }
            foreach (float z in new[] { A - 1.2f, B1 + 1.2f }) { for (int i = 0; i < 27; i++) { float x = 798 + i * 0.75f; K(x, z).Dome(lava, P(x, Mathf.Lerp(y0 - 0.4f, Low - 0.6f, i / 23f), z + Mathf.Sin(i * 2.1f) * 0.4f), 1.1f + i % 3 * 0.25f, 1.6f + i % 4 * 0.3f, 7, 3); } Solid(798, z - 1.2f, 818, z + 1.2f); } yield return null;
            // The rest of the shore is rock.
            for (float z = -600; z < 791; z += 8) { if (z >= A - 8 && z < B1) continue; float h = Height(799.8f, z + 4); var k = K(799, z + 4); B(k, lava, 799.4f, 800.8f, Low - 1.4f, h + 0.05f, z, z + 8); for (int i = 0; i < 2; i++) k.Dome(i == 0 ? lava : ashD, P(800.6f + i, Low - 1, z + 2 + i * 4), 1.5f + (z * 7 + i) % 3 * 0.2f, h - Low + 1.6f + Mathf.Abs(z * 3) % 4 * 0.12f, 7, 3); Solid(799.4f, z, 800.8f, z + 8); } for (float x = 800; x < 999; x += 8) { float h = Height(x + 4, -600.2f); B(K(x + 4, -601), lava, x, x + 8, Low - 1.4f, h + 0.05f, -600.7f, -599.3f); Solid(x, -600.7f, x + 8, -599.3f); } yield return null;
            Raise = y0; try
            {
                int n = 0; for (float z = A + 14; z < B1 - 8; z += 9) for (int r = 0; r < 4; r++) { n++; if (n * 7 % 9 == 0 || z > -316 && z < -284 && r == 0) continue; float x = 740 + r * 13; string c = cloth[(n + r) % 4]; Town.EuroThing(L, P(x, 0, z), 2.4f, 3, (k, p) => { k.Tube(teak, p, p + Vector3.up * 2.4f, 0.05f, 6); k.Cyl(straw2, p + Vector3.up * 2.05f, 1.6f, 0.6f, 14, false, 0.5f, 0.06f); foreach (int e in new[] { -1, 1 }) { var o = p + new Vector3(0, 0.24f, e * 1.05f); k.Box(teak, o, new Vector3(1.9f, 0.08f, 0.7f), 0, 1, true, true); k.Box(M(c, 0.05f), o + Vector3.up * 0.09f + Vector3.right * 0.3f, new Vector3(1.2f, 0.1f, 0.62f), 0, 1); k.Box(M(c, 0.05f), o + new Vector3(-0.8f, 0.3f, 0), new Vector3(0.1f, 0.5f, 0.62f), 0, 1); } }); Solid(x - 0.1f, z - 0.1f, x + 0.1f, z + 0.1f); if (n % 5 == 0) Someone(x - 1, 0.02f, z + 2, 90, true); } yield return null;
                // The bar on the sand.
                { var d = Mass(700, -310, 712, -290, 0, 3.8f, whiteA, teak, 1, 7, 4, false, false); Ladder(699.98f, -300, -90, 3.8f, d); var s = new Site(L, P(712, 0, -300), -90); var k = K(713, -300); On(s, 0, 3.2f, -0.35f, "ΜΑΥΡΗ ΑΜΜΟΣ", "#2B6FB4", 7, 0.8f); K(722, -300).Ground(planks2, L.R(712, -317, 734, -283), 0.05f + y0, 0.4f); s.Box(k, teak, -6, 6, 0.05f, 1.1f, -1.6f, -0.9f); s.Box(k, whiteA, -6.1f, 6.1f, 1.1f, 1.18f, -1.7f, -0.8f); s.Solid(-6, 6, -1.6f, -0.9f); for (int i = 0; i < 6; i++) foreach (float x in new[] { 713f, 733 }) { float z = -316 + i * 6.4f; k.Cyl(teak, P(x, 0, z), 0.09f, 3.3f, 7); SolidPoly(x, z, 0.12f, 5, 0); } for (int i = 0; i < 34; i++) B(k, teak, 712, 734, 3.3f, 3.42f, -317 + i, -316.86f + i, true); for (int i = 0; i < 5; i++) { var c = s.W(-5 + i * 2.5f, 0, -2.4f) - P(0, 0, 0); k.Cyl(teak, P(c.x, 0.05f, c.z), 0.18f, 0.7f, 8); SolidPoly(c.x, c.z, 0.2f, 6, 0); } }
                Cafes(710, -276, 710, -120, 10, "#F4F1E8"); Cafes(710, -100, 710, 20, 7, "#2B6FB4"); for (int i = 0; i < 12; i++) Town.EuroLamp(L, P(718, 0, -390 + i * 36), 1, 90); foreach (var (x, z, y) in new[] { (730f, -200f, 90f), (736, -80, 90), (728, 0, 90), (690, -360, 0) }) Someone(x, 0.03f, z, y); { var k = K(790, -240); Town.EuroRowboat(k, P(792, 0.1f, -240), 80, "#2B6FB4"); Town.EuroRowboat(k, P(792, 0.1f, -60), 100, "#C8462E"); Solid(789.6f, -241, 794.4f, -239); Solid(789.6f, -61, 794.4f, -59); }
            }
            finally { Raise = 0; }
            yield return null; for (int i = 0; i < 17; i++) { float z = -392 + i * 25; if (z > -322 && z < -280) continue; House(676, z, 694, z + 21, "santorini", 2 + i % 2, 9800 + i, 12, i % 5, true); if (i % 5 == 4) yield return null; }
            Trees(Town.EuroPlant.Date, 8, 716, -380, 716, -340, 716, -250, 716, -210, 716, -150, 716, -40, 716, 10); Stroll(715, -270, 715, 30); Stroll(715, -330, 715, -396); Stroll(736, -270, 736, 20); foreach (var (z, k2) in new[] { (-360f, 1), (-330, 3), (-60, 2), (-20, 5) }) Town.EuroCar(L, P(666, y0, z), 0, k2);
        }

        // ---------- Wine ----------

        IEnumerator Winery()
        {
            { var d = Mass(244, -528, 272, -508, 0, 5.4f, whiteA, blueA, 1, 15, 4.6f, true, true); Ladder(272.02f, -518, 90, 5.4f, d); var c = Mass(244, -506, 258, -470, 0, 4.4f, stone, whiteA, 1, 15, 4.6f, true, true); Ladder(251, -469.98f, 0, 4.4f, c); var s = At(258, -528, 0); On(s, 0, 4.7f, -0.12f, "ΚΤΗΜΑ ΑΣΥΡΤΙΚΟ", "#6E1F2A", 10, 1); K(252, -536).Ground(flag, L.R(234, -548, 278, -528), 0.014f, 0.4f); K(268, -489).Ground(flag, L.R(258, -508, 284, -466), 0.014f, 0.4f); }
            var k = K(262, -536); for (int i = 0; i < 9; i++) { float x = 262 + i % 5 * 1.5f, z = -531.4f + (i > 4 ? -1.5f : 0); k.Cyl(oak, P(x, 0, z), 0.55f, 1.2f, 12, true, 0.5f, 0.55f); foreach (float h in new[] { 0.2f, 0.9f }) k.Cyl(iron, P(x, h, z), 0.575f, 0.07f, 12, false); SolidPoly(x, z, 0.6f, 8, 0); } Cafes(266, -500, 266, -476, 3, "#6E1F2A"); Cafes(276, -500, 276, -476, 3, "#F4F1E8"); Vault(k, whiteA, At(238, -524, 90), -3, 3, 3, 1.6f, -4, 0); yield return null;
            // Each vine is wound into a basket on the ground, so the wind goes over it and the grapes grow inside.
            var leaf = M("#6E8A3E", 0.05f); int made = 0; for (int r = 0; r < 22; r++) for (int c = 0; c < 9; c++) { float x = 292 + c * 4.4f + r % 2 * 2.2f, z = -536 + r * 4.6f, y = Height(x, z); if (NearWay(x, z, 5)) continue; var q = K(x, z); for (int i = 0; i < 7; i++) { float a = i * 0.9f; q.Dome(i % 3 == 0 ? pine : leaf, P(x + Mathf.Cos(a) * 0.55f, y - 0.1f, z + Mathf.Sin(a) * 0.55f), 0.32f, 0.5f, 6, 2); } if (++made % 60 == 0) yield return null; }
        }

        void Lighthouse()
        {
            const float X = -380, Z = -838; var k = K(X, Z); K(X, Z).Ground(flag, L.R(-396, -856, -362, -822), 0.02f, 0.4f); k.Cyl(whiteA, P(X, 0, Z), 2.6f, 12, 20, true, 0.5f, 2.1f); SolidPoly(X, Z, 2.7f, 12, 0); k.Cyl(whiteA, P(X, 12, Z), 2.9f, 0.4f, 20); Eave(k, whiteA, P(X, 12.02f, Z), 2.1f, 2.9f, 20, 0.3f); Town.EuroRailing(L, iron, P(X - 2.6f, 12.4f, Z - 2), P(X + 2.6f, 12.4f, Z - 2), 1); k.Cyl(glassB, P(X, 12.4f, Z), 1.3f, 2, 12); k.Cyl(warm, P(X, 12.6f, Z), 0.4f, 1.4f, 8); k.Dome(blueA, P(X, 14.4f, Z), 1.5f, 1.1f, 14, 5); Opening(k, At(X, Z - 2.55f, 0), 0, 0.02f, 1, 2.1f, true, whiteA, blueA, 0.1f); { var d = Mass(-374, -834, -364, -824, 0, 4, whiteA, blueA, 1, 15, 4, true, true); Ladder(-363.98f, -829, 90, 4, d); } Benches(-392, -852, -392, -828, 3, -90); Someone(-390, 0.03f, -846, 270); built.Add(Rect.MinMaxRect(-398, -858, -360, -820));
        }

        /// Dry walls, olive trees with a lean, chapels nobody can remember building.
        IEnumerator Country()
        {
            var r = new System.Random(31); int n = 0; for (int i = 0; i < 300 && n < 150; i++) { float x = Mathf.Lerp(-380, 760, (float)r.NextDouble()), z = Mathf.Lerp(-860, 770, (float)r.NextDouble()); if (City.Contains(new Vector2(x, z)) || x > -330 && x < 130 && z > -370 && z < 390 || x < -280 && z > -250 || NearWay(x, z, 10) || OnPad(x, z, 8) || Built(x, z) || x > 230 && x < 400 && z > -560 && z < -420 || x > 640 && z > -440 && z < 80 || (x - 280) * (x - 280) + (z - 500) * (z - 500) < 9000) continue; n++; if (n % 11 == 0) { Chapel(x, Height(x, z), z, n * 90, 2.4f, 6, 3, n % 2 == 0, 1); built.Add(Rect.MinMaxRect(x - 8, z - 8, x + 8, z + 8)); } else Trees(n % 3 == 0 ? Town.EuroPlant.Bush : n % 5 == 0 ? Town.EuroPlant.Cypress : Town.EuroPlant.Olive, n % 3 == 0 ? 2 : 5, x, z); if (n % 20 == 0) yield return null; }
        }

        // ---------- The doors, the nights ----------

        protected override void Spots()
        {
            Vents.Clear(); foreach (var (x, z) in Vents0) Vents.Add((G(x, z) + Vector3.up * 0.2f, 1.2f));
            Counter("gyros", -160, -156, "ΛΑΚΗΣ ΣΟΥΒΛΑΚΙ", "#F4F1E8", "#2B6FB4"); Counter("koulouri", 30, -66, "ΦΟΥΡΝΟΣ ΕΡΩΤΑΣ", "#F6E8C8", "#7A4A24"); Counter("santo", -60, 16, "ΤΑ ΝΤΟΜΑΤΙΝΙΑ", "#F4F1E8", "#C8462E"); Counter("frappe", 40, 114, "FRANCO CAFE", "#22262A", "#F4F1E8"); Counter("santo", -160, 204, "Η ΑΥΛΗ", "#2B6FB4", "#F4F1E8"); Counter("loukoumades", 30, 204, "LOLITA GELATO", "#F4F1E8", "#D98E9A"); Counter("moussaka", -60, -156, "ΤΑΒΕΡΝΑ ΝΙΚΟΛΑΣ", "#F4F1E8", "#1F5FA8"); Counter("psari", -458, 634, "ΑΜΜΟΥΔΙ ΨΑΡΙΑ", "#F4F1E8", "#2B6FB4"); Counter("psari", 694, -200, "ΨΑΡΟΤΑΒΕΡΝΑ ΚΑΜΑΡΙ", "#F4F1E8", "#1F5FA8"); Counter("frappe", 694, -120, "ΚΥΜΑ ΚΑΦΕ", "#2B6FB4", "#F4F1E8");
            Doors["hoiacave"] = new Aurelia.DoorSpot { Door = P(-400.1f, -4.1f, 508), Stand = P(-402, -5, 508), Face = 90, Ok = true }; Doors["hfira"] = FrontDoor(-60, 114, "ΑΡΧΟΝΤΙΚΟ", "#F4F1E8", "#2B6FB4", true); Doors["hcanava"] = new Aurelia.DoorSpot { Door = P(251, 0.9f, -506.05f + 36.1f), Stand = P(253.6f, 0.05f, -468), Face = 180, Ok = true };
            Doors["biz-caldera"] = new Aurelia.DoorSpot { Door = P(-408.5f, -9.1f, 60), Stand = P(-410.6f, -10, 60), Face = 90, Ok = true }; Doors["biz-assyrtiko"] = new Aurelia.DoorSpot { Door = P(258, 0.9f, -528.05f), Stand = P(258, 0.05f, -530), Face = 0, Ok = true }; Doors["biz-catamaran"] = FrontDoor(-458, -140, "SUNSET SAILING", "#F4F1E8", "#1F5FA8");
            Parties.Add(new PartyPlace { Name = "The Koo courtyard", Mid = S3(-65, 0.04f, 76), Stage = S3(-65, 0.04f, 84), W = 9, D = 6, Walls = new Rect(OX - 92, OZ + 29, 54, 62), People = 34, Tempo = 126, High = 5, Lasers = true, Loud = 1.1f, Colors = new[] { "#4AE0F0", "#8E4AFF", "#FF4A8A" }, Open = (day, h) => h >= 23 || h < 5 });
            Parties.Add(new PartyPlace { Name = "Black Sand beach bar", Mid = S3(724, Beach + 0.06f, -300), Stage = S3(716, Beach + 0.06f, -312), W = 7, D = 8, Walls = new Rect(OX + 712, OZ - 317, 22, 34), People = 32, Tempo = 122, High = 3, Colors = new[] { "#F2C230", "#FF7A4A", "#4AE0F0" }, Open = (day, h) => h >= 14 && h < 20 || day % 7 is 5 or 6 && (h >= 23 || h < 5) });
            Parties.Add(new PartyPlace { Name = "Sunset on the castle", Mid = S3(-383, 4.04f, 768), Stage = S3(-376, 4.04f, 758), W = 5, D = 5, Walls = new Rect(OX - 390, OZ + 754, 24, 22), People = 22, Tempo = 104, High = 4, Smooth = true, Colors = new[] { "#FFB45A", "#FF7A6A", "#F4E8C8" }, Open = (day, h) => h >= 18 && h < 22 });
            foreach (float x in new[] { -200f, -110, -20 }) { Stroll(x + 2.6f, -330, x + 2.6f, -170); Stroll(x - 2.6f, 340, x - 2.6f, 120); Stroll(x + 2.6f, 30, x + 2.6f, 100); } foreach (float z in new[] { -250f, -70, 110, 280 }) { Stroll(-280, z - 2.6f, 80, z - 2.6f); Stroll(80, z + 2.6f, -280, z + 2.6f); }
        }
    }
}
