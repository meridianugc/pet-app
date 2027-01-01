using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The other capitals of Europe, one per country. They share a street plan, a station and this box of parts: steeples, onion domes, castles, town halls,
    /// rooms to walk into, a square with a stage. What makes each one itself (its hill, its river, the thing on its postcards) stands in CityCapitals*.cs.
    public abstract partial class Capital : EastCity
    {
        /// Everything about a capital that's only words and colors.
        public class Card
        {
            public string Id, Name, Tongue, Hello, Thanks, Rent = "RENT A CAR", Air = "#1F3F8E", Look, Old, Paving = "#A8A296", Grass = "#74994C", Awning = "#8E1F24", Ticket = "TICKETS", Cafe = "CAFÉ", Flowers = "FLOWERS", Water = "#4E7E86", Roof = "#A2492E", Light = "#E6DECB", Dark = "#A69C88", Red = "#A2503A", Stair = "1";
            public string[] Posters, Ups, Acrosses, Stalls; public float X, Z; public int Low = 3, High = 5; public Town.EuroPlant Street = Town.EuroPlant.Linden, Yard = Town.EuroPlant.Linden, BankA = Town.EuroPlant.Linden, BankB = Town.EuroPlant.Birch; public bool Rails = true;
            /// What they eat: the dish (LifeEuroHomes.cs) and its sign.
            public (string dish, string sign, string ink, string board)[] Eat; public string Home, HomeInk = "#F4F1E8", HomeBoard = "#5A3A24";
            /// One thing to do at the sight everyone comes for: where, what it says.
            public (float x, float y, float z, string name, string act, int minutes, Need need, float gain, int cost, string line, string done) Do;
            public (float x, float z, string name, float tempo, string a, string b)? Party;
            /// Where the tour takes its pictures: from, to (meters over sea level), how wide, at what hour.
            public (string, Vector3, Vector3, float, float)[] Views;
        }
        protected abstract Card Write(); Card card; public Card Its => card ??= Write();
        public override string Id => Its.Id; public override string Name => Its.Name; public override string Language => Its.Tongue; public override string Hello => Its.Hello; public override string Thanks => Its.Thanks;
        public override Vector2 Origin => new Vector2(Its.X, Its.Z); public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 600); protected override Rect City => Rect.MinMaxRect(-312, -296, 312, 216);
        public override bool Rails => Its.Rails; protected override float SX => -240; protected override float SZ => 40; protected override float HillReach => 88;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => Its.Rent; protected override string AirPaint => Its.Air;
        protected override string Look => Its.Look; protected override string Grand => Its.Look; protected override string LookAt(float x, float z) => x < -54 && z < -88 ? Its.Old ?? Its.Look : Its.Look;
        protected override (int, int) Floors(float x, float z) => x < -54 && z < -88 ? (2, Mathf.Max(3, Its.High - 1)) : (Its.Low, Its.High); protected override (int a, int b) Lots => (3, 6);
        protected override string Paving => Its.Paving; protected override string Grass => Its.Grass; protected override string Awning => Its.Awning;
        protected override Town.EuroPlant StreetTree => Its.Street; protected override Town.EuroPlant YardTree => Its.Yard; protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Its.BankA, Its.BankB, Its.BankA);
        protected override string TicketSign => Its.Ticket; protected override string CafeSign => Its.Cafe; protected override string Stairs => Its.Stair; protected override string[] Posters => Its.Posters; protected override string[] UpNames => Its.Ups; protected override string[] AcrossNames => Its.Acrosses;
        protected override string Flowers => Its.Flowers; protected override string[] StallNames => Its.Stalls; protected override Material Flat => roof; protected override Material Lead => iron;
        protected override float FineTo => 17; protected const float Low = -1.3f; protected override float WaterY(float x, float z) => Low; protected override Material FarGround(float x, float z) => grass;
        public Vector3 At3(float x, float y, float z) => new Vector3(Its.X + x, y, Its.Z + z);
        protected Material shingle, snowM, blueF, yellowF, greenF, blackG, cloth, field;

        protected static float Rough(float x, float z) => Mathf.Sin(x * 0.012f + z * 0.008f + 4) * 0.5f + Mathf.Sin(x * 0.027f - z * 0.019f) * 0.3f + Mathf.Sin(z * 0.043f + x * 0.013f) * 0.2f;
        /// Hills the way each country has them; the airport's strip stays flat whatever they say.
        protected abstract float Rise(float x, float z); protected override float Hills(float x, float z) => z < -888 ? 0 : Rise(x, z) * Soft(-888, -800, z);
        protected override Material Cover(float x, float z, float slope) => slope > 1.05f ? rock : slope < 0.4f && Height(x, z) < 1 && Rough(x * 3, z * 3) > 0.45f ? field : grass;

        // ---------- The plan ----------

        protected override void Plan()
        {
            yards.Clear(); HillsBegin(); IberBegin(); MosqueBegin(); lime = EuroTex.Stone(Its.Light, 1.2f); limeD = EuroTex.Stone(Its.Dark, 1.1f); brickR = EuroTex.Brick(Its.Red); brickP = EuroTex.Brick("#BC8060"); granite = limeD; lioz = lime; copperG = M("#7FAE98", 0.35f); concrete = Surf.Get("concrete", "#B4AEA2", 1) ?? M("#B4AEA2", 0.1f); concreteD = Surf.Get("concrete", "#86807A", 1) ?? M("#86807A", 0.1f);
            plaster = Surf.Get("stucco", "#F2ECDE", 1) ?? M("#F2ECDE"); ochre = Surf.Get("stucco", "#DDB46A", 1) ?? M("#DDB46A"); bronze = M("#4E6256", 0.55f); mosaic = Surf.Get("mosaic", "#D9AE4E", 1) ?? gilt; redV = M("#A8202E", 0.35f); parquet = Surf.Get("planks", "#8A5E38", 1) ?? wood; field = Surf.Get("grass", "#A9AC58", 1, true) ?? grass; telha = Surf.Get("rooftile", Its.Roof, 1) ?? tileR; asph = Surf.Get("asphalt", "#565656", 1) ?? asphalt; azulejo = TilePattern(0); pretaP = Surf.Get("cobble", "#3A3C40", 1) ?? dark; slate = Surf.Get("rock", "#6E6860", 1) ?? rock; water = EuroTex.Water(Its.Water);
            shingle = Surf.Get("shingle", "#5A5048", 1) ?? wood; snowM = Surf.Get("snow", "#EEF3F6", 1) ?? white; blueF = M("#1F3F8E", 0.3f); yellowF = M("#F2C230", 0.3f); greenF = M("#2E6E4E", 0.3f); blackG = M("#23272B", 0.75f); cloth = M(Its.Awning, 0.1f);
            TowerCity.Towers.Clear(); TowerCity.Leaps.Clear(); TowerCity.LeapRings.Clear(); TowerCity.LeapDecks = null; TowerCity.LeapWet = "Cold, brown and moving. A man with a fishing rod looked at you, sighed, and held out the net.";
            Up(-306, 12, -173, 14, -49, 10, 71, 14, 191, 10, 305, 14); Across(-289, 14, -185, 10, -81, 14, 19, 10, 113, 10, 209, 14);
            Take(-44, -74, 64, 14); Lay();
            if (South is (float r0, float r1, string over, string)) { if (r0 > -304) throw new Exception("river in the streets"); Graded(Road("Airport Road", Town.WayCountry, 9, true, 191, -296.2f, 191, r1 + 7.8f), 0, 0); Graded(Road("Airport Road II", Town.WayCountry, 9, true, Smooth(3, 191, r0 - 7.8f, 191, r0 - 60, 212, r0 - 180, 212, -996)), 0, 0); }
            else Graded(Road("Airport Road", Town.WayCountry, 9, true, Smooth(3, 191, -296.2f, 191, -420, 212, -560, 212, -996)), 0, 0);
            Villages(); Farms(); if (Its.Do.name != null && Its.Do.y < Height(Its.Do.x, Its.Do.z) + 5) Sight(Its.Do.name, Its.Do.x, Its.Do.z - 6, 0);
        }
        /// What else the plan holds: takes, water, pads, roads, districts, sights.
        protected abstract void Lay();
        /// A river across the way to the airport: where it lies, the name and the stone of the bridge.
        protected virtual (float z0, float z1, string name, string hex)? South => null;
        /// What stands in it. Bridges come first, then CanalWalls.
        protected abstract IEnumerator Own();
        protected override IEnumerator Sights() { if (South is (float r0, float r1, string over, string hex)) { Crossings().Add(Bridge(over, 191, 14, r0, r1, Low, 3, hex)); Pave(186.5f, r1 + 0.4f, 195.5f, -296, asph, 0.02f); } yield return Own(); yield return Country(); }
        /// Builds something that stands on high ground.
        protected void Aloft(float y, Action what) { Raise = y; try { what(); } finally { Raise = 0; } }
        /// The way in to a business that has its own building: a spot in front of its door.
        protected void Shopfront(string key, float x, float z, float yaw) { var s = At(x, z, yaw); Doors[key] = new Aurelia.DoorSpot { Door = s.W(0, 1.2f, 0), Stand = s.W(0, 0.05f, -2.4f), Face = yaw, Ok = true }; }
        protected override void Spots()
        {
            // The corners of ordinary streets where the shops are: four of them to eat at, one front door that can be yours.
            var spots = new[] { (246f, -74f), (246, 118), (-110, -190), (246, -180), (132, -190), (-240, -180) }; int n = 0; foreach (var (dish, sign, ink, board) in Its.Eat) { var (x, z) = spots[n++]; Counter(dish, x, z, sign, ink, board); }
            Doors["h" + Its.Id] = FrontDoor(246, 24, Its.Home, Its.HomeInk, Its.HomeBoard, true);
            foreach (float x in new[] { -173f, 71 }) { Stroll(x + 5.8f, -280, x + 5.8f, -194); Stroll(x - 5.8f, -92, x - 5.8f, -176); } foreach (float z in new[] { -81f, 209 }) { Stroll(80, z + 5.8f, 184, z + 5.8f); Stroll(200, z - 5.8f, 294, z - 5.8f); } Stroll(77, 30, 77, 104); Stroll(185, 104, 185, 30);
            if (Its.Party is (float px, float pz, string who, float tempo, string a, string b)) Parties.Add(new PartyPlace { Name = who, Mid = At3(px, 0.05f, pz), Stage = At3(px, 0.05f, pz + 9), W = 9, D = 6, Walls = new Rect(Its.X + px - 13, Its.Z + pz - 9, 26, 22), People = 30, Tempo = tempo, High = 7, Loud = 1.1f, Lasers = true, Colors = new[] { a, b, "#F4F1E8" }, Open = (day, h) => day % 7 is 5 or 6 && (h >= 19 || h < 3) });
        }
        /// A bridge road from the edge of town, over a river in the east, to somewhere (x, z pairs after the far bank).
        protected void East(string name, float z, float x0, float x1, params float[] on) { Graded(Road(name, Town.WayCountry, 8, true, 312.2f, z, x0 - 6.8f, z), 0, 0); if (on.Length > 0) { var p = new List<float> { x1 + 6.8f, z }; p.AddRange(on); Graded(Road(name + " II", Town.WayCountry, 8, true, Smooth(3, p.ToArray())), 0, 0); } }
        /// The bridge itself, with its bits of road on land. Call it before CanalWalls.
        protected void EastBridge(string name, float z, float x0, float x1, float half, Material body, Material rail) { Deckway(name, x0, x1, z, half, asph, body, rail); foreach (var (a, b) in new[] { (x0 - 8, x0 - 0.4f), (x1 + 0.4f, x1 + 8) }) K((a + b) / 2, z).Ground(asph, L.R(a, z - 4, b, z + 4), 0.024f, 0.4f); }

        // ---------- The country round it ----------

        readonly List<Vector2> hamlets = new List<Vector2>();
        /// Ground outside town that a city wants for itself: no village and no woods there.
        protected virtual Rect[] Keep => new Rect[0];
        bool Kept(float x, float z, float pad) { foreach (var r in Keep) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true; return false; }
        /// Up to six villages, wherever the land is flat, dry and nobody's: found from the plan itself, so a river or a road moves them.
        void Villages()
        {
            var tries = new List<(float rank, Vector2 at)>(); for (float x = -900; x <= 900; x += 75) for (float z = -780; z <= 520; z += 65) tries.Add((Hash(x * 0.01f + Its.X, z * 0.01f) * 600 + Mathf.Max(Mathf.Abs(x), Mathf.Abs(z + 40)), new Vector2(x, z))); tries.Sort((a, b) => a.rank.CompareTo(b.rank));
            foreach (var (_, c) in tries)
            {
                if (hamlets.Count == 6) break; if (c.x > City.xMin - 70 && c.x < City.xMax + 70 && c.y > City.yMin - 70 && c.y < City.yMax + 70 || Mathf.Abs(c.x - SX) < HillReach + 60 && c.y > SZ + 60 || Kept(c.x, c.y, 50)) continue; bool ok = true; foreach (var h in hamlets) if ((h - c).magnitude < 240) { ok = false; break; } if (!ok || IsWet(Rect.MinMaxRect(c.x - 56, c.y - 52, c.x + 56, c.y + 52))) continue;
                for (float x = -44; ok && x <= 44; x += 11) for (float z = -40; ok && z <= 40; z += 10) if (Mathf.Abs(Height(c.x + x, c.y + z)) > 2.2f || NearWay(c.x + x, c.y + z, 5) || OnPad(c.x + x, c.y + z, 18)) ok = false; if (!ok) continue; hamlets.Add(c); Level(c.x - 38, c.y - 34, c.x + 38, c.y + 34, 0);
            }
        }
        IEnumerator Country()
        {
            yield return Fields();
            int n = 0; foreach (var c in hamlets)
            {
                n++; bool free = true; for (float x = -36; free && x <= 36; x += 6) for (float z = -32; free && z <= 32; z += 6) if (Built(c.x + x, c.y + z) || L.Hit(new Vector2(Its.X + c.x + x, Its.Z + c.y + z))) free = false; if (!free) continue;
                // Eight houses round a green with a well, a lane of gravel, somebody's car, beans on poles.
                Pave(c.x - 21, c.y - 17, c.x + 21, c.y + 17, gravel, 0.016f); Pave(c.x - 13, c.y - 9, c.x + 13, c.y + 9, grass, 0.03f); string old = Its.Old ?? Its.Look; int seed = 9700 + n * 20 + (int)(Its.X / 800);
                foreach (var (x0, z0, x1, z1) in new[] { (-35f, 20f, -23f, 30f), (-14, 21, -3, 31), (6, 20, 18, 30), (24, 6, 34, 18), (23, -16, 34, -5), (8, -31, 20, -21), (-16, -30, -4, -20), (-35, -14, -24, -2) }) { if (Hash(seed, x0) > 0.86f) continue; int look = seed + (int)x0; House(c.x + x0, c.y + z0, c.x + x1, c.y + z1, old, 1 + Mathf.Abs(look) % 2, look, 15, Mathf.Abs(look) % 6, false, 4); built.Add(Rect.MinMaxRect(c.x + x0, c.y + z0, c.x + x1, c.y + z1)); }
                { float x = c.x - 4, z = c.y; var k = K(x, z); k.Cyl(limeD, P(x, 0, z), 1.1f, 0.9f, 14, false); k.Cyl(blackG, P(x, 0.6f, z), 0.95f, 0.02f, 14); foreach (int e in new[] { -1, 1 }) k.Tube(oak, P(x + e, 0, z), P(x + e, 2.3f, z), 0.08f, 6); k.Tube(oak, P(x - 1, 1.7f, z), P(x + 1, 1.7f, z), 0.09f, 8); k.Gable(shingle, oak, P(x, 2.3f, z), 2.6f, 1.6f, 0.7f, 0, 0.15f); SolidPoly(x, z, 1.1f, 10, 0); }
                Trees(Its.Yard, 9, c.x + 6, c.y + 3); Benches(c.x - 9, c.y + 7.4f, c.x + 2, c.y + 7.4f, 2, 180); Town.EuroCar(L, G(c.x + 17.6f, c.y - 6), 0, n); Lamps(c.x - 12, c.y - 11, c.x + 12, c.y - 11, 2);
                for (int row = 0; row < 3; row++) { float z = c.y + 3 + row * 2.2f; var k = K(c.x - 30, z); B(k, dark, c.x - 35, c.x - 25, 0.01f, 0.14f, z - 0.5f, z + 0.5f); for (int i = 0; i < 9; i++) { float x = c.x - 34.4f + i * 1.1f; k.Tube(oak, P(x, 0.1f, z - 0.35f), P(x + 0.1f, 1.9f, z), 0.025f, 4, false); k.Tube(oak, P(x, 0.1f, z + 0.35f), P(x + 0.1f, 1.9f, z), 0.025f, 4, false); k.Dome(green, P(x + 0.05f, 0.14f, z), 0.38f, 1.1f + Hash(i, row) * 0.5f, 6, 3); } Solid(c.x - 35, z - 0.45f, c.x - 25, z + 0.45f); }
                Folk(c.x - 18, c.y - 14, c.x + 18, c.y + 14, 3, 9900 + n); yield return null;
            }
            bool Open(float x, float z) { if (z < -870 || Kept(x, z, 4) || Mathf.Abs(x - SX) < 30 && z > SZ || OnPad(x, z, 3) || Height(x, z) < Low + 0.4f) return false; return !L.Hit(new Vector2(Its.X + x, Its.Z + z)); }
            // Woods in clumps, and a loose belt round the town.
            for (int i = 0; i < 9; i++) { float a = (i + Hash(i, Its.Z) * 0.6f) * 40 * Mathf.Deg2Rad, far = 470 + Hash(Its.X, i) * 260; Woods(Mathf.Cos(a) * far, -60 + Mathf.Sin(a) * far, 4, 60 + Hash(i, 3.3f) * 60, 60, 7000 + i, Open, Its.BankA, Its.BankB, Its.Yard); if (i % 3 == 2) yield return null; }
            Avenues(Open); Woods(0, -40, 380, 900, 260, 7020, Open, Its.Yard, Its.BankB, Its.BankA); yield return null;
        }

        // ---------- Small things ----------

        protected static float Hash(float a, float b) { float q = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f; return q - Mathf.Floor(q); }
        protected void Pave(float x0, float z0, float x1, float z1, Material m, float y = 0.014f) { Yarded(x0, z0, x1, z1, m, y); int nx = Mathf.CeilToInt((x1 - x0) / 48), nz = Mathf.CeilToInt((z1 - z0) / 48); for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float a = Mathf.Lerp(x0, x1, i / (float)nx), b = Mathf.Lerp(x0, x1, (i + 1f) / nx), c = Mathf.Lerp(z0, z1, j / (float)nz), d = Mathf.Lerp(z0, z1, (j + 1f) / nz); K((a + b) / 2, (c + d) / 2).Ground(m, L.R(a, c, b, d), y, 0.4f); } }
        /// A block without houses: a pavement round it, stone or grass inside, lamps along the edge.
        protected void Block0(float x0, float z0, float x1, float z1, int seed, Material m, bool lamps = true) { Town.EuroWalk(L, Rect.MinMaxRect(x0, z0, x1, z1), 3, 0, false, seed); Pave(x0 + 3, z0 + 3, x1 - 3, z1 - 3, m); if (!lamps) return; int n = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 26)); foreach (float z in new[] { z0 + 5, z1 - 5 }) for (int i = 0; i < n; i++) { float x = Mathf.Lerp(x0 + 5, x1 - 5, i / (n - 1f)); for (int t = 0; t < 4 && Seen(x, z); t++) x += 1.9f; Town.EuroLamp(L, G(x, z), 1, 0); } }
        /// Is this right in front of somebody who came to look at something?
        protected bool Seen(float x, float z) { foreach (var (_, at, yaw) in L.Spots) { var d = P(x, z) - at; d.y = 0; if (d.magnitude > 24) continue; if (d.magnitude < 1.6f) return true; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (Vector3.Dot(d, f) > 0 && Mathf.Abs(Vector3.Dot(d, new Vector3(f.z, 0, -f.x))) < 1.4f) return true; } return false; }
        /// People standing about, wherever nothing stands already.
        protected void Folk(float x0, float z0, float x1, float z1, int n, int seed) { for (int i = 0; i < n; i++) { float x = Mathf.Lerp(x0, x1, Hash(i, seed)), z = Mathf.Lerp(z0, z1, Hash(seed, i + 0.5f)); var w = new Vector2(Its.X + x, Its.Z + z); if (Built(x, z) || L.Hit(w)) continue; Someone(x, Height(x, z) + 0.03f, z, Hash(i + 0.3f, seed) * 360); } }
        /// A row of town houses along the longer side.
        protected void Terrace(float x0, float z0, float x1, float z1, string look, int floors, int seed, int fronts, float each = 13) { foreach (var (c, w) in up) { if (Mathf.Abs(x0 - c) < w / 2 + 8 && x0 > c) fronts |= 4; if (Mathf.Abs(x1 - c) < w / 2 + 8 && x1 < c) fronts |= 8; } foreach (var (c, w) in across) { if (Mathf.Abs(z0 - c) < w / 2 + 8 && z0 > c) fronts |= 1; if (Mathf.Abs(z1 - c) < w / 2 + 8 && z1 < c) fronts |= 2; }      // no blind backs to a street
            bool wide = x1 - x0 > z1 - z0; float len = wide ? x1 - x0 : z1 - z0; int n = Mathf.Max(1, Mathf.RoundToInt(len / each)); for (int i = 0; i < n; i++) { float a = len * i / n, b = len * (i + 1) / n; int f = Mathf.Max(2, floors + (int)(Hash(i, seed) * 3) - 1); if (wide) House(x0 + a, z0, x0 + b, z1, look, f, seed + i, fronts | (i == 0 ? 4 : 0) | (i == n - 1 ? 8 : 0), i % 6); else House(x0, z0 + a, x1, z0 + b, look, f, seed + i, fronts | (i == 0 ? 1 : 0) | (i == n - 1 ? 2 : 0), i % 6); } }
        /// A flagpole with a flag of stripes, across or upright.
        protected void Pole(float x, float z, float h, bool upright, params Material[] m)
        {
            float y = Height(x, z); var k = K(x, z); var o = P(x, y, z); k.Cyl(limeD, o, 0.5f, 0.3f, 10); k.Cyl(white, o, 0.09f, h, 8); k.Dome(gilt, o + Vector3.up * h, 0.14f, 0.2f, 8, 4); int n = 9; const float W = 3, H = 2; Vector3 V(float g, float t) => o + new Vector3(0.09f + g * W, h - 0.2f - t * H - g * 0.25f, Mathf.Sin(g * 7 + x) * 0.16f * g);
            for (int i = 0; i < m.Length; i++) for (int j = 0; j < n; j++) { float a, b, c, d; if (upright) { a = (i + j / (float)n) / m.Length; b = (i + (j + 1f) / n) / m.Length; c = 0; d = 1; } else { a = j / (float)n; b = (j + 1f) / n; c = i / (float)m.Length; d = (i + 1f) / m.Length; } k.Face(m[i], V(a, d), V(a, c), V(b, c), V(b, d), Vector2.one); k.Face(m[i], V(b, d), V(b, c), V(a, c), V(a, d), Vector2.one); } SolidPoly(x, z, 0.5f, 6, 0);
        }
        /// Somebody important on a block of stone. Rider: on a horse.
        protected void Monument(float x, float z, float yaw, float ped, float h, string text, int pose, bool rider = false, Material m = null, Material block = null)
        {
            var s = At(x, z, yaw); var k = K(x, z); block ??= limeD; float w = rider ? 1.6f : 1.1f, d = rider ? 3 : 1.1f; for (int i = 0; i < 3; i++) s.Box(k, block, -w - 1.5f + i * 0.45f, w + 1.5f - i * 0.45f, i * 0.2f, (i + 1) * 0.2f, -d - 1.5f + i * 0.45f, d + 1.5f - i * 0.45f); s.Box(k, block, -w, w, 0.6f, ped, -d, d); s.Box(k, block, -w - 0.25f, w + 0.25f, ped - 0.3f, ped, -d - 0.25f, d + 0.25f); s.Box(k, block, -w - 0.2f, w + 0.2f, 0.6f, 1, -d - 0.2f, d + 0.2f); s.Solid(-w - 1.5f, w + 1.5f, -d - 1.5f, d + 1.5f);
            if (rider) Rider(k, s.W(0, ped, 0), yaw + 180, m ?? bronze); else Town.EuroStatue(k, m ?? bronze, s.W(0, ped, 0), h, yaw + 180, pose); On(s, 0, Mathf.Min(ped * 0.55f, 2.4f), -d - 0.03f, text, "#D9AE4E", w * 1.8f, 0.34f);
        }
        /// A stage with lamps over it and a wall of speakers: somebody plays here on Fridays and Saturdays. The party stands south of it.
        protected void Stage(float x, float z)
        {
            var s = At(x, z + 8, 0); var k = K(x, z + 8); s.Box(k, blackG, -7, 7, 0, 1, 0, 5); s.Solid(-7, 7, 0, 5); s.Box(k, cloth, -7, 7, 0.1f, 0.94f, -0.05f, 0); foreach (int e in new[] { -1, 1 }) { foreach (float v in new[] { 0.4f, 4.6f }) for (int i = 0; i < 6; i++) { k.Tube(steel, s.W(e * 6.6f - 0.2f, 1 + i, v), s.W(e * 6.6f + 0.2f, 2 + i, v), 0.04f, 4, false); k.Tube(steel, s.W(e * 6.6f - 0.2f, 1 + i, v), s.W(e * 6.6f - 0.2f, 2 + i, v), 0.05f, 4, false); k.Tube(steel, s.W(e * 6.6f + 0.2f, 1 + i, v), s.W(e * 6.6f + 0.2f, 2 + i, v), 0.05f, 4, false); } for (int i = 0; i < 4; i++) { s.Box(k, dark, e * 5.2f - 0.7f, e * 5.2f + 0.7f, 1 + i * 0.9f, 1.86f + i * 0.9f, 1, 2); k.Tube(iron, s.W(e * 5.2f, 1.44f + i * 0.9f, 1.02f), s.W(e * 5.2f, 1.44f + i * 0.9f, 0.96f), 0.34f, 12); } }
            s.Box(k, cloth, -7.4f, 7.4f, 7, 7.3f, -0.4f, 5.4f); for (int i = 0; i < 8; i++) { k.Cyl(iron, s.W(-5.6f + i * 1.6f, 6.6f, 0.2f), 0.16f, 0.4f, 8, true, 0.5f, 0.22f); k.Dome(i % 2 == 0 ? warm : M(Panes[i], 0.5f), s.W(-5.6f + i * 1.6f, 6.6f, 0.2f), 0.14f, -0.1f, 8, 2); } s.Box(k, oak, -0.9f, 0.9f, 1, 1.9f, 2.6f, 3.2f); k.Tube(steel, s.W(0, 1, 1), s.W(0, 2.5f, 0.9f), 0.02f, 4); for (int i = 0; i < 3; i++) k.Cyl(i == 1 ? white : redV, s.W(2 + i * 0.7f, 1, 3), 0.35f, 0.6f, 12);
        }
        protected void Obelisk(float x, float z, float half, float h, Material m, Material foot) { var k = K(x, z); float y = Height(x, z); for (int i = 0; i < 3; i++) B(k, foot, x - half * 3 + i * 0.6f, x + half * 3 - i * 0.6f, y + i * 0.3f, y + (i + 1) * 0.3f, z - half * 3 + i * 0.6f, z + half * 3 - i * 0.6f); B(k, foot, x - half * 1.5f, x + half * 1.5f, y + 0.9f, y + 0.9f + half * 2.4f, z - half * 1.5f, z + half * 1.5f); float t = y + 0.9f + half * 2.4f; Pyr(k, m, P(x, t, z), half, h, half * 0.66f); Pyr(k, m, P(x, t + h, z), half * 0.66f, half * 1.2f, 0.02f); Solid(x - half * 3, z - half * 3, x + half * 3, z + half * 3); }
        /// A pointed tower on a hill or in the woods for radio and for looking out: a shaft, a ring with windows you ride up to, a mast.
        protected Rooftops.Deck Mast(float x, float z, float h, float r, Material shaft, Material ring)
        {
            float y = Height(x, z); var k = K(x, z); k.Cyl(shaft, P(x, y, z), r * 1.7f, h * 0.18f, 20, false, 0.5f, r); k.Cyl(shaft, P(x, y + h * 0.18f, z), r, h * 0.82f, 20, false, 0.5f, r * 0.8f); SolidPoly(x, z, r * 1.7f, 20, 0); float R0 = r + 7; Eave(k, concrete, P(x, y + h, z), r, R0, 28, 3.4f); k.Cyl(concrete, P(x, y + h - 0.3f, z), R0, 0.3f, 28); k.Cyl(ring, P(x, y + h, z), r + 2.6f, 4, 24, false); k.Cyl(concrete, P(x, y + h + 4, z), r + 3.4f, 0.6f, 24); k.Cyl(steel, P(x, y + h + 4.6f, z), r * 0.6f, h * 0.24f, 10, false, 0.5f, r * 0.34f); for (int i = 0; i < 6; i++) k.Cyl(i % 2 == 0 ? redV : white, P(x, y + h * 1.24f + 4.6f + i * h * 0.035f, z), r * 0.3f - i * 0.02f, h * 0.035f, 8, false);
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = a + Mathf.PI / 12; Vector3 V(float t, float up) => P(x + Mathf.Cos(t) * (R0 - 0.2f), y + h + up, z + Mathf.Sin(t) * (R0 - 0.2f)); foreach (float up in new[] { 0.5f, 1.05f }) k.Tube(steel, V(a, up), V(b, up), 0.04f, 4, false); k.Tube(steel, V(a, 0), V(a, 1.05f), 0.03f, 4, false); }
            var d = High(x - R0, z - R0, x + R0, z + R0, y + h, 1); Round(d, x, z, R0 - 0.3f); Rooftops.Block(d, P(x, z).x, P(x, z).z, (r + 2.6f) * 1.8f, (r + 2.6f) * 1.8f); return d;
        }

        // ---------- Churches ----------

        protected void Onion(Kit k, Material m, Vector3 foot, float r, float cross = 0)
        {
            float[] w = { 0.72f, 0.96f, 1.04f, 0.98f, 0.76f, 0.46f, 0.22f, 0.08f, 0.02f }, y = { 0, 0.3f, 0.62f, 0.95f, 1.28f, 1.6f, 1.9f, 2.2f, 2.5f }; for (int i = 0; i + 1 < w.Length; i++) k.Cyl(m, foot + Vector3.up * y[i] * r, w[i] * r, (y[i + 1] - y[i]) * r, r > 1.6f ? 18 : 10, false, 0.5f, w[i + 1] * r); if (cross > 0) Cross(k, foot + Vector3.up * 2.4f * r, cross, 0);
        }
        /// A round drum with long windows and a dome or an onion on it, standing on a roof.
        protected bool civil;
        protected void Drum(Rooftops.Deck deck, Vector3 at, float r, float h, Material wall, Material trim, Material skin, bool onion)
        {
            var o = at - P(0, 0, 0); var k = K(o.x, o.z); int n = r > 4 ? 12 : 8; k.Cyl(wall, at, r, h, 24, false); k.Cyl(trim, at, r + 0.3f, 0.5f, 24); for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; var q = new Site(L, at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * 0.99f, -a * Mathf.Rad2Deg - 90); Opening(k, q, 0, h * 0.2f, Mathf.Min(1.6f, r * 0.42f), h * 0.6f, true, trim, dark, 0.14f); float b = a + Mathf.PI / n; k.Cyl(trim, at + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * (r + 0.05f), 0.18f, h, 6, false); } Eave(k, trim, at + Vector3.up * h, r, r + 0.6f, 24); at += Vector3.up * h;
            if (onion) Onion(k, skin, at, r + 0.1f, r * 0.9f); else { k.Dome(skin, at, r + 0.5f, r * 0.95f, 24, 8); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; for (int j = 0; j < 5; j++) { Vector3 F(float t) => at + new Vector3(Mathf.Cos(a) * Mathf.Cos(t) * (r + 0.54f), Mathf.Sin(t) * r * 0.97f, Mathf.Sin(a) * Mathf.Cos(t) * (r + 0.54f)); k.Tube(skin, F(j * 0.3f), F((j + 1) * 0.3f), 0.07f + r * 0.012f, 4, false); } } k.Cyl(trim, at + Vector3.up * r * 0.9f, r * 0.2f, r * 0.34f, 10, false); if (civil) { k.Dome(skin, at + Vector3.up * r * 1.22f, r * 0.24f, r * 0.2f, 10, 4); k.Tube(gilt, at + Vector3.up * r * 1.4f, at + Vector3.up * r * 1.9f, 0.06f, 6); } else Onion(k, gilt, at + Vector3.up * r * 1.22f, r * 0.2f, r * 0.7f); }
            if (deck != null) Rooftops.Block(deck, at.x, at.z, r * 1.9f, r * 1.9f);
        }
        /// An eastern church: painted inside, gold at the end, as many domes as you give it (u, v, radius, drum). You can walk in, and up a ladder at the back.
        protected Rooftops.Deck Domed(Site s, float W, float D, float H, Material wall, Material trim, Material inner, Material skin, bool onion, int seed, params (float u, float v, float r, float h)[] domes)
        {
            Church(s, W, D, H, wall, trim, inner, 6.4f, true, seed); Portal(Ks(s, 0, 1), s, W, H, trim, trim); Dressed(s, W, D, H, wall, trim, seed); var r = Bounds(s, -W, W, 0, D); float y = s.W(0, 0, 0).y - P(0, 0).y; var deck = High(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y, y + H, 0.9f); built.Add(Rect.MinMaxRect(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y)); var l = Lo(s, W * 0.6f, D + 0.37f); Ladder(l.x, l.z, s.Yaw, H, deck, 1.9f, y);
            foreach (var (u, v, rr, h) in domes) Drum(deck, s.W(u, H, v), rr, h, wall, trim, skin, onion); return deck;
        }
        /// What turns a plain church wall into an old one: a plinth, pilasters, a belt course, a row of small arches under the roof, saints in niches, painted shields.
        void Dressed(Site s, float W, float D, float H, Material wall, Material trim, int seed)
        {
            var k = Ks(s, 0, 1); float win = W * 0.5f + 1.6f; const float In = 3.7f; foreach (int e in new[] { -1, 1 })
            {
                float a = Mathf.Min(e * In, e * (W - 1)), b = Mathf.Max(e * In, e * (W - 1)); s.Box(k, trim, a, b, 0, 0.9f, -0.16f, 0); s.Box(k, trim, a, b, 0.9f, 1, -0.22f, 0); s.Box(k, trim, a, b, H * 0.29f, H * 0.29f + 0.22f, -0.22f, 0); s.Box(k, trim, a, b, H * 0.29f + 0.22f, H * 0.29f + 0.32f, -0.3f, 0);
                foreach (float u in new[] { In + 0.35f, win - 1.7f, win + 1.7f }) if (u < W - 1.5f && Mathf.Abs(u - win) > 1.5f) { s.Box(k, wall, e * u - 0.3f, e * u + 0.3f, 1, H - 1.9f, -0.2f, 0); s.Box(k, trim, e * u - 0.4f, e * u + 0.4f, 1, 1.4f, -0.28f, 0); s.Box(k, trim, e * u - 0.4f, e * u + 0.4f, H - 1.9f, H - 1.5f, -0.3f, 0); }
                if (H > 9.5f && win < W - 1.6f) { float h = H * 0.29f - 1.3f; s.Box(k, shade, e * win - 0.75f, e * win + 0.75f, 1.2f, 1.2f + h - 0.4f, -0.02f, 0); Opening(k, s, e * win, 1.2f, 1.5f, h, false, trim, shade, 0.2f); s.Box(k, trim, e * win - 0.5f, e * win + 0.5f, 1, 1.2f, -0.6f, 0); Town.EuroStatue(k, stone, s.W(e * win, 1.2f, -0.3f), h * 0.8f, s.Yaw + 180, seed + e); }
                k.Tube(gilt, s.W(e * win, H * 0.83f, 0), s.W(e * win, H * 0.83f, -0.1f), 0.74f, 18); k.Tube(blueF, s.W(e * win, H * 0.83f, -0.1f), s.W(e * win, H * 0.83f, -0.13f), 0.6f, 18); k.Tube(M("#D8B48E"), s.W(e * win, H * 0.83f + 0.12f, -0.13f), s.W(e * win, H * 0.83f + 0.12f, -0.16f), 0.2f, 10); k.Tri(redV, s.W(e * win - 0.42f, H * 0.83f - 0.45f, -0.14f), s.W(e * win, H * 0.83f, -0.14f), s.W(e * win + 0.42f, H * 0.83f - 0.45f, -0.14f), Vector2.zero, Vector2.up, Vector2.right);
            }
            void Frieze(Site q, float u0, float u1) { int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.05f)); float w = (u1 - u0) / n; for (int i = 0; i <= n; i++) { float u = u0 + i * w; q.Box(Ks(q, u, 1), trim, u - 0.12f, u + 0.12f, H - 1.55f, H - 0.75f, -0.24f, 0); } q.Box(Ks(q, (u0 + u1) / 2, 1), trim, u0, u1, H - 1, H - 0.75f, -0.2f, 0); }
            Frieze(s, -W + 1.2f, -2.8f); Frieze(s, 2.8f, W - 1.2f); foreach (int e in new[] { -1, 1 }) { var q = s.In(e * W, 0, e < 0 ? D : 0, e < 0 ? 90 : -90); Frieze(q, 0.6f, D - 0.6f); q.Box(Ks(q, D / 2, 1), trim, 0, D, 0, 0.8f, -0.14f, 0); }
        }
        /// A tower: `s` is the foot of its front, 2b wide and deep. Through: the way into the church goes under it. A ladder up its right side (or left) ends on a
        /// gallery round the spire. Cap: 0 a needle, 1 baroque bulbs, 2 flat, 3 an onion, 4 a low pyramid.
        protected Rooftops.Deck Steeple(Site s, float b, float T, float spire, Material wall, Material trim, Material skin, int cap, bool through, bool clock, bool left = false, bool pointed = true)
        {
            var k = Ks(s, 0, b); const float door = 1.9f; if (through) { s.Box(k, wall, -b, -door, 0, 6, 0, b * 2); s.Box(k, wall, door, b, 0, 6, 0, b * 2); s.Box(k, wall, -b, b, 6, T, 0, b * 2); s.Solid(-b, -door, 0, b * 2); s.Solid(door, b, 0, b * 2); s.Box(k, trim, -door - 0.7f, -door, 0, 6.6f, -0.4f, 0.4f); s.Box(k, trim, door, door + 0.7f, 0, 6.6f, -0.4f, 0.4f); s.Box(k, trim, -door - 0.7f, door + 0.7f, 6, 6.8f, -0.4f, 0.4f); s.Solid(-door - 0.7f, -door, -0.4f, 0); s.Solid(door, door + 0.7f, -0.4f, 0); var g = Bounds(s, -door, door, 0, b * 2); k.Ground(slabG, g, s.W(0, 0, 0).y + 0.05f, 0.4f); } else { s.Box(k, wall, -b, b, 0, T, 0, b * 2); s.Solid(-b, b, 0, b * 2); }
            int stages = Mathf.Max(2, Mathf.RoundToInt(T / 9)); float step = T / stages; for (int f = 0; f < 4; f++) { var q = s.In(0, 0, b, f * 90).In(0, 0, -b); foreach (int e in new[] { -1, 1 }) q.Box(k, trim, e * (b - 0.35f) - 0.35f, e * (b - 0.35f) + 0.35f, 0, T, -0.12f, 0); for (int i = 1; i <= stages; i++) q.Box(k, trim, -b - 0.12f, b + 0.12f, i * step - 0.5f, i * step, -0.3f, 0); for (int i = 0; i < stages; i++) { float y = i * step; if (i == 0) { if (!(through && f == 0)) Opening(k, q, 0, 2.4f, b * 0.4f, step * 0.5f, pointed, trim, Paned, 0.2f); continue; } bool top = i == stages - 1; if (top) foreach (int e in new[] { -1, 1 }) Opening(k, q, e * b * 0.42f, y + step * 0.14f, b * 0.46f, step * 0.62f, pointed, trim, dark, 0.3f); else if (clock && i == stages - 2 && b > 2.4f) Clock(k, q.In(0, 0, -0.06f), y + step * 0.5f, b * 0.5f, white); else Opening(k, q, 0, y + step * 0.2f, b * 0.34f, step * 0.5f, pointed, trim, Paned, 0.2f); } }
            float Y = s.W(0, T, 0).y - P(0, 0).y; var r = Bounds(s, -b - 0.1f, b + 0.1f, -0.1f, b * 2 + 0.1f); var d = High(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y, Y, 1); built.Add(Rect.MinMaxRect(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y)); for (int f = 0; f < 4; f++) { var q = s.In(0, 0, b, f * 90).In(0, 0, -b); Town.EuroBalusters(k, trim, q.W(-b, T, 0.15f), q.W(b, T, 0.15f), 1, true); }
            var l = Lo(s, left ? -b - 0.14f : b + 0.14f, b); Ladder(l.x, l.z, s.Yaw + (left ? -90 : 90), T, d, 0.9f, s.W(0, 0, 0).y - P(0, 0).y); var o = s.W(0, T, b); float half = b - 1.35f; if (cap == 2) return d; BlockAt(d, s, 0, b, half * 2); if (cap == 4) { Pyr(k, skin, o, half, spire, 0.05f, s.Yaw); Cross(k, o + Vector3.up * spire, 1.8f, s.Yaw); return d; }
            float w = 3.2f; for (int f = 0; f < 4; f++) { var q = s.In(0, T, b, f * 90).In(0, 0, -half); q.Box(k, wall, -half, half, 0, w, 0, 0.3f); Opening(k, q, 0, 0.4f, half * 0.7f, 2.1f, pointed, trim, dark, 0.12f); q.Box(k, trim, -half - 0.2f, half + 0.2f, w - 0.3f, w, -0.25f, 0.3f); } o += Vector3.up * w;
            if (cap == 0) { Pyr(k, skin, o, half + 0.3f, spire * 0.16f, half * 0.62f, s.Yaw); k.Cyl(skin, o + Vector3.up * spire * 0.16f, half * 0.84f, spire * 0.84f, 8, false, 0.5f, 0.05f); Cross(k, o + Vector3.up * (spire - 0.3f), 2.4f, s.Yaw); }
            else if (cap == 3) { k.Cyl(wall, o, half, 1.6f, 16, false); Onion(k, skin, o + Vector3.up * 1.6f, half, half); }
            else { float y = 0; foreach (var (r0, hh) in new[] { (1f, 0.3f), (0.62f, 0.22f), (0.34f, 0.14f) }) { float rr = half * r0; k.Cyl(skin, o + Vector3.up * y, rr * 1.12f, spire * hh * 0.24f, 12, false, 0.5f, rr * 1.2f); k.Cyl(skin, o + Vector3.up * (y + spire * hh * 0.24f), rr * 1.2f, spire * hh * 0.34f, 12, false, 0.5f, rr * 0.6f); y += spire * hh * 0.58f; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(trim, o + new Vector3(Mathf.Cos(a) * rr * 0.5f, y, Mathf.Sin(a) * rr * 0.5f), rr * 0.09f, spire * hh * 0.42f, 6, false); } y += spire * hh * 0.42f; } k.Cyl(skin, o + Vector3.up * y, half * 0.24f, spire - y, 10, false, 0.5f, 0.03f); Cross(k, o + Vector3.up * (spire - 0.3f), 2.2f, s.Yaw); } return d;
        }
        /// A western church behind a tower (or between two of them): lancet windows, a steep roof, a room full of colored light.
        protected void Gothic(Site s, float W, float D, float H, float b, float T, float spire, Material wall, Material trim, Material skin, int cap, bool two, int seed, bool clock = false, float pitch = 1.1f)
        {
            var body = two ? s : s.In(0, 0, b * 2); Church(body, W, D, H, wall, trim, plaster, 7.4f, false, seed); var k = Ks(body, 0, 1); var r = Bounds(body, -W, W, 0, D); built.Add(Rect.MinMaxRect(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y)); Ks(body, 0, D / 2).Gable(skin, wall, body.W(0, H, D / 2), D, W * 2, W * pitch, s.Yaw + 90, 0.3f);
            if (two) { foreach (int e in new[] { -1, 1 }) Steeple(s.In(e * (W + b * 0.2f), 0, -b * 2 + 0.6f), b, T, spire, wall, trim, skin, cap, false, clock && e < 0, e < 0); Rose(k, s, 0, H * 0.72f, Mathf.Min(3.4f, W * 0.34f), trim, glassB); ArchCut(k, s, 0, 5.4f, 1.9f, 8, -0.8f, 0, trim); foreach (int e in new[] { -1, 1 }) { s.Box(k, trim, e * 2.4f - 0.5f, e * 2.4f + 0.5f, 0, 5.4f, -0.8f, 0); s.Solid(e * 2.4f - 0.5f, e * 2.4f + 0.5f, -0.8f, 0); } }
            else { Steeple(s, b, T, spire, wall, trim, skin, cap, true, clock); foreach (int e in new[] { -1, 1 }) if (W - b > 2.4f) Opening(k, body, e * (W + b) / 2, H * 0.3f, Mathf.Min(1.8f, (W - b) * 0.5f), H * 0.5f, true, trim, glassB, 0.3f); }
        }

        // ---------- Big houses with rooms in them ----------

        /// A picture in a gold frame on a wall (q faces the room).
        protected void Art(Kit k, Site q, float u, float y, float w, float h, int seed) { q.Box(k, gilt, u - w / 2 - 0.12f, u + w / 2 + 0.12f, y - 0.12f, y + h + 0.12f, -0.07f, 0); var sky = M(new[] { "#8FB4C8", "#D8C49A", "#5E6E8E", "#C87A5A", "#3E4E46" }[seed % 5], 0.1f); q.Box(k, sky, u - w / 2, u + w / 2, y, y + h, -0.09f, -0.06f); var land = M(new[] { "#5E7A3A", "#8A6A3E", "#2E4A3E", "#A8803E" }[seed % 4], 0.1f); q.Box(k, land, u - w / 2, u + w / 2, y, y + h * (0.3f + seed % 3 * 0.08f), -0.1f, -0.06f); if (seed % 3 == 0) { k.Dome(M("#E8C8A0"), q.W(u, y + h * 0.56f, -0.09f), h * 0.12f, h * 0.18f, 8, 3); q.Box(k, M(Panes[seed % 8], 0.1f), u - h * 0.2f, u + h * 0.2f, y + h * 0.08f, y + h * 0.54f, -0.12f, -0.06f); } else for (int i = 0; i < 4; i++) q.Box(k, i % 2 == 0 ? white : M(Panes[(seed + i) % 8], 0.1f), u - w * 0.38f + i * w * 0.22f, u - w * 0.26f + i * w * 0.22f, y + h * 0.28f, y + h * (0.4f + (seed + i) % 3 * 0.1f), -0.11f, -0.06f); }
        /// Furnishes a hall made by Palace(): 0 state rooms, 1 a museum, 2 a theater, 3 a library, 4 a cellar with long tables, 5 a market.
        protected void Fit(Site s, float W, float D, int kind, int seed)
        {
            var k = Ks(s, 0, D / 2); var left = s.In(-W + 0.72f, 0, 0, -90); var right = s.In(W - 0.72f, 0, D, 90); var back = s.In(0, 0, D - 0.72f); if (kind is 0 or 1 or 4) for (int i = 0; i * 6.4f + 6 < D - 2; i++) foreach (int e in new[] { 0, 1 }) Art(k, e == 0 ? left : right, 6 + i * 6.4f, 2, 2.6f, 1.9f, seed + i * 2 + e);
            void Bar(float half, float v, string word) { s.Box(k, oak, -half, half, 0.05f, 1.05f, v, v + 0.7f); s.Box(k, marble, -half - 0.1f, half + 0.1f, 1.05f, 1.12f, v - 0.1f, v + 0.8f); s.Solid(-half - 0.1f, half + 0.1f, v - 0.1f, v + 0.8f); Who(s, 0, v + 1.5f, s.Yaw + 180); if (word != null) On(s, 0, 3.4f, D - 0.8f, word, "#D9AE4E", Mathf.Min(W, word.Length * 0.6f), 0.7f); }
            if (kind == 0) { s.Box(k, redV, -1.5f, 1.5f, 0.055f, 0.075f, 1.2f, D - 5); for (int i = 0; i * 3 + 7 < D - 9; i++) foreach (int e in new[] { -1, 1 }) { float v = 7 + i * 3; s.Box(k, oak, e * W * 0.45f - W * 0.18f, e * W * 0.45f + W * 0.18f, 0.4f, 0.52f, v, v + 0.6f); s.Box(k, redV, e * W * 0.45f - W * 0.18f, e * W * 0.45f + W * 0.18f, 0.52f, 1.2f, v + 0.52f, v + 0.62f); s.Box(k, oak, e * W * 0.45f - W * 0.16f, e * W * 0.45f + W * 0.16f, 0.05f, 0.4f, v + 0.2f, v + 0.4f); s.Solid(e * W * 0.45f - W * 0.18f, e * W * 0.45f + W * 0.18f, v, v + 0.62f); } s.Box(k, oak, -W * 0.5f, W * 0.5f, 0.05f, 0.4f, D - 5, D - 0.7f); s.Solid(-W * 0.5f, W * 0.5f, D - 5, D - 0.7f); s.Box(k, oak, -2, 2, 0.4f, 1.3f, D - 4, D - 3.2f); foreach (int e in new[] { -1, 1 }) { k.Tube(gilt, s.W(e * 3, 0.4f, D - 1.6f), s.W(e * 3, 4, D - 1.6f), 0.04f, 5); s.Box(k, e < 0 ? blueF : cloth, e * 3 - 0.04f, e * 3 + 0.9f, 1.6f, 3.9f, D - 1.64f, D - 1.56f); } Who(s, -W * 0.45f, 5.4f, s.Yaw); Who(s, 2.2f, 4, s.Yaw + 30); }
            else if (kind == 1) { for (int i = 0; i * 5 + 5 < D - 5; i++) foreach (int e in new[] { -1, 1 }) { float v = 5 + i * 5, u = e * W * 0.42f; s.Box(k, oak, u - 1.2f, u + 1.2f, 0.05f, 0.9f, v - 0.6f, v + 0.6f); s.Box(k, glassB, u - 1.15f, u + 1.15f, 0.9f, 1.6f, v - 0.55f, v + 0.55f); s.Solid(u - 1.2f, u + 1.2f, v - 0.6f, v + 0.6f); for (int j = 0; j < 3; j++) { var c = s.W(u - 0.7f + j * 0.7f, 0.91f, v); if ((i + j) % 3 == 0) k.Cyl(gilt, c, 0.1f, 0.34f, 8, true, 0.5f, 0.17f); else if ((i + j) % 3 == 1) k.Dome(bronze, c, 0.18f, 0.24f, 8, 3); else k.Cyl(M(Panes[(i + j) % 8], 0.4f), c, 0.16f, 0.3f, 8, true, 0.5f, 0.08f); } } s.Box(k, marble, -1, 1, 0.05f, 1, D - 6, D - 4); s.Solid(-1, 1, D - 6, D - 4); Town.EuroStatue(k, marble, s.W(0, 1, D - 5), 2.4f, s.Yaw + 180, seed % 4); Bar(1.4f, 2.4f, null); Who(s, W * 0.1f, 9, s.Yaw + 60); }
            else if (kind == 2) { for (int i = 0; i * 1.3f + 4 < D - 9; i++) foreach (int e in new[] { -1, 1 }) { float v = 4 + i * 1.3f; s.Box(k, redV, e * W * 0.46f - W * 0.32f, e * W * 0.46f + W * 0.32f, 0.3f, 0.5f, v, v + 0.5f); s.Box(k, redV, e * W * 0.46f - W * 0.32f, e * W * 0.46f + W * 0.32f, 0.5f, 1.1f, v + 0.42f, v + 0.54f); s.Solid(e * W * 0.46f - W * 0.32f, e * W * 0.46f + W * 0.32f, v, v + 0.54f); } s.Box(k, parquet, -W + 0.8f, W - 0.8f, 0.05f, 1.1f, D - 7, D - 0.7f); s.Solid(-W + 0.8f, W - 0.8f, D - 7, D - 0.7f); for (int i = 0; i < 12; i++) foreach (int e in new[] { -1, 1 }) k.Cyl(redV, s.W(e * (W - 1.2f - i * 0.22f), 1.1f, D - 6.6f + i % 2 * 0.16f), 0.16f, 6.4f, 6, false); s.Box(k, gilt, -W + 0.8f, W - 0.8f, 7.4f, 8.2f, D - 7.2f, D - 6.6f); s.Box(k, dark, -W * 0.5f, W * 0.5f, 1.1f, 7, D - 0.9f, D - 0.75f); s.Box(k, blackG, -1.6f, 1.6f, 1.7f, 2.2f, D - 4.4f, D - 2.6f); foreach (int e in new[] { -1, 1 }) k.Cyl(blackG, s.W(e * 1.2f, 1.1f, D - 3.5f), 0.08f, 0.6f, 5); foreach (int e in new[] { -1, 1 }) for (int t = 0; t < 2; t++) { s.Box(k, gilt, e * (W - 1.8f) - 1.1f, e * (W - 1.8f) + 1.1f, 3.4f + t * 3, 4.3f + t * 3, 3, D - 8); } Who(s, 0, 2.4f, s.Yaw); }
            else if (kind == 3) { for (int i = 0; i * 4 + 4 < D - 3; i++) foreach (int e in new[] { -1, 1 }) { float v = 4 + i * 4, u = e * (W - 3.2f); s.Box(k, oak, u - 2, u + 2, 0.05f, 2.6f, v - 0.25f, v + 0.25f); s.Solid(u - 2, u + 2, v - 0.3f, v + 0.3f); for (int r = 0; r < 4; r++) foreach (int f in new[] { -1, 1 }) for (int j = 0; j < 9; j++) s.Box(k, M(Panes[(i + r * 3 + j) % 8], 0.15f), u - 1.85f + j * 0.42f, u - 1.5f + j * 0.42f, 0.3f + r * 0.58f, 0.7f + r * 0.58f + j % 3 * 0.03f, v + f * 0.27f - 0.03f, v + f * 0.27f + 0.03f); if (i % 2 == 0 && W > 7) { float t = e * (W - 7) * 0.5f; s.Box(k, oak, t - 0.8f, t + 0.8f, 0.72f, 0.8f, v - 1, v + 1); s.Box(k, oak, t - 0.5f, t + 0.5f, 0.05f, 0.72f, v - 0.1f, v + 0.1f); s.Solid(t - 0.8f, t + 0.8f, v - 1, v + 1); k.Cyl(gilt, s.W(t, 0.8f, v), 0.03f, 0.4f, 5); k.Dome(greenF, s.W(t, 1.16f, v), 0.2f, 0.14f, 8, 3); } } Bar(2, D - 4, null); }
            else if (kind == 4) { for (int i = 0; i * 4.4f + 5 < D - 6; i++) foreach (int e in new[] { -1, 1 }) { float v = 5 + i * 4.4f, u = e * W * 0.5f; s.Box(k, oak, u - W * 0.24f, u + W * 0.24f, 0.7f, 0.8f, v - 0.5f, v + 0.5f); s.Box(k, oak, u - 0.2f, u + 0.2f, 0.05f, 0.7f, v - 0.3f, v + 0.3f); foreach (int f in new[] { -1, 1 }) { s.Box(k, oak, u - W * 0.24f, u + W * 0.24f, 0.4f, 0.48f, v + f * 0.95f - 0.2f, v + f * 0.95f + 0.2f); s.Box(k, oak, u - W * 0.2f, u - W * 0.2f + 0.1f, 0.05f, 0.4f, v + f * 0.95f - 0.15f, v + f * 0.95f + 0.15f); s.Box(k, oak, u + W * 0.2f - 0.1f, u + W * 0.2f, 0.05f, 0.4f, v + f * 0.95f - 0.15f, v + f * 0.95f + 0.15f); } s.Solid(u - W * 0.24f, u + W * 0.24f, v - 1.15f, v + 1.15f); for (int j = 0; j < 3; j++) { k.Cyl(glassB, s.W(u - W * 0.16f + j * W * 0.16f, 0.8f, v + 0.1f), 0.07f, 0.22f, 8); k.Cyl(gilt, s.W(u - W * 0.16f + j * W * 0.16f, 0.81f, v + 0.1f), 0.06f, 0.16f, 8); } } Bar(W * 0.5f, D - 4, null); var dir = s.W(0, 0, 1) - s.W(0, 0, 0); for (int i = 0; i < 3; i++) { var c = s.W((i - 1) * 2.2f, 2.4f, D - 1.6f); k.Tube(oak, c, c + dir * 0.8f, 0.85f, 14); k.Tube(iron, c + dir * 0.1f, c + dir * 0.18f, 0.88f, 14); k.Tube(gilt, c - dir * 0.08f, c, 0.12f, 8); } Who(s, -W * 0.2f, 3, s.Yaw + 20); }
            else { for (int i = 0; i * 6 + 6 < D - 3; i++) foreach (int e in new[] { -1, 1 }) Stall(s.In(e * W * 0.5f, 0, 6 + i * 6, e < 0 ? -90 : 90), seed + i * 2 + (e + 1) / 2); for (int i = 0; i < 3; i++) Who(s, (Hash(i, seed) - 0.5f) * 3, D * (0.25f + i * 0.25f), i * 130); }
        }
        /// A town hall or a palace: a hall you can walk into behind a proper front, a sign, a middle part with a gable, sometimes a tower on it with a clock.
        protected Rooftops.Deck Grand1(Site s, float W, float D, float H, Material wall, Material trim, Material inner, int floors, int fit, string sign, int seed, bool pediment = true, string ink = "#F2E6C8")
        {
            var d = Palace(s, W, D, H, wall, trim, inner, parquet, floors, 1.6f, 3.8f); var k = Ks(s, 0, 1); if (pediment) { float w = Mathf.Min(W * 0.5f, 9); for (int i = 0; i < 6; i++) { float u = -w + 0.6f + i * (w * 2 - 1.2f) / 5; if (Mathf.Abs(u) < 2.4f) continue; Town.EuroColumn(k, trim, s.W(u, 0, -2.2f), 0.45f, H - 2.6f, true, 12); var c = Lo(s, u, -2.2f); SolidPoly(c.x, c.z, 0.55f, 8, 0); } s.Box(k, trim, -w, w, H - 2.6f, H - 1.2f, -2.9f, 0); Town.EuroPediment(k, trim, roof, s.W(-w, H - 1.2f, -2.9f), s.W(w, H - 1.2f, -2.9f), w * 0.36f, 2.9f); }
            if (sign != null) { s.Box(k, blackG, -Mathf.Min(W - 1, sign.Length * 0.34f + 0.6f), Mathf.Min(W - 1, sign.Length * 0.34f + 0.6f), 4.5f, 5.5f, -0.56f, -0.5f); On(s, 0, 5, -0.58f, sign, ink, Mathf.Min(W * 2 - 3, sign.Length * 0.62f), 0.66f); } if (fit >= 0) Fit(s, W, D, fit, seed); return d;
        }
        /// Four wings round a yard on top of something high, a gate in the south one, a tower on each corner. Y is its ground. Cone: roofs like witches' hats, otherwise square caps.
        protected void Castle(float x0, float z0, float x1, float z1, float Y, float H, float deep, Material wall, Material trim, Material skin, float tower, float extra, bool cone, float gate = 6)
        {
            float cx = (x0 + x1) / 2; void Wing2(float a, float b, float c, float d, int sides, bool ew) { Mass(a, b, c, d, Y, H, wall, trim, Mathf.Max(2, Mathf.RoundToInt(H / 4.4f)), sides, 5, false, false); float w = (ew ? d - b : c - a); K((a + c) / 2, (b + d) / 2).Gable(skin, wall, P((a + c) / 2, Y + H, (b + d) / 2), ew ? c - a : d - b, w, w * 0.42f, ew ? 0 : 90, 0.5f); }
            Wing2(x0, z0, cx - gate / 2, z0 + deep, 3, true); Wing2(cx + gate / 2, z0, x1, z0 + deep, 3, true); Wing2(x0, z1 - deep, x1, z1, 3, true); Wing2(x0, z0 + deep, x0 + deep, z1 - deep, 12, false); Wing2(x1 - deep, z0 + deep, x1, z1 - deep, 12, false);
            var k = K(cx, z0); B(k, wall, cx - gate / 2, cx + gate / 2, Y + 5.4f, Y + H, z0, z0 + deep, true); foreach (float z in new[] { z0, z0 + deep }) { var s = SiteOn(cx, Y, z, z == z0 ? 0 : 180); ArchCut(k, s, 0, 3.4f, gate / 2, 5.6f, -0.3f, 0.3f, trim); s.Box(k, trim, -gate / 2 - 1, gate / 2 + 1, H - 1, H - 0.4f, -0.3f, 0); } k.Gable(skin, wall, P(cx, Y + H, z0 + deep / 2), gate + 0.4f, deep, deep * 0.42f, 0, 0.5f);
            foreach (var (x, z) in new[] { (x0, z0), (x1, z0), (x0, z1), (x1, z1) }) { var q = K(x, z); if (cone) { q.Cyl(wall, P(x, Y - 2, z), tower, H + extra + 2, 18, false); Eave(q, trim, P(x, Y + H + extra, z), tower, tower + 0.6f, 18); q.Cyl(skin, P(x, Y + H + extra, z), tower + 0.6f, tower * 2, 18, false, 0.5f, 0.05f); SolidPoly(x, z, tower, 14, 0); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + 0.4f; q.Box(dark, P(x + Mathf.Cos(a) * tower, Y + H * (0.4f + i % 3 * 0.25f), z + Mathf.Sin(a) * tower), new Vector3(0.2f, 1.4f, 0.7f), -a * Mathf.Rad2Deg, 0.5f, true, true); } } else { B(q, wall, x - tower, x + tower, Y - 2, Y + H + extra, z - tower, z + tower); Solid(x - tower, z - tower, x + tower, z + tower); for (int f = 0; f < 4; f++) { var t = SiteOn(x, Y, z, f * 90).In(0, 0, -tower); for (int j = 1; j < 4; j++) Opening(q, t, 0, (H + extra) * j / 4, 1.1f, 2, false, trim, Paned, 0.2f); t.Box(q, trim, -tower - 0.3f, tower + 0.3f, H + extra - 0.7f, H + extra, -0.4f, 0); } Pyr(q, skin, P(x, Y + H + extra, z), tower + 0.4f, tower * 1.1f, 0.4f); q.Cyl(gilt, P(x, Y + H + extra + tower * 1.1f, z), 0.08f, 2, 5); } }
        }
        /// An old gate tower over a street, that you pass under: a pointed roof or battlements.
        protected Rooftops.Deck GateOver(float x, float z, float yaw, float half, float deep, float H, Material wall, Material trim, Material skin, bool roofed)
        {
            var s = At(x, z, yaw); var k = K(x, z); const float door = 2.6f; foreach (int e in new[] { -1, 1 }) { s.Box(k, wall, e < 0 ? -half : door, e < 0 ? -door : half, 0, 6, -deep, deep); s.Solid(e < 0 ? -half : door, e < 0 ? -door : half, -deep, deep); } s.Box(k, wall, -half, half, 6, H, -deep, deep); foreach (int f in new[] { 0, 180 }) { var q = s.In(0, 0, 0, f).In(0, 0, -deep); ArchCut(k, q, 0, 3.6f, door, 6.2f, -0.25f, 0.2f, trim); for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) Opening(k, q, (i - 0.5f) * half, 7.4f + j * (H - 7) * 0.45f, 1, 1.9f, true, trim, dark, 0.2f); q.Box(k, trim, -half - 0.2f, half + 0.2f, H - 0.6f, H, -0.35f, 0); }
            var r = Bounds(s, -half, half, -deep, deep); var d = High(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y, s.W(0, H, 0).y - P(0, 0).y, 1.2f); if (roofed) { k.Hip(skin, s.W(0, H, 0), half * 2 - 2.4f, deep * 2 - 2.4f, half * 1.5f, s.Yaw, 0.2f); BlockAt(d, s, 0, 0, Mathf.Min(half, deep) * 2 - 2.4f); } for (int f = 0; f < 4; f++) { float h2 = f % 2 == 0 ? half : deep, d2 = f % 2 == 0 ? deep : half; var q = s.In(0, H, 0, f * 90).In(0, 0, -d2); Merlons(k, wall, q.W(-h2, 0, 0.3f), q.W(h2, 0, 0.3f), false, 1, 1.1f); } var l = Lo(s, half + 0.02f, 0); Ladder(l.x, l.z, s.Yaw + 90, H, d, 1, s.W(0, 0, 0).y - P(0, 0).y); return d;
        }
        /// Market stalls in rows under colored roofs.
        protected void Stalls(float x0, float z0, int nx, int nz, float dx, float dz, float yaw, int seed, params string[] cloths) { for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) Stand(x0 + i * dx, z0 + j * dz, yaw, cloths[(i + j) % cloths.Length], seed + i * 7 + j); }
        /// Walls of an old town with round towers under red cones.
        protected void OldWall(Material wall, Material skin, float high, params float[] xz) { for (int i = 0; i + 3 < xz.Length; i += 2) Curtain(wall, limeD, xz[i], xz[i + 1], xz[i + 2], xz[i + 3], high, 2.2f, 0, false); for (int i = 0; i + 1 < xz.Length; i += 2) { float x = xz[i], z = xz[i + 1], y = Height(x, z); var k = K(x, z); k.Cyl(wall, P(x, y - 1, z), 4, high + 6, 18, false); Eave(k, limeD, P(x, y + high + 5, z), 4, 4.7f, 18); k.Cyl(skin, P(x, y + high + 5, z), 4.7f, 7, 18, false, 0.5f, 0.05f); SolidPoly(x, z, 4, 14, 0); for (int j = 0; j < 5; j++) { float a = j * 1.257f; k.Box(dark, P(x + Mathf.Cos(a) * 4, y + high + 2.6f, z + Mathf.Sin(a) * 4), new Vector3(0.2f, 1.2f, 0.6f), -a * Mathf.Rad2Deg, 0.5f, true, true); } } }
    }
}
