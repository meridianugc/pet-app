using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Inside an airport terminal, 72 by 48 meters, walked through in the real order. The
    /// check-in hall at the front: sliding doors, self check-in kiosks, a long run of airline
    /// desks with agents and the bag belt, big departures boards. Then security across the
    /// middle: three lanes with stanchions, bins, the x-ray belt and walk-through scanners,
    /// and the passport booths beside them. Airside at the back: duty free, the food court,
    /// a coffee bar, a bar, the First Class lounge behind glass, rows of gate seating, six gate
    /// podiums, and the jet bridge doors in a wall of windows with real planes outside.
    /// The same building serves Maple International and the airports abroad (in their colors
    /// and languages).
    public partial class Workplace
    {
        public const float AirHallW = 72, AirHallD = 48, AirSecZ = 21;

        public class AirStyle
        {
            public string Name, Code, Floor = "#D9D6CF", Accent = "#1C2A44", Accent2 = "#2D6CDF", Wall = "#E6E8EC";
            public string Departures = "DEPARTURES", Arrivals = "ARRIVALS", Gates = "GATES", Security = "SECURITY", Passport = "PASSPORT CONTROL", Baggage = "BAGGAGE CLAIM", Exit = "EXIT";
            public string Coffee = "Daily Grind", Food = "Gate Grill", Bar = "Runway Bar", Duty = "Duty Free", Lounge = "Maple Club";
            public string[] Airlines = { "MAPLE AIR", "AURELIA", "NORDVIND" };
            public string[] AirlineColors = { "#C8372D", "#0F6E66", "#1D3F8A" };
            public Jet.Livery OutsideA = Jet.MapleAir, OutsideB = Jet.AureliaAir;
        }

        public static AirStyle NextAir;
        public AirStyle Air { get; private set; }
        public Thing CheckIn, Kiosk, Security, BackToCheckIn, Passport, BagClaim, DutyFree, GateFood, CoffeeBar, AirBar, AirLounge, AirExit, ArriveDoor;
        public readonly List<Thing> GatePods = new List<Thing>();
        public readonly List<Text> Boards = new List<Text>();
        /// Where the security-to-gates part starts from (it sits further back in the great hall).
        public Vector3 S { get; private set; }
        public float SecurityZ => S.z + AirSecZ;                        // world
        public Vector3 AirsideIn => S + V(36, 0, AirSecZ + 2.5f);      // just past security
        public Vector3 LandsideIn => S + V(36, 0, AirSecZ - 2.5f);     // just before security
        public Vector3 GateDoor(int i) => S + V(GateX(i) + 2.4f, 0, AirHallD - 1.4f);
        public Vector3 BagIn => S + V(62, 0, 16.5f);                    // through passport control
        public static float GateX(int i) => 7 + i * 12;
        public Rect AirBounds => new Rect(O.x - 2, O.z - 2, W + 4, D + 4);

        void Terminal()
        {
            Air = NextAir ?? new AirStyle { Name = "MAPLE INTERNATIONAL", Code = "MPL" };
            var floor = Look.Tile(Air.Floor, "#BDB9B0", 0.5f);
            var wall = Look.Paint(Air.Wall);
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
            var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f);
            var glassM = Shapes.Mat(Shapes.Hex("#9CC3DA"), 0.95f);
            var accent = Shapes.Mat(Shapes.Hex(Air.Accent), 0.4f);
            var accent2 = Shapes.Mat(Shapes.Hex(Air.Accent2), 0.4f);
            var belt = Shapes.Mat(Shapes.Hex("#24272D"), 0.3f);
            var k = new Kit();

            Shapes.Box(root, P(AirHallW / 2, -0.26f, AirHallD / 2), V(AirHallW + 1.2f, 0.5f, AirHallD + 1.2f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x, O.z, AirHallW, AirHallD), 0f, floor, "Floor");
            // A contrasting stripe that leads you from the doors to security.
            k.Box(accent2, P(36, 0.006f, 10), V(2.2f, 0.01f, 20), 0, 0.5f);
            // Walls: glass front with a stone base, solid sides, a wall of windows at the back.
            k.Box(wall, P(-0.2f, 2.6f, AirHallD / 2), V(0.4f, 5.2f, AirHallD + 0.4f), 0, 0.5f);
            k.Box(wall, P(AirHallW + 0.2f, 2.6f, AirHallD / 2), V(0.4f, 5.2f, AirHallD + 0.4f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#9A958C"), 0.3f), P(AirHallW / 2, 0.3f, -0.15f), V(AirHallW, 0.6f, 0.3f), 0, 0.5f);
            k.Box(glassM, P(AirHallW / 2, 1.9f, -0.1f), V(AirHallW, 2.6f, 0.06f), 0, 0.05f);
            for (float x = 0; x <= AirHallW; x += 4) k.Box(steel, P(x, 1.9f, -0.12f), V(0.12f, 2.6f, 0.14f), 0, 0.5f);
            // ----- The front: doors in, the way out.
            var door = Group("Front doors", V(36, 0, 0.2f));
            Shapes.Box(door.transform, V(0, 1.3f, 0), V(4.0f, 2.6f, 0.1f), Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f), "Sliding doors");
            Shapes.RoundedBox(door.transform, V(0, 2.85f, 0), V(1.4f, 0.3f, 0.06f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Exit sign", false, 0.02f);
            AirExit = MakeThing(door, "airexit", "Doors to the curb", V(36, 0, 1.4f), 180);
            Exit = AirExit;
            Sign(P(36, 4.3f, 0.4f), 0, Air.Name, Air.Accent, 14, 1.2f);
            // Arrivals doors at the east end (where you come out after baggage claim).
            var adoor = Group("Arrivals doors", V(64, 0, 0.2f));
            Shapes.Box(adoor.transform, V(0, 1.3f, 0), V(3.6f, 2.6f, 0.1f), Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f), "Sliding doors");
            ArriveDoor = MakeThing(adoor, "arrivedoor", Air.Exit, V(64, 0, 1.4f), 180);

            // ----- Check-in: kiosks, desks, the belt behind, boards over it all.
            for (int i = 0; i < 6; i++)
            {
                var kp = P(9 + i * 1.6f, 0, 5.2f);
                k.Block(dark, kp, V(0.9f, 1.2f, 0.5f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#7FD1FF")), kp + V(0, 1.25f, -0.1f), V(0.7f, 0.5f, 0.05f), -12, 0.5f);
                Grid.Block(HouseGrid.ToCell(kp));
            }
            var kioskG = Group("Kiosks", V(13, 0, 5.2f));
            var kb = kioskG.AddComponent<BoxCollider>(); kb.center = V(0, 0.8f, 0); kb.size = V(9.6f, 1.6f, 0.8f);
            Kiosk = MakeThing(kioskG, "kiosk", "Self check-in", V(13, 0, 4.0f), 0);
            Sign(P(13, 2.8f, 5.6f), 180, "SELF CHECK-IN", Air.Accent2, 4.2f, 0.6f);
            for (int a = 0; a < Air.Airlines.Length; a++)
            {
                float x0 = 20 + a * 12;
                var col = Shapes.Mat(Shapes.Hex(Air.AirlineColors[a]), 0.45f);
                for (int d = 0; d < 4; d++)
                {
                    var dp = P(x0 + d * 2.6f + 1.3f, 0, 10);
                    k.Block(Shapes.Mat(Shapes.Hex("#E9E6DF"), 0.4f), dp, V(2.2f, 1.05f, 0.8f), 0, 0.5f);
                    k.Box(col, dp + V(0, 0.6f, -0.41f), V(2.2f, 0.5f, 0.03f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#E8F1FF")), dp + V(0, 2.1f, 0.3f), V(1.4f, 0.5f, 0.06f), 0, 0.5f);   // desk screen
                    k.Box(dark, dp + V(0, 1.4f, 0.3f), V(0.08f, 0.9f, 0.08f), 0, 0.5f);
                    if (d % 2 == 0) Person("agent" + a + d, "Agent", d == 0 ? "Suit_Female" : "Suit_Male", 1 + (a + d) % 4, (a * 3 + d) % 6, 1, 1, V(x0 + d * 2.6f + 1.3f, 0, 11.1f), 180, false);
                }
                Sign(P(x0 + 5.2f, 3.3f, 11.6f), 180, Air.Airlines[a], Air.AirlineColors[a], 8.6f, 0.9f);
                // Queue lines for each airline.
                for (int q = 0; q < 6; q++) k.Cyl(steel, P(x0 + 0.6f + q * 1.8f, 0, 7.4f), 0.05f, 1.0f, 8);
                k.Box(col, P(x0 + 5.1f, 0.95f, 7.4f), V(9.2f, 0.06f, 0.03f), 0, 0.5f);
            }
            for (int i = 0; i < 12 * Air.Airlines.Length; i++) Grid.Block(HouseGrid.ToCell(P(20 + i, 0, 10)));
            k.Box(belt, P(38, 0.35f, 12.4f), V(36, 0.7f, 1.0f), 0, 0.5f);   // the bag belt behind the desks
            k.Box(dark, P(56.6f, 1.2f, 12.4f), V(1.6f, 2.4f, 1.4f), 0, 0.5f);
            var deskG = Group("Check-in desks", V(38, 0, 10));
            var db = deskG.AddComponent<BoxCollider>(); db.center = V(0, 0.6f, 0); db.size = V(36, 1.2f, 1.0f);
            CheckIn = MakeThing(deskG, "checkin", "Check-in desks", V(38, 0, 8.6f), 0);
            for (int x = 20; x < 56; x++) { Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + 11)); Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + 12)); }
            // Departures boards hanging over the hall.
            Board(P(28, 4.0f, 15.2f), 180, Air.Departures, 10, 3.2f);
            Board(P(46, 4.0f, 15.2f), 180, Air.Arrivals, 10, 3.2f);
            // Benches, plants and a few travelers with their suitcases.
            for (int i = 0; i < 4; i++) Bench(k, P(4 + i * 3.2f, 0, 14.5f), 0, dark);
            Plant(k, P(2, 0, 2)); Plant(k, P(70, 0, 2)); Plant(k, P(2, 0, 19)); Plant(k, P(70, 0, 19));

            // Baggage claim carousel on the landside east, past passport control.
            k.Block(Shapes.Mat(Shapes.Hex("#C9CED6"), 0.5f), P(64, 0, 9), V(9, 0.6f, 4.2f), 0, 0.5f);
            k.Box(belt, P(64, 0.66f, 9), V(9.6f, 0.06f, 4.8f), 0, 0.5f);
            var rngBag = new System.Random(5);
            string[] bagCols = { "#2B2B33", "#7A1F24", "#1F3E6B", "#5E4B8B", "#3B5D3A", "#C98F5E", "#E0A32E" };
            for (int i = 0; i < 14; i++)
            {
                float t = i / 14f * Mathf.PI * 2;
                k.Block(Shapes.Mat(Shapes.Hex(bagCols[i % bagCols.Length]), 0.4f), P(64 + Mathf.Cos(t) * 4.5f, 0.7f, 9 + Mathf.Sin(t) * 2.2f), V(0.7f, 0.4f, 0.5f), rngBag.Next(0, 90), 0.5f);
            }
            for (int x = 59; x < 69; x++) for (int z = 6; z < 12; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            var bcG = Group("Baggage claim", V(64, 0, 9));
            var bcb = bcG.AddComponent<BoxCollider>(); bcb.center = V(0, 0.4f, 0); bcb.size = V(9.6f, 0.8f, 4.8f);
            BagClaim = MakeThing(bcG, "bagclaim", Air.Baggage, V(64, 0, 5.6f), 0);
            Sign(P(64, 3.0f, 12.4f), 180, Air.Baggage + "  ·  1", Air.Accent2, 6, 0.7f);

            // A few people in the check-in lines.
            for (int i = 0; i < 4; i++)
                Person("liner" + i, "Traveler", new[] { "Casual_Male", "Casual3_Female", "Casual2_Male", "Casual2_Female" }[i], 1 + i % 4, i * 2 % 6, i * 3 % 8, i % 5, V(22 + i * 11.5f, 0, 7.8f), 0, false);

            AirBack(k);
            k.Build(root, "Terminal parts", true, true);
            // Bright, even light for a big hall.
            foreach (var p in new[] { V(12, 4.8f, 8), V(36, 4.8f, 8), V(60, 4.8f, 8), V(20, 4.8f, 28), V(52, 4.8f, 28), V(14, 4.8f, 40), V(36, 4.8f, 40), V(58, 4.8f, 40) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p;
                l.type = LightType.Point; l.range = 20; l.intensity = 1.0f; l.color = Shapes.Hex("#F4F8FF"); l.shadows = LightShadows.None;
            }
        }

        /// Security across the hall, passport control, and everything past them: shops, the lounge, the
        /// gates and the windows onto the apron. Every terminal has the same one (Maple's is further back).
        void AirBack(Kit k)
        {
            S = O;
            var wall = Look.Paint(Air.Wall);
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
            var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f);
            var glassM = Shapes.Mat(Shapes.Hex("#9CC3DA"), 0.95f);
            var accent = Shapes.Mat(Shapes.Hex(Air.Accent), 0.4f);
            var accent2 = Shapes.Mat(Shapes.Hex(Air.Accent2), 0.4f);
            var carpet = Look.Carpet("#3B4A63");
            var belt = Shapes.Mat(Shapes.Hex("#24272D"), 0.3f);
            Look.Ground(root, new Rect(O.x + 1, O.z + 33, AirHallW - 2, 14), 0.004f, carpet, "Gate carpet");
            k.Box(wall, P(AirHallW / 2, 0.5f, AirHallD + 0.15f), V(AirHallW + 0.4f, 1.0f, 0.3f), 0, 0.5f);
            windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            for (float x = 0; x <= AirHallW; x += 3) k.Box(steel, P(x, 3.0f, AirHallD + 0.1f), V(0.14f, 4.0f, 0.18f), 0, 0.5f);
            k.Box(steel, P(AirHallW / 2, 5.05f, AirHallD + 0.1f), V(AirHallW + 0.4f, 0.12f, 0.24f), 0, 0.5f);
            // Outside the back windows: the apron with two jets nosed in and a baggage tug.
            Look.Ground(root, new Rect(O.x - 20, O.z + AirHallD + 0.4f, AirHallW + 40, 70), -0.02f, Shapes.Mat(Shapes.Hex("#B9B6AE"), 0.15f), "Apron");
            Jet.Build(root, Air.OutsideA, P(GateX(1) + 2.4f, 0, AirHallD + 21f), 180);
            Jet.Build(root, Air.OutsideB, P(GateX(4) + 2.4f, 0, AirHallD + 21f), 180);

            // ----- Security across the middle: a wall of panels with three lanes through it.
            float sz = AirSecZ;
            k.Box(Shapes.Mat(Shapes.Hex("#CBD0D6"), 0.4f), P(12, 1.2f, sz), V(24, 2.4f, 0.2f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#CBD0D6"), 0.4f), P(60, 1.2f, sz), V(24, 2.4f, 0.2f), 0, 0.5f);
            WallX((int)sz + 1, 0, 24); WallX((int)sz + 1, 48, (int)AirHallW);
            for (int i = 0; i < 3; i++)
            {
                float lx = 26 + i * 8;
                // The x-ray: belt in, a tunnel, belt out, bins stacked at the front.
                k.Box(belt, P(lx - 2.0f, 0.42f, sz), V(0.8f, 0.84f, 5.0f), 0, 0.5f);
                k.Block(Shapes.Mat(Shapes.Hex("#DCDFE4"), 0.4f), P(lx - 2.0f, 0, sz), V(1.3f, 1.8f, 1.8f), 0, 0.5f);
                k.Box(dark, P(lx - 2.0f, 0.9f, sz - 0.92f), V(0.7f, 0.5f, 0.03f), 0, 0.5f);
                for (int b = 0; b < 4; b++) k.Box(Shapes.Mat(Shapes.Hex("#6E7681"), 0.3f), P(lx - 2.0f, 0.9f + b * 0.09f, sz - 3.2f), V(0.6f, 0.08f, 0.45f), 0, 0.5f);
                // Walk-through scanner arch.
                k.Block(Shapes.Mat(Shapes.Hex("#EEF0F3"), 0.4f), P(lx - 0.6f, 0, sz), V(0.25f, 2.2f, 0.7f), 0, 0.5f);
                k.Block(Shapes.Mat(Shapes.Hex("#EEF0F3"), 0.4f), P(lx + 0.6f, 0, sz), V(0.25f, 2.2f, 0.7f), 0, 0.5f);
                k.Box(Shapes.Mat(Shapes.Hex("#EEF0F3"), 0.4f), P(lx, 2.3f, sz), V(1.45f, 0.25f, 0.7f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), P(lx, 2.3f, sz - 0.36f), V(0.4f, 0.1f, 0.03f), 0, 0.5f);
                // Stanchion zig-zag in front.
                for (int q = 0; q < 4; q++) { k.Cyl(steel, P(lx - 1.4f, 0, sz - 1.5f - q * 1.1f), 0.05f, 1.0f, 8); k.Cyl(steel, P(lx + 1.4f, 0, sz - 1.5f - q * 1.1f), 0.05f, 1.0f, 8); }
                k.Box(accent, P(lx - 1.4f, 0.95f, sz - 3.1f), V(0.04f, 0.06f, 3.3f), 0, 0.5f);
                k.Box(accent, P(lx + 1.4f, 0.95f, sz - 3.1f), V(0.04f, 0.06f, 3.3f), 0, 0.5f);
                Person("tsa" + i, "Officer", i % 2 == 0 ? "Worker_Female" : "Casual2_Male", 1 + i, i * 2, 7, 2, V(lx + 1.3f, 0, sz + 1.2f), 200, false);
                for (int c = -2; c <= 2; c++) Grid.Block(new Vector2Int((int)(O.x + lx) + c, (int)(O.z + sz)));
            }
            var secG = Group("Security", V(34, 0, sz));
            var sb = secG.AddComponent<BoxCollider>(); sb.center = V(0, 1.1f, 0); sb.size = V(20, 2.2f, 1.2f);
            Security = MakeThing(secG, "security", Air.Security, V(34, 0, sz - 2.2f), 0);
            Sign(P(34, 3.4f, sz - 0.2f), 180, Air.Security + "  ·  " + Air.Gates + (Id == "greathall" ? "  A  B  C" : " A1-A6"), Air.Accent, 10, 0.8f);
            var backG = Group("Back to check-in", V(20, 0, sz + 0.2f));
            var bb = backG.AddComponent<BoxCollider>(); bb.center = V(0, 1.1f, 0); bb.size = V(3, 2.2f, 0.6f);
            Shapes.Box(backG.transform, V(0, 1.1f, 0.05f), V(2.6f, 2.2f, 0.08f), Shapes.Mat(Shapes.Hex("#2A3542"), 0.9f), "Exit door");
            BackToCheckIn = MakeThing(backG, "backcheckin", "Exit to check-in", V(20, 0, sz + 1.6f), 180);
            // Passport booths for arrivals (east side).
            for (int i = 0; i < 4; i++)
            {
                var bp = P(54 + i * 3.2f, 0, sz + 0.2f);
                k.Block(Shapes.Mat(Shapes.Hex("#D6D9DE"), 0.4f), bp, V(1.6f, 1.25f, 1.4f), 0, 0.5f);
                k.Box(glassM, bp + V(0, 1.8f, 0), V(1.6f, 1.1f, 0.05f), 0, 0.05f);
                k.Box(dark, bp + V(0, 2.4f, 0), V(1.7f, 0.12f, 1.5f), 0, 0.5f);
                Person("passport" + i, "Officer", i % 2 == 0 ? "Suit_Male" : "Suit_Female", 2 + i % 3, i, 7, 2, V(54 + i * 3.2f, 0, sz - 0.7f), 0, false);
            }
            var ppG = Group("Passport control", V(59, 0, sz));
            var pb = ppG.AddComponent<BoxCollider>(); pb.center = V(0, 1.1f, 0); pb.size = V(13, 2.2f, 1.6f);
            Passport = MakeThing(ppG, "passport", Air.Passport, V(59, 0, sz + 2.2f), 180);
            Sign(P(59, 3.4f, sz + 0.5f), 0, Air.Passport + "  ·  " + Air.Arrivals, Air.Accent2, 10, 0.8f);
            if (Id == "greathall") HomeSide(k); else AirGates(k);
        }

        /// Maple's side past security: no gates here. The train to every concourse goes down through the
        /// middle of the floor, and the footbridge to Concourse A leaves from the windows.
        void HomeSide(Kit k)
        {
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f); var green = Shapes.Mat(Shapes.Hex("#1F6B45"), 0.4f); var glow = Shapes.Glow(Shapes.Hex("#FFF3DC")); var wood = Look.Wood("#B98A5E", 1);
            StairWell(k, P(36, 0, 29), Vector3.forward, "TRAIN  ·  GATES  A  B  C", "#1C2A44");
            // The bridge doors in a green portal.
            k.Box(green, P(13, 1.9f, 47.6f), V(6.4f, 3.8f, 0.7f), 0, 0.5f); k.Box(dark, P(13, 1.4f, 47.22f), V(4.4f, 2.8f, 0.1f), 0, 0.5f); k.Box(steel, P(13, 1.4f, 47.15f), V(0.08f, 2.8f, 0.08f), 0, 0.5f); k.Box(glow, P(13, 2.95f, 47.2f), V(4.6f, 0.12f, 0.08f), 0, 0.5f);
            Sign(P(13, 4.4f, 47.2f), 180, "WALKING BRIDGE  ·  GATES A", "#1F6B45", 7, 0.9f);
            for (int i = 0; i < 9; i++) k.Box(green, P(13 + Mathf.Sin(i * 0.5f) * 0.4f, 0.008f, 26 + i * 2.3f), V(0.7f, 0.01f, 1.4f), Mathf.Cos(i * 0.5f) * 8, 0.5f);       // follow the green line
            var g = Group("Bridge doors", V(13, 0, 47.3f)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.5f, 0); b.size = V(5, 3, 0.8f);
            BridgeDoorA = MakeThing(g, "airbridgeA", "Walking bridge to Concourse A", V(13, 0, 45.8f), 0);
            Shop(k, "coffee", 46, 58.4f, 40.6f, 1); Shop(k, "maple", 58.8f, 71, 40.6f, 1);
            // Seats at the windows, and planters round the train.
            for (int i = 0; i < 3; i++) { float x = 23 + i * 7; if (i == 2) x = 41.5f; k.Block(dark, P(x, 0, 45), V(4, 0.42f, 0.7f), 0, 0.5f); k.Box(wood, P(x, 0.46f, 45), V(4.1f, 0.08f, 0.8f), 0, 0.5f); for (int q = -2; q < 2; q++) Grid.Block(HouseGrid.ToCell(P(x + q + 0.5f, 0, 45))); }
            foreach (var (x, z) in new[] { (32.2f, 28.5f), (39.8f, 28.5f), (32.2f, 38.5f), (39.8f, 38.5f), (4f, 28f), (4f, 38f), (66f, 28f), (52f, 28f) }) { Planter(k, P(x, 0, z), 0.9f); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
        }

        void AirGates(Kit k)
        {
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
            var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f);
            var glassM = Shapes.Mat(Shapes.Hex("#9CC3DA"), 0.95f);
            var accent = Shapes.Mat(Shapes.Hex(Air.Accent), 0.4f);
            var accent2 = Shapes.Mat(Shapes.Hex(Air.Accent2), 0.4f);
            // ----- Airside: shops and food in an island, the lounge behind glass, gates at the back.
            ShopUnit(k, 16, 30, Air.Duty, "#7C3AED", out DutyFree, "dutyfree");
            ShopUnit(k, 34, 46, Air.Food, "#D9443A", out GateFood, "food");
            ShopUnit(k, 50, 56, Air.Coffee, "#7A4E33", out CoffeeBar, "coffee");
            ShopUnit(k, 60, 70, Air.Bar, "#1F8A8A", out AirBar, "bar");
            // Food court tables.
            for (int i = 0; i < 4; i++) { var tp = P(35.5f + i * 3, 0, 33); k.Cyl(steel, tp, 0.06f, 0.72f, 8); k.Cyl(Shapes.Mat(Shapes.Hex("#F2EFE8"), 0.4f), tp + V(0, 0.72f, 0), 0.5f, 0.04f, 14); }
            // The lounge: a glass box in the west corner with a desk and armchairs.
            k.Box(glassM, P(12.1f, 1.5f, 28), V(0.08f, 3.0f, 8), 0, 0.05f);
            k.Box(glassM, P(6, 1.5f, 32.1f), V(12, 3.0f, 0.08f), 0, 0.05f);
            Look.Ground(root, new Rect(O.x + 0.2f, O.z + 24, 12, 8), 0.005f, Look.Carpet("#5B2333"), "Lounge carpet");
            for (int i = 0; i < 4; i++) { k.Block(Shapes.Mat(Shapes.Hex("#E9DCC7"), 0.2f), P(2.5f + i * 2.4f, 0, 30), V(1.0f, 0.5f, 0.9f), 0, 0.5f); k.Block(Shapes.Mat(Shapes.Hex("#E9DCC7"), 0.2f), P(2.5f + i * 2.4f, 0.5f, 30.4f), V(1.0f, 0.5f, 0.2f), 0, 0.5f); }
            WallZ(12, 24, 32, 26); WallX(32, 0, 12);
            var lounge = Group("Lounge desk", V(13.4f, 0, 26));
            Shapes.Box(lounge.transform, V(0, 0.55f, 0), V(0.8f, 1.1f, 2.2f), Shapes.Mat(Shapes.Hex("#3A2A20"), 0.5f), "Desk");
            AirLounge = MakeThing(lounge, "lounge", Air.Lounge + " lounge", V(14.6f, 0, 26), 270);
            Sign(P(6, 3.4f, 32.3f), 0, Air.Lounge.ToUpper(), "#5B2333", 5, 0.7f);
            Person("loungeagent", "Host", "Suit_Female", 2, 3, 1, 1, V(12.8f, 0, 26.3f), 90, false);
            // Gate seating, podiums and the jet bridge doors.
            for (int g = 0; g < 6; g++)
            {
                float gx = GateX(g);
                for (int row = 0; row < 3; row++)
                    for (int s = 0; s < 4; s++)
                    {
                        var sp = P(gx - 2.4f + s * 1.3f, 0, 36.5f + row * 1.8f);
                        k.Block(dark, sp, V(1.1f, 0.45f, 0.6f), 0, 0.5f);
                        k.Block(accent2, sp + V(0, 0.45f, 0.26f), V(1.1f, 0.5f, 0.08f), 0, 0.5f);
                    }
                for (int x = -3; x < 3; x++) for (int row = 0; row < 3; row++) Grid.Block(HouseGrid.ToCell(P(gx + x, 0, 36.5f + row * 1.8f)));
                var pod = Group("Gate " + (g + 1), V(gx + 2.4f, 0, 43.2f));
                Shapes.Box(pod.transform, V(0, 0.55f, 0), V(1.6f, 1.1f, 0.7f), accent, "Podium");
                Shapes.Box(pod.transform, V(0, 1.7f, 0.3f), V(1.4f, 0.8f, 0.06f), Shapes.Glow(Shapes.Hex("#E8F1FF")), "Gate screen");
                GatePods.Add(MakeThing(pod, "gate" + g, "Gate A" + (g + 1), V(gx + 2.4f, 0, 42.0f), 0));
                Sign(P(gx + 2.4f, 4.0f, AirHallD - 0.3f), 180, "A" + (g + 1), Air.Accent, 2.0f, 1.0f);
                k.Box(Shapes.Mat(Shapes.Hex("#5B6573"), 0.5f), P(gx + 2.4f, 1.2f, AirHallD - 0.05f), V(2.0f, 2.4f, 0.12f), 0, 0.5f);
                Grid.Block(HouseGrid.ToCell(P(gx + 2.4f, 0, 43.2f)));
                if (g % 2 == 0)
                    for (int s = 0; s < 3; s++)
                        Person("traveler" + g + s, "Traveler", new[] { "Casual2_Female", "Casual_Male", "Casual3_Female", "OldClassy_Female", "Casual2_Male", "Suit_Male" }[(g + s) % 6], 1 + (g + s) % 4, (g * 2 + s) % 6, (g + s * 3) % 8, (g + s) % 5, V(gx - 2.4f + s * 1.3f + (s == 2 ? 1.3f : 0), 0, 36.5f + (s % 2) * 1.8f), 180, true);
            }
            Board(P(36, 4.2f, 34.6f), 0, Air.Departures, 12, 3.4f);
        }

        void Sign(Vector3 at, float yaw, string text, string color, float w, float h) => Town.Sign(at, yaw, text, color, w, h, root);

        void ShopUnit(Kit k, float x0, float x1, string name, string color, out Thing thing, string id)
        {
            var col = Shapes.Mat(Shapes.Hex(color), 0.45f);
            var top = Shapes.Mat(Shapes.Hex("#F2EFE8"), 0.5f);
            float z0 = 25, z1 = 30.5f;
            k.Block(Shapes.Mat(Shapes.Hex("#E3E0DA"), 0.3f), P((x0 + x1) / 2, 0, z1 - 0.2f), V(x1 - x0, 3.2f, 0.3f), 0, 0.5f);
            k.Block(col, P((x0 + x1) / 2, 0, z0 + 1.2f), V(x1 - x0 - 1, 1.05f, 0.8f), 0, 0.5f);
            k.Box(top, P((x0 + x1) / 2, 1.08f, z0 + 1.2f), V(x1 - x0 - 0.8f, 0.06f, 0.95f), 0, 0.5f);
            // Shelves of goods along the back.
            var rng = new System.Random((int)x0);
            for (float x = x0 + 0.8f; x < x1 - 0.8f; x += 0.5f)
                for (int s = 0; s < 3; s++)
                    k.Block(Shapes.Mat(Shapes.Hex(new[] { "#E5484D", "#F2C94C", "#3DDC97", "#4F7CC7", "#B05CC8", "#F4F1EA", "#7A4E33" }[rng.Next(7)]), 0.5f), P(x, 0.5f + s * 0.7f, z1 - 0.7f), V(0.4f, 0.4f, 0.4f), 0, 0.5f);
            Sign(P((x0 + x1) / 2, 2.9f, z1 - 0.45f), 180, name.ToUpper(), color, Mathf.Min(x1 - x0 - 1, 7), 0.6f);
            for (int x = (int)x0; x < (int)x1; x++) for (int z = (int)z0 + 1; z < (int)z1 + 1; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            var g = Group(name, V((x0 + x1) / 2, 0, z0 + 1.2f));
            var bx = g.AddComponent<BoxCollider>(); bx.center = V(0, 0.6f, 0); bx.size = V(x1 - x0 - 1, 1.2f, 0.9f);
            thing = MakeThing(g, id, name, V((x0 + x1) / 2, 0, z0 - 0.3f), 0);
            Person(id + "clerk", "Clerk", "Worker_Female", (int)x0 % 4 + 1, (int)x0 % 6, 3, 2, V((x0 + x1) / 2 + 0.6f, 0, z0 + 2.2f), 180, false);
        }

        void Board(Vector3 at, float yaw, string title, float w, float h)
        {
            var g = new GameObject("Board " + title);
            g.transform.SetParent(root, false);
            g.transform.position = at;
            g.transform.rotation = Quaternion.Euler(0, yaw + 180, 0);
            Shapes.Box(g.transform, V(0, 0, 0.06f), V(w + 0.3f, h + 0.3f, 0.12f), Shapes.Mat(Shapes.Hex("#15181D"), 0.5f), "Board frame");
            Shapes.Box(g.transform, V(0, 0, 0.0f), V(w, h, 0.02f), Shapes.Glow(Shapes.Hex("#0B1A2E")), "Board screen");
            var cgo = new GameObject("Text", typeof(RectTransform));
            cgo.transform.SetParent(g.transform, false);
            var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(w * 100, h * 100); rt.localScale = Vector3.one * 0.01f; rt.localPosition = V(0, 0, -0.02f);
            var head = Ui.Label("Title", rt, title, 30, Shapes.Hex("#F2C230"), true, TextAnchor.UpperLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -6), new Vector2(w * 100 - 28, 40));
            var body = Ui.Label("Rows", rt, "", 21, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(body.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -48), new Vector2(w * 100 - 28, h * 100 - 54));
            body.font = Font.CreateDynamicFontFromOSFont(new[] { "Menlo", "Courier New", "Courier" }, 21) ?? body.font;
            body.horizontalOverflow = HorizontalWrapMode.Overflow; body.verticalOverflow = VerticalWrapMode.Truncate;
            Boards.Add(body);
        }

        static void Bench(Kit k, Vector3 at, float yaw, Material m)
        {
            k.Block(m, at, V(2.6f, 0.45f, 0.6f), yaw, 0.5f);
            k.Block(m, at + V(0, 0.45f, 0.26f), V(2.6f, 0.45f, 0.08f), yaw, 0.5f);
        }

        static void Plant(Kit k, Vector3 at)
        {
            k.Cyl(Shapes.Mat(Shapes.Hex("#E9E6DF"), 0.4f), at, 0.45f, 0.7f, 12, true, 0.5f, 0.55f);
            k.Dome(Shapes.Mat(Shapes.Hex("#3E7D3A"), 0.1f), at + V(0, 0.7f, 0), 0.75f, 1.6f, 10, 4);
        }

        // ---------- The plane's cabin ----------

        public const float CabinW = 6, CabinD = 36;
        public readonly List<Thing> Seats = new List<Thing>();
        public Thing Galley, Lav, CabinDoor;
        public Material CabinWindows { get; private set; }
        public Vector3 CabinIn => P(CabinW / 2 - 1.0f, 0, CabinD - 3.0f);

        /// A single-aisle cabin: First up front (2+2 big seats), then Economy rows of 3+3,
        /// overhead bins, window shades, the galley and a lavatory, the boarding door.
        void Cabin()
        {
            var floorM = Look.Carpet("#3B4A63");
            var wallM = Shapes.Mat(Shapes.Hex("#ECEDEF"), 0.4f);
            var seatM = Shapes.Mat(Shapes.Hex("#24324F"), 0.3f);
            var firstM = Shapes.Mat(Shapes.Hex("#5B2333"), 0.3f);
            var headM = Shapes.Mat(Shapes.Hex("#E9E4D8"), 0.3f);
            var bin = Shapes.Mat(Shapes.Hex("#F4F5F7"), 0.5f);
            var k = new Kit();
            Shapes.Box(root, P(CabinW / 2, -0.26f, CabinD / 2), V(CabinW + 1, 0.5f, CabinD + 1), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.3f), "Slab");
            Look.Ground(root, new Rect(O.x, O.z, CabinW, CabinD), 0f, floorM, "Cabin floor");
            // Curved walls: lower sidewall, window band, then bins leaning in.
            CabinWindows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            foreach (var s in new[] { 0f, CabinW })
            {
                float inward = s == 0 ? 1 : -1;
                k.Box(wallM, P(s, 0.6f, CabinD / 2), V(0.3f, 1.2f, CabinD), 0, 0.5f);
                k.Box(wallM, P(s + inward * 0.05f, 1.55f, CabinD / 2), V(0.25f, 0.7f, CabinD), 0, 0.5f);
                for (float z = 1.6f; z < CabinD - 3; z += 0.86f)
                    k.Box(CabinWindows, P(s + inward * 0.19f, 1.5f, z), V(0.03f, 0.36f, 0.26f), 0, 0.5f);
                k.Box(bin, P(s + inward * 0.45f, 2.15f, CabinD / 2 - 1.5f), V(0.9f, 0.5f, CabinD - 3), 0, 0.5f);
                for (float z = 1.0f; z < CabinD - 3; z += 1.7f) k.Box(Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.5f), P(s + inward * 0.9f, 2.1f, z), V(0.02f, 0.4f, 0.02f), 0, 0.5f);
            }
            WallZ(1, 0, (int)CabinD); WallZ((int)CabinW - 1, 0, (int)CabinD);
            // Seats: rows facing +Z (the nose). First class rows 1-3, then Economy.
            int row = 0;
            for (float z = CabinD - 7.5f; z > 1.2f; row++)
            {
                bool first = row < 3;
                float pitch = first ? 1.5f : 0.86f;
                float[] xs = first ? new[] { 0.9f, 1.8f, 4.2f, 5.1f } : new[] { 0.75f, 1.3f, 1.85f, 4.15f, 4.7f, 5.25f };
                for (int s = 0; s < xs.Length; s++)
                {
                    var sp = P(xs[s], 0, z);
                    float wide = first ? 0.8f : 0.5f;
                    k.Block(first ? firstM : seatM, sp + V(0, 0.2f, 0), V(wide, 0.28f, 0.55f), 0, 0.5f);
                    k.Block(first ? firstM : seatM, sp + V(0, 0.2f, -0.3f), V(wide, 0.95f, 0.12f), -8, 0.5f);
                    k.Box(headM, sp + V(0, 1.05f, -0.34f), V(wide * 0.8f, 0.18f, 0.03f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#1E3A5C")), sp + V(0, 0.85f, -0.38f), V(wide * 0.6f, 0.28f, 0.02f), 0, 0.5f);   // seatback screen
                    Grid.Block(HouseGrid.ToCell(sp));
                    string label = (row + 1) + "ABCDEF".Substring(first ? new[] { 0, 2, 3, 5 }[s] : s, 1);
                    var g = Group("Seat " + label, new Vector3(xs[s], 0, z));
                    var bx = g.AddComponent<BoxCollider>(); bx.center = V(0, 0.6f, 0); bx.size = V(wide, 1.2f, 0.7f);
                    var t = MakeThing(g, "seat" + label, "Seat " + label, V(xs[s] < 3 ? 2.6f : 3.4f, 0, z), xs[s] < 3 ? 270 : 90);
                    t.Seat = sp + V(0, 0, -0.05f); t.SeatYaw = 0; t.SeatHeight = 0.42f;
                    Seats.Add(t);
                    // Most seats taken.
                    if ((row * 7 + s * 3) % 7 == 0 && row < 22 && !(row == 1 && s == 0) && !(row == 5 && s == 2))
                        Person("pax" + label, "Passenger", new[] { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald" }[(row + s) % 8], 1 + (row + s) % 4, (row * 3 + s) % 6, (row + s * 2) % 8, (row + s) % 5, V(xs[s], 0, z), 0, true, 0.42f);
                }
                z -= pitch;
            }
            // Galley and lav at the front, the door on the left.
            k.Block(Shapes.Mat(Shapes.Hex("#D9DCE1"), 0.6f), P(CabinW / 2, 0, CabinD - 1.0f), V(CabinW - 0.6f, 1.05f, 1.2f), 0, 0.5f);
            k.Block(Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.6f), P(CabinW / 2, 1.05f, CabinD - 0.9f), V(CabinW - 0.6f, 1.2f, 0.8f), 0, 0.5f);
            for (int x = 1; x < (int)CabinW - 1; x++) Grid.Block(new Vector2Int((int)O.x + x, (int)(O.z + CabinD - 1)));
            var galley = Group("Galley", V(CabinW / 2 + 1.2f, 0, CabinD - 1.2f));
            Galley = MakeThing(galley, "galley", "Galley", V(CabinW / 2 + 1.2f, 0, CabinD - 2.4f), 0);
            var lav = Group("Lavatory", V(5.4f, 0, CabinD - 3.2f));
            Shapes.Box(lav.transform, V(0, 1.1f, 0), V(1.0f, 2.2f, 1.2f), Shapes.Mat(Shapes.Hex("#E4E6EA"), 0.5f), "Lav");
            Shapes.Box(lav.transform, V(-0.51f, 1.9f, 0), V(0.02f, 0.18f, 0.3f), Shapes.Glow(Shapes.Hex("#3DDC97")), "Vacant");
            Lav = MakeThing(lav, "lav", "Lavatory", V(4.4f, 0, CabinD - 3.2f), 90);
            Grid.Block(HouseGrid.ToCell(P(5.4f, 0, CabinD - 3.2f)));
            var cd = Group("Cabin door", V(0.1f, 0, CabinD - 3.0f));
            Shapes.Box(cd.transform, V(0, 1.0f, 0), V(0.1f, 2.0f, 0.9f), Shapes.Mat(Shapes.Hex("#C9CDD3"), 0.6f), "Door");
            CabinDoor = MakeThing(cd, "cabindoor", "Cabin door", V(1.0f, 0, CabinD - 3.0f), 270);
            Person("crew1", "Flight attendant", "Suit_Female", 2, 1, 1, 1, V(CabinW / 2 - 0.6f, 0, CabinD - 2.4f), 180, false);
            Person("crew2", "Flight attendant", "Suit_Male", 3, 4, 1, 1, V(CabinW / 2, 0, 12.0f), 180, false);
            k.Build(root, "Cabin parts", false);
            foreach (var z in new[] { 6f, 16f, 26f })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = P(CabinW / 2, 2.4f, z);
                l.type = LightType.Point; l.range = 8; l.intensity = 0.9f; l.color = Shapes.Hex("#FFF1DD"); l.shadows = LightShadows.None;
            }
        }
    }
}
