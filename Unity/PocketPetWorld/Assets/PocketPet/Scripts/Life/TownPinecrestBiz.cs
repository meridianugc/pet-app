using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pinecrest part 3, the world side: the doors for the six mountain businesses (the ski
    /// resort office, the Timber Lodge, Outfitters and Black Bear Brewing on Main Street), the
    /// Ridgeline Lumber yard on the Old Logging Road, Glamp Hollow's domes and tents, the ice
    /// rink, the hot springs, the ranger station, Cabin Ridge's homes for sale, the Winter
    /// Festival sculptures, and the quiet places for the after-dark life: the Mesa Airstrip,
    /// a grow cabin in the woods and a lab in the old Silver Queen mine.
    public partial class Town
    {
        public static readonly Rect LumberYard = Rect.MinMaxRect(-1336, -94, -1262, -26);
        public static readonly Rect GlampArea = Rect.MinMaxRect(-1240, 28, -1158, 100);
        public static readonly Vector3 RinkC = new Vector3(-1185, 0, -12);
        public const float RinkHX = 16, RinkHZ = 8;
        public static readonly Vector3[] SpringPools = { new Vector3(-1228, 0, -16), new Vector3(-1219, 0, -8) };
        public static readonly Vector3 GrowCabinAt = new Vector3(-1440, 0, -186);
        public static readonly Vector3 MineAt = new Vector3(-1497, 0, -122);
        public static readonly Vector3 RangerAt = new Vector3(-1292, 0, -176);
        public static readonly Vector3 LumberjackAt = new Vector3(-1300, 0, -40);
        public static Vector3 RangerDoor, PatrolDoor, GrowDoor, MineDoor, MesaHangar, MesaCrateAt, RinkBench, SpringsBench, LodgeFire;
        public static float PatrolYaw;
        /// Cabin Ridge: the cabins sold in Realty (four A-frames and two log homes on North Road).
        public static readonly List<Vector3> CabinStands = new List<Vector3>();
        public static readonly List<float> CabinFaces = new List<float>();
        readonly List<Vector3> pineAFrames = new List<Vector3>(), pineNorthHomes = new List<Vector3>();
        public GameObject PineFestival;
        readonly List<Transform> pineSteam = new List<Transform>();

        /// Trees stay off the part 3 places.
        static bool BizClear(float x, float z)
        {
            var q = new Vector2(x, z);
            var mesa = Mtn.Mesa; mesa.xMin -= 6; mesa.yMin -= 6; mesa.xMax += 6; mesa.yMax += 6;
            if (mesa.Contains(q)) return true;
            if ((q - new Vector2(GrowCabinAt.x, GrowCabinAt.z)).sqrMagnitude < 12 * 12) return true;
            if ((q - new Vector2(MineAt.x - 4, MineAt.z)).sqrMagnitude < 13 * 13) return true;
            return false;
        }

        /// A plain plank door on a log wall, with a lantern beside it.
        void PineDoorSlab(Vector3 at, float yaw, string color)
        {
            var g = new GameObject("Door").transform; g.SetParent(pineRoot, false);
            g.position = at; g.rotation = Quaternion.Euler(0, yaw, 0);
            Shapes.Box(g, V(0, 1.15f, 0.04f), V(1.3f, 2.3f, 0.12f), Shapes.Mat(Shapes.Hex(color), 0.3f), "Door").transform.localPosition = V(0, 1.15f, 0.04f);
            Shapes.Ball(g, V(0.95f, 2.1f, 0.22f), 0.22f, Shapes.Glow(Shapes.Hex("#FFD9A0")), "Lantern").transform.localPosition = V(0.95f, 2.1f, 0.22f);
        }

        void PinecrestBiz()
        {
            var g = new GameObject("Pinecrest part 3").transform; g.SetParent(pineRoot, false);
            // The ski resort's office: a second door on the lodge front, north of the ticket windows.
            {
                var door = V(-1451.9f, 0, 335);
                PineDoorSlab(door, 90, "#2D6CDF");
                Sign(V(-1451.6f, 3.0f, 335), 90, "RESORT OFFICE", "#2D6CDF", 3.4f, 0.55f, g);
                SetSite("skiresort", door, 270);
                LodgeFire = V(-1474, 0, 340.4f);
            }
            // The Timber Lodge's front door on Lakeshore Drive.
            SetSite("timber", V(PineLodgeDoor.x, 0, PineLodgeDoor.z - 3.3f), 180);

            LumberYardBuild(g);
            GlampHollowBuild(g);
            RinkAndSprings(g);
            RangerStation(g);
            CabinRidge(g);
            Festival(g);
            MesaAirstrip(g);
            GrowCabin(g);
            OldMine(g);
            Pins.Add((new Vector2(LumberYard.center.x, LumberYard.center.y), Shapes.Hex("#B5653A"), "Ridgeline Lumber"));
            Pins.Add((new Vector2(GlampArea.center.x, GlampArea.center.y), Shapes.Hex("#3E7A5A"), "Glamp Hollow"));
            Pins.Add((new Vector2(RinkC.x, RinkC.z), Shapes.Hex("#6FB7E0"), "Ice rink and hot springs"));
            Pins.Add((new Vector2(RangerAt.x, RangerAt.z), Shapes.Hex("#3E6B4F"), "Ranger station"));
            Pins.Add((new Vector2(-1270, PineNorthZ + 12), Shapes.Hex("#8C5E3C"), "Cabin Ridge"));
        }

        // ---------- Ridgeline Lumber ----------

        void LumberYardBuild(Transform root0)
        {
            var g = new GameObject("Ridgeline Lumber Co.").transform; g.SetParent(root0, false);
            var y = LumberYard;
            Look.Ground(g, y, 0.03f, Shapes.Mat(Shapes.Hex("#8A7A66"), 0.05f), "Mill yard");
            // The office faces the logging road.
            LogBuilding(V(-1266, 0, -46), 90, 10, 8, 4.2f, "#8C5E3C", "#8B2E2A", 0, "RIDGELINE LUMBER CO.", "#B5653A");
            SetSite("ridgeline", V(-1265.9f, 0, -46), 270);
            // The sawmill: an open-sided shed with the head saw and a conveyor.
            var shed = V(-1300, 0, -72);
            var steel = Shapes.Mat(Shapes.Hex("#6E747B"), 0.5f);
            var roof = Shapes.Mat(Shapes.Hex("#8B2E2A"), 0.35f);
            foreach (var dx in new[] { -14f, -4.7f, 4.7f, 14f })
                foreach (var dz in new[] { -6f, 6f })
                    Shapes.Box(g, shed + V(dx, 3, dz), V(0.4f, 6, 0.4f), steel, "Shed post");
            for (int s = -1; s <= 1; s += 2)
            {
                var r = Shapes.Box(g, shed + V(0, 6.6f, s * 3.3f), V(30, 0.25f, 7.2f), roof, "Shed roof");
                r.transform.localRotation = Quaternion.Euler(s * -12, 0, 0);
                var sn = Shapes.Box(g, shed + V(0, 6.85f, s * 3.3f), V(29.6f, 0.12f, 6.8f), PineSnow, "Snow");
                sn.transform.localRotation = Quaternion.Euler(s * -12, 0, 0);
            }
            Shapes.Box(g, shed + V(0, 0.6f, 0), V(24, 1.2f, 1.6f), steel, "Conveyor");
            for (float x = -11; x <= 11; x += 2.2f) Shapes.Cylinder(g, shed + V(x, 1.25f, 0), V(0.5f, 0.75f, 0.5f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.5f), "Roller").transform.localRotation = Quaternion.Euler(90, 0, 0);
            var blade = Shapes.Cylinder(g, shed + V(2, 1.8f, 0), V(2.6f, 0.04f, 2.6f), Shapes.Mat(Shapes.Hex("#C9CDD2"), 0.85f), "Head saw");
            blade.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.Box(g, shed + V(2, 2.9f, 0), V(1.4f, 1.2f, 2.2f), Shapes.Mat(Shapes.Hex("#F2B705"), 0.4f), "Saw guard");
            var log = Look.Wood("#7A5236", 0.5f);
            var cut = Shapes.Mat(Shapes.Hex("#D9B48A"), 0.1f);
            var onSaw = Shapes.Cylinder(g, shed + V(-6, 1.85f, 0), V(1.1f, 5, 1.1f), log, "Log on the saw");
            onSaw.transform.localRotation = Quaternion.Euler(0, 0, 90);
            // Log decks: big stacks waiting for the saw.
            for (int pile = 0; pile < 2; pile++)
            {
                var at = V(-1322 + pile * 16, 0, -86);
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 5 - row; i++)
                    {
                        var c = Shapes.Cylinder(g, at + V(0, 0.55f + row * 0.95f, (i - (4 - row) / 2f) * 1.05f), V(1.05f, 5.5f, 1.05f), log, "Log");
                        c.transform.localRotation = Quaternion.Euler(0, 0, 90);
                        Shapes.Cylinder(g, at + V(5.52f, 0.55f + row * 0.95f, (i - (4 - row) / 2f) * 1.05f), V(0.9f, 0.02f, 0.9f), cut, "Log end").transform.localRotation = Quaternion.Euler(0, 0, 90);
                    }
                Shapes.Box(g, at + V(0, 2.95f, 0), V(11, 0.12f, 4.4f), PineSnow, "Snow on the logs");
                Solids.Add(Rect.MinMaxRect(at.x - 5.8f, at.z - 2.8f, at.x + 5.8f, at.z + 2.8f));
            }
            // Fresh lumber stacks under tarps.
            var board = Look.Wood("#D9B48A", 1.2f);
            for (int i = 0; i < 4; i++)
            {
                var at = V(-1324 + i * 9, 0, -52);
                for (int k = 0; k < 6; k++) Shapes.Box(g, at + V(0, 0.2f + k * 0.32f, 0), V(6, 0.26f, 2.2f), board, "Lumber");
                Shapes.Box(g, at + V(0, 2.1f, 0), V(6.2f, 0.06f, 2.4f), PineSnow, "Snow");
                Solids.Add(Rect.MinMaxRect(at.x - 3.2f, at.z - 1.3f, at.x + 3.2f, at.z + 1.3f));
            }
            Solids.Add(Rect.MinMaxRect(shed.x - 12, shed.z - 1.2f, shed.x + 12, shed.z + 1.2f));
            // The lumberjack games pitch: chopping stumps and an axe target.
            var lj = LumberjackAt;
            for (int i = 0; i < 3; i++)
            {
                Shapes.Cylinder(g, lj + V(-3 + i * 3, 0.45f, 0), V(1.0f, 0.45f, 1.0f), log, "Chopping stump");
                Shapes.Cylinder(g, lj + V(-3 + i * 3, 0.91f, 0), V(0.98f, 0.02f, 0.98f), cut, "Stump top");
            }
            var target = Shapes.Cylinder(g, lj + V(0, 1.6f, -7), V(2.2f, 0.12f, 2.2f), cut, "Axe target");
            target.transform.localRotation = Quaternion.Euler(90, 0, 0);
            foreach (var (rr, col) in new[] { (1.6f, "#C8372D"), (1.0f, "#F4F1EA"), (0.45f, "#C8372D") })
            {
                var ring = Shapes.Cylinder(g, lj + V(0, 1.6f, -6.86f), V(rr, 0.02f, rr), Shapes.Mat(Shapes.Hex(col), 0.2f), "Target ring");
                ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            Shapes.Box(g, lj + V(0, 0.8f, -7.2f), V(0.25f, 1.6f, 0.25f), log, "Target post");
            Sign(lj + V(0, 3.4f, -7.3f), 0, "LUMBERJACK GAMES  ·  SATURDAYS", "#B5653A", 6.5f, 0.7f, g);
        }

        // ---------- Glamp Hollow ----------

        void GlampHollowBuild(Transform root0)
        {
            var g = new GameObject("Glamp Hollow").transform; g.SetParent(root0, false);
            var a = GlampArea;
            LogBuilding(V(-1238, 0, 64), 270, 9, 7, 4, "#6B4A33", "#2F4F3E", 0, "GLAMP HOLLOW", "#3E7A5A");
            SetSite("glamp", V(-1238.1f, 0, 64), 90);
            var dome = Shapes.Mat(Shapes.Hex("#EEF1F3"), 0.75f);
            var rib = Shapes.Mat(Shapes.Hex("#8E969E"), 0.6f);
            var warm = Shapes.Glow(Shapes.Hex("#FFD9A0"));
            var deck = Look.Wood("#8C6A48", 0.6f);
            foreach (var c in new[] { V(-1218, 0, 44), V(-1196, 0, 50), V(-1174, 0, 42), V(-1208, 0, 80), V(-1182, 0, 86) })
            {
                Shapes.Cylinder(g, c + V(0, 0.15f, 0), V(8.2f, 0.15f, 8.2f), deck, "Dome deck");
                Shapes.Ball(g, c + V(0, 0.3f, 0), 7, dome, "Dome");
                for (int i = 0; i < 3; i++)
                {
                    var r = Shapes.Cylinder(g, c + V(0, 0.3f, 0), V(7.08f, 0.03f, 7.08f), rib, "Dome rib");
                    r.transform.localRotation = Quaternion.Euler(90, i * 60, 0);
                }
                var door = Shapes.Cylinder(g, c + V(0, 1.2f, -3.35f), V(1.4f, 0.03f, 1.9f), warm, "Dome door");
                door.transform.localRotation = Quaternion.Euler(90, 0, 0);
                LampGlows.Add(door.GetComponent<Renderer>());
                Shapes.Cylinder(g, c + V(1.6f, 0.9f, 2.6f), V(0.3f, 0.9f, 0.3f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.4f), "Stove pipe");
                // A fire ring out front.
                for (int i = 0; i < 8; i++)
                {
                    float an = i * Mathf.PI / 4;
                    Shapes.Ball(g, c + V(Mathf.Cos(an) * 0.9f, 0.15f, -6.2f + Mathf.Sin(an) * 0.9f), 0.45f, PineStone, "Fire ring stone");
                }
                Solids.Add(Rect.MinMaxRect(c.x - 3.4f, c.z - 3.4f, c.x + 3.4f, c.z + 3.4f));
            }
            var canvas = Shapes.Mat(Shapes.Hex("#D8CBB0"), 0.1f);
            foreach (var c in new[] { V(-1222, 0, 94), V(-1160, 0, 66), V(-1165, 0, 92) })
            {
                Shapes.Box(g, c + V(0, 0.2f, 0), V(5.4f, 0.4f, 6.6f), deck, "Tent platform");
                Shapes.Box(g, c + V(0, 1.4f, 0), V(4.4f, 2.0f, 5.8f), canvas, "Tent walls");
                foreach (int s in new[] { -1, 1 })
                {
                    var r = Shapes.Box(g, c + V(s * 1.25f, 3.0f, 0), V(2.9f, 0.1f, 6.2f), canvas, "Tent roof");
                    r.transform.localRotation = Quaternion.Euler(0, 0, -s * 32);
                }
                var glow = Shapes.Box(g, c + V(0, 1.4f, -2.93f), V(1.6f, 1.8f, 0.04f), warm, "Tent flap");
                LampGlows.Add(glow.GetComponent<Renderer>());
                Solids.Add(Rect.MinMaxRect(c.x - 2.7f, c.z - 3.3f, c.x + 2.7f, c.z + 3.3f));
            }
            // String lights along the path between the domes.
            for (float x = a.xMin + 14; x < a.xMax - 6; x += 7)
                Shapes.Cylinder(g, V(x, 1.5f, 64), V(0.12f, 1.5f, 0.12f), PineTrim, "Light post");
            for (float x = a.xMin + 14; x < a.xMax - 10; x += 1.4f)
            {
                var b = Shapes.Ball(g, V(x, 2.8f - 0.25f * Mathf.Sin((x - a.xMin) / 7 * Mathf.PI), 64), 0.18f, Shapes.Glow(Shapes.Hex("#FFE2A8")), "Bulb");
                LampGlows.Add(b.GetComponent<Renderer>());
            }
        }

        // ---------- The rink and the hot springs ----------

        void RinkAndSprings(Transform root0)
        {
            var g = new GameObject("Ice rink").transform; g.SetParent(root0, false);
            var c = RinkC;
            Shapes.Box(g, c + V(0, 0.06f, 0), V(RinkHX * 2, 0.12f, RinkHZ * 2), Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.92f), "Ice");
            var boards = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.4f);
            var cap = Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.4f);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Box(g, c + V(0, 0.5f, s * RinkHZ), V(RinkHX * 2, 1.0f, 0.2f), boards, "Boards");
                Shapes.Box(g, c + V(0, 1.02f, s * RinkHZ), V(RinkHX * 2, 0.08f, 0.28f), cap, "Board cap");
                // The end boards leave a gate on the north side.
                Shapes.Box(g, c + V(s * RinkHX, 0.5f, -2), V(0.2f, 1.0f, RinkHZ * 2 - 4), boards, "End boards");
                Shapes.Box(g, c + V(s * RinkHX, 1.02f, -2), V(0.28f, 0.08f, RinkHZ * 2 - 4), cap, "Board cap");
            }
            for (float x = -RinkHX + 3; x < RinkHX; x += 8)
            {
                Shapes.Cylinder(g, c + V(x, 2.5f, RinkHZ + 1.5f), V(0.16f, 2.5f, 0.16f), PineTrim, "Lamp post");
                var lamp = Shapes.Ball(g, c + V(x, 5.1f, RinkHZ + 1.5f), 0.5f, Shapes.Glow(Shapes.Hex("#FFE2A8")), "Rink lamp");
                LampGlows.Add(lamp.GetComponent<Renderer>());
            }
            RinkBench = c + V(-6, 0, RinkHZ + 2.4f);
            BenchAt(g, RinkBench, 180);
            Sign(c + V(0, 2.4f, RinkHZ + 0.2f), 0, "PINECREST ICE RINK", "#2D6CDF", 6, 0.8f, g);
            Solids.Add(Rect.MinMaxRect(c.x - RinkHX - 0.2f, c.z - RinkHZ - 0.2f, c.x + RinkHX + 0.2f, c.z - RinkHZ + 0.2f));

            // The hot springs: two steaming pools in a ring of rocks.
            var hs = new GameObject("Hot springs").transform; hs.SetParent(root0, false);
            var rock = Shapes.Mat(Shapes.Hex("#6E6A66"), 0.15f);
            var water = Shapes.Mat(Shapes.Hex("#5FB8C0"), 0.95f);
            for (int p = 0; p < SpringPools.Length; p++)
            {
                var at = SpringPools[p];
                float r = p == 0 ? 4.2f : 3.2f;
                Shapes.Cylinder(hs, at + V(0, 0.12f, 0), V(r * 2, 0.06f, r * 2), water, "Spring water");
                int n = Mathf.RoundToInt(r * 4.2f);
                for (int i = 0; i < n; i++)
                {
                    float an = i * Mathf.PI * 2 / n;
                    var b = Shapes.Ball(hs, at + V(Mathf.Cos(an) * r, 0.25f, Mathf.Sin(an) * r), 1.0f + (i * 37 % 5) * 0.12f, rock, "Spring rock");
                    b.transform.localScale = V(1.3f, 0.75f, 1.1f) * (0.9f + (i * 13 % 4) * 0.08f);
                }
                var steam = new GameObject("Steam").transform; steam.SetParent(hs, false); steam.position = at + V(0, 0.3f, 0);
                pineSteam.Add(steam);
            }
            SpringsBench = SpringPools[0] + V(0, 0, 5.6f);
            BenchAt(hs, SpringsBench, 180);
            Sign(SpringPools[0] + V(-5.6f, 1.6f, 4), 0, "HOT SPRINGS", "#5A3E2B", 3.6f, 0.6f, hs);
        }

        public IEnumerable<Transform> PineSteam => pineSteam;

        void BenchAt(Transform g, Vector3 at, float yaw)
        {
            var b = new GameObject("Bench").transform; b.SetParent(g, false);
            b.position = at; b.rotation = Quaternion.Euler(0, yaw, 0);
            var wood = Look.Wood("#8C6A48", 0.6f);
            Shapes.Box(b, V(0, 0.45f, 0), V(2.4f, 0.1f, 0.6f), wood, "Seat").transform.localPosition = V(0, 0.45f, 0);
            Shapes.Box(b, V(0, 0.8f, -0.3f), V(2.4f, 0.6f, 0.08f), wood, "Back").transform.localPosition = V(0, 0.8f, -0.3f);
            foreach (var dx in new[] { -1.05f, 1.05f }) Shapes.Box(b, V(dx, 0.22f, 0), V(0.08f, 0.45f, 0.5f), PineTrim, "Leg").transform.localPosition = V(dx, 0.22f, 0);
        }

        // ---------- The ranger station and the patrol hut ----------

        void RangerStation(Transform root0)
        {
            var g = new GameObject("Ranger station").transform; g.SetParent(root0, false);
            RangerDoor = LogBuilding(RangerAt, 0, 11, 8, 4.4f, "#5E6B4F", "#3C434E", 0, "RANGER STATION", "#3E6B4F");
            Shapes.Cylinder(g, RangerAt + V(7.5f, 4, 3), V(0.14f, 4, 0.14f), PineRail, "Flagpole");
            Shapes.Box(g, RangerAt + V(8.3f, 7.2f, 3), V(1.5f, 0.9f, 0.04f), Shapes.Mat(Shapes.Hex("#3E6B4F"), 0.2f), "Flag");
            Sign(RangerAt + V(-7.5f, 1.6f, 3), 0, "FIRE DANGER: MODERATE", "#C8372D", 3.8f, 0.6f, g);
        }

        // ---------- Cabin Ridge ----------

        void CabinRidge(Transform root0)
        {
            var g = new GameObject("Cabin Ridge").transform; g.SetParent(root0, false);
            CabinStands.Clear(); CabinFaces.Clear();
            var picks = new List<(Vector3 front, float yaw, bool aframe)>();
            for (int i = 0; i < pineAFrames.Count && picks.Count < 4; i += 2) picks.Add((pineAFrames[i], 180, true));
            for (int i = 1; i < pineNorthHomes.Count && picks.Count < 6; i += 3) picks.Add((pineNorthHomes[i], 0, false));
            var tub = Shapes.Mat(Shapes.Hex("#7A5236"), 0.2f);
            var tubWater = Shapes.Mat(Shapes.Hex("#6CC3D0"), 0.95f);
            foreach (var (front, yaw, aframe) in picks)
            {
                var rot = Quaternion.Euler(0, yaw, 0);
                // aframe: 'front' is the A-frame's front; log homes: the stand point LogBuilding returned.
                var stand = aframe ? front + rot * V(0, 0, 2.6f) : front;
                CabinStands.Add(new Vector3(stand.x, 0, stand.z));
                CabinFaces.Add(yaw + 180);
                var wallFront = aframe ? front : front - rot * V(0, 0, 3.4f);
                // A hot tub on the deck side and a FOR SALE sign by the road.
                var tubAt = wallFront + rot * V(aframe ? 5.6f : 7.4f, 0, 1.6f);
                Shapes.Cylinder(g, tubAt + V(0, 0.45f, 0), V(2.4f, 0.45f, 2.4f), tub, "Hot tub");
                Shapes.Cylinder(g, tubAt + V(0, 0.92f, 0), V(2.1f, 0.02f, 2.1f), tubWater, "Hot tub water");
                var steam = new GameObject("Steam").transform; steam.SetParent(g, false); steam.position = tubAt + V(0, 1.0f, 0);
                pineSteam.Add(steam);
                var post = stand + rot * V(-2.4f, 0, 1.6f);
                Shapes.Box(g, post + V(0, 0.8f, 0), V(0.14f, 1.6f, 0.14f), PineTrim, "Sign post");
                Shapes.Box(g, post + V(0, 1.35f, 0), V(1.1f, 0.6f, 0.06f), Shapes.Mat(Shapes.Hex("#C8372D"), 0.3f), "For sale sign").transform.localRotation = rot;
                Solids.Add(Rect.MinMaxRect(tubAt.x - 1.25f, tubAt.z - 1.25f, tubAt.x + 1.25f, tubAt.z + 1.25f));
            }
        }

        // ---------- The Winter Festival ----------

        void Festival(Transform root0)
        {
            var g = new GameObject("Winter Festival").transform; g.SetParent(root0, false);
            PineFestival = g.gameObject;
            var ice = Shapes.Mat(new Color(0.78f, 0.9f, 0.98f, 1), 0.95f);
            var baseAt = RinkC + V(0, 0, RinkHZ + 9);
            // A bear standing up.
            var b = baseAt + V(-12, 0, 0);
            Shapes.Box(g, b + V(0, 0.3f, 0), V(2, 0.6f, 2), ice, "Plinth");
            Shapes.Ball(g, b + V(0, 1.6f, 0), 1.8f, ice, "Bear body").transform.localScale = V(1.5f, 2.0f, 1.3f);
            Shapes.Ball(g, b + V(0, 3.0f, 0), 1.0f, ice, "Bear head");
            foreach (int s in new[] { -1, 1 }) Shapes.Ball(g, b + V(s * 0.38f, 3.45f, 0), 0.35f, ice, "Bear ear");
            // A snowflake.
            var f = baseAt + V(-4, 0, 0);
            Shapes.Box(g, f + V(0, 0.3f, 0), V(1.4f, 0.6f, 1.4f), ice, "Plinth");
            for (int i = 0; i < 3; i++) Shapes.Box(g, f + V(0, 2.4f, 0), V(0.3f, 3.2f, 0.3f), ice, "Flake arm").transform.localRotation = Quaternion.Euler(0, 0, i * 60);
            // A castle.
            var k = baseAt + V(4, 0, 0);
            Shapes.Box(g, k + V(0, 1.0f, 0), V(3, 2.0f, 2.4f), ice, "Castle");
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Cylinder(g, k + V(s * 1.6f, 1.6f, 0), V(0.9f, 1.6f, 0.9f), ice, "Tower");
                var cone = new MB(); cone.Cone(k + V(s * 1.6f, 0, 0), 0.6f, 3.2f, 4.4f, 8, 0);
                Emit(cone, ice, "Spire", false, g);
            }
            // A swan.
            var w = baseAt + V(12, 0, 0);
            Shapes.Box(g, w + V(0, 0.3f, 0), V(2, 0.6f, 1.4f), ice, "Plinth");
            Shapes.Ball(g, w + V(0, 1.1f, 0), 1.4f, ice, "Swan body").transform.localScale = V(1.9f, 1.0f, 1.2f);
            Shapes.Pill(g, w + V(0.6f, 1.9f, 0), V(0.25f, 0.6f, 0.25f), ice, "Swan neck").transform.localRotation = Quaternion.Euler(0, 0, -12);
            Shapes.Ball(g, w + V(0.75f, 2.5f, 0), 0.42f, ice, "Swan head");
            // The banner arch.
            foreach (int s in new[] { -1, 1 }) Shapes.Box(g, baseAt + V(s * 17, 2.6f, 2), V(0.4f, 5.2f, 0.4f), PineTrim, "Arch post");
            Shapes.Box(g, baseAt + V(0, 5.0f, 2), V(34.4f, 0.4f, 0.4f), PineTrim, "Arch beam");
            Sign(baseAt + V(0, 5.9f, 2.25f), 0, "PINECREST WINTER FESTIVAL", "#2D6CDF", 11, 1.1f, g);
            Sign(baseAt + V(0, 5.9f, 1.75f), 180, "PINECREST WINTER FESTIVAL", "#2D6CDF", 11, 1.1f, g);
            g.gameObject.SetActive(false);
        }

        // ---------- The Mesa Airstrip ----------

        void MesaAirstrip(Transform root0)
        {
            var g = new GameObject("Mesa Airstrip").transform; g.SetParent(root0, false);
            var m = Mtn.Mesa; float h = Mtn.MesaH;
            float zc = m.center.y;
            Shapes.Box(g, V(m.center.x, h + 0.04f, zc - 2), V(m.width - 14, 0.08f, 12), Shapes.Mat(Shapes.Hex("#5B5650"), 0.1f), "Gravel runway");
            for (float x = m.xMin + 10; x < m.xMax - 10; x += 9)
                Shapes.Box(g, V(x, h + 0.1f, zc - 2), V(4, 0.02f, 0.4f), Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.2f), "Center line");
            for (float x = m.xMin + 8; x <= m.xMax - 8; x += 12)
                foreach (int s in new[] { -1, 1 })
                {
                    var l = Shapes.Ball(g, V(x, h + 0.25f, zc - 2 + s * 6.4f), 0.3f, Shapes.Glow(Shapes.Hex(x < m.xMin + 12 || x > m.xMax - 20 ? "#3DDC97" : "#FFB347")), "Runway light");
                    LampGlows.Add(l.GetComponent<Renderer>());
                }
            // A rusty Quonset hangar at the west end.
            var hg = V(m.xMin + 12, h, m.yMax - 4);
            var tin = Shapes.Mat(Shapes.Hex("#8C7B6A"), 0.4f);
            var q = Shapes.Cylinder(g, hg + V(0, 0, 0), V(9, 6, 9), tin, "Hangar");
            q.transform.localRotation = Quaternion.Euler(0, 0, 90);
            q.transform.position = hg + V(0, 0, 0);
            Shapes.Box(g, hg + V(6.05f, 2.0f, 0), V(0.1f, 4.0f, 5.4f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.3f), "Hangar door");
            Shapes.Box(g, hg + V(0, -1.0f, 0), V(12, 2, 9.4f), PineStone, "Hangar footing");
            MesaHangar = new Vector3(hg.x + 7.6f, 0, hg.z - 2);
            MesaCrateAt = new Vector3(m.center.x + 20, h, zc + 8);
            Solids.Add(Rect.MinMaxRect(hg.x - 6, hg.z - 4.6f, hg.x + 6, hg.z + 4.6f));
            // A small high-wing plane parked by the hangar.
            var plane = new GameObject("Bush plane").transform; plane.SetParent(g, false);
            plane.position = V(m.xMin + 34, h, zc + 8); plane.rotation = Quaternion.Euler(0, 90, 0);
            var paint = Shapes.Mat(Shapes.Hex("#E9E4DA"), 0.5f); var stripe = Shapes.Mat(Shapes.Hex("#C8372D"), 0.5f);
            void P(Vector3 at, Vector3 size, Material mat, string n) { var o = Shapes.Box(plane, at, size, mat, n); o.transform.localPosition = at; }
            P(V(0, 1.4f, 0), V(1.3f, 1.3f, 7.4f), paint, "Fuselage");
            P(V(0, 1.4f, 0.4f), V(1.34f, 0.25f, 6.0f), stripe, "Stripe");
            P(V(0, 2.25f, 0.8f), V(11, 0.14f, 1.5f), paint, "Wing");
            P(V(0, 2.0f, -3.3f), V(0.12f, 1.4f, 1.0f), stripe, "Tail fin");
            P(V(0, 1.55f, -3.5f), V(3.4f, 0.1f, 0.9f), paint, "Tail plane");
            P(V(0, 1.7f, 2.2f), V(1.2f, 0.6f, 1.0f), Shapes.Mat(new Color(0.4f, 0.6f, 0.75f, 1), 0.95f), "Windshield");
            P(V(0, 1.4f, 3.8f), V(0.2f, 1.8f, 0.08f), PineTrim, "Propeller");
            foreach (int s in new[] { -1, 1 }) P(V(s * 0.9f, 0.35f, 1.4f), V(0.25f, 0.7f, 0.25f), PineTrim, "Wheel");
            Solids.Add(Rect.MinMaxRect(plane.position.x - 3.8f, plane.position.z - 1.0f, plane.position.x + 3.8f, plane.position.z + 1.0f));
            // A windsock and fuel drums.
            var ws = V(m.xMax - 10, h, m.yMax - 3);
            Shapes.Cylinder(g, ws + V(0, 3, 0), V(0.12f, 3, 0.12f), PineRail, "Windsock pole");
            Shapes.Pill(g, ws + V(1.0f, 5.8f, 0), V(0.5f, 1.0f, 0.5f), Shapes.Mat(Shapes.Hex("#F28C28"), 0.3f), "Windsock").transform.localRotation = Quaternion.Euler(0, 0, 80);
            for (int i = 0; i < 4; i++) Shapes.Cylinder(g, hg + V(8 + i * 1.1f, 0.6f, 3), V(0.9f, 0.6f, 0.9f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#2E4A7A" : "#C8372D"), 0.4f), "Fuel drum");
            Sign(V(m.xMax - 3, h + 1.6f, m.yMax + 0.5f), 0, "PRIVATE  ·  NO TRESPASSING", "#5A3E2B", 4.6f, 0.6f, g);
            Pins.Add((new Vector2(m.center.x, m.center.y), Shapes.Hex("#C9822B"), "Mesa Airstrip"));
        }

        // ---------- The grow cabin and the old mine ----------

        void GrowCabin(Transform root0)
        {
            var g = new GameObject("Grow cabin").transform; g.SetParent(root0, false);
            GrowDoor = LogBuilding(GrowCabinAt, 0, 9, 7, 3.6f, "#5A3E2B", "#3C434E", 0, null, null);
            // Purple light leaking round the blackout curtains, and a generator out back.
            var purple = Shapes.Glow(Shapes.Hex("#B36BFF"));
            foreach (int s in new[] { -1, 1 })
            {
                var leak = Shapes.Box(g, GrowCabinAt + V(s * 4.56f, 1.8f, -3.5f), V(0.04f, 0.9f, 0.12f), purple, "Grow light leak");
                LampGlows.Add(leak.GetComponent<Renderer>());
            }
            Shapes.Box(g, GrowCabinAt + V(6.4f, 0.6f, -5), V(1.6f, 1.2f, 1.0f), Shapes.Mat(Shapes.Hex("#3E6B4F"), 0.4f), "Generator");
            Shapes.Cylinder(g, GrowCabinAt + V(-6, 4.5f, -1), V(0.25f, 4.5f, 0.25f), Look.Wood("#5A3E2B", 0.5f), "Power pole");
            Shapes.Box(g, GrowCabinAt + V(-6, 8.6f, -1), V(2.4f, 0.16f, 0.16f), PineTrim, "Crossarm");
            Solids.Add(Rect.MinMaxRect(GrowCabinAt.x + 5.5f, GrowCabinAt.z - 5.6f, GrowCabinAt.x + 7.3f, GrowCabinAt.z - 4.4f));
        }

        void OldMine(Transform root0)
        {
            var g = new GameObject("Silver Queen mine").transform; g.SetParent(root0, false);
            var a = MineAt;
            var rock = Shapes.Mat(Shapes.Hex("#6E6A66"), 0.12f);
            // The hillside the adit is cut into.
            var hill = Shapes.Ball(g, a + V(-9, 0, 0), 22, rock, "Rock face");
            hill.transform.localScale = V(18, 13, 24);
            foreach (var (o, s) in new[] { (V(-6, 0, 9), 9f), (V(-7, 0, -10), 10f), (V(-14, 2, 2), 12f) })
                Shapes.Ball(g, a + o, s, rock, "Boulder").transform.localScale = V(s, s * 0.7f, s);
            Shapes.Ball(g, a + V(-10, 5.4f, 0), 16, PineSnow, "Snow cap").transform.localScale = V(14, 3, 19);
            // The timber portal and the black mouth.
            var timber = Look.Wood("#5A3E2B", 0.6f);
            Shapes.Box(g, a + V(-0.6f, 1.6f, 0), V(0.6f, 3.2f, 3.6f), Shapes.Mat(Shapes.Hex("#0E0F12"), 0.0f), "Adit");
            foreach (int s in new[] { -1, 1 }) Shapes.Box(g, a + V(0, 1.7f, s * 1.9f), V(0.4f, 3.4f, 0.4f), timber, "Portal post");
            Shapes.Box(g, a + V(0, 3.5f, 0), V(0.5f, 0.45f, 4.6f), timber, "Portal beam");
            Sign(a + V(0.3f, 4.2f, 0), 90, "SILVER QUEEN MINE  ·  1887", "#5A3E2B", 4.6f, 0.6f, g);
            // Rails out of the mine and an ore cart.
            foreach (int s in new[] { -1, 1 }) Shapes.Box(g, a + V(4, 0.06f, s * 0.55f), V(9, 0.08f, 0.1f), PineRail, "Rail");
            for (float x = 0.5f; x < 8.5f; x += 0.9f) Shapes.Box(g, a + V(x, 0.03f, 0), V(0.3f, 0.06f, 1.6f), timber, "Tie");
            Shapes.Box(g, a + V(5, 0.75f, 0), V(1.6f, 0.9f, 1.2f), Shapes.Mat(Shapes.Hex("#5B4A3A"), 0.4f), "Ore cart");
            // Blue barrels and a vent pipe: someone's been busy in here.
            for (int i = 0; i < 3; i++) Shapes.Cylinder(g, a + V(2.4f, 0.55f, 2.6f + i * 0.9f), V(0.8f, 0.55f, 0.8f), Shapes.Mat(Shapes.Hex("#2E6FB2"), 0.4f), "Barrel");
            Shapes.Cylinder(g, a + V(-2.5f, 6.5f, -1.5f), V(0.4f, 1.4f, 0.4f), PineRail, "Vent pipe");
            MineDoor = a + V(1.8f, 0, 0);
            Solids.Add(Rect.MinMaxRect(a.x - 20, a.z - 14, a.x - 0.4f, a.z + 14));
            Solids.Add(Rect.MinMaxRect(a.x + 4.2f, a.z - 0.6f, a.x + 5.8f, a.z + 0.6f));
        }
    }
}
