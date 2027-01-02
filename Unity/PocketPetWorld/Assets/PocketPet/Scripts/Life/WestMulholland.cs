using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Mulholland Drive, along the crest of the Hollywood Hills from Cahuenga Pass over the 405 to Encino, and the canyon roads that climb
    /// up to it from Sunset and go down into the Valley: Laurel Canyon, Coldwater Canyon and Beverly Glen.
    public static partial class West
    {
        public static Road Mulholland, Laurel, Coldwater, Glen;
        static Road[] overHills; public static Road[] OverHills => overHills;
        /// Level ground cut into the hills beside a road: a home's garden, or a place to stop and look.
        public class Shelf { public Rect R; public float Y; public bool View; public string Place; public Vector2 Out; public int N; }
        public static readonly List<Shelf> Shelves = new List<Shelf>();
        static readonly Rect shelfBox = Rect.MinMaxRect(-1700, 380, -740, 2220);

        /// The crest as it was stood 240 metres over the city, steeper than any road climbs it.
        static float Crest(float x, float z, float h)
        {
            if (x > -1104 || x < -1700 || z < 500 || z > 2090 || h < TownY) return h;
            float w = Mathf.Max(Smooth(1180, 1290, z) * (1 - Smooth(1990, 2085, z)), (1 - Smooth(985, 1060, z)) * Smooth(520, 660, z)); return TownY + (h - TownY) * Mathf.Lerp(1, 0.46f, w * (1 - Smooth(-1200, -1104, x)));
        }

        /// Hills made to fit the roads that wind over them. How high the land wants to lie is what every stretch of road near by says, the nearest
        /// loudest, so there's no step where two bends of it face each other.
        class Fit
        {
            const float Step = 10; public float Wide = 150; public Road[] Of; public Rect Box; public System.Func<float, float, float> Town; float[,] lie;
            public Fit(Road[] of, Rect box, System.Func<float, float, float> town, float wide = 150)
            {
                Wide = wide; float reach = wide * wide * 1.156f; Of = of; Box = box; Town = town; var at = new List<Vector3>(); foreach (var r in of) for (float s = 0; s < r.Len; s += 9) { var p = r.At(s, out _); if (town(p.x, p.z) > 0) at.Add(p); }
                lie = new float[(int)(box.width / Step) + 2, (int)(box.height / Step) + 2];
                // Every point of the roads tells the squares round it, so a long road costs no more than it has to.
                int W = lie.GetLength(0), H = lie.GetLength(1); var all = new float[W, H]; float far = Mathf.Sqrt(reach);
                foreach (var p in at)
                {
                    int i0 = Mathf.Max(0, Mathf.CeilToInt((p.x - far - box.xMin) / Step)), i1 = Mathf.Min(W - 1, Mathf.FloorToInt((p.x + far - box.xMin) / Step)), j0 = Mathf.Max(0, Mathf.CeilToInt((p.z - far - box.yMin) / Step)), j1 = Mathf.Min(H - 1, Mathf.FloorToInt((p.z + far - box.yMin) / Step));
                    for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) { float x = box.xMin + i * Step, z = box.yMin + j * Step, d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z); if (d > reach) continue; d = 1 / ((d + 30) * (d + 30)); lie[i, j] += d * p.y; all[i, j] += d; }
                }
                for (int i = 0; i < W; i++) for (int j = 0; j < H; j++) lie[i, j] = all[i, j] > 0 ? lie[i, j] / all[i, j] : TownY;
            }
            public float On(float x, float z, float h)
            {
                if (x <= Box.xMin || x >= Box.xMax || z <= Box.yMin || z >= Box.yMax) return h; float town = Town(x, z); if (town <= 0) return h; float lat = 1e9f; foreach (var r in Of) if (r.Near(x, z, Wide)) lat = Mathf.Min(lat, r.Off(x, z, out _, out _)); if (lat >= Wide) return h;
                float u = (x - Box.xMin) / Step, v = (z - Box.yMin) / Step; int i = (int)u, j = (int)v; u -= i; v -= j; float y = Mathf.Lerp(Mathf.Lerp(lie[i, j], lie[i + 1, j], u), Mathf.Lerp(lie[i, j + 1], lie[i + 1, j + 1], u), v); return Mathf.Lerp(h, y, (1 - Smooth(12, Wide, lat)) * Smooth(0, 34, town));
            }
        }
        static readonly List<Fit> fits = new List<Fit>();
        static float LieOfHills(float x, float z, float h) { if (!griffithBox.Contains(new Vector2(x, z)) && !topangaBox.Contains(new Vector2(x, z)) && !highwayBox.Contains(new Vector2(x, z)) && (x > -740 || x < -1710 || z > 2230 || z < 380)) return h; foreach (var f in fits) h = f.On(x, z, h); return h; }
        /// A road climbs evenly between the heights it has to reach (metres over the sea).
        static void Even(Road r, params (float x, float y, float z)[] a)
        {
            int was = -1; float y0 = 0; foreach (var (x, y, z) in a) { int at = 0; float best = 1e9f; for (int i = 0; i < r.P.Count; i++) { float d = (r.P[i].x - x) * (r.P[i].x - x) + (r.P[i].z - z) * (r.P[i].z - z); if (d < best) { best = d; at = i; } } if (was >= 0) for (int i = was; i <= at; i++) { float t = (r.L[i] - r.L[was]) / Mathf.Max(r.L[at] - r.L[was], 0.01f); var p = r.P[i]; p.y = Mathf.Lerp(y0, y, Mathf.Lerp(t, t * t * (3 - 2 * t), 0.5f)); r.P[i] = p; } was = at; y0 = y; }
        }

        /// Where two roads cross, both lie level as far as the other one reaches, and ease back into their climb: no lip in the asphalt.
        static void Flat(Road r, float x, float z, float level = 11, float ease = 30)
        {
            int at = 0; float best = 1e9f; for (int i = 0; i < r.P.Count; i++) { float d = (r.P[i].x - x) * (r.P[i].x - x) + (r.P[i].z - z) * (r.P[i].z - z); if (d < best) { best = d; at = i; } }
            float y = r.P[at].y; for (int i = 0; i < r.P.Count; i++) { float e = Mathf.Abs(r.L[i] - r.L[at]) - level; if (e >= ease) continue; float t = Mathf.Clamp01(e / ease); var p = r.P[i]; p.y = Mathf.Lerp(y, p.y, t * t * (3 - 2 * t)); r.P[i] = p; }
        }

        static void PlanOverHills()
        {
            const float T = TownY; Vector3 P(float x, float y, float z) => new Vector3(x, T + y, z); const float S = -1666;
            Mulholland = Lay("Mulholland Dr", 5.5f, 1.4f, 2, true, P(-1536, 15, 2178), P(-1505, 18, 2140), P(-1455, 24, 2118), P(-1412, 31, 2085), P(-1420, 38, 2035), P(-1470, 46, 2012), P(-1500, 53, 1970), P(-1472, 58, 1925), P(-1432, 58, 1878), P(-1395, 62, 1835), P(-1410, 69, 1785), P(-1441, 71, 1745), P(-1428, 67, 1702), P(-1400, 62, 1668),
                P(-1385, 68, 1620), P(-1420, 77, 1580), P(-1465, 83, 1550), P(-1450, 86, 1500), P(-1400, 86, 1465), P(-1372, 80, 1425), P(-1392, 73, 1380), P(-1430, 66, 1340), P(-1415, 58, 1292), P(-1385, 52, 1245), P(-1410, 43, 1205), P(-1452, 33, 1192), P(-1447, 25.5f, 1160), P(-1430, 18.9f, 1126),
                P(-1412, 24, 1085), P(-1380, 31, 1030), P(-1405, 38, 985), P(-1455, 44, 955), P(-1440, 49, 905), P(-1395, 51, 870), P(-1410, 50, 825), P(-1460, 46, 800), P(-1492, 40, 838), P(-1530, 32, 868), P(-1565, 23, 835), P(-1610, 12, 812), P(-1645, 3.4f, 810), P(S, 0.8f, 810), P(VenturaX, 0, 810));
            Laurel = Lay("Laurel Canyon Blvd", 6, 1.4f, 2, true, P(-1050, 0, 1940), P(-1104, 1.5f, 1940), P(-1165, 9, 1928), P(-1215, 18, 1890), P(-1262, 27, 1905), P(-1310, 36, 1945), P(-1355, 45, 1932), P(-1385, 52, 1897), P(-1432, 58, 1878), P(-1478, 52, 1862), P(-1504, 44, 1824), P(-1492, 37, 1785), P(-1520, 31, 1752), P(-1565, 24, 1752), P(-1603, 15, 1778), P(-1640, 5.6f, 1790), P(S, 0.8f, 1790), P(VenturaX, 0, 1790));
            Coldwater = Lay("Coldwater Canyon Dr", 5.5f, 1.4f, 2, true, P(-1050, 0, 1680), P(-1104, 1.5f, 1680), P(-1160, 10, 1692), P(-1205, 19, 1665), P(-1232, 28, 1622), P(-1280, 37, 1606), P(-1322, 46, 1632), P(-1352, 55, 1666), P(-1400, 62, 1668), P(-1445, 56, 1655), P(-1480, 50, 1622), P(-1520, 43, 1612), P(-1552, 35, 1640), P(-1585, 25, 1666), P(-1628, 12, 1662), P(S, 1.8f, 1660), P(VenturaX, 0, 1660));
            Glen = Lay("Beverly Glen Blvd", 5.5f, 1.4f, 2, true, P(-1050, 0, 1280), P(-1104, 1.5f, 1280), P(-1160, 10, 1292), P(-1200, 19, 1325), P(-1250, 28, 1335), P(-1292, 36, 1302), P(-1335, 45, 1274), P(-1380, 53, 1280), P(-1415, 58, 1292), P(-1455, 52, 1308), P(-1500, 44, 1318), P(-1537, 36, 1290), P(-1575, 26, 1262), P(-1622, 12, 1264), P(S, 1.8f, 1270), P(VenturaX, 0, 1270));
            Even(Mulholland, (-1536, T + 15, 2178), (-1432, T + 58, 1878), (-1441, T + 70, 1745), (-1400, T + 62, 1668), (-1450, T + 85, 1500), (-1400, T + 85, 1465), (-1415, T + 52, 1292), (-1430, T + 19.36f, 1126), (-1440, T + 48, 905), (-1410, T + 49, 825), (-1660, T + 0, 810), (VenturaX, T + 0, 810));
            Even(Laurel, (-1050, T + 0, 1940), (-1106, T + 0, 1940), (-1432, T + 58, 1878), (-1660, T + 0, 1790), (VenturaX, T + 0, 1790)); Even(Coldwater, (-1050, T + 0, 1680), (-1106, T + 0, 1680), (-1400, T + 62, 1668), (-1660, T + 0, 1660), (VenturaX, T + 0, 1660)); Even(Glen, (-1050, T + 0, 1280), (-1106, T + 0, 1280), (-1415, T + 52, 1292), (-1660, T + 0, 1270), (VenturaX, T + 0, 1270));
            Flat(Mulholland, -1536, 2178); Flat(Mulholland, -1432, 1878); Flat(Mulholland, -1400, 1668); Flat(Mulholland, -1415, 1292); Flat(Mulholland, -1430, 1126, Pass.Half + 6); Flat(Laurel, -1432, 1878); Flat(Coldwater, -1400, 1668); Flat(Glen, -1415, 1292);
            overHills = new[] { Mulholland, Laurel, Coldwater, Glen }; Mulholland.Onto = new[] { Cahuenga, Pass }; Laurel.Onto = Coldwater.Onto = Glen.Onto = new[] { Mulholland };
            foreach (var r in overHills) Hill(r, r == Mulholland ? 1e4f : LaHills + 7, VaFlat.xMax - 7, 0, 40);
            fits.Clear(); fits.Add(new Fit(overHills, Rect.MinMaxRect(-1700, 640, -1090, 2220), (x, z) => { float town = Mathf.Min(LaHills - x, x + 1666); return z > 2000 ? Mathf.Min(town, Mathf.Max(LaTop - x, 2060 - z)) : town; }));
            PlanCanyon(); foreach (var r in OverHills) r.Bank = 80; Entrada.Bank = SunsetOn.Bank = 80;
            PlanShelves();
        }

        /// Found with the lay/Ridge2.cs tool: wherever a road runs fairly level and fairly straight there's room for a home or a view.
        static readonly (float x0, float z0, float x1, float z1, float y, int ox, int oz, bool view)[] shelfAt =
        {
            (-1402.1f, 2073.7f, -1369.1f, 2098.1f, 29.2f, 1, 0, false), (-1402.0f, 2042.3f, -1369.0f, 2066.7f, 33.1f, 1, 0, true), (-1540.2f, 1971.2f, -1507.2f, 1995.6f, 47.0f, -1, 0, false), (-1387.0f, 1829.4f, -1354.0f, 1853.8f, 61.2f, 1, 0, false), (-1387.4f, 1798.5f, -1354.4f, 1822.9f, 64.1f, 1, 0, false), (-1506.8f, 1531.5f, -1473.8f, 1555.9f, 81.0f, -1, 0, true), (-1372.9f, 1031.2f, -1339.9f, 1055.6f, 27.9f, 1, 0, false), (-1372.8f, 1000.5f, -1339.8f, 1024.9f, 32.0f, 1, 0, false), (-1497.0f, 941.2f, -1464.0f, 965.6f, 43.9f, -1, 0, false), (-1386.2f, 859.6f, -1353.2f, 884.0f, 48.5f, 1, 0, true), (-1455.8f, 759.5f, -1431.4f, 792.5f, 44.6f, 0, -1, false), (-1621.5f, 769.5f, -1597.1f, 802.5f, 6.0f, 0, -1, false), (-1641.2f, 817.8f, -1616.8f, 850.8f, 3.3f, 0, 1, false), (-1151.9f, 1945.3f, -1127.5f, 1978.3f, 3.0f, 0, 1, false), (-1638.6f, 1797.5f, -1614.2f, 1830.5f, 4.0f, 0, 1, false), (-1150.8f, 1699.4f, -1126.4f, 1732.4f, 4.0f, 0, 1, false), (-1370.2f, 1677.2f, -1345.8f, 1710.2f, 57.2f, 0, 1, false), (-1151.7f, 1242.7f, -1127.3f, 1275.7f, 3.4f, 0, -1, false), (-1356.0f, 1232.6f, -1331.6f, 1265.6f, 43.5f, 0, -1, false), (-1360.0f, 1282.3f, -1335.6f, 1315.3f, 44.1f, 0, 1, false),
        };
        static void PlanShelves() { Shelves.Clear(); foreach (var q in shelfAt) Shelves.Add(new Shelf { R = Rect.MinMaxRect(q.x0, q.z0, q.x1, q.z1), Y = TownY + q.y, Out = new Vector2(q.ox, q.oz), View = q.view, N = Shelves.Count }); foreach (var (n, x0, z0, x1, z1, y) in CanyonPlaces) Shelves.Add(new Shelf { R = Rect.MinMaxRect(x0, z0, x1, z1), Y = y, Place = n, N = Shelves.Count }); foreach (var q in topangaAt) Shelves.Add(new Shelf { R = Rect.MinMaxRect(q.x0, q.z0, q.x1, q.z1), Y = TownY + q.y, Out = new Vector2(q.ox, q.oz), View = q.view, N = Shelves.Count }); foreach (var q in highwayAt) Shelves.Add(new Shelf { R = Rect.MinMaxRect(q.x0, q.z0, q.x1, q.z1), Y = TownY + q.y, Out = new Vector2(q.ox, q.oz), View = q.view, N = Shelves.Count }); }

        static void HillHome(Shelf s)
        {
            if (s.View || s.Place != null) return; var at = new Vector2(s.R.center.x, s.R.center.y) - s.Out * 16.5f + s.Out * 5; Homes.Add(new Home { At = new Vector3(at.x, s.Y, at.y), Turn = Mathf.Atan2(-s.Out.x, -s.Out.y) * Mathf.Rad2Deg, Gap = 5, N = s.N * 5 + 3, Hill = true });
        }
        static void PlanHillHomes()
        {
            foreach (var s in Shelves) if (!OnHighway(s)) HillHome(s);
        }
        /// The land on and round a level place.
        static float OnShelf(float x, float z, float h)
        {
            if (!griffithBox.Contains(new Vector2(x, z)) && !shelfBox.Contains(new Vector2(x, z)) && !topangaBox.Contains(new Vector2(x, z)) && !highwayBox.Contains(new Vector2(x, z))) return h;
            foreach (var s in Shelves)
            {
                var r = s.R; float dx = PocketPet.Num.Max(r.xMin - x, x - r.xMax, 0), dz = PocketPet.Num.Max(r.yMin - z, z - r.yMax, 0); if (dx > 60 || dz > 60) continue; float e = Mathf.Sqrt(dx * dx + dz * dz); if (e < 60) h = Mathf.Clamp(h, s.Y - Mathf.Max(0, e - 1) * 0.85f, s.Y + Mathf.Max(0, e - 1) * 1.25f);
            }
            return UnderHung(x, z, h);
        }
        public static bool AtShelf(float x, float z, float pad) { if (!griffithBox.Contains(new Vector2(x, z)) && !shelfBox.Contains(new Vector2(x, z)) && !topangaBox.Contains(new Vector2(x, z)) && !highwayBox.Contains(new Vector2(x, z))) return false; foreach (var s in Shelves) if (x > s.R.xMin - pad && x < s.R.xMax + pad && z > s.R.yMin - pad && z < s.R.yMax + pad) return true; return HungNear(x, z, pad) != null; }

        // ---------- Where you can go ----------

        /// The rim of a whole net of roads and the places beside them, in one go, so it's open wherever two of them meet and shut everywhere else.
        static void Rims(EdgeAdd add, Road[] roads, List<Shelf> places, System.Func<Vector2, float> inside)
        {
            const float Off = 4;
            // Mulholland Highway ends in the middle of Topanga Canyon: past its end it opens nothing in the fence across from it.
            float OfRoad(Road r, Vector2 q) { if (!r.Near(q.x, q.y, r.Half + 30)) return 26; float o = r.Off(q.x, q.y, out _, out float s); return r == MulHwy && s > r.Len - 0.05f ? 26 : o - r.Half - Off; }
            static float OfBox(Rect r, Vector2 q) { float dx = Mathf.Max(r.xMin - q.x, q.x - r.xMax), dz = Mathf.Max(r.yMin - q.y, q.y - r.yMax); return dx > 0 && dz > 0 ? Mathf.Sqrt(dx * dx + dz * dz) : Mathf.Max(dx, dz); }
            void Run(System.Func<float, Vector2> at, float len, object self, Rim kind)
            {
                bool Free(Vector2 q) { if (inside(q) < 0) return false; foreach (var r in roads) if (OfRoad(r, q) < (r == self ? -0.3f : 0)) return false; foreach (var p in places) if (p != self && OfBox(p.R, q) < 0) return false; return true; }
                int n = Mathf.CeilToInt(len / 3); List<Vector2> run = null; bool was = false;
                float Cut(float a, float b, bool first) { for (int i = 0; i < 12; i++) { float m = (a + b) / 2; if (Free(at(m)) == first) a = m; else b = m; } return first ? a : b; }
                for (int i = 0; i <= n; i++)
                {
                    float s = len * i / n; var q = at(s); bool free = Free(q); if (free && !was) { run = new List<Vector2>(); if (i > 0) run.Add(at(Cut(len * (i - 1) / n, s, false))); }
                    if (free) { if (i % 4 == 0 || i == n || !was || kind != Rim.Fence) run.Add(q); else if (run.Count > 0) { var back = run.Count > 1 ? run[run.Count - 1] - run[run.Count - 2] : q - run[0]; if (Vector2.Angle(back, q - run[run.Count - 1]) > 5) run.Add(q); } }
                    if (!free && was) { run.Add(at(Cut(len * (i - 1) / n, s, true))); if (run.Count > 1) add(kind, null, run.ToArray()); run = null; } was = free;
                }
                if (run != null && run.Count > 1) add(kind, null, run.ToArray());
            }
            foreach (var r in roads) foreach (int e in new[] { -1, 1 }) { var road = r; Run(s => { var p = road.At(s, out _); var d = road.Dir(s - 1.5f) + road.Dir(s + 1.5f); d.y = 0; d.Normalize(); return new Vector2(p.x + d.z * e * (road.Half + Off), p.z - d.x * e * (road.Half + Off)); }, r.Len, r, Rim.Fence); }
            foreach (var p in places) { var b = p.R; Run(s => s < b.width ? new Vector2(b.xMin + s, b.yMin) : (s -= b.width) < b.height ? new Vector2(b.xMax, b.yMin + s) : (s -= b.height) < b.width ? new Vector2(b.xMax - s, b.yMax) : new Vector2(b.xMin, b.yMax - (s - b.width)), 2 * (b.width + b.height), p, LowRim(p) ? Rim.Low : Rim.Fence); }
        }
        static void PlanHillRims(EdgeAdd add)
        {
            // From the last gardens of Los Angeles to the first ones of the Valley.
            Rims(add, new[] { Pass, Cahuenga, Mulholland, Laurel, Coldwater, Glen, GettyDrive, VermontCanyon }, Shelves.FindAll(s => s.R.xMax < LaHills && s.R.xMin > -1700), q => Mathf.Min((q.y > 2067 ? LaTop : LaHills) - q.x, q.x + 1666));
        }
        /// A fence across country with a gap wherever one of the roads over the hills runs through it.
        static void Gapped(EdgeAdd add, float x, float z0, float z1, params (float z, float half)[] gaps) { float at = z0; foreach (var (z, half) in gaps) { add(Rim.Fence, null, new[] { new Vector2(x, at), new Vector2(x, z - half - 4) }); at = z + half + 4; } add(Rim.Fence, null, new[] { new Vector2(x, at), new Vector2(x, z1) }); }
    }
}
