using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The countries you fly to. Each one is a whole world of its own (about four times the
    /// size of home), built far south of home on a clean patch of the map the first time you
    /// fly there, while you're in the air. Its streets, walls and places plug into the same
    /// walking, driving and door systems as home. It's cut into 200 m tiles; only the tiles
    /// around you are switched on, so a country this big stays light on the phone.
    public static partial class Abroad
    {
        public partial class Land
        {
            public string Id, Name, Airport, Code, Language, Hello, Thanks, Currency;
            public Vector2 Origin;              // world position of the country's local (0, 0)
            public Rect Area;                   // world rect you can walk and drive in
            public Transform Root;
            public bool Built;
            /// While it's being built: benches, trees, lamps and bicycles, so a ship's gangway doesn't come down among them.
            public List<Vector3> Standing = new List<Vector3>();
            public Vector3 Arrive;              // where you step out of the arrivals hall
            public float ArriveYaw;
            public Vector3 Door, DoorStand;     // the terminal's front door (and where you stand at it)
            public Vector3 Taxi, Rental;        // the taxi rank and the car rental desk outside arrivals
            public float Hours;                 // flight time from Maple International
            public readonly List<(string name, Vector3 at, float yaw)> Spots = new List<(string, Vector3, float)>();   // taxi destinations
            public System.Func<float, float, float> Height;   // ground height at a local point (hills, cliffs), null = flat
            public readonly List<Rect> Dry = new List<Rect>();      // islands and causeways inside the water
            public readonly List<(Rect r, float y)> Piers = new List<(Rect, float)>();   // plank floors over the sea bed, in the world
            public readonly List<Rect> Canals = new List<Rect>();   // water inside the islands
            public EuroRail Line;               // the railway through the country, if it has one you can ride
            public Func<Vector2, bool> Keep;    // ground kept free while the country is being built
            public Vector3 RunwayA, RunwayB;    // touchdown end and far end of the runway (world)
            public readonly List<(Rect r, string name)> Districts = new List<(Rect, string)>();
            public readonly List<(Rect area, Color color, int layer)> Map = new List<(Rect, Color, int)>();
            public readonly List<(Vector2 at, Color color, string label)> Pins = new List<(Vector2, Color, string)>();
            public readonly Dictionary<Vector2Int, Transform> Tiles = new Dictionary<Vector2Int, Transform>();
            public readonly Dictionary<Vector2Int, GameObject> Far = new Dictionary<Vector2Int, GameObject>();   // the plain ground that stands in for a tile that's off
            public readonly List<Rect> Solids = new List<Rect>();
            public readonly List<Rect> Parking = new List<Rect>();
            public readonly List<CarLot> Dealers = new List<CarLot>();   // its car dealerships (CityDealer.cs)
            public readonly List<Rect> Roads = new List<Rect>();
            public readonly List<Rect> Water = new List<Rect>();   // canals, river, sea: boats float here
            public readonly Dictionary<long, List<int>> hash = new Dictionary<long, List<int>>();
            public readonly List<Transform> Always = new List<Transform>();   // landmarks seen from anywhere
            public readonly List<Deck> Decks = new List<Deck>();   // bridges, piers and tunnels (LandLevels.cs)
            public readonly List<Vector2> Tall = new List<Vector2>();   // from what height to what height a solid stands; missing = all of it
            public readonly List<Way> Ways = new List<Way>();   // every street and road with its name: the map, the route and the road markings

            /// The same land measured from another middle: what's built into it goes to the same lists and tiles, dx and dz
            /// further along. An airport drawn for one country stands anywhere in another this way.
            public Land Shift(float dx, float dz)
            {
                var c = (Land)MemberwiseClone(); c.Base = this; c.Origin += new Vector2(dx, dz); var h = Height; c.Height = h == null ? (Func<float, float, float>)null : (x, z) => h(x + dx, z + dz); return c;
            }
            public bool Under;                  // has rooms and passages under its streets (Decks with a roof)
            public Land Base;                   // the land this is a shifted copy of, else null
            public Vector3 StationTaxi, StationRental;      // the ones outside the station, in a city with an airport too

            public Vector3 W(float x, float z) => new Vector3(Origin.x + x, 0, Origin.y + z);
            public Vector3 W(float x, float y, float z) => new Vector3(Origin.x + x, y, Origin.y + z);
            public Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(Origin.x + x0, Origin.y + z0, Origin.x + x1, Origin.y + z1);

            /// The tile root for anything placed near world point p.
            public Transform Tile(Vector3 p)
            {
                var key = new Vector2Int(Mathf.FloorToInt(p.x / TileSize), Mathf.FloorToInt(p.z / TileSize));
                if (Tiles.TryGetValue(key, out var t)) return t;
                var go = new GameObject("Tile " + key.x + "," + key.y);
                go.transform.SetParent(Root, false);
                Tiles[key] = go.transform;
                return go.transform;
            }

            public void Solid(Rect r)
            {
                int i = Solids.Count;
                Solids.Add(r);
                for (int x = Mathf.FloorToInt(r.xMin / Cell); x <= Mathf.FloorToInt(r.xMax / Cell); x++)
                    for (int z = Mathf.FloorToInt(r.yMin / Cell); z <= Mathf.FloorToInt(r.yMax / Cell); z++)
                    {
                        long k = Key(x, z);
                        if (!hash.TryGetValue(k, out var l)) { l = new List<int>(); hash[k] = l; }
                        l.Add(i);
                    }
            }

            public bool Hit(Vector2 q)
            {
                if (!Built && Keep != null && Keep(q)) return true;
                if (!hash.TryGetValue(Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell)), out var l)) return false;
                foreach (var i in l) if (Solids[i].Contains(q)) return true;
                return false;
            }

            /// A wall that only stands between two heights (a booth on a pier isn't in the way on the beach under it).
            public void Solid(Rect r, float from, float to)
            {
                while (Tall.Count < Solids.Count) Tall.Add(new Vector2(-1e6f, 1e6f));
                Tall.Add(new Vector2(from, to)); Solid(r);
            }

            /// Shuts or opens the walls it picks: a door that has gone up, chairs carried out. (Walls without a height of their own aren't in Tall until something after them is.)
            public void Shut(System.Predicate<Rect> which, bool on)
            {
                while (Tall.Count < Solids.Count) Tall.Add(new Vector2(-1e6f, 1e6f));
                for (int i = 0; i < Solids.Count; i++) if (which(Solids[i])) Tall[i] = on ? new Vector2(-5, 8) : new Vector2(1e6f, 1e6f + 1);
            }

            /// Puts one wall up between two heights, or takes it away: a door of a house on a hill.
            public void Bar(Rect r, float from, float to, bool on)
            {
                while (Tall.Count < Solids.Count) Tall.Add(new Vector2(-1e6f, 1e6f));
                if (hash.TryGetValue(Key(Mathf.FloorToInt(r.center.x / Cell), Mathf.FloorToInt(r.center.y / Cell)), out var l)) foreach (var i in l) if (Solids[i] == r) Tall[i] = on ? new Vector2(from, to) : new Vector2(1e6f, 1e6f + 1);
            }

            /// Whether a wall (by its number in Solids) stands at height y.
            public bool Reaches(int i, float y) => i >= Tall.Count || y > Tall[i].x && y < Tall[i].y;

            /// Hit, for someone whose feet are at height y.
            /// Only what's bigger than "least" one way or the other.
            public bool Hit(Vector2 q, float y, float least)
            {
                if (!hash.TryGetValue(Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell)), out var l)) return false;
                foreach (var i in l) if (Solids[i].Contains(q) && Mathf.Max(Solids[i].width, Solids[i].height) > least && (i >= Tall.Count || y > Tall[i].x && y < Tall[i].y)) return true;
                return false;
            }

            public bool Hit(Vector2 q, float y)
            {
                if (!hash.TryGetValue(Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell)), out var l)) return false;
                foreach (var i in l) if (Solids[i].Contains(q) && (i >= Tall.Count || y > Tall[i].x && y < Tall[i].y)) return true;
                return false;
            }

            /// The wall that stands at a spot, in words, for the test drives' reports.
            public string What(Vector2 q, float y)
            {
                if (hash.TryGetValue(Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell)), out var l)) foreach (var i in l) if (Solids[i].Contains(q) && Reaches(i, y)) return "wall " + i + " of " + Solids.Count + " " + Solids[i];
                return OnWater(q) ? "water" : "no wall";
            }

            public bool OnWater(Vector2 q)
            {
                foreach (var c in Canals) if (c.Contains(q)) return true;
                foreach (var d in Dry) if (d.Contains(q)) return false;
                foreach (var w in Water) if (w.Contains(q)) return true;
                return false;
            }
            public bool OnRoad(Vector2 q) { foreach (var r in Roads) if (r.Contains(q)) return true; return NearWay(q, 0) != null; }

            /// The road whose edge is within pad metres of q, or null.
            public Way NearWay(Vector2 q, float pad)
            {
                foreach (var w in Ways) if (w.Gap(q) < pad) return w;
                return null;
            }

            public string DistrictAt(Vector3 p)
            {
                var q = new Vector2(p.x, p.z);
                foreach (var (r, n) in Districts) if (r.Contains(q)) return n;
                return Name;
            }
        }

        /// A street or country road: its middle line in world x and z, finely cut along the curves.
        public class Way
        {
            public string Name;
            public int Kind;        // 0 city street, 1 country road, 2 gravel, 3 packed snow
            public float Width;     // edge to edge of what you drive on
            public bool Main;       // named big on the map
            public float Lift;      // how far its surface sits above the ground (a bridge deck)
            public bool Fast;       // a motorway: two lanes each way, a wall down the middle, no limit
            public bool Track;      // a race track: curbs and edge lines, and no traffic
            public bool High;       // a freeway up on its deck: on the map, but no corner with the streets under it
            public readonly List<Vector2> P = new List<Vector2>();
            public readonly List<float> S = new List<float>();   // metres from the start at each point
            public Rect Box;
            public float Len => S.Count == 0 ? 0 : S[S.Count - 1];

            public void Close()
            {
                S.Clear(); float s = 0; var lo = P[0]; var hi = P[0];
                for (int i = 0; i < P.Count; i++)
                {
                    if (i > 0) s += (P[i] - P[i - 1]).magnitude;
                    S.Add(s); lo = Vector2.Min(lo, P[i]); hi = Vector2.Max(hi, P[i]);
                }
                Box = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            }

            /// The point s metres along, and which way the road runs there.
            public Vector2 At(float s, out Vector2 dir)
            {
                int lo = 0, hi = P.Count - 2;
                while (lo < hi) { int m = (lo + hi + 1) / 2; if (S[m] <= s) lo = m; else hi = m - 1; }
                var d = P[lo + 1] - P[lo]; float l = Mathf.Max(d.magnitude, 1e-4f); dir = d / l;
                return P[lo] + dir * Mathf.Clamp(s - S[lo], 0, l);
            }

            /// Metres from q to the road's edge (negative on the road, far away once it's clearly off it).
            public float Gap(Vector2 q) => Gap(q, out _);

            public float Gap(Vector2 q, out float along)
            {
                along = 0;
                if (q.x < Box.xMin - 60 || q.x > Box.xMax + 60 || q.y < Box.yMin - 60 || q.y > Box.yMax + 60) return 1000;
                float best = 1e12f;
                for (int i = 0; i + 1 < P.Count; i++)
                {
                    var ab = P[i + 1] - P[i]; float t = Mathf.Clamp01(Vector2.Dot(q - P[i], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                    float d = (P[i] + ab * t - q).sqrMagnitude;
                    if (d < best) { best = d; along = Mathf.Lerp(S[i], S[i + 1], t); }
                }
                return Mathf.Sqrt(best) - Width / 2;
            }
        }

        public const float TileSize = 200, Cell = 25, ShowRadius = 430;
        /// Your own planes standing about over here: they stop you and your car.
        public static readonly List<Rect> Parked = new List<Rect>(); public static bool ByPlane(Vector2 q) { foreach (var r in Parked) if (r.Contains(q)) return true; return false; }
        public static long CellKey(Vector2 q) => Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell));
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        public static readonly List<Land> Lands = new List<Land>();
        public static Land Here;   // the country you're in now (null at home)
        static float streamClock;
        static Vector2Int lastTile = new Vector2Int(int.MinValue, 0);

        public static Land Italy => Lands.Find(l => l.Id == "italy");
        public static Land Sweden => Lands.Find(l => l.Id == "sweden");

        static Abroad()
        {
            // Far south of home, past the ocean, on ground nothing at home can see (the camera
            // draws 320 m at most). Italy-inspired first, then a Sweden-inspired country.
            Lands.Add(new Land
            {
                Id = "italy", Name = "Italia", Airport = "Rome International", Code = "FCO", Language = "Italian",
                Hello = "Ciao!", Thanks = "Grazie!", Currency = "euro",
                Origin = new Vector2(0, -9000), Area = Rect.MinMaxRect(-3000, -10500, 3000, -7500),
            });
            Lands.Add(new Land
            {
                Id = "sweden", Name = "Sverige", Airport = "Stockholm Airport", Code = "ARN", Language = "Swedish",
                Hello = "Hej!", Thanks = "Tack!", Currency = "krona",
                Origin = new Vector2(0, -21000), Area = Rect.MinMaxRect(-3000, -22500, 3000, -19500),
            });
            // The far north: no airport, a night train from Norrhamn Centralen.
            Lands.Add(new Land
            {
                Id = "norrland", Name = "Norrland", Airport = "Kiruna station", Code = "KRN", Language = "Swedish",
                Hello = "Hej!", Thanks = "Tack!", Currency = "krona",
                Origin = new Vector2(0, -27000), Area = Rect.MinMaxRect(-3000, -28500, 3000, -25500),
            });
            // The West: no plane needed, the interstate runs into it (West.cs, LifeWest.cs).
            Lands.Add(new Land
            {
                Id = "west", Name = "Santa Monica", Airport = "I-10", Code = "WST", Language = "English", Hello = "Welcome to the coast!", Thanks = "Thanks!", Currency = "dollar",
                Origin = West.O, Area = Rect.MinMaxRect(West.O.x - 1300, West.O.y - 1330, West.O.x + 9880, West.O.y + 6700), Height = West.Height,
            });
            AddCities();
        }

        /// The cities you reach by rail (EuroCity.cs).
        static void AddCities()
        {
            foreach (var c in EuroCity.All)
            {
                var net = EuroNet.On(c.Id); var g = c.Ground; var port = Nations.PortOf(c.Id);
                Lands.Add(new Land { Id = c.Id, Name = c.Name, Airport = port?.Name ?? net.Station, Code = port?.Code ?? c.Name.Substring(0, 3).ToUpper(), Language = c.Language, Hello = c.Hello, Thanks = c.Thanks, Currency = c.Id == "newyork" ? "dollar" : c.Id == "dubai" ? "dirham" : "euro", Origin = c.Origin, Area = new Rect(c.Origin.x + g.xMin, c.Origin.y + g.yMin, g.width, g.height) });
            }
        }

        public static Land Coast => Lands.Find(l => l.Id == "west");

        public static Land At(Vector2 q)
        {
            foreach (var l in Lands) if (l.Built && l.Area.Contains(q)) return l;
            return Here != null && Here.Built && Here.Area.Contains(q) ? Here : null;      // the open line between two countries isn't one of them
        }

        public static Land At(Vector3 p) => At(new Vector2(p.x, p.z));

        /// Can you walk at q (only asked for points outside home)?
        public static bool Walkable(Vector2 q)
        {
            if (Parked.Count > 0 && ByPlane(q)) return false; var l = At(q);
            if (l != null && l.Under && Feet < -3) { if (OnDeck(q, Feet)) return true; float dug = H(q.x, q.y); return dug < -2 && Mathf.Abs(dug - Feet) < 1.6f; }      // what stands in the street over you isn't in the way
            if (l != null && l.Decks.Count > 0 && Town.I != null) { int shop = Town.I.InShop(q, Feet); if (shop != 0) return shop > 0; }
            if (l != null && l.Decks.Count > 0) return !l.Hit(q, Feet) && (!l.OnWater(q) || OnDeck(q, Feet));
            return l != null && !l.Hit(q, Feet) && !l.OnWater(q);      // by height: a door that has gone up isn't in the way
        }

        /// Is a car blocked at q? Abroad that's a wall, water or the edge of the country.
        public static bool CarBlocked(Vector2 q, bool boat)
        {
            if (Parked.Count > 0 && ByPlane(q)) return true; var l = At(q);
            if (l == null) return true;
            if (boat) return !l.OnWater(q) || l.Line != null && l.Hit(q) && l.Line.Off(q, out _) < 8;      // the viaduct's piers
            return l.Hit(q) || l.OnWater(q);
        }

        /// The same for a car at a height of its own: bridges, piers and tunnels.
        public static bool CarBlocked(Vector3 here, Vector3 there, bool boat)
        {
            var q = new Vector2(there.x, there.z); var l = At(q);
            if (l == null || boat) return CarBlocked(q, boat); if (l.Decks.Count == 0) return l.Hit(q, here.y) || l.OnWater(q);
            return l.Hit(q, here.y) || l.OnWater(q) && !OnDeck(q, here.y) || DropsAt(here, there);
        }

        /// Ground height abroad (only asked for points far south of home).
        public static float H(float x, float z)
        {
            if (z > -5000) return 0;
            var l = At(new Vector2(x, z));
            return l == null || l.Height == null ? 0 : l.Height(x - l.Origin.x, z - l.Origin.y);
        }

        public static bool Hilly(Vector3 p) => p.z < -5000 && (H(p.x, p.z) != 0 || Here != null && Here.Decks.Count > 0);

        public static string District(Vector3 p) { var l = At(p); return l == null ? null : l.DistrictAt(p); }

        /// How far round you the ground is switched on: further while a plane carries you along the runway.
        public static float Sight { get => sight; set { if (sight == value) return; sight = value; lastTile = new Vector2Int(int.MinValue, 0); streamClock = 0; } }
        static float sight = ShowRadius;

        /// Switch on the tiles near you, off the rest. Cheap: runs twice a second.
        public static void Stream(Vector3 me, bool force = false)
        {
            Town.EuroTick(Here, me, force);
            streamClock -= Time.unscaledDeltaTime;
            if (streamClock > 0 && !force) return;
            streamClock = 0.5f;
            var here = new Vector2Int(Mathf.FloorToInt(me.x / TileSize), Mathf.FloorToInt(me.z / TileSize));
            if (here == lastTile && !force) return;
            lastTile = here;
            foreach (var l in Lands)
            {
                if (!l.Built || l.Root == null) continue;
                bool inside = l == Here;
                if (l.Root.gameObject.activeSelf != inside) l.Root.gameObject.SetActive(inside);
                if (!inside) continue;
                foreach (var kv in l.Tiles)
                {
                    var c = new Vector2((kv.Key.x + 0.5f) * TileSize, (kv.Key.y + 0.5f) * TileSize);
                    bool on = (c - new Vector2(me.x, me.z)).magnitude < sight;
                    if (kv.Value.gameObject.activeSelf != on) kv.Value.gameObject.SetActive(on);
                    if (l.Far.TryGetValue(kv.Key, out var far) && far.activeSelf == on) far.SetActive(!on);
                }
            }
        }

        /// The front door of the building nearest local (x, z), on the side that faces the
        /// point, with a sign over it. Picks a wall you can actually stand in front of.
        public static Aurelia.DoorSpot FrontDoor(Land L, Func<float, float, Kit> K, Func<float, float, float> Height, float x, float z, string sign, string signHex, string boardHex, bool home = false)
        {
            var q = new Vector2(L.Origin.x + x, L.Origin.y + z);
            Aurelia.DoorSpot best = default; float bestD = 60; Rect bestR = default; int bestSide = 0;
            foreach (var r in L.Solids)
            {
                if (r.width < 5 || r.height < 5 || r.width > 140 || r.height > 140) continue;
                if (r.xMin > q.x + 60 || r.xMax < q.x - 60 || r.yMin > q.y + 60 || r.yMax < q.y - 60) continue;
                // The four walls; take the nearest one whose outside is open ground.
                for (int side = 0; side < 4; side++)
                {
                    Vector2 n = side == 0 ? Vector2.left : side == 1 ? Vector2.right : side == 2 ? Vector2.down : Vector2.up;
                    Vector2 e;
                    if (side < 2) e = new Vector2(side == 0 ? r.xMin : r.xMax, Mathf.Clamp(q.y, r.yMin + 1.6f, r.yMax - 1.6f));
                    else e = new Vector2(Mathf.Clamp(q.x, r.xMin + 1.6f, r.xMax - 1.6f), side == 2 ? r.yMin : r.yMax);
                    float d = (q - e).magnitude + (Vector2.Dot(q - e, n) < 0 ? 25 : 0);
                    if (d >= bestD) continue;
                    var st = e + n * 1.3f;
                    if (L.Hit(st) || L.OnWater(st) || L.Hit(e + n * 0.6f)) continue;
                    bestD = d; bestR = r; bestSide = side;
                    float lx = e.x - L.Origin.x, lz = e.y - L.Origin.y;
                    float h = Height(lx + n.x * 1.3f, lz + n.y * 1.3f);
                    best = new Aurelia.DoorSpot
                    {
                        Door = new Vector3(e.x + n.x * 0.08f, h, e.y + n.y * 0.08f),
                        Stand = new Vector3(st.x, h, st.y),
                        Face = Mathf.Atan2(-n.x, -n.y) * Mathf.Rad2Deg,
                        Ok = true,
                    };
                }
            }
            if (!best.Ok) { float h0 = Height(x, z); var at = L.W(x, h0, z); return new Aurelia.DoorSpot { Door = at, Stand = at, Face = 0, Ok = true }; }
            // The door, a sign board and the name over it (on the tile the door is in).
            var nn = new Vector3(-Mathf.Sin(best.Face * Mathf.Deg2Rad), 0, -Mathf.Cos(best.Face * Mathf.Deg2Rad));
            // Buildings with real fronts get the door built into them: a shop of its own, or the house's gate.
            if (Town.EuroDoor(bestR, bestSide, bestSide < 2 ? best.Door.z : best.Door.x, sign, signHex, boardHex, home, out float along))
            {
                var move = bestSide < 2 ? new Vector3(0, 0, along - best.Door.z) : new Vector3(along - best.Door.x, 0, 0);
                best.Door += move; best.Stand += move;
                return best;
            }
            var k = K(best.Door.x - L.Origin.x, best.Door.z - L.Origin.y);
            var side3 = Vector3.Cross(Vector3.up, nn);
            var c = best.Door;
            k.Box(Shapes.Mat(Shapes.Hex("#3B2A1E"), 0.35f), c + Vector3.up * 1.25f + nn * 0.04f, new Vector3(1.8f, 2.5f, 0.12f), Quaternion.LookRotation(nn), Vector2.one);
            k.Box(Shapes.Mat(Shapes.Hex("#C9A227"), 0.8f), c + Vector3.up * 1.2f + nn * 0.12f + side3 * 0.6f, new Vector3(0.08f, 0.08f, 0.08f), Quaternion.LookRotation(nn), Vector2.one);
            k.Box(Shapes.Mat(Shapes.Hex(boardHex), 0.3f), c + Vector3.up * 3.05f + nn * 0.1f, new Vector3(Mathf.Clamp(sign.Length * 0.32f + 0.8f, 2.6f, 7f), 0.62f, 0.12f), Quaternion.LookRotation(nn), Vector2.one);
            var holder = new GameObject("Sign " + sign).transform;
            holder.SetParent(L.Tile(c), false);
            holder.position = c + Vector3.up * 3.05f + nn * 0.17f;
            float yaw = Mathf.Atan2(nn.x, nn.z) * Mathf.Rad2Deg;
            Jet.Letters(holder, Vector3.zero, yaw, sign, signHex, Mathf.Clamp(sign.Length * 0.32f + 0.6f, 2.4f, 6.8f), 0.46f);
            return best;
        }


        /// Turns the meshes gathered so far into tiles and drops the raw vertex lists, a few
        /// tiles a frame. Called after each big part of a country so the build never holds the
        /// whole country twice in memory (that crashed phones on the flight out).
        public static System.Collections.IEnumerator FlushKits(Land L, Dictionary<Vector2Int, Kit> kits, string prefix)
        {
            int n = 0;
            foreach (var kv in kits)
            {
                var c = new Vector3((kv.Key.x + 0.5f) * TileSize, 0, (kv.Key.y + 0.5f) * TileSize);
                var tile = L.Tile(c);
                if (Here != L && tile.gameObject.activeSelf) tile.gameObject.SetActive(false);
                var made = kv.Value.Build(tile, prefix + " " + kv.Key, true, true);
                // Blades and wildflowers stand on the ground abroad too (Meadow): lawns are mown, all other grass grows wild.
                foreach (var r in made.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && m != Look.Lawn(1) && m.name.StartsWith("Surf grass")) Meadow.Country.Add(m);
                Meadow.Learn(made.transform, true);
                if (++n % 6 == 0) yield return null;
            }
            kits.Clear();
            Crumb("built " + prefix + " part, " + n + " tiles");
            yield return null;
        }

        /// Frees a country you've left: its meshes, objects and maps. It's built again (while
        /// you fly) the next time you go. Only one country is kept in memory at a time.
        public static void Unload(Land l)
        {
            if (l == null || !l.Built || l == Here) return;
            // First, so its shops are out of the way: their shapes are shared and stay for the next visit.
            if (l.Id == "west" && Town.I != null) Town.I.WestDown();
            if (l.Root != null)
            {
                foreach (var mf in l.Root.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.name == Kit.KitMesh) UnityEngine.Object.Destroy(mf.sharedMesh);
                UnityEngine.Object.Destroy(l.Root.gameObject);
            }
            Town.EuroClear(l);
            l.Root = null; l.Built = false;
            l.Tiles.Clear(); l.Far.Clear(); l.Solids.Clear(); l.hash.Clear(); l.Dry.Clear(); l.Piers.Clear(); l.Canals.Clear(); l.Water.Clear();
            l.Roads.Clear(); l.Parking.Clear(); l.Dealers.Clear(); l.Districts.Clear(); l.Spots.Clear(); l.Map.Clear(); l.Pins.Clear(); l.Always.Clear(); l.Ways.Clear(); l.Decks.Clear(); l.Tall.Clear(); l.Limits.Clear(); l.LimitMetres = 0; l.Line = null; l.Keep = null;
        }

        /// Frees every country except keep (null = keep none).
        public static void UnloadAllBut(Land keep)
        {
            bool any = false;
            foreach (var l in Lands) if (l != keep && l.Built) { Unload(l); any = true; }
            if (any) { Resources.UnloadUnusedAssets(); System.GC.Collect(); }
        }

        // ---------- Crash breadcrumbs ----------

        /// The last thing the flight or a country build was doing, with memory in use, kept in a
        /// file until the flight lands. If the game dies mid-flight it's still there next launch.
        public static string CrumbPath => System.IO.Path.Combine(Application.persistentDataPath, "flight-crumb.txt");
        public static string LastCrumb;
        public static readonly System.Text.StringBuilder CrumbLog = new System.Text.StringBuilder();

        public static long MemMB => UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);

        public static void Crumb(string stage)
        {
            try
            {
                if (stage == null) { if (System.IO.File.Exists(CrumbPath)) System.IO.File.Delete(CrumbPath); return; }
                long alloc = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
                long mono = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / (1024 * 1024);
                string line = System.DateTime.Now.ToString("HH:mm:ss") + " " + stage + " · " + alloc + " MB used, " + MemMB + " MB reserved, " + mono + " MB scripts, phone " + SystemInfo.systemMemorySize + " MB";
                LastCrumb = line;
                CrumbLog.AppendLine(line);
                System.IO.File.AppendAllText(CrumbPath, line + "\n");
            }
            catch { }
        }
    }
}
