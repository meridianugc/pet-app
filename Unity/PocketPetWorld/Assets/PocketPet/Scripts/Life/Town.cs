using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The town around your home: a grid of streets (Maple Lane, Main Street, Downtown,
    /// Park Road, Oak Street, Auto Row) with sidewalks, crosswalks, stoplights and street
    /// lamps; houses, shops, towers, Maple Park with its pond, the Pump &amp; Go gas station
    /// and the Row Motors car lot. Also the road graph that traffic drives on.
    public partial class Town : MonoBehaviour
    {
        public static Town I { get; private set; }

        public class Road
        {
            public string Name;
            public bool Horizontal;     // runs along X
            public float At, From, To, Width;
            public bool Highway, City;            // Loop 1 (no sidewalks or lamps) / Maple City streets
            public bool Wide;                     // the I-5: five lanes each way
            public bool Sky;                      // an elevated freeway: only joins other roads at its own ends
            public bool Fast, Track;              // abroad: a motorway without a limit; a race track nobody else drives on
            public bool Mountain;                 // Pinecrest Pass and the logging road: drawn on the mountainside by TownPinecrest
            public Rect Area => Horizontal ? new Rect(From - Width / 2, At - Width / 2, To - From + Width, Width) : new Rect(At - Width / 2, From - Width / 2, Width, To - From + Width);
        }

        public class Node
        {
            public int Index;
            public Vector3 P;
            public Road H, V;
            public readonly List<int> Links = new List<int>();
            public bool Signal;
            public float Offset;
            public readonly List<(bool horizontal, Renderer red, Renderer yellow, Renderer green)> Heads = new List<(bool, Renderer, Renderer, Renderer)>();
            public int Shown = -1;      // the colors its lamps have now
        }

        public readonly List<Road> Roads = new List<Road>();
        /// Building blocks with their roof height (footprint, top y): what a sniper's bullet can't pass through.
        public List<(Rect foot, float top)> Roofs = new List<(Rect, float)>();
        public readonly List<Node> Nodes = new List<Node>();
        public List<Rect> Solids = new List<Rect>();        // not readonly: a piece of a big land being made has its own (TownPieces.cs)
        public List<Rect> Parking = new List<Rect>();
        public List<(Rect area, Color color, int layer)> Map = new List<(Rect, Color, int)>();
        /// Where something can disappear.
        public readonly List<Vector3> Dumpsters = new List<Vector3>();
        public List<(Vector2 at, Color color, string label)> Pins = new List<(Vector2, Color, string)>();
        public readonly List<Renderer> LampGlows = new List<Renderer>();
        public readonly List<Light> StreetLights = new List<Light>();
        public readonly List<Transform> Showroom = new List<Transform>();   // display car spots
        public Rect GasZone, Lot, World = new Rect(-1700, -936, 3600, 936 + BeltNorthZ + 80);   // up to z 2480: both airports with their long runways and the beltway round them; down past the end of Sunset Pier
        /// Where the camera may roam outdoors.
        public Rect CamBounds => Abroad.Here != null ? Abroad.Here.Area : new Rect(World.xMin + 6, World.yMin + 6, World.width - 10, World.height - 10);
        public Vector2 PondCenter = new Vector2(-80, -64), PondSize = new Vector2(15, 9.5f);
        public Vector3 DealerExit = new Vector3(121, 0, -24.2f);   // open strip at the lot's north end, clear of the stalls
        public float DealerExitYaw = 270;                             // nose toward Auto Row
        public Vector3 GasPump = new Vector3(57, 0, -50);
        Transform root;
        internal Transform TopLevel => root;
        internal Transform HomeRoot => homeRoot; Transform homeRoot;      // the town itself, whatever is being made
        internal Parcel Making => parcel;

        public const float Sidewalk = 1.6f;
        public const float Lane = 1.9f;      // lane center offset from the road center

        static readonly Material Curb = Surf.Get("concrete", "#CFC9BF", 2);
        static readonly Material White = Surf.Get("marks", "#F4F4F0");
        static readonly Material Yellow = Surf.Get("marks", "#F2D45C");
        static readonly Material Pole = Shapes.Mat(Shapes.Hex("#3A3F4A"), 0.55f);
        static readonly Color MapRoad = Shapes.Hex("#E9ECF2"), MapBlock = Shapes.Hex("#5B6478"), MapPark = Shapes.Hex("#5FAE6A"), MapWater = Shapes.Hex("#58A6D6"), MapLot = Shapes.Hex("#8892A6");

        public static Town Build(Transform parent)
        {
            var go = new GameObject("Town");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Town>();
            I = t;
            ParkingGarage.All.Clear(); AirHouse.All.Clear(); ParkingGarage.Keep.Clear(); Rooftops.Clear();
            t.root = t.homeRoot = go.transform;
            t.Lay();
            return t;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---------- Layout ----------

        void Lay()
        {
            // Grass under the whole town (the home lawn sits on top of it).
            PlanBasements();
            foreach (var r in AroundRamps(Rect.MinMaxRect(Mtn.East, ShoreZ - 6, RiverW, NorthZ))) { if (r.Overlaps(Home.LiftHole)) Look.GroundHole(root, r, Home.LiftHole, -0.012f, Look.Lawn(0.35f), "Town lawn"); else Look.Ground(root, r, -0.012f, Look.Lawn(0.35f), "Town lawn"); }
            foreach (var r in CargoTunnel.Around(Rect.MinMaxRect(Mtn.East, NorthZ, RiverW, World.yMax))) Look.Ground(root, r, -0.012f, Look.Lawn(0.35f), "Town lawn");
            Map.Add((World, Shapes.Hex("#7FAF72"), 0));
            HomeBasements();

            Roads.Add(new Road { Name = "Maple Lane", Horizontal = true, At = -12.1f, From = -46, To = LoopE, Width = 7 });
            Roads.Add(new Road { Name = "Main Street", Horizontal = true, At = -62, From = -46, To = 112, Width = 9 });
            Roads.Add(new Road { Name = "Downtown Avenue", Horizontal = true, At = -112, From = -46, To = LoopE, Width = 9 });
            Roads.Add(new Road { Name = "Park Road", Horizontal = false, At = -46, From = -112, To = -12.1f, Width = 8 });
            Roads.Add(new Road { Name = "Oak Street", Horizontal = false, At = 40, From = LoopS, To = -12.1f, Width = 8 });
            Roads.Add(new Road { Name = "Auto Row", Horizontal = false, At = 112, From = -206, To = -12.1f, Width = 8 });
            // Willow Heights, the new neighborhood south of downtown.
            Roads.Add(new Road { Name = "Hillcrest Road", Horizontal = true, At = -160, From = 40, To = LoopE, Width = 7 });
            Roads.Add(new Road { Name = "Willow Circle", Horizontal = true, At = -206, From = 40, To = LoopE, Width = 7 });
            // Route 9, the highway along the east side, and the Flats beyond it.
            Roads.Add(new Road { Name = "Route 9", Horizontal = false, At = HighwayX, From = LoopS, To = LoopN, Width = 14 });
            Roads.Add(new Road { Name = "Ash Street", Horizontal = false, At = 230, From = -206, To = -112, Width = 7 });
            CityRoads();
            SkylineRoads();
            DuneRoads();
            CottageRoads();
            ServiceRoads();
            StackRoads();
            SilverBayRoads();
            I10Roads();
            PalmShoresRoads();
            PinecrestRoads();
            AirportRoads();
            StripRoads();
            LegendsRoads();
            AutoWorldRoads();
            IronRoads();
            DriftRoads();
            I35Roads();
            DiagonalRoads();
            BeltwayRoads(); PlanRail(); PlanNorthfield();
            I10WestRoads();
            US287Roads();
            FieldRoads();
            Roads.Add(new Road { Name = "Flint Street", Horizontal = false, At = FlatsEast, From = -206, To = -112, Width = 7 });

            // Nodes where roads cross.
            foreach (var h in Roads) if (h.Horizontal)
                foreach (var v in Roads) if (!v.Horizontal && v.At >= h.From - 0.1f && v.At <= h.To + 0.1f && h.At >= v.From - 0.1f && h.At <= v.To + 0.1f)
                {
                    // An elevated freeway flies over everything it crosses; it only meets roads at its ends.
                    if ((h.Sky || v.Sky) && !(Mathf.Abs(v.At - h.From) < 0.1f || Mathf.Abs(v.At - h.To) < 0.1f || Mathf.Abs(h.At - v.From) < 0.1f || Mathf.Abs(h.At - v.To) < 0.1f)) continue;
                    Nodes.Add(new Node { Index = Nodes.Count, P = V(v.At, 0, h.At), H = h, V = v });
                }
            foreach (var n in Nodes)
                foreach (var m in Nodes)
                {
                    if (n == m) continue;
                    bool sameH = n.H == m.H, sameV = n.V == m.V;
                    if (!sameH && !sameV) continue;
                    // Only link neighbors (no node in between).
                    bool between = Nodes.Exists(o => o != n && o != m && (sameH ? o.H == n.H && Mathf.Min(n.P.x, m.P.x) < o.P.x && o.P.x < Mathf.Max(n.P.x, m.P.x) : o.V == n.V && Mathf.Min(n.P.z, m.P.z) < o.P.z && o.P.z < Mathf.Max(n.P.z, m.P.z)));
                    if (!between) n.Links.Add(m.Index);
                }
            // Loop 1 has no stoplights: traffic flows through its exits.
            foreach (var n in Nodes) { n.Signal = n.Links.Count >= 3 && !n.H.Highway && !n.V.Highway; n.Offset = (Twin(n) ?? n).Index * 3.7f; }
            Launch.Did("road plan");
            Launch.Run(PlanOverpasses, PlanI10, PlanI35, PlanDiagonals, PlanBeltway, PlanI10West, I10WestBeltCuts, PlanUS287, PlanCargo);
            Mtn.BuildAhead(); Launch.Did("mountains begun");
            for (int i = 0; i < Roads.Count; i++) { long had = Launch.Held; DrawRoad(Roads[i]); Launch.Grew("road", had); if (i == 0) Launch.Did("first road"); }
            foreach (var n in Nodes) { long had = Launch.Held; DrawCrossing(n); Launch.Grew("crossing", had); }
            Launch.Did("roads");
            Launch.Run(Houses, Shops, Park, GasStation, Dealer, Willow, Highway, Flats, LoopHighway, City, Skyline, Overpasses, HighwayExtras, DuneLand, CottageLand,
                SilverBay, I10Dressing, I35Dressing, DiagonalDressing, BeltwayDressing, I10WestDressing, US287Dressing, PalmShores, Pinecrest, Airport, Northfield, DragStrip,
                Legends, IronHorse, DriftPark, F1Circuit, EastgateField, FarPlaces, HomeDriveways, Lamps, StreetLife, HomeLots, HideBehind);
        }

        void DrawRoad(Road r)
        {
            float y = r.Horizontal ? 0.010f : 0.012f;
            if (r.Mountain) { Map.Add((r.Area, MapRoad, 2)); return; }
            if (r.Highway && Spans.Exists(sp => sp.R == r)) DrawHighwayGround(r);
            else Look.Ground(root, r.Area, y, Look.Asphalt(), r.Name);
            Map.Add((r.Area, MapRoad, 2));
            // Sidewalks between crossings on both sides.
            var along = Nodes.FindAll(n => (r.Horizontal ? n.H : n.V) == r);
            along.Sort((a, b) => (r.Horizontal ? a.P.x : a.P.z).CompareTo(r.Horizontal ? b.P.x : b.P.z));
            for (int i = 0; i + 1 < along.Count; i++)
            {
                var a = along[i]; var b = along[i + 1];
                float a0 = r.Horizontal ? a.P.x : a.P.z, b0 = r.Horizontal ? b.P.x : b.P.z;
                float aw = (r.Horizontal ? a.V : a.H).Width / 2, bw = (r.Horizontal ? b.V : b.H).Width / 2;
                foreach (int side in new[] { -1, 1 })
                {
                    if (r.Highway) break;
                    // Stop at the crossing road if it carries on to this side; otherwise wrap the corner.
                    float start = Continues(a, r, side) ? a0 + aw : a0 - aw - Sidewalk;
                    float end = Continues(b, r, side) ? b0 - bw : b0 + bw + Sidewalk;
                    float edge = r.At + side * r.Width / 2;
                    Rect walk = r.Horizontal ? new Rect(start, side > 0 ? edge : edge - Sidewalk, end - start, Sidewalk) : new Rect(side > 0 ? edge : edge - Sidewalk, start, Sidewalk, end - start);
                    if (end - start > 0.2f)
                    {
                        Look.Ground(root, walk, r.Horizontal ? 0.03f : 0.031f, Look.Concrete(0.4f), "Sidewalk");
                        Map.Add((walk, Shapes.Hex("#C9CED8"), 1));
                    }
                    // Curb along the road edge.
                    float cs = a0 + aw, ce = b0 - bw;
                    // Two streets that meet end to end at a corner give two nodes at one spot, with no curb between them.
                    if (ce - cs < 0.2f) continue;
                    var c = r.Horizontal ? V((cs + ce) / 2, 0.05f, edge) : V(edge, 0.05f, (cs + ce) / 2);
                    var size = r.Horizontal ? V(ce - cs, 0.1f, 0.14f) : V(0.14f, 0.1f, ce - cs);
                    Shapes.RoundedBox(root, c, size, Curb, "Curb", false, 0.03f);
                }
                // Lane markings: dashed center line.
                float from = a0 + aw + 2.5f, to = b0 - bw - 2.5f;
                if (r.Highway) continue;
                for (float s = from; s < to - 1.5f; s += 4.5f)
                {
                    var p = r.Horizontal ? V(s + 1.25f, 0.022f, r.At) : V(r.At, 0.024f, s + 1.25f);
                    Shapes.Box(root, p, r.Horizontal ? V(2.5f, 0.01f, 0.16f) : V(0.16f, 0.01f, 2.5f), Yellow, "Line");
                }
            }
        }

        /// Does the other road at this node carry on to the given side of road r?
        bool Continues(Node n, Road r, int side) => Nodes.Exists(o => (o.P - n.P).sqrMagnitude < 0.01f && (r.Horizontal ? o.H : o.V) == r && Reaches(o, r, side));

        static bool Reaches(Node n, Road r, int side)
        {
            if (r.Horizontal) return side > 0 ? n.P.z < n.V.To - 0.1f : n.P.z > n.V.From + 0.1f;
            return side > 0 ? n.P.x < n.H.To - 0.1f : n.P.x > n.H.From + 0.1f;
        }

        /// The earlier node at the same spot, where one street carries on as another across the same cross street.
        Node Twin(Node n) => Nodes.Find(o => o.Index < n.Index && (o.P - n.P).sqrMagnitude < 0.01f);

        void DrawCrossing(Node n)
        {
            if (!n.Signal) return;
            // Crosswalk stripes and stop lines on every approach, plus a signal head.
            foreach (var li in n.Links)
            {
                var other = Nodes[li];
                if ((other.P - n.P).sqrMagnitude < 0.01f || (other.H == n.H && Twin(n) is Node t && t.H == n.H) || (other.V == n.V && Twin(n) is Node u && u.V == n.V)) continue;   // the twin draws that side
                var toward = (other.P - n.P).normalized;            // the approach comes from 'other'
                var d = -toward;                                    // travel direction of cars arriving here
                bool horizontal = Mathf.Abs(d.x) > 0.5f;
                var road = horizontal ? n.H : n.V;
                var cross = horizontal ? n.V : n.H;
                float hw = cross.Width / 2;
                var right = new Vector3(d.z, 0, -d.x);
                // Zebra stripes across the approach road.
                var center = n.P - d * (hw + 1.6f);
                for (float s = -road.Width / 2 + 0.5f; s < road.Width / 2 - 0.3f; s += 0.9f)
                {
                    var p = center + right * s + Vector3.up * 0.026f;
                    var stripe = Shapes.Box(root, p, horizontal ? V(2.2f, 0.01f, 0.45f) : V(0.45f, 0.01f, 2.2f), White, "Crosswalk");
                }
                // Stop line on our lane.
                var stop = n.P - d * (hw + 3.2f) + right * (road.Width / 4) + Vector3.up * 0.026f;
                Shapes.Box(root, stop, horizontal ? V(0.35f, 0.01f, road.Width / 2 - 0.3f) : V(road.Width / 2 - 0.3f, 0.01f, 0.35f), White, "Stop line");
                // Signal on the far right corner, facing the arriving cars.
                var at = n.P + d * (hw + 0.9f) + right * (road.Width / 2 + 0.9f);
                SignalHead(n, at, d, horizontal);
            }
        }

        void SignalHead(Node n, Vector3 at, Vector3 d, bool horizontal)
        {
            var g = new GameObject("Signal").transform;
            g.SetParent(root, false);
            g.position = at;
            g.rotation = Quaternion.LookRotation(-d);
            Shapes.Cylinder(g, V(0, 2.0f, 0), V(0.16f, 2.0f, 0.16f), Pole, "Pole");
            Shapes.RoundedBox(g, V(0, 4.45f, 0), V(0.5f, 1.3f, 0.42f), Shapes.Mat(Shapes.Hex("#23262E"), 0.5f), "Head", false, 0.08f);
            Shapes.RoundedBox(g, V(0, 4.45f, -0.05f), V(0.62f, 1.42f, 0.06f), Shapes.Mat(Shapes.Hex("#2E323C"), 0.4f), "Back", false, 0.04f);
            Renderer Lamp(float y)
            {
                var b = Shapes.Ball(g, V(0, 4.45f + y, 0.2f), 0.28f, Shapes.Mat(Shapes.Hex("#30333B"), 0.8f), "Lamp");
                Shapes.Box(g, V(0, 4.45f + y + 0.17f, 0.26f), V(0.34f, 0.03f, 0.14f), Shapes.Mat(Shapes.Hex("#1A1C22"), 0.3f), "Visor");
                return b.GetComponent<Renderer>();
            }
            PocketPet.Pole.Of(g.gameObject, 5.1f, Vector3.zero).Kind = "signal";
            n.Heads.Add((horizontal, Lamp(0.4f), Lamp(0f), Lamp(-0.4f)));
            Solids.Add(new Rect(at.x - 0.2f, at.z - 0.2f, 0.4f, 0.4f));
        }

        // ---------- Signals ----------

        public const float Cycle = 30;

        /// 0 green, 1 yellow, 2 red for cars travelling along this axis.
        public int Light(Node n, bool horizontal)
        {
            if (!n.Signal) return 0;
            float t = (Time.time + n.Offset) % Cycle;
            int hState = t < 12 ? 0 : t < 15 ? 1 : 2;
            int vState = t < 16 ? 2 : t < 26 ? 0 : t < 29 ? 1 : 2;
            return horizontal ? hState : vState;
        }

        static Material redOn, yellowOn, greenOn, lampOff;

        void Update()
        {
            using var part = FrameParts.In("street lights");
            TickBoards();
            TickTunnel();
            TickPalm();
            if (redOn == null)
            {
                redOn = Shapes.Glow(Shapes.Hex("#FF3B30")); yellowOn = Shapes.Glow(Shapes.Hex("#FFC233")); greenOn = Shapes.Glow(Shapes.Hex("#34E27A"));
                lampOff = Shapes.Mat(Shapes.Hex("#30333B"), 0.8f);
            }
            foreach (var n in Nodes)
            {
                // Hundreds of lamps, and a corner changes color a few times a minute: only touch the ones that do.
                if (n.Heads.Count == 0) continue;
                int now = Light(n, true) + 3 * Light(n, false) + 9 * n.Heads.Count;
                if (now == n.Shown) continue;
                n.Shown = now;
                foreach (var (h, r, y, g) in n.Heads)
                {
                    int s = Light(n, h);
                    var rm = s == 2 ? redOn : lampOff; if (r.sharedMaterial != rm) r.sharedMaterial = rm;
                    var ym = s == 1 ? yellowOn : lampOff; if (y.sharedMaterial != ym) y.sharedMaterial = ym;
                    var gm = s == 0 ? greenOn : lampOff; if (g.sharedMaterial != gm) g.sharedMaterial = gm;
                }
            }
        }

        // ---------- Buildings ----------

        /// Places a building model so its front faces the given direction.
        GameObject Building(string[] names, Vector3 at, Vector3 front, Vector3 size, string label)
        {
            float yaw = Quaternion.LookRotation(front).eulerAngles.y + FrontYaw;
            var b = Catalog.Spawn(root, names, at, yaw, size, true, label);
            var bounds = Catalog.LocalBounds(root, b.transform);
            var r = new Rect(bounds.min.x + 0.3f, bounds.min.z + 0.3f, bounds.size.x - 0.6f, bounds.size.z - 0.6f);
            Solids.Add(r);
            Map.Add((r, MapBlock, 3));
            Roofs.Add((new Rect(bounds.min.x, bounds.min.z, bounds.size.x, bounds.size.z), bounds.max.y));
            return b;
        }

        /// The building packs model their fronts facing +Z.
        public static float FrontYaw = 0;

        void Houses()
        {
            MapleLane();        // TownHoods.cs, with the six across from home
            Map.Add((new Rect(-0.3f, -0.3f, 14.6f, 10.6f), Shapes.Hex("#3DDC97"), 3));
            Pins.Add((new Vector2(7, 5), Shapes.Hex("#3DDC97"), "Home"));
        }

        /// Low over the ends of the west runway: planes come in here, so nothing tall is planted.
        static bool UnderTheWayIn(Vector3 p) => Mathf.Abs(p.x - SideW) < 26 && (p.z > SideS - 210 && p.z < SideS || p.z > SideN && p.z < SideN + 210) || NearLongRunway(p.x, p.z, 4);

        void Tree(Vector3 at, float w, float h)
        {
            if (UnderTheWayIn(at)) return;
            string[] names = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "tree-large" };
            Catalog.Spawn(root, new[] { names[Mathf.Abs((int)(at.x * 7 + at.z * 3)) % 5], "tree-large" }, at, at.x * 37 + at.z * 11, V(w, h, w), true, "Tree");
            Solids.Add(new Rect(at.x - 0.3f, at.z - 0.3f, 0.6f, 0.6f));
        }

        void Shops()
        {
            string[] shops = { "building-a", "building-b", "building-c", "building-d", "building-e", "building-f", "building-g", "building-h", "building-i", "building-j", "building-k", "building-l", "building-m", "building-n" };
            int k = 0;
            MainStreet();
            int t = 0;
            // Downtown towers either side of Downtown Avenue. Brightside Co. is the one at x 2.
            foreach (bool north in new[] { true, false })
                foreach (var xs in new[] { new[] { -34f, -16f, 2f, 20f }, new[] { 58f, 76f, 94f } })
                {
                    var area = Rect.MinMaxRect(xs[0] - 8, north ? -105.5f : -133, xs[xs.Length - 1] + 8, north ? -91.5f : -119);
                    var kit = new Kit { Chart = true }; var fronts = OpenFronts(area);
                    foreach (var x in xs)
                    {
                        int seed = 40 + t * 3, look = TallLooks[t % TallLooks.Length]; var style = LookOf(look); t++;
                        var lot = new Rect(x - 8, area.yMin, 16, 14);
                        CityBuilding(kit, fronts, lot, look, Mathf.Clamp(style.Low + seed * 7 % 5, 6, 16), north ? 1 : 2, 0, seed, false, x == 2 && north ? "Brightside Co." : null);
                        ShadeFoot(kit, lot);
                    }
                    CloseFronts(fronts, kit, "Downtown towers");
                }
            Pins.Add((new Vector2(2, -98), Shapes.Hex("#7C5CFF"), "Brightside Co."));
            // Parking lot on Main Street.
            ParkingLot(new Rect(4.2f, -55.9f, 9.6f, 10f), true);
            // Side street shops on Oak Street and the east of Auto Row's south half.
            foreach (var z in new[] { -82f, -93f })
                Building(new[] { shops[k++ % shops.Length], "building-c" }, V(122f, 0, z), Vector3.left, V(10, 0, 10), "Shop");
        }

        void Awning(Vector3 at, float yaw, string color)
        {
            var a = Shapes.RoundedBox(root, at, V(6.6f, 0.14f, 1.3f), Shapes.Mat(Shapes.Hex(color), 0.35f), "Awning", false, 0.05f);
            a.transform.rotation = Quaternion.Euler(-12, yaw, 0);
            var trim = Shapes.Box(a.transform, V(0, -0.5f, 0.5f), V(1, 1.2f, 0.06f), White, "Trim");
        }

        /// A shop sign: a colored board with the name in white letters.
        public static void Sign(Vector3 at, float yaw, string text, string color, float width, float height, Transform parent = null)
        {
            var go = new GameObject("Sign " + text);
            go.transform.SetParent(parent != null ? parent : I.root, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0, yaw + 180, 0);   // the text faces local -Z, so this faces it along yaw
            Shapes.RoundedBox(go.transform, V(0, 0, 0.06f), V(width, height, 0.1f), Shapes.Mat(Shapes.Hex(color), 0.4f), "Board", false, 0.08f);
            var cgo = new GameObject("Text", typeof(RectTransform));
            cgo.transform.SetParent(go.transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(width * 100, height * 100);
            rt.localScale = Vector3.one * 0.01f;
            rt.localPosition = V(0, 0, I != null && I.parcel != null ? -0.07f : -0.015f);     // far enough off the board not to flicker into it; out west, ten kilometers from the middle of the world, that takes more
            // Every sign draws its letters at one of two sizes and scales them to its board: a size per board would fill the font's texture.
            int px = height < 1.1f ? Ui.SignSmall : Ui.SignBig;
            var label = Ui.Label("Name", rt, text, px, Color.white, true);
            label.font = Ui.SignFont;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Stretch(label.rectTransform, 0, 0, 0, 0);
            // Long text shrinks to fit the board, or breaks onto a second line where that leaves it bigger.
            float best = 0; string shown = text;
            void Try(string lines)
            {
                label.text = lines;
                float fit = Mathf.Min(height * 52 / px, Mathf.Min((width * 100 - 20) / Mathf.Max(1, label.preferredWidth), (height * 100 - 8) / Mathf.Max(1, label.preferredHeight)));
                if (fit > best * 1.02f) { best = fit; shown = lines; }
            }
            Try(text);
            if (text.IndexOf('\n') < 0)
                for (int i = text.IndexOf(' '); i > 0; i = text.IndexOf(' ', i + 1)) Try(text.Substring(0, i) + "\n" + text.Substring(i + 1));
            label.text = shown;
            best = Mathf.Max(best, 0.02f);
            rt.sizeDelta = new Vector2(width * 100, height * 100) / best;
            rt.localScale = Vector3.one * (0.01f * best);
        }

        void ParkingLot(Rect r, bool vertical)
        {
            Look.Ground(root, r, 0.02f, Look.Asphalt(), "Parking lot");
            Parking.Add(r);
            Map.Add((r, MapLot, 2));
            if (vertical)
                for (float x = r.xMin + 0.1f; x <= r.xMax; x += 3.1f)
                    Shapes.Box(root, V(x, 0.03f, r.center.y + r.height * 0.15f), V(0.12f, 0.01f, r.height * 0.55f), White, "Stall");
            else
                for (float z = r.yMin + 0.1f; z <= r.yMax; z += 3.1f)
                    Shapes.Box(root, V(r.center.x + r.width * 0.15f, 0.03f, z), V(r.width * 0.55f, 0.01f, 0.12f), White, "Stall");
        }

        // ---------- Park ----------

        void Park()
        {
            var park = new Rect(-114, -118, 62.4f, 112);
            Map.Add((park, MapPark, 1));
            Pins.Add((new Vector2(-80, -40), MapPark, "Maple Park"));
            // Pond with a stone rim.
            Disc(PondCenter, PondSize + Vector2.one * 1.4f, 0.006f, Look.Dirt(0.5f), "Pond rim");
            Disc(PondCenter, PondSize, 0.02f, Surf.Water("#35685F", 0.85f), "Pond");
            Map.Add((new Rect(PondCenter - PondSize, PondSize * 2), MapWater, 3));
            PondEdge();         // TownWild.cs
            // Paths: a loop around the pond and a path in from Park Road.
            Ring(PondCenter, PondSize + Vector2.one * 4.2f, 2.4f, 0.014f, Look.Concrete(0.5f), "Path");
            Look.Ground(root, new Rect(-58f, -65.2f, 8f, 2.4f), 0.014f, Look.Concrete(0.5f), "Path in");
            // Trees around the edges, avoiding the pond and paths.
            var rng = new System.Random(5);
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector2(park.xMin + 3 + (float)rng.NextDouble() * (park.width - 6), park.yMin + 3 + (float)rng.NextDouble() * (park.height - 6));
                var q = (p - PondCenter); q.x /= PondSize.x + 8; q.y /= PondSize.y + 8;
                if (q.magnitude < 1.05f) continue;
                if (p.x > -60 && p.y > -68 && p.y < -60) continue;
                if (park.xMax - p.x < 2.5f) continue;
                if (p.x > -66 && p.y > -44 && p.y < -24) continue;    // parking lot
                if (DownStation.Contains(p)) continue;
                float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                if (NearWay(p.x, p.y, 3)) continue;     // under I-10
                if (i % 4 == 0) Catalog.Spawn(root, new[] { "Pine_2", "Pine_1", "tree-large" }, V(p.x, 0, p.y), i * 47, V(2.6f * s, 6.5f * s, 2.6f * s), true, "Pine");
                else Tree(V(p.x, 0, p.y), 2.8f * s, 6f * s);
                if (i % 3 == 0) Catalog.Spawn(root, new[] { "Bush_Common", "Bush_Common_Flowers" }, V(p.x + 1.6f, 0, p.y + 0.8f), i * 31, V(1.2f, 0.9f, 1.2f), true, "Bush");
            }
            // Benches facing the water and flower beds.
            for (int i = 0; i < 6; i++)
            {
                float a = (i + 0.5f) / 6f * Mathf.PI * 2;
                var p = PondCenter + new Vector2(Mathf.Cos(a) * (PondSize.x + 7.3f), Mathf.Sin(a) * (PondSize.y + 7.3f));
                Bench(V(p.x, 0, p.y), Quaternion.LookRotation(V(PondCenter.x - p.x, 0, PondCenter.y - p.y)).eulerAngles.y);
                Catalog.Spawn(root, new[] { "Flower_3_Group", "Flower_4_Group" }, V(p.x * 1.0f + 1.5f, 0, p.y), i * 60, V(1.2f, 0.5f, 1.2f), true, "Flowers");
            }
            Sign(V(-52.4f, 1.4f, -60f), 90, "Maple Park", "#3E7B4F", 4.2f, 1.0f);
            ParkingLot(new Rect(-64f, -42f, 11.6f, 15.5f), false);
            DowntownStation();
            Solids.Add(new Rect(PondCenter.x - PondSize.x * 0.9f, PondCenter.y - PondSize.y * 0.9f, PondSize.x * 1.8f, PondSize.y * 1.8f));
        }

        void Bench(Vector3 at, float yaw)
        {
            var b = new GameObject("Bench").transform;
            b.SetParent(root, false);
            b.position = at; b.rotation = Quaternion.Euler(0, yaw, 0);
            var wood = Look.Wood("#9A6A44", 1);
            Shapes.RoundedBox(b, V(0, 0.45f, 0), V(1.8f, 0.08f, 0.5f), wood, "Seat", false, 0.03f);
            Shapes.RoundedBox(b, V(0, 0.8f, -0.25f), V(1.8f, 0.45f, 0.07f), wood, "Back", false, 0.03f);
            foreach (var x in new[] { -0.75f, 0.75f }) Shapes.Box(b, V(x, 0.22f, 0), V(0.08f, 0.45f, 0.45f), Pole, "Leg");
        }

        /// An elliptical band, for the path around the pond.
        void Ring(Vector2 c, Vector2 radius, float width, float y, Material m, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh();
            const int N = 72;
            var v = new Vector3[N * 2]; var uv = new Vector2[N * 2]; var tri = new int[N * 6];
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var outer = c + Vector2.Scale(dir, radius + Vector2.one * width / 2);
                var inner = c + Vector2.Scale(dir, radius - Vector2.one * width / 2);
                v[i * 2] = V(outer.x, y, outer.y); v[i * 2 + 1] = V(inner.x, y, inner.y);
                uv[i * 2] = outer / 2; uv[i * 2 + 1] = inner / 2;
                int j = (i + 1) % N;
                tri[i * 6] = i * 2; tri[i * 6 + 1] = j * 2 + 1; tri[i * 6 + 2] = i * 2 + 1;
                tri[i * 6 + 3] = i * 2; tri[i * 6 + 4] = j * 2; tri[i * 6 + 5] = j * 2 + 1;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            if (mesh.normals[0].y < 0) { System.Array.Reverse(tri); mesh.triangles = tri; mesh.RecalculateNormals(); }
            MeshPack.Early(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        void Disc(Vector2 c, Vector2 radius, float y, Material m, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh();
            const int N = 48;
            var v = new Vector3[N + 1]; var uv = new Vector2[N + 1]; var tri = new int[N * 3];
            v[0] = V(c.x, y, c.y); uv[0] = c / 2;
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N * Mathf.PI * 2;
                v[i + 1] = V(c.x + Mathf.Cos(a) * radius.x, y, c.y + Mathf.Sin(a) * radius.y);
                uv[i + 1] = new Vector2(v[i + 1].x, v[i + 1].z) / 2;
                tri[i * 3] = 0; tri[i * 3 + 1] = (i + 1) % N + 1; tri[i * 3 + 2] = i + 1;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); MeshPack.Early(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        // ---------- Gas station ----------

        /// The original Pump & Go. Its pad is laid out here; the station itself is built with the others (TownGas.cs).
        void GasStation()
        {
            GasZone = new Rect(49.5f, -55.5f, 19f, 9f);
            var pad = new Rect(47f, -55.9f, 24f, 21f);
            Map.Add((pad, MapLot, 2));
            Solids.Add(Rect.MinMaxRect(54, -43, 64, -35)); gasHold = Solids[Solids.Count - 1];    // keeps the shop's ground free until then
            gasPlans.Add((new Vector3(59, 0, -46.2f), 0, GasLayout.Main, GasCity, "Pump & Go"));
        }
        Rect gasHold;

        // ---------- Car dealer ----------

        void Dealer()
        {
            Lot = new Rect(117.8f, -60f, 30f, 38f);
            Look.Ground(root, Lot, 0.02f, Look.Asphalt(), "Row Motors lot");
            Parking.Add(Lot);
            Map.Add((Lot, MapLot, 2));
            Pins.Add((new Vector2(132, -41), Shapes.Hex("#4F9DFF"), "Row Motors"));
            var g = new GameObject("Row Motors").transform;
            g.SetParent(root, false);
            // Glass showroom.
            var glass = Shapes.Mat(Shapes.Hex("#BFDDF0"), 0.85f);
            Shapes.RoundedBox(g, V(141f, 0.15f, -41f), V(10f, 0.3f, 22f), Look.Concrete(1), "Base", false, 0.05f);
            Shapes.RoundedBox(g, V(141f, 2.6f, -41f), V(9.6f, 4.6f, 21.6f), glass, "Glass", false, 0.05f);
            Shapes.RoundedBox(g, V(141f, 5.1f, -41f), V(10.4f, 0.5f, 22.4f), Shapes.Mat(Shapes.Hex("#1B2133"), 0.5f), "Roof", false, 0.08f);
            for (float z = -51f; z <= -31f; z += 4f) Shapes.Box(g, V(136.15f, 2.6f, z), V(0.14f, 4.6f, 0.14f), Pole, "Mullion");
            Solids.Add(new Rect(136f, -52.2f, 10.2f, 22.4f));
            Map.Add((new Rect(136f, -52.2f, 10.2f, 22.4f), MapBlock, 3));
            Sign(V(135.8f, 6.2f, -41f), 270, "Row Motors", "#2D6CDF", 8f, 1.4f);
            // Display stalls with flags.
            for (int i = 0; i < 6; i++)
            {
                float z = -55.5f + i * 5.6f;
                var spot = new GameObject("Stall " + i).transform;
                spot.SetParent(g, false);
                spot.position = V(129f, 0, z);
                spot.rotation = Quaternion.Euler(0, 270, 0);
                Showroom.Add(spot);
                Shapes.Box(g, V(129f, 0.03f, z + 2.8f), V(6f, 0.01f, 0.12f), White, "Stall");
                var flagPole = Shapes.Cylinder(g, V(125f, 2.2f, z + 2.8f), V(0.08f, 2.2f, 0.08f), Pole, "Flag pole");
                var flag = Shapes.Box(g, V(125f, 4.0f, z + 3.3f), V(0.04f, 0.6f, 1.0f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#2D6CDF" : "#F2C14E"), 0.4f), "Flag");
            }
            // A second row out front for the sports cars, trucks and the side-by-side.
            for (int i = 0; i < 6; i++)
            {
                float z = -55.5f + i * 4.8f;   // tighter, so the last one clears the service garage's wall
                var spot = new GameObject("Stall " + (6 + i)).transform;
                spot.SetParent(g, false);
                spot.position = V(121.4f, 0, z);
                spot.rotation = Quaternion.Euler(0, 270, 0);
                Showroom.Add(spot);
                Shapes.Box(g, V(121.4f, 0.03f, z + 2.8f), V(5f, 0.01f, 0.12f), White, "Stall");
            }
            // Featured stall right in front of the showroom glass: a dark platform with blue glow edges and its own sign.
            {
                var spot = new GameObject("Stall 12").transform;
                spot.SetParent(g, false);
                spot.position = V(133.7f, 0.06f, -41f);
                spot.rotation = Quaternion.Euler(0, 180, 0);
                Showroom.Add(spot);
                Shapes.RoundedBox(g, V(133.7f, 0.03f, -41f), V(2.9f, 0.06f, 6.4f), Shapes.Mat(Shapes.Hex("#15171C"), 0.7f), "Feature deck", false, 0.03f);
                Shapes.Box(g, V(132.25f, 0.065f, -41f), V(0.05f, 0.012f, 6.4f), Shapes.Glow(Shapes.Hex("#2F7BFF")), "Feature edge");
                Shapes.Box(g, V(135.15f, 0.065f, -41f), V(0.05f, 0.012f, 6.4f), Shapes.Glow(Shapes.Hex("#2F7BFF")), "Feature edge");
                Sign(V(135.7f, 3.6f, -41f), 270, "FEATURED", "#2F7BFF", 3.2f, 0.7f);
            }
            // Premium row along the glass: the real cars (Mustang, STI, 370Z, 720S), each on a dark deck with an orange edge.
            float[] premium = { -53f, -47.8f, -34.2f, -29f };
            for (int i = 0; i < premium.Length; i++)
            {
                float z = premium[i];
                var spot = new GameObject("Stall " + (13 + i)).transform;
                spot.SetParent(g, false);
                spot.position = V(133.7f, 0.06f, z);
                spot.rotation = Quaternion.Euler(0, 180, 0);
                Showroom.Add(spot);
                Shapes.RoundedBox(g, V(133.7f, 0.03f, z), V(2.6f, 0.06f, 5.0f), Shapes.Mat(Shapes.Hex("#15171C"), 0.7f), "Premium deck", false, 0.03f);
                Shapes.Box(g, V(132.4f, 0.065f, z), V(0.05f, 0.012f, 5.0f), Shapes.Glow(Shapes.Hex("#FF7A1A")), "Premium edge");
            }
        }

        // ---------- Street lamps ----------

        void Lamps()
        {
            int k = 0;
            foreach (var r in Roads)
            {
                if (r.Highway || r.Mountain) continue;
                float len = r.To - r.From;
                float step = r.City || r.From < -120 || r.To > 300 || r.At > 30 || r.At < -215 ? 30 : 18;
                for (float s = r.From + 9; s < r.To - 6; s += step)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        if ((k++ + (side > 0 ? 1 : 0)) % 2 == 0) continue;   // stagger the sides
                        float off = r.Width / 2 + Sidewalk - 0.35f;
                        var at = r.Horizontal ? V(s, 0, r.At + side * off) : V(r.At + side * off, 0, s);
                        // Skip spots next to crossings and the home's driveway.
                        if (Nodes.Exists(n => (n.P - at).magnitude < 7)) continue;
                        if (ParkingGarage.InKeep(at, 0.6f)) continue;        // a garage driveway
                        if (RawDeck(at.x, at.z, 4) > 0) continue;            // under an overpass
                        if (r.Name == "Maple Lane" && at.x > 13 && at.x < 20) continue;
                        if (r.Name == "Cargo Road" && at.z > CargoZ && at.z < RailZ + 6) continue;      // the railroad runs along that side
                        var toRoad = r.Horizontal ? V(0, 0, -side) : V(-side, 0, 0);
                        StreetLamp(at, toRoad, step <= 18);
                    }
                }
            }
        }

        int lampsMade;
        static Material poolGlow; static Mesh poolMesh;

        /// The warm patch a lamp throws on the ground. Drawn, because a phone can't afford a real
        /// light in every lamp.
        GameObject LightPool(Vector3 at, Vector3 facing, float deep, float wide)
        {
            if (poolGlow == null)
            {
                var template = Resources.Load<Material>("PocketPet/Pool");
                if (template == null) return null;
                poolGlow = new Material(template) { name = "Lamp light on the ground" };
                Shapes.SetColor(poolGlow, new Color(1f, 0.82f, 0.56f, 1)); poolGlow.SetFloat("_Strength", 6);
                poolMesh = new Mesh { name = "Lamp pool" };
                poolMesh.vertices = new[] { V(-0.5f, 0, -0.5f), V(-0.5f, 0, 0.5f), V(0.5f, 0, 0.5f), V(0.5f, 0, -0.5f) };
                poolMesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                poolMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                poolMesh.RecalculateNormals(); poolMesh.RecalculateBounds();
            }
            var go = new GameObject("Lamp pool") { layer = 22 };      // left out past 210 m
            go.transform.SetParent(root, false);
            go.transform.position = at; go.transform.rotation = Quaternion.LookRotation(facing);
            go.transform.localScale = V(wide, 1, deep);
            go.AddComponent<MeshFilter>().sharedMesh = poolMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = poolGlow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            LampGlows.Add(r);
            return go;
        }

        void StreetLamp(Vector3 at, Vector3 toRoad, bool mayLight = true)
        {
            var g = new GameObject("Street lamp").transform;
            g.SetParent(root, false);
            g.position = at;
            g.rotation = Quaternion.LookRotation(toRoad);
            Shapes.Cylinder(g, V(0, 2.8f, 0), V(0.14f, 2.8f, 0.14f), Pole, "Pole");
            Shapes.Cylinder(g, V(0, 0.2f, 0), V(0.26f, 0.2f, 0.26f), Pole, "Foot");
            Shapes.RoundedBox(g, V(0, 5.55f, 0.75f), V(0.1f, 0.1f, 1.6f), Pole, "Arm", false, 0.04f);
            Shapes.RoundedBox(g, V(0, 5.5f, 1.55f), V(0.42f, 0.16f, 0.7f), Pole, "Head", false, 0.06f);
            var glow = Shapes.Box(g, V(0, 5.41f, 1.55f), V(0.34f, 0.02f, 0.6f), Shapes.Glow(Shapes.Hex("#FFE2A8")), "Glow");
            LampGlows.Add(glow.GetComponent<Renderer>());
            var pole = PocketPet.Pole.Of(g.gameObject, 5.6f, Vector3.forward).Bulb(glow.transform);
            var pool = LightPool(at + toRoad * 1.9f + V(0, 0.135f, 0), toRoad, 9.5f, 13);
            if (pool != null) pole.Glare(pool.transform);
            Solids.Add(new Rect(at.x - 0.2f, at.z - 0.2f, 0.4f, 0.4f));
            // A light only every few lamps, to stay quick on phones.
            if (mayLight && ++lampsMade % 4 == 0)
            {
                var l = new GameObject("Lamp light").AddComponent<Light>();
                l.transform.SetParent(g, false);
                l.transform.localPosition = V(0, 5.2f, 1.55f);
                l.type = LightType.Point; l.range = 11; l.intensity = 1.1f; l.color = Shapes.Hex("#FFD9A0"); l.shadows = LightShadows.None;
                StreetLights.Add(l); pole.Bulb(l.transform);
            }
        }

        // ---------- Questions ----------

        public bool OnRoad(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            if (!World.Contains(q)) { var l = Abroad.At(q); return l != null && l.OnRoad(q); }
            foreach (var r in Roads) if (r.Area.Contains(q)) return true;
            return WaysAt(p.x, p.z, 0, hitsA).Count > 0;
        }

        public bool Parked(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            if (new Rect(14.6f, -7.2f, 4f, 7.4f).Contains(q)) return true;    // home driveway
            if (AtPump(q)) return true;
            foreach (var r in Parking) if (r.Contains(q)) return true;
            var land = Abroad.At(q);
            if (land != null) foreach (var r in land.Parking) if (r.Contains(q)) return true;
            return false;
        }

        public bool Walkable(Vector3 p) => Walkable(p, Solids);

        /// The same with only the walls round one place, for asking about a lot of spots there.
        public bool Walkable(Vector3 p, List<Rect> solids)
        {
            var q = new Vector2(p.x, p.z);
            if (!World.Contains(q)) return Abroad.Walkable(q) && !Basement.StopsWalk(p.x, p.z);
            if (Lab.At == Lab.Level.Below && Manor.In(p)) return Lab.Open(p);
            if (Manor.In(p)) return !Manor.Blocked(q);
            if (WestDive.InTube(p.x, p.z, out float off) && WestDive.Floor(p.x, p.z, p.y, out _)) return Mathf.Abs(off) < TubeHalf - 0.6f;
            if (ParkingGarage.At(p) != null || AirHouse.At(p) != null) return false;      // only you go in there (see StepOk)
            foreach (var r in solids) if (r.Contains(q)) return false;
            return !CargoTunnel.StopsWalk(p.x, p.z) && !Basement.StopsWalk(p.x, p.z) && !WayStopsWalk(p);
        }

        /// Can you walk from one spot to the next? Like Walkable, but parking garages have their own
        /// walls on every level.
        public bool StepOk(Vector3 from, Vector3 to)
        {
            if (RailStep != null) return RailStep(from, to); if (OnRailBody(to.x, to.z) && !OnRailBody(from.x, from.z)) return false;
            if (Lab.Stops(from, to, out bool lab)) return false; if (lab) return true;
            if (Trailer.All.Count > 0 && Trailer.Stops(from, to)) return false;
            // Up on a roof or a fire escape, only its own edges count.
            if (Rooftops.On != null) return Rooftops.On.Open(to);
            // Up a gangway and about a ship.
            var aboard = Vessel.Walk(from, to); if (aboard != Vessel.Step.Ashore) return aboard == Vessel.Step.Fine;
            // Down a ramp and in the garage under a building, on foot.
            if (Basement.Over(from.x, from.z) != null || Basement.Over(to.x, to.z) != null)
            {
                from.y = Basement.Feet; if (Basement.Stops(from, to, false)) return false;
                if (Basement.In(from) || Basement.GroundY(to.x, to.z, from.y, out _)) return true;
            }
            var air = AirHouse.At(to); if (air != null || AirHouse.At(from) != null) return !(air ?? AirHouse.At(from)).Stops(from, to, ParkingGarage.FootY) && (air != null || Walkable(to));
            bool inside = ParkingGarage.At(to) != null;
            if (!inside && ParkingGarage.At(from) == null) return Walkable(to) && (to.z > -5000 || Abroad.StepsTo(from, to, Abroad.Feet));
            from.y = to.y = ParkingGarage.FootY;
            return !ParkingGarage.Wall(from, to, false) && (inside || Walkable(to));
        }

        public string District(Vector3 p)
        {
            if (Vessel.Here != null && !World.Contains(new Vector2(p.x, p.z))) return Vessel.Here.Name;
            if (!World.Contains(new Vector2(p.x, p.z))) return Abroad.District(p) ?? "Far away";
            if (Vessel.Here != null) return Vessel.Here.Name;
            var deep = Basement.Here; if (deep != null) return deep.Name; if (Lab.Down) return "The suit lab";
            var garage = ParkingGarage.At(p);
            if (garage != null) { int level = garage.LevelAt(p.y < 0.05f ? ParkingGarage.FootY : p.y); return "Garage  ·  " + (level == 0 ? "Street" : garage.LevelName(level)); }
            if (AirportArea.Contains(new Vector2(p.x, p.z))) return "Maple International";
            if (StripArea.Contains(new Vector2(p.x, p.z))) return "Redline Dragway";
            if (LegendsArea.Contains(new Vector2(p.x, p.z))) return "Legends";
            if (WorldArea.Contains(new Vector2(p.x, p.z))) return "Auto World";
            if (IronArea.Contains(new Vector2(p.x, p.z))) return "Iron Horse Cycles";
            if (DriftArea.Contains(new Vector2(p.x, p.z))) return "Sidewinder Drift Park";
            if (Circuit.Area.Contains(new Vector2(p.x, p.z))) return "Silver Bay Circuit";
            if (p.x < Mtn.East - 6) return Mtn.Place(p);
            if (p.z < LoopS - 14 && (p.x < RiverW || p.z < CoastZ + 14)) return PalmDistrict(p);
            if (p.x > LoopE + 12) return BayDistrict(p);
            if (OnHighway(p) && p.z > LoopN + 20)
            {
                // The road you're actually on (the stack's freeways stack up: take the deck at your height).
                var q2 = new Vector2(p.x, p.z); Road best = null; float bd = 99;
                foreach (var r in Roads)
                {
                    if (!r.Highway || !r.Area.Contains(q2)) continue;
                    float d = Mathf.Abs(DeckOn(r, r.Horizontal ? p.x : p.z) - p.y);
                    if (d < bd) { bd = d; best = r; }
                }
                return best != null ? best.Name : "I-5";
            }
            if (Mathf.Abs(p.x - StackCenter.x) < 260 && p.z > LoopN + 10 && p.z < RidgeZ + 10 && p.x < RingW - RingWidth) return "The Stack";
            if (SkyArea.Contains(new Vector2(p.x, p.z))) return "Skyline Downtown";
            if (p.z > LoopN + 10) return "Northside";
            if (CityArea.Contains(new Vector2(p.x, p.z))) return "Maple City";
            if (p.x < Dunes.Area.xMax + 40 && p.x < LoopW - 10) return p.x < Dunes.Area.xMax ? "Sandline Dunes" : "Dune Road";
            if (Mathf.Abs(p.z - LoopN) < 10 || Mathf.Abs(p.z - LoopS) < 10 || Mathf.Abs(p.x - LoopW) < 10 || Mathf.Abs(p.x - LoopE) < 10) return "Loop 1";
            if (Mathf.Abs(p.x - HighwayX) < 9) return "Route 9";
            if (p.x > HighwayX + 7 && p.z < -100) return "The Flats";
            if (p.x < -50) return "Maple Park";
            if (p.x > 108) return "Auto Row";
            if (AtPump(new Vector2(p.x, p.z))) return "Pump & Go";
            if (p.z > -32) return "Maple Lane";
            if (p.z > -88) return "Main Street";
            return "Downtown";
        }

        public Node NearestNode(Vector3 p)
        {
            Node best = null; float bd = float.MaxValue;
            foreach (var n in Nodes) { float d = (n.P - p).sqrMagnitude; if (d < bd) { bd = d; best = n; } }
            return best;
        }
    }
}
