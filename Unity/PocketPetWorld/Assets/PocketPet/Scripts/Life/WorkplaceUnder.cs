using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What every level under the airport shares: how big each one is, the elevator, and the four ways down
    /// themselves (the shaft, the winding stairs, the bag belt and the stone lift under the statue). A way
    /// down looks the same however long you're in it, so the ride lasts until the level below is ready.
    public partial class Workplace
    {
        public const float BagsW = 72, BagsD = 48, BagsH = 6.6f, LostW = 80, LostD = 60, LostH = 14;

        public bool IsUnder => Id.StartsWith("under");
        /// Which level this is: 1 Bag Works, 2 the Lost Machine; 0 for the ways between.
        public int UnderLevel => Id.Length == 6 && IsUnder ? Id[5] - '0' : 0;

        static Vector2 UnderSize(string id) => id switch
        {
            "under1" => new Vector2(BagsW, BagsD), "under2" => new Vector2(LostW, LostD), "under3" => new Vector2(HallsW, HallsD), "under4" => new Vector2(OfficesW, OfficesD), "undervault" => new Vector2(VaultW, VaultD), "under5" => new Vector2(BlockW, BlockD), "under6" => new Vector2(ArkW, ArkD), "under7" => new Vector2(HangarW, HangarD), "under8" => new Vector2(NestW, NestD), "understop" => new Vector2(StopW, StopD),
            "underbelt" or "underslide" or "undervent" or "undercart" or "undertrain" => new Vector2(8, 80), "undershaft" => new Vector2(20, 24), "undertruck" => new Vector2(16, 14), _ => new Vector2(12, 12),
        };

        IEnumerator UnderSteps() => Id switch
        {
            "under1" => BagWorksSteps(), "under2" => LostMachineSteps(), "under3" => BackRoomsSteps(), "under4" => CommissionSteps(), "undervault" => DeepVaultSteps(), "under5" => BuriedBlockSteps(), "under6" => ArkSteps(), "under7" => HangarSteps(), "under8" => NestSteps(), "underslide" => RockSlideSteps(), "understop" => DeepStopSteps(), "undertrain" => DeepTunnelSteps(), "undercart" => CartShaftSteps(),
            "undershaft" => JetShaftSteps(), "undertruck" => TruckShaftSteps(), "undercab" => CabShaftSteps(), "understairs" => StairShaftSteps(), "underbelt" => BeltShaftSteps(), "undervent" => VentSteps(), "underflood" or "undermetro" => StairShaftSteps(), _ => PlateShaftSteps(),
        };

        float UnderCeiling(Vector3 p, float feet)
        {
            float x = p.x - O.x, z = p.z - O.z;
            switch (Id)
            {
                case "under1": return z > 36 ? 3.1f : BagsH - 0.35f;
                case "under2": return z > LostD - 8.5f ? 3.6f : LostH - 0.5f;
                case "under3": return HallsH - 0.08f;
                case "undervault": return new Vector2(x - VaultPit.x, z - VaultPit.z).magnitude < ShaftR + 0.1f ? 25 : CutCeiling(x, z);
                case "under4": case "under5": case "under6": case "under7": case "understop": return CutCeiling(x, z);
                case "under8": return Mathf.Max(2.1f, Rock8 == null ? 3 : Rock8.Roof(x, z) - 0.35f);
                case "undervent": return 1.2f;
                case "undercart": return 2.0f;
                case "undertrain": return 2.4f;
                case "understairs": case "underflood": case "undermetro": return feet + 2.9f;
                case "underbelt": case "underslide": return 2.25f;
                case "undercab": return 2.5f;
                case "undershaft": return 24;
                case "undertruck": return TruckHigh;
                default: return 3.2f;
            }
        }

        Rect UnderRoom(Vector3 p)
        {
            float x = p.x - O.x, z = p.z - O.z;
            Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(O.x + x0, O.z + z0, O.x + x1, O.z + z1);
            switch (Id)
            {
                case "under1": return BagsRoom(x, z);
                case "under2": return LostRoom(x, z);
                case "under3": return z > 42 ? R(24, 41, 27, 45) : R(0, 0, HallsW, 42.4f);
                case "undervault": case "under4": case "under5": case "under6": case "under7": case "understop": return CutAt(x, z);
                case "under8": return NestRoom(x, z);
                case "undervent": return R(3.4f, 0, 4.6f, 80);
                case "understairs": case "underflood": case "undermetro": return SpiralRoom(p, Hall.FootY);
                case "underbelt": case "underslide": case "undercart": return R(2.9f, 0, 5.1f, 80);
                case "undertrain": return R(2.6f, 33.7f, 5.4f, 46.3f);
                case "undershaft": return R(2, 2.4f, 18, 21.6f);
                case "undertruck": return R(5, 1.8f, 11, 12.2f);
                case "undercab": return R(4.8f, 4.9f, 7.2f, 7.2f);
                default: return R(4.4f, 4.4f, 7.6f, 7.6f);
            }
        }

        // ---------- The elevator ----------

        Transform[] cabDoors;
        /// Where you stand to call it. The cab's middle is 2.1 m further on, and in there you face back out (yaw 180).
        public Vector3 LiftStand { get; private set; }

        public void CabOpen(float open)
        {
            if (cabDoors == null) return;
            for (int s = 0; s < 2; s++) cabDoors[s].position = new Vector3(LiftStand.x + (s == 0 ? -1 : 1) * (0.5f + open * 0.92f), O.y + 1.2f, LiftStand.z + 0.9f);
        }

        /// The button plate on the wall of a cab, by the doors. Every cab has one, in the hotel too.
        void CabPlate(Kit k, float x, float zDoor)
        {
            var plate = Surf.Get("brushed", "#B9BDC4", 1); var ring = Shapes.Glow(Shapes.Hex("#FFD27A")); var off = Shapes.Mat(Shapes.Hex("#3A3F47"), 0.6f);
            k.Box(plate, P(x + 1.085f, 1.35f, zDoor + 0.55f), V(0.03f, 0.95f, 0.34f), 0, 0.5f, true, true);
            k.Box(Shapes.Glow(Shapes.Hex("#FF7A3C")), P(x + 1.065f, 1.72f, zDoor + 0.55f), V(0.02f, 0.1f, 0.18f), 0, 0.5f);
            for (int i = 0; i < 8; i++) k.Tube(i < 3 ? ring : off, P(x + 1.075f, 1.55f - i / 2 * 0.15f, zDoor + 0.47f + i % 2 * 0.16f), P(x + 1.05f, 1.55f - i / 2 * 0.15f, zDoor + 0.47f + i % 2 * 0.16f), 0.045f, 14);
        }

        /// The hotel's elevator again, so stepping from one floor's cab into another's can't be seen.
        void UnderLift(Kit k, float x, float z)
        {
            var walnut = Look.Wood("#7A5238", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#22262D"), 0.5f); var warm = Shapes.Glow(Shapes.Hex("#FFE3B0"));
            k.Box(walnut, P(x - 1.6f, 1.45f, z + 0.1f), V(1.2f, 2.9f, 0.3f), 0, 0.5f); k.Box(walnut, P(x + 1.6f, 1.45f, z + 0.1f), V(1.2f, 2.9f, 0.3f), 0, 0.5f); k.Box(walnut, P(x, 2.65f, z + 0.1f), V(2.0f, 0.5f, 0.3f), 0, 0.5f, true, true);
            k.Box(dark, P(x, 0.01f, z + 1.2f), V(2.2f, 0.02f, 2.0f), 0, 0.5f); k.Box(steel, P(x, 1.3f, z + 2.2f), V(2.4f, 2.6f, 0.1f), 0, 0.5f);
            foreach (var s in new[] { -1.15f, 1.15f }) k.Box(steel, P(x + s, 1.3f, z + 1.2f), V(0.1f, 2.6f, 2.0f), 0, 0.5f);
            k.Box(warm, P(x, 2.62f, z + 1.2f), V(2.0f, 0.05f, 1.8f), 0, 0.5f, false, true);
            CabPlate(k, x, z);
            LiftStand = P(x, 0, z - 0.9f);
            cabDoors = new Transform[2];
            for (int s = 0; s < 2; s++) cabDoors[s] = Shapes.Box(root, Vector3.zero, V(1.0f, 2.4f, 0.08f), brass, "Lift door").transform;
            CabOpen(0);
        }

        /// The elevator on a level: the cab in the north wall, its frame, the lamp over it and the spot you call it from.
        void LevelLift(Kit k, float x, float z, string level, string color)
        {
            UnderLift(k, x, z);
            var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f);
            k.Box(brass, P(x, 2.45f, z - 0.07f), V(2.3f, 0.1f, 0.08f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#FFB347")), P(x, 2.62f, z - 0.07f), V(0.5f, 0.18f, 0.04f), 0, 0.5f);
            Sign(P(x - 2.6f, 1.95f, z - 0.02f), 180, level, color, 0.6f, 0.6f);
            var g = Group("Elevator", V(x, 0, z)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.3f, 0); b.size = V(2.4f, 2.6f, 0.4f);
            Station(g, "lift", "Elevator", V(x, 0, z - 0.9f), 0);
            for (float dx = -2.5f; dx <= 2.5f; dx += 1) for (float dz = 0.5f; dz < 3; dz += 1) Grid.Block(HouseGrid.ToCell(P(x + dx, 0, z + dz)));
        }

        /// Everything outside the cab that goes past on the way: slides by and comes round again.
        public Transform ShaftBand { get; private set; }
        public float BandEvery { get; private set; }
        float bandAt;
        /// The way moves past you by this many meters (up is positive: you're going down).
        public void SlideShaft(float by)
        {
            if (ShaftBand == null) return;
            bandAt = Mathf.Repeat(bandAt + by, BandEvery);
            ShaftBand.localPosition = bandHome + bandDir * bandAt;
        }
        Vector3 bandHome, bandDir = Vector3.up;

        void Band(Kit k, string name, float every, Vector3 dir)
        {
            ShaftBand = k.Build(root, name, false).transform;
            BandEvery = every; bandHome = ShaftBand.localPosition; bandDir = dir;
        }

        Light UnderLamp(float x, float y, float z, string hex, float range, float power)
        {
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = P(x, y, z);
            if (Id == "under4") power *= 1.5f;   // dark wood and green paint drink the light
            l.type = LightType.Point; l.range = range; l.intensity = power; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None;
            lamps.Add((l, power)); return l;
        }

        /// The most lamps lit at once: a phone draws 32, and lets go of any past that without asking which.
        const int LampsLit = 24;
        readonly List<(Light l, float power)> lamps = new List<(Light l, float power)>();

        /// On a level with more lamps than that, the ones near you are lit and the far ones fade out.
        public void LampTick(Vector3 me, float dt)
        {
            lamps.RemoveAll(q => q.l == null); if (lamps.Count <= LampsLit) return;   // a room that was redone takes its lamps with it
            lamps.Sort((a, b) => (a.l.transform.position - me).sqrMagnitude.CompareTo((b.l.transform.position - me).sqrMagnitude));
            for (int i = 0; i < lamps.Count; i++) { var (l, power) = lamps[i]; l.intensity = Mathf.MoveTowards(l.intensity, i < LampsLit ? power : 0, power * dt * 3); l.enabled = l.intensity > 0; }
        }

        public int LampsOn { get { int n = 0; foreach (var (l, _) in lamps) if (l != null && l.enabled) n++; return n; } }

        IEnumerator CabShaftSteps()
        {
            entryAt = P(6, 0, 6.2f);
            var k = new Kit();
            UnderLift(k, 6, 5);
            // The folding gate between you and the shaft.
            var iron = Shapes.Mat(Shapes.Hex("#6E6252"), 0.6f);
            for (int i = 0; i <= 8; i++) k.Tube(iron, P(5.02f + i * 0.245f, 0.02f, 4.86f), P(5.02f + i * 0.245f, 2.42f, 4.86f), 0.014f, 6);
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 5; j++)
                {
                    float x0 = 5.02f + i * 0.245f, y0 = 0.05f + j * 0.47f;
                    k.Tube(iron, P(x0, y0, 4.85f), P(x0 + 0.245f, y0 + 0.47f, 4.85f), 0.008f, 4, false); k.Tube(iron, P(x0 + 0.245f, y0, 4.87f), P(x0, y0 + 0.47f, 4.87f), 0.008f, 4, false);
                }
            k.Build(root, "Cab", true, true);
            yield return null;
            // The shaft: raw rock with steel ribs, cable runs, work lamps, and the odd bricked-up doorway.
            const float every = 12;
            var rock = Surf.Get("ashlar", "#5B5148", 0.8f); var rib = Surf.Get("brushed", "#4A4F57", 1); var rust = Shapes.Mat(Shapes.Hex("#7A4A2C"), 0.3f); var cable = Shapes.Mat(Shapes.Hex("#15171A"), 0.5f);
            var lamp = Shapes.Glow(Shapes.Hex("#FFC36B")); var red = Shapes.Glow(Shapes.Hex("#E5482E")); var brick = Surf.Get("brick", "#7B4B3A", 1); var chalk = Shapes.Glow(Shapes.Hex("#5FD08A"));
            k = new Kit();
            for (int n = -2; n <= 1; n++)
            {
                float y = n * every;
                k.Box(rock, P(6, y + every / 2, 3.9f), V(5, every, 0.3f), 0, 0.5f);
                foreach (var s in new[] { -1.9f, 1.9f }) k.Box(rock, P(6 + s, y + every / 2, 4.4f), V(0.3f, every, 1.0f), 0, 0.5f);
                for (int i = 0; i < 4; i++) k.Box(rib, P(6, y + 1 + i * 3, 4.12f), V(3.6f, 0.24f, 0.16f), 0, 0.5f, true, true);
                foreach (var s in new[] { -1.5f, 1.5f }) k.Box(rib, P(6 + s, y + every / 2, 4.12f), V(0.12f, every, 0.14f), 0, 0.5f);
                foreach (var s in new[] { 0.95f, 1.05f, 1.15f }) k.Tube(cable, P(6 + s, y, 4.1f), P(6 + s, y + every, 4.1f), 0.028f, 6, false);
                k.Tube(rust, P(4.95f, y, 4.14f), P(4.95f, y + every, 4.14f), 0.07f, 8, false);
                foreach (var (ly, m) in new[] { (2.6f, lamp), (8.6f, lamp), (5.6f, red) }) { k.Box(cable, P(6.35f, y + ly, 4.1f), V(0.2f, 0.3f, 0.1f), 0, 0.5f, true, true); k.Box(m, P(6.35f, y + ly, 4.17f), V(0.12f, 0.2f, 0.06f), 0, 0.5f, true, true); }
                k.Box(brick, P(5.75f, y + 10.4f, 4.07f), V(1.2f, 2.0f, 0.08f), 0, 0.5f); k.Box(rib, P(5.75f, y + 11.45f, 4.1f), V(1.4f, 0.12f, 0.12f), 0, 0.5f, true, true);
                Lizard(k, chalk, P(5.75f, y + 10.4f, 4.12f), Quaternion.identity, 0.9f);
            }
            yield return null;
            Band(k, "Shaft", every, Vector3.up);
            yield return null;
            UnderLamp(6, 2.3f, 6.1f, "#FFE3B0", 4, 1.3f); UnderLamp(6, 1.2f, 4.5f, "#FFC36B", 3, 0.9f);
        }

        // ---------- The winding stairs ----------

        public const float FlightRun = 4, FlightDrop = 2.6f, FlightWide = 1.6f, FlightTurn = FlightRun + FlightWide;
        public const int FlightSteps = 13;
        /// The top of the first flight, on its own little landing. It runs toward -z and turns right at every corner.
        public Vector3 SpiralTop { get; private set; }
        bool spiral;
        static readonly Vector3[] SpiralWay = { Vector3.back, Vector3.left, Vector3.forward, Vector3.right };

        /// Corner n of the stairs (0 is the top, each next one a flight further down), flat on the ground.
        public Vector3 Corner(int n)
        {
            var p = SpiralTop; int i = ((n % 4) + 4) % 4;
            for (int j = 0; j < i; j++) p += SpiralWay[j] * FlightTurn;
            return p;
        }
        /// How far down you are between corner n and the next, by where you stand. 0 at the corner, 1 at the next.
        public float FlightPart(int n, Vector3 at) => Mathf.Clamp01((Vector3.Dot(at - Corner(n), SpiralWay[((n % 4) + 4) % 4]) - FlightWide / 2) / FlightRun);

        /// Under the great hall's floor, on the stairs below the stone.
        bool InStone(Vector3 p, float feet) => spiral && feet < -0.3f && Mathf.Abs(p.x - SpiralTop.x) < 8 && Mathf.Abs(p.z - SpiralTop.z) < 8;

        Rect SpiralRoom(Vector3 p, float feet)
        {
            // The flight you're on: whichever side of the square you're nearest to.
            float best = 1e9f; Rect r = default; const float h = FlightWide / 2;
            for (int i = 0; i < 4; i++)
            {
                var a = Corner(i); var b = Corner(i + 1); float x0 = Mathf.Min(a.x, b.x) - h, x1 = Mathf.Max(a.x, b.x) + h, z0 = Mathf.Min(a.z, b.z) - h, z1 = Mathf.Max(a.z, b.z) + h;
                float off = Mathf.Max(x0 - p.x, p.x - x1, 0) + Mathf.Max(z0 - p.z, p.z - z1, 0) + Mathf.Abs(Mathf.Repeat(-feet / FlightDrop, 4) - i - 0.5f) * 0.01f;
                if (off < best) { best = off; r = Rect.MinMaxRect(x0, z0, x1, z1); }
            }
            return r;
        }

        /// One flight from corner n, with the landing it comes down to.
        void Flight(Kit k, int n, bool steps = true, bool rails = true)
        {
            var way = SpiralWay[((n % 4) + 4) % 4]; var side = Way.Right(way); var from = Corner(n); float y0 = -n * FlightDrop; float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            var tread = Surf.Get("slabs", "#8E857A", 1); var nose = Shapes.Mat(Shapes.Hex("#C9A227"), 0.4f); var under = Surf.Get("concrete", "#6B665F", 1); var rail = Shapes.Mat(Shapes.Hex("#4F5A52"), 0.6f);
            Vector3 Q(float s, float y, float d) => from + side * s + way * d + Vector3.up * (y0 + y);
            float d0 = FlightWide / 2, run = FlightRun / FlightSteps, drop = FlightDrop / FlightSteps;
            if (steps)
                for (int i = 0; i < FlightSteps; i++)
                {
                    float y = -(i + 1) * drop;
                    k.Box(tread, Q(0, y - 0.15f, d0 + (i + 0.5f) * run), V(FlightWide, 0.3f, run), yaw, 0.5f, true, true);
                    k.Box(nose, Q(0, y + 0.004f, d0 + (i + 1) * run - 0.03f), V(FlightWide - 0.1f, 0.008f, 0.04f), yaw, 0.5f);
                }
            k.Box(tread, Q(0, -FlightDrop - 0.15f, FlightTurn), V(FlightWide, 0.3f, FlightWide), yaw, 0.5f, true, true);
            // A slab under the steps closes the flight from below, and an iron rail on the inside wall.
            var tilt = Quaternion.LookRotation((way * FlightRun + Vector3.down * FlightDrop).normalized, Vector3.up); float len = Mathf.Sqrt(FlightRun * FlightRun + FlightDrop * FlightDrop);
            k.Box(under, Q(0, -FlightDrop / 2 - 0.42f, d0 + FlightRun / 2), V(FlightWide, 0.18f, len), tilt, Vector2.one * 0.5f, true, true);
            if (rails)
            {
                k.Tube(rail, Q(FlightWide / 2 - 0.08f, 0.92f, d0), Q(FlightWide / 2 - 0.08f, 0.92f - FlightDrop, d0 + FlightRun), 0.025f, 8);
                for (int i = 0; i < 4; i++) { float t = i / 3f; k.Tube(rail, Q(FlightWide / 2 - 0.08f, 0.92f - FlightDrop * t, d0 + FlightRun * t), Q(FlightWide / 2, 0.84f - FlightDrop * t, d0 + FlightRun * t), 0.012f, 5); }
            }
            // The lamp on the landing, straight ahead as you come down.
            k.Box(rail, Q(0, 2.42f - FlightDrop, FlightTurn + FlightWide / 2 - 0.06f), V(0.26f, 0.34f, 0.1f), yaw, 0.5f, true, true);
            k.Box(Shapes.Glow(Shapes.Hex("#FFC774")), Q(0, 2.42f - FlightDrop, FlightTurn + FlightWide / 2 - 0.13f), V(0.17f, 0.24f, 0.06f), yaw, 0.5f, true, true);
        }

        /// The door that turns up on the landing once the level below is ready.
        public Transform StairDoor { get; private set; }
        public Light StairLamp { get; private set; }

        public void DoorAt(int corner)
        {
            // On the wall you walk at as you come down to that corner.
            var way = SpiralWay[(((corner - 1) % 4) + 4) % 4];
            StairDoor.SetPositionAndRotation(Corner(corner) + way * (FlightWide / 2 - 0.02f) + Vector3.up * (-FlightDrop * Mathf.Repeat(corner, 4) - (corner % 4 == 0 ? FlightDrop * 4 : 0)), Quaternion.LookRotation(-way));
        }

        /// The same for somebody coming up: on the wall you walk at as you get to that corner from below.
        public void DoorUp(int corner)
        {
            var way = SpiralWay[((corner % 4) + 4) % 4];
            StairDoor.SetPositionAndRotation(Corner(corner) - way * (FlightWide / 2 - 0.02f) + Vector3.up * (-FlightDrop * corner), Quaternion.LookRotation(way));
        }

        IEnumerator StairShaftSteps()
        {
            SpiralTop = P(8.8f, 0, 8.8f); spiral = true; entryAt = Corner(1);
            var wall = Surf.Get("ashlar", "#7D7468", 0.8f); var core = Surf.Get("brick", "#6E5748", 1); var pipe = Shapes.Mat(Shapes.Hex("#5C4A38"), 0.4f); if (Id == "undermetro") { wall = Look.Tile("#E4DFD0", "#B4AC98", 2.5f); core = Look.Tile("#7A66A8", "#3A2F5C", 2.5f); } var moss = Shapes.Mat(Shapes.Hex("#4E5A3C"), 0.1f);
            const float lo = -26, hi = 13; float mid = (lo + hi) / 2, tall = hi - lo;
            var k = new Kit();
            k.Box(core, P(6, mid, 6), V(4, tall, 4), 0, 0.5f);
            foreach (var s in new[] { -1, 1 }) { k.Box(wall, P(6 + s * 3.75f, mid, 6), V(0.3f, tall, 7.8f), 0, 0.5f); k.Box(wall, P(6, mid, 6 + s * 3.75f), V(7.8f, tall, 0.3f), 0, 0.5f); }
            foreach (var (x, z) in new[] { (2.5f, 2.5f), (9.5f, 9.5f) }) k.Tube(pipe, P(x, lo, z), P(x, hi, z), 0.06f, 8, false);
            yield return null;
            for (int n = -4; n < 8; n++) { Flight(k, n); if (n % 3 == 0) yield return null; }
            // Old marks on the core: an arrow down and a small lizard that keeps you company.
            var chalk = Shapes.Glow(Shapes.Hex("#4FB878")); var white = Shapes.Glow(Shapes.Hex("#8F897E"));
            for (int turn = -1; turn < 2; turn++)
            {
                float y = -turn * FlightDrop * 4;
                Lizard(k, chalk, P(8.02f, y - 0.1f, 6), Quaternion.Euler(0, 270, 0), 0.8f);
                k.Tri(white, P(6.3f, y - 2.6f, 3.98f), P(5.7f, y - 2.6f, 3.98f), P(6, y - 3.1f, 3.98f), Vector2.zero, Vector2.up, Vector2.right);
                k.Tri(white, P(5.7f, y - 2.6f, 3.98f), P(6.3f, y - 2.6f, 3.98f), P(6, y - 3.1f, 3.98f), Vector2.zero, Vector2.up, Vector2.right);
            }
            _ = moss; if (Id == "underflood") Flooded(k);
            yield return null;
            var parts = k.BuildSteps(root, "Stairwell", true, true); while (parts.MoveNext()) yield return null;
            var d = new Kit(); var steel = Surf.Get("brushed", "#5D6B62", 1); var frame = Shapes.Mat(Shapes.Hex("#2A2E33"), 0.5f);
            d.Box(frame, V(0, 1.08f, 0), V(1.16f, 2.16f, 0.06f), 0, 0.5f); d.Box(steel, V(0, 1.03f, 0.05f), V(0.96f, 2.02f, 0.06f), 0, 0.5f);
            d.Box(Shapes.Glow(Shapes.Hex("#CFE9FF")), V(0, 1.55f, 0.09f), V(0.4f, 0.4f, 0.02f), 0, 0.5f); d.Tube(frame, V(0.36f, 0.95f, 0.1f), V(0.36f, 1.2f, 0.1f), 0.018f, 8);
            StairDoor = d.Build(root, "Stair door", false).transform; StairDoor.position = P(6, -80, 6);
            StairLamp = UnderLamp(6, 2, 6, Id == "underflood" ? "#BFE8C8" : Id == "undermetro" ? "#FFE9C8" : "#FFC774", 9, 5);
        }

        // ---------- The bag belt ----------

        IEnumerator BeltShaftSteps()
        {
            entryAt = P(4, 0, 40);
            const float every = 6; float half = 39;
            // The belt you're lying on and the bags that came with you: they don't move, the tunnel does.
            var tilt = new GameObject("Chute").transform; tilt.SetParent(root, false); tilt.position = P(4, 0.55f, 40);
            var rubber = Surf.Get("weave", "#1E2023", 1.4f); var steel = Surf.Get("brushed", "#8D949D", 1); var zinc = Surf.Get("corrugated", "#707780", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B93C"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#17191C"), 0.4f);
            var k = new Kit();
            k.Box(rubber, V(0, -0.05f, 0), V(1.1f, 0.06f, half * 2), 0, 0.5f);
            foreach (var s in new[] { -0.68f, 0.68f }) k.Box(steel, V(s, 0.02f, 0), V(0.16f, 0.3f, half * 2), 0, 0.5f);
            for (int i = 0; i < 9; i++) if (i != 4) Luggage.Lay(k, Luggage.Pick(i * 7 + 3, false), i * 5 + 1, V((i % 3 - 1) * 0.12f, -0.01f, (i - 4) * 2.1f + (i > 4 ? 0.8f : -0.4f)), i * 47 % 70 - 35);
            var bed = k.Build(tilt, "Belt", false); bed.transform.localPosition = Vector3.zero;
            yield return null;
            k = new Kit();
            var lamp = Shapes.Glow(Shapes.Hex("#DDF1FF")); var amber = Shapes.Glow(Shapes.Hex("#FF9E3D"));
            for (float z = -half - every; z < half; z += every)
            {
                foreach (var s in new[] { -1.15f, 1.15f }) k.Box(zinc, V(s, 0.75f, z + every / 2), V(0.08f, 2.4f, every), 0, 0.5f);
                k.Box(zinc, V(0, 1.98f, z + every / 2), V(2.4f, 0.08f, every), 0, 0.5f, true, true); k.Box(dark, V(0, -0.5f, z + every / 2), V(2.4f, 0.08f, every), 0, 0.5f);
                for (int i = 0; i < 2; i++)
                {
                    float zz = z + i * every / 2;
                    foreach (var s in new[] { -1.08f, 1.08f }) k.Box(yellow, V(s, 0.75f, zz), V(0.08f, 2.4f, 0.14f), 0, 0.5f);
                    k.Box(yellow, V(0, 1.9f, zz), V(2.2f, 0.1f, 0.14f), 0, 0.5f, true, true);
                }
                k.Box(lamp, V(0, 1.9f, z + 1.5f), V(0.9f, 0.04f, 0.16f), 0, 0.5f, false, true); k.Box(amber, V(1.08f, 1.0f, z + 4.4f), V(0.05f, 0.12f, 0.12f), 0, 0.5f, true, true);
                for (int r = 0; r < 12; r++) foreach (var s in new[] { -0.6f, 0.6f }) k.Tube(steel, V(s - 0.05f, -0.12f, z + r * 0.5f), V(s + 0.05f, -0.12f, z + r * 0.5f), 0.05f, 8);
            }
            yield return null;
            var go = k.Build(tilt, "Tunnel", false); go.transform.localPosition = Vector3.zero;
            ShaftBand = go.transform; BandEvery = every; bandHome = Vector3.zero; bandDir = Vector3.back;
            ChuteTilt = tilt;
            yield return null;
            UnderLamp(4, 1.9f, 38.5f, "#DDF1FF", 6, 1.6f); UnderLamp(4, 1.9f, 43.5f, "#DDF1FF", 7, 1.4f);
        }

        public Transform ChuteTilt { get; private set; }

        // ---------- The stone lift under the statue ----------

        public const float PlateR = 1.45f;
        static readonly int PlateSides = 30;

        /// A drum of fitted stone, seen from inside, with bands every meter. The secret door is one more piece of it.
        /// gap: leave out the part facing gapYaw (that's the door).
        public static void PlateWall(Kit k, Vector3 foot, float h, bool gap, float gapYaw)
        {
            var stone = Surf.Get("ashlar", "#8C8172", 0.9f); var band = Shapes.Glow(Shapes.Hex("#2F6BE0")); var dark = Shapes.Mat(Shapes.Hex("#3A342C"), 0.2f);
            // Ring angles run from +x toward +z; the gap is 48 degrees wide.
            float mid = 90 - gapYaw, a0 = gap ? mid + 24 : 0, a1 = gap ? mid + 336 : 360; int sides = gap ? 26 : PlateSides;
            k.Ring(stone, foot, PlateR, h, sides, a0, a1, true);
            for (float y = 0.5f; y < h; y += 1) { k.Ring(dark, foot + Vector3.up * y, PlateR - 0.012f, 0.05f, sides, a0, a1, true); }
            for (float y = 1; y < h + 0.01f; y += 2) k.Ring(band, foot + Vector3.up * (y + 0.02f), PlateR - 0.014f, 0.025f, sides, a0, a1, true);
        }

        /// The piece of the drum that opens: the same stone and bands, 48 degrees of it, standing on its own foot.
        public static GameObject PlateDoor(Transform parent, float gapYaw)
        {
            var k = new Kit(); var stone = Surf.Get("ashlar", "#8C8172", 0.9f); var band = Shapes.Glow(Shapes.Hex("#2F6BE0")); var dark = Shapes.Mat(Shapes.Hex("#3A342C"), 0.2f);
            float a0 = 90 - gapYaw - 24, a1 = a0 + 48;
            k.Ring(stone, Vector3.zero, PlateR, 3, 4, a0, a1, true); k.Ring(stone, Vector3.zero, PlateR + 0.16f, 3, 4, a0, a1);
            foreach (var y in new[] { 0.5f, 1.5f, 2.5f }) k.Ring(dark, Vector3.up * y, PlateR - 0.012f, 0.05f, 4, a0, a1, true);
            k.Ring(band, Vector3.up * 1.02f, PlateR - 0.014f, 0.025f, 4, a0, a1, true);
            return k.Build(parent, "Stone door", false);
        }

        /// The plate you stand on: dark stone with a ring of blue light.
        public static void Plate(Kit k, Vector3 at, float yaw = 0)
        {
            var slab = Surf.Get("slabs", "#6A6258", 1); var blue = Shapes.Glow(Shapes.Hex("#4C8CFF"));
            k.Disc(slab, at + Vector3.up * 0.01f, PlateR, 30); k.Ring(blue, at, PlateR - 0.1f, 0.03f, 30); k.Ring(blue, at, PlateR - 0.14f, 0.03f, 30, 0, 360, true);
            Lizard(k, blue, at + Vector3.up * 0.02f, Quaternion.Euler(90, yaw, 0), 1.1f);
        }

        /// The shaft the black jet goes up in, for as long as it takes: only the walls move. The plate stands at the middle, top at 0.
        IEnumerator JetShaftSteps()
        {
            entryAt = P(10, 0, 12); var k = new Kit(); JetShaft(k, P(10, -18, 12), 48, 0); yield return null; Band(k, "Jet shaft", 6, Vector3.up); yield return null;
            k = new Kit(); var dark = Shapes.Mat(Shapes.Hex("#0B0D0F"), 0.1f); foreach (float y in new[] { -8f, 23f }) k.Box(dark, P(10, y, 12), V(PlateW + 0.7f, 0.2f, PlateL + 0.7f), 0, 0.5f, true, true); k.Build(root, "Dark", false); JetPlate = MakePlate(root); JetPlate.position = P(10, 0, 12); yield return null;
            foreach (int s in new[] { -1, 1 }) { UnderLamp(10 + s * 6.5f, 5.5f, 12 + s * 7, "#CFE6FF", 17, 13); UnderLamp(10 - s * 6.5f, 1.2f, 12 + s * 7, "#7FD0FF", 9, 4); }
        }

        /// The truck lift between floors: the same room as at both ends, with only the bands on its walls going by.
        IEnumerator TruckShaftSteps()
        {
            entryAt = P(8, 0, 7); var k = new Kit(); var foot = P(8, 0, 12.2f); TruckRoom(k, foot, 0, 0); k.Build(root, "Truck lift", false); yield return null; TruckDoor = MakeShutter(root); TruckDoor.position = foot + V(0, 0, 0.04f); ShutterOpen(TruckDoor, 0);
            ShaftBand = TruckBands(root, foot, 0); BandEvery = 1.15f; bandHome = ShaftBand.localPosition; bandDir = Vector3.up; UnderLamp(8, 4.2f, 7, "#FFE3B5", 9, 8);
        }

        IEnumerator PlateShaftSteps()
        {
            entryAt = P(6, 0, 6);
            var k = new Kit(); Plate(k, P(6, 0, 6)); k.Build(root, "Plate", false);
            yield return null;
            k = new Kit(); PlateWall(k, P(6, -8, 6), 24, false, 0);
            yield return null;
            Band(k, "Drum", 2, Vector3.up);
            UnderLamp(6, 2.4f, 6, "#A9C4FF", 6, 3);
        }

        // ---------- A lizard on a wall ----------

        /// The mark that turns up all over the airport's underside: a lizard, drawn flat, facing out of the
        /// wall (local -z), size meters from nose to tail.
        public static void Lizard(Kit k, Material m, Vector3 at, Quaternion rot, float size)
        {
            Vector3 L(float x, float y) => at + rot * new Vector3(x * size, y * size, 0);
            void Bit(float x0, float y0, float x1, float y1, float w0, float w1)
            {
                var d = new Vector2(x1 - x0, y1 - y0).normalized; var s = new Vector2(-d.y, d.x);
                Vector3 a = L(x0 + s.x * w0, y0 + s.y * w0), b = L(x1 + s.x * w1, y1 + s.y * w1), c = L(x1 - s.x * w1, y1 - s.y * w1), e = L(x0 - s.x * w0, y0 - s.y * w0);
                k.Quad(m, a, b, c, e, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, e, c, b, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            // Spine: head, neck, belly, and a tail that curls round.
            Bit(0.0f, 0.48f, 0.0f, 0.40f, 0.018f, 0.052f); Bit(0.0f, 0.40f, 0.005f, 0.32f, 0.052f, 0.030f); Bit(0.005f, 0.32f, 0.02f, 0.20f, 0.030f, 0.062f); Bit(0.02f, 0.20f, 0.0f, 0.04f, 0.062f, 0.045f);
            float px = 0, py = 0.04f;
            for (int i = 1; i <= 10; i++) { float a = i * 0.42f, r = 0.17f - i * 0.004f; float x = -0.17f + Mathf.Cos(a) * r, y = 0.04f - Mathf.Sin(a) * r * 1.25f; Bit(px, py, x, y, 0.045f - (i - 1) * 0.0042f, 0.045f - i * 0.0042f); px = x; py = y; }
            // Four legs, each with three toes.
            foreach (var (hx, hy, kx, ky, fx, fy) in new[] { (0.02f, 0.27f, 0.15f, 0.33f, 0.19f, 0.44f), (0.01f, 0.27f, -0.13f, 0.22f, -0.19f, 0.31f), (0.0f, 0.08f, 0.15f, 0.06f, 0.21f, -0.05f), (0.0f, 0.08f, -0.13f, 0.12f, -0.21f, 0.06f) })
            {
                Bit(hx, hy, kx, ky, 0.022f, 0.016f); Bit(kx, ky, fx, fy, 0.016f, 0.012f);
                float dir = Mathf.Atan2(fy - ky, fx - kx);
                foreach (var o in new[] { -0.6f, 0, 0.6f }) Bit(fx, fy, fx + Mathf.Cos(dir + o) * 0.05f, fy + Mathf.Sin(dir + o) * 0.05f, 0.008f, 0.004f);
            }
        }
    }
}
