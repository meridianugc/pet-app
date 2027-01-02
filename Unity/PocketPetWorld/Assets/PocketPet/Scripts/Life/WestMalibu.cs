using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Malibu: the coast highway goes on past Sunset, under Topanga and Big Rock, along Carbon Beach to the pier, the lagoon and the
    /// Country Mart, below the lawns of Pepperdine, past Point Dume to Zuma Beach. Laid out by d, metres inland from the highway's
    /// middle: from Carbon Beach on the shore runs straight, so d is z less one number (MalibuK).
    public static partial class West
    {
        public const float GroundX0 = -6500, DumeX0 = -5475, DumeX1 = -5180, DumeY = 34, HillY = 28, MalibuPierX = -4000, MalibuPierY = 3.6f, MalibuPierTip = -300;
        public static readonly float MalibuK = C(-4000);

        struct Pad { public float x0, x1, d0, d1, y, side, back, foot; public float At(float d) => foot > 0 ? y * Smooth(foot, d0, d) : y; }      // foot: it climbs evenly from there, a lawn instead of a bluff
        /// Ground made level: the canyon mouth, the shops at Carbon Beach, the plain round the Country Mart, the campus.
        static readonly Pad[] Pads0 =
        {
            new Pad { x0 = -2392, x1 = -2240, d0 = 12, d1 = 52, side = 30, back = 30 }, new Pad { x0 = -4085, x1 = -3425, d0 = 12, d1 = 42, side = 26, back = 27 },
            new Pad { x0 = -4662, x1 = -4150, d0 = 12, d1 = 328, side = 42, back = 60 }, new Pad { x0 = -5052, x1 = -4765, d0 = 172, d1 = 322, y = HillY, side = 45, back = 60, foot = 19 },
            new Pad { x0 = -2212, x1 = -2124, d0 = 47, d1 = 169, y = VillaY, side = 30, back = 45, foot = 19 },
        };
        static float PadIn(Pad p, float x, float d)
        {
            if (x < p.x0 - p.side || x > p.x1 + p.side || d < (p.foot > 0 ? p.foot - 5 : p.d0 - 60) || d > p.d1 + p.back) return 0; float w = Smooth(p.x0 - p.side, p.x0, x) * (1 - Smooth(p.x1, p.x1 + p.side, x)) * (1 - Smooth(p.d1, p.d1 + p.back, d)); return p.foot > 0 ? w * Smooth(p.foot - 5, p.foot + 1, d) : p.y > 1 ? w * Smooth(p.d0 - 60, p.d0, d) : w;
        }
        public static float PadAt(float x, float d) { float w = 0; foreach (var p in Pads0) w = Mathf.Max(w, PadIn(p, x, d)); return w; }

        static readonly (float x, float y)[] Tops = { (-1840, 46), (-2190, 46), (-2255, 1.5f), (-2345, 1.5f), (-2425, 58), (-2560, 72), (-3250, 68), (-3410, 42), (-4085, 38), (-4180, 20), (-4660, 20), (-4760, 30), (-5100, 32), (-5560, 24), (-5660, 13), (-9900, 16) };
        static float MalibuTop(float x) { for (int i = 0; i + 1 < Tops.Length; i++) if (x >= Tops[i + 1].x) return Mathf.Lerp(Tops[i].y, Tops[i + 1].y, Smooth(-Tops[i].x, -Tops[i + 1].x, -x)); return 16; }

        /// The beach and the sea bed from Paradise Cove on, with the headland of Point Dume standing out into the sea.
        static float Dume(float x, float d)
        {
            float h = d > -122 ? 0 : d > -300 ? Mathf.Lerp(0, -5.5f, (-122 - d) / 178) - 0.35f * Smooth(-122, -135, d) : -5.85f - (-300 - d) * 0.01f; if (x < DumeX0 - 60 || x > DumeX1 + 60) return h;
            float rough = (N(x * 0.06f, d * 0.06f) - 0.5f) * 14, w = Smooth(DumeX0 - 42, DumeX0 + 4, x + rough) * (1 - Smooth(DumeX1 - 4, DumeX1 + 42, x + rough)) * Smooth(-248, -210, d + rough * 0.5f) * (1 - Smooth(-46, -20, d));
            return Mathf.Lerp(h, DumeY, Mathf.Pow(w, 0.75f));
        }

        /// Malibu Creek and its lagoon, by x and d, their edges on the land's own grid.
        public static readonly Rect[] Lagoon = { Rect.MinMaxRect(-4260, -95, -4180, -18), Rect.MinMaxRect(-4232, -18, -4212, 218) };
        public static bool InLagoon(float x, float d) { foreach (var r in Lagoon) if (x > r.xMin && x < r.xMax && d > r.yMin && d < r.yMax) return true; return false; }
        /// Stretches of the beach with something else on them than camps.
        public static bool MalibuKeep(float x0, float x1) { foreach (var (a, b) in new[] { (-4030f, -3970f), (-4275f, -4095f), (-5100f, -5000f) }) if (x0 < b && x1 > a) return true; return false; }
        public static bool MalibuBuilt(float x, float z) { float d = z - C(x); return x < -3420 && x > -4665 && d > 12 && d < 330; }

        static void PlanMalibuRoads()
        {
            float K = C(-4000); Vector3 P(float x, float y, float d) => new Vector3(x, y, C(x) + d);
            Topanga = Lay("Topanga Canyon Blvd", 5.5f, 2, 2, true, P(-2300, 0, 11), P(-2300, 0.5f, 45), P(-2296, 3.5f, 130), P(-2272, 9.5f, 240), P(-2285, 16, 340), P(-2300, 22, 430));
            CrossCreek = Lay("Cross Creek Rd", 5.5f, 3, 2, false, P(-4262, 0, 0), P(-4262, 0, 214)); Webb = Lay("Webb Way", 5.5f, 3, 2, false, P(-4450, 0, 0), P(-4450, 0, 214)); Civic = Lay("Civic Center Way", 5.5f, 3, 2, false, P(-4262, 0, 214), P(-4640, 0, 214));
            foreach (var r in new[] { CrossCreek, Webb, Civic }) r.Flat = true;
            MalibuCanyon = Lay("Malibu Canyon Rd", 6, 3, 4, true, P(-4640, 0, 11), P(-4640, 0, 120), P(-4640, 0, 226), P(-4633, 4, 300), P(-4605, 13, 385), P(-4590, 18, 440));
            Tyler = Lay("John Tyler Dr", 5, 2, 2, false, P(-5060, 0, 11), P(-5058, 1.2f, 45), P(-5030, 5.5f, 80), P(-4970, 12.5f, 100), P(-4900, 20.5f, 112), P(-4862, 26, 150), P(-4850, HillY, 190), P(-4850, HillY, 205), P(-4850, HillY, 290));
            Westward = Lay("Birdview Ave", 5, 2, 2, false, P(-5120, 0, -11), P(-5126, 0.6f, -30), P(-5165, 4.5f, -44), P(-5240, 13, -52), P(-5320, 22, -66), P(-5385, 29.5f, -88), P(-5422, 33.5f, -118), P(-5427, DumeY, -138), P(-5412, DumeY, -152), P(-5390, DumeY, -155), P(-5370, DumeY, -155), P(-5222, DumeY, -155));
            foreach (var r in new[] { Topanga, MalibuCanyon, Tyler, Westward }) r.Onto = new[] { Pch };
            Topanga.Off(-2292, C(-2292) + 380, out _, out Topanga.Stop); MalibuCanyon.Off(-4607, K + 380, out _, out MalibuCanyon.Stop);
        }

        static void PlanDumeHomes()
        {
            float K = C(-4000); void Add(float x, float d, float turn, int n) => Homes.Add(new Home { At = new Vector3(x, DumeY, K + d), Turn = turn, Gap = 4.4f, N = n, Village = true });
            for (int j = 0; j < 7; j++) Add(-5385 + 23.4f * j, -166.4f, 0, j + 1); for (int j = 0; j < 5; j++) Add(-5345 + 23.4f * j, -143.6f, 180, j + 6);
        }

        static void PlanMalibuEdges(EdgeAdd add, System.Func<Road, float, Vector2> post)
        {
            Vector2 S(float x, float d) => new Vector2(x, C(x) + d); (Vector2 a, Vector2 b) Gate(Road r) { var a = post(r, 1); var b = post(r, -1); return a.x > b.x ? (a, b) : (b, a); } var (t0, t1) = Gate(Topanga); var (m0, m1) = Gate(MalibuCanyon);
            add(Rim.Fence, null, S(-1836, 150), S(-1950, 118), S(-2100, 112), new Vector2(-2117, -115), new Vector2(-2219, -115), new Vector2(-2223, -150), S(-2262, 135), S(-2240, 240), S(-2252, 335), t0); PlanTopangaEdges(add, t0, t1);
            var l = new List<Vector2> { t1, S(-2320, 335), S(-2306, 240), S(-2332, 140) }; for (float x = -2400; x > -3380; x -= 70) l.Add(S(x, 112)); l.Add(S(-3420, 84)); l.Add(S(-4090, 84)); l.Add(S(-4124, 120)); l.Add(S(-4150, 200)); l.Add(S(-4165, 345)); l.Add(S(-4585, 345)); l.Add(m0); add(Rim.Fence, null, l.ToArray());
            PlanHighwayEdges(add, m0, m1); l = new List<Vector2> { m1, S(-4650, 345), S(-5062, 345), S(-5098, 250), S(-5102, 130) }; for (float x = -5140; x > -6236; x -= 80) l.Add(S(x, 96)); l.Add(S(-6236, 96)); l.Add(S(-6236, 17)); add(Rim.Fence, null, l.ToArray());
            add(Rim.Rocks, null, S(-6236, 18), S(-6236, 15)); add(Rim.Rocks, null, S(-6236, -15), S(-6236, -152));
        }

        static void MalibuDistricts(System.Action<string, float, float, float, float> D)
        {
            float K = MalibuK; D("Malibu Pier", -4030, K - 320, -3960, K + 60); D("Malibu Lagoon", -4275, K - 300, -4100, K + 60); D("Malibu Country Mart", -4450, K + 14, -4262, K + 345); D("Malibu Colony", -4640, K - 300, -4275, K + 14); D("Legacy Park", -4640, K + 14, -4450, K + 345); D("Pepperdine", -5100, K + 14, -4640, K + 400);
            D("Paradise Cove", -5140, K - 300, -4980, K + 14); D("Point Dume", -5540, K - 400, -5140, K - 14); D("Zuma Beach", -6700, K - 900, -5540, K + 400); D("Carbon Beach", -3960, K - 300, -3400, K + 200); D("Malibu", -5540, K - 900, -3400, K + 900); D("Big Rock", -3400, -1200, -2420, 200); D("Topanga", -2420, -900, -2180, 400);
        }

        /// The sea follows the foot of Point Dume's cliffs, two metres at a time: dry where you see land, water where you see water.
        static void PlanDumeShore(Abroad.Land l)
        {
            foreach (var (x0, x1) in new[] { (DumeX0 - 84, DumeX0 + 24), (DumeX1 - 24, DumeX1 + 84) })
                for (float x = x0; x < x1; x += 2)
                {
                    float c = C(x + 1), from = 0; int was = 0; float strip = Mathf.Ceil((x + 1) / 20) * 20; bool open = strip > DumeX0 - 20 && strip < DumeX1 + 40;
                    for (float d = SeaEdge; d >= -250; d -= 2)
                    {
                        float h = Mathf.Min(Mathf.Min(Ground(x, c + d), Ground(x + 2, c + d)), Mathf.Min(Ground(x, c + d - 2), Ground(x + 2, c + d - 2))); int now = d <= -249 ? 0 : !open && h > SeaY ? 1 : open && h < SeaY - 0.3f ? 2 : 0;
                        if (now == was) continue; if (was != 0) (was == 1 ? l.Dry : l.Water).Add(W(Rect.MinMaxRect(x, c + d, x + 2, c + from))); was = now; from = d;
                    }
                }
        }

        static void PlanMalibu(Abroad.Land l)
        {
            float K = MalibuK; foreach (var r in Lagoon) l.Water.Add(W(new Rect(r.x, r.y + K, r.width, r.height))); l.Dry.Add(W(Rect.MinMaxRect(-4262, K - 14.6f, -4180, K + 14.6f)));
            foreach (var r in Lagoon) l.Map.Add((W(new Rect(r.x, r.y + K, r.width, r.height)), Shapes.Hex("#6FA8BC"), 2)); l.Map.Add((W(Rect.MinMaxRect(-4632, K + 14, -4270, K + 330)), Shapes.Hex("#D9D3C6"), 1)); l.Map.Add((W(Rect.MinMaxRect(-4630, K + 18, -4459, K + 205)), Shapes.Hex("#8FB36B"), 2)); l.Map.Add((W(Rect.MinMaxRect(-5060, K + 18, -4760, K + 320)), Shapes.Hex("#8FB36B"), 1)); l.Map.Add((W(Rect.MinMaxRect(DumeX0, K - 235, DumeX1, K - 24)), Shapes.Hex("#9BB77C"), 3));
            // The pier: a ramp up from the highway, the wide foot with its two white houses, the long deck, the head.
            float X = MalibuPierX, Y = MalibuPierY; l.Decks.Add(Deck("Malibu Pier", 4.2f, 0, new[] { new Vector3(X, 0, K - 14.5f), new Vector3(X, 0.3f, K - 18), new Vector3(X, Y, K - 46) }));
            foreach (var r in MalibuDecks) l.Decks.Add(Deck("Malibu Pier", r.width / 2, 0, new[] { new Vector3(r.center.x, Y, K + r.yMax + (r.yMax > -50 ? 0.4f : 0)), new Vector3(r.center.x, Y, K + r.yMin) }));
            foreach (var r in MalibuPierHouses) l.Solid(W(new Rect(r.x, r.y + K, r.width, r.height)), Y - 1, 30); foreach (var (a, b) in MalibuRails) l.Solid(W(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.15f, K + Mathf.Min(a.y, b.y) - 0.15f, Mathf.Max(a.x, b.x) + 0.15f, K + Mathf.Max(a.y, b.y) + 0.15f)), Y - 1.2f, 30);
            // Under the ramp it's closed, a step at a time so nobody on top of it is stopped.
            for (float d = -23; d > -45; d -= 2) { float y = Mathf.Lerp(0.3f, Y, (-18 - d) / 28); if (y < 1.1f) continue; l.Solid(W(Rect.MinMaxRect(X - 4.2f, K + d - 2, X + 4.2f, K + d)), -2, y - 0.75f); }
        }
        public static readonly Rect[] MalibuDecks = { Rect.MinMaxRect(MalibuPierX - 13, -72, MalibuPierX + 13, -46), Rect.MinMaxRect(MalibuPierX - 4.2f, -272, MalibuPierX + 4.2f, -72), Rect.MinMaxRect(MalibuPierX - 11, MalibuPierTip, MalibuPierX + 11, -272) };
        public static readonly Rect[] MalibuPierHouses = { Rect.MinMaxRect(MalibuPierX - 12.4f, -69, MalibuPierX - 4.6f, -52), Rect.MinMaxRect(MalibuPierX + 4.6f, -69, MalibuPierX + 12.4f, -52), Rect.MinMaxRect(MalibuPierX - 9.6f, -296, MalibuPierX - 3.4f, -284), Rect.MinMaxRect(MalibuPierX + 3.4f, -296, MalibuPierX + 9.6f, -284) };
        /// The pier's rails, by x and d.
        public static readonly (Vector2 a, Vector2 b)[] MalibuRails = Rails();
        static (Vector2, Vector2)[] Rails()
        {
            Vector2 V(float x, float d) => new Vector2(MalibuPierX + x, d); var l = new List<(Vector2, Vector2)>(); foreach (int e in new[] { -1, 1 }) { l.Add((V(e * 4.2f, -46), V(e * 13, -46))); l.Add((V(e * 13, -46), V(e * 13, -72))); l.Add((V(e * 13, -72), V(e * 4.2f, -72))); l.Add((V(e * 4.2f, -72), V(e * 4.2f, -272))); l.Add((V(e * 4.2f, -272), V(e * 11, -272))); l.Add((V(e * 11, -272), V(e * 11, MalibuPierTip))); } l.Add((V(-11, MalibuPierTip), V(11, MalibuPierTip))); return l.ToArray();
        }
    }

    public partial class Town
    {
        static Material MalibuGround(float x, float d, float y)
        {
            if (x < -4155 && x > -4640 && d > 12 && d < 330) return WestPaved; if (x < -3425 && x > -4085 && d > 12 && d < 44) return WestPaved; if (x < -4742 && x > -5072 && d > 15 && d < 325) return WestLawn; if (x < -5180 && x > -5480 && d > -206 && d < -48 && y > West.DumeY - 1.5f) return WestLawn; if (x < West.DumeX1 + 45 && x > West.DumeX0 - 45 && d < -18 && y > 1) return WestCliff; return null;
        }

        // Rows of shops, by d: where from and to, how deep, which side their fronts look (1 the sea, 2 inland), how many, how high.
        static readonly (string name, float x0, float x1, float d, int street, int n, int most)[] MalibuRows =
        {
            ("Carbon Canyon shops", -3590, -3500, 17.6f, 1, 6, 2), ("Carbon Beach shops", -3770, -3680, 17.6f, 1, 6, 1), ("Las Flores shops", -3935, -3850, 17.6f, 1, 6, 2), ("Pier motel", -4030, -3975, 17.6f, 1, 4, 2), ("Pier inn", -4080, -4040, 17.6f, 1, 3, 1),
            ("Mart front west", -4441.5f, -4362, 17.6f, 1, 5, 1), ("Mart front east", -4350, -4270.5f, 17.6f, 1, 5, 1), ("Mart court west", -4441.5f, -4362, 70, 2, 5, 1), ("Mart court east", -4350, -4270.5f, 70, 2, 5, 1), ("Mart court far west", -4441.5f, -4362, 132, 1, 5, 2), ("Mart court far east", -4350, -4270.5f, 132, 1, 5, 2),
            ("Civic Center Way west", -4441.5f, -4362, 191.5f, 2, 5, 2), ("Civic Center Way east", -4350, -4270.5f, 191.5f, 2, 5, 2), ("Civic Center", -4441.5f, -4270.5f, 222.5f, 1, 7, 2), ("Civic library", -4629, -4458.5f, 222.5f, 1, 7, 2), ("Campus halls", -5036, -4868, 216, 1, 7, 3), ("Campus library", -5036, -4868, 268, 1, 7, 4), ("Campus east", -4832, -4776, 236, 1, 3, 3),
        };
        static List<(Rect foot, int look, int floors, int streets, int joined, int seed)> MalibuRow(int i)
        {
            var (_, x0, x1, d, street, n, most) = MalibuRows[i]; var l = new List<(Rect, int, int, int, int, int)>(); float u = (x1 - x0) / n; int s = 900 + i * 23; bool campus = i > 14;
            for (int j = 0; j < n; j++) l.Add((new Rect(x0 + j * u, West.MalibuK + d, u, 14), campus ? 9 : new[] { 9, 11, 2, 9, 8, 1 }[(s + j * 5) % 6], campus ? most - j % 2 : 1 + (s + j * 3) % most, street | (j == 0 ? 4 : 0) | (j == n - 1 ? 8 : 0), (j == 0 ? 0 : 4) | (j == n - 1 ? 0 : 8), s + j * 3)); return l;
        }

        void PlanWestMalibu()
        {
            float K = West.MalibuK; Parcel P(string name, float x0, float d0, float x1, float d1, float up, float y, System.Func<Town, IEnumerator> make) { var p = Put(name, x0, K + d0, x1, K + d1, up, y, make); p.Hi = 1e5f; return p; } void Twin(Parcel p, string far) => p.Shown = (q, up) => { FarStands(far, up); };
            // The fine ground, two hundred metres at a time: before anything else that stands on it.
            for (float x = West.GroundX0; x < -2101; x += 200) { float a = x, c0 = Mathf.Min(West.C(x), West.C(x + 200)), c1 = Mathf.Max(West.C(x), West.C(x + 200)); var p = Put("Malibu ground", x, c0 - 260, x + 200, c1 + 300, 840, 0, t => t.WestMalibuGround(a)); p.First = 520; Twin(p, "ground" + Mathf.RoundToInt(x)); }
            for (int i = 0; i < MalibuRows.Length; i++) { int n = i; var r = MalibuRows[i]; bool campus = i > 14; Twin(P(r.name, r.x0, r.d - 1, r.x1, r.d + 15, campus ? 340 : 280, campus ? West.HillY : 0, t => t.MalibuRowSteps(n)), "malibu" + i); }
            foreach (var (name, r) in MalibuLots) { var lot = r; P(name, r.xMin, r.yMin, r.xMax, r.yMax, 260, 0, t => t.MalibuLotSteps(lot)); }
            Put("Topanga shack", -2378, West.C(-2362) + 14, -2346, West.C(-2362) + 46, 320, 0, t => t.MalibuShackSteps()).Hi = 1e5f; Put("Big Rock", -2925, West.C(-2900) - 100, -2875, West.C(-2900) - 38, 700, 0, t => t.MalibuRockSteps()).Hi = 1e5f;
            P("Malibu Pier", -4014, West.MalibuPierTip, -3986, -14, 800, 0, t => t.MalibuPierSteps()).Lo = -3; P("Adamson garden", -4166, -50, -4092, -15, 420, 0, t => t.MalibuAdamsonSteps()); P("Malibu lagoon", -4262, -110, -4178, 220, 480, 0, t => t.MalibuLagoonSteps());
            P("Mart court", -4441.5f, 84, -4270.5f, 132, 300, 0, t => t.MalibuCourtSteps()); { var r = Rect.MinMaxRect(-4629, K + 18, -4459, K + 204); Put("Legacy Park", r.xMin, r.yMin, r.xMax, r.yMax, 340, 0, t => t.VillageParkSteps(r, "LEGACY PARK")).Hi = 1e5f; Put("Legacy pond", r.xMin, r.yMin, r.xMax, r.yMax, 330, 0, t => t.LegacyParkSteps(r)).Hi = 1e5f; }
            P("Colony gate", -4300, -46, -4276, -14, 300, 0, t => t.MalibuGateSteps()); P("Campus tower", -4830, 150, -4770, 215, 1500, West.HillY, t => t.MalibuTowerSteps()); P("Paradise Cove", -5096, -110, -5004, -14, 380, 0, t => t.MalibuCoveSteps());
            P("Point Dume lookout", -5226, -170, -5196, -140, 300, West.DumeY, t => t.MalibuLookoutSteps());
            for (int i = 0; i < 5; i++) { int n = i; float x = -5680 - i * 112; P("Zuma lot " + i, x - 104, -46, x, -15, 420, 0, t => t.WestLotSteps(Rect.MinMaxRect(x - 102, K - 43, n == 0 ? x - 36 : x - 2, K - 17), 0, 0)); }
        }

        IEnumerator WestMalibuGround(float a) { var made = new GameObject[1]; return WestStrip(root, a, a + 200, 4, made); }

        IEnumerator MalibuFar(Transform holder)
        {
            WestStage = "far Malibu";
            for (int i = 0; i < MalibuRows.Length; i++)
            {
                var k = new Kit { Chart = true }; var town = FarTownFor("malibu" + Mathf.FloorToInt(MalibuRows[i].x0 / 450), "malibu" + i); foreach (var (foot, look, floors, _, joined, seed) in MalibuRow(i)) { FarHouse(k, foot, look, floors, joined, seed); FarHouse(town, foot, look, floors, joined, seed, i > 14 ? West.HillY : 0); }
                var steps = k.BuildSteps(holder, "Far Malibu", true, true); while (steps.MoveNext()) yield return null; k.Built.transform.localPosition = V(0, i > 14 ? West.HillY : 0, 0); westFar["malibu" + i] = k.Built;
            }
        }

        IEnumerator MalibuRowSteps(int i)
        {
            float K = West.MalibuK; var r = MalibuRows[i]; bool campus = i > 14, sea = i < 7; var area = Rect.MinMaxRect(r.x0, K + r.d - 3.6f, r.x1, K + r.d + 17); var kit = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(area); fronts.Pick = i % 2 == 0 ? VillagePick : WestPick; int j = 0;
            foreach (var (foot, look, floors, streets, joined, seed) in MalibuRow(i))
            {
                string lobby = campus ? "Seaver Hall" : i == 3 && j == 1 ? "Surfrider Motel" : i == 4 && j == 1 ? "Malibu Inn" : i == 13 && j == 3 ? "Malibu City Hall" : i == 14 && j == 3 ? "Malibu Library" : null;
                if (lobby != null) CityBuilding(kit, fronts, foot, look, floors, streets, joined, seed, lobby: lobby, shops: false); else CityBuilding(kit, fronts, foot, look, floors, streets, joined, seed); ShadeFoot(kit, foot); j++; yield return null;
            }
            ShopsPutOut(fronts);
            // Paving in front, palms and agaves in beds, benches.
            float front = r.street == 1 ? K + r.d : K + r.d + 14, o = r.street == 1 ? -1 : 1; kit.Ground(Sf("slabs", "#D6CCBA"), Rect.MinMaxRect(r.x0, Mathf.Min(front, front + o * 3.6f), r.x1, Mathf.Max(front, front + o * 3.6f)), 0.03f);
            for (float x = r.x0 + 7; x < r.x1 - 3; x += 15) { Palm(V(x, 0, front + o * 2.9f), 8 + (int)-x % 4); CityLamp(kit, V(x + 7.5f, 0, front + o * 2.9f), 4.2f, true, (int)(x / 15)); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (float x = r.x0 + 9; x < r.x1 - 6; x += 15) { Agave(p, x, front + o * 3, 0.8f, (int)x); Shrub(p, x + 1.1f, front + o * 3, 0.42f, "6F8F4A", (int)x % 2 == 0 ? "#E07FA0" : "#F0B03C", (int)x); Bench(p, x + 3.2f, front + o * 2.9f, o < 0 ? 0 : 180); if (sea) Bike(d, V(x + 7.6f, 0.03f, front + o * 2.2f), 90, (int)x % 2 == 0 ? "#2F7F86" : "#E0762B"); } });
            yield return null; var close = CloseFrontsSteps(fronts, kit, lit, "Malibu row"); while (close.MoveNext()) yield return null;
        }

        /// Parking, by x and d.
        static readonly (string name, Rect r)[] MalibuLots =
        {
            ("Carbon lot", Rect.MinMaxRect(-3676, 18, -3594, 36)), ("Las Flores lot", Rect.MinMaxRect(-3846, 18, -3802.5f, 36)), ("Mart lot front", Rect.MinMaxRect(-4440, 35, -4272, 66)), ("Mart lot back", Rect.MinMaxRect(-4440, 151, -4272, 187)), ("Civic lot", Rect.MinMaxRect(-4440, 242, -4272, 274)), ("Library lot", Rect.MinMaxRect(-4626, 242, -4460, 274)),
        };
        IEnumerator MalibuLotSteps(Rect r) { var k = new Kit { Chart = true }; var lit = new Kit(); r.y += West.MalibuK; var fronts = OpenFronts(r); CoastLot(k, lit, fronts, r); yield return null; var close = CloseFrontsSteps(fronts, k, lit, "Lot"); while (close.MoveNext()) yield return null; }

        // ---------- Topanga and Big Rock ----------

        /// A weathered fish place at the mouth of Topanga Canyon: boards, a porch with bulbs, a big painted fish on the roof.
        IEnumerator MalibuShackSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); float cz = West.C(-2362) + 30; const float X = -2362; var fronts = OpenFronts(Rect.MinMaxRect(-2378, cz - 16, -2346, cz + 14)); fronts.Pick = WestPick; var foot = new Rect(X - 9, cz - 2, 18, 12);
            CityBuilding(k, fronts, foot, 2, 1, 1 | 2 | 4 | 8, 0, 77); yield return null; var board = Sf("timber", "#A98A64"); var post = Sf("timber", "#7A5D40"); var red = Pt("#C8452F", 0.4f); var blue = Pt("#2F7F86", 0.4f);
            k.Block(board, V(X, 0, cz - 5.4f), V(18, 0.16f, 6.6f)); for (int i = 0; i <= 5; i++) k.Block(post, V(X - 8.6f + i * 3.44f, 0.16f, cz - 8.3f), V(0.18f, 2.9f, 0.18f)); k.Box(post, V(X, 3.1f, cz - 8.3f), V(18, 0.2f, 0.2f), 0, 0.5f, true, true); for (float x = -8.8f; x < 9; x += 0.8f) k.Box(post, V(X + x, 3.25f, cz - 5.3f), V(0.1f, 0.14f, 6.6f), 0, 0.5f, true, true);
            // The fish.
            var c = V(X, 6.6f, cz + 0.4f); k.Tube(blue, c + V(-3, 0, 0), c + V(-1, 0.1f, 0), 0.25f, 16, true, 0.95f); k.Tube(blue, c + V(-1, 0.1f, 0), c + V(1.2f, 0.1f, 0), 0.95f, 16, false, 0.9f); k.Tube(blue, c + V(1.2f, 0.1f, 0), c + V(2.6f, 0, 0), 0.9f, 16, true, 0.35f); foreach (int e in new[] { -1, 1 }) { k.Box(red, c + V(-3.5f, e * 0.6f, 0), V(1.5f, 0.55f, 0.16f), Quaternion.Euler(0, 0, -e * 38), Vector2.one, true, true); k.Dome(Pt("#F7F3E6", 0.5f), c + V(1.9f, 0.28f, e * 0.55f), 0.2f, 0.12f, 10, 3); k.Dome(Pt("#17181A", 0.8f), c + V(1.95f, 0.32f, e * 0.63f), 0.1f, 0.08f, 8, 3); } k.Box(red, c + V(-0.2f, 1.1f, 0), V(1.6f, 0.6f, 0.14f), Quaternion.Euler(0, 0, -14), Vector2.one, true, true); foreach (float x in new[] { -1f, 1 }) k.Tube(post, c + V(x, -2.6f, 0), c + V(x, -0.8f, 0), 0.07f, 8);
            Sign(V(X, 3.75f, cz - 8.45f), 180, "TOPANGA FISH SHACK", "#C8452F", 9, 0.95f, root); k.Ground(Sf("gravel", "#C9BA9C"), Rect.MinMaxRect(X - 15, cz + 10, X + 15, cz + 15), 0.03f);
            fronts.Details.Add(d => { for (int i = 0; i < 4; i++) BayTable(d, V(X - 6.4f + i * 4.3f, 0.17f, cz - 5.4f), i * 25, i % 2 == 0 ? "#C8452F" : "#2F7F86", "#F1EFE8"); for (int i = 0; i < 5; i++) BulbString(d, V(X - 8.6f + i * 3.44f, 2.9f, cz - 8.3f), V(X - 5.2f + i * 3.44f, 2.9f, cz - 8.3f), 0.35f, 0.6f); var p = PenAt(d, Vector3.zero); for (int i = 0; i < 3; i++) Surfboard(p, V(X + 9.4f, 0.05f, cz - 7 + i * 0.7f), Quaternion.Euler(-9, 90, 0), 2.3f + i * 0.3f, i * 3 + 1); });
            var close = CloseFrontsSteps(fronts, k, lit, "Fish shack"); while (close.MoveNext()) yield return null;
        }

        IEnumerator MalibuRockSteps()
        {
            var k = new Kit { Chart = true }; var c = V(-2900, 0, West.C(-2900) - 68); Boulder(k, c + V(0, -1.5f, 0), 11, 15, 3, "#9A8A70", 1.25f); SolidBoulder(c + V(0, -1.5f, 0), 11, 15, 3, 1.25f); yield return null; var rng = new System.Random(12);
            for (int i = 0; i < 26; i++) { float a = (float)rng.NextDouble() * 6.28f, r = 11 + (float)rng.NextDouble() * 11; Boulder(k, c + V(Mathf.Cos(a) * r, -0.4f, Mathf.Sin(a) * r), 0.7f + (float)rng.NextDouble() * 1.9f, 0.7f + (float)rng.NextDouble() * 1.6f, i, i % 2 == 0 ? "#9A8A70" : "#857860"); if (i % 8 == 7) yield return null; }
            var steps = k.BuildSteps(root, "Big Rock", true, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- The pier ----------

        IEnumerator MalibuPierSteps()
        {
            float K = West.MalibuK; const float X = West.MalibuPierX, Y = West.MalibuPierY; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(X - 13, K + West.MalibuPierTip, X + 13, K - 14)); fronts.Pick = WestPick; var plank = Sf("planks", "#94806A", 0.8f); var pile = Sf("timber", "#6B5A47"); var white = Pt("#F6F5EF", 0.35f); var blue = Pt("#2C6CA8", 0.45f); var pane = Pt("#7FA6B8", 0.85f);
            // The deck, plank by plank along its length in long sheets, beams under it.
            foreach (var r in West.MalibuDecks)
            {
                k.Box(pile, V(r.center.x, Y - 0.11f, K + r.center.y), V(r.width, 0.18f, r.height), 0, 0.5f, false, true); for (float z = r.yMin; z < r.yMax - 0.01f; z += 20) { float z1 = Mathf.Min(z + 20, r.yMax); k.Quad(plank, V(r.xMin, Y, K + z), V(r.xMin, Y, K + z1), V(r.xMax, Y, K + z1), V(r.xMax, Y, K + z), Uv2(r.xMin, z), Uv2(r.xMin, z1), Uv2(r.xMax, z1), Uv2(r.xMax, z)); }
                foreach (int e in new[] { -1, 0, 1 }) k.Box(pile, V(r.center.x + e * (r.width / 2 - 0.5f), Y - 0.42f, K + r.center.y), V(0.3f, 0.44f, r.height), 0, 0.5f, true, true); }
            { Vector3 A(float x, float y, float d) => V(X + x, y, K + d); k.Quad(plank, A(-4.2f, 0.3f, -18), A(4.2f, 0.3f, -18), A(4.2f, Y, -46), A(-4.2f, Y, -46), Vector2.zero, Vector2.right * 4.2f, new Vector2(4.2f, 14), Vector2.up * 14); k.Quad(plank, A(-4.2f, 0.03f, -14.4f), A(4.2f, 0.03f, -14.4f), A(4.2f, 0.3f, -18), A(-4.2f, 0.3f, -18), Vector2.zero, Vector2.right * 4.2f, new Vector2(4.2f, 1.8f), Vector2.up * 1.8f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 14; i++) { float d0 = -18 - i * 2, y0 = Mathf.Lerp(0.3f, Y, i / 14f), y1 = Mathf.Lerp(0.3f, Y, (i + 1) / 14f); k.Block(white, A(e * 4.1f, -0.3f, d0 - 1), V(0.2f, y0 + 0.25f, 2)); k.Tube(white, A(e * 4.1f, y0 + 1.05f, d0), A(e * 4.1f, y1 + 1.05f, d0 - 2), 0.05f, 7, false); k.Tube(white, A(e * 4.1f, y0 + 0.55f, d0), A(e * 4.1f, y1 + 0.55f, d0 - 2), 0.03f, 6, false); k.Block(white, A(e * 4.1f, y0 - 0.05f, d0), V(0.12f, 1.12f, 0.12f)); } }
            // Boards close the end under the ramp, where you can't stand up any more.
            for (int i = 0; i < 12; i++) k.Box(pile, V(X - 3.85f + i * 0.7f, 1.25f, K - 44.85f), V(0.62f, 3.9f, 0.1f), 0, 0.5f, true, true);
            yield return null;
            for (float d = -50; d >= West.MalibuPierTip; d -= 8) { float half = d > -72 ? 12.4f : d < -272 ? 10.4f : 3.7f, bed = West.Ground(X, K + d) - 0.6f; foreach (float x in (half > 5 ? new[] { -half, -half / 2.6f, half / 2.6f, half } : new[] { -half, half })) k.Cyl(pile, V(X + x, bed, K + d), 0.2f, Y - 0.4f - bed, 9); k.Box(pile, V(X, Y - 0.72f, K + d), V(half * 2 + 0.6f, 0.3f, 0.32f), 0, 0.5f, true, true); if ((int)(-d / 8) % 2 == 0) foreach (int e in new[] { -1, 1 }) k.Tube(pile, V(X - e * Mathf.Min(half, 3.7f), Mathf.Max(bed + 0.6f, -1), K + d), V(X + e * Mathf.Min(half, 3.7f), Y - 0.8f, K + d), 0.08f, 6); }
            yield return null;
            foreach (var (a, b) in West.MalibuRails) { Vector3 p = V(a.x, Y, K + a.y), q = V(b.x, Y, K + b.y); int n = Mathf.Max(1, Mathf.RoundToInt((q - p).magnitude / 2.2f)); foreach (float y in new[] { 0.35f, 0.7f }) k.Tube(white, p + Vector3.up * y, q + Vector3.up * y, 0.028f, 6, false); k.Box(white, (p + q) / 2 + Vector3.up * 1.08f, V(Mathf.Abs(q.x - p.x) + 0.16f, 0.07f, Mathf.Abs(q.z - p.z) + 0.16f), 0, 0.5f, true, true); for (int i = 0; i <= n; i++) k.Block(white, Vector3.Lerp(p, q, i / (float)n), V(0.12f, 1.08f, 0.12f)); }
            yield return null;
            // The two white houses at its foot and the two at its head: boards, blue trim, hipped roofs, windows all round.
            for (int h = 0; h < 4; h++)
            {
                var r = West.MalibuPierHouses[h]; bool big = h < 2; float high = big ? 6.4f : 3.6f; var c = V(r.center.x, Y, K + r.center.y); k.Block(white, c, V(r.width, high, r.height)); for (float y = 0.3f; y < high; y += 0.3f) k.Box(Pt("#E4E3DB", 0.3f), c + Vector3.up * y, V(r.width + 0.03f, 0.02f, r.height + 0.03f), 0, 0.5f, true, true);
                foreach (float y in big ? new[] { 0f, 3.1f, high - 0.2f } : new[] { 0f, high - 0.2f }) k.Block(blue, c + Vector3.up * y, V(r.width + 0.12f, 0.22f, r.height + 0.12f)); float ox = r.width / 2 + 0.5f, oz = r.height / 2 + 0.5f, up = high + (big ? 2.4f : 1.8f), ridge = r.height / 2 - r.width / 2; var tile = Pt("#4B6478", 0.3f); Vector3 E(float x, float z) => c + V(x * ox, high, z * oz); Vector3 T(float z) => c + V(0, up, z * ridge); var u0 = Vector2.zero; var u1 = Vector2.right * 3; var u2 = new Vector2(2, 2); var u3 = Vector2.up * 2;
                k.Quad(tile, E(-1, -1), T(-1), T(-1), E(1, -1), u0, u3, u2, u1); k.Quad(tile, E(1, 1), T(1), T(1), E(-1, 1), u0, u3, u2, u1); k.Quad(tile, E(-1, 1), T(1), T(-1), E(-1, -1), u0, u3, u2, u1); k.Quad(tile, E(1, -1), T(-1), T(1), E(1, 1), u0, u3, u2, u1);
                for (int f = 0; f < (big ? 2 : 1); f++) { float y = 1.75f + f * 3.05f; int nz = big ? 5 : 3; for (int i = 0; i < nz; i++) foreach (int e in new[] { -1, 1 }) { var w = c + V(e * (r.width / 2 + 0.03f), y, (i - (nz - 1) / 2f) * (r.height - 2.4f) / (nz - 1)); k.Box(blue, w, V(0.06f, 1.75f, 1.45f), 0, 0.5f, true, true); k.Box(pane, w + V(e * 0.03f, 0, 0), V(0.04f, 1.5f, 1.2f), 0, 0.5f, true, true); } foreach (int e in new[] { -1, 1 }) foreach (float x in new[] { -r.width / 4, r.width / 4 }) { var w = c + V(x, y, e * (r.height / 2 + 0.03f)); k.Box(blue, w, V(1.6f, 1.75f, 0.06f), 0, 0.5f, true, true); k.Box(pane, w + V(0, 0, e * 0.03f), V(1.35f, 1.5f, 0.04f), 0, 0.5f, true, true); } }
                if (!big) PierHut(k, fronts, r, V(0, Y, K), h == 2);
                string name = new[] { "PIER FARM CAFE", "PIER RESTAURANT", "BAIT & TACKLE", "PIER COFFEE" }[h]; float inner = h % 2 == 0 ? 1 : -1; Sign(c + V(inner * (r.width / 2 + 0.12f), high - 0.55f, 0), inner > 0 ? 90 : 270, name, "#2C6CA8", big ? 7 : 4.6f, 0.6f, root); yield return null;
            }
            // The name over the way on.
            foreach (int e in new[] { -1, 1 }) k.Block(white, V(X + e * 4.5f, 0, K - 17.2f), V(0.5f, 5.2f, 0.5f)); k.Box(white, V(X, 5.1f, K - 17.2f), V(10, 1.3f, 0.35f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Sign(V(X, 5.12f, K - 17.2f + e * 0.2f), e > 0 ? 0 : 180, "MALIBU SPORT FISHING PIER", "#2C6CA8", 9.2f, 0.95f, root);
            for (float d = -84; d > -270; d -= 22) foreach (int e in new[] { -1, 1 }) GlobeLamp(k, V(X + e * 3.7f, Y, K + d - (e > 0 ? 11 : 0)), 3.6f);
            fronts.Details.Add(g =>
            {
                var p = PenAt(g, Vector3.zero); for (float d = -90; d > -268; d -= 19) { Bench(PenAt(g, V(0, Y, 0)), X - 3.3f, K + d, 90); Bench(PenAt(g, V(0, Y, 0)), X + 3.3f, K + d - 8, 270); }
                // Fishing rods leaning on the rail, a bucket by each.
                for (int i = 0; i < 9; i++) { int e = i % 2 == 0 ? 1 : -1; float d = -112 - i * 18.5f; var a = V(X + e * 3.6f, Y + 0.02f, K + d); g.Tube(Pt("#2B2E33", 0.6f), a, a + V(e * 1.9f, 2.4f, 0.2f), 0.02f, 5, true, 0.006f); g.Cyl(Pt(i % 3 == 0 ? "#F0B03C" : "#F4F1E8", 0.4f), a + V(-e * 0.4f, 0, 0.5f), 0.14f, 0.32f, 12, true, 0.5f, 0.17f); }
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) BayTable(g, V(X + e * 2.4f, Y, K - 277.5f - i * 3), i * 40 + e * 10, "#2C6CA8", "#F1EFE8"); for (int i = 0; i < 6; i++) BulbString(g, V(X - 4.6f, Y + 3, K - 53 - i * 3), V(X + 4.6f, Y + 3, K - 54.5f - i * 3), 0.5f, 0.7f);
            });
            var close = CloseFrontsSteps(fronts, k, lit, "Malibu Pier"); while (close.MoveNext()) yield return null;
        }

        // ---------- The lagoon ----------

        /// The tiled house by the lagoon with its lawn, fountain and palms.
        IEnumerator MalibuAdamsonSteps()
        {
            float K = West.MalibuK; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-4166, K - 50, -4092, K - 15)); fronts.Pick = WestPick; k.Ground(Sf("grass", "#6F9A45"), Rect.MinMaxRect(-4166, K - 48, -4092, K - 15.5f), 0.02f); WestHouse(HillLot(0), "hill", V(-4128, 0, K - 21), 0); yield return null;
            k.Ground(Sf("slabs", "#D9B48A"), Rect.MinMaxRect(-4133, K - 21, -4123, K - 14), 0.04f); k.Ground(Sf("slabs", "#D9B48A"), Rect.MinMaxRect(-4112, K - 34, -4100, K - 22), 0.04f); WestFountain(k, V(-4106, 0, K - 28)); foreach (var (x, d) in new[] { (-4162f, -20f), (-4152, -44), (-4146, -19), (-4096, -44), (-4095, -18), (-4112, -45) }) Palm(V(x, 0, K + d), 11 + (int)-x % 4);
            string[] tile = { "#2E6FA3", "#E3A13C", "#C8452F", "#F4EAD2", "#3B8C6E" }; for (int i = 0; i < 33; i++) { float x = -4165 + i * 2.2f; if (x > -4134 && x < -4122) continue; k.Block(Sf("stucco", "#F1E7D2"), V(x, 0, K - 15.7f), V(2.22f, 1, 0.3f)); k.Block(Sf("rooftile", "#B8633F"), V(x, 1, K - 15.7f), V(2.22f, 0.1f, 0.44f)); if (i % 2 == 0) foreach (int e in new[] { -1, 1 }) for (int q = 0; q < 4; q++) k.Box(Pt(tile[(i + q) % 5], 0.7f), V(x - 0.45f + q * 0.3f, 0.55f, K - 15.7f + e * 0.16f), V(0.28f, 0.28f, 0.02f), 0, 0.5f, true, true); } Solids.Add(Rect.MinMaxRect(-4166, K - 15.9f, -4134.4f, K - 15.5f)); Solids.Add(Rect.MinMaxRect(-4121.6f, K - 15.9f, -4092.5f, K - 15.5f));
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 22; i++) { float x = -4163 + i * 3.3f; if (Mathf.Abs(x + 4128) < 13) continue; Shrub(p, x, K - 17, 0.5f, "5B8B45", new[] { "#E07FA0", "#F0B03C", "#8E6CC8" }[i % 3], i); } Bench(p, -4111, K - 28, 90); Bench(p, -4106, K - 33, 0); });
            var close = CloseFrontsSteps(fronts, k, lit, "Adamson garden"); while (close.MoveNext()) yield return null;
        }

        static Material westLagoon; static Material WestLagoon => westLagoon != null ? westLagoon : westLagoon = Surf.Water("#3F6F6A", 0.4f);

        IEnumerator MalibuLagoonSteps()
        {
            float K = West.MalibuK; var k = new Kit { Chart = true }; var fronts = OpenFronts(Rect.MinMaxRect(-4262, K - 110, -4178, K + 220)); var mud = Sf("dirt", "#8F7B5C"); var conc = Sf("concrete", "#C9C3B6"); var rng = new System.Random(8); const float Low = -0.5f;
            var reeds = new List<Vector3>(); foreach (var r in West.Lagoon)
            {
                k.Quad(WestLagoon, V(r.xMin, Low, K + r.yMin), V(r.xMin, Low, K + r.yMax), V(r.xMax, Low, K + r.yMax), V(r.xMax, Low, K + r.yMin), new Vector2(r.xMin, r.yMin) / 5, new Vector2(r.xMin, r.yMax) / 5, new Vector2(r.xMax, r.yMax) / 5, new Vector2(r.xMax, r.yMin) / 5);
                // Muddy banks sloping under the water, reeds along them.
                for (int s = 0; s < 4; s++)
                {
                    Vector2 a = s == 1 ? new Vector2(r.xMin, r.yMax) : s == 3 ? new Vector2(r.xMax, r.yMin) : new Vector2(r.xMin, r.yMin), d = s < 2 ? Vector2.right : Vector2.up, o = s == 0 ? Vector2.down : s == 1 ? Vector2.up : s == 2 ? Vector2.left : Vector2.right; float len = s < 2 ? r.width : r.height;
                    for (float t = 0; t < len - 0.01f; t += 2) { var m = a + d * (t + 1) + o * 0.5f; if (West.InLagoon(m.x, m.y)) continue; Vector2 p = a + d * t, q = a + d * Mathf.Min(t + 2, len); float n0 = 0.7f + Mathf.PerlinNoise(p.x * 0.3f + 900, p.y * 0.3f + 900) * 0.9f, n1 = 0.7f + Mathf.PerlinNoise(q.x * 0.3f + 900, q.y * 0.3f + 900) * 0.9f; Vector3 A = V(p.x + o.x * 0.4f, 0.03f, K + p.y + o.y * 0.4f), B = V(q.x + o.x * 0.4f, 0.03f, K + q.y + o.y * 0.4f), C = V(q.x - o.x * n1, -1.1f, K + q.y - o.y * n1), D = V(p.x - o.x * n0, -1.1f, K + p.y - o.y * n0); k.Quad(mud, A, B, C, D, Vector2.zero, Vector2.right, Vector2.one, Vector2.up); k.Quad(mud, D, C, B, A, Vector2.up, Vector2.one, Vector2.right, Vector2.zero); if (Mathf.Abs(p.y) > 18 && rng.Next(3) != 0) reeds.Add(V(p.x - o.x * 0.9f, -0.5f, K + p.y - o.y * 0.9f)); }
                }
                yield return null;
            }
            var stem = Pt("#7C8F4A", 0.1f); var head = Pt("#6B4A2E", 0.1f); foreach (var at in reeds) { for (int i = 0; i < 7; i++) { var b = at + V((float)rng.NextDouble() * 1.4f - 0.7f, 0, (float)rng.NextDouble() * 1.4f - 0.7f); float h = 1.2f + (float)rng.NextDouble() * 0.9f; var tip = b + V((float)rng.NextDouble() * 0.3f - 0.15f, h, (float)rng.NextDouble() * 0.3f - 0.15f); k.Tube(stem, b, tip, 0.022f, 4, false, 0.008f); if (i % 3 == 0) k.Tube(head, tip - V(0, 0.28f, 0), tip, 0.035f, 5); } if (rng.Next(20) == 0) yield return null; }
            // The highway's bridge: a deck beam and railings on both sides, piers in the water.
            foreach (int e in new[] { -1, 1 }) { k.Box(conc, V(-4222, -0.25f, K + e * 14.4f), V(24, 0.62f, 0.8f), 0, 0.5f, true, true); for (float x = -4234; x <= -4209.9f; x += 3) k.Block(conc, V(x, 0.05f, K + e * 14.5f), V(0.4f, 1, 0.3f)); foreach (float y in new[] { 0.55f, 1.02f }) k.Box(conc, V(-4222, y, K + e * 14.5f), V(24.4f, 0.16f, 0.24f), 0, 0.5f, true, true); Solids.Add(Rect.MinMaxRect(-4234, K + e * 14.5f - 0.2f, -4210, K + e * 14.5f + 0.2f)); } k.Box(conc, V(-4222, -0.38f, K), V(22, 0.36f, 28.6f), 0, 0.5f, false, true); foreach (float d in new[] { -10f, 0, 10 }) k.Block(conc, V(-4222, -2.2f, K + d), V(1, 1.7f, 2.4f));
            Sign(V(-4238, 1.5f, K + 15.4f), 180, "MALIBU CREEK", "#1F6B45", 2.6f, 0.5f, root); foreach (float x in new[] { -4239f, -4237 }) k.Tube(Pt("#A9B0B4", 0.6f), V(x, 0, K + 15.5f), V(x, 1.75f, K + 15.5f), 0.04f, 7);
            // Egrets in the shallows, pelicans on a sandbar.
            k.Dome(WestSand, V(-4206, -0.9f, K - 62), 9, 0.75f, 20, 3); foreach (var (x, d, yaw) in new[] { (-4246f, -40f, 40f), (-4222, -78, 200), (-4218, 60, 90), (-4226, 120, 270) }) Egret(k, V(x, Low, K + d), yaw); for (int i = 0; i < 5; i++) Pelican(k, V(-4210 + i * 2, -0.18f, K - 63 + i % 2 * 1.6f), i * 50);
            yield return null; fronts.Details.Add(d => { for (int i = 0; i < 9; i++) Duck(d, V(-4250 + i * 7, Low, K - 30 - i % 3 * 14), i * 71, i % 2 == 0); });
            var close = CloseFrontsSteps(fronts, k, new Kit(), "Lagoon"); while (close.MoveNext()) yield return null;
        }

        static void Egret(Kit k, Vector3 at, float yaw)
        {
            var t = Quaternion.Euler(0, yaw, 0); var white = Pt("#F7F6F0", 0.2f); var dark = Pt("#2A2A28", 0.3f); Vector3 P(float x, float y, float z) => at + t * V(x, y, z); foreach (int e in new[] { -1, 1 }) k.Tube(dark, P(e * 0.05f, -0.2f, e * 0.05f), P(e * 0.03f, 0.52f, 0), 0.012f, 5);
            k.Tube(white, P(0, 0.5f, -0.32f), P(0, 0.62f, -0.05f), 0.03f, 10, true, 0.12f); k.Tube(white, P(0, 0.62f, -0.05f), P(0, 0.7f, 0.16f), 0.12f, 10, true, 0.06f); k.Tube(white, P(0, 0.7f, 0.15f), P(0, 0.9f, 0.05f), 0.04f, 8); k.Tube(white, P(0, 0.9f, 0.05f), P(0, 1.13f, 0.14f), 0.034f, 8); k.Tube(white, P(0, 1.13f, 0.12f), P(0, 1.14f, 0.24f), 0.045f, 8, true, 0.03f); k.Tube(Pt("#E3A13C", 0.4f), P(0, 1.14f, 0.23f), P(0, 1.1f, 0.4f), 0.016f, 5, true, 0.004f);
        }
        static void Pelican(Kit k, Vector3 at, float yaw)
        {
            var t = Quaternion.Euler(0, yaw, 0); var brown = Pt("#6F6252", 0.15f); var pale = Pt("#E9DFC6", 0.2f); Vector3 P(float y, float z) => at + t * V(0, y, z); k.Tube(brown, P(0.22f, -0.38f), P(0.32f, -0.02f), 0.06f, 10, true, 0.19f); k.Tube(brown, P(0.32f, -0.02f), P(0.42f, 0.2f), 0.19f, 10, true, 0.09f); k.Tube(pale, P(0.42f, 0.17f), P(0.78f, 0.16f), 0.055f, 8); k.Dome(pale, P(0.75f, 0.18f), 0.075f, 0.09f, 9, 3); k.Tube(Pt("#C98A4B", 0.3f), P(0.78f, 0.22f), P(0.52f, 0.42f), 0.05f, 7, true, 0.012f); foreach (int e in new[] { -1, 1 }) k.Cyl(Pt("#4A4038", 0.3f), at + t * V(e * 0.07f, -0.05f, 0), 0.02f, 0.3f, 5);
        }

        // ---------- The Country Mart ----------

        /// The court between the shops: lawns with sycamores, a sandpit, a steel sculpture, tables under bulbs.
        IEnumerator MalibuCourtSteps()
        {
            float K = West.MalibuK, z0 = K + 87.6f, z1 = K + 128.4f; const float x0 = -4441.5f, x1 = -4270.5f; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, z0, x1, z1)); fronts.Pick = VillagePick; var path = Sf("slabs", "#D6CCBA"); var lawn = Sf("grass", "#739F48"); var curb = Sf("concrete", "#E2DACB"); float mz = (z0 + z1) / 2; k.Ground(path, Rect.MinMaxRect(x0, z0 - 0.2f, x1, z1 + 0.2f), 0.026f);
            for (int i = 0; i < 4; i++) { var r = Rect.MinMaxRect(x0 + 4 + i * 42, z0 + 6, x0 + 41 + i * 42, z1 - 6); k.Ground(lawn, r, 0.09f); foreach (float x in new[] { r.xMin, r.xMax }) k.Block(curb, V(x, 0, r.center.y), V(0.22f, 0.13f, r.height + 0.22f)); foreach (float z in new[] { r.yMin, r.yMax }) k.Block(curb, V(r.center.x, 0, z), V(r.width + 0.22f, 0.13f, 0.22f)); for (int j = 0; j < 4; j++) StreetTree(V(r.xMin + 5 + j % 2 * 27, 0.05f, r.yMin + 5 + j / 2 * 18), i * 4 + j); }
            yield return null;
            { var c = V(x0 + 64.5f, 0, mz); var steel = Pt("#C6CBCE", 0.8f); k.Cyl(curb, c, 2.6f, 0.5f, 28); for (int i = 0; i < 40; i++) { Vector3 S(int j) { float a = j * 0.314f; return c + V(Mathf.Cos(a) * (1.5f - j * 0.02f), 0.6f + j * 0.12f, Mathf.Sin(a) * (1.5f - j * 0.02f)); } k.Tube(steel, S(i), S(i + 1), 0.2f - i * 0.003f, 10, i == 0 || i == 39, 0.197f - i * 0.003f); } Solids.Add(new Rect(c.x - 2, c.z - 2, 4, 4)); }
            { var c = V(x0 + 106.5f, 0.1f, mz); k.Disc(WestSand, c + Vector3.up * 0.02f, 7, 32); k.Ring(Sf("timber", "#A8794C"), c, 7.1f, 0.24f, 32); var red = Pt("#D9472F", 0.5f); foreach (float x in new[] { -3f, 3 }) foreach (int e in new[] { -1, 1 }) k.Tube(red, c + V(x, 0, e * 1.1f), c + V(x, 2.6f, 0), 0.055f, 8); k.Tube(red, c + V(-3, 2.6f, 0), c + V(3, 2.6f, 0), 0.06f, 8); for (int i = 0; i < 4; i++) { foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#6E777B", 0.5f), c + V(-2.1f + i * 1.4f + e * 0.22f, 2.58f, 0), c + V(-2.1f + i * 1.4f + e * 0.22f, 0.52f, 0), 0.012f, 4, false); k.Box(Pt("#1D2024", 0.4f), c + V(-2.1f + i * 1.4f, 0.5f, 0), V(0.5f, 0.04f, 0.2f), 0, 0.5f, true, true); } }
            for (float x = x0 + 2; x < x1; x += 21) foreach (float z in new[] { z0 + 4.4f, z1 - 4.4f }) GlobeLamp(k, V(x, 0, z), 3.9f);
            fronts.Details.Add(d =>
            {
                var p = PenAt(d, Vector3.zero); string[] shade = { "#2F7F86", "#E3A13C", "#C8452F", "#4E7A5E" }; for (int i = 0; i < 12; i++) { float x = x0 + 8 + i * 14; BayTable(d, V(x, 0.03f, z0 + 2.6f), i * 23, shade[i % 4], "#F1EFE8"); if (i % 2 == 0) BayTable(d, V(x + 5, 0.03f, z1 - 2.6f), i * 31, shade[(i + 1) % 4], "#2B2E33"); else Bench(p, x + 5, z1 - 3.4f, 0); }
                for (int i = 0; i < 8; i++) { float x = x0 + 2 + i * 21; BulbString(d, V(x, 3.7f, z0 + 4.4f), V(x + 21 > x1 ? x : x + 21, 3.7f, z0 + 4.4f), 0.7f, 0.8f); } for (int i = 0; i < 16; i++) Shrub(p, x0 + 6 + i * 10.4f, z0 + 7, 0.42f, "5B8B45", i % 2 == 0 ? "#E07FA0" : "#F0B03C", i, 0.05f);
            });
            Sign(V(-4356, 3.6f, K + 17.2f), 180, "MALIBU COUNTRY MART", "#2F5D50", 9.6f, 0.9f, root); foreach (int e in new[] { -1, 1 }) k.Block(Sf("timber", "#7A5D40"), V(-4356 + e * 5.2f, 0, K + 17.4f), V(0.4f, 4.4f, 0.4f)); k.Box(Sf("timber", "#7A5D40"), V(-4356, 3.6f, K + 17.4f), V(10.8f, 1.2f, 0.24f), 0, 0.5f, true, true);
            var close = CloseFrontsSteps(fronts, k, lit, "Mart court"); while (close.MoveNext()) yield return null;
        }

        /// The gatehouse of the Colony, its hedge and its bar across the drive.
        IEnumerator MalibuGateSteps()
        {
            float K = West.MalibuK; var k = new Kit { Chart = true }; var wall = Sf("stucco", "#F1E7D2"); var tile = Sf("rooftile", "#B8633F"); var c = V(-4288, 0, K - 24); k.Block(wall, c, V(3.4f, 2.9f, 3.4f)); k.Cyl(tile, c + Vector3.up * 2.9f, 3.1f, 1.5f, 4, true, 0.5f, 0.05f); foreach (int e in new[] { -1, 1 }) { k.Box(FarPane, c + V(e * 1.72f, 1.7f, 0), V(0.05f, 1.2f, 2.2f), 0, 0.5f, true, true); k.Box(FarPane, c + V(0, 1.7f, e * 1.72f), V(2.2f, 1.2f, 0.05f), 0, 0.5f, true, true); } Solids.Add(new Rect(c.x - 1.7f, c.z - 1.7f, 3.4f, 3.4f));
            k.Ground(Sf("slabs", "#CDBFA6"), Rect.MinMaxRect(-4299, K - 44, -4277, K - 14.2f), 0.03f); for (int i = 0; i < 16; i++) k.Box(Pt(i % 2 == 0 ? "#C8452F" : "#F7F5EF", 0.4f), V(-4286 + 0.25f + i * 0.5f, 1, K - 22.6f), V(0.5f, 0.12f, 0.1f), 0, 0.5f, true, true); k.Block(Pt("#30343A", 0.5f), V(-4278, 0, K - 22.6f), V(0.2f, 1, 0.2f)); Sign(V(-4288, 2.55f, K - 22.2f), 0, "MALIBU COLONY", "#2F5D50", 3.2f, 0.42f, root); foreach (float x in new[] { -4297f, -4279.5f }) Palm(V(x, 0, K - 16.5f), 11);
            var steps = k.BuildSteps(root, "Colony gate", true, true); while (steps.MoveNext()) yield return null;
        }

        // ---------- The campus, the cove, the point ----------

        /// The white tower over the lawns, with the cross of light down its middle.
        IEnumerator MalibuTowerSteps()
        {
            float K = West.MalibuK; var k = new Kit { Chart = true }; var lit = new Kit(); var white = Sf("concrete", "#F1EEE4"); var c = V(-4806, 0, K + 184); k.Cyl(Sf("concrete", "#D8D0C0"), c, 9, 0.4f, 40); const float H = 38; foreach (int e in new[] { -1, 1 }) { k.Block(white, c + V(e * 1.75f, 0.4f, 0), V(2.5f, H, 1.8f)); } foreach (var (y0, y1) in new[] { (0.4f, 9f), (H - 3, H + 0.4f) }) k.Block(white, c + V(0, y0, 0), V(1.1f, y1 - y0, 1.78f)); k.Box(Sf("glass", "#A9C9D6") ?? FarPane, c + V(0, 22, 0), V(1, 26, 0.7f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) { k.Box(Pt("#DDE8EA", 0.7f), c + V(0, 28, f * 0.92f), V(4.6f, 1.1f, 0.06f), 0, 0.5f, true, true); lit.Box(Shapes.Glow(Shapes.Hex("#FFF3D2")), c + V(0, 22, f * 0.95f), V(1, 25, 0.05f), 0, 0.5f, true, true); lit.Box(Shapes.Glow(Shapes.Hex("#FFF3D2")), c + V(0, 28, f * 0.97f), V(4.6f, 1.05f, 0.05f), 0, 0.5f, true, true); } Solids.Add(new Rect(c.x - 3, c.z - 0.9f, 6, 1.8f));
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.4f; Palm(c + V(Mathf.Cos(a) * 12, 0, Mathf.Sin(a) * 12), 9 + i % 3); } Sign(c + V(0, 1.2f, -8.8f), 180, "PEPPERDINE", "#1F3F74", 6, 1, root); k.Block(white, c + V(0, 0, -8.5f), V(7, 1.9f, 0.5f)); Solids.Add(new Rect(c.x - 3.5f, c.z - 8.8f, 7, 0.6f));
            yield return null; var steps = k.BuildSteps(root, "Tower", true, true); while (steps.MoveNext()) yield return null; LitAfterDark(lit, root, "Tower light");
        }

        /// The cafe on the sand at Paradise Cove: tables and straw parasols right down to the water, a short pier.
        IEnumerator MalibuCoveSteps()
        {
            float K = West.MalibuK; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-5096, K - 110, -5004, K - 14)); fronts.Pick = WestPick; CityBuilding(k, fronts, new Rect(-5062, K - 54, 30, 13), 2, 1, 1 | 2 | 4 | 8, 0, 311, lobby: "Paradise Cove Cafe", shops: false); yield return null; CoastLot(k, lit, fronts, Rect.MinMaxRect(-5092, K - 37, -5008, K - 17)); yield return null;
            k.Ground(Sf("timber", "#B29A7A"), Rect.MinMaxRect(-5064, K - 61, -5030, K - 54), 0.05f); var straw = Sf("weave", "#C9A668"); var pole = Sf("timber", "#8E6A46"); for (int i = 0; i < 14; i++) { var c = V(-5086 + i % 7 * 12, 0, K - 72 - i / 7 * 14 - i % 2 * 3); k.Cyl(pole, c, 0.06f, 2.5f, 8); k.Cyl(straw, c + Vector3.up * 2.1f, 1.7f, 0.75f, 14, true, 0.5f, 0.05f); k.Cyl(straw, c + Vector3.up * 2, 1.75f, 0.12f, 14); }
            foreach (float x in new[] { -5090f, -5070, -5024, -5008 }) Palm(V(x, 0, K - 62), 9 + (int)-x % 3); Sign(V(-5047, 4.7f, K - 40.8f), 0, "PARADISE COVE BEACH CAFE", "#2C6CA8", 12, 1.1f, root);
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) BayTable(d, V(-5061 + i * 5.6f, 0.06f, K - 57.6f), i * 28, "#2C6CA8", "#F1EFE8"); for (int i = 0; i < 14; i++) { var c = V(-5086 + i % 7 * 12, 0, K - 72 - i / 7 * 14 - i % 2 * 3); foreach (int e in new[] { -1, 1 }) { d.Box(Sf("timber", "#C9A87A"), c + V(e * 0.95f, 0.3f, 0), V(0.6f, 0.06f, 1.7f), 0, 0.5f, true, true); d.Box(Sf("weave", i % 2 == 0 ? "#2C6CA8" : "#F0B03C"), c + V(e * 0.95f, 0.35f, 0), V(0.56f, 0.05f, 1.6f), 0, 0.5f, true, true); foreach (float z in new[] { -0.7f, 0.7f }) d.Box(pole, c + V(e * 0.95f, 0.14f, z), V(0.56f, 0.28f, 0.06f)); } } for (int i = 0; i < 4; i++) Surfboard(p, V(-5066.5f, 0, K - 53 + i * 1), Quaternion.Euler(-10, 270, 0), 2.4f + i % 2 * 0.4f, i * 2); });
            var close = CloseFrontsSteps(fronts, k, lit, "Paradise Cove"); while (close.MoveNext()) yield return null;
        }

        /// The end of Birdview Avenue: a round of paving with a rail, benches and a view down both beaches.
        IEnumerator MalibuLookoutSteps()
        {
            float K = West.MalibuK; var k = new Kit { Chart = true }; var c = V(-5211, 0, K - 155); var steel = Pt("#8E979B", 0.6f); k.Disc(Sf("slabs", "#D6CCBA"), c + Vector3.up * 0.05f, 11, 36); for (int i = 0; i < 15; i++) { float a0 = (-105 + i * 14) * Mathf.Deg2Rad, a1 = a0 + 14 * Mathf.Deg2Rad; Vector3 R(float a) => c + V(Mathf.Cos(a) * 10.4f, 0, Mathf.Sin(a) * 10.4f); Vector3 p = R(a0), q = R(a1); p.y = West.Ground(p.x, p.z) - West.DumeY; q.y = West.Ground(q.x, q.z) - West.DumeY; k.Cyl(steel, p - Vector3.up * 0.3f, 0.05f, 1.45f, 8); if (i == 14) k.Cyl(steel, q - Vector3.up * 0.3f, 0.05f, 1.45f, 8); foreach (float y in new[] { 0.4f, 0.78f, 1.12f }) k.Tube(steel, p + Vector3.up * y, q + Vector3.up * y, 0.035f, 7, false); for (int j = 0; j < 3; j++) { var m = Vector3.Lerp(p, q, (j + 0.5f) / 3); Solids.Add(new Rect(m.x - 0.55f, m.z - 0.55f, 1.1f, 1.1f)); } }
            var fronts = OpenFronts(new Rect(c.x - 11, c.z - 11, 22, 22)); fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); Bench(p, c.x + 6, c.z + 3.4f, 60); Bench(p, c.x + 6, c.z - 3.4f, 120); Bench(p, c.x, c.z - 7.4f, 180); Agave(p, c.x - 3, c.z + 7.6f, 0.9f, 3); Agave(p, c.x + 3, c.z + 7.8f, 0.8f, 5); var b = V(c.x + 8.6f, 0, c.z); d.Cyl(steel, b, 0.08f, 1.2f, 10); d.Tube(Pt("#2B3A44", 0.6f), b + V(-0.25f, 1.35f, 0), b + V(0.35f, 1.35f, 0), 0.12f, 12); }); Sign(V(c.x + 2, 0.9f, c.z + 9.4f), 180, "POINT DUME", "#4A3524", 2.6f, 0.5f, root); yield return null;
            var close = CloseFrontsSteps(fronts, k, new Kit(), "Lookout"); while (close.MoveNext()) yield return null;
        }
    }

    public partial class Life
    {
        static void MalibuSpots(System.Action<string, float, float, float, float> spot)
        {
            float K = West.MalibuK; spot("Malibu Pier", -4000, 0, K - 13, 180); spot("Malibu Country Mart", -4356, 0, K + 90, 0); spot("Topanga Canyon", -2352, 0, West.C(-2352) + 17, 0); spot("Paradise Cove", -5047, 0, K - 62, 180); spot("Point Dume", -5216, West.DumeY, K - 155, 90); spot("Zuma Beach", -5900, 0, K - 60, 180);
        }

        static void MalibuWalks(System.Action<float, float, Vector3[]> walk)
        {
            float K = West.MalibuK; Vector3 V(float x, float d, float y = 0) => new Vector3(x, y, K + d); walk(0.4f, 1, new[] { V(-3430, 12.6f), V(-4205, 12.6f) }); walk(0.4f, 1.5f, new[] { V(-4274, 12.6f), V(-4630, 12.6f) }); walk(1.2f, 3, new[] { V(-4000, -16), V(-4000, -46, West.MalibuPierY), V(-4000, -268, West.MalibuPierY) }); foreach (float d in new[] { 85.4f, 130.4f }) walk(0.6f, 3, new[] { V(-4438, d), V(-4274, d) }); walk(0.5f, 1.5f, new[] { V(-4438, 206.8f), V(-4274, 206.8f) }); foreach (int e in new[] { -1, 1 }) walk(0.4f, 1, new[] { V(-4450 + e * 7, 20), V(-4450 + e * 7, 204) }); walk(0.6f, 2, new[] { V(-5034, 213), V(-4870, 213) }); walk(0.3f, 1, new[] { V(-5390, -148.6f, West.DumeY), V(-5225, -148.6f, West.DumeY) });
            var path = new List<Vector3>(); for (float x = -1700; x > -4090; x -= 30) path.Add(new Vector3(x, 0, West.C(x) - 47.5f)); walk(1, 3, path.ToArray()); walk(1, 3, new[] { V(-5580, -47.5f), V(-6220, -47.5f) }); walk(1.6f, 2, new[] { V(-4085, -80), V(-3430, -80) }); walk(2, 2, new[] { V(-6200, -90), V(-5590, -90) });
        }

        static (string name, float hour, bool up, Vector3 eye, Vector3 target, float fov)[] MalibuViews()
        {
            float K = West.MalibuK; Vector3 P(float x, float y, float d) => new Vector3(x, y, West.C(x) + d);
            return new[]
            {
                ("1870-topanga-shack", 13f, false, P(-2340, 1.7f, 13), P(-2364, 3, 30), 70f), ("1871-topanga-canyon", 13f, false, P(-2303, 1.7f, 60), P(-2280, 8, 220), 68f), ("1872-coast-to-big-rock", 13f, false, P(-2420, 1.7f, -5), P(-2700, 14, 0), 64f), ("1873-big-rock", 13f, false, P(-2860, 1.7f, -40), P(-2900, 5, -68), 68f), ("1874-carbon-homes-sand", 13f, false, P(-3460, 1.7f, -82), P(-3530, 4, -34), 68f), ("1875-carbon-shops", 13f, false, P(-3495, 1.7f, 12.6f), P(-3560, 4, 20), 68f),
                ("1876-pier-way-on", 13f, false, P(-3992, 1.7f, -12), P(-4000, 4, -40), 70f), ("1877-pier-deck", 13f, true, P(-4001, 5.3f, -78), P(-4000, 5, -200), 68f), ("1878-pier-end", 13f, true, P(-4001, 5.3f, -262), P(-4000, 5.4f, -292), 72f), ("1879-pier-from-beach", 13f, false, P(-4060, 1.7f, -92), P(-4004, 6, -120), 68f), ("1880-adamson-house", 13f, false, P(-4112, 1.7f, -12.6f), P(-4128, 3, -26), 72f), ("1881-lagoon-bridge", 13f, false, P(-4244, 1.7f, 12.6f), P(-4214, 0, -40), 70f),
                ("1882-mart-front", 13f, false, P(-4290, 1.7f, 12.6f), P(-4370, 3.6f, 18), 68f), ("1883-mart-court", 13f, false, P(-4286, 1.7f, 90), P(-4360, 2.4f, 108), 70f), ("1884-legacy-park", 13f, false, P(-4540, 1.7f, 190), P(-4550, 2, 140), 70f), ("1885-colony-gate", 13f, false, P(-4280, 1.7f, -12.4f), P(-4292, 2, -26), 70f), ("1886-pepperdine-lawn", 13f, false, P(-4900, 1.7f, -12), P(-4870, 34, 190), 66f), ("1887-campus", 13f, false, P(-4880, 1.7f, 203), P(-4950, 6, 222), 70f),
                ("1888-paradise-cove", 13f, false, P(-5080, 1.7f, -92), P(-5050, 3, -56), 72f), ("1889-dume-homes", 13f, false, P(-5380, 1.7f, -152), P(-5330, 3, -164), 68f), ("1890-dume-lookout", 13f, false, P(-5216, 1.7f, -151), P(-5150, -14, -170), 68f), ("1891-zuma", 13f, false, P(-5760, 1.7f, -60), P(-5880, 3, -90), 68f), ("1892-malibu-from-above", 13f, true, P(-3860, 110, -330), P(-4200, 0, 40), 62f), ("1893-dume-from-above", 13f, true, P(-5000, 120, -420), P(-5330, 20, -100), 62f),
                ("1894-pier-dusk", 19.4f, false, P(-4060, 1.7f, -92), P(-4004, 6, -120), 68f), ("1895-court-night", 21.5f, false, P(-4286, 1.7f, 90), P(-4360, 2.4f, 108), 70f), ("1896-campus-night", 21.5f, false, P(-4900, 1.7f, -12), P(-4830, 34, 190), 66f), ("1897-santa-monica-far-off", 13f, true, P(-4000, 9, -268), P(0, 30, 300), 55f),
            };
        }

        void MalibuChecks(WestWalkTest walk)
        {
            float K = West.MalibuK; Vector3 P(float x, float d, float y = 0) => new Vector3(x, y, West.C(x) + d); void At(float x, float d, float y = 0) => WestRush(West.W(x, y, West.C(x) + d));
            At(-2360, 14); walk("to the fish shack", 1, P(-2340, 13), P(-2356, 20)); At(-4000, -20); walk("up the pier and to its end", 1, P(-4000, -12.5f), P(-4000, -46.5f, West.MalibuPierY), P(-4000, -280, West.MalibuPierY)); walk("under the pier", 1, P(-4060, -100), P(-3940, -100)); walk("over the creek", 1, P(-4180, 12.6f), P(-4262, 12.6f));
            At(-4356, 90); walk("into the Country Mart", 1, P(-4356, 12.6f), P(-4356, 86.5f), P(-4300, 86.5f)); walk("Cross Creek Road", 1, P(-4255, 16), P(-4255, 204)); At(-4540, 100); walk("Civic Center Way", 1, P(-4274, 206.5f), P(-4630, 206.5f)); At(-4860, 200, West.HillY); walk("up to the campus", 1, P(-4856.2f, 200, West.HillY), P(-4856.2f, 212, West.HillY), P(-4870, 212, West.HillY)); At(-5047, -60); walk("Paradise Cove", 1, P(-5100, -70), P(-5000, -66)); At(-5300, -155, West.DumeY); walk("Birdview to the lookout", 1, P(-5390, -148.8f, West.DumeY), P(-5226, -148.8f, West.DumeY), P(-5212, -155, West.DumeY)); At(-5900, -50); walk("Zuma", 1, P(-5600, -48), P(-6200, -48));
        }
    }
}
