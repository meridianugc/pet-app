using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A European city you reach by rail, a land of its own: a grid of streets laid out line by line, blocks of houses
    /// between them, its river or sea, its great sights and its station. This is what every such city shares; each one
    /// has a file with its own plan and sights (CityFlorence.cs, CityMilan.cs, CityNaples.cs). Its station is in
    /// EuroCityStation.cs. Everything is measured from the middle of the city; the railway leaves to the north.
    /// Every block throws its own dice, so changing one never moves another.
    public abstract partial class EuroCity
    {
        public static readonly List<EuroCity> All = new List<EuroCity> { new Florence(), new Milan(), new Naples(), new Gothenburg(), new Malmo(), new Copenhagen(), new Paris(), new Riviera(), new Chamonix(), new London(), new Edinburgh(), new Inverness(), new Dublin(), new Tokyo(), new Hakone(), new Amsterdam(), new Brussels(), new Bruges(), new Antwerp(), new Berlin(), new Hamburg(), new Munich(), new Garmisch(), new Zurich(), new Zermatt(), new Vienna(), new Salzburg(), new Prague(), new Budapest(), new Warsaw(), new Krakow(), new NewYork(), new Dubai(), new Barcelona(), new Madrid(), new Seville(), new Ibiza(), new Lisbon(), new Porto(), new Oslo(), new Bergen(), new Helsinki(), new Reykjavik(), new Athens(), new Santorini(), new Dubrovnik(), new Belgrade(), new Bucharest(), new Istanbul(), new Tallinn(), new Riga(), new Vilnius(), new Luxembourg(), new Bern(), new Vaduz(), new Bratislava(), new Ljubljana(), new Zagreb(), new Sarajevo(), new Podgorica(), new Tirana(), new Skopje(), new Pristina(), new Sofia(), new Chisinau(), new Valletta(), new Nicosia(), new Andorra(), new SanMarino(), new Minsk(), new Moscow(), new Kyiv(), new Rio(), new Vegas(), new Cancun(), new Bangkok(), new Sydney(), new Vesuvius(), new Modena() };
        public static EuroCity Of(string land) => All.Find(c => c.Id == land);

        // ---------- What each city says about itself ----------

        public abstract string Id { get; }
        public abstract string Name { get; }
        public virtual string Language => "Italian";
        public virtual string Hello => "Ciao!";
        public virtual string Thanks => "Grazie!";
        /// Where its middle lies in the world, and how far you can walk and drive (local).
        public abstract Vector2 Origin { get; }
        public abstract Rect Ground { get; }
        /// The built-up part: streets fill it from edge to edge.
        protected abstract Rect City { get; }
        /// Ordinary houses, the grand ones on the big streets, and how many floors.
        protected virtual string Look => "roman";
        /// The same, where one quarter of the city is built differently from the rest.
        protected virtual string LookAt(float x, float z) => Look;
        protected virtual string Grand => "noble";
        protected virtual (int low, int high) Floors(float x, float z) => (4, 6);
        /// How wide a house is, in steps of 3 m, and whether a thin block is built lengthwise.
        protected virtual (int a, int b) Lots => (3, 8);
        protected virtual bool Slim => false;
        /// Lays out the streets (Up, Across), what they leave free (Take), districts, roads and the spots for the map.
        protected abstract void Plan();
        /// The sights, a few milliseconds at a time.
        protected abstract IEnumerator Sights();
        // Its own stones and metals, ready before the station: the station's front uses them too.
        protected virtual void Prepare() { }
        /// Doors, counters, walks.
        protected abstract void Spots();
        /// Every street name of a rail city, for the plates on its corners. Null for the older countries, which bring their own.
        public static string[] StreetsOf(string land) { if (land == null) return null; if (!streetsOf.TryGetValue(land, out var list)) { var c = All.Find(o => o.Id == land); if (c != null) { var l = new List<string>(c.UpNames); l.AddRange(c.AcrossNames); list = l.ToArray(); } streetsOf[land] = list; } return list; }
        static readonly Dictionary<string, string[]> streetsOf = new Dictionary<string, string[]>();
        /// What the side streets are paved with.
        protected virtual Material Street => EuroTex.Cobble(Paving);
        protected virtual string[] UpNames => new[] { "Via Roma" };
        protected virtual string[] AcrossNames => new[] { "Via Nazionale" };
        /// The ground's height, without the hill the railway goes under.
        protected virtual float Land(float x, float z) => 0;
        /// Paving of the streets, and what the ground is made of outside the city.
        protected virtual string Paving => "#6E6862";
        protected virtual string Grass => "#9FA05A";
        protected virtual string Awning => "#8E3A32";
        /// Trees in the courtyards and down the avenues.
        protected virtual Town.EuroPlant StreetTree => Town.EuroPlant.Plane;
        protected virtual Town.EuroPlant YardTree => Town.EuroPlant.Olive;
        /// What grows on the banks over the railway: tall, tall, low.
        protected virtual (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => Language == "Italian" ? (Town.EuroPlant.Cypress, Town.EuroPlant.Umbrella, Town.EuroPlant.Olive) : (Town.EuroPlant.Spruce, Town.EuroPlant.Birch, Town.EuroPlant.Bush);

        // ---------- What it's built with ----------

        protected Abroad.Land L;
        readonly Dictionary<Vector2Int, Kit> kits = new Dictionary<Vector2Int, Kit>();
        readonly List<Rect> taken = new List<Rect>();
        protected readonly List<(float at, float wide)> up = new List<(float, float)>(), across = new List<(float, float)>();
        readonly List<Rect> wet = new List<Rect>();
        protected System.Random dice;
        public readonly Dictionary<string, Aurelia.DoorSpot> Doors = new Dictionary<string, Aurelia.DoorSpot>();
        public readonly List<(string kind, Aurelia.DoorSpot at, string name)> Counters = new List<(string, Aurelia.DoorSpot, string)>();
        /// Dance floors that come alive when you are near (LifeParty.cs).
        public readonly List<PartyPlace> Parties = new List<PartyPlace>();
        public readonly List<(Vector3 a, Vector3 b)> Strolls = new List<(Vector3, Vector3)>();

        protected Material cobble, slabs, asphalt, lawn, grass, stone, pale, brick, roof, water, white, dark, glass, steel, marble, gravel, lead, gold, shade, warm, glow, green, wood, iron;

        protected float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        protected int RI(int a, int b) => dice.Next(a, b);
        /// Stands the fair rides, which are drawn from zero, on a hill. Put it back to 0 after.
        protected float Raise;
        protected Vector3 P(float x, float y, float z) => L.W(x, y + Raise, z);
        protected Vector3 P(float x, float z) => L.W(x, Raise, z);
        protected Vector3 G(float x, float z) => L.W(x, Height(x, z), z);
        protected static Material M(string hex, float shine = 0.25f) => Shapes.Mat(Shapes.Hex(hex), shine);
        protected void Solid(float x0, float z0, float x1, float z1) => L.Solid(L.R(x0, z0, x1, z1));

        /// A wall with many sides (or a round one), as strips under a meter deep: you stop where the stone is. `turn` is where its first corner points, in degrees.
        protected void SolidPoly(float x, float z, float r, int sides, float turn)
        {
            float Half(float d) { float w = -1; for (int i = 0; i < sides; i++) { float a = (turn + i * 360f / sides) * Mathf.Deg2Rad, b = a + Mathf.PI * 2 / sides, za = Mathf.Sin(a) * r, zb = Mathf.Sin(b) * r; if (Mathf.Abs(za - zb) < 0.001f || d < Mathf.Min(za, zb) - 0.01f || d > Mathf.Max(za, zb) + 0.01f) continue; w = Mathf.Max(w, Mathf.Abs(Mathf.Lerp(Mathf.Cos(a), Mathf.Cos(b), (d - za) / (zb - za)) * r)); } return w; }
            float top = 0; for (int i = 0; i < sides; i++) top = Mathf.Max(top, Mathf.Sin((turn + i * 360f / sides) * Mathf.Deg2Rad) * r); int n = Mathf.CeilToInt(top * 2 / 0.8f); for (int i = 0; i < n; i++) { float d0 = -top + top * 2 * i / n, d1 = -top + top * 2 * (i + 1) / n, w = Half((d0 + d1) / 2); if (w > 0.2f) Solid(x - w, z + d0, x + w, z + d1); }
        }

        protected Kit K(float x, float z)
        {
            var key = new Vector2Int(Mathf.FloorToInt((x + L.Origin.x) / Abroad.TileSize), Mathf.FloorToInt((z + L.Origin.y) / Abroad.TileSize));
            if (!kits.TryGetValue(key, out var k)) kits[key] = k = new Kit { Chart = true };
            return k;
        }

        /// A box by its edges (local), with its underside.
        protected void B(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true)
            => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one * 0.5f, true, under);

        protected void Letters(Vector3 at, float yaw, string text, string hex, float wide, float high) { var t = L.Tile(at); Jet.Letters(t, t.InverseTransformPoint(at), yaw, text, hex, wide, high); }

        // ---------- Laying out ----------

        /// Streets that run north at these x, or east at these z: where, how wide from house to house.
        protected void Up(params float[] atWide) { for (int i = 0; i + 1 < atWide.Length; i += 2) up.Add((atWide[i], atWide[i + 1])); }
        protected void Across(params float[] atWide) { for (int i = 0; i + 1 < atWide.Length; i += 2) across.Add((atWide[i], atWide[i + 1])); }
        /// Ground a square, a park or a great building takes from the grid.
        protected void Take(float x0, float z0, float x1, float z1) => taken.Add(Rect.MinMaxRect(x0, z0, x1, z1));
        protected bool Taken(Rect r) { foreach (var q in taken) if (q.Overlaps(r)) return true; return false; }
        /// Water the city is cut by. Streets that cross it need a bridge of their own.
        protected void Wet(float x0, float z0, float x1, float z1) { wet.Add(Rect.MinMaxRect(x0, z0, x1, z1)); L.Water.Add(L.R(x0, z0, x1, z1)); }
        /// A hole in the ground: a stair down, say. Land() gives its floor, the city its walls. Its edges have to lie on the 8 m squares.
        protected void Dig(float x0, float z0, float x1, float z1) { wet.Add(Rect.MinMaxRect(x0, z0, x1, z1)); }
        protected bool IsWet(Rect r) { foreach (var q in wet) if (q.Overlaps(r)) return true; return false; }
        protected void District(string name, float x0, float z0, float x1, float z1) => L.Districts.Add((L.R(x0, z0, x1, z1), name));
        protected void Sight(string name, float x, float z, float yaw) => L.Spots.Add((name, G(x, z), yaw));
        protected void Paint(string hex, float x0, float z0, float x1, float z1, int layer = 2) => L.Map.Add((L.R(x0, z0, x1, z1), Shapes.Hex(hex), layer));
        protected Abroad.Way Road(string name, int kind, float w, bool main, params float[] xz)
        {
            var p = new Vector2[xz.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]);
            return Town.EuroRoad(L, name, kind, w, main, p);
        }

        // ---------- Building ----------

        void Begin(Abroad.Land land)
        {
            L = land; kits.Clear(); taken.Clear(); up.Clear(); across.Clear(); wet.Clear(); Doors.Clear(); woods.Clear(); Counters.Clear(); Strolls.Clear(); Parties.Clear(); dice = new System.Random(1861);
            cobble = Street; slabs = EuroTex.Slabs(); asphalt = Look_Asphalt(); lawn = PocketPet.Look.Lawn(1); grass = Surf.Get("grass", Grass, 1, true);
            stone = EuroTex.Stone(); pale = EuroTex.Stone("#E4DAC4"); brick = EuroTex.Brick(); roof = EuroTex.RoofTile(); water = EuroTex.Water("#4B7F78"); white = M("#F2F0EA", 0.3f); dark = M("#2B2723", 0.3f);
            glass = M("#8FB4C8", 0.92f); steel = M("#C7CCD3", 0.7f); marble = Surf.Get("marble", "#EEEAE2", 1, false); gravel = Surf.Get("gravel", "#B5A585", 1, true) ?? PocketPet.Look.Dirt(1); lead = M("#7F8C93", 0.35f);
            gold = M("#C9A227", 0.75f); shade = M("#33281F", 0.15f); warm = Shapes.Glow(Shapes.Hex("#FFE9C4")); glow = Shapes.Glow(Shapes.Hex("#FFF4DF")); green = M("#1F4E3C", 0.4f); wood = PocketPet.Look.Wood("#6E4428"); iron = M("#2A2C2E", 0.45f);
        }

        /// Only this city's station, in a country that has a city already (Stockholm): first the line and what's on the map...
        public void PlanInto(Abroad.Land land) { Begin(land); PlanStation(false); }
        /// A country with streets of its own borrows a city's tools (Rome: AureliaRoma.cs).
        protected void Into(Abroad.Land land) => Begin(land); protected Dictionary<Vector2Int, Kit> Kits => kits;
        /// ...then, once the streets lie there, its ground, the station and what stands round it.
        public IEnumerator BuildInto()
        {
            Floor(false); yield return null; yield return Station(); yield return Abroad.FlushKits(L, kits, Name); yield return Sights(); yield return Abroad.FlushKits(L, kits, Name);
        }

        public IEnumerator Build(Abroad.Land land)
        {
            Kit.Laid = AutoYards ? new List<(Material, Rect, float)>() : null; Begin(land); L.Height = Height; L.Hours = 9.7f;
            Plan(); PlanStation(); if (AirAt != null) PlanAirport(AirAt.Value);
            Paint("#EADFCB", City.xMin - 14, City.yMin - 14, City.xMax + 14, City.yMax + 14, 1);
            L.Districts.Add((L.Area, Name));
            yield return null;
            Floor(); yield return null;
            Streets(); yield return null;
            up.Sort((a, b) => a.at.CompareTo(b.at)); across.Sort((a, b) => a.at.CompareTo(b.at)); int n = 0;
            for (int i = 0; i + 1 < up.Count; i++) for (int j = 0; j + 1 < across.Count; j++) { Block(i, j); if (++n % 12 == 0) yield return null; }
            yield return Abroad.FlushKits(L, kits, Name);
            Prepare(); if (Rails) yield return Guarded(Station()); yield return Abroad.FlushKits(L, kits, Name);
            if (AirAt != null) { yield return Guarded(Airport(AirAt.Value)); yield return Abroad.FlushKits(L, kits, Name); }
            yield return Guarded(Sights()); yield return Abroad.FlushKits(L, kits, Name);
            yield return Town.EuroRoads(L, K, Height, new Town.EuroRoadLook { Asphalt = asphalt, Shoulder = gravel, Line = white, Gravel = gravel, Snow = gravel, Post = white, Glint = M("#B8342B", 0.6f), Pole = PocketPet.Look.Wood("#7A6650"), Wire = dark, Sign = steel, Board = "#1F5FA8", Ink = "#F6F7F9" });
            Spots(); yield return null; yield return Guarded(Dress()); Kit.Laid = null; L.Standing = null; ClearStrolls(); People(); yield return null;
            Town.FenceLand(L, K, 0); yield return null;
            yield return Abroad.FlushKits(L, kits, Name);
            yield return AbroadFar.Build(L, (x, z) => { if (L.OnWater(new Vector2(L.Origin.x + x, L.Origin.y + z))) return (water, WaterY(x, z)); return (City.Contains(new Vector2(x, z)) ? cobble : FarGround(x, z), Height(x, z)); }, woods.Count == 0 ? null : (System.Action<System.Func<float, float, Kit>>)FarTrees, Belted);
            foreach (var t in L.Tiles.Values) t.gameObject.SetActive(false);
        }

        /// Last things on the squares, once every door, sight and job has its place.
        // Dress(): see EuroCityYards.cs

        /// Nobody walks through a lamppost or a cart: each walk keeps the longest stretch of itself with nothing in the way.
        void ClearStrolls()
        {
            for (int i = Strolls.Count - 1; i >= 0; i--)
            {
                var (a, b) = Strolls[i]; float len = (b - a).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f)), from = 0, best = -1, at = 0;
                for (int k = 0; k <= n + 1; k++) { bool stop = k > n; if (!stop) { var p = Vector3.Lerp(a, b, k / (float)n); stop = L.Hit(new Vector2(p.x, p.z)) || L.OnWater(new Vector2(p.x, p.z)); } if (!stop) continue; if (k - 1 - from > best) { best = k - 1 - from; at = from; } from = k + 1; }
                if (best >= n) continue; if (best * len / n < 8) { Strolls.RemoveAt(i); continue; } Strolls[i] = (Vector3.Lerp(a, b, (at + 0.8f) / n), Vector3.Lerp(a, b, (at + best - 0.8f) / n));
            }
        }

        /// Runs one part of the city; if something in it breaks, the rest of the city still gets built and the log says what broke.
        protected IEnumerator Guarded(IEnumerator part)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(part);
            while (stack.Count > 0)
            {
                object next; try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } next = stack.Peek().Current; }
                catch (System.Exception e) { Debug.LogError("[PocketPet] " + Name + " BROKE: " + e); stack.Pop(); continue; }
                if (next is IEnumerator inner) stack.Push(inner); else yield return next;
            }
        }

        static Material Look_Asphalt() => PocketPet.Look.Asphalt();
        protected virtual float WaterY(float x, float z) => -3.2f;
        protected virtual Material FarGround(float x, float z) => grass;

        /// Height of the ground here: the city's own, the platforms, and the hill over the tunnel.
        public float Height(float x, float z)
        {
            float s = StationGround(x, z); if (s >= 0) return s;
            float hill = Hill(x, z), land = Land(x, z); return hill > 0 ? Mathf.Max(land, hill) : land;
        }

        /// The ground in squares of 8 m where it isn't flat, in big sheets where it is. Paved in the city, grass outside, open over the water.
        void Floor(bool edges = true)
        {
            var a = Ground; var c = City; const float cell = 8;
            // The next line of squares: they're counted from the station, so its cutting always runs between two of them.
            float Next(float at, float from, float end) => Mathf.Min(end, from + (Mathf.Floor((at + 0.01f - from) / cell) + 1) * cell);
            for (float x = Mathf.Floor(a.xMin / 200) * 200; x < a.xMax; x += 200) for (float z = Mathf.Floor(a.yMin / 200) * 200; z < a.yMax; z += 200)
            {
                var tile = Rect.MinMaxRect(Mathf.Max(x, a.xMin), Mathf.Max(z, a.yMin), Mathf.Min(x + 200, a.xMax), Mathf.Min(z + 200, a.yMax)); var parts = new List<(Rect r, Material m)>();
                void Split(Rect r)
                {
                    float x0 = Mathf.Max(r.xMin, c.xMin), x1 = Mathf.Min(r.xMax, c.xMax), z0 = Mathf.Max(r.yMin, c.yMin), z1 = Mathf.Min(r.yMax, c.yMax);
                    if (x0 >= x1 || z0 >= z1) { parts.Add((r, null)); return; }
                    parts.Add((Rect.MinMaxRect(x0, z0, x1, z1), cobble)); if (x0 > r.xMin) parts.Add((Rect.MinMaxRect(r.xMin, r.yMin, x0, r.yMax), null)); if (x1 < r.xMax) parts.Add((Rect.MinMaxRect(x1, r.yMin, r.xMax, r.yMax), null));
                    if (z0 > r.yMin) parts.Add((Rect.MinMaxRect(x0, r.yMin, x1, z0), null)); if (z1 < r.yMax) parts.Add((Rect.MinMaxRect(x0, z1, x1, r.yMax), null));
                }
                Split(tile);
                foreach (var (r, m) in parts)
                {
                    bool flat = true; for (int i = 0; i <= 8 && flat; i++) for (int j = 0; j <= 8; j++) if (Mathf.Abs(Height(Mathf.Lerp(r.xMin + 0.01f, r.xMax - 0.01f, i / 8f), Mathf.Lerp(r.yMin + 0.01f, r.yMax - 0.01f, j / 8f))) > 0.01f && StationGround(Mathf.Lerp(r.xMin + 0.01f, r.xMax - 0.01f, i / 8f), Mathf.Lerp(r.yMin + 0.01f, r.yMax - 0.01f, j / 8f)) < 0) { flat = false; break; }
                    if (flat && m == null && FineFloor) { for (float u = r.xMin + 4; u < r.xMax && flat; u += cell) for (float v = r.yMin + 4; v < r.yMax; v += cell) if (Cover(u, v, 0) != grass) { flat = false; break; } }
                    if (flat) { foreach (var q in Without(r, wet)) K(r.center.x, r.center.y).Ground(m ?? grass, L.R(q.xMin, q.yMin, q.xMax, q.yMax), 0, m == null ? 0.1f : 0.5f); continue; }
                    // Rolling ground: corners are taken just inside each square, so a cutting has straight sides.
                    var k = K(r.center.x, r.center.y); float u1 = 0, v1 = 0;
                    for (float u = r.xMin; u < r.xMax - 0.01f; u = u1) for (float v = r.yMin; v < r.yMax - 0.01f; v = v1)
                    {
                        u1 = Next(u, SX, r.xMax); v1 = Next(v, SZ, r.yMax); if (IsWet(Rect.MinMaxRect(u + 0.1f, v + 0.1f, u1 - 0.1f, v1 - 0.1f))) continue; float e = Wild && (!Rails || Mathf.Abs(u - SX) > 84 || v < SZ - 140) ? 0 : 0.02f; if (StationGround((u + u1) / 2, (v + v1) / 2) >= 0) { K(u, v).Ground(gravel, L.R(u, v, u1, v1), 0, 0.2f); continue; }
                        float h00 = Height(u + e, v + e), h01 = Height(u + e, v1 - e), h11 = Height(u1 - e, v1 - e), h10 = Height(u1 - e, v + e), slope = Mathf.Max(Mathf.Abs(h00 - h11), Mathf.Abs(h01 - h10)) / (cell * 1.41f);
                        var w = m == null ? Cover((u + u1) / 2, (v + v1) / 2, slope) : CityCover((u + u1) / 2, (v + v1) / 2, slope) ?? m; float s = m == null ? 0.1f : 0.5f; if (Wild && m == null && slope > 0.85f) { bool east = Mathf.Abs(h10 - h00) > Mathf.Abs(h01 - h00); Vector2 U(float a, float h, float b) => new Vector2(east ? b : a, h) * 0.1f; k.Hill(w, P(u, h00, v), P(u, h01, v1), P(u1, h11, v1), P(u1, h10, v), U(u, h00, v), U(u, h01, v1), U(u1, h11, v1), U(u1, h10, v)); continue; } k.Hill(w, P(u, h00, v), P(u, h01, v1), P(u1, h11, v1), P(u1, h10, v), new Vector2(u, v) * s, new Vector2(u, v1) * s, new Vector2(u1, v1) * s, new Vector2(u1, v) * s);
                    }
                }
            }
            if (edges) L.Edges();
        }

        /// What a slope inside the city is made of, null for paving.
        /// Level ground outside the streets also asks Cover what it's made of, square by square.
        protected virtual bool FineFloor => false;
        protected virtual Material CityCover(float x, float z, float slope) => null;
        /// What grows on a slope outside the city.
        protected virtual Material Cover(float x, float z, float slope) => slope > 0.8f ? stone : grass;

        /// What's left of a when all of these are cut out of it.
        protected static List<Rect> Without(Rect a, List<Rect> cuts)
        {
            var left = new List<Rect> { a };
            foreach (var c in cuts)
                for (int i = left.Count - 1; i >= 0; i--)
                {
                    var r = left[i]; if (!r.Overlaps(c)) continue; left.RemoveAt(i); float x0 = Mathf.Max(r.xMin, c.xMin), x1 = Mathf.Min(r.xMax, c.xMax);
                    if (c.xMin > r.xMin) left.Add(Rect.MinMaxRect(r.xMin, r.yMin, c.xMin, r.yMax)); if (c.xMax < r.xMax) left.Add(Rect.MinMaxRect(c.xMax, r.yMin, r.xMax, r.yMax));
                    if (c.yMin > r.yMin) left.Add(Rect.MinMaxRect(x0, r.yMin, x1, c.yMin)); if (c.yMax < r.yMax) left.Add(Rect.MinMaxRect(x0, c.yMax, x1, r.yMax));
                }
            return left;
        }

        void Streets()
        {
            var no = new List<Rect>(taken); no.AddRange(wet); var c = City;
            void Lay(bool north, int i, float at, float wide)
            {
                float a = north ? c.yMin : c.xMin, b = north ? c.yMax : c.xMax; var names = north ? UpNames : AcrossNames; bool main = wide >= 14;
                var whole = north ? Rect.MinMaxRect(at - wide / 2, a, at + wide / 2, b) : Rect.MinMaxRect(a, at - wide / 2, b, at + wide / 2);
                foreach (var r in Without(whole, no)) L.Roads.Add(L.R(r.xMin, r.yMin, r.xMax, r.yMax));
                Town.EuroStreet(L, names[i % names.Length], main ? wide - 3 : Mathf.Min(5.8f, wide - 2.6f), main, north ? new Vector2(at, a) : new Vector2(a, at), north ? new Vector2(at, b) : new Vector2(b, at), no);
                if (!main) return; var lane = north ? Rect.MinMaxRect(at - wide / 2 + 1.5f, a, at + wide / 2 - 1.5f, b) : Rect.MinMaxRect(a, at - wide / 2 + 1.5f, b, at + wide / 2 - 1.5f);
                foreach (var r in Without(lane, no)) { float len = north ? r.height : r.width; if ((north ? r.width : r.height) < 4) continue; for (float s = 0; s < len; s += 100) { float e = Mathf.Min(len, s + 100); var q = north ? Rect.MinMaxRect(r.xMin, r.yMin + s, r.xMax, r.yMin + e) : Rect.MinMaxRect(r.xMin + s, r.yMin, r.xMin + e, r.yMax); K(q.center.x, q.center.y).Ground(asphalt, L.R(q.xMin, q.yMin, q.xMax, q.yMax), north ? 0.012f : 0.0135f, 0.25f); } }
            }
            for (int i = 0; i < up.Count; i++) Lay(true, i, up[i].at, up[i].wide); for (int i = 0; i < across.Count; i++) Lay(false, i, across[i].at, across[i].wide);
        }

        /// What the houses round a yard share, seen from their roofs and back windows: gravel paths, a round bed, benches, bikes, washing on a line.
        protected virtual void Yard(Rect r, int seed)
        {
            var c = r.center; var k = K(c.x, c.y); k.Ground(gravel, L.R(r.xMin + 1, c.y - 0.9f, r.xMax - 1, c.y + 0.9f), 0.03f, 0.4f); k.Ground(gravel, L.R(c.x - 0.9f, r.yMin + 1, c.x + 0.9f, r.yMax - 1), 0.034f, 0.4f); k.Cyl(gravel, P(c.x, 0, c.y), 4.2f, 0.045f, 18);
            Town.EuroThing(L, P(c.x, 0, c.y), 9, 3, (q, p) =>
            {
                q.Cyl(stone, p, 2.1f, 0.4f, 16); q.Cyl(green, p + Vector3.up * 0.4f, 1.8f, 0.12f, 14); for (int i = 0; i < 9; i++) { float a = i * 0.7f, d = 0.4f + i % 3 * 0.5f; q.Dome(M(new[] { "#D8486A", "#F2C230", "#F4F1E8", "#8E5AB4" }[(i + seed) % 4]), p + new Vector3(Mathf.Cos(a) * d, 0.5f, Mathf.Sin(a) * d), 0.3f, 0.3f, 6, 2); }
                foreach (int e in new[] { -1, 1 }) { var b = p + new Vector3(e * 3.3f, 0, 0); q.Box(wood, b + Vector3.up * 0.45f, new Vector3(0.5f, 0.07f, 1.7f), 0, 1, true, true); q.Box(wood, b + new Vector3(e * 0.26f, 0.78f, 0), new Vector3(0.06f, 0.4f, 1.7f), 0, 1, true, true); foreach (int z in new[] { -1, 1 }) q.Box(iron, b + new Vector3(0, 0.21f, z * 0.7f), new Vector3(0.45f, 0.42f, 0.06f), 0, 1); }
                var l = p + new Vector3(r.width / 2 - 4, 0, r.height / 2 - 3.4f); foreach (float x in new[] { -3f, 3 }) q.Cyl(iron, l + new Vector3(x, 0, 0), 0.05f, 2, 6); q.Tube(white, l + new Vector3(-3, 1.95f, 0), l + new Vector3(3, 1.95f, 0), 0.012f, 3, false); for (int i = 0; i < 6; i++) q.Box(M(new[] { "#F4F1E8", "#5A7AA8", "#C8504A", "#E8D8B0" }[(i * 3 + seed) % 4]), l + new Vector3(-2.4f + i * 0.95f, 1.5f, 0), new Vector3(0.75f, 0.85f, 0.02f), 0, 1, true, true);
            }); SolidPoly(c.x, c.y, 2.1f, 10, 0); foreach (int e in new[] { -1, 1 }) Solid(c.x + e * 3.3f - 0.3f, c.y - 0.85f, c.x + e * 3.3f + 0.3f, c.y + 0.85f);
        }

        /// One block between four streets: houses all round, a yard with trees, cars at the curb, lamps.
        void Block(int i, int j)
        {
            float x0 = up[i].at + up[i].wide / 2, x1 = up[i + 1].at - up[i + 1].wide / 2, z0 = across[j].at + across[j].wide / 2, z1 = across[j + 1].at - across[j + 1].wide / 2; const float Walk = 2.6f;
            var block = Rect.MinMaxRect(x0, z0, x1, z1); if (block.width < 14 || block.height < 14 || Taken(block) || IsWet(block)) return;
            dice = new System.Random(i * 1009 + j * 9176 + Name.Length * 77); int seed = i * 101 + j * 13 + 7; x0 += Walk; x1 -= Walk; z0 += Walk; z1 -= Walk; bool sells = PlanLot(i, j, Rect.MinMaxRect(x0, z0, x1, z1));       // (CityDealer.cs)
            Town.EuroBegin(L, Rect.MinMaxRect(x0, z0, x1, z1), 0.06f); Town.EuroWalk(L, block, Walk, 0, false, seed);
            var (low, high) = Floors(block.center.x, block.center.y); string look = LookAt(block.center.x, block.center.y); float d = Mathf.Min(R(12, 16), Mathf.Min(x1 - x0, z1 - z0) / 2);
            foreach (var r in CityLots.Beside(L.R(x0, z0, x1, z1))) K(block.center.x, block.center.y).Ground(lawn, r, 0.01f, 0.1f);
            float Chance(float wide) => wide > 13 ? 0.5f : 0.14f;
            void Row(float a, float b, float c, float e, bool alongX, float grand)
            {
                for (float s = a; s < b - 4;) { float w = 3 * RI(Lots.a, Lots.b); if (b - (s + w) < 3 * Lots.a) w = b - s; float t = s + w; bool noble = w > 11 && dice.NextDouble() < grand; int floors = RI(low, high + 1) - (noble ? 1 : 0), its = RI(0, 100000); Town.EuroBuilding(alongX ? Rect.MinMaxRect(s, c, t, e) : Rect.MinMaxRect(c, s, e, t), noble ? Grand : look, Mathf.Max(2, floors), its); s = t; }
            }
            bool yard = z1 - z0 > 2 * d + 4 && x1 - x0 > 2 * d + 4;
            if (!yard && Slim && z1 - z0 > (x1 - x0) * 1.3f) { float half = (x0 + x1) / 2; if (x1 - x0 < 13) Row(z0, z1, x0, x1, false, 0); else { Row(z0, z1, x0, half, false, 0); Row(z0, z1, half, x1, false, 0); } }
            else if (!yard) { float mid = (z0 + z1) / 2; if (z1 - z0 > 22) { Row(x0, x1, z0, mid, true, Chance(across[j].wide)); Row(x0, x1, mid, z1, true, Chance(across[j + 1].wide)); } else Row(x0, x1, z0, z1, true, Chance(across[j].wide)); }
            else
            {
                Row(x0, x1, z0, z0 + d, true, Chance(across[j].wide)); Row(x0, x1, z1 - d, z1, true, Chance(across[j + 1].wide)); Row(z0 + d, z1 - d, x0, x0 + d, false, Chance(up[i].wide)); Row(z0 + d, z1 - d, x1 - d, x1, false, Chance(up[i + 1].wide));
                if (!sells) for (int t = 0; t < 3; t++) if (x1 - x0 > 2 * d + 9 && z1 - z0 > 2 * d + 9) Town.EuroTree(L, P(R(x0 + d + 4, x1 - d - 4), R(z0 + d + 4, z1 - d - 4)), t == 0 ? StreetTree : t == 1 && YardTree == Town.EuroPlant.Olive ? Town.EuroPlant.Lemon : YardTree, t == 0 ? R(8, 11) : R(3, 4.5f));
                if (!sells && x1 - x0 > 2 * d + 14 && z1 - z0 > 2 * d + 14) Yard(Rect.MinMaxRect(x0 + d, z0 + d, x1 - d, z1 - d), seed);
            }
            if (!CarFree) for (float x = x0 + 4; x < x1 - 4; x += 6.5f) if (dice.NextDouble() < 0.3f) { var at = P(x, z0 - Walk - 1.3f); if (Basement.Driveway(at.x, at.z) || Town.OnLot(at.x, at.z, 3)) continue; Town.EuroCar(L, at, 90, RI(0, 4) == 0 ? 1 : 0); Solid(x - 1.8f, z0 - Walk - 2.1f, x + 1.8f, z0 - Walk - 0.5f); }
            void Lamp(Vector3 at, int kind, float yaw) { if (!Town.OnLot(at.x, at.z, 0.2f)) Town.EuroLamp(L, at, kind, yaw); } void Tree(Vector3 at, float high) { if (!Town.OnLot(at.x, at.z, 1.5f)) Town.EuroTree(L, at, StreetTree, high); }
            bool wideZ = across[j].wide > 13, wideX = up[i].wide > 13;
            for (float x = x0 + 6; x < x1; x += 28) Lamp(P(x, 0.09f, z0 - Walk + 0.4f), wideZ ? 1 : 0, 90); for (float z = z0 + 10; z < z1; z += 28) Lamp(P(x0 - Walk + 0.4f, 0.09f, z), wideX ? 1 : 0, 0);
            if (wideX) for (float z = z0 + 24; z < z1 - 8; z += 28) Tree(P(x0 - Walk + 0.5f, z), 9.5f); if (wideZ) for (float x = x0 + 20; x < x1 - 8; x += 28) Tree(P(x, z0 - Walk + 0.5f), 9.5f);
            if (sells) { BuildLot(look, Mathf.Clamp(low - 1, 2, 4)); }
        }

        // ---------- What squares and sights share ----------

        /// Paving in panels between bands of pale stone.
        protected void Piazza(float x0, float z0, float x1, float z1, float panel, string field = "#857D73", string band = "#E9DFCB")
        {
            var b = EuroTex.Slabs(band); var f = EuroTex.Slabs(field);
            for (float x = x0; x < x1 - 0.1f; x += 100) for (float z = z0; z < z1 - 0.1f; z += 100) { float xe = Mathf.Min(x + 100, x1), ze = Mathf.Min(z + 100, z1); K((x + xe) / 2, (z + ze) / 2).Ground(f, L.R(x, z, xe, ze), 0.012f, 0.5f); }
            for (float x = x0; x <= x1 + 0.1f; x += panel) { float c = Mathf.Clamp(x, x0 + 0.3f, x1 - 0.3f); K(c, (z0 + z1) / 2).Ground(b, L.R(c - 0.3f, z0, c + 0.3f, z1), 0.018f, 0.5f); }
            for (float z = z0; z <= z1 + 0.1f; z += panel) { float c = Mathf.Clamp(z, z0 + 0.3f, z1 - 0.3f); K((x0 + x1) / 2, c).Ground(b, L.R(x0, c - 0.3f, x1, c + 0.3f), 0.02f, 0.5f); }
        }
        protected void Lamps(float x0, float z0, float x1, float z1, int n) { for (int i = 0; i < n; i++) { float t = n == 1 ? 0.5f : i / (n - 1f), x = Mathf.Lerp(x0, x1, t), z = Mathf.Lerp(z0, z1, t); Town.EuroLamp(L, G(x, z), 1, 0); } }
        protected void Benches(float x0, float z0, float x1, float z1, int n, float yaw) { for (int i = 0; i < n; i++) { float t = n == 1 ? 0.5f : i / (n - 1f), x = Mathf.Lerp(x0, x1, t), z = Mathf.Lerp(z0, z1, t); if (!InView(x, z, 1.5f)) Town.EuroBenchAt(L, G(x, z), yaw, false); } }
        /// Right between somebody who came to look at a sight, and the sight?
        protected bool InView(float x, float z, float half) { foreach (var (_, at, yaw) in L.Spots) { var d = P(x, z) - at; d.y = 0; if (d.magnitude > 16) continue; var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; if (Vector3.Dot(d, f) > 0 && Mathf.Abs(d.x * f.z - d.z * f.x) < half) return true; } return false; }
        protected void Cafes(float x0, float z0, float x1, float z1, int n, string canopy = null) { for (int i = 0; i < n; i++) { float t = n == 1 ? 0.5f : i / (n - 1f); Town.EuroCafe(L, P(Mathf.Lerp(x0, x1, t), Mathf.Lerp(z0, z1, t)), i * 40 % 90, canopy ?? Awning, false); } }
        /// Mountain lands: ground without seams on steep slopes, woods you still see from a summit, and nothing flat past the edge.
        /// No cars in the streets: nothing parked at the curb, and only the electric boxes drive.
        public virtual bool CarFree => false;
        protected virtual bool Wild => false; protected virtual bool Belted => true;
        readonly List<(Vector3 at, float high, bool fir)> woods = new List<(Vector3, float, bool)>();
        void FarTrees(System.Func<float, float, Kit> far)
        {
            var fir = M("#35563A", 0.02f); var leaf = M("#5E8540", 0.02f); foreach (var (at, h, needle) in woods)
            {
                var k = far(at.x - L.Origin.x, at.z - L.Origin.y); float r = h * (needle ? 0.2f : 0.3f), low = at.y + h * (needle ? 0.12f : 0.3f); var top = new Vector3(at.x, at.y + h, at.z);
                for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + h, b = a + Mathf.PI / 2; k.Tri(needle ? fir : leaf, new Vector3(at.x + Mathf.Cos(a) * r, low, at.z + Mathf.Sin(a) * r), top, new Vector3(at.x + Mathf.Cos(b) * r, low, at.z + Mathf.Sin(b) * r), Vector2.zero, Vector2.up, Vector2.right); }
            }
        }
        protected void Trees(Town.EuroPlant kind, float high, params float[] xz) { for (int i = 0; i + 1 < xz.Length; i += 2) { if (Wild) woods.Add((G(xz[i], xz[i + 1]), high + 1, kind == Town.EuroPlant.Spruce || kind == Town.EuroPlant.Pine || kind == Town.EuroPlant.SnowSpruce)); Town.EuroTree(L, G(xz[i], xz[i + 1]), kind, high + Mathf.Abs(xz[i] * 3) % 2); Solid(xz[i] - 0.35f, xz[i + 1] - 0.35f, xz[i] + 0.35f, xz[i + 1] + 0.35f); } }
        protected void Fountain(float x, float z, float r, int kind) { Town.EuroFountain(K(x, z), pale, marble, water, P(x, z), r, kind); SolidPoly(x, z, r + 0.14f, 28, 0); }
        /// A row of houses of one look, filed like a block's: a front on the south (1), north (2), west (4), east (8).
        protected void House(float x0, float z0, float x1, float z1, string look, int floors, int seed, int fronts, int paint = -1, bool shops = true, int top = -1)
        { float h = Height((x0 + x1) / 2, (z0 + z1) / 2), lo = Mathf.Min(Mathf.Min(Height(x0, z0), Height(x1, z0)), Mathf.Min(Height(x0, z1), Height(x1, z1))); if (h - lo > 0.12f) B(K((x0 + x1) / 2, (z0 + z1) / 2), stone, x0 - 0.05f, x1 + 0.05f, lo - 0.5f, h + 0.01f, z0 - 0.05f, z1 + 0.05f); Town.EuroAlone(L, Rect.MinMaxRect(x0, z0, x1, z1), h, look, floors, seed, fronts, paint, top, null, 0.6f, shops); }

        /// A roof or platform you can stand on, y above the street, with a wall or rail round it. Building the city again gives the same one.
        protected Rooftops.Deck High(float x0, float z0, float x1, float z1, float y, float wall)
        { var r = L.R(x0, z0, x1, z1); foreach (var d in Rooftops.Decks) if (d.Area == r && d.Y == y) { d.Blocks.Clear(); return d; } var made = Rooftops.Add(r, y, wall); made.Kept = true; return made; }
        /// An iron ladder up a wall whose outside looks toward yaw, with hoops round it higher up.
        protected void Ladder(float x, float z, float yaw, float top, Rooftops.Deck deck, float inward = 1.6f, float foot = 0)
        {
            var q = Quaternion.Euler(0, yaw, 0); var at = P(x, foot, z); Vector3 A(float u, float y, float o) => at + q * new Vector3(u, y, o); var k = K(x, z);
            foreach (int e in new[] { -1, 1 }) k.Tube(iron, A(e * 0.24f, 0, 0.18f), A(e * 0.24f, top + 1, 0.18f), 0.03f, 6); for (float y = 0.32f; y < top; y += 0.32f) k.Tube(iron, A(-0.24f, y, 0.18f), A(0.24f, y, 0.18f), 0.016f, 5, false);
            for (float y = 3; y < top; y += 1.6f) for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; k.Tube(iron, A(-Mathf.Cos(a) * 0.42f, y, 0.18f + Mathf.Sin(a) * 0.8f), A(-Mathf.Cos(b) * 0.42f, y, 0.18f + Mathf.Sin(b) * 0.8f), 0.02f, 4, false); }
            var f = q * Vector3.forward; Rooftops.Add(new Rooftops.Climb { A = A(0, 0, 0.5f), B = A(0, top - 0.05f, 0.5f), Foot = A(0, 0, 0.95f), Land = A(0, top, -inward), Yaw = yaw + 180, High = deck, Owner = L.Tile(at).gameObject });
        }

        /// The front door of the building nearest (x, z) with a sign over it.
        protected Aurelia.DoorSpot FrontDoor(float x, float z, string sign, string ink, string board, bool home = false) => Abroad.FrontDoor(L, K, Height, x, z, sign, ink, board, home);
        protected void Counter(string kind, float x, float z, string sign, string ink, string board) => Counters.Add((kind, FrontDoor(x, z, sign, ink, board), System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(sign.ToLowerInvariant())));
        protected void Stroll(float x0, float z0, float x1, float z1) => Strolls.Add((G(x0, z0), G(x1, z1)));

        static readonly string[] Models = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald" };
        protected void Someone(float x, float y, float z, float yaw, bool sit = false)
        {
            var at = P(x, y, z); var a = Avatar.Spawn(L.Tile(at), Models[RI(0, Models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person"); a.transform.position = sit ? at + Vector3.up * Sim.SitLift : at; a.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (sit) a.Freeze("sitdown"); else a.Play("idle", false, true);
        }

        /// The people who walk the streets, up and down each stroll.
        void People()
        {
            dice = new System.Random(77);
            foreach (var (a, b) in Strolls)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / 45), 2, 8);
                for (int c = 0; c < n; c++) { float f = (c + (float)dice.NextDouble() * 0.6f) / n; var at = Vector3.Lerp(a, b, f); var who = Avatar.Spawn(L.Tile(at), Models[RI(0, Models.Length)], RI(1, 5), RI(0, 6), RI(0, 8), RI(0, 5), "Person"); who.gameObject.AddComponent<Stroller>().Set(who, a, b, f, dice.NextDouble() < 0.5, R(1.0f, 1.3f)); }
            }
        }
    }
}
