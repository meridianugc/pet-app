using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Along the country roads round Norrhamn: farms and cottages wherever the road runs straight and there's
    /// room, the village of Ekby with its church and shop, the forestry yard in Sjöskogen, a campsite by the
    /// lake, places to stop, signs, wires and a moose or two.
    public static partial class Norrhamn
    {
        /// Ground (local) that's spoken for, so no forest grows on it.
        static readonly List<Rect> keep = new List<Rect>();

        static bool Open(Rect r)
        {
            foreach (var o in keep) if (o.Overlaps(r)) return false;
            foreach (var o in Lakes) if (Rect.MinMaxRect(o.xMin - 5, o.yMin - 5, o.xMax + 5, o.yMax + 5).Overlaps(r)) return false;
            for (float x = r.xMin; ; x = Mathf.Min(x + 5, r.xMax))
            {
                for (float z = r.yMin; ; z = Mathf.Min(z + 5, r.yMax))
                {
                    var q = new Vector2(L.Origin.x + x, L.Origin.y + z);
                    if (L.Hit(q) || L.OnWater(q) || L.NearWay(q, 1.6f) != null || Mathf.Abs(Height(x, z)) > 0.05f) return false;
                    if (z >= r.yMax) break;
                }
                if (x >= r.xMax) break;
            }
            return Mathf.Abs(r.center.x) < 2960 && Mathf.Abs(r.center.y) < 1460;
        }

        static IEnumerator Roadside()
        {
            keep.Clear(); var rng = new System.Random(3131); float R2(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var look = RoadLook();
            Town.EuroSite Site(float x, float z, int turn) => new Town.EuroSite { L = L, X = x, Z = z, Turn = turn, K = K };
            foreach (var r in Lakes) keep.Add(Rect.MinMaxRect(r.center.x - 20, r.yMin - 27, r.center.x + 14, r.yMin));
            keep.Add(Rect.MinMaxRect(Town.EuroRun0 - 15, -1300, Town.EuroRun1 + 15, -1180)); keep.Add(Rect.MinMaxRect(-2790, -1180, -1610, -905));                                  // the airport
            keep.Add(Rect.MinMaxRect(NX0 - 24, NZ0, NX1 + 24, NZ1 + 24)); keep.Add(StadsTip);      // the city
            keep.Add(Rect.MinMaxRect(-70, NZ1 + 20, 270, 1500));      // the hill over the railway

            // Ekby: the church on its hill road, the shop on the corner, houses down the street.
            var church = Site(1925, 1400, 3); keep.Add(church.Box(-26, -18, 26, 38)); Town.EuroChurch(church);
            L.Spots.Add(("Ekby kyrka", church.P(-3, -19), church.Yaw(0))); L.Pins.Add((new Vector2(church.P(0, 0).x, church.P(0, 0).z), Shapes.Hex("#6E7A8C"), "Ekby kyrka"));
            Shop(Site(1690, 676, 0)); yield return null;
            int n = 0;
            for (float x = 1735; x < 2380; x += 33)
                foreach (int side in new[] { 0, 2 })
                {
                    if (rng.NextDouble() < 0.16f) continue;
                    // Set back from wherever the road runs just there.
                    var way = L.Ways.Find(w => w.Name == "Östra Landsvägen"); float zr = 644; foreach (var p in way.P) if (p.y - L.Origin.y > 500 && Mathf.Abs(p.x - L.Origin.x - x) < 12) { zr = p.y - L.Origin.y; break; }
                    var s = Site(x, zr + (side == 0 ? 25 : -25), side); var box = s.Box(-14, -18, 14, 16);
                    if (!Open(box)) continue;
                    Town.EuroHomestead(s, 21, 100 + n++); keep.Add(box);
                }
            for (float x = 1650; x < 2380; x += 34) Town.EuroLamp(L, P(x, 638), 2);
            L.Districts.Insert(0, (L.R(1560, 560, 2420, 720), "Ekby")); L.Spots.Add(("Ekby village", P(1722, 660), 0));
            yield return null;

            ForestryYard(); Campsite(); RestStop(P(-2126, -470)); yield return null;

            // Farms and cottages by the rest of the roads.
            var skip = new HashSet<string> { "Flygplatsvägen", "Terminalvägen", "Parkeringsvägen", "Slussbacken", "Katarinabacken", "Sjöbacken", "Danviksbacken" };
            foreach (var w in new List<Abroad.Way>(L.Ways))
            {
                if (w.Kind == Town.WayStreet || skip.Contains(w.Name)) continue;
                bool woods = w.Box.yMax < L.Origin.y - 200;
                for (float s = R2(30, 80); s < w.Len - 30; )
                {
                    var c = w.At(s, out var d); int turn = Mathf.Abs(d.x) > 0.985f ? (rng.Next(2) == 0 ? 0 : 2) : Mathf.Abs(d.y) > 0.985f ? (rng.Next(2) == 0 ? 1 : 3) : -1;
                    if (turn < 0) { s += 18; continue; }
                    float lx = c.x - L.Origin.x, lz = c.y - L.Origin.y; bool put = false;
                    for (int tries = 0; tries < 2 && !put; tries++, turn = (turn + 2) % 4)
                    {
                        // A farm needs a field behind it; in the woods it's mostly cottages.
                        if (rng.NextDouble() < (woods ? 0.18f : 0.5f))
                        {
                            float back = w.Width / 2 + 38, deep = R2(46, 86); var s1 = Site(0, 0, turn); var off = s1.At(0, back); var farm = Site(lx + off.x, lz + off.y, turn); var box = farm.Box(-42, -34, 43, 23 + deep);
                            if (Open(box)) { Town.EuroFarm(farm, 37, deep, n % 3 == 0 ? 0 : n % 3 == 1 ? 1 : 2, n); keep.Add(box); n++; put = true; break; }
                        }
                        { float back = w.Width / 2 + 21; var off = Site(0, 0, turn).At(0, back); var home = Site(lx + off.x, lz + off.y, turn); var box = home.Box(-15, -18, 15, 16); if (Open(box)) { Town.EuroHomestead(home, 20.4f, n++); keep.Add(box); put = true; break; } }
                    }
                    s += put ? woods ? R2(170, 300) : R2(75, 170) : 25;
                }
                yield return null;
            }

            // Signs: names of places where roads part, speeds, moose, and buses.
            void Post(string road, float along, bool right, int kind, string text)
            {
                var w = L.Ways.Find(o => o.Name == road); if (w == null) return; if (along < 0) along += w.Len; var c = w.At(along, out var d); var side = new Vector2(d.y, -d.x) * (right ? 1 : -1); var q = c + side * (w.Width / 2 + (kind == 3 ? 3.6f : 2.1f)); var into = right ? d : -d;
                if (L.OnWater(q) || L.NearWay(q, 0.3f) != null) return;
                Town.EuroSignPost(L, new Vector3(q.x, Height(q.x - L.Origin.x, q.y - L.Origin.y), q.y), into, kind, text, look);
            }
            Post("Flygplatsvägen", 60, true, 3, "STOCKHOLM 14"); Post("Flygplatsvägen", 40, true, 1, "80"); Post("Flygplatsvägen", 95, true, 3, "SJÖSKOGEN 1"); Post("Flygplatsvägen", 200, true, 2, ""); Post("Flygplatsvägen", 330, false, 2, ""); Post("Flygplatsvägen", 560, false, 3, "FLYGPLATS 2"); Post("Flygplatsvägen", 700, true, 3, "GAMLA ÖYA 12"); Post("Flygplatsvägen", -180, true, 1, "60"); Post("Flygplatsvägen", -120, false, 3, "FLYGPLATS 5");
            Post("Söder Strandväg", 60, true, 3, "SÖDER"); Post("Söder Strandväg", 200, false, 1, "70");
            foreach (var (road, at) in new[] { ("Storsjövägen", 90f), ("Lillsjövägen", 80f), ("Mälsåkersvägen", 60f), ("Norra Ringen", 80f), ("Östra Landsvägen", 260f), ("Granviksvägen", 70f) }) { Post(road, at, true, 1, "70"); Post(road, -at, false, 1, "70"); Post(road, at + 170, true, 2, ""); Post(road, -at - 260, false, 2, ""); }
            Post("Mälsåkersvägen", 30, false, 3, "STOCKHOLM"); Post("Östra Landsvägen", 45, true, 3, "EKBY 1"); Post("Östra Landsvägen", 150, true, 1, "40"); Post("Östra Landsvägen", 820, true, 3, "GRANVIK 3"); Post("Norra Ringen", 40, true, 3, "TÄLTVIK 1"); Post("Granviksvägen", -30, false, 3, "EKBY KYRKA");
            foreach (var (road, at) in new[] { ("Flygplatsvägen", 480f), ("Söder Strandväg", 700f), ("Östra Landsvägen", 210f), ("Östra Landsvägen", 600f), ("Mälsåkersvägen", 420f), ("Norra Ringen", 1400f), ("Storsjövägen", 520f) }) BusStop(road, at);
            foreach (var (road, off) in new[] { ("Östra Landsvägen", 7.5f), ("Mälsåkersvägen", -7.5f), ("Granviksvägen", 7f), ("Storsjövägen", 7f), ("Lillsjövägen", -7f), ("Norra Ringen", -8f), ("Ekbacksvägen", 5f), ("Tallbacken", 5f) }) { var w = L.Ways.Find(o => o.Name == road); if (w != null) Town.EuroWires(L, w, off, 20, w.Len - 15, K, Height, look); }
            yield return null;

            // Moose at the edge of the woods, boulders and fallen trunks in them.
            int moose = 0;
            foreach (var (road, at, off) in new[] { ("Storsjövägen", 330f, 13f), ("Storsjövägen", 338f, 17f), ("Lillsjövägen", 500f, -14f), ("Norra Ringen", 900f, 15f), ("Mälsåkersvägen", 1300f, -14f), ("Granviksvägen", 500f, 14f), ("Tallbacken", 260f, 12f) })
            {
                var w = L.Ways.Find(o => o.Name == road); if (w == null || at > w.Len) continue; var c = w.At(at, out var d); var q = c + new Vector2(d.y, -d.x) * off; float x = q.x - L.Origin.x, z = q.y - L.Origin.y;
                var spot = Rect.MinMaxRect(x - 2, z - 2, x + 2, z + 2); if (!Open(spot)) continue;
                Town.EuroMoose(L, P(x, z), R2(0, 360), moose++ % 2 == 0); keep.Add(Rect.MinMaxRect(x - 6, z - 6, x + 6, z + 6));
            }
            for (int i = 0; i < 520; i++)
            {
                bool south = i % 3 == 0; float x = south ? R2(-2960, -1430) : R2(-2960, 2960), z = south ? R2(-1300, -300) : R2(200, 1460); var spot = Rect.MinMaxRect(x - 3, z - 3, x + 3, z + 3);
                if (!Open(spot)) continue;
                Town.EuroForestFloor(L, P(x, z), i); if (i % 3 < 2) Solid(x - 1, z - 1, x + 1, z + 1);
                if (i % 40 == 0) yield return null;
            }
        }

        /// The country shop: a yellow house with a sign, two pumps under a roof, a notice board and crates of apples.
        static void Shop(Town.EuroSite s)
        {
            keep.Add(s.Box(-30, -36, 30, 18));
            Town.EuroCottage(L, s.Box(-8, 0, 8, 10), 0, s.Side(0), "#E3C46E", 2, 0, 7, false); s.Ground(asphalt, -26, -24, 26, -2, 0.035f, 0.25f);
            var up = Vector3.up; var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.45f); var pumpM = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.5f); var c = s.P(16, -12); s.Solid(14.6f, -13, 17.4f, -11);
            Town.EuroThing(L, c, 6, 5, (k, p) =>
            {
                k.Box(concrete, p + up * 0.09f, new Vector3(6, 0.18f, 1.3f)); foreach (int e in new[] { -1, 1 }) k.Cyl(white, p + new Vector3(e * 2.6f, 0.18f, 0), 0.12f, 4, 10); k.Box(white, p + up * 4.35f, new Vector3(9, 0.4f, 6), 0, 0.5f, true, true); k.Box(red, p + up * 4.35f, new Vector3(9.06f, 0.16f, 6.06f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(lamp, p + new Vector3(-3 + i * 2, 4.13f, 0), new Vector3(0.9f, 0.04f, 0.5f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { var q = p + new Vector3(e * 1.1f, 0.18f, 0); k.Box(pumpM, q + up * 0.85f, new Vector3(0.75f, 1.7f, 0.5f), 0, 0.5f); k.Box(red, q + up * 1.8f, new Vector3(0.8f, 0.24f, 0.54f), 0, 0.5f); foreach (int f in new[] { -1, 1 }) { k.Box(dark, q + new Vector3(0, 1.32f, f * 0.255f), new Vector3(0.5f, 0.32f, 0.02f)); k.Box(lamp, q + new Vector3(0, 1.36f, f * 0.268f), new Vector3(0.36f, 0.1f, 0.01f)); k.Tube(dark, q + new Vector3(0.38f, 1.1f, f * 0.12f), q + new Vector3(0.5f, 0.35f, f * 0.12f), 0.02f, 5, false); k.Tube(dark, q + new Vector3(0.5f, 0.35f, f * 0.12f), q + new Vector3(0.42f, 0.95f, f * 0.2f), 0.02f, 5, false); } }
            });
            Town.EuroThing(L, s.P(-11.5f, -1.4f), 1.4f, 2.2f, (k, p) => { foreach (int e in new[] { -1, 1 }) k.Box(wood, p + new Vector3(e * 0.9f, 1, 0), new Vector3(0.1f, 2, 0.1f)); k.Box(wood, p + up * 1.4f, new Vector3(1.8f, 1.1f, 0.06f), 0, 0.5f, true, true); k.Gable(tin, wood, p + up * 2, 2.1f, 0.5f, 0.22f, 0, 0.05f); for (int i = 0; i < 7; i++) k.Box(Shapes.Mat(Shapes.Hex(new[] { "#F4F1EA", "#F2D13A", "#BFD8E8", "#F4F1EA", "#E8B7A8" }[i % 5]), 0.1f), p + new Vector3(-0.66f + i % 4 * 0.42f, 1.62f - i / 4 * 0.45f, -0.04f), new Vector3(0.3f, 0.38f, 0.01f), Quaternion.Euler(0, 0, i * 37 % 9 - 4), Vector2.one, true, true); });
            for (int i = 0; i < 4; i++) { int h = i; Town.EuroThing(L, s.P(3.4f + i * 1.05f, -0.9f), 0.6f, 0.9f, (k, p) => { k.Box(wood, p + up * 0.32f, new Vector3(0.9f, 0.6f, 0.6f)); for (int j = 0; j < 15; j++) k.Dome(Shapes.Mat(Shapes.Hex(new[] { "#C8322E", "#7DA83E", "#E08A2E", "#8A5A3A" }[h]), 0.4f), p + new Vector3(-0.34f + j % 5 * 0.17f, 0.6f, -0.18f + j / 5 * 0.18f), 0.085f, 0.1f, 7, 2); }); }
            Town.EuroPicnic(L, s.P(-14, -5), 0); Town.EuroFlag(L, s.P(-22, 2)); foreach (float x in new[] { -20f, -16.5f }) { Town.EuroCar(L, s.P(x, -14, 0.03f), 0, x < -18 ? 1 : 0); s.Solid(x - 0.9f, -16.2f, x + 0.9f, -11.8f); }
            foreach (int e in new[] { -1, 1 }) Town.EuroTree(L, s.P(e * 24, 6), Town.EuroPlant.Birch, 12); for (int i = 0; i < 6; i++) if (i < 2 || i > 3) Town.EuroTree(L, s.P(-7 + i * 2.8f, -0.8f), Town.EuroPlant.Flowers, 0.8f);
        }

        /// Sjöskogen's forestry yard by the airport road: log piles, seedlings in trays, the harvester's shed.
        static void ForestryYard()
        {
            var s = new Town.EuroSite { L = L, X = -2176, Z = -556, Turn = 3, K = K }; var box = s.Box(-32, -22, 28, 26); keep.Add(box);
            s.Ground(Surf.Get("gravel", "#A6987E", 1, true) ?? sand, -30, -20.4f, 26, 24, 0.028f, 0.5f);
            Town.EuroCottage(L, s.Box(8, 12, 22, 21), 0, s.Side(0), "#8E2A20", 1, 1, 21, false);
            for (int i = 0; i < 4; i++) { Town.EuroLogs(L, s.P(-22 + i * 8.4f, 15, 0), s.Yaw(0), 5 + i % 2, i == 2); s.Solid(-25.6f + i * 8.4f, 12.3f, -18.4f + i * 8.4f, 17.7f); if (i < 3) { Town.EuroLogs(L, s.P(-26, -6 + i * 6.6f, 0), s.Yaw(0), 4, i == 1); s.Solid(-29.6f, -8.7f + i * 6.6f, -22.4f, -3.3f + i * 6.6f); } }
            Town.EuroTractor(L, s.P(2, 3, 0.02f), s.Yaw(120), 1); s.Solid(0, 1, 4, 5); Town.EuroCar(L, s.P(16, 4, 0.02f), s.Yaw(90), 1); s.Solid(13.8f, 3, 18.2f, 5);
            var green = Shapes.Mat(Shapes.Hex("#4E7A34"), 0.08f); var tray = Shapes.Mat(Shapes.Hex("#2E3236"), 0.2f);
            for (int i = 0; i < 6; i++) Town.EuroThing(L, s.P(12 + i % 3 * 2.3f, -4 - i / 3 * 1.8f), 1.2f, 0.6f, (k, p) => { k.Box(tray, p + Vector3.up * 0.1f, new Vector3(1.5f, 0.2f, 1.5f)); for (int j = 0; j < 36; j++) k.Cyl(green, p + new Vector3(-0.6f + j % 6 * 0.24f, 0.2f, -0.6f + j / 6 * 0.24f), 0.07f, 0.3f, 5, false, 0.5f, 0.01f); });
            L.Pins.Add((new Vector2(s.P(0, 0).x, s.P(0, 0).z), Shapes.Hex("#4E7A34"), "Forestry yard"));
        }

        /// Tents and caravans on the grass between the ring road and the lake.
        static void Campsite()
        {
            var s = new Town.EuroSite { L = L, X = -1755, Z = 1060, Turn = 3, K = K }; keep.Add(s.Box(-74, -52, 74, 46));
            var stone = Surf.Get("gravel", "#B9A98A", 1, true) ?? sand; s.Ground(stone, -2.4f, -50, 2.4f, 34, 0.03f, 0.5f); s.Ground(stone, -66, -8, 66, -4, 0.032f, 0.5f);
            Town.EuroCottage(L, s.Box(6, -32, 20, -23), 0, s.Side(0), "#D9B457", 1, 1, 33, false); Town.EuroFlag(L, s.P(-6, -40)); Town.EuroFlag(L, s.P(-10, -40));
            for (int i = 0; i < 9; i++) { float x = -60 + i * 15; if (Mathf.Abs(x) < 6) continue; Town.EuroCaravan(L, s.P(x, 3), s.Yaw(180), i); Town.EuroCar(L, s.P(x - 4.6f, 2, 0.02f), s.Yaw(0), i % 2); s.Solid(x - 5.5f, 0, x - 3.7f, 4); }
            for (int i = 0; i < 16; i++) { float x = -62 + i % 8 * 17.4f, z = i < 8 ? -16 : 24 + i % 3 * 3; if (Mathf.Abs(x) < 6 || (z < 0 && x > 0 && x < 26)) continue; Town.EuroTent(L, s.P(x, z), s.Yaw(i * 53), i); if (i % 3 == 0) Town.EuroPicnic(L, s.P(x + 4.6f, z), s.Yaw(i * 20)); }
            var up = Vector3.up; var fire = Shapes.Glow(Shapes.Hex("#FF9A3C"));
            Town.EuroThing(L, s.P(-26, 14), 3, 1, (k, p) => { for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Dome(granite, p + new Vector3(Mathf.Cos(a) * 0.8f, 0, Mathf.Sin(a) * 0.8f), 0.22f, 0.26f, 6, 2); } for (int i = 0; i < 5; i++) { float a = i * 1.257f; k.Tube(bark, p + new Vector3(Mathf.Cos(a) * 0.5f, 0.05f, Mathf.Sin(a) * 0.5f), p + up * 0.55f, 0.06f, 6); k.Cyl(fire, p + new Vector3(Mathf.Cos(a) * 0.16f, 0.1f, Mathf.Sin(a) * 0.16f), 0.11f, 0.5f + i % 3 * 0.12f, 6, false, 0.5f, 0.01f); } for (int i = 0; i < 3; i++) { float a = i * 2.1f; var c = p + new Vector3(Mathf.Cos(a) * 2.2f, 0.25f, Mathf.Sin(a) * 2.2f); var o = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.9f; k.Tube(bark, c - o, c + o, 0.22f, 9); } });
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) Town.EuroTree(L, s.P(e * (12 + i * 11), 36 + i % 2 * 4), i % 3 == 2 ? Town.EuroPlant.Pine : Town.EuroPlant.Birch, 10 + i % 3);
            for (int i = 0; i < 7; i++) Town.EuroLamp(L, s.P(-60 + i * 20, -9.2f), 2);
            L.Spots.Add(("Tältvik campsite", s.P(4, -30), s.Yaw(0))); L.Pins.Add((new Vector2(s.P(0, 0).x, s.P(0, 0).z), Shapes.Hex("#4E8A6A"), "Tältvik campsite"));
        }

        /// A place to stop by the airport road: tables, a map on a board, somebody's car.
        static void RestStop(Vector3 world)
        {
            var s = new Town.EuroSite { L = L, X = world.x - L.Origin.x, Z = world.z - L.Origin.y, Turn = 1, K = K }; keep.Add(s.Box(-24, -20, 24, 14));
            s.Ground(asphalt, -20, -18.4f, 20, -8, 0.05f, 0.25f); for (int i = 0; i < 9; i++) s.Ground(white, -14 + i * 3.4f, -13, -13.88f + i * 3.4f, -8.2f, 0.062f, 0.5f);
            Town.EuroCar(L, s.P(-5.4f, -10.8f, 0.05f), s.Yaw(0), 1); s.Solid(-6.3f, -13, -4.5f, -8.6f); for (int i = 0; i < 3; i++) Town.EuroPicnic(L, s.P(-12 + i * 10, 0), s.Yaw(i * 14 - 10));
            Town.EuroThing(L, s.P(4, -5.6f), 1.8f, 2.6f, (k, p) => { var q = Quaternion.Euler(0, s.Yaw(0), 0); foreach (int e in new[] { -1, 1 }) k.Box(wood, p + q * new Vector3(e * 1.2f, 1.2f, 0), new Vector3(0.12f, 2.4f, 0.12f), q, Vector2.one); k.Box(white, p + q * new Vector3(0, 1.5f, 0), new Vector3(2.3f, 1.4f, 0.06f), q, Vector2.one, true, true); k.Gable(tin, wood, p + Vector3.up * 2.4f, 2.8f, 0.7f, 0.3f, s.Yaw(0), 0.06f); var land = Shapes.Mat(Shapes.Hex("#9DC58A"), 0.1f); var blue = Shapes.Mat(Shapes.Hex("#7DB9DC"), 0.1f); var road = Shapes.Mat(Shapes.Hex("#E0A33A"), 0.1f); foreach (int f in new[] { -1, 1 }) { k.Box(land, p + q * new Vector3(0, 1.5f, f * 0.035f), new Vector3(2.1f, 1.2f, 0.01f), q, Vector2.one, true, true); k.Box(blue, p + q * new Vector3(0.3f, 1.4f, f * 0.042f), new Vector3(1.2f, 0.4f, 0.01f), q, Vector2.one, true, true); k.Box(road, p + q * new Vector3(-0.5f, 1.5f, f * 0.045f), new Vector3(0.05f, 1.1f, 0.01f), q, Vector2.one, true, true); k.Box(road, p + q * new Vector3(0, 1.72f, f * 0.045f), new Vector3(1.9f, 0.05f, 0.01f), q, Vector2.one, true, true); } });
            Town.EuroThing(L, s.P(10, -5.4f), 0.5f, 1.1f, (k, p) => { k.Cyl(tin, p, 0.28f, 0.9f, 12); k.Cyl(steel, p + Vector3.up * 0.9f, 0.3f, 0.08f, 12, true, 0.5f, 0.2f); }); for (int i = 0; i < 4; i++) Town.EuroTree(L, s.P(-18 + i * 12, 8), Town.EuroPlant.Birch, 10 + i % 2 * 2);
        }

        /// A glass shelter with a bench and its sign, on a paved lip beside the road.
        static void BusStop(string road, float at)
        {
            var w = L.Ways.Find(o => o.Name == road); if (w == null || at > w.Len - 10) return; var c = w.At(at, out var d); var side = new Vector2(d.y, -d.x); var q = c + side * (w.Width / 2 + 3.4f); float x = q.x - L.Origin.x, z = q.y - L.Origin.y;
            if (L.OnWater(q) || L.Hit(q) || L.NearWay(q, 1) != null || Mathf.Abs(Height(x, z)) > 0.05f) return;
            var turn = Quaternion.LookRotation(new Vector3(side.x, 0, side.y)); var up = Vector3.up; keep.Add(Rect.MinMaxRect(x - 4, z - 4, x + 4, z + 4)); L.Solid(new Rect(q.x - 0.7f, q.y - 0.7f, 1.4f, 1.4f));
            Town.EuroThing(L, P(x, z), 2.6f, 2.7f, (k, p) =>
            {
                Vector3 A(float ax, float ay, float az) => p + turn * new Vector3(ax, ay, az); void B(Material m, float ax, float ay, float az, float sx, float sy, float sz) => k.Box(m, A(ax, ay, az), new Vector3(sx, sy, sz), turn, Vector2.one * 0.5f, true, true);
                B(slabs, 0, 0.05f, -0.7f, 5, 0.12f, 3.2f); foreach (int e in new[] { -1, 1 }) { B(dark, e * 1.6f, 1.25f, 0.6f, 0.08f, 2.4f, 0.08f); B(dark, e * 1.6f, 1.25f, -0.6f, 0.08f, 2.4f, 0.08f); B(glass, e * 1.6f, 1.3f, 0, 0.03f, 1.9f, 1.1f); } B(glass, 0, 1.3f, 0.6f, 3.1f, 1.9f, 0.03f); B(dark, 0, 2.5f, -0.05f, 3.6f, 0.1f, 1.7f); B(wood, 0, 0.55f, 0.32f, 2.2f, 0.06f, 0.4f); foreach (int e in new[] { -1, 1 }) B(dark, e * 0.8f, 0.32f, 0.32f, 0.06f, 0.44f, 0.34f); B(white, -1.05f, 1.45f, 0.56f, 0.6f, 0.9f, 0.03f);
            });
            var post = c + side * (w.Width / 2 + 1.9f) + d * 2.9f; Town.EuroSignPost(L, new Vector3(post.x, 0, post.y), d, 4, "", RoadLook());
        }
    }
}
