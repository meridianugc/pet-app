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
        public Thing CheckIn, Kiosk, Security, BackToCheckIn, Passport, BagClaim, AirExit, ArriveDoor;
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
            WallX((int)sz, 0, 24); WallX((int)sz, 48, (int)AirHallW);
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
            Sign(P(34, 3.4f, sz - 0.2f), 180, Air.Security + "  ·  " + Air.Gates + "  A  B  C", Air.Accent, 10, 0.8f);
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
            HomeSide(k);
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

        void Sign(Vector3 at, float yaw, string text, string color, float w, float h) => Town.Sign(at, yaw, text, color, w, h, root);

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
            // The back of the cabin, drawn on the inside only: a bulkhead with the rear lavatory's door and an exit sign.
            k.Quad(wallM, P(CabinW, 0, 0.12f), P(CabinW, 2.5f, 0.12f), P(0, 2.5f, 0.12f), P(0, 0, 0.12f), new Vector2(0, 0), new Vector2(0, 1.2f), new Vector2(CabinW / 2, 1.2f), new Vector2(CabinW / 2, 0));
            void Panel(Material m, float x, float y, float w, float h, float z) => k.Quad(m, P(x + w / 2, y - h / 2, z), P(x + w / 2, y + h / 2, z), P(x - w / 2, y + h / 2, z), P(x - w / 2, y - h / 2, z), Vector2.zero, new Vector2(0, h / 2), new Vector2(w / 2, h / 2), new Vector2(w / 2, 0));
            Panel(Shapes.Mat(Shapes.Hex("#8E959D"), 0.5f), 3, 1.0f, 0.86f, 2.02f, 0.13f); Panel(Shapes.Mat(Shapes.Hex("#D9DCE1"), 0.6f), 3, 1.0f, 0.8f, 1.96f, 0.14f); Panel(Shapes.Mat(Shapes.Hex("#8E959D"), 0.5f), 3.28f, 1.0f, 0.05f, 0.18f, 0.15f); Panel(Shapes.Glow(Shapes.Hex("#3DDC97")), 3, 2.14f, 0.34f, 0.12f, 0.14f);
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
