using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The countries you fly to. Each one is a whole world of its own (about four times the
    /// size of home), built far south of home on a clean patch of the map the first time you
    /// fly there, while you're in the air. Its streets, walls and places plug into the same
    /// walking, driving and door systems as home. It's cut into 200 m tiles; only the tiles
    /// around you are switched on, so a country this big stays light on the phone.
    public static class Abroad
    {
        public class Land
        {
            public string Id, Name, Airport, Code, Language, Hello, Thanks, Currency;
            public Vector2 Origin;              // world position of the country's local (0, 0)
            public Rect Area;                   // world rect you can walk and drive in
            public Transform Root;
            public bool Built;
            public Vector3 Arrive;              // where you step out of the arrivals hall
            public float ArriveYaw;
            public Vector3 Door, DoorStand;     // the terminal's front door (and where you stand at it)
            public Vector3 Taxi, Rental;        // the taxi rank and the car rental desk outside arrivals
            public float Hours;                 // flight time from Maple International
            public readonly List<(string name, Vector3 at, float yaw)> Spots = new List<(string, Vector3, float)>();   // taxi destinations
            public System.Func<float, float, float> Height;   // ground height at a local point (hills, cliffs), null = flat
            public readonly List<Rect> Dry = new List<Rect>();      // islands and causeways inside the water
            public readonly List<Rect> Canals = new List<Rect>();   // water inside the islands
            public Vector3 RunwayA, RunwayB;    // touchdown end and far end of the runway (world)
            public readonly List<(Rect r, string name)> Districts = new List<(Rect, string)>();
            public readonly List<(Rect area, Color color, int layer)> Map = new List<(Rect, Color, int)>();
            public readonly List<(Vector2 at, Color color, string label)> Pins = new List<(Vector2, Color, string)>();
            public readonly Dictionary<Vector2Int, Transform> Tiles = new Dictionary<Vector2Int, Transform>();
            public readonly List<Rect> Solids = new List<Rect>();
            public readonly List<Rect> Parking = new List<Rect>();
            public readonly List<Rect> Roads = new List<Rect>();
            public readonly List<Rect> Water = new List<Rect>();   // canals, river, sea: boats float here
            public readonly Dictionary<long, List<int>> hash = new Dictionary<long, List<int>>();
            public readonly List<Transform> Always = new List<Transform>();   // landmarks seen from anywhere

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
                if (!hash.TryGetValue(Key(Mathf.FloorToInt(q.x / Cell), Mathf.FloorToInt(q.y / Cell)), out var l)) return false;
                foreach (var i in l) if (Solids[i].Contains(q)) return true;
                return false;
            }

            public bool OnWater(Vector2 q)
            {
                foreach (var c in Canals) if (c.Contains(q)) return true;
                foreach (var d in Dry) if (d.Contains(q)) return false;
                foreach (var w in Water) if (w.Contains(q)) return true;
                return false;
            }
            public bool OnRoad(Vector2 q) { foreach (var r in Roads) if (r.Contains(q)) return true; return false; }

            public string DistrictAt(Vector3 p)
            {
                var q = new Vector2(p.x, p.z);
                foreach (var (r, n) in Districts) if (r.Contains(q)) return n;
                return Name;
            }
        }

        public const float TileSize = 200, Cell = 25, ShowRadius = 430;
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
                Id = "italy", Name = "Italia", Airport = "Aurelia International", Code = "AUR", Language = "Italian",
                Hello = "Ciao!", Thanks = "Grazie!", Currency = "euro",
                Origin = new Vector2(0, -9000), Area = Rect.MinMaxRect(-3000, -10500, 3000, -7500),
            });
            Lands.Add(new Land
            {
                Id = "sweden", Name = "Sverige", Airport = "Norrhamn Airport", Code = "NRH", Language = "Swedish",
                Hello = "Hej!", Thanks = "Tack!", Currency = "krona",
                Origin = new Vector2(0, -21000), Area = Rect.MinMaxRect(-3000, -22500, 3000, -19500),
            });
            // The far north: no airport, a night train from Norrhamn Centralen.
            Lands.Add(new Land
            {
                Id = "norrland", Name = "Norrland", Airport = "Kiruvik station", Code = "KRV", Language = "Swedish",
                Hello = "Hej!", Thanks = "Tack!", Currency = "krona",
                Origin = new Vector2(0, -27000), Area = Rect.MinMaxRect(-3000, -28500, 3000, -25500),
            });
        }

        public static Land At(Vector2 q)
        {
            foreach (var l in Lands) if (l.Built && l.Area.Contains(q)) return l;
            return null;
        }

        public static Land At(Vector3 p) => At(new Vector2(p.x, p.z));

        /// Can you walk at q (only asked for points outside home)?
        public static bool Walkable(Vector2 q)
        {
            var l = At(q);
            return l != null && !l.Hit(q) && !l.OnWater(q);
        }

        /// Is a car blocked at q? Abroad that's a wall, water or the edge of the country.
        public static bool CarBlocked(Vector2 q, bool boat)
        {
            var l = At(q);
            if (l == null) return true;
            if (boat) return !l.OnWater(q);
            return l.Hit(q) || l.OnWater(q);
        }

        /// Ground height abroad (only asked for points far south of home).
        public static float H(float x, float z)
        {
            if (z > -5000) return 0;
            var l = At(new Vector2(x, z));
            return l == null || l.Height == null ? 0 : l.Height(x - l.Origin.x, z - l.Origin.y);
        }

        public static bool Hilly(Vector3 p) => p.z < -5000 && H(p.x, p.z) != 0;

        public static string District(Vector3 p) { var l = At(p); return l == null ? null : l.DistrictAt(p); }

        /// Switch on the tiles near you, off the rest. Cheap: runs twice a second.
        public static void Stream(Vector3 me, bool force = false)
        {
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
                    bool on = (c - new Vector2(me.x, me.z)).magnitude < ShowRadius;
                    if (kv.Value.gameObject.activeSelf != on) kv.Value.gameObject.SetActive(on);
                }
            }
        }
    }
}
